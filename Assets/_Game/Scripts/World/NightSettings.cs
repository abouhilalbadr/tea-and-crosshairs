using UnityEngine;

namespace SniperGame.World
{
    /// <summary>
    /// Marks a level as taking place at night (Rain District). Things that look different in the dark
    /// ask <see cref="IsNight"/>: the scope's reticle lights up, for one.
    /// </summary>
    public class NightSettings : MonoBehaviour
    {
        static NightSettings current;

        /// <summary>True while a night level is open.</summary>
        public static bool IsNight => current != null;

        void OnEnable() => current = this;

        void OnDisable()
        {
            if (current == this) current = null;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;
    }
}
