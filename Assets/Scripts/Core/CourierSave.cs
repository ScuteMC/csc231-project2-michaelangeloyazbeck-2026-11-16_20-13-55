using UnityEngine;

namespace VesperTwilightCourier
{
    // The editor's playthroughs use session-only storage, even across scene and domain reloads.
    public static class CourierSave
    {
#if UNITY_EDITOR
        const string TestKey = "Vesper.Test.";
#endif
        public static int GetInt(string key, int fallback = 0)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) return UnityEditor.SessionState.GetInt(TestKey + key, fallback);
#endif
            return PlayerPrefs.GetInt(key, fallback);
        }

        public static void SetInt(string key, int value)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) { UnityEditor.SessionState.SetInt(TestKey + key, value); return; }
#endif
            PlayerPrefs.SetInt(key, value);
        }

        public static float GetFloat(string key, float fallback = 0)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) return UnityEditor.SessionState.GetFloat(TestKey + key, fallback);
#endif
            return PlayerPrefs.GetFloat(key, fallback);
        }

        public static void SetFloat(string key, float value)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) { UnityEditor.SessionState.SetFloat(TestKey + key, value); return; }
#endif
            PlayerPrefs.SetFloat(key, value);
        }

        public static string GetString(string key)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) return UnityEditor.SessionState.GetString(TestKey + key, "");
#endif
            return PlayerPrefs.GetString(key, "");
        }

        public static void SetString(string key, string value)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) { UnityEditor.SessionState.SetString(TestKey + key, value); return; }
#endif
            PlayerPrefs.SetString(key, value);
        }

        public static void Save()
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) return;
#endif
            PlayerPrefs.Save();
        }
    }
}
