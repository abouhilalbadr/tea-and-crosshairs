namespace SniperGame.Input
{
    /// <summary>
    /// Controller vibration, described by game events rather than motor speeds.
    /// The PC version rumbles the gamepad; a mobile version could vibrate the phone instead.
    /// </summary>
    public interface IHaptics
    {
        /// <summary>A short, sharp kick when the rifle fires.</summary>
        void PlayFireKick();

        /// <summary>
        /// Call every frame. While holding is true, a soft heartbeat pulses,
        /// getting faster as breathRemaining01 drops towards 0.
        /// </summary>
        void SetBreathPulse(bool holding, float breathRemaining01);

        /// <summary>Stops all vibration immediately (pause menu, losing focus).</summary>
        void StopAll();
    }

    /// <summary>Does nothing. Used when no haptics are available, so callers never need null checks.</summary>
    public sealed class NullHaptics : IHaptics
    {
        public static readonly NullHaptics Instance = new NullHaptics();
        public void PlayFireKick() { }
        public void SetBreathPulse(bool holding, float breathRemaining01) { }
        public void StopAll() { }
    }
}
