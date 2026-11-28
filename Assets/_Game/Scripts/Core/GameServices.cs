using SniperGame.Input;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>
    /// One place where gameplay finds the current input and haptics.
    /// The PC input components register themselves here; a mobile version would register
    /// touch versions instead, and gameplay code would not change.
    /// </summary>
    public static class GameServices
    {
        /// <summary>The active input source. Null until one is enabled in the scene.</summary>
        public static IPlayerInput PlayerInput { get; private set; }

        /// <summary>The active haptics. Never null: falls back to a version that does nothing.</summary>
        public static IHaptics Haptics { get; private set; } = NullHaptics.Instance;

        public static void Register(IPlayerInput input) => PlayerInput = input;

        public static void Unregister(IPlayerInput input)
        {
            if (PlayerInput == input)
                PlayerInput = null;
        }

        public static void Register(IHaptics haptics) => Haptics = haptics ?? NullHaptics.Instance;

        public static void Unregister(IHaptics haptics)
        {
            if (Haptics == haptics)
                Haptics = NullHaptics.Instance;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PlayerInput = null;
            Haptics = NullHaptics.Instance;
        }
    }
}
