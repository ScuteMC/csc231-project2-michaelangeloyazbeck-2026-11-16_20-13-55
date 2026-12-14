using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using VesperTwilightCourier;

// Menu navigation uses queued device events. The result screens use deliberately synthetic saves.
// The separate movement and campaign probes check actual play.
[InitializeOnLoad]
internal static class MenuProbe
{
    const string Flag = "Vesper.Menu.InProgress";
    static readonly Stack<IEnumerator> RunStack = new();
    static int lastFrame;
    static InputSettings original;
    static float timeout;
    static Keyboard keyboard;
    static Gamepad gamepad;
    static Mouse mouse;
    static GameManager Game => GameManager.Instance;
    static UIManager View => UIManager.Instance;

    static MenuProbe()
    {
        if (SessionState.GetBool(Flag, false)) EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Flag, true);
        if (EditorSettings.enterPlayModeOptionsEnabled &&
            EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload))
            EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Finish(int exit)
    {
        EditorApplication.update -= Tick;
        if (original) InputSystem.settings = original;
        SessionState.SetBool(Flag, false);
        Time.captureFramerate = 0;
        EditorApplication.Exit(exit);
    }

    static void Tick()
    {
        if (timeout > 0 && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("MENU FAILED Unexpected exit from Play Mode");
            Finish(1);
            return;
        }
        if (!EditorApplication.isPlaying || lastFrame == Time.frameCount || !Game || !View) return;
        lastFrame = Time.frameCount;
        try
        {
            if (timeout == 0)
            {
                timeout = Time.realtimeSinceStartup + 170;
                Time.captureFramerate = 60;
                // There is no focused Game view in batch mode. Scope routing to the test process.
                Application.runInBackground = true;
                original = InputSystem.settings;
                var input = UnityEngine.Object.Instantiate(original);
                input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings = input;
                keyboard = InputSystem.AddDevice<Keyboard>();
                gamepad = InputSystem.AddDevice<Gamepad>();
                mouse = InputSystem.AddDevice<Mouse>();
                RunStack.Push(Scenario());
            }
            if (Time.realtimeSinceStartup > timeout) throw new Exception("Menu test timed out");
            while (RunStack.Count > 0)
            {
                var top = RunStack.Peek();
                if (!top.MoveNext()) { RunStack.Pop(); continue; }
                if (top.Current is IEnumerator child) RunStack.Push(child);
                else return;
            }
            Debug.Log("MENU PROBE PASSED");
            Finish(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish(1);
        }
    }

    static IEnumerator Wait(int count = 6)
    {
        for (int i = 0; i < count; ++i) yield return null;
    }

    static IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        Debug.Log($"MENU TAP {key} input={keyboard[key].isPressed} focus={EventSystem.current?.currentSelectedGameObject?.name} active={Game.CurrentState}");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return Wait(4);
    }

    static IEnumerator Press(GamepadButton key)
    {
        InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(key));
        yield return null;
        Debug.Log($"MENU PAD {key} input={gamepad[key].isPressed} focus={EventSystem.current?.currentSelectedGameObject?.name} active={Game.CurrentState}");
        InputSystem.QueueStateEvent(gamepad, new GamepadState());
        yield return Wait(4);
    }

    static IEnumerator Click(Selectable item, float along = .5f)
    {
        yield return Wait(5);
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)item.transform;
        var world = rect.TransformPoint(new Vector2(rect.rect.xMin + rect.rect.width * along, rect.rect.center.y));
        var point = RectTransformUtility.WorldToScreenPoint(View.GetComponent<Canvas>().worldCamera, world);
        Debug.Log($"MENU POINTER {item.name} at {point} size {Screen.width}x{Screen.height}");
        var hits = new List<RaycastResult>();
        var pointer = new PointerEventData(EventSystem.current) {position = point};
        EventSystem.current.RaycastAll(pointer, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Selectable>() == item,
            "Mouse hit " + (hits.Count > 0 ? hits[0].gameObject.name : "nothing") + " instead of " + item.name);
        var state = new MouseState {position = point};
        InputSystem.QueueStateEvent(mouse, state);
        yield return Wait(3);
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
        yield return Wait(2);
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
        yield return Wait(4);
        InputSystem.QueueStateEvent(mouse, new MouseState {position = new Vector2(2, 2)});
        yield return Wait(2);
    }

    static void Require(bool condition, string label)
    {
        if (!condition) throw new Exception("MENU FAILED " + label + " state=" + Game.CurrentState +
            " selected=" + EventSystem.current?.currentSelectedGameObject?.name);
    }

    static void Check(GameState state, string filename = null)
    {
        Require(Game.CurrentState == state, "Expected " + state);
        if (state != GameState.Playing)
        {
            Require(Time.timeScale == 0, "Menu clock stopped");
            Require(EventSystem.current.currentSelectedGameObject != null, "Selectable focus");
            Require(!EventSystem.current.sendNavigationEvents, "Menu owns submits");
        }
        if (filename != null) PlaytestCapture.Frame("Menu_" + filename);
    }

    // These isolated input checks stage a landing and a stationary parry.
    // Project3RouteProbe separately traverses both levels from their starts.
    static IEnumerator StampChecks()
    {
        var player = Game.playerController;
        Game.playerHealth.TeleportTo(new Vector3(5,5));
        yield return Wait(3);
        yield return Tap(Key.S);
        Require(player.IsStamping, "Keyboard stamp");
        yield return Tap(Key.X);
        Require(player.IsDashing && !player.IsStamping, "Cancel the stamp with a dash");

        var mite = UnityEngine.Object.FindObjectsByType<Bookmite>().Single(m => m.Floor == 4);
        var pool = UnityEngine.Object.FindObjectsByType<Undertow>().Single(p => p.transform.position.x < 200);
        Game.playerHealth.TeleportTo(mite.transform.position + Vector3.up * 4.25f);
        yield return Wait(3);
        Require(pool.Running && !pool.InkFrozen, "Reached a rising stack");
        int ammo = Game.LightningAmmo;
        yield return Press(GamepadButton.DpadDown);
        Require(player.IsStamping, "D-pad stamp");
        for (int i = 0; i < 20 && !mite.Broken; ++i) yield return null;
        Require(mite.Broken && pool.InkFrozen && !player.IsStamping && player.CanDash &&
            player.GetComponent<Rigidbody2D>().linearVelocity.y > 0 && Game.LightningAmmo > ammo, "Stamp rewards");
        float left = pool.SecondsLeft;
        yield return Wait(23);
        Check(GameState.Playing, "FrozenInk");
        Require(pool.SecondsLeft == left, "Ink stopped during stamp reward");
        Game.TogglePause();
        yield return Wait(12);
        Require(pool.InkFrozen && pool.SecondsLeft == left, "Pause preserved the freeze");
        Game.ResumeGame();
        yield return Wait(81);
        Require(!pool.InkFrozen && pool.Running && pool.SecondsLeft < left, "Ink resumed");
        Debug.Log("STAMP AND INK CHECKS PASSED");
    }

    static IEnumerator StarChecks()
    {
        var ray = UnityEngine.Object.FindObjectsByType<StormRay>().OrderBy(r => r.transform.position.x).First();
        Game.playerHealth.TeleportTo(new Vector3(113,3.7f));
        int hp = Game.playerHealth.CurrentHealth;
        for (int i = 0; i < 150 && !ray.Outbound; ++i) yield return null;
        Require(ray.Outbound, "First star visible");
        for (int i = 0; i < 90 && ray.Outbound; ++i) yield return null;
        Require(Game.playerHealth.CurrentHealth == hp && !ray.Returned, "First star is harmless");
        for (int i = 0; i < 240; ++i)
        {
            if (ray.Outbound && Vector2.Distance(ray.StarPosition, Game.playerController.Silk.Grip) < 2.4f) break;
            yield return null;
        }
        Require(ray.Outbound && Vector2.Distance(ray.StarPosition, Game.playerController.Silk.Grip) < 2.4f,
            "Second star arrived");
        int bolts = Game.LightningAmmo;
        yield return Press(GamepadButton.North);
        // Parry hit-stop runs on real time. Count game seconds for the return flight.
        float deadline = Game.ElapsedTime + 1.2f;
        while (!ray.Returned && Game.ElapsedTime < deadline) yield return null;
        Debug.Log($"RETURN RESULT hp={Game.playerHealth.CurrentHealth}/{hp} bolts={Game.LightningAmmo}/{bolts} returned={ray.Returned}");
        Require(ray.Returned && Game.playerHealth.CurrentHealth == hp && Game.LightningAmmo == bolts + 2,
            "Gamepad Y star return");
        Debug.Log("STORM RAY CHECKS PASSED");
    }

    static IEnumerator Scenario()
    {
        yield return Wait(22);
        Check(GameState.Title, "Title");
        PlaytestCapture.Frame("Menu_Narrow", 960, 720);
        PlaytestCapture.Frame("Menu_Wide", 1440, 600);
        yield return Click(View.titleSettingsButton);
        Check(GameState.Settings);
        yield return Click(View.effectsVolumeSlider, .67f);
        Require(Mathf.Abs(AudioManager.Instance.EffectsVolume-.67f)<.035f, "Click sets slider");
        yield return Tap(Key.Escape);
        Check(GameState.Title);
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        Check(GameState.Journal, "Clue");
        yield return Press(GamepadButton.East);
        Check(GameState.Title);
        yield return Press(GamepadButton.South);
        Check(GameState.LevelSelect, "Locked");
        Require(!View.levelButtons[1].interactable, "Archive locked for a new save");
        yield return Tap(Key.Enter);
        Check(GameState.StoryIntro, "Page1");
        Require(View.storyStepTitleText.text == "The long winter", "Only one confirm consumed");
        yield return Tap(Key.Enter);
        Check(GameState.StoryIntro, "Page2");
        yield return Press(GamepadButton.South);
        Check(GameState.StoryIntro, "Page3");
        yield return Tap(Key.Space);
        yield return Wait(20);
        Check(GameState.Playing, "Start");
        Require(Game.playerController.IsGrounded, "Menu confirm leaked into jump");
        int ammo = Game.LightningAmmo;
        yield return Click(View.hudMuteButton);
        Require(AudioManager.Instance.isMuted && Game.LightningAmmo == ammo, "HUD audio button and no unplanned shot");
        yield return Click(View.hudMuteButton);
        Require(!AudioManager.Instance.isMuted, "HUD audio unmuted");
        yield return Click(View.hudPauseButton);
        Check(GameState.Paused);
        yield return Tap(Key.Escape);
        Check(GameState.Playing);
        yield return Press(GamepadButton.Start);
        Check(GameState.Paused, "Pause");
        yield return Wait();
        Require(EventSystem.current.currentSelectedGameObject == View.resumeButton.gameObject, "Resume focus");
        float before = Game.ElapsedTime;
        yield return Press(GamepadButton.DpadDown);
        Require(EventSystem.current.currentSelectedGameObject.name == "Letters", "First pause selection");
        yield return Press(GamepadButton.South);
        Check(GameState.Journal);
        yield return Tap(Key.Escape);
        Check(GameState.Paused);
        yield return Click(View.pauseTutorialButton);
        yield return Wait();
        Check(GameState.Tutorial, "Help");
        yield return Tap(Key.RightArrow);
        yield return Tap(Key.Enter);
        Check(GameState.Tutorial, "Combat");
        yield return Tap(Key.RightArrow);
        yield return Tap(Key.Enter);
        Check(GameState.Tutorial, "New enemies");
        Require(View.tutorialPanel.GetComponentsInChildren<Text>().Any(t => t.text == "Bookmite") &&
                View.tutorialPanel.GetComponentsInChildren<Text>().Any(t => t.text == "Storm Ray"),
            "Stamp and star return guide");
        yield return Tap(Key.Escape);
        Check(GameState.Paused);
        Game.OpenSettings();
        yield return Wait();
        Check(GameState.Settings, "Options");
        float music = AudioManager.Instance.MusicVolume;
        float effects = AudioManager.Instance.EffectsVolume;
        yield return Tap(Key.LeftArrow);
        Require(AudioManager.Instance.MusicVolume < music && AudioManager.Instance.EffectsVolume == effects,
            "Independent audio sliders");
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.LeftArrow);
        Require(AudioManager.Instance.EffectsVolume < effects, "Controller adjusted effects");
        yield return Tap(Key.Escape);
        Check(GameState.Paused);
        Require(Game.ElapsedTime == before, "Paused clock");
        yield return Tap(Key.Escape);
        Check(GameState.Playing);
        for (int i = 0; i < Letters.Count; i++) Letters.Stamp(i);
        Game.TogglePause();
        Game.ShowJournal();
        yield return Wait();
        Check(GameState.Journal, "Read");
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        Game.TriggerGameOver();
        yield return Wait();
        Check(GameState.GameOver, "Out");
        yield return Tap(Key.R);
        Check(GameState.Playing);
        Game.CompleteLevel();
        yield return Wait();
        Check(GameState.Victory, "Win1");
        Require(Campaign.CompletedLevels == 1 && DeliveryRecord.Best(0) > 0, "First record written");
        yield return Tap(Key.Enter);
        yield return Wait(20);
        Check(GameState.Playing);
        Require(Game.CurrentLevel == 1, "Level two entered");
        yield return StampChecks();
        Game.CompleteLevel();
        yield return Wait();
        Check(GameState.Victory, "Win2");
        Game.ContinueCampaign();
        yield return Wait(20);
        Check(GameState.Playing);
        yield return StarChecks();
        Game.CompleteLevel();
        yield return Wait();
        Check(GameState.Victory, "Win3");
        yield return Tap(Key.Enter);
        Check(GameState.Reply, "Reply");
        yield return Tap(Key.Escape);
        Check(GameState.Journal);
        yield return Tap(Key.Escape);
        Check(GameState.Victory);
        Game.ReturnToLevelSelect();
        yield return Wait(20);
        Check(GameState.LevelSelect, "Complete");
        int record = DeliveryRecord.Best(2);
        yield return Press(GamepadButton.DpadDown);
        Require(EventSystem.current.currentSelectedGameObject.name.Contains("Hollow Sun"), "Practice focus");
        yield return Press(GamepadButton.DpadDown);
        Require(EventSystem.current.currentSelectedGameObject.name.Contains("Vigil"), "Vigil focus");
        yield return Press(GamepadButton.DpadUp);
        yield return Press(GamepadButton.South);
        yield return Wait(18);
        Require(Game.IsPractice && Game.playerController.transform.position.x > 720, "Practice spawn");
        Check(GameState.Playing, "Practice");
        Game.CompleteLevel();
        yield return Wait();
        Check(GameState.Victory, "PracticeResult");
        Require(record == DeliveryRecord.Best(2), "Practice cannot overwrite a delivery");
        Game.StartVigil();
        yield return Wait(18);
        float carried = 0;
        for (int district = 0; district < 3; ++district)
        {
            Require(Game.CurrentLevel == district && Game.IsVigil && Game.CurrentLives == 1 &&
                Game.ElapsedTime > carried && Game.HighestCheckpointIndex >= 5, "Vigil spawn and split");
            carried = Game.ElapsedTime;
            Game.CompleteLevel();
            yield return Wait();
            if (district < 2) { Game.ContinueCampaign(); yield return Wait(18); }
        }
        Check(GameState.Victory, "Vigil");
        Require(CourierSave.GetInt(DeliveryRecord.VigilKey) == DeliveryRecord.Milliseconds(carried), "Vigil time");
        Require(DeliveryRecord.Best(2) == record, "Vigil never overwrites campaign times");
        Game.ReturnToLevelSelect();
        yield return Wait(18);
        CourierOptions.ToggleEcho();
        Game.EnterLevel(0);
        yield return Wait(7);
        Require(Game.Record != null && Game.Record.HasEcho, "Race echo loaded");
        Check(GameState.Playing);
        yield return Wait(5);
        Require(GameObject.Find("Your fastest delivery") != null, "Race echo rendered");
        Game.TogglePause();
        Check(GameState.Paused);
    }
}
