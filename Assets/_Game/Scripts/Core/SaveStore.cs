using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>Everything the game remembers between sessions (except settings and journal pages, which have their own files).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;

        /// <summary>Display name of the chosen difficulty: "Calm", "Normal" or "Focus".</summary>
        public string difficulty = "Calm";

        /// <summary>Ids of the story levels you can play (step p unlocks one per day).</summary>
        public List<string> unlockedLevels = new List<string> { "L01_RooftopTraining" };
        /// <summary>The day (yyyy-MM-dd) the last level was unlocked.</summary>
        public string lastUnlockDate = "";
        /// <summary>Story levels you've finished at least once (target down).</summary>
        public List<string> finishedLevels = new List<string>();
        /// <summary>Optional challenges met at least once, as "scene#index" ("L01_RooftopTraining#1").</summary>
        public List<string> challengesMet = new List<string>();

        /// <summary>Ids of the curiosities you've spotted (step o).</summary>
        public List<string> curiositiesFound = new List<string>();
        /// <summary>When each curiosity was spotted ("Wed 28 Oct 2026"), in the same order as curiositiesFound.</summary>
        public List<string> curiosityDates = new List<string>();

        /// <summary>The day (yyyy-MM-dd) of the daily contract you finished last (step n).</summary>
        public string dailyFinishedDate = "";
        /// <summary>The day the daily location was chosen, and the scene chosen (it stays put all day).</summary>
        public string dailyDate = "";
        public string dailyScene = "";

        public int contractsFinished;

        /// <summary>Contracts still to go before the next comic moment (0 = this one); -1 = not picked yet.</summary>
        public int contractsUntilComic = -1;
        /// <summary>Test mode: which comic moment the next contract shows (they take turns).</summary>
        public int testComicNext;

        /// <summary>The safehouse radio's song (the music file's name); empty = the first one.</summary>
        public string radioTrack = "";
    }

    /// <summary>
    /// Loads and saves SaveData as JSON in the player's save folder
    /// (Application.persistentDataPath/save.json). Load once, change Data, call Save().
    /// </summary>
    public static class SaveStore
    {
        static SaveData data;
        static string pathOverride;

        public static string FilePath => pathOverride ?? Path.Combine(SaveFolder.Root, "save.json");

        /// <summary>The save, loaded from disk the first time it's needed (a fresh one if there's no file).</summary>
        public static SaveData Data
        {
            get
            {
                if (data != null) return data;
                data = new SaveData();
                try
                {
                    if (File.Exists(FilePath))
                        JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), data);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SaveStore] Couldn't read the save ({e.Message}); starting fresh.");
                    data = new SaveData();
                }
                return data;
            }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveStore] Couldn't save: {e.Message}");
            }
        }

        /// <summary>Forget the loaded save, as if the game had been restarted (tests use this).</summary>
        public static void ForgetLoaded() => data = null;

        /// <summary>Tests point this at a temporary file so your real save is never touched. Null = normal file.</summary>
        public static void UseFileForTests(string path)
        {
            pathOverride = path;
            data = null;
        }

        /// <summary>Today's date as the save stores it.</summary>
        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => data = null;
    }
}
