using UnityEngine;
using VesperTwilightCourier;

public static partial class LevelBuilder
{
    // Batch-mode regression checks use temporary in-memory scene state only.
    public static void CheckCampaignAndBuildWindows()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Run from Unity batch mode.");
        for (int level = 0; level < Campaign.LevelCount; level++)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(CampaignScenePath(level));
            var keepers = Object.FindObjectsByType<SealKeeper>();
            var goal = Object.FindAnyObjectByType<LevelGoal>();
            var sun = Object.FindAnyObjectByType<HollowSun>();
            if (keepers.Length != (level == 0 ? 0 : level == 1 ? 10 : 14) ||
                !goal || goal.isLockedByBoss != (level != 1) ||
                (level == 2 && (!sun || sun.beacon != goal || !sun.vent || !sun.exit || !sun.entrance)))
                throw new System.Exception($"Invalid campaign setup in {Campaign.SceneName(level)}");
            foreach (var keeper in keepers)
                if (!keeper.barrier || !keeper.seal || !keeper.white || keeper.armor < 1)
                    throw new System.Exception($"Incomplete keeper at {keeper.transform.position}");
            if (level == 0) VerifyCombatAndBossSystems();
        }
        Debug.Log("Campaign encounter checks passed");
        BuildWindowsPlayer();
    }

    private static GameObject Chains(float x, float floor, BuiltAssets a, Transform parent)
    {
        var wall = new GameObject("Sun Chains");
        wall.transform.SetParent(parent, false);
        wall.transform.position = new Vector2(x, floor + 7);
        wall.AddComponent<BoxCollider2D>().size = new Vector2(.85f, 14);
        var chains = wall.AddComponent<SpriteRenderer>();
        chains.sprite = a.propIronChain;
        chains.drawMode = SpriteDrawMode.Tiled;
        chains.size = new Vector2(.85f, 14);
        chains.color = new Color(1, .55f, .24f);
        chains.sortingOrder = 4;
        return wall;
    }

    private static void Keeper(float x, float y, int armor, bool flying, BuiltAssets a, Transform parent)
    {
        var enemy = new GameObject(flying ? "Sun Hunter" : "Brass Watch");
        enemy.transform.SetParent(parent, false);
        enemy.transform.position = new Vector2(x, y + (flying ? 3 : 1.25f));
        var keeper = enemy.AddComponent<SealKeeper>();
        keeper.floor = y;
        keeper.airborne = flying;
        keeper.armor = armor;
        keeper.offset = .55f;
        keeper.barrier = Chains(x + 1.6f, y, a, parent);
        keeper.seal = a.propEclipseSeal;
        keeper.orb = a.vfxEclipseOrb;
        keeper.spike = a.vfxBossSkySpear;
        keeper.glow = a.softParticleSprite;
        keeper.white = a.uiWhiteSprite;
        keeper.diamond = a.uiWardDiamond;
        CreateArenaAmmoSpawner("Watch Wisp", new Vector2(x - 5, y + 1), a, parent);
        var wisp = parent.GetChild(parent.childCount - 1).GetComponent<ArenaAmmoSpawner>();
        wisp.healAmount = 0;
        wisp.ammoGranted = 4;
        wisp.respawnInterval = 3.6f;
    }

    private static void BuildSunArena(BuiltAssets a, Transform parent, LevelGoal goal)
    {
        const float floor = 24.4f;
        var sun = new GameObject("Vespera, the Hollow Sun").AddComponent<HollowSun>();
        sun.transform.SetParent(parent, false);
        sun.transform.position = new Vector2(930, floor);
        sun.beacon = goal;
        goal.isLockedByBoss = true;
        goal.eclipseSealVisual.SetActive(true);
        sun.entrance = Chains(917, floor, a, parent);
        sun.entrance.SetActive(false);
        sun.exit = Chains(943, floor, a, parent);
        sun.seal = a.propEclipseSeal;
        sun.orb = a.vfxEclipseOrb;
        sun.glow = a.softParticleSprite;
        sun.white = a.uiWhiteSprite;
        sun.spear = a.vfxBossSkySpear;
        sun.diamond = a.uiWardDiamond;
        sun.burst = CreateOneShotBurstParticles("Returning Flames", sun.transform, Vector3.zero,
            a.particleMaterial, new Color(1, .67f, .25f), 140, .2f, .65f, 13, 180, 14, true);
        sun.vent = new GameObject("Heart Current");
        sun.vent.transform.SetParent(parent, false);
        CreateRooftopUpdraft("Heart", new Vector2(930, floor), 6, 6, 8, a, sun.vent.transform);
        sun.vent.SetActive(false);
        foreach (int side in new[] { -1, 1 })
        {
            CreateDistrictArch("Crown Rib", new Vector2(930 + side * 11, floor), a, parent);
            CreateArenaAmmoSpawner("Lost Flame", new Vector2(930 + side * 5, floor + 1), a, parent);
            var wisp = parent.GetChild(parent.childCount - 1).GetComponent<ArenaAmmoSpawner>();
            wisp.healAmount = 7;
            wisp.ammoGranted = 5;
        }
    }
}
