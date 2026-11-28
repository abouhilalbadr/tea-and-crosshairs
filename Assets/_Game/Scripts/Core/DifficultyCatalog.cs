using System.Linq;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>The list of difficulties, in the order they're offered (Calm, Normal, Focus).</summary>
    [CreateAssetMenu(menuName = "SniperGame/Difficulty Catalog", fileName = "DifficultyCatalog")]
    public class DifficultyCatalog : ScriptableObject
    {
        public DifficultyProfile[] profiles = new DifficultyProfile[0];

        public DifficultyProfile Default => profiles.Length > 0 ? profiles[0] : null;

        public DifficultyProfile Find(string displayName) =>
            profiles.FirstOrDefault(p => p != null && p.displayName == displayName);
    }
}
