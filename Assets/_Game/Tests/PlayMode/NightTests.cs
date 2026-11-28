using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step 5c: night, rain, thunder and the limp (NightTest scene). At night the reticle lights up and
    /// rain falls around the camera; thunder flashes first, then covers gunshots for a moment (a tenth of
    /// the alert, nobody turns to look); a limping walker dips and leans every other step while everyone
    /// else walks evenly.
    /// </summary>
    public class NightTests : InputTestFixture
    {
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load()
        {
            SceneManager.LoadScene("NightTest");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator AtNight_TheReticleLightsUp_AndRainFallsAroundTheCamera()
        {
            yield return Load();
            Assert.IsTrue(NightSettings.IsNight);
            var reticle = Object.FindFirstObjectByType<MilDotReticle>(FindObjectsInactive.Include);
            yield return null;
            Assert.IsTrue(reticle.IsLit, "An illuminated reticle at night");
            Assert.Greater(reticle.color.r, 0.5f, "Glowing, not black");

            yield return new WaitForSeconds(0.5f);
            var rain = Object.FindFirstObjectByType<RainFall>();
            Vector3 cam = Camera.main.transform.position;
            Assert.Less(Vector2.Distance(new Vector2(rain.transform.position.x, rain.transform.position.z), new Vector2(cam.x, cam.z)), 0.5f, "Raining where you are");
            Assert.Greater(rain.Particles.particleCount, 100, "It's raining");
        }

        [UnityTest]
        public IEnumerator Thunder_FlashesFirst_ThenCoversShotsForAMoment()
        {
            yield return Load();
            var storm = Thunderstorm.Current;
            var lightning = GameObject.Find("Lightning").GetComponent<Light>();
            storm.FlashNow();
            yield return null;
            yield return null;
            Assert.Greater(lightning.intensity, 1f, "The flash");
            Assert.IsFalse(storm.IsCovering, "Not yet: the thunder comes a moment later");

            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(storm.IsCovering, "The rumble covers shots");
            Assert.AreEqual(0.1f, AlertManager.Current.GunshotScale, 0.001f);

            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(storm.IsCovering);
            Assert.AreEqual(1f, AlertManager.Current.GunshotScale, 0.001f);
            Assert.Greater(storm.SecondsToFlash, 20f, "The next one is a while off");
        }

        [UnityTest]
        public IEnumerator AShotUnderThunder_IsBarelyNoticed_UnlikeAnOrdinaryShot()
        {
            yield return Load();
            var storm = Thunderstorm.Current;
            var aim = Object.FindFirstObjectByType<AimController>();
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            aim.LookAt(aim.transform.position + new Vector3(0f, 40f, 100f)); // into the sky: no impact, no near miss

            storm.FlashNow();
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(storm.IsCovering);
            yield return Fire();
            yield return new WaitForSeconds(1.5f);
            Assert.LessOrEqual(AlertManager.Current.Level, 3f, "A tenth of the usual alert");
            Assert.IsFalse(NpcBrain.All.Any(n => n.State == NpcState.Looking), "Nobody turned to look");

            yield return new WaitForSeconds(1f); // the thunder has passed
            Assert.IsFalse(storm.IsCovering);
            float before = AlertManager.Current.Level;
            yield return Fire();
            yield return new WaitForSeconds(1.5f);
            Release(gamepad.leftTrigger);
            Assert.Greater(AlertManager.Current.Level, before + 12f, "An ordinary shot is heard");
            Assert.IsTrue(NpcBrain.All.Any(n => n.State == NpcState.Looking), "People look up");
        }

        IEnumerator Fire()
        {
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ALimper_DipsAndLeans_WhileOthersWalkEvenly()
        {
            yield return Load();
            var limper = GameObject.Find("Stroller").GetComponent<Gait>();
            var others = Object.FindObjectsByType<Gait>(FindObjectsSortMode.None).Where(g => g != limper).ToList();
            Assert.IsTrue(limper.Limp);
            Assert.IsTrue(others.All(g => !g.Limp));

            float limpLean = 0f, limpDip = 0f, otherLean = 0f, otherDip = 0f;
            float end = Time.time + 5f;
            while (Time.time < end)
            {
                limpLean = Mathf.Max(limpLean, limper.CurrentLean);
                limpDip = Mathf.Max(limpDip, limper.CurrentDip);
                foreach (var g in others)
                {
                    otherLean = Mathf.Max(otherLean, g.CurrentLean);
                    otherDip = Mathf.Max(otherDip, g.CurrentDip);
                }
                yield return null;
            }
            Assert.Greater(limpLean, 5f, "He leans on the bad leg");
            Assert.Greater(limpDip, 0.06f, "And dips");
            Assert.AreEqual(0f, otherLean, 0.001f, "Nobody else leans");
            Assert.Less(otherDip, 0.04f, "Everyone else just bobs a little");
            Assert.Greater(otherDip, 0f, "...but they do bob: they walk, they don't glide");
        }
    }
}
