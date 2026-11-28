using System.IO;
using SniperGame.Core;
using SniperGame.Mission;
using UnityEngine;

namespace SniperGame.Tests
{
    /// <summary>
    /// Points the settings and journal files at temporary copies, so tests never read or change
    /// your real saves. Every test fixture calls Isolate() in its Setup.
    /// </summary>
    public static class TestFiles
    {
        public static string SettingsPath => Path.Combine(Application.temporaryCachePath, "test-settings.json");
        public static string JournalPath => Path.Combine(Application.temporaryCachePath, "test-journal.json");
        public static string SavePath => Path.Combine(Application.temporaryCachePath, "test-save.json");

        public static void Isolate()
        {
            SettingsStore.UseFileForTests(SettingsPath);
            JournalStore.UseFileForTests(JournalPath);
            SaveStore.UseFileForTests(SavePath);
            Difficulty.ForgetLoaded();
            ComicDirector.OnlyWhenForced = true; // no pigeon by chance in the middle of a test
            ComicDirector.ForceNext = null;
            ComicDirector.GagWait = -1f;
            StreetGags.AlwaysWatching = false;
        }

        /// <summary>Start from the defaults: remove the temporary files from earlier test runs.</summary>
        public static void Clear()
        {
            Isolate();
            if (File.Exists(SettingsPath)) File.Delete(SettingsPath);
            if (File.Exists(JournalPath)) File.Delete(JournalPath);
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
