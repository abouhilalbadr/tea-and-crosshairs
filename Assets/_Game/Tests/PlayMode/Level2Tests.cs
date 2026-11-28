using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (r): Market Square. A crowd with lookalikes, Teo's routine (fruit stall, then a still
    /// moment at the fountain), both positions see him there, the dossier and challenges, and a
    /// tagged shot at the fountain finishes chapter 2 with its challenge met.
    /// </summary>
    public class Level2Tests : InputTestFixture
    {
        const string Scene = "L02_MarketSquare";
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

        static IEnumerator Load()
        {
            SceneManager.LoadScene(Scene);
            yield return null;
            yield return null;
        }

        static NpcBrain Teo => NpcBrain.All.First(n => n.IsTarget);

        static WaypointRoute RouteOf(NpcBrain npc) =>
            (WaypointRoute)typeof(NpcBrain).GetField("route", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(npc);

        [UnityTest]
        public IEnumerator Market_HasACrowd_WithGreenLookalikes()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "Market Square must be in Build Settings");
            yield return Load();
            Assert.GreaterOrEqual(NpcBrain.All.Count, 20, "A busy market");
            Assert.AreEqual(1, NpcBrain.All.Count(n => n.IsTarget));
            Assert.AreEqual("Teo Varga", Teo.Target.Profile.targetName);

            var teoLook = Teo.GetComponent<NpcAppearance>().Current;
            Assert.IsTrue(teoLook.backpack, "Teo carries a backpack");
            int greenJackets = NpcBrain.All.Count(n => !n.IsTarget && n.GetComponent<NpcAppearance>().Current.jacket == teoLook.jacket);
            Assert.GreaterOrEqual(greenJackets, 2, "Others wear the same green, so you have to look closely");
            Assert.AreEqual(2, Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Length, "Clock tower and parking garage");
        }

        [UnityTest]
        public IEnumerator Teo_PicksUpAtTheFruitStall_ThenWaitsAtTheFountain_InViewOfBothPositions()
        {
            yield return Load();
            var points = RouteOf(Teo).GetComponentsInChildren<Waypoint>();
            Assert.IsTrue(points.Any(p => p.IdleSeconds > 0f && !p.IsStillMoment), "A stop at the fruit stall");
            var still = points.Single(p => p.IsStillMoment);
            Assert.AreEqual(25f, still.IdleSeconds, 0.01f, "About 25 s at the fountain");

            var chest = still.transform.position + Vector3.up * 1.15f;
            foreach (var vantage in Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None))
            {
                Vector3 eye = vantage.transform.position;
                float distance = Vector3.Distance(eye, chest);
                Assert.That(distance, Is.InRange(150f, 280f), $"{vantage.DisplayName} is {distance:0} m away");
                Assert.IsFalse(Physics.Linecast(eye, chest, out var hit, ~0, QueryTriggerInteraction.Ignore),
                    $"{vantage.DisplayName} should see the fountain spot (blocked by {hit.collider?.name})");
            }
        }

        [UnityTest]
        public IEnumerator Dossier_DescribesTeo_AndTheChallenges()
        {
            yield return Load();
            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("Teo Varga", texts);
            StringAssert.Contains("Green rain jacket, grey backpack", texts);
            StringAssert.Contains("Tag the target before shooting · Zero witnesses", texts);
        }

        [UnityTest]
        public IEnumerator ATaggedShotAtTheFountain_FinishesChapter2()
        {
            yield return Load();
            var mission = MissionManager.Current;
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;

            // Put Teo at his fountain spot and hold him still, tag him, then one shot from the clock tower
            var teo = Teo;
            var spot = RouteOf(teo).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment).transform.position;
            teo.enabled = false;
            var agent = teo.GetComponent<NavMeshAgent>();
            agent.Warp(spot);
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            teo.GetComponent<Taggable>().Tag();

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            Object.FindFirstObjectByType<AimController>().LookAt(teo.transform.Find("Body").position);
            yield return null;
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            float end = Time.realtimeSinceStartup + 8f;
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Teo down → journal page");
            Assert.AreEqual("Market Square", mission.LastPage.levelTitle);
            StringAssert.Contains("tagged the target", string.Join(" ", mission.LastPage.notes));
            CollectionAssert.Contains(SaveStore.Data.finishedLevels, Scene, "Chapter 2 finished");
        }
    }
}
