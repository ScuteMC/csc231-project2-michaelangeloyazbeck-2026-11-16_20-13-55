using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VesperTwilightCourier;

public static partial class LevelBuilder
{
    private const float RoofFoundation = -9f;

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

    private static void BuildFloodgateArchive(BuiltAssets assets, Transform route, float exit)
    {
        List<PlatformFootprint> roofs = new List<PlatformFootprint>();
        PlaceRoofs(assets, route, roofs,
            ("Intake", -2, 28, 0), ("GaugeRoof", 31, 44, 1.5f), ("EastIntake", 47, 61, 3),
            ("SluiceLanding", 76, 94, 3), ("ValveWalk", 97, 112, 4.5f), ("ValveHouse", 116, 139, 5),
            ("BrokenStacks", 144, 152, 6.5f), ("StacksLedge", 157, 169, 6),
            ("ArchiveLanding", 175, 196, 5), ("ArchiveStairs", 200, 210, 6.5f),
            ("SumpApproach", 214, 227, 8), ("PumpStation", 245, 268, 8),
            ("CounterweightDeck", 272, 284, 9.4f), ("CounterweightRun", 289, 306, 8.4f),
            ("DrainWatch", 312, 330, 7.2f), ("SpillwayStart", 334, 346, 9),
            ("SpillwayLedge", 352, 363, 8.5f), ("WestMachinery", 368, 387, 9.5f),
            ("SwitchCrawl", 391, 408, 10), ("ArchiveBeaconWalk", 414, 442, 10));

        MarkSection("INTAKE", 5, 0, "SHOOT THE RELAY TO OPEN THE FLOODGATE", assets, route);
        BuildRelayGate("Intake", 17, 24, 0, assets, route);
        BuildShuttle("IntakeLift", 64, 73, 1.8f, assets, route, roofs);
        CreateCheckpoint(1, "Valve House", new Vector2(119, 5), assets, route);
        MarkSection("VALVE HOUSE", 122, 5, "RECHARGING WISPS REFILL YOUR BOLTS", assets, route);
        BuildRelayGate("Valve", 130, 136, 5, assets, route);
        CreatePlagueCaster("ValveHouseCaster", new Vector2(150, 6.5f), assets, route);
        CreatePendulumScythe("StackScythe", new Vector2(162, 12.8f), 5.2f, 37f, 2f, 0f, assets, route);
        CreateCheckpoint(2, "Archive Landing", new Vector2(180, 5), assets, route);
        MarkSection("ARCHIVE STACKS", 185, 5, "CLEAR THE STACKS AND REACH THE PUMP STATION", assets, route);
        CreatePopUpSpikes("StacksGrate", new Vector2(205, 6.5f), 2.1f, PopUpSpikes.TrapMode.TimedCycle, 0.32f, assets, route);
        BuildShuttle("SumpShuttle", 230, 242, 7.0f, assets, route, roofs);
        CreateCheckpoint(3, "Pump Station", new Vector2(251, 8), assets, route);
        BuildRelayGate("Pump", 260, 266, 8, assets, route);
        CreateGargoyle("SumpGargoyle", new Vector2(296, 12.6f), 7f, 3.4f, assets, route);
        MarkSection("SPILLWAY", 321, 7.2f, "WAIT FOR THE SCYTHES TO PASS", assets, route);
        CreateCheckpoint(4, "Spillway", new Vector2(317, 7.2f), assets, route);
        CreatePendulumScythe("SpillwayScythe", new Vector2(358, 14.5f), 4.5f, 42f, 2.5f, 1f, assets, route);
        CreatePopUpSpikes("MachineryGrate", new Vector2(379, 9.5f), 3.3f, PopUpSpikes.TrapMode.TimedCycle, 0.52f, assets, route);
        BuildRelayGate("Archive", 399, 405, 10, assets, route);
        CreatePlagueCaster("ArchiveCaster", new Vector2(420, 10), assets, route);
        FinishRoute(assets, route, roofs, exit, 10, 443, new Color(0.50f, 0.95f, 0.85f));
    }

    private static void BuildEclipseCrown(BuiltAssets assets, Transform route, float exit)
    {
        List<PlatformFootprint> roofs = new List<PlatformFootprint>();
        PlaceRoofs(assets, route, roofs,
            ("WindwardWalk", -2, 23, 0), ("TrainingBasin", 24, 38, -1.5f), ("TrainingLedge", 40, 55, 0.8f),
            ("SpiresLanding", 86, 107, 1), ("GlassStairs", 111, 125, 2.5f), ("BrokenSpire", 130, 140, 4.2f),
            ("Aerie", 168, 187, 4.5f), ("WestAerie", 191, 202, 6), ("AscentWalk", 207, 222, 7.4f),
            ("Windbreak", 251, 268, 7.8f), ("CrownWall", 272, 288, 9.3f), ("WardEntry", 293, 320, 11),
            ("WardLanding", 352, 373, 10.8f), ("StormSpire", 378, 390, 12.2f), ("CrownSwitch", 395, 417, 13),
            ("DawnBridge", 449, 475, 12.9f));

        MarkSection("WINDWARD WALK", 5, 0, "GLIDE INSIDE THE WIND TO RIDE IT", assets, route);
        CreateWind("PracticeTailwind", 21, 43, -1, 5.5f, 4f, assets, route);
        MarkSection("OUTER SPIRES", 46, 0.8f, "HOLD GLIDE THROUGH THE FULL CROSSING", assets, route);
        CreateWind("SpiresTailwind", 53, 88, -1.5f, 6.6f, 7f, assets, route);
        CreateCheckpoint(1, "Outer Spires", new Vector2(91, 1), assets, route);
        CreatePopUpSpikes("GlassGrate", new Vector2(118, 2.5f), 2.7f, PopUpSpikes.TrapMode.TimedCycle, 0.4f, assets, route);
        CreateWind("AerieTailwind", 138, 170, 2.5f, 10, 7.5f, assets, route);
        CreateGargoyle("SpiresGargoyle", new Vector2(169, 8), 6.3f, 3.5f, assets, route);
        CreateCheckpoint(2, "Aerie", new Vector2(177, 4.5f), assets, route);
        MarkSection("THE AERIE", 181, 4.5f, "HEADWIND SLOWS YOUR GLIDE", assets, route);
        CreateWind("AerieHeadwind", 185, 203, 4f, 9f, -4f, assets, route);
        CreatePendulumScythe("AerieScythe", new Vector2(211, 14f), 4.6f, 36f, 2.3f, 0.4f, assets, route);
        CreateWind("WindbreakCrossing", 220, 253, 6.1f, 14, 7f, assets, route);
        CreatePlagueCaster("WindbreakCaster", new Vector2(261, 7.8f), assets, route);
        CreatePopUpSpikes("CrownGateSpikes", new Vector2(281, 9.3f), 2.9f, PopUpSpikes.TrapMode.TimedCycle, 0.75f, assets, route);
        CreateCheckpoint(3, "Crown Ward", new Vector2(297, 11), assets, route);
        MarkSection("CROWN WARD", 299, 11, "SHOOT THE RELAY TO START THE WIND", assets, route);
        GameObject wardWind = CreateWind("WardTailwind", 318, 354, 9.3f, 17, 8f, assets, route);
        BuildRelayGate("Ward", 307, 317, 11, assets, route, wardWind);
        CreateCheckpoint(4, "Storm Spire", new Vector2(357, 10.8f), assets, route);
        CreateSentinel("CrownSentry", new Vector2(366, 11.8f), -3f, 3f, 3.5f, assets, route);
        CreatePendulumScythe("CrownScythe", new Vector2(385, 19f), 5.1f, 44f, 2.7f, 1f, assets, route);
        MarkSection("DAWN BRIDGE", 397, 13, "CHARGE THE RELAY. GLIDE TO THE BEACON.", assets, route);
        GameObject dawnWind = CreateWind("DawnTailwind", 415, 451, 10.8f, 19.5f, 8f, assets, route);
        BuildRelayGate("Dawn", 405, 413, 13, assets, route, dawnWind);
        CreateGargoyle("DawnGargoyle", new Vector2(453, 16), 7f, 4.2f, assets, route);
        FinishRoute(assets, route, roofs, exit, 12.9f, 476, new Color(0.94f, 0.68f, 1f));
    }

    private static void PlaceRoofs(BuiltAssets assets, Transform route, List<PlatformFootprint> footprints,
        params (string name, float start, float end, float top)[] roofs)
    {
        for (int i = 0; i < roofs.Length; i++)
        {
            var roof = roofs[i];
            CreateGroundedPlatform(roof.name, roof.start, roof.end, roof.top, RoofFoundation, assets, route, footprints);
            CreateShard(i + 1, new Vector2(Mathf.Lerp(roof.start, roof.end, 0.7f), roof.top + 1.2f), assets, route);
        }
    }

    private static void MarkSection(string label, float x, float y, string hint, BuiltAssets assets, Transform route)
    {
        CreateStreetLamp(label + " Lantern", new Vector2(x, y), assets, route);
        CreateDistrictArch(label + " Arch", new Vector2(x + 1.2f, y), assets, route);
        CreateTutorialTrigger(label + " Instructions", new Vector2(x, y + 1.5f), new Vector2(3f, 4f),
            hint, label, string.Empty, route);
    }

    private static void BuildShuttle(string name, float start, float end, float y, BuiltAssets assets,
        Transform route, List<PlatformFootprint> footprints)
    {
        CreateMovingPlatform(name, new Vector3(start, y), new Vector3(end, y), 4f, 0.85f, 2.8f, 0.85f, 0f,
            false, RoofFoundation, assets, route, footprints);
    }

    private static void BuildRelayGate(string name, float relayX, float gateX, float floorY, BuiltAssets assets,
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
        CreateArenaAmmoSpawner(name + " Recharge Wisp", new Vector2(relayX - 4.0f, floorY + 1.1f), assets, route);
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

    private static void FinishRoute(BuiltAssets assets, Transform route, List<PlatformFootprint> roofs, float exit,
        float exitY, float endWall, Color beaconColor)
    {
        CreateWaterCanal(-14, endWall + 18, -4.6f, assets, route);
        CreateBoundaryWall("LeftWorldWall", new Vector2(-2.5f, 10), new Vector2(1, 44), route);
        CreateBoundaryWall("RightWorldWall", new Vector2(endWall, 10), new Vector2(1, 44), route);
        CreateAbyssKillzone(new Vector2(endWall * 0.5f, -11.5f), new Vector2(endWall + 40, 4), route);
        LevelGoal goal = CreateLevelGoal(new Vector2(exit, exitY), assets, route);
        goal.isLockedByBoss = false;
        goal.eclipseSealVisual.SetActive(false);
        goal.GetComponent<SpriteRenderer>().color = beaconColor;
        ValidateNoPlatformOverlaps(roofs);
    }
}
