using System;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Every curiosity in the game: an id, a short title and the journal page's words.
    /// Lives in Assets/_Game/Resources so the journal can show pages for curiosities found in
    /// any level. Edit the words in the Inspector; the builders won't overwrite them.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Curiosity Catalog", fileName = "CuriosityCatalog")]
    public class CuriosityCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Never change an id once players may have found it: the save file remembers ids.")]
            public string id = "new-curiosity";
            public string title = "Something curious";
            [TextArea(2, 6)]
            public string note = "";
            [Tooltip("Where it is, for the journal page: \"Rooftop Training\".")]
            public string place = "Rooftop Training";
        }

        public Entry[] entries = new Entry[0];

        static CuriosityCatalog loaded;

        /// <summary>The catalog in Resources (null if it hasn't been built yet).</summary>
        public static CuriosityCatalog Instance => loaded != null ? loaded : loaded = Resources.Load<CuriosityCatalog>("CuriosityCatalog");

        public Entry Find(string id) => Array.Find(entries, e => e.id == id);
    }
}
