using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// The breath rules, with no Unity components involved (so they are easy to test).
    /// Holding steadies the aim until the breath runs out; then you are "winded" for a few
    /// seconds (extra sway) and must let go before you can hold again.
    /// After letting go, breath starts refilling after a short pause.
    /// </summary>
    public class BreathMeter
    {
        public float HoldSeconds = 4f;
        public float RecoveryDelay = 1.5f;
        public float RefillSeconds = 3f;
        public float WindedSeconds = 3f;

        public float HoldingSway = 0.1f;
        public float WindedSway = 2.5f;

        float sinceRelease;
        float windedTimer;
        bool mustRelease;

        /// <summary>1 = full breath, 0 = none left.</summary>
        public float Breath01 { get; private set; } = 1f;

        /// <summary>True while the breath is actually being held (the aim is steadied).</summary>
        public bool IsHolding { get; private set; }

        /// <summary>True for a few seconds after the breath ran out.</summary>
        public bool IsWinded => windedTimer > 0f;

        /// <summary>Multiplier for the scope sway: small while holding, big while winded, else 1.</summary>
        public float SwayMultiplier => IsHolding ? HoldingSway : IsWinded ? WindedSway : 1f;

        /// <summary>Advance the meter. <paramref name="holdRequested"/> = the hold-breath button is down (and allowed).</summary>
        public void Tick(bool holdRequested, float deltaTime)
        {
            if (!holdRequested) mustRelease = false;
            windedTimer = Mathf.Max(0f, windedTimer - deltaTime);

            IsHolding = holdRequested && !mustRelease && !IsWinded && Breath01 > 0f;

            if (IsHolding)
            {
                sinceRelease = 0f;
                Breath01 = Mathf.Max(0f, Breath01 - deltaTime / HoldSeconds);
                if (Breath01 <= 0f)
                {
                    // Ran out: shaky for a while, and the button has to be released first
                    IsHolding = false;
                    mustRelease = true;
                    windedTimer = WindedSeconds;
                }
            }
            else
            {
                sinceRelease += deltaTime;
                if (sinceRelease >= RecoveryDelay)
                    Breath01 = Mathf.Min(1f, Breath01 + deltaTime / RefillSeconds);
            }
        }

        public void Reset()
        {
            Breath01 = 1f;
            IsHolding = false;
            mustRelease = false;
            windedTimer = 0f;
            sinceRelease = RecoveryDelay;
        }
    }
}
