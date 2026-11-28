using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (s): the wind you can see. Flags point downwind and stand out further in a stronger wind,
    /// hanging things lean downwind, steam drifts with it, and the HUD names the wind on Calm only.
    /// </summary>
    public class WindTests : UnityEngine.InputSystem.InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear();
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            Difficulty.ForgetLoaded();
            base.TearDown();
        }

        static WindManager Wind(float speed, float towards)
        {
            var wind = new GameObject("Wind").AddComponent<WindManager>();
            wind.Configure(speed, towards, 0f); // no gusts: steady for the test
            return wind;
        }

        [UnityTest]
        public IEnumerator Flag_PointsDownwind_AndLiftsInAStrongerWind()
        {
            var wind = Wind(1f, 90f); // light, blowing towards +X
            var flag = new GameObject("Flag").AddComponent<WindFlag>();
            yield return new WaitForSeconds(1f);
            float lightLift = flag.Lift;
            Assert.That(Mathf.DeltaAngle(flag.Yaw, 90f), Is.InRange(-15f, 15f), "Points downwind (+X)");

            wind.Configure(6f, 90f, 0f);
            yield return new WaitForSeconds(2f);
            Assert.Greater(flag.Lift, lightLift + 0.4f, "Stands out further in a strong wind");
            Assert.Greater(flag.transform.right.x, 0.6f, "The cloth (local +X) streams towards +X");
        }

        [UnityTest]
        public IEnumerator HangingThings_LeanDownwind()
        {
            Wind(5f, 0f); // towards +Z
            var hook = new GameObject("Lantern").AddComponent<WindSway>();
            var lamp = new GameObject("Glass").transform;
            lamp.SetParent(hook.transform, false);
            lamp.localPosition = Vector3.down;
            yield return new WaitForSeconds(2f);
            Assert.Greater(hook.Lean, 10f);
            Assert.Greater(lamp.position.z, 0.15f, "The lantern swings towards +Z, downwind");
        }

        [UnityTest]
        public IEnumerator Steam_DriftsWithTheWind()
        {
            Wind(4f, 90f);
            var go = new GameObject("Steam");
            go.AddComponent<ParticleSystem>();
            go.AddComponent<WindSteam>();
            yield return null;
            yield return null;
            var force = go.GetComponent<ParticleSystem>().forceOverLifetime;
            Assert.IsTrue(force.enabled);
            Assert.Greater(force.x.constant, 1f, "Carried towards +X");
        }

        [Test]
        public void HudWindLine_SaysHowStrongAndWhichWay()
        {
            Assert.AreEqual("No wind", HudCard.WindLine(Vector3.zero, Vector3.right));
            Assert.AreEqual("Wind 5 m/s →", HudCard.WindLine(new Vector3(5f, 0f, 0f), Vector3.right), "Pushes the bullet right");
            Assert.AreEqual("Wind 5 m/s ←", HudCard.WindLine(new Vector3(-5f, 0f, 0f), Vector3.right));
            Assert.AreEqual("Wind 2.5 m/s", HudCard.WindLine(new Vector3(0f, 0f, 2.5f), Vector3.right), "Straight towards or away: no sideways push");
        }

        [UnityTest]
        public IEnumerator HudWindLine_ShowsOnCalmOnly()
        {
            SceneManager.LoadScene("L02_MarketSquare");
            yield return null;
            yield return null;
            var line = Object.FindFirstObjectByType<HudCard>().GetComponentsInChildren<TMPro.TMP_Text>(true).First(t => t.name == "Wind");
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(line.enabled, "Calm (the default) shows it");
            StringAssert.StartsWith("Wind", line.text);

            Difficulty.Set(Difficulty.Catalog.Find("Normal"));
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(line.enabled, "Normal: read the flags");
            Assert.Greater(Object.FindObjectsByType<WindFlag>(FindObjectsSortMode.None).Length, 2, "The market has flags to read");
        }
    }
}
