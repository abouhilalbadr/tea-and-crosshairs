using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// A place to sit (one end of a bench). A passer-by strolling near a free one may walk over, sit a while and
    /// carry on. Its position is the middle of the seat, on the ground; its forward is the way the sitter faces.
    /// </summary>
    public class SitSpot : MonoBehaviour
    {
        static readonly List<SitSpot> all = new List<SitSpot>();

        [Tooltip("Height of the seat above this point (m).")]
        [SerializeField] float seatHeight = 0.45f;

        /// <summary>Who is sitting here, or on the way to sit here.</summary>
        public NpcBrain Taken { get; set; }

        public float SeatHeight => seatHeight;

        /// <summary>Where they stand just before sitting down and just after getting up: a step in front.</summary>
        public Vector3 StandPoint => transform.position + transform.forward * 0.55f;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>The nearest free seat within <paramref name="range"/> metres, or null.</summary>
        public static SitSpot FreeNear(Vector3 position, float range)
        {
            SitSpot best = null;
            float bestDistance = range * range;
            foreach (var spot in all)
            {
                if (spot.Taken != null && spot.Taken.IsActiveInTown) continue;
                float d = (spot.transform.position - position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = spot; }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.89f, 0.63f, 0.31f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * seatHeight * 0.5f, new Vector3(0.45f, seatHeight, 0.4f));
            Gizmos.DrawLine(transform.position + Vector3.up * seatHeight, StandPoint + Vector3.up * seatHeight);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
