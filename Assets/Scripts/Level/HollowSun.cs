using UnityEngine;
using static VesperTwilightCourier.EclipseArt;

namespace VesperTwilightCourier
{
    // The glass body stays over the altar. Her heart comes out on a strand after each volley.
    public sealed class HollowSun : MonoBehaviour
    {
        public Sprite seal, orb, spear, glow, white, diamond;
        public LevelGoal beacon;
        public GameObject entrance, exit, vent;
        public ParticleSystem burst;
        public Vector3 HeartPosition => core ? core.transform.position : Origin;
        public bool Fighting { get; private set; }
        public int Phase { get; private set; }
        public int Health { get; private set; }
        public int Remaining { get; private set; }
        public string AttackName => volley?.Name ?? string.Empty;
        public float WarningTime => volley?.WarningTime ?? 0;
        public bool HeartOpen => core && core.enabled;

        const int Life = 18;
        const int HitsPerPhase = Life/3;
        const float BodyWidth = 10.75f;
        readonly CircleCollider2D[] locks = new CircleCollider2D[2];
        readonly Transform[] thread = new Transform[13];
        readonly Transform[] sparks = new Transform[Life];
        readonly SpriteRenderer[] eyes = new SpriteRenderer[4];
        readonly Vector2[] pupils = {
            new Vector2(-.32f,.093f), new Vector2(.32f,.093f),
            new Vector2(-.314f,-.205f), new Vector2(.314f,-.205f)
        };
        SpriteRenderer body, iris, aura, eclipse, heartGlow;
        Sprite portrait, spirit;
        SpriteRenderer gem, companion;
        float rescueTime;
        bool LastThread => Fighting && Health == 1;
        Transform chest;
        CircleCollider2D core;
        Collider2D player;
        SolarVolley volley;
        float clock, recovery, immunity, veil, offer, dusk;
        int sequence, openingHits, savedPhase = 1;
        bool defeated, attempted;
        Vector3 Origin => transform.position;

        void Start()
        {
            chest = Child("Vespera", new Vector2(0,6.35f));
            var painting = Resources.Load<Texture2D>("Visions/Vespera");
            if (painting)
            {
                portrait = Sprite.Create(painting, new Rect(0,0,painting.width,painting.height),
                    new Vector2(.5f,.598f), painting.width, 0, SpriteMeshType.FullRect);
                portrait.name = "Vespera, the Hollow Sun";
            }
            body = Layer(chest, portrait ? portrait : seal, Vector2.zero, BodyWidth, Color.white, -1);
            aura = Layer(chest, glow, Vector2.zero, 16, Gold, -5);
            eclipse = Layer(chest, orb, Vector2.zero, 1.61f, Rose, 0);
            for (int i=0; i<eyes.Length; i++)
                eyes[i] = Layer(chest, glow, pupils[i]*BodyWidth, 1.8f, Rose, 1);
            for (int i=0; i<sparks.Length; i++)
                sparks[i] = Layer(chest, diamond, Vector2.zero, .27f, Gold, -2).transform;

            core = Receiver(Child("Heart of the eclipse", chest.localPosition), 1.22f, StrikeHeart);
            heartGlow = Layer(core.transform, glow, Vector2.zero, 5.3f, Ice, 2);
            iris = Layer(core.transform, orb, Vector2.zero, 2.1f, Color.white, 3);
            gem = Layer(core.transform, diamond, Vector2.zero, .93f, Ice, 4);
            for (int i=0; i<thread.Length; i++)
                thread[i] = Layer(transform, diamond, Vector2.zero, .15f, Ice, 2).transform;
            for (int i=0; i<locks.Length; i++)
            {
                int index = i;
                var node = Child("Sun lock", new Vector2(i == 0 ? -8 : 8,1.5f));
                locks[i] = Receiver(node, .97f, () => StrikeLock(index));
                Layer(node, glow, Vector2.zero, 5, Ice, 4);
                Layer(node, seal, Vector2.zero, 2.5f, Color.white, 5);
                Layer(node, diamond, Vector2.zero, .94f, Ice, 6);
            }
            volley = new SolarVolley(this);
            Health = Life;
            StandDown();
            AnimateSun();
        }

        Transform Child(string label, Vector2 local)
        {
            var child = new GameObject(label).transform;
            child.SetParent(transform, false);
            child.localPosition = local;
            return child;
        }

        void StandDown()
        {
            Fighting = false;
            entrance.SetActive(false);
            vent.SetActive(false);
            core.enabled = false;
            foreach (var node in locks) node.gameObject.SetActive(false);
            volley.Clear();
            if (Phase > 0)
            {
                CameraController.Instance?.SetBossArenaCamera(false, Vector2.zero);
                if (defeated) AudioManager.Instance?.PlayHomeward();
                else AudioManager.Instance?.PlayLevelMusic();
                UIManager.Instance?.UpdateBossHud(false, 0, Life, 0, 2, 1, "");
            }
            Phase = Remaining = 0;
            offer = immunity = veil = 0;
        }

        void BeginPhase(int phase, bool retry)
        {
            Phase = savedPhase = phase;
            Remaining = phase == 1 ? 1 : 2;
            sequence = openingHits = 0;
            volley.Clear();
            core.enabled = false;
            vent.SetActive(false);
            veil = recovery = retry ? 1.18f : 2.1f;
            for (int i = 0; i < locks.Length; i++) locks[i].gameObject.SetActive(i < Remaining);
            GameManager.Instance.sky?.Ripple(chest.position,true);
            AudioManager.Instance?.PlayBossMusic(phase);
            AudioManager.Instance?.PlayBossRoar();
            if (!retry)
                UIManager.Instance?.ShowBanner(phase switch {
                    1 => "“ANOTHER COURIER. ANOTHER FLAME.”",
                    2 => "“I KEPT THEM SAFE FROM THE COLD.”",
                    _ => "“WITHOUT THEM, WHAT AM I?”"
                }, 2.4f);
            else UIManager.Instance?.ShowBanner("THE BROKEN SEALS REMEMBER YOU", 1.35f);
            UpdateHud();
        }

        void UpdateHud()
        {
            string action = LastThread ? "RIDE THE VENT  ·  DASH THROUGH GOLD WITH X / B" :
                volley.Active ? $"{volley.Name}  ·  {volley.Hint}" :
                Phase == 3 && Remaining == 2 ? "SHOOT THE SEALS OR PARRY THE PINK STAR" :
                Remaining > 0 ? "SHOOT THE BLUE SEALS" :
                core.enabled ? Phase == 3 ? "GLIDE IN THE VENT  ·  SHOOT THE HEART" : "FIRE AT THE BLUE HEART" :
                Phase == 3 ? "RIDE THE CENTRAL VENT  ·  WAIT FOR BLUE" : "WATCH HER EYES  ·  WAIT FOR BLUE";
            UIManager.Instance?.UpdateBossHud(true,Health,Life,Remaining,Phase == 1 ? 1 : 2,Phase,action);
        }

        internal void ReturnStar()
        {
            if (!Fighting || Phase != 3 || Remaining == 0) return;
            // The ray watches the right seal. If it is already open, break the left one.
            StrikeLock(locks[1].gameObject.activeSelf ? 1 : 0);
        }

        bool StrikeLock(int index)
        {
            if (!Fighting || !locks[index].gameObject.activeSelf) return false;
            GameManager.Instance.sky?.Ripple(locks[index].transform.position, true);
            locks[index].gameObject.SetActive(false);
            AudioManager.Instance?.PlayWardShatter();
            CameraController.Instance?.TriggerShake(.2f,.24f);
            if (--Remaining == 0)
            {
                vent.SetActive(Phase == 3);
                if (Phase == 3) UIManager.Instance?.ShowBanner("JUMP + GLIDE IN THE CENTRAL VENT",2);
            }
            UpdateHud();
            return true;
        }

        bool StrikeHeart()
        {
            if (!Fighting || LastThread || !HeartOpen || immunity > 0) return false;
            immunity = .24f;
            Health--;
            if (++openingHits >= (Phase == 3 ? 1 : 2))
            {
                core.enabled = false;
                recovery = Mathf.Min(recovery,.43f);
            }
            CameraController.Instance?.TriggerShake(.13f,.16f);
            GameManager.Instance.sky?.Ripple(HeartPosition);
            if (Health == 1)
            {
                // Hold the final aperture open. The courier must cross it herself.
                core.enabled = true;
                rescueTime = 0;
                GameManager.Instance.playerController.RechargeDash();
                AudioManager.Instance?.PlayStitch();
                UIManager.Instance?.ShowBanner("DASH THROUGH THE GOLDEN HEART", 3);
                UpdateHud();
            }
            else if (Health % HitsPerPhase == 0) BeginPhase(Phase+1,false);
            else
            {
                AudioManager.Instance?.PlayResonance();
                UpdateHud();
            }
            return true;
        }

        void FixedUpdate()
        {
            if (!LastThread || rescueTime < .6f) return;
            var gm = GameManager.Instance;
            if (!gm.IsPlaying || gm.playerHealth.IsDead || !gm.playerController.IsDashing) return;
            Vector2 delta = player.bounds.center - HeartPosition;
            if (Mathf.Abs(delta.x)>1.35f || Mathf.Abs(delta.y)>1.75f) return;

            Health = 0;
            defeated = true;
            gm.sky?.FreeFlames(HeartPosition);
            burst.transform.position = HeartPosition;
            burst.Play();
            var texture = Resources.Load<Texture2D>("Visions/FirstCourier");
            if (texture)
            {
                spirit = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height),
                    new Vector2(.5f,.5f), texture.width, 0, SpriteMeshType.FullRect);
                companion = Layer(transform, spirit, core.transform.localPosition, 2.15f, Color.white, 7);
                Layer(companion.transform, glow, Vector2.zero, 2.5f, Gold, 6);
            }
            StandDown();
            exit.SetActive(false);
            AudioManager.Instance?.PlayRupture();
            CameraController.Instance?.TriggerZoomPunch(-.95f,.7f);
            UIManager.Instance?.ShowBanner("“WILL YOU WALK WITH ME?”",3);
            UIManager.Instance?.UpdateObjective("FIRST LIGHT","LIGHT THE BEACON");
            beacon.UnlockBeacon();
        }

        void WalkHome()
        {
            if (companion)
            {
                clock += Time.deltaTime;
                Vector3 escort = player.transform.position + new Vector3(-2.3f,1.6f+.23f*Mathf.Sin(clock*3));
                companion.transform.position = Vector3.Lerp(companion.transform.position,escort,1-Mathf.Exp(-7*Time.deltaTime));
                companion.color = new Color(1,1,1,Mathf.Clamp01(dusk*2.5f));
            }
            if (dusk>=1) return;
            dusk = Mathf.Min(1,dusk + Time.deltaTime*.94f);
            body.color = new Color(1,1,1,1-dusk);
            chest.localPosition += Vector3.up * (Time.deltaTime * 2.2f);
            chest.localScale = Vector3.one * (1-dusk*dusk);
            core.gameObject.SetActive(false);
            foreach (var bead in thread) bead.gameObject.SetActive(false);
            if (dusk >= 1) chest.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            if (Fighting && gm.playerHealth.IsDead) StandDown();
            if (!gm.IsPlaying) return;
            if (defeated) { WalkHome(); return; }

            if (!player) player = gm.playerController.GetComponent<Collider2D>();
            float x = player.transform.position.x - Origin.x;
            // Life losses and game-over retries both restore the last reached phase.
            if (Fighting && x < -13.5f) StandDown();
            if (x < -30 || gm.playerHealth.IsDead) return;
            clock += Time.deltaTime;
            if (!Fighting && x >= -11.5f)
            {
                Fighting = true;
                GameManager.Instance?.Record?.Boss(2);
                Health = Life - HitsPerPhase*(savedPhase-1);
                entrance.SetActive(true);
                UIManager.Instance?.UpdateObjective("THE HOLLOW SUN",string.Empty);
                CameraController.Instance?.SetBossArenaCamera(true,Origin+Vector3.up*3.6f,8.95f);
                BeginPhase(savedPhase, attempted);
                attempted = true;
            }
            immunity = Mathf.Max(0,immunity-Time.deltaTime);
            veil = Mathf.Max(0,veil-Time.deltaTime);
            AnimateSun();
            if (!Fighting) return;

            if (LastThread)
            {
                rescueTime += Time.deltaTime;
                // Refill on the lift in case a pass misses high or wide.
                if (Mathf.Abs(x)<2 && !gm.playerController.IsDashing) gm.playerController.RechargeDash();
                return;
            }
            if (!volley.Active)
            {
                if ((recovery -= Time.deltaTime)>0) return;
                core.enabled = false;
                volley.Cast(Phase,sequence,x,vent.activeSelf);
                if (Phase != 3 || vent.activeSelf) sequence++;
                UpdateHud();
            }
            if (!volley.Tick(player,gm.playerHealth)) return;
            if (Remaining > 0) recovery = .88f;
            else
            {
                recovery = Phase == 3 ? 2.08f : Phase == 2 ? 1.72f : 1.91f;
                openingHits = 0;
                core.enabled = true;
                AudioManager.Instance?.PlayResonance();
            }
            UpdateHud();
        }

        void AnimateSun()
        {
            float approach = Mathf.Min(1,veil*.7f);
            float pulse = Mathf.Sin(clock*2.4f);
            float beat = volley.WarningTime;
            float flare = beat>0 ? Mathf.Clamp01(1-beat) : 0;
            float scale = 1 + .025f*pulse + .08f*approach;
            float drift = Mathf.Sin(clock*(.57f+Phase*.13f)) * (1.2f+.73f*Phase);
            chest.localScale = Vector3.one*scale;
            chest.localPosition = new Vector3(drift,6.5f+.31f*pulse+.76f*approach);
            chest.localRotation = Quaternion.Euler(0,0,Mathf.Sin(clock*1.42f)*3.3f);
            body.color = Color.Lerp(Color.white, new Color(.66f,.61f,.81f),offer*.93f);
            aura.color = Color.Lerp(Phase == 3 ? Rose : Gold, Ice,offer);
            eclipse.color = Color.Lerp(new Color(.31f,.045f,.14f),Rose,flare);
            for (int i=0; i<eyes.Length; i++)
            {
                eyes[i].color = Color.Lerp(Rose,Gold,flare);
                eyes[i].transform.localScale = Vector3.one * ((1.1f+flare*2.25f)/glow.bounds.size.x);
            }

            for (int i=0; i<sparks.Length; i++)
            {
                float angle = i * Mathf.PI*2 / Life + clock * .44f;
                sparks[i].gameObject.SetActive(i < Health);
                sparks[i].localPosition = new Vector2(Mathf.Cos(angle)*(5.8f+approach), Mathf.Sin(angle)*3.96f);
                sparks[i].localRotation = Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
            }
            for (int i=0; i<locks.Length; i++)
            {
                float side = i == 0 ? -1 : 1;
                var node = locks[i].transform;
                node.localPosition = new Vector2(side*8,1.45f + (Phase>1 ? i*1.65f : 0) + .13f*pulse);
                node.Rotate(0,0,-46*Time.deltaTime);
            }

            // The heart detaches from the chest on a thread and floats into bolt range.
            offer = Mathf.MoveTowards(offer,HeartOpen ? 1 : 0,Time.deltaTime*4.5f);
            float hover = Phase == 3 ? 7.3f : Phase == 2 ? 3.25f : 2.1f;
            var target = new Vector3(Phase == 3 ? drift*1.38f : drift*.78f,hover+.16f*pulse);
            if (LastThread)
            {
                float k = Mathf.SmoothStep(0,1,rescueTime/.56f);
                target = Vector3.Lerp(target, new Vector3(3.55f,6.95f+.24f*pulse), k);
            }
            core.transform.localPosition = Vector3.Lerp(chest.localPosition,target,Mathf.SmoothStep(0,1,offer));
            core.transform.localScale = Vector3.one * Mathf.Lerp(.67f,1,offer);
            core.transform.Rotate(0,0,Time.deltaTime*62);
            gem.color = LastThread ? Gold : Ice;
            iris.color = LastThread ? Gold : immunity>0 ? Color.white : Ice;
            heartGlow.color = iris.color;
            if (LastThread)
            {
                core.transform.localScale = Vector3.one * (1.4f+.11f*pulse);
                core.transform.localRotation = Quaternion.identity;
            }
            if (core.gameObject.activeSelf != HeartOpen)
                core.gameObject.SetActive(HeartOpen);
            for (int i=0; i<thread.Length; i++)
            {
                if (thread[i].gameObject.activeSelf != HeartOpen)
                    thread[i].gameObject.SetActive(HeartOpen);
                if (!HeartOpen) continue;
                float k = (i+1f)/(thread.Length+1f);
                thread[i].localPosition = Vector3.Lerp(chest.localPosition,core.transform.localPosition,k)
                    + Vector3.right * (.29f * Mathf.Sin(k*Mathf.PI) * Mathf.Sin(clock*5 + k*8));
            }
        }

        void OnDestroy()
        {
            if (portrait) Destroy(portrait);
            if (spirit) Destroy(spirit);
        }
    }
}
