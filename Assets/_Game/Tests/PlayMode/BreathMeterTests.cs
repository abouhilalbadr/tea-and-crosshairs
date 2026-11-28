using NUnit.Framework;
using SniperGame.Weapons;

namespace SniperGame.Tests
{
    /// <summary>Checks the hold-breath rules: drain, run out, winded, recovery delay and refill.</summary>
    public class BreathMeterTests
    {
        const float Step = 0.02f;

        static void Run(BreathMeter meter, bool hold, float seconds)
        {
            for (float t = 0f; t < seconds - 0.0001f; t += Step)
                meter.Tick(hold, Step);
        }

        [Test]
        public void Holding_DrainsOverHoldSeconds_AndSteadiesSway()
        {
            var meter = new BreathMeter { HoldSeconds = 4f };
            Run(meter, true, 2f);
            Assert.AreEqual(0.5f, meter.Breath01, 0.01f);
            Assert.IsTrue(meter.IsHolding);
            Assert.AreEqual(0.1f, meter.SwayMultiplier, 0.0001f);
        }

        [Test]
        public void RunningOut_MakesYouWinded_ThenSwayReturnsToNormal()
        {
            var meter = new BreathMeter { HoldSeconds = 4f, WindedSeconds = 3f };
            Run(meter, true, 4.1f);
            Assert.IsFalse(meter.IsHolding);
            Assert.IsTrue(meter.IsWinded);
            Assert.AreEqual(2.5f, meter.SwayMultiplier, 0.0001f);

            Run(meter, false, 3.1f);
            Assert.IsFalse(meter.IsWinded);
            Assert.AreEqual(1f, meter.SwayMultiplier, 0.0001f);
        }

        [Test]
        public void AfterRunningOut_MustReleaseBeforeHoldingAgain()
        {
            var meter = new BreathMeter { HoldSeconds = 4f, WindedSeconds = 0.5f };
            Run(meter, true, 4.1f);
            Run(meter, true, 3f); // keep the button down: the breath refills but holding stays off
            Assert.IsFalse(meter.IsHolding);

            Run(meter, false, 0.1f);
            Run(meter, true, 0.1f);
            Assert.IsTrue(meter.IsHolding);
        }

        [Test]
        public void Refill_WaitsForRecoveryDelay_ThenTakesRefillSeconds()
        {
            var meter = new BreathMeter { HoldSeconds = 4f, RecoveryDelay = 1.5f, RefillSeconds = 3f };
            Run(meter, true, 2f);       // half the breath used
            Run(meter, false, 1.4f);    // still inside the delay
            Assert.AreEqual(0.5f, meter.Breath01, 0.01f);

            Run(meter, false, 0.1f + 1.5f); // delay over, then half of the 3 s refill
            Assert.AreEqual(1f, meter.Breath01, 0.02f);
        }

        [Test]
        public void CalmDifficulty_HoldsLonger()
        {
            var meter = new BreathMeter { HoldSeconds = 6f };
            Run(meter, true, 5f);
            Assert.IsTrue(meter.IsHolding);
            Assert.Greater(meter.Breath01, 0f);
        }
    }
}
