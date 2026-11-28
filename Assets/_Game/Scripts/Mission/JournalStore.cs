using SniperGame.Core;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Keeps every finished journal page in a small JSON file in the player's save folder
    /// (Application.persistentDataPath/journal.json). The journal book itself comes in Milestone 3.
    /// </summary>
    public static class JournalStore
    {
        [Serializable]
        class PageList
        {
            public List<JournalPage> pages = new List<JournalPage>();
        }

        static string pathOverride;

        public static string FilePath => pathOverride ?? Path.Combine(SaveFolder.Root, "journal.json");

        /// <summary>Tests point this at a temporary file so your real journal is never touched. Null = normal file.</summary>
        public static void UseFileForTests(string path) => pathOverride = path;

        public static List<JournalPage> LoadAll()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonUtility.FromJson<PageList>(File.ReadAllText(FilePath))?.pages ?? new List<JournalPage>();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[JournalStore] Couldn't read the journal ({e.Message}); starting a fresh one.");
            }
            return new List<JournalPage>();
        }

        public static void Append(JournalPage page)
        {
            var list = new PageList { pages = LoadAll() };
            list.pages.Add(page);
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(list, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[JournalStore] Couldn't save the journal page: {e.Message}");
            }
        }
    }
}
