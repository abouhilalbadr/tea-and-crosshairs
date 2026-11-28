using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using SniperGame.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step 5d: Rain District. Night and a storm; two yellow umbrellas, only the Informant limps; his
    /// 30 s under the lit café awning is in view of both positions (150–300 m); one shot under the thunder
    /// meets both challenges, while two shots in the quiet meet neither.
    /// </summary>
    public class Level6Tests : InputTestFixture
    {
        const string Scene = "L06_RainDistrict";
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load(bool begin = true)
        {
            SceneManager.LoadScene(Scene);
            yield return null;
            yield return null;
            if (!begin) yield break;
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;
        }

        static NpcBrain Informant => NpcBrain.All.First(n => n.IsTarget);

        static WaypointRoute RouteOf(NpcBrain npc) =>
            (WaypointRoute)typeof(NpcBrain).GetField("route", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(npc);

        static Vector3 CafeSpot => RouteOf(Informant).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment).transform.position;

        [UnityTest]
        public IEnumerator TwoYellowUmbrellas_OnlyTheInformantLimps()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "Rain District must be in Build Settings");
            yield return Load(begin: false);
            Assert.IsTrue(NightSettings.IsNight);
            Assert.IsNotNull(Thunderstorm.Current, "A storm");
            Assert.AreEqual("The Informant", Informant.Target.Profile.targetName);

            var look = Informant.GetComponent<NpcAppearance>().Current;
            Assert.IsTrue(look.umbrella);
            Assert.IsTrue(Informant.GetComponent<Gait>().Limp, "He limps");
            var yellow = NpcBrain.All.Where(n => !n.IsTarget && n.GetComponent<NpcAppearance>().Current.umbrella
                                                 && n.GetComponent<NpcAppearance>().Current.umbrellaColor == look.umbrellaColor).ToList();
            Assert.AreEqual(1, yellow.Count, "One other yellow umbrella");
            Assert.IsFalse(yellow[0].GetComponent<Gait>().Limp, "...who walks evenly");
            Assert.GreaterOrEqual(NpcBrain.All.Count(n => n.GetComponent<NpcAppearance>().Current.umbrella), 10, "Umbrellas everywhere");

            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("Yellow umbrella, long dark coat, walks with a limp", texts);
            StringAssert.Contains("Shoot under thunder cover · Use only one bullet", texts);
        }

        [UnityTest]
        public IEnumerator UnderTheCafeAwning_HeIsLit_AndInViewOfBothPositions()
        {
            yield return Load(begin: false);
            var still = RouteOf(Informant).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment);
            Assert.AreEqual(30f, still.IdleSeconds, 0.01f);
            var chest = still.transform.position + Vector3.up * 1.15f;
            var sign = GameObject.Find("Cafe Sign Light").GetComponent<Light>();
            Assert.Less(Vector3.Distance(sign.transform.position, chest), sign.range * 0.5f, "Lit by the café's sign");

            foreach (var vantage in Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None))
            {
                Vector3 eye = vantage.transform.position;
                Assert.That(Vector3.Distance(eye, chest), Is.InRange(150f, 300f), vantage.DisplayName);
                Assert.IsFalse(Physics.Linecast(eye, chest, out var hit, ~0, QueryTriggerInteraction.Ignore),
                    $"{vantage.DisplayName} should see the café (blocked by {hit.collider?.name})");
            }
        }

        [UnityTest]
        public IEnumerator OneShotUnderTheThunder_FinishesChapter6_WithBothChallenges()
        {
            yield return Load();
            var informant = Informant;
            Freeze(informant, CafeSpot);
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);

            Thunderstorm.Current.FlashNow();
            yield return new WaitForSeconds(1.05f);
            Assert.IsTrue(Thunderstorm.Current.IsCovering);
            yield return Shoot(informant);

            var mission = MissionManager.Current;
            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "The Informant down → journal page");
            Assert.AreEqual("Rain District", mission.LastPage.levelTitle);
            string notes = string.Join(" ", mission.LastPage.notes);
            StringAssert.Contains("lost in the thunder", notes);
            StringAssert.Contains("one bullet", notes);
            CollectionAssert.Contains(SaveStore.Data.finishedLevels, Scene, "Chapter 6 finished");
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L06_RainDistrict#0");
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L06_RainDistrict#1");
        }

        [UnityTest]
        public IEnumerator TwoShotsInTheQuiet_MeetNeitherChallenge()
        {
            yield return Load();
            var informant = Informant;
            Freeze(informant, CafeSpot);
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(Thunderstorm.Current.IsCovering);

            // A first shot into the canal, then the kill (the street is uneasy now, but he holds still)
            Object.FindFirstObjectByType<AimController>().LookAt(new Vector3(-20f, -1.5f, 120f));
            yield return null;
            yield return Fire();
            yield return new WaitForSeconds(1.4f); // the bolt
            yield return Shoot(informant);

            var mission = MissionManager.Current;
            Assert.AreEqual(MissionPhase.Complete, mission.Phase);
            string notes = string.Join(" ", mission.LastPage.notes);
            StringAssert.DoesNotContain("lost in the thunder", notes);
            StringAssert.DoesNotContain("one bullet", notes);
            Assert.AreEqual(2, mission.LastPage.shotsFired);
        }

        static void Freeze(NpcBrain npc, Vector3 at)
        {
            npc.enabled = false;
            var agent = npc.GetComponent<NavMeshAgent>();
            agent.Warp(at);
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            npc.transform.rotation = Quaternion.LookRotation(Vector3.back);
            Physics.SyncTransforms();
        }

        IEnumerator Fire()
        {
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
        }

        /// <summary>Scope already up: hold over for drop and wind (gusts steadied), fire, wait for the page.</summary>
        IEnumerator Shoot(NpcBrain target)
        {
            var wind = Object.FindFirstObjectByType<WindManager>();
            var now = wind.Current;
            wind.Configure(now.magnitude, Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg, 0f);
            var aim = Object.FindFirstObjectByType<AimController>();
            var profile = Object.FindFirstObjectByType<RifleController>().Ballistics;
            Vector3 chest = target.transform.Find("Body").position;
            Vector3 eye = aim.transform.position;
            Vector3 right = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(chest - eye, Vector3.up).normalized);
            float distance = Vector3.Distance(eye, chest);
            float elevation = BallisticsMath.ZeroElevation(profile);
            float drop = BallisticsMath.Flight(profile, elevation, distance).height;
            float drift = BallisticsMath.WindDrift(profile, elevation, distance, Vector3.Dot(WindManager.Sample(eye), right));
            aim.LookAt(chest - Vector3.up * drop - right * drift);
            yield return null;
            yield return Fire();
            var mission = MissionManager.Current;
            float end = Time.realtimeSinceStartup + 20f; // a kill may play the slow bullet-cam first
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);
        }
    }
}
