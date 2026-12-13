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
        LevelSelect
    }

    /// <summary>
    /// Coordinates game states (Title, StoryIntro, Lore, Tutorial, Playing, Paused, GameOver, Victory),
    /// shard progression, Sanctum Beacon progress tracking, checkpoints, timer, and scene flow.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private enum SceneEntry { Title, LevelSelect, Play }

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
        public int CurrentLevel => Campaign.FindLevel(SceneManager.GetActiveScene().name);
        public int CollectedShards { get; private set; }
        public int CurrentLives { get; private set; } = 3;
        public int LightningAmmo { get; private set; } = 3;
        public int AetherFlashCharges => LightningAmmo;
        public int LightTier => CollectedShards >= 18 ? 3 : CollectedShards >= 12 ? 2 : CollectedShards >= 5 ? 1 : 0;
        public bool HasCrownBreakerPower => CollectedShards >= 18;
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

            if (CurrentState == GameState.Title && confirmPressed)
            {
                ShowLevelSelect();
                return;
            }

            if (CurrentState == GameState.StoryIntro)
            {
                if (confirmPressed || spacePressed)
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.AdvanceStoryIntro();
                    }
                    else
                    {
                        StartGame();
                    }
                    return;
                }

                if (pausePressed)
                {
                    StartGame();
                    return;
                }
            }

            if (pausePressed && (CurrentState == GameState.Lore ||
                                 CurrentState == GameState.Tutorial ||
                                 CurrentState == GameState.Settings ||
                                 CurrentState == GameState.LevelSelect))
            {
                CloseSubScreen();
                return;
            }

            if (CurrentState == GameState.GameOver)
            {
                if (confirmPressed || retryPressed)
                {
                    RetryFromCheckpoint();
                    return;
                }
            }

            if (CurrentState == GameState.Victory && confirmPressed)
            {
                if (CurrentLevel >= 0 && Campaign.CanEnter(CurrentLevel + 1))
                    ContinueCampaign();
                else
                    RestartLevel();
                return;
            }

            if (pausePressed && (CurrentState == GameState.Playing || CurrentState == GameState.Paused))
            {
                TogglePause();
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
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLevelMusic();
            }
            if (CameraController.Instance != null)
            {
                CameraController.Instance.SetBossArenaCamera(false, Vector2.zero);
            }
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

        public void ContinueCampaign()
        {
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
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            CurrentLives = startingLives;
            LightningAmmo = startingLightningAmmo;
            checkpointLightningSnapshot = startingLightningAmmo;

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
                UIManager.Instance.UpdateObjective(CurrentLevel > 0 ? Campaign.Title(CurrentLevel).ToUpperInvariant() :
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
                playerHealth.Heal(10);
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
            if (index >= HighestCheckpointIndex)
            {
                HighestCheckpointIndex = index;
                CurrentRespawnPosition = respawnPos;
            }

            checkpointLightningSnapshot = Mathf.Max(checkpointLightningSnapshot, LightningAmmo);
            if (playerHealth != null)
            {
                playerHealth.Heal(35);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBanner("CHECKPOINT", 1.5f);
            }
        }

        public void TriggerGameOver()
        {
            DeathsCount++;
            CurrentState = GameState.GameOver;
            Time.timeScale = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowOnlyPanel(GameState.GameOver);
            }
        }

        public void RetryFromCheckpoint()
        {
            Time.timeScale = 1f;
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
            ChangeScene(SceneManager.GetActiveScene().name, SceneEntry.Play);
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
            Campaign.RecordCompletion(CurrentLevel);
            Time.timeScale = 1f;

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
