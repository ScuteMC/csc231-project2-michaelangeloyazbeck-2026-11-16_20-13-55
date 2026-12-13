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
    private const float RoofFoundation = -9f;
    private const float ArchiveBeaconX = 925f;
    private const float CrownBeaconX = 950f;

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
            ("SwitchCrawl", 391, 408, 10), ("ReliefWalk", 414, 442, 10),
            ("PressureYard", 447, 466, 11), ("BrokenConduit", 471, 483, 12.5f),
            ("FarConduit", 503, 522, 11.5f), ("TurbineShelf", 526, 543, 13), ("TurbineDeck", 549, 573, 12),
            ("ValveBridge", 578, 590, 13.5f), ("Regulator", 596, 617, 14.6f),
            ("DrainPipe", 639, 657, 14.1f), ("OverflowWalk", 663, 678, 15.3f),
            ("SiltRamp", 683, 704, 13.8f), ("FallenStacks", 711, 725, 12.9f), ("SiltDock", 730, 754, 12),
            ("WestLock", 760, 782, 13), ("GateTrestle", 789, 803, 14.5f), ("Drainhold", 810, 834, 15),
            ("SluiceVault", 840, 861, 16), ("LastSluice", 867, 880, 14.8f), ("SpillwayRoof", 887, 904, 15.5f),
            ("ArchiveBeaconRoof", 910, 935, 16.2f));

        MarkSection("INTAKE", 5, 0, "SHOOT THE RELAY TO OPEN THE FLOODGATE", assets, route);
        BuildRelayGate("Intake", 17, 24, 0, assets, route);
        BuildShuttle("IntakeLift", 64, 73, 1.8f, assets, route, roofs);
        PlaceLantern(1, "Valve House", 119, 5, assets, route);
        MarkSection("VALVE HOUSE", 122, 5, "RECHARGING WISPS REFILL YOUR BOLTS", assets, route);
        BuildRelayGate("Valve", 130, 136, 5, assets, route);
        CreatePlagueCaster("ValveHouseCaster", new Vector2(150, 6.5f), assets, route);
        CreatePendulumScythe("StackScythe", new Vector2(162, 12.8f), 5.2f, 37f, 2f, 0f, assets, route);
        PlaceLantern(2, "Archive Landing", 180, 5, assets, route);
        MarkSection("ARCHIVE STACKS", 185, 5, "CLEAR THE STACKS AND REACH THE PUMP STATION", assets, route);
        CreatePopUpSpikes("StacksGrate", new Vector2(205, 6.5f), 2.1f, PopUpSpikes.TrapMode.TimedCycle, 0.32f, assets, route);
        BuildShuttle("SumpShuttle", 230, 242, 7.0f, assets, route, roofs);
        PlaceLantern(3, "Pump Station", 251, 8, assets, route);
        BuildRelayGate("Pump", 260, 266, 8, assets, route);
        CreateGargoyle("SumpGargoyle", new Vector2(296, 12.6f), 7f, 3.4f, assets, route);
        MarkSection("SPILLWAY", 321, 7.2f, "WAIT FOR THE SCYTHES TO PASS", assets, route);
        PlaceLantern(4, "Spillway", 317, 7.2f, assets, route);
        CreatePendulumScythe("SpillwayScythe", new Vector2(358, 14.5f), 4.5f, 42f, 2.5f, 1f, assets, route);
        CreatePopUpSpikes("MachineryGrate", new Vector2(379, 9.5f), 3.3f, PopUpSpikes.TrapMode.TimedCycle, 0.52f, assets, route);
        BuildRelayGate("Archive", 402.5f, 405, 10, assets, route);
        CreatePlagueCaster("ArchiveCaster", new Vector2(420, 10), assets, route);

        PlaceLantern(5, "Pressure Yard", 432, 10, assets, route);
        MarkSection("PRESSURE YARD", 453, 11, "TAKE THE SHUTTLE OVER THE CONDUIT", assets, route);
        CreatePopUpSpikes("PressureYardGrate", new Vector2(462, 11), 2.4f, PopUpSpikes.TrapMode.TimedCycle, 0.14f, assets, route);
        BuildShuttle("ConduitShuttle", 486, 500, 11.5f, assets, route, roofs);
        PlaceLantern(6, "Turbine Bay", 512, 11.5f, assets, route);
        CreatePendulumScythe("TurbineScythe", new Vector2(536, 19.1f), 4.8f, 41f, 2.4f, 0.5f, assets, route);
        BuildRelayGate("Turbine", 562, 570, 12, assets, route);
        CreatePlagueCaster("RegulatorCaster", new Vector2(605, 14.6f), assets, route);
        CreateRooftopUpdraft("RegulatorVent", new Vector2(613, 14.6f), 2.7f, 5.8f, 7.8f, assets, route);
        BuildShuttle("RegulatorLift", 620, 636, 13.6f, assets, route, roofs);
        PlaceLantern(7, "Overflow", 650, 14.1f, assets, route);
        MarkSection("OVERFLOW", 653, 14.1f, "GLIDE OVER THE OVERFLOW STACKS", assets, route);
        CreateGargoyle("OverflowGargoyle", new Vector2(695, 18), 8f, 3.6f, assets, route);
        CreatePendulumScythe("SiltScythe", new Vector2(717, 18.7f), 4.7f, 42f, 2.7f, 0.7f, assets, route);
        BuildRelayGate("West Lock", 769, 779, 13, assets, route);
        PlaceLantern(8, "Drainhold", 816, 15, assets, route);
        MarkSection("SLUICE VAULT", 821, 15, "OPEN THE LAST GATE TO THE BEACON", assets, route);
        CreatePopUpSpikes("VaultGrate", new Vector2(848, 16), 2.9f, PopUpSpikes.TrapMode.TimedCycle, 0.55f, assets, route);
        BuildRelayGate("Vault", 853, 859, 16, assets, route);
        CreateSentinel("FinalSluiceSentinel", new Vector2(895, 16.5f), -4f, 4f, 3.2f, assets, route);
        MarkSection("BRASS WATCH", 78, 3, "JUMP THE RAY  ·  SHOOT WHEN BLUE", assets, route);
        Keeper(90, 3, 2, false, assets, route);
        Keeper(222, 8, 3, false, assets, route);
        Keeper(301, 8.4f, 3, false, assets, route);
        Keeper(382, 9.5f, 3, false, assets, route);
        Keeper(538, 13, 4, false, assets, route);
        Keeper(608, 14.6f, 4, false, assets, route);
        Keeper(699, 13.8f, 4, false, assets, route);
        Keeper(749, 12, 4, false, assets, route);
        Keeper(830, 15, 5, false, assets, route);
        Keeper(900, 15.5f, 5, false, assets, route);
        CreateSentinel("Intake Bailiff", new Vector2(54, 4), -4, 4, 3.1f, assets, route);
        CreateGargoyle("Stack Watch", new Vector2(201, 11), 6, 3.7f, assets, route);
        CreatePlagueCaster("Pressure Scribe", new Vector2(477, 12.5f), assets, route);
        CreatePopUpSpikes("Pipe Teeth", new Vector2(671, 15.3f), 3, PopUpSpikes.TrapMode.TimedCycle, .12f, assets, route);
        CreatePendulumScythe("Lock Blade", new Vector2(796, 20.9f), 5, 42, 2.6f, .7f, assets, route);
        CreateGargoyle("Vault Keeper", new Vector2(875, 19), 7, 4, assets, route);
        MarkSection("THE LEDGER", 339, 9, "EVERY PAGE BEARS A COURIER’S NAME", assets, route);
        MarkSection("THE LAST ENTRY", 585, 13.5f, "VESPER  ·  ONE FLAME DUE AT THE CROWN", assets, route);
        MarkSection("REVERSE FLOW", 735, 12, "TURN THE WIND AGAINST THE CROWN", assets, route);
        FinishRoute(assets, route, roofs, exit, 16.2f, 936, new Color(0.50f, 0.95f, 0.85f));
    }

    private static LevelGoal BuildEclipseCrown(BuiltAssets assets, Transform route, float exit)
    {
        List<PlatformFootprint> roofs = new List<PlatformFootprint>();
        PlaceRoofs(assets, route, roofs,
            ("WindwardWalk", -2, 23, 0), ("TrainingBasin", 23.1f, 38.6f, -1.5f),
            ("TrainingStair", 38.6f, 40.8f, -0.4f), ("TrainingLedge", 40.8f, 55, 0.8f),
            ("SpiresLanding", 86, 107, 1), ("GlassStairs", 111, 125, 2.5f), ("BrokenSpire", 130, 140, 4.2f),
            ("Aerie", 168, 187, 4.5f), ("WestAerie", 191, 202, 6), ("AscentWalk", 207, 222, 7.4f),
            ("Windbreak", 251, 268, 7.8f), ("CrownWall", 272, 288, 9.3f), ("WardEntry", 293, 320, 11),
            ("WardLanding", 352, 373, 10.8f), ("StormSpire", 378, 390, 12.2f), ("CrownSwitch", 395, 417, 13),
            ("CrownApproach", 449, 475, 12.9f), ("BelfryStair", 481, 495, 14.3f),
            ("HighBell", 501, 515, 15.5f), ("GlassCanopy", 543, 563, 16.1f),
            ("CrosswindStep", 567, 581, 17.4f), ("NarrowBell", 587, 598, 18.5f),
            ("AshLedge", 624, 643, 18.1f), ("SpiralWall", 649, 665, 19.3f), ("MoonwardRoof", 670, 689, 20),
            ("OldWardenRail", 718, 733, 19.4f), ("MarchRoof", 739, 752, 21), ("CrownPerch", 757, 775, 22),
            ("UnlitDuct", 808, 827, 22), ("TempestLookout", 833, 846, 23.5f), ("WindwardSeal", 852, 870, 24.6f),
            ("CrownAltar", 908, 960, 24.4f));

        MarkSection("WINDWARD WALK", 5, 0, "GLIDE INSIDE THE WIND TO RIDE IT", assets, route);
        CreateWind("PracticeTailwind", 21, 43, -1, 5.5f, 4f, assets, route);
        MarkSection("OUTER SPIRES", 46, 0.8f, "HOLD GLIDE THROUGH THE FULL CROSSING", assets, route);
        CreateWind("SpiresTailwind", 53, 88, -1.5f, 6.6f, 7f, assets, route);
        PlaceLantern(1, "Outer Spires", 91, 1, assets, route);
        CreatePopUpSpikes("GlassGrate", new Vector2(118, 2.5f), 2.7f, PopUpSpikes.TrapMode.TimedCycle, 0.4f, assets, route);
        CreateWind("AerieTailwind", 138, 170, 2.5f, 10, 7.5f, assets, route);
        CreateGargoyle("SpiresGargoyle", new Vector2(169, 8), 6.3f, 3.5f, assets, route);
        PlaceLantern(2, "Aerie", 177, 4.5f, assets, route);
        MarkSection("THE AERIE", 181, 4.5f, "HEADWIND SLOWS YOUR GLIDE", assets, route);
        CreateWind("AerieHeadwind", 185, 203, 4f, 9f, -4f, assets, route);
        CreatePendulumScythe("AerieScythe", new Vector2(211, 14f), 4.6f, 36f, 2.3f, 0.4f, assets, route);
        CreateWind("WindbreakCrossing", 220, 253, 6.1f, 14, 7f, assets, route);
        CreatePlagueCaster("WindbreakCaster", new Vector2(261, 7.8f), assets, route);
        CreatePopUpSpikes("CrownGateSpikes", new Vector2(281, 9.3f), 2.9f, PopUpSpikes.TrapMode.TimedCycle, 0.75f, assets, route);
        PlaceLantern(3, "Crown Ward", 297, 11, assets, route);
        MarkSection("CROWN WARD", 299, 11, "SHOOT THE RELAY TO START THE WIND", assets, route);
        GameObject wardWind = CreateWind("WardTailwind", 318, 354, 9.3f, 17, 8f, assets, route);
        BuildRelayGate("Ward", 307, 317, 11, assets, route, wardWind);
        PlaceLantern(4, "Storm Spire", 357, 10.8f, assets, route);
        CreateSentinel("CrownSentry", new Vector2(366, 11.8f), -3f, 3f, 3.5f, assets, route);
        CreatePendulumScythe("CrownScythe", new Vector2(385, 19f), 5.1f, 44f, 2.7f, 1f, assets, route);
        MarkSection("CROWN APPROACH", 397, 13, "CHARGE THE RELAY. RIDE THE CROSSING.", assets, route);
        GameObject dawnWind = CreateWind("DawnTailwind", 415, 451, 10.8f, 19.5f, 8f, assets, route);
        BuildRelayGate("Dawn", 405, 413, 13, assets, route, dawnWind);
        CreateGargoyle("DawnGargoyle", new Vector2(453, 16), 7f, 4.2f, assets, route);

        PlaceLantern(5, "High Belfry", 464, 12.9f, assets, route);
        MarkSection("HIGH BELFRY", 486, 14.3f, "TIME YOUR TAKEOFF BETWEEN THE SCYTHES", assets, route);
        CreatePendulumScythe("HighBellScythe", new Vector2(510, 21.8f), 4.6f, 31f, 2.1f, 0f, assets, route);
        CreateWind("BelfrySlipstream", 513, 545, 13.6f, 22.6f, 7.4f, assets, route);
        PlaceLantern(6, "Glass Canopy", 550, 16.1f, assets, route);
        CreateWind("CanopyHeadwind", 557, 583, 15.2f, 22.8f, -5f, assets, route);
        CreatePopUpSpikes("CanopySpikes", new Vector2(576, 17.4f), 2.8f, PopUpSpikes.TrapMode.TimedCycle, 0.32f, assets, route);
        CreateWind("AshSpan", 596, 626, 16.6f, 25.4f, 7.1f, assets, route);
        PlaceLantern(7, "Ash Ledge", 632, 18.1f, assets, route);
        CreatePlagueCaster("AshCustodian", new Vector2(656, 19.3f), assets, route);
        CreateWind("RailCrosswind", 687, 720, 18f, 27.2f, 7.7f, assets, route);
        CreateGargoyle("RailGargoyle", new Vector2(718, 24), 6.5f, 4.3f, assets, route);
        MarkSection("TEMPEST SPIRE", 744, 21, "LIGHT BOTH RELAYS TO CROSS THE TEMPEST", assets, route);
        PlaceLantern(8, "Tempest Spire", 747, 21, assets, route);
        GameObject tempestWind = CreateWind("TempestTailwind", 773, 810, 20.4f, 28.8f, 8f, assets, route);
        BuildRelayGate("Tempest", 766, 772, 22, assets, route, tempestWind);
        CreatePendulumScythe("TempestScythe", new Vector2(838, 29.9f), 5.2f, 33f, 2.55f, 0.2f, assets, route);
        MarkSection("LAST LIGHT", 854, 24.6f, "POWER THE DAWN WIND AND GLIDE", assets, route);
        GameObject altarWind = CreateWind("AltarTailwind", 868, 910, 22.3f, 32f, 8.8f, assets, route);
        BuildRelayGate("Altar", 862.8f, 867.5f, 24.6f, assets, route, altarWind);
        CreateGargoyle("AltarGargoyle", new Vector2(911, 28), 6.9f, 4.5f, assets, route);
        MarkSection("SUN HUNTERS", 94, 1, "MOVE OUT OF THE BEAM  ·  FIRE ON BLUE", assets, route);
        Keeper(103, 1, 3, true, assets, route);
        Keeper(135, 4.2f, 3, true, assets, route);
        Keeper(217, 7.4f, 4, false, assets, route);
        Keeper(282, 9.3f, 4, true, assets, route);
        Keeper(369, 10.8f, 4, true, assets, route);
        Keeper(490, 14.3f, 4, false, assets, route);
        Keeper(559, 16.1f, 4, true, assets, route);
        Keeper(593, 18.5f, 4, false, assets, route);
        Keeper(639, 18.1f, 4, true, assets, route);
        Keeper(660, 19.3f, 4, false, assets, route);
        Keeper(684, 20, 4, true, assets, route);
        Keeper(729, 19.4f, 4, false, assets, route);
        Keeper(823, 22, 5, true, assets, route);
        Keeper(842, 23.5f, 5, false, assets, route);
        CreatePlagueCaster("Spire Scribe", new Vector2(121, 2.5f), assets, route);
        CreateGargoyle("Glass Raptor", new Vector2(508, 20), 6, 4, assets, route);
        CreatePopUpSpikes("Glass Teeth", new Vector2(676, 20), 2.6f, PopUpSpikes.TrapMode.TimedCycle, .45f, assets, route);
        CreateSentinel("Last Bailiff", new Vector2(814, 23), -3, 3, 4, assets, route);
        MarkSection("THE FALSE DAWN", 256, 7.8f, "THE SUN HAS AN EYE. IT SEES YOU.", assets, route);
        MarkSection("STOLEN LIGHT", 470, 12.9f, "A THOUSAND VOICES INSIDE ONE SUN", assets, route);
        MarkSection("THE OATH", 674, 20, "“I WILL BRING YOU ALL HOME.”", assets, route);
        PlaceLantern(9, "Hollow Sun", 914, 24.4f, assets, route);
        var goal = FinishRoute(assets, route, roofs, exit, 24.4f, 961, new Color(.94f, .68f, 1f));
        BuildSunArena(assets, route, goal);
        return goal;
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

    private static void PlaceLantern(int index, string label, float x, float y, BuiltAssets assets, Transform route)
    {
        CreateCheckpoint(index, label, new Vector2(x, y), assets, route, triggerHeight: 5.2f);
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

    private static LevelGoal FinishRoute(BuiltAssets assets, Transform route, List<PlatformFootprint> roofs, float exit,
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
