using NUnit.Framework;
using SniperGame.Input;
using UnityEngine;

namespace SniperGame.Tests
{
    /// <summary>Checks the stick dead zone and response curve maths.</summary>
    public class StickResponseTests
    {
        [Test]
        public void InsideDeadzone_GivesZero()
        {
            Assert.AreEqual(Vector2.zero, StickResponse.Apply(new Vector2(0.1f, 0f), 0.12f, 2f));
        }

        [Test]
        public void FullTilt_GivesFullSpeed()
        {
            Assert.AreEqual(1f, StickResponse.Apply(new Vector2(0f, 1f), 0.12f, 2f).magnitude, 0.001f);
        }

        [Test]
        public void HalfwayTilt_IsSlowerThanLinear_WithCurve()
        {
            // Halfway between the dead zone and full tilt: linear gives 0.5, the x^2 curve gives 0.25
            float halfway = 0.12f + (0.95f - 0.12f) * 0.5f;
            float curved = StickResponse.Apply(new Vector2(halfway, 0f), 0.12f, 2f).magnitude;
            Assert.AreEqual(0.25f, curved, 0.001f);
        }

        [Test]
        public void Direction_IsKept()
        {
            Vector2 result = StickResponse.Apply(new Vector2(0.6f, 0.6f), 0.12f, 2f);
            Assert.AreEqual(result.x, result.y, 0.0001f);
        }
    }
}
