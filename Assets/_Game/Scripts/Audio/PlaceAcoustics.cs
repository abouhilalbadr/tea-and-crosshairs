using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// How the shot's echo sounds in this place: a quick slap off close walls in a street, a long roll back from
    /// the canyon at the dam, hardly anything over open water. RifleSounds uses the one in the scene (or its own
    /// defaults when there is none). Placed by SoundScapes when a level is built.
    /// </summary>
    public class PlaceAcoustics : MonoBehaviour
    {
        [Tooltip("Seconds after the shot before the echo comes back (further walls or hills = later).")]
        public float echoDelay = 0.35f;
        [Range(0f, 1f)] public float echoVolume = 0.45f;
        [Tooltip("How dull the echo sounds (0 = as sharp as the shot, 1 = very muffled).")]
        [Range(0f, 1f)] public float echoMuffle = 0.6f;

        public static PlaceAcoustics Current { get; private set; }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
