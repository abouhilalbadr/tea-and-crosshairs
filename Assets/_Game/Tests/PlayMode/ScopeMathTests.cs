using NUnit.Framework;
using SniperGame.Player;
using SniperGame.Weapons;

namespace SniperGame.Tests
{
    /// <summary>Checks the zoom maths and the vantage point turn limits.</summary>
    public class ScopeMathTests
    {
        [TestCase(1f, 60f)]
        [TestCase(4f, 16.43f)]
        [TestCase(8f, 8.26f)]
        [TestCase(12f, 5.51f)]
        [TestCase(6f, 10.99f)]
        public void Fov_MatchesMagnification(float magnification, float expectedFov)
        {
            Assert.AreEqual(expectedFov, ScopeMath.FovForMagnification(60f, magnification), 0.01f);
        }

        [Test]
        public void SmoothMagnification_ReachesTarget_AndNeverOvershoots()
        {
            float mag = 1f;
            for (int i = 0; i < 120; i++)
            {
                mag = ScopeMath.SmoothMagnification(mag, 8f, 12f, 1f / 60f);
                Assert.LessOrEqual(mag, 8.0001f);
            }
            Assert.AreEqual(8f, mag, 0.01f);
        }

        [Test]
        public void PixelsPerMil_At12x_On1080p()
        {
            float fov = ScopeMath.FovForMagnification(60f, 12f);
            Assert.AreEqual(11.22f, ScopeMath.PixelsPerMil(fov, 1080f), 0.05f);
        }

        [Test]
        public void AimLimits_ClampYawAroundCentre_AcrossZeroDegrees()
        {
            var limits = new AimLimits { yawHalfRange = 70f, minPitch = -45f, maxPitch = 30f };
            // Centre 350°, turning to 80° is 90° to the right: clamped to 350 + 70 = 420 (= 60°)
            var result = limits.Clamp(350f, 80f, 0f);
            Assert.AreEqual(420f, result.x, 0.001f);
        }

        [Test]
        public void AimLimits_ClampPitch()
        {
            var limits = new AimLimits { yawHalfRange = 70f, minPitch = -45f, maxPitch = 30f };
            Assert.AreEqual(30f, limits.Clamp(0f, 0f, 50f).y, 0.001f);
            Assert.AreEqual(-45f, limits.Clamp(0f, 0f, -80f).y, 0.001f);
        }

        [Test]
        public void AimLimits_FullCircle_LeavesYawAlone()
        {
            var limits = new AimLimits { yawHalfRange = 180f, minPitch = -45f, maxPitch = 30f };
            Assert.AreEqual(250f, limits.Clamp(0f, 250f, 0f).x, 0.001f);
        }
    }
}
