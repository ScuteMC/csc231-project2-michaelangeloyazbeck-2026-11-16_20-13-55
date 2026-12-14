using UnityEngine;
using UnityEngine.Serialization;

namespace VesperTwilightCourier
{
    /// <summary>
    /// Centralized adaptive audio controller with a 6-voice SFX pool, dynamic pitch variation,
    /// pentatonic collectible combo ladder, BGM ducking on heavy impacts, and persistent mute state.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string LegacyVolumePrefKey = "Vesper_MasterVolume";
        private const string MusicVolumePrefKey = "Vesper_MusicVolume";
        private const string EffectsVolumePrefKey = "Vesper_EffectsVolume";
        private const string MutePrefKey = "Vesper_IsMuted";
        private const int SfxPoolSize = 6;

        // D, F, G, A, C, D. Pickups remain in key during a fast chain.
        private static readonly float[] PentatonicPitches =
        {
            1.00f, 1.189207f, 1.33484f, 1.498307f, 1.781797f, 2f
        };

        private AudioClip surge, resonance, stitch, warning, rupture;
        private AudioClip opening, homeward, postmark, knocks, latch;
        private bool hasChapterScore;
        private AudioSource outgoingMusic;
        private AudioSource ambience;
        private float ambienceGain;
        private float fade, outgoingBoost;
        private float lastWarning = -10f;
        private float lastZap = -10f;

        public static AudioManager Instance { get; private set; }

#if UNITY_EDITOR
        public static System.Action<string, float, float> OnEditorSfxEvent;
        public static System.Action<string, float> OnEditorBgmEvent;
#endif

        [Header("Audio Sources")]
        public AudioSource bgmSource;
        public AudioSource sfxSource;

        [Header("Sound Effects")]
        public AudioClip jumpClip;
        public AudioClip landClip;
        public AudioClip hardLandClip;
        public AudioClip collectClip;
        public AudioClip hurtClip;
        public AudioClip checkpointClip;
        public AudioClip glideClip;
        public AudioClip winClip;
        public AudioClip zapClip;
        public AudioClip bossRoarClip;
        public AudioClip wardShatterClip;
        public AudioClip footstepClip;
        public AudioClip bossTelegraphClip;
        public AudioClip uiHoverClip;
        public AudioClip uiClickClip;

        [Header("Music")]
        public AudioClip bgmClip;
        public AudioClip bossBgmClip;

        [Header("Levels")]
        [FormerlySerializedAs("masterVolume")]
        [Range(0f, 1f)] [SerializeField] private float defaultVolume = 0.75f;
        [Range(0f, 1f)] public float bgmRelativeVolume = 0.68f;
        public bool isMuted;

        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }

        private AudioSource[] sfxPool;
        private int nextPoolIndex;
        private float musicBoost = 1f;
        private float bgmDuckMultiplier = 1f;
        private float bgmDuckTarget = 1f;
        private float bgmDuckHoldTimer;
        private float bgmDuckRecoverSpeed = 1.6f;
        private float lastCollectTime = -10f;
        private int collectStreak;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            float legacyVolume = CourierSave.GetFloat(LegacyVolumePrefKey, defaultVolume);
            MusicVolume = Mathf.Clamp01(CourierSave.GetFloat(MusicVolumePrefKey, legacyVolume));
            EffectsVolume = Mathf.Clamp01(CourierSave.GetFloat(EffectsVolumePrefKey, legacyVolume));
            isMuted = CourierSave.GetInt(MutePrefKey, 0) == 1;

            EnsureAudioSources();
            LoadChapterAudio();
            ApplyAudioSettings();
        }

        private static AudioClip Sound(string clip, AudioClip fallback)
        {
            AudioClip loaded = Resources.Load<AudioClip>("Sound/" + clip);
            return loaded != null ? loaded : fallback;
        }

        private void LoadChapterAudio()
        {
            int level = Campaign.FindLevel(gameObject.scene.name);
            outgoingMusic = gameObject.AddComponent<AudioSource>();
            outgoingMusic.playOnAwake = false;
            outgoingMusic.loop = true;
            opening = Sound("NightPost", bgmClip);
            homeward = Sound("Homeward", bgmClip);
            postmark = Sound("Postmark", checkpointClip);
            knocks = Sound("TwoKnocks", uiClickClip);
            latch = Sound("Latch", glideClip);
            stitch = Sound("Stitch", wardShatterClip);
            if (level != 1 && level != 2) return;
            hasChapterScore = true;
            bgmClip = Sound(level == 1 ? "Tideglass" : "AboveTheBells", bgmClip);
            bossBgmClip = Sound(level == 1 ? "Escapement" : "BlackMeridian", bossBgmClip);
            collectClip = Sound("Shard", collectClip);
            surge = Sound("Surge", glideClip);
            resonance = Sound("Resonance", checkpointClip);
            warning = Sound("Warning", bossTelegraphClip);
            rupture = Sound("Rupture", wardShatterClip);
            bossRoarClip = Sound("Awakening", bossRoarClip);
            wardShatterClip = Sound("Fracture", wardShatterClip);
            glideClip = Sound("Silk", glideClip);
            zapClip = Sound("Bolt", zapClip);

            ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.clip = Sound(level == 1 ? "Cistern" : "Aerie", null);
        }

        private void Start()
        {
            if (ambience && ambience.clip) ambience.Play();
            if (bgmSource != null && bgmClip != null && !bgmSource.isPlaying)
            {
                bgmSource.clip = bgmClip;
                bgmSource.loop = true;
                bgmSource.Play();
            }
        }

        private void Update()
        {
            if (ambience)
            {
                var game = GameManager.Instance;
                float target = .055f;
                if (game && game.IsPlaying && game.playerController)
                {
                    target = game.playerController.IsGliding ? .29f : .175f;
                    if (bgmSource.clip == bossBgmClip) target *= .55f;
                }
                ambienceGain = Mathf.MoveTowards(ambienceGain, target, Time.unscaledDeltaTime * .31f);
                ambience.volume = EffectsVolume * ambienceGain;
            }
            if (fade > 0f)
            {
                fade = Mathf.Max(0, fade - Time.unscaledDeltaTime / .72f);
                if (fade == 0) outgoingMusic.Stop();
                ApplyAudioSettings();
            }

            if (bgmDuckHoldTimer > 0f)
            {
                bgmDuckHoldTimer -= Time.unscaledDeltaTime;
                bgmDuckMultiplier = Mathf.MoveTowards(bgmDuckMultiplier, bgmDuckTarget, Time.unscaledDeltaTime * 10f);
                ApplyAudioSettings();
            }
            else if (bgmDuckMultiplier < 0.999f)
            {
                bgmDuckMultiplier = Mathf.MoveTowards(bgmDuckMultiplier, 1f, Time.unscaledDeltaTime * bgmDuckRecoverSpeed);
                ApplyAudioSettings();
            }
        }

        private void EnsureAudioSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
            }

            if (sfxPool == null || sfxPool.Length != SfxPoolSize)
            {
                sfxPool = new AudioSource[SfxPoolSize];
                sfxPool[0] = sfxSource;
                for (int i = 1; i < SfxPoolSize; i++)
                {
                    AudioSource voice = gameObject.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.loop = false;
                    sfxPool[i] = voice;
                }
            }
        }

        public void SetMusicVolume(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume);
            CourierSave.SetFloat(MusicVolumePrefKey, MusicVolume);
            CourierSave.Save();
            ApplyAudioSettings();
        }

        public void SetEffectsVolume(float volume)
        {
            EffectsVolume = Mathf.Clamp01(volume);
            CourierSave.SetFloat(EffectsVolumePrefKey, EffectsVolume);
            CourierSave.Save();
            ApplyAudioSettings();
        }

        public void SetMuted(bool muted)
        {
            isMuted = muted;
            CourierSave.SetInt(MutePrefKey, isMuted ? 1 : 0);
            CourierSave.Save();
            ApplyAudioSettings();
        }

        public void ToggleMute()
        {
            SetMuted(!isMuted);
        }

        private void ApplyAudioSettings()
        {
            if (bgmSource != null)
            {
                float gain = MusicVolume * bgmRelativeVolume * bgmDuckMultiplier;
                if (outgoingMusic != null)
                {
                    outgoingMusic.volume = Mathf.Clamp01(gain * outgoingBoost * Mathf.Sqrt(fade));
                    outgoingMusic.mute = isMuted;
                }
                bgmSource.volume = Mathf.Clamp01(gain * musicBoost * Mathf.Sqrt(1f - fade));
                bgmSource.mute = isMuted;
            }

            if (ambience)
            {
                ambience.mute = isMuted;
                ambience.volume = EffectsVolume * ambienceGain;
            }

            if (sfxPool != null)
            {
                for (int i = 0; i < sfxPool.Length; i++)
                {
                    if (sfxPool[i] == null) continue;
                    sfxPool[i].volume = EffectsVolume;
                    sfxPool[i].mute = isMuted;
                }
            }
            else if (sfxSource != null)
            {
                sfxSource.volume = EffectsVolume;
                sfxSource.mute = isMuted;
            }
        }

        public void DuckBgm(float duckFactor = 0.35f, float holdSec = 0.35f, float recoverSec = 0.40f)
        {
            bgmDuckTarget = Mathf.Clamp(duckFactor, 0.1f, 1f);
            bgmDuckHoldTimer = Mathf.Max(bgmDuckHoldTimer, holdSec);
            bgmDuckRecoverSpeed = (1f - bgmDuckTarget) / Mathf.Max(0.08f, recoverSec);
            bgmDuckMultiplier = Mathf.Min(bgmDuckMultiplier, bgmDuckTarget);
            ApplyAudioSettings();
        }

        // Swap the two music sources, leaving the outgoing one playing from its
        // exact current sample. Phase changes within a track never restart it.
        private void Score(AudioClip next, float pitch, float boost)
        {
            if (next == null || bgmSource == null) return;
            if (bgmSource.clip != next && bgmSource.isPlaying && outgoingMusic != null)
            {
                AudioSource old = bgmSource;
                bgmSource = outgoingMusic;
                outgoingMusic = old;
                outgoingBoost = musicBoost;
                fade = 1f;
                bgmSource.Stop();
            }
            musicBoost = boost;
            bgmSource.pitch = pitch;
            ApplyAudioSettings();
            if (bgmSource.clip != next || !bgmSource.isPlaying)
            {
                bgmSource.clip = next;
                bgmSource.loop = true;
                bgmSource.Play();
            }
#if UNITY_EDITOR
            OnEditorBgmEvent?.Invoke(next.name, pitch);
#endif
        }

        public void PlayBossMusic(int phase = 1)
        {
            // The new arrangement intensifies in the score. Preserve its tuning.
            float pitch = hasChapterScore ? 1f : phase >= 3 ? 1.12f : phase == 2 ? 1.06f : 1f;
            Score(bossBgmClip, pitch, hasChapterScore ? 1f + .04f * Mathf.Clamp(phase, 1, 3) : 1.22f);
        }

        public void PlayLevelMusic() => Score(bgmClip, 1f, 1f);
        public void PlayTitleMusic() => Score(opening, 1f, 1f);
        public void PlayHomeward() => Score(homeward, 1f, 1f);
        public void PlayLetter() => PlaySfx(postmark, .94f);
        public void PlayKnocks() => PlaySfx(knocks, .83f);
        public void PlayLatch() => PlaySfxVaried(latch, .88f, .98f, 1.03f);

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            PlaySfxVaried(clip, volumeScale, 1.0f, 1.0f);
        }

        public void PlaySfxVaried(AudioClip clip, float volumeScale = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f)
        {
            if (isMuted || EffectsVolume <= 0f || clip == null)
            {
                return;
            }

            EnsureAudioSources();
            AudioSource voice = sfxPool[nextPoolIndex];
            nextPoolIndex = (nextPoolIndex + 1) % sfxPool.Length;
            if (voice == null)
            {
                return;
            }

            voice.pitch = pitchMin >= pitchMax ? pitchMin : Random.Range(pitchMin, pitchMax);
            float gain = Mathf.Clamp01(volumeScale);
            voice.PlayOneShot(clip, gain);
#if UNITY_EDITOR
            OnEditorSfxEvent?.Invoke(clip.name, EffectsVolume * gain, voice.pitch);
#endif
        }

        public void PlayJump() => PlaySfxVaried(jumpClip, 0.88f, 0.95f, 1.08f);
        public void PlayLand() => PlaySfxVaried(landClip, 0.68f, 0.90f, 1.08f);
        public void PlayHardLand() => PlaySfxVaried(hardLandClip != null ? hardLandClip : landClip, 0.95f, 0.92f, 1.02f);

        public void PlayCollect()
        {
            if (Time.unscaledTime - lastCollectTime < 1.65f)
            {
                collectStreak = Mathf.Min(collectStreak + 1, PentatonicPitches.Length - 1);
            }
            else
            {
                collectStreak = 0;
            }
            lastCollectTime = Time.unscaledTime;
            float p = PentatonicPitches[collectStreak];
            PlaySfxVaried(collectClip, 0.94f, p, p);
        }

        public void PlayHurt() => PlaySfxVaried(hurtClip, 0.98f, 0.93f, 1.04f);
        public void PlayCheckpoint() => PlaySfxVaried(checkpointClip, 0.95f, 0.98f, 1.03f);
        public void PlayGlide() => PlaySfxVaried(glideClip, 0.65f, 0.95f, 1.06f);
        public void PlayZap()
        {
            if (hasChapterScore && Time.unscaledTime - lastZap < .046f) return;
            lastZap = Time.unscaledTime;
            PlaySfxVaried(zapClip, .8f, .94f, 1.08f);
        }

        public void PlaySurge() => PlaySfxVaried(surge ?? glideClip, .9f, .97f, 1.03f);
        public void PlayResonance() => PlaySfx(resonance ?? checkpointClip, .92f);
        public void PlayStitch() => PlaySfx(stitch ?? wardShatterClip, .9f);

        public void PlayWarning()
        {
            // A whole wall of simultaneous hazards should produce one readable cue.
            if (Time.unscaledTime - lastWarning < .16f) return;
            lastWarning = Time.unscaledTime;
            PlaySfx(warning ?? bossTelegraphClip, .84f);
        }

        public void PlayRupture()
        {
            DuckBgm(.24f, .72f, .88f);
            PlaySfx(rupture ?? wardShatterClip);
        }
        public void PlayFootstep() => PlaySfxVaried(footstepClip, 0.42f, 0.88f, 1.14f);
        public void PlayBossTelegraph()
        {
            if (hasChapterScore) PlayWarning();
            else PlaySfxVaried(bossTelegraphClip, .92f, .96f, 1.04f);
        }
        public void PlayUiHover() => PlaySfxVaried(uiHoverClip, 0.55f, 0.98f, 1.04f);
        public void PlayUiClick() => PlaySfxVaried(uiClickClip, 0.78f, 0.98f, 1.03f);

        public void PlayBossRoar()
        {
            DuckBgm(0.38f, 0.32f, 0.40f);
            PlaySfxVaried(bossRoarClip, 1f, 0.95f, 1.03f);
        }

        public void PlayWardShatter()
        {
            DuckBgm(0.38f, 0.32f, 0.40f);
            PlaySfxVaried(wardShatterClip != null ? wardShatterClip : zapClip, 1f, 0.96f, 1.05f);
        }

        public void PlayWin()
        {
            if (bgmSource && bgmSource.clip == homeward)
            {
                PlayKnocks();
                return;
            }
            DuckBgm(0.25f, 0.55f, 0.50f);
            PlaySfx(winClip, 1f);
        }
    }
}
