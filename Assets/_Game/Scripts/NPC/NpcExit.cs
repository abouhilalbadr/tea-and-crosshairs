using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// A place people run to and disappear when they panic (a doorway, an alley, a metro entrance).
    /// They come back on their routes once the town has calmed down.
    /// </summary>
    public class NpcExit : MonoBehaviour
    {
        static readonly List<NpcExit> all = new List<NpcExit>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>The closest exit to a position, or null if the scene has none.</summary>
        public static NpcExit Nearest(Vector3 position)
        {
            NpcExit best = null;
            float bestDistance = float.MaxValue;
            foreach (var exit in all)
            {
                float d = (exit.transform.position - position).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = exit;
                }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.46f, 0.6f, 0.36f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(1.5f, 2f, 0.3f));
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
