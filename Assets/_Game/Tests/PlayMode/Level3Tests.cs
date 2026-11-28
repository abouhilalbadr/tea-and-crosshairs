using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (u): Harbor Docks. Dock workers in hard hats where only Brandt's is orange, two guards,
    /// his still moment in view of all three positions (300–450 m), gusty wind, the dossier and
    /// challenges, the speedboat getaway, and a 400 m+ shot from the lighthouse that finishes
    /// chapter 3 with both challenges met.
    /// </summary>
    public class Level3Tests : InputTestFixture
    {
        const string Scene = "L03_HarborDocks";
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

        static NpcBrain Brandt => NpcBrain.All.First(n => n.IsTarget);

        static WaypointRoute RouteOf(NpcBrain npc) =>
            (WaypointRoute)typeof(NpcBrain).GetField("route", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(npc);

        static Vector3 StillSpot => RouteOf(Brandt).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment).transform.position;

        static void Freeze(NpcBrain npc, Vector3 at, Vector3 facing)
        {
            npc.enabled = false;
            var agent = npc.GetComponent<NavMeshAgent>();
            agent.Warp(at);
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            npc.transform.rotation = Quaternion.LookRotation(facing);
        }

        [UnityTest]
        public IEnumerator Docks_HaveHardHats_ButOnlyBrandtsIsOrange()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "Harbor Docks must be in Build Settings");
            yield return Load();
            Assert.GreaterOrEqual(NpcBrain.All.Count, 15, "A working dock");
            Assert.AreEqual(1, NpcBrain.All.Count(n => n.IsTarget));
            Assert.AreEqual("Foreman Brandt", Brandt.Target.Profile.targetName);

            var brandt = Brandt.GetComponent<NpcAppearance>().Current;
            Assert.AreEqual(HatStyle.HardHat, brandt.hat);
            Assert.IsTrue(brandt.vest, "White high-vis vest");
            var others = NpcBrain.All.Where(n => !n.IsTarget).Select(n => n.GetComponent<NpcAppearance>().Current).ToList();
            Assert.IsFalse(others.Any(o => o.hat == HatStyle.HardHat && o.hatColor == brandt.hatColor), "Nobody else wears the orange hard hat");
            Assert.GreaterOrEqual(others.Count(o => o.vest && o.vestColor == brandt.vestColor), 2, "Others wear the white vest too, so check the hat");
            Assert.GreaterOrEqual(others.Count(o => o.hat == HatStyle.HardHat), 14, "The dock workers all wear hard hats");

            Assert.AreEqual(2, Guard.All.Count, "Two guards");
            Assert.IsTrue(Guard.All.All(g => g.GetComponent<NpcAppearance>().Current.jacket == Guard.Uniform.jacket), "In uniform");
            Assert.AreEqual(3, Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Length, "Crane cab, container stack, lighthouse");
        }

        [UnityTest]
        public IEnumerator BrandtsStillMoment_IsInViewOfAllThreePositions_300To450m()
        {
            yield return Load();
            var still = RouteOf(Brandt).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment);
            Assert.AreEqual(25f, still.IdleSeconds, 0.01f, "About 25 s at the crates");

            var chest = still.transform.position + Vector3.up * 1.15f;
            float longest = 0f;
            foreach (var vantage in Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None))
            {
                Vector3 eye = vantage.transform.position;
                float distance = Vector3.Distance(eye, chest);
                longest = Mathf.Max(longest, distance);
                Assert.That(distance, Is.InRange(290f, 450f), $"{vantage.DisplayName} is {distance:0} m away");
                Assert.IsFalse(Physics.Linecast(eye, chest, out var hit, ~0, QueryTriggerInteraction.Ignore),
                    $"{vantage.DisplayName} should see the crates (blocked by {hit.collider?.name})");
            }
            Assert.Greater(longest, 400f, "One position allows the 400 m challenge");
        }

        [UnityTest]
        public IEnumerator Wind_IsGusty_AndTheDossierDescribesBrandt()
        {
            yield return Load();
            var level = MissionManager.Current.Level;
            Assert.That(level.windSpeed * (1f - level.windGusts * 0.6f), Is.InRange(3.5f, 4.5f), "Lulls around 4 m/s");
            Assert.That(level.windSpeed * (1f + level.windGusts * 0.6f), Is.InRange(6.5f, 7.5f), "Gusts around 7 m/s");

            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("Foreman Brandt", texts);
            StringAssert.Contains("Orange hard hat", texts);
            StringAssert.Contains("Kill shot over 400 m · Guards never alerted", texts);
        }

        [UnityTest]
        public IEnumerator WhenBrandtGetsAway_TheSpeedboatLeaves()
        {
            yield return Load();
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;

            var boat = Object.FindFirstObjectByType<GetawayVehicle>();
            Assert.IsNotNull(boat);
            var exit = Brandt.Target.EscapeExit;
            Assert.Less(Vector3.Distance(exit.transform.position, boat.transform.position), 15f, "He runs for the boat's jetty");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(StillSpot, exit.transform.position, NavMesh.AllAreas, path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "He can run from the crates to the jetty");

            AlertManager.Current.TargetEscaped(); // what happens when he reaches it
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(boat.IsLeaving);
            Assert.Greater(boat.DistanceOut, 10f, "Off out to sea");
        }

        [UnityTest]
        public IEnumerator AShotFromTheLighthouse_Over400m_FinishesChapter3_WithBothChallenges()
        {
            yield return Load();
            var mission = MissionManager.Current;
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;

            // Brandt held at his crates; both guards looking away, out on the terminal
            var brandt = Brandt;
            Freeze(brandt, StillSpot, Vector3.forward);
            foreach (var guard in Guard.All.ToList())
                Freeze(guard.Brain, new Vector3(220f, 0f, 440f + Guard.All.ToList().IndexOf(guard) * 6f), Vector3.right);

            // LB: back one position, from the crane cab round to the lighthouse
            Press(gamepad.leftShoulder);
            yield return null;
            Release(gamepad.leftShoulder);
            // Wait for the move to finish (about 2 s), not a fixed time: the first load of a run can be slow
            var switcher = Object.FindFirstObjectByType<VantagePointSwitcher>();
            float moveEnd = Time.realtimeSinceStartup + 10f;
            yield return null;
            while (switcher.IsSwitching && Time.realtimeSinceStartup < moveEnd) yield return null;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual("Lighthouse", switcher.Current.DisplayName);

            // Hold the wind steady (no gusts) so the hold-off below stays right during the flight
            var wind = Object.FindFirstObjectByType<WindManager>();
            var now = wind.Current;
            wind.Configure(now.magnitude, Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg, 0f);
            yield return null;

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            var aim = Object.FindFirstObjectByType<AimController>();
            var profile = Object.FindFirstObjectByType<RifleController>().Ballistics;
            Vector3 chest = brandt.transform.Find("Body").position;
            Vector3 eye = aim.transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(chest - eye, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            float distance = Vector3.Distance(eye, chest);
            float elevation = BallisticsMath.ZeroElevation(profile);
            float drop = BallisticsMath.Flight(profile, elevation, distance).height;
            float drift = BallisticsMath.WindDrift(profile, elevation, distance, Vector3.Dot(WindManager.Sample(eye), right));
            aim.LookAt(chest - Vector3.up * drop - right * drift); // hold over for the drop, into the wind for the drift
            string landed = "nothing";
            System.Action<ShotReport> onLanded = r => landed = r.HitSomething
                ? $"{r.Collider.name} on {r.Collider.transform.root.name} at {r.Point} ({Vector3.Distance(r.Point, chest):0.00} m from the chest)"
                : "nothing";
            Projectile.Landed += onLanded;
            yield return null;
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            float end = Time.realtimeSinceStartup + 20f; // a long shot plays the slow bullet-cam first
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);
            Projectile.Landed -= onLanded;

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, $"Brandt down → journal page (drop {drop:0.00} m, drift {drift:0.00} m at {distance:0} m; " +
                $"hit {landed}; Brandt dead={brandt.GetComponent<SniperGame.Combat.Health>().IsDead}; bullet cam playing={Object.FindFirstObjectByType<BulletCam>()?.IsPlaying})");
            Assert.AreEqual("Harbor Docks", mission.LastPage.levelTitle);
            Assert.Greater(mission.LastPage.shotDistance, 400f);
            string notes = string.Join(" ", mission.LastPage.notes);
            StringAssert.Contains("a kill shot over 400 m", notes);
            StringAssert.Contains("the guards never noticed a thing", notes);
            CollectionAssert.Contains(SaveStore.Data.finishedLevels, Scene, "Chapter 3 finished");
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L03_HarborDocks#0");
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L03_HarborDocks#1");
        }
    }
}
