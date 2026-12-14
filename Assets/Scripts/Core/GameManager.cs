using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VesperTwilightCourier
{
    public enum GameState
    {
        Title,
        StoryIntro,
        Lore,
        Tutorial,
        Playing,
        Paused,
        GameOver,
        Victory,
        Settings,
        LevelSelect,
        Journal,
        Reply
    }

    /// <summary>
    /// Coordinates game states (Title, StoryIntro, Lore, Tutorial, Playing, Paused, GameOver, Victory),
    /// shard progression, Sanctum Beacon progress tracking, checkpoints, timer, and scene flow.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private enum SceneEntry { Title, LevelSelect, Play, Practice, Vigil }
        private static float vigilTime;
        public bool IsPractice { get; private set; }
        public bool IsVigil { get; private set; }
        public bool IsArenaRun => IsPractice || IsVigil;
        public bool NewVigilRecord { get; private set; }
        public DeliveryRecord Record { get; private set; }

        private static SceneEntry nextSceneEntry;
        private static bool hasSeenStoryIntroThisSession;

        [Header("Player References")]
        public PlayerController playerController;
        public PlayerHealth playerHealth;

        [Header("Level Progression")]
        public int totalShards = 45;
        public float levelStartX = 2f;
        public float levelGoalX = 490.5f;

        [Header("Lives & Storm Lightning")]
        public int startingLives = 3;
        public int maxLives = 5;
        public int startingLightningAmmo = 3;

        [Header("Boss Encounter")]
        public FinalBossAI finalBoss;
        public StarLoom sky { get; private set; }

        private bool subScreenOpenedFromPause;
        private bool changingScene;
        private int checkpointLightningSnapshot = 3;

        public GameState CurrentState { get; private set; } = GameState.Title;
        public bool IsPlaying => CurrentState == GameState.Playing;
        // A menu can resume before the player reads input in the same frame.
        // The A or Space that selects Play must never double as the first jump.
        int playFrame = -1;
        public bool AcceptsMovement => IsPlaying && Time.frameCount != playFrame;
        public int CurrentLevel { get; private set; }
        public int CollectedShards { get; private set; }
        public int CurrentLives { get; private set; } = 3;
        public int LightningAmmo { get; private set; } = 3;
        public int AetherFlashCharges => LightningAmmo;
        public int LightTier => IsArenaRun || CollectedShards >= 18 ? 3 : CollectedShards >= 12 ? 2 : CollectedShards >= 5 ? 1 : 0;
        public bool HasCrownBreakerPower => LightTier == 3;
        public float ElapsedTime { get; private set; }
        public int DeathsCount { get; private set; }
        public int HighestCheckpointIndex { get; private set; }
        public Vector3 CurrentRespawnPosition { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CurrentLevel = Campaign.FindLevel(gameObject.scene.name);
        }

        private void Start()
        {
            if (playerHealth == null)
            {
                playerHealth = Object.FindFirstObjectByType<PlayerHealth>();
            }
            if (playerController == null && playerHealth != null)
            {
                playerController = playerHealth.GetComponent<PlayerController>();
            }
            if (finalBoss == null)
            {
                finalBoss = Object.FindFirstObjectByType<FinalBossAI>();
            }

            if (playerController != null)
            {
                CurrentRespawnPosition = playerController.transform.position;
                sky = Camera.main.gameObject.AddComponent<StarLoom>();
                playerController.gameObject.AddComponent<ShadowStitch>();
                if (CurrentLevel >= 0) playerController.EquipSilk(CurrentLevel);
                if (CurrentLevel > 0) gameObject.AddComponent<RouteEncounters>().Build(this);
            }

            CollectibleShard[] shardsInScene = Object.FindObjectsByType<CollectibleShard>(FindObjectsSortMode.None);
            if (shardsInScene != null && shardsInScene.Length > 0)
            {
                totalShards = shardsInScene.Length;
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateShards(CollectedShards, totalShards);
            }

            SceneEntry entry = nextSceneEntry;
            nextSceneEntry = SceneEntry.Title;
            switch (entry)
            {
                case SceneEntry.Practice:
                case SceneEntry.Vigil:
                    IsPractice = entry == SceneEntry.Practice;
                    IsVigil = entry == SceneEntry.Vigil;
                    StartGame();
                    break;
                case SceneEntry.Play:
                    StartGame();
                    break;
                case SceneEntry.LevelSelect:
                    ShowLevelSelect();
                    break;
                default:
                    ShowTitleScreen();
                    break;
            }
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        // Migrate old builds whose saved Unity window mode overrides the new defaults.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RestoreDisplay()
        {
            if (PlayerPrefs.GetInt("Vesper.Borderless", 1) == 1)
                SetDisplay(true);
        }

        private static void SetDisplay(bool full)
        {
            var desktop = Screen.currentResolution;
            int width = full ? desktop.width : Mathf.Min(1280, desktop.width * 4 / 5);
            int height = full ? desktop.height : Mathf.Min(720, desktop.height * 4 / 5);
            Screen.SetResolution(width, height, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            PlayerPrefs.SetInt("Vesper.Borderless", full ? 1 : 0);
            PlayerPrefs.Save();
        }
#endif

        public void ToggleDisplay()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            SetDisplay(!Screen.fullScreen);
#elif UNITY_WEBGL && !UNITY_EDITOR
            Screen.fullScreen = !Screen.fullScreen;
#endif
        }

        private void Update()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            Keyboard keys = Keyboard.current;
            if (keys != null && (keys.f11Key.wasPressedThisFrame ||
                (keys.altKey.isPressed && keys.enterKey.wasPressedThisFrame)))
            {
                ToggleDisplay();
                return;
            }
#endif
            if (CurrentState == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;
                Record?.Tick(ElapsedTime);
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.UpdateTimer(ElapsedTime);
                    if (playerController != null)
                    {
                        float progress = Mathf.InverseLerp(levelStartX, levelGoalX, playerController.transform.position.x);
                        UIManager.Instance.UpdateSanctumProgress(progress);
                    }
                }
            }

            bool pausePressed = false;
            bool confirmPressed = false;
            bool spacePressed = false;
            bool retryPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                pausePressed = Keyboard.current.escapeKey.wasPressedThisFrame ||
                               Keyboard.current.pKey.wasPressedThisFrame;
                confirmPressed = Keyboard.current.enterKey.wasPressedThisFrame ||
                                 Keyboard.current.numpadEnterKey.wasPressedThisFrame;
                spacePressed = Keyboard.current.spaceKey.wasPressedThisFrame;
                retryPressed = Keyboard.current.rKey.wasPressedThisFrame;
            }

            if (Gamepad.current != null)
            {
                pausePressed |= Gamepad.current.startButton.wasPressedThisFrame;
                confirmPressed |= Gamepad.current.startButton.wasPressedThisFrame ||
                                  Gamepad.current.buttonSouth.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            pausePressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            confirmPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            spacePressed = Input.GetKeyDown(KeyCode.Space);
            retryPressed = Input.GetKeyDown(KeyCode.R);
#endif

            if (CurrentState == GameState.Playing)
            {
                if (pausePressed) TogglePause();
                return;
            }
            if (CurrentState == GameState.GameOver && retryPressed)
            {
                RetryFromCheckpoint();
                return;
            }
            bool back = pausePressed;
#if ENABLE_INPUT_SYSTEM
            back |= Gamepad.current?.buttonEast.wasPressedThisFrame == true;
#endif
            UIManager.Instance?.Office?.ReadControls(confirmPressed || spacePressed, back);
        }

        GameState journalReturn;

        public void ShowJournal()
        {
            if (CurrentState != GameState.Reply) journalReturn = CurrentState;
            CurrentState = GameState.Journal;
            Time.timeScale = 0;
            UIManager.Instance.ShowOnlyPanel(CurrentState);
        }

        public void ShowReply()
        {
            if (Letters.Recovered() != Letters.Count || Campaign.CompletedLevels < Campaign.LevelCount) return;
            if (CurrentState == GameState.Victory) journalReturn = CurrentState;
            CurrentState = GameState.Reply;
            AudioManager.Instance?.PlayKnocks();
            Time.timeScale = 0;
            UIManager.Instance.ShowOnlyPanel(CurrentState);
        }

        public void Back()
        {
            switch (CurrentState)
            {
                case GameState.StoryIntro: StartGame(); break;
                case GameState.Paused: ResumeGame(); break;
                case GameState.Victory:
                case GameState.GameOver: ReturnToLevelSelect(); break;
                case GameState.Reply: ShowJournal(); break;
                case GameState.Journal:
                    CurrentState = journalReturn;
                    UIManager.Instance.ShowOnlyPanel(CurrentState);
                    break;
                case GameState.Lore:
                case GameState.Tutorial:
                case GameState.Settings:
                case GameState.LevelSelect: CloseSubScreen(); break;
            }
        }

        public void ShowTitleScreen()
        {
            subScreenOpenedFromPause = false;
            CurrentState = GameState.Title;
            Time.timeScale = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.Title);
                UIManager.Instance.SyncAudioControls();
                UIManager.Instance.UpdateBossHud(false, 0, 220, 0, 3, 1, string.Empty);
            }
            AudioManager.Instance?.PlayTitleMusic();
            CameraController.Instance?.SetBossArenaCamera(false, Vector2.zero);
        }

        public void BeginDeliveryFromTitle()
        {
            if (!hasSeenStoryIntroThisSession)
            {
                hasSeenStoryIntroThisSession = true;
                ShowStoryIntro();
            }
            else
            {
                StartGame();
            }
        }

        public void ShowLevelSelect()
        {
            if (UIManager.Instance == null || UIManager.Instance.levelSelectPanel == null)
            {
                BeginDeliveryFromTitle();
                return;
            }

            subScreenOpenedFromPause = false;
            CurrentState = GameState.LevelSelect;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayTitleMusic();
            UIManager.Instance.ShowLevelSelect();
        }

        public void EnterLevel(int level)
        {
            if (!Campaign.CanEnter(level)) return;

            if (level == 0 && level == CurrentLevel && CurrentState == GameState.LevelSelect)
            {
                BeginDeliveryFromTitle();
                return;
            }

            ChangeScene(Campaign.SceneName(level), SceneEntry.Play);
        }

        public void PracticeBoss(int level)
        {
            if (Campaign.SeenBoss(level)) ChangeScene(Campaign.SceneName(level), SceneEntry.Practice);
        }

        public void StartVigil()
        {
            if (Campaign.CompletedLevels < Campaign.LevelCount) return;
            vigilTime = 0;
            ChangeScene(Campaign.SceneName(0), SceneEntry.Vigil);
        }

        public void ContinueCampaign()
        {
            if (IsPractice) { ReturnToLevelSelect(); return; }
            if (IsVigil && CurrentState == GameState.Victory)
            {
                if (CurrentLevel + 1 < Campaign.LevelCount)
                {
                    vigilTime = ElapsedTime;
                    ChangeScene(Campaign.SceneName(CurrentLevel + 1), SceneEntry.Vigil);
                }
                else ReturnToLevelSelect();
                return;
            }
            if (CurrentState == GameState.Victory && CurrentLevel >= 0)
            {
                EnterLevel(CurrentLevel + 1);
            }
        }

        public void ShowStoryIntro()
        {
            CurrentState = GameState.StoryIntro;
            Time.timeScale = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenStoryIntro();
            }
        }

        public void ShowLoreScreen()
        {
            subScreenOpenedFromPause = false;
            CurrentState = GameState.Lore;
            Time.timeScale = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.Lore);
                UIManager.Instance.SetStorySlide(0);
            }
        }

        public void OpenTutorialFromTitle() => ShowTutorialScreen(false);
        public void OpenTutorialFromPause() => ShowTutorialScreen(true);

        public void ShowTutorialScreen(bool fromPause)
        {
            subScreenOpenedFromPause = fromPause;
            CurrentState = GameState.Tutorial;
            Time.timeScale = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.Tutorial);
            }
        }

        public void OpenSettings()
        {
            subScreenOpenedFromPause = CurrentState == GameState.Paused;
            CurrentState = GameState.Settings;
            Time.timeScale = 0f;
            UIManager.Instance?.ShowOnlyPanel(GameState.Settings);
            UIManager.Instance?.SyncAudioControls();
        }

        public void CloseSubScreen()
        {
            if (subScreenOpenedFromPause)
            {
                subScreenOpenedFromPause = false;
                CurrentState = GameState.Paused;
                Time.timeScale = 0f;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowOnlyPanel(GameState.Paused);
                    UIManager.Instance.SyncAudioControls();
                }
            }
            else
            {
                ShowTitleScreen();
            }
        }

        public void StartGame()
        {
            subScreenOpenedFromPause = false;
            playFrame = Time.frameCount;
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            CurrentLives = IsVigil ? 1 : startingLives;
            LightningAmmo = IsArenaRun ? 20 : startingLightningAmmo;
            checkpointLightningSnapshot = LightningAmmo;
            ElapsedTime = IsVigil ? vigilTime : 0;
            Record = new DeliveryRecord(playerController, CurrentLevel, !IsArenaRun);
            if (IsArenaRun)
            {
                // Use the last authored lantern so a change to an arena also updates its practice start.
                Checkpoint last = null;
                foreach (var point in Object.FindObjectsByType<Checkpoint>())
                    if (!last || last.checkpointIndex < point.checkpointIndex) last = point;
                if (last)
                {
                    CurrentRespawnPosition = last.transform.position + last.respawnOffset;
                    HighestCheckpointIndex = last.checkpointIndex;
                    playerHealth.TeleportTo(CurrentRespawnPosition);
                }
            }

            if (playerController != null)
            {
                playerController.ApplyLightTier(LightTier);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.Playing);
                UIManager.Instance.SyncAudioControls();
                UIManager.Instance.UpdateShards(CollectedShards, totalShards);
                UIManager.Instance.UpdateLives(CurrentLives, maxLives);
                UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
                UIManager.Instance.UpdateSanctumProgress(0f);
                UIManager.Instance.UpdateObjective(IsVigil ? $"VIGIL   {CurrentLevel + 1} / 3" :
                    IsPractice ? "BOSS PRACTICE" : CurrentLevel > 0 ? Campaign.Title(CurrentLevel).ToUpperInvariant() :
                    "I · COURTYARDS", string.Empty);
                UIManager.Instance.UpdateBossHud(false, 0, 220, 0, 3, 1, string.Empty);
                if (playerHealth != null)
                {
                    UIManager.Instance.UpdateHealth(playerHealth.CurrentHealth, playerHealth.maxHealth);
                }
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLevelMusic();
            }
            if (CameraController.Instance != null)
            {
                CameraController.Instance.SetBossArenaCamera(false, Vector2.zero);
            }
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                CurrentState = GameState.Paused;
                Time.timeScale = 0f;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowOnlyPanel(GameState.Paused);
                    UIManager.Instance.SyncAudioControls();
                }
            }
            else if (CurrentState == GameState.Paused)
            {
                ResumeGame();
            }
        }

        public void ResumeGame()
        {
            playFrame = Time.frameCount;
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.Playing);
                UIManager.Instance.SyncAudioControls();
            }
        }

        public void CollectShard()
        {
            CollectedShards++;
            LightningAmmo++;

            if (playerHealth != null)
            {
                playerHealth.Heal(CurrentLevel == 2 ? 4 : CurrentLevel == 1 ? 6 : 10);
            }

            if (playerController != null)
            {
                playerController.ApplyLightTier(LightTier);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateShards(CollectedShards, totalShards);
                UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
            }
        }

        public void GrantArenaLightning(int ammoGain, int healAmount)
        {
            LightningAmmo += Mathf.Max(1, ammoGain);
            if (playerHealth != null && healAmount > 0)
            {
                playerHealth.Heal(healAmount);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
                if (playerController)
                    GameFeelManager.Instance?.SpawnFloatingText(playerController.transform.position + Vector3.up*2.4f,
                        $"+{ammoGain} LIGHTNING", EclipseArt.Ice, .8f);
            }
        }

        public bool TrySpendLightningAmmo()
        {
            if (LightningAmmo <= 0)
            {
                return false;
            }

            LightningAmmo--;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
            }
            return true;
        }

        public void AddLife(int count = 1)
        {
            CurrentLives = Mathf.Clamp(CurrentLives + count, 1, maxLives);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLives(CurrentLives, maxLives);
            }
        }

        public bool ConsumeLifeAndCheckGameOver()
        {
            DeathsCount++;
            CurrentLives = Mathf.Max(0, CurrentLives - 1);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLives(CurrentLives, maxLives);
            }

            if (CurrentLives <= 0)
            {
                return true;
            }

            LightningAmmo = Mathf.Max(LightningAmmo, Mathf.Max(6, checkpointLightningSnapshot));
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
            }

            if (finalBoss != null)
            {
                finalBoss.ResetForRetry();
            }

            return false;
        }

        public void RefreshAetherLightHud()
        {
            if (UIManager.Instance == null)
            {
                return;
            }

            UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
            UIManager.Instance.UpdateLives(CurrentLives, maxLives);
        }

        public void ActivateCheckpoint(int index, Vector3 respawnPos, string checkpointName)
        {
            Record?.Split(index, ElapsedTime);
            if (index >= HighestCheckpointIndex)
            {
                HighestCheckpointIndex = index;
                CurrentRespawnPosition = respawnPos;
            }

            checkpointLightningSnapshot = Mathf.Max(checkpointLightningSnapshot, LightningAmmo);
            if (playerHealth != null)
            {
                playerHealth.Heal(CurrentLevel == 2 ? 15 : CurrentLevel == 1 ? 23 : 35);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBanner(IsVigil ? "THE VIGIL   ·   ONE LIFE" :
                    IsPractice ? "PRACTICE   ·   UNRANKED" : checkpointName.ToUpperInvariant(), 1.6f);
            }
        }

        public void TriggerGameOver()
        {
            CurrentState = GameState.GameOver;
            Time.timeScale = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.GameOver);
            }
        }

        public void RetryFromCheckpoint()
        {
            if (IsVigil) { StartVigil(); return; }
            Time.timeScale = 1f;
            playFrame = Time.frameCount;
            CurrentState = GameState.Playing;
            CurrentLives = startingLives;
            LightningAmmo = Mathf.Max(6, checkpointLightningSnapshot);

            if (playerHealth != null)
            {
                playerHealth.ReviveAtCheckpoint(CurrentRespawnPosition);
            }

            if (finalBoss != null)
            {
                finalBoss.ResetForRetry();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.Playing);
                UIManager.Instance.UpdateLives(CurrentLives, maxLives);
                UIManager.Instance.UpdateLightningAmmo(LightningAmmo, CollectedShards, totalShards);
                UIManager.Instance.ShowBanner("LANTERN REVIVE", 1.5f);
            }
        }

        public void RestartLevel()
        {
            if (IsVigil) { StartVigil(); return; }
            ChangeScene(SceneManager.GetActiveScene().name, IsPractice ? SceneEntry.Practice : SceneEntry.Play);
        }

        public void ReturnToTitle()
        {
            ChangeScene(Campaign.SceneName(0), SceneEntry.Title);
        }

        public void ReturnToLevelSelect()
        {
            ChangeScene(Campaign.SceneName(0), SceneEntry.LevelSelect);
        }

        private void ChangeScene(string scene, SceneEntry entry)
        {
            if (changingScene) return;

            changingScene = true;
            nextSceneEntry = entry;
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        public void CompleteLevel()
        {
            if (!IsPlaying)
            {
                return;
            }

            CurrentState = GameState.Victory;
            Record?.Finish(ElapsedTime);
            if (!IsArenaRun) Campaign.RecordCompletion(CurrentLevel);
            if (IsVigil && CurrentLevel == Campaign.LevelCount - 1)
            {
                int best = CourierSave.GetInt(DeliveryRecord.VigilKey);
                int ms = DeliveryRecord.Milliseconds(ElapsedTime);
                NewVigilRecord = best == 0 || ms < best;
                if (NewVigilRecord)
                {
                    CourierSave.SetInt(DeliveryRecord.VigilKey, ms);
                    CourierSave.Save();
                }
            }
            Time.timeScale = 0f;

            if (playerController != null)
            {
                playerController.ResetMotionAndTimers();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowVictory(CurrentLevel, CollectedShards, totalShards, ElapsedTime, DeathsCount);
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            ReturnToTitle();
#else
            Application.Quit();
#endif
        }
    }
}
