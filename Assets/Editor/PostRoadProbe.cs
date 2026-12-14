using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VesperTwilightCourier;

// Isolated movement tests. Each setup starts from a walkable roof, without a velocity or a jump grant.
[InitializeOnLoad]
internal static class PostRoadProbe
{
    const string Active = "Vesper.Test.RoadActive";
    static readonly Vector2[] Starts =
    {
        new(25.95f, 3), new(113.65f, 6), new(221.25f, 8.4f),
        new(39.5f, 1.5f), new(195.85f, 15), new(273.75f, 18),
        new(78.9f, .4f), new(298.5f, 6), new(444.2f, 20)
    };
    static int lastFrame, slot, samples, count, failures;
    static bool started, swinging, recorded, pauseTested, stitched;
    static float startedAt, unhooked = -1, closest, launchAngle;
    static Vector2 near;
    static int fps;
    static float bound;
    static bool Shots => Environment.GetCommandLineArgs().Contains("-postShots");

    static PostRoadProbe()
    {
        if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Tests need batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Active, true);
        if (EditorSettings.enterPlayModeOptionsEnabled &&
            EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload))
            EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Finish(int code)
    {
        SessionState.SetBool(Active, false);
        EditorApplication.update -= Tick;
        Time.captureFramerate = 0;
        PlayerController.DemoInputOverrideActive = PlayerController.DemoSilkHeld = false;
        EditorApplication.Exit(code);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        try { Step(); }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }

    static void Step()
    {
        if (fps == 0)
        {
            var args = Environment.GetCommandLineArgs();
            fps = args.Contains("-slowFrames") ? 30 : args.Contains("-fastFrames") ? 120 : 50;
            Time.captureFramerate = fps;
            Application.targetFrameRate = -1;
            bound = Time.realtimeSinceStartup + 180;
            CourierSave.SetInt("Vesper_CompletedLevels", 3);
            CourierSave.SetInt("Vesper.Letters", 0);
        }
        if (Time.realtimeSinceStartup > bound) throw new Exception("Road timeout");
        var game = GameManager.Instance;
        if (!game || game.CurrentLevel != slot / 3 || !game.playerController || !game.playerController.Silk) return;
        var player = game.playerController;
        var silk = player.Silk;
        var letter = Letters.All[slot];
        var body = player.GetComponent<Rigidbody2D>();
        if (game.CurrentState == GameState.Title) game.StartGame();
        if (!game.IsPlaying) throw new Exception("Unplanned state " + game.CurrentState);
        if (!started)
        {
            PlayerController.DemoInputOverrideActive = true;
            player.ResetMotionAndTimers();
            game.playerHealth.TeleportTo((Vector3)Starts[slot] + Vector3.up * .04f);
            PlayerController.DemoMoveX = 1;
            PlayerController.DemoGlideHeld = PlayerController.DemoSilkHeld = false;
            startedAt = game.ElapsedTime;
            unhooked = -1;
            launchAngle = 0;
            closest = 1000;
            count = samples = 0;
            started = true;
            recorded = false;
            return;
        }

        float elapsed = game.ElapsedTime - startedAt;
        Vector2 grip = silk.Grip;
        if (swinging && !silk.Attached)
        {
            unhooked = elapsed;
            Debug.Log($"POST {slot+1} released {launchAngle:F2} at {grip} v={body.linearVelocity}");
        }
        if (!swinging && silk.Attached)
        {
            count++;
            Debug.Log($"POST {slot+1} caught {count} at {grip}");
        }
        swinging = silk.Attached;
        if (swinging)
        {
            // The Bindery hunter can intercept the first arc. Time a standard parry under it.
            if (slot == 5 && grip.x > 276.8f && !stitched)
            {
                stitched = true;
                player.GetComponent<ShadowStitch>().Weave();
            }
            launchAngle = silk.Angle;
            if (slot == 0 && !pauseTested)
            {
                game.TogglePause();
                if (!silk.Attached || Time.timeScale != 0) throw new Exception("Cloak not paused");
                game.ResumeGame();
                pauseTested = true;
            }
            if (Shots && silk.Angle > -.36f && !recorded)
            {
                recorded = true;
                PlaytestCapture.Frame("Post_Hook_" + slot);
            }
        }
        PlayerController.DemoSilkHeld = elapsed > .04f && (unhooked < 0 || elapsed - unhooked > .14f);
        PlayerController.DemoGlideHeld = !swinging && unhooked > 0 && body.linearVelocity.y <= .5f;

        float distance = Vector2.Distance(grip, letter.Address);
        if (distance < closest) { closest = distance; near = grip; }
        if (Letters.Found(slot))
        {
            if (samples++ < fps / 6) return;
            if (Shots) PlaytestCapture.Frame("Post_Pickup_" + slot);
        }
        else if (elapsed < 5 && grip.x < letter.Address.x + 2 && grip.y >= Starts[slot].y - 3) return;

        bool ok = Letters.Found(slot) && count == letter.Rings.Length;
        if (!ok) failures++;
        Debug.Log($"POST {(ok ? "PASS" : "FAIL")} #{slot+1} t={elapsed:F2} rings={count} nearest={closest:F2} at {near}, target={letter.Address}, end={grip}");
        slot++;
        if (slot == Starts.Length)
        {
            if (Letters.Recovered() != 9 || Letters.Stamp(0)) failures++;
            Debug.Log($"POST RESULT fps={fps} failures={failures} letters={Letters.Recovered()} mask={Letters.Mask}");
            Finish(failures == 0 ? 0 : 1);
            return;
        }
        PlayerController.DemoSilkHeld = false;
        swinging = started = false;
        if (slot % 3 == 0) game.EnterLevel(slot / 3);
    }
}
