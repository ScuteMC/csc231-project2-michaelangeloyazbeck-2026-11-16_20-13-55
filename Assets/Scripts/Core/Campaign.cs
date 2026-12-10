using UnityEngine;

namespace VesperTwilightCourier
{
    public static class Campaign
    {
        private const string CompletedLevelsKey = "Vesper_CompletedLevels";
        public const int LevelCount = 3;

        private static readonly string[] Scenes = { "SampleScene", "FloodgateArchive", "EclipseCrown" };
        private static readonly string[] Titles = { "Noctis Reach", "Floodgate Archive", "Eclipse Crown" };

        public static int CompletedLevels => Mathf.Clamp(PlayerPrefs.GetInt(CompletedLevelsKey), 0, LevelCount);

        public static int FindLevel(string sceneName) => System.Array.IndexOf(Scenes, sceneName);
        public static string SceneName(int level) => Scenes[level];
        public static string Title(int level) => Titles[level];

        public static bool CanEnter(int level)
        {
            return level >= 0 && level < LevelCount && level <= CompletedLevels &&
                   Application.CanStreamedLevelBeLoaded(Scenes[level]);
        }

        public static void RecordCompletion(int level)
        {
            if (level < 0 || level >= LevelCount || level != CompletedLevels) return;

            PlayerPrefs.SetInt(CompletedLevelsKey, level + 1);
            PlayerPrefs.Save();
        }
    }
}
