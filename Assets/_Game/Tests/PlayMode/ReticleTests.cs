using System.Collections;
using NUnit.Framework;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Checks the mil-dot reticle: exact at 12x (one dot = 1 mil on screen), and how many mils a dot covers at lower zoom.
    /// Uses the simulated input system like every scene test: a scene loaded with the real devices leaves the
    /// menu input (shared UI actions) tied to them, which breaks the scene tests that follow.
    /// </summary>
    public class ReticleTests : UnityEngine.InputSystem.InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator At12x_OneDot_IsExactlyOneMil_OnScreen()
        {
            SceneManager.LoadScene("ScopeTest");
            yield return null;
            yield return null;

            var reticle = Object.FindFirstObjectByType<MilDotReticle>();
            var canvas = reticle.canvas.rootCanvas;
            float dotOnScreen = reticle.DotSpacingPixels * canvas.scaleFactor;

            float fov12 = ScopeMath.FovForMagnification(60f, 12f);
            float milOnScreen = ScopeMath.PixelsPerMil(fov12, Screen.height);
            Assert.AreEqual(milOnScreen, dotOnScreen, milOnScreen * 0.02f, "At 12x a dot gap should be one mil on screen");

            Assert.AreEqual(1f, reticle.MilsPerDot(12f), 0.0001f);
            Assert.AreEqual(1.5f, reticle.MilsPerDot(8f), 0.0001f);
            Assert.AreEqual(3f, reticle.MilsPerDot(4f), 0.0001f);
        }

        [Test]
        public void HoldOver_At300m_IsAboutOneAndAHalfDots_At12x()
        {
            var profile = ScriptableObject.CreateInstance<BallisticsProfile>();
            float zero = BallisticsMath.ZeroElevation(profile);
            float drop = -BallisticsMath.Flight(profile, zero, 300f).height; // metres below the crosshair
            float mils = drop / 300f * 1000f;                                  // 1 mil = 1 m at 1000 m
            Assert.That(mils, Is.InRange(1.3f, 1.8f), "Mara's note says 'about one and a half dots high at 300 m'");
            Object.DestroyImmediate(profile);
        }
    }
}
