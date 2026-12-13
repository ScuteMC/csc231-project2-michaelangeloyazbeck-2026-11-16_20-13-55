using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VesperTwilightCourier;

public static partial class LevelBuilder
{
    private const float ArchiveFloor = 37f;
    private const float ArchiveBeaconX = 574f;
    private const float CrownBeaconX = 760f;

    [MenuItem("Vesper/Build Campaign Scenes")]
    public static void BuildCampaignScenes()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        BuiltAssets assets = LoadAndCreateAssets(createGameplayAssets: false);
        BuildCampaignScene(assets, 1);
        BuildCampaignScene(assets, 2);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        TutorialTrigger onboarding = GameObject.Find("Tut_1_Controls")?.GetComponent<TutorialTrigger>();
        if (onboarding != null)
        {
            onboarding.tutorialMessage = CourtyardControls;
        }
        foreach (var lesson in Object.FindObjectsByType<TutorialTrigger>(FindObjectsSortMode.None))
        {
            lesson.tutorialMessage = lesson.name switch
            {
                "Tut_3_Updraft" => "HOLD GLIDE IN STEAM TO RISE",
                "Tut_4_Spikes" => "Q / Y JUST BEFORE A HIT  ·  PARRY FOR BOLTS",
                "Tut_5_Sentinels" => "E OR CLICK  ·  FIRE STORM-LIGHTNING",
                "Tut_6_Zone4" => "THE BELLS STILL CALL FOR A COURIER",
                "Tut_7_Zone5" => "SAVE BOLTS FOR MALAKOR’S WARD",
                "Tut_8_Zone6" => "BREAK HIS WARD  ·  STRIKE WHEN STUNNED",
                _ => lesson.tutorialMessage
            };
        }
        RebuildMenus(assets, scene);
    }

    private const string CourtyardControls = "MOVE A/D  ·  JUMP SPACE  ·  GLIDE SHIFT";

    private static string CampaignScenePath(int level) => $"Assets/Scenes/{Campaign.SceneName(level)}.unity";

    private static void RefreshCampaignBuildSettings()
    {
        EditorBuildSettings.scenes = Enumerable.Range(0, Campaign.LevelCount)
            .Select(CampaignScenePath)
            .Where(File.Exists)
            .Select(path => new EditorBuildSettingsScene(path, true))
            .ToArray();
    }

    private static string[] EnabledBuildScenes() => EditorBuildSettings.scenes
        .Where(scene => scene.enabled)
        .Select(scene => scene.path)
        .ToArray();

    private static void MarkSection(string label, float x, float y, string hint, BuiltAssets assets, Transform route)
    {
        CreateStreetLamp(label + " Lantern", new Vector2(x, y), assets, route);
        CreateDistrictArch(label + " Arch", new Vector2(x + 1.2f, y), assets, route);
        CreateTutorialTrigger(label + " Instructions", new Vector2(x, y + 1.5f), new Vector2(3f, 6.4f),
            hint, label, string.Empty, route);
    }

    private static void PlaceLantern(int index, string label, float x, float y, BuiltAssets assets, Transform route)
    {
        CreateCheckpoint(index, label, new Vector2(x, y), assets, route, triggerHeight: 7.2f);
    }

    private static StormRelay BuildRelayGate(string name, float relayX, float gateX, float floorY, BuiltAssets assets,
        Transform route, GameObject current = null)
    {
        GameObject gate = new GameObject(name + " Floodgate");
        gate.transform.SetParent(route, false);
        gate.transform.position = new Vector3(gateX, floorY + 7f);
        gate.AddComponent<BoxCollider2D>().size = new Vector2(1.6f, 14f);
        SpriteRenderer grate = gate.AddComponent<SpriteRenderer>();
        grate.sprite = assets.propIronChain;
        grate.drawMode = SpriteDrawMode.Tiled;
        grate.size = new Vector2(1.6f, 14f);
        grate.color = new Color(0.85f, 0.56f, 0.81f);
        grate.sortingOrder = 3;

        GameObject target = new GameObject(name + " Storm Relay");
        target.transform.SetParent(route, false);
        target.transform.position = new Vector3(relayX, floorY + 1.15f);
        CircleCollider2D receiver = target.AddComponent<CircleCollider2D>();
        receiver.isTrigger = true;
        receiver.radius = 0.7f;
        SpriteRenderer seal = target.AddComponent<SpriteRenderer>();
        seal.sprite = assets.propEclipseSeal;
        seal.sortingOrder = 6;
        StormRelay relay = target.AddComponent<StormRelay>();
        relay.gate = gate;
        relay.poweredCurrent = current;
        relay.message = current != null ? "RELAY CHARGED  ·  WIND OPEN" : "RELAY CHARGED  ·  GATE OPEN";
        if (current != null) current.SetActive(false);
        CreateArenaAmmoSpawner(name + " Recharge Wisp", new Vector2(relayX - (gateX-relayX>20 ? -4 : 4), floorY + 1.1f), assets, route);
        return relay;
    }

    private static GameObject CreateWind(string name, float left, float right, float bottom, float top, float speed,
        BuiltAssets assets, Transform route)
    {
        GameObject wind = new GameObject(name);
        wind.transform.SetParent(route, false);
        wind.transform.position = new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f);
        BoxCollider2D bounds = wind.AddComponent<BoxCollider2D>();
        bounds.isTrigger = true;
        bounds.size = new Vector2(right - left, top - bottom);
        wind.AddComponent<GlideCurrent>().horizontalSpeed = speed;

        Color color = speed > 0f ? new Color(0.48f, 0.96f, 1f, 0.78f) : new Color(1f, 0.70f, 0.38f, 0.72f);
        ParticleSystem streams = CreateLoopingTrailParticles(name + " Wind Streaks", wind.transform, Vector3.zero,
            assets.particleMaterial, color, Color.white, 2, enableRibbons: false, noiseStrength: 0.35f);
        var shape = streams.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(bounds.size.x * 0.92f, bounds.size.y * 0.78f, 0.02f);
        var main = streams.main;
        main.startSpeed = 0f;
        main.startLifetime = 1.35f;
        var drift = streams.velocityOverLifetime;
        drift.enabled = true;
        drift.x = speed * 1.4f;
        drift.y = 0f;
        drift.z = 0f;
        ParticleSystemRenderer streaks = streams.GetComponent<ParticleSystemRenderer>();
        streaks.renderMode = ParticleSystemRenderMode.Stretch;
        streaks.velocityScale = 0.25f;
        streaks.lengthScale = 2.2f;
        return wind;
    }

    private static LevelGoal FinishRoute(BuiltAssets assets, Transform route, List<PlatformFootprint> roofs, float exit,
        float exitY, float endWall, Color beaconColor)
    {
        if (exit == ArchiveBeaconX) CreateWaterCanal(-14, endWall + 18, -4.6f, assets, route);
        CreateBoundaryWall("LeftWorldWall", new Vector2(-2.5f, 25), new Vector2(1, 92), route);
        CreateBoundaryWall("RightWorldWall", new Vector2(endWall, 25), new Vector2(1, 92), route);
        CreateAbyssKillzone(new Vector2(endWall * 0.5f, -11.5f), new Vector2(endWall + 40, 4), route);
        LevelGoal goal = CreateLevelGoal(new Vector2(exit, exitY), assets, route);
        goal.isLockedByBoss = false;
        goal.eclipseSealVisual.SetActive(false);
        goal.GetComponent<SpriteRenderer>().color = beaconColor;
        ValidateNoPlatformOverlaps(roofs);
        return goal;
    }

    private static void AddCrownDawn(LevelGoal beacon, Camera camera, Light2D sceneLight, BuiltAssets assets)
    {
        GameObject glow = new GameObject("Dawn Horizon");
        glow.transform.SetParent(camera.transform, false);
        glow.transform.localPosition = new Vector3(0f, -5.5f, 10f);
        SpriteRenderer horizon = glow.AddComponent<SpriteRenderer>();
        horizon.sprite = assets.softParticleSprite;
        Vector2 spriteSize = horizon.sprite.bounds.size;
        glow.transform.localScale = new Vector3(46f / spriteSize.x, 20f / spriteSize.y, 1f);
        horizon.sortingOrder = -22;
        horizon.color = new Color(1f, 0.61f, 0.29f, 0f);

        DawnEnding dawn = beacon.gameObject.AddComponent<DawnEnding>();
        dawn.horizonGlow = horizon;
        dawn.sceneLight = sceneLight;
        beacon.dawnEnding = dawn;
    }
}
