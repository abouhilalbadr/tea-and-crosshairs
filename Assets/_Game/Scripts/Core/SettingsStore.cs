using System;
using System.IO;
using SniperGame.Input;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>
    /// The player's own control settings. The ControlSettings asset holds the defaults; the game
    /// plays with a copy of it, overwritten by whatever the player saved from the pause menu
    /// (Application.persistentDataPath/settings.json). The asset itself is never changed by playing.
    /// </summary>
    public static class SettingsStore
    {
        static ControlSettings active;
        static string pathOverride;

        public static string FilePath => pathOverride ?? Path.Combine(SaveFolder.Root, "settings.json");

        /// <summary>The settings in use, or null before anything has asked for them.</summary>
        public static ControlSettings Active => active;

        /// <summary>
        /// Returns the player's settings, creating them the first time from these defaults plus the saved file.
        /// Every component that has a ControlSettings field calls this, so they all share one copy.
        /// </summary>
        public static ControlSettings Resolve(ControlSettings defaults)
        {
            if (active != null) return active;

            active = defaults != null ? UnityEngine.Object.Instantiate(defaults) : ScriptableObject.CreateInstance<ControlSettings>();
            active.name = "ControlSettings (player)";
            try
            {
                if (File.Exists(FilePath))
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), active);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SettingsStore] Couldn't read saved settings ({e.Message}); using the defaults.");
            }
            return active;
        }

        public static void Save()
        {
            if (active == null) return;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(active, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SettingsStore] Couldn't save settings: {e.Message}");
            }
        }

        /// <summary>Forget the loaded copy, as if the game had been restarted (tests use this).</summary>
        public static void ForgetLoaded() => active = null;

        /// <summary>Tests point this at a temporary file so your real settings are never touched. Null = normal file.</summary>
        public static void UseFileForTests(string path)
        {
            pathOverride = path;
            active = null;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = null;
    }
}
