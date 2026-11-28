using SniperGame.Core;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// Hold breath (Shift / L3) while zoomed in to steady the aim. Runs the BreathMeter,
    /// tells WeaponSway how shaky to be, and drives the controller heartbeat rumble.
    /// Hold time comes from the chosen difficulty (Calm 6 s, Normal and Focus 4 s); the Difficulty field
    /// is only a fallback for scenes without a saved choice.
    /// </summary>
    [DefaultExecutionOrder(-4)] // after ScopeController, which says whether we're zoomed in
    public class BreathController : MonoBehaviour
    {
        [SerializeField] ScopeController scope;
        [SerializeField] DifficultyProfile difficulty;

        [Header("Timing (seconds)")]
        [SerializeField] float recoveryDelay = 1.5f;
        [SerializeField] float refillSeconds = 3f;
        [SerializeField] float windedSeconds = 3f;

        [Header("Sway multipliers")]
        [SerializeField] float holdingSway = 0.1f;
        [SerializeField] float windedSway = 2.5f;

        readonly BreathMeter meter = new BreathMeter();

        public float Breath01 => meter.Breath01;
        public bool IsHolding => meter.IsHolding;
        public bool IsWinded => meter.IsWinded;
        public float SwayMultiplier => meter.SwayMultiplier;

        void Update()
        {
            // Copy the Inspector values every frame, so tuning in Play Mode works straight away
            var chosen = Difficulty.Current != null ? Difficulty.Current : difficulty; // the player's choice wins
            meter.HoldSeconds = chosen != null ? chosen.breathHoldSeconds : 4f;
            meter.RecoveryDelay = recoveryDelay;
            meter.RefillSeconds = refillSeconds;
            meter.WindedSeconds = windedSeconds;
            meter.HoldingSway = holdingSway;
            meter.WindedSway = windedSway;

            var input = GameServices.PlayerInput;
            bool zoomed = scope == null || scope.IsZoomedIn;
            bool request = input != null && input.HoldBreathHeld && zoomed;

            meter.Tick(request, Time.deltaTime);
            GameServices.Haptics.SetBreathPulse(meter.IsHolding, meter.Breath01);
        }

        void OnDisable() => GameServices.Haptics.SetBreathPulse(false, meter.Breath01);
    }
}
