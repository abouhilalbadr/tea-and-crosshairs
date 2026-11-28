using System;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>
    /// The difficulty you've chosen, remembered in the save. Gameplay asks Difficulty.Current; the dossier
    /// (and later the safehouse map) calls Set. The catalog lives at Assets/_Game/Resources/DifficultyCatalog.
    /// </summary>
    public static class Difficulty
    {
        static DifficultyCatalog catalog;
        static DifficultyProfile current;

        /// <summary>Raised when the player picks another difficulty.</summary>
        public static event Action<DifficultyProfile> Changed;

        public static DifficultyCatalog Catalog
        {
            get
            {
                if (catalog == null) catalog = Resources.Load<DifficultyCatalog>("DifficultyCatalog");
                return catalog;
            }
        }

        /// <summary>The chosen difficulty (Calm if nothing is saved yet), or null if there's no catalog.</summary>
        public static DifficultyProfile Current
        {
            get
            {
                if (current != null) return current;
                var list = Catalog;
                if (list == null) return null;
                current = list.Find(SaveStore.Data.difficulty);
                if (current == null) current = list.Default;
                return current;
            }
        }

        public static void Set(DifficultyProfile profile)
        {
            if (profile == null || profile == current) return;
            current = profile;
            SaveStore.Data.difficulty = profile.displayName;
            SaveStore.Save();
            Changed?.Invoke(profile);
        }

        /// <summary>Forget the cached choice so it's read from the save again (tests use this).</summary>
        public static void ForgetLoaded() => current = null;

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Changed = null;
        }
    }
}
