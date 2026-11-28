using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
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
    /// Step (v): glass, the toast and the Grand Hotel. Windows slow and deflect the first bullet and
    /// break with an alert; the toast runs on a clock with its note ("The toast · in 1:12"); the applause
    /// halves a gunshot's alert; Victor is reachable through glass at the toast or in the open on the
    /// terrace; one shot each way finishes chapter 4 with the matching challenge.
    /// </summary>
    public class Level4Tests : InputTestFixture
    {
        const string Scene = "L04_GrandHotel";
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

        static IEnumerator LoadAndBegin()
        {
            yield return Load();
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;
        }

        static NpcBrain Victor => NpcBrain.All.First(n => n.IsTarget);
        static ToastEvent Toast => ToastEvent.Current;
        static Vector3 Chest(NpcBrain npc) => npc.transform.Find("Body").position;

        static WaypointRoute RouteOf(NpcBrain npc) =>
            (WaypointRoute)typeof(NpcBrain).GetField("route", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(npc);

        static void Freeze(NpcBrain npc, Vector3 at, Vector3 facing)
        {
            npc.enabled = false;
            var agent = npc.GetComponent<NavMeshAgent>();
            agent.Warp(at);
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            npc.transform.rotation = Quaternion.LookRotation(facing);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Hotel_HasGuests_AndOnlyVictorWearsTheWholeLook()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "Grand Hotel must be in Build Settings");
            yield return Load();
            Assert.GreaterOrEqual(NpcBrain.All.Count, 25, "A full reception");
            Assert.AreEqual("Victor Lane", Victor.Target.Profile.targetName);

            var look = Victor.GetComponent<NpcAppearance>().Current;
            Assert.IsTrue(look.tie && look.glasses, "Blue tie and glasses");
            var others = NpcBrain.All.Where(n => !n.IsTarget).Select(n => n.GetComponent<NpcAppearance>().Current).ToList();
            Assert.IsFalse(others.Any(o => o.jacket == look.jacket && o.tie && o.tieColor == look.tieColor && o.glasses), "Nobody else has the cream suit, blue tie and glasses together");
            Assert.GreaterOrEqual(others.Count(o => o.jacket == look.jacket), 2, "Other cream jackets in the room, so check the tie and glasses");

            Assert.AreEqual(2, Guard.All.Count);
            Assert.AreEqual(2, Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Length, "Office tower and billboard");
            var panes = Object.FindObjectsByType<GlassPane>(FindObjectsSortMode.None);
            Assert.AreEqual(14, panes.Length, "Fifteen bays, one of them the entrance");
            Assert.IsTrue(panes.All(p => p.gameObject.layer == GlassPane.Layer), "People and the rangefinder see through the panes");
        }

        [UnityTest]
        public IEnumerator TheToast_IsOnlyReachableThroughGlass_TheTerraceIsInTheOpen()
        {
            yield return Load();
            var toastChest = Toast.ToastSpot.position + Vector3.up * 1.15f;
            var terrace = RouteOf(Victor).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment).transform.position + Vector3.up * 1.15f;
            var office = Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Single(v => v.DisplayName == "Office tower").transform.position;
            var billboard = Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Single(v => v.DisplayName == "Billboard").transform.position;

            Assert.That(Vector3.Distance(office, toastChest), Is.InRange(230f, 300f));
            Assert.IsTrue(Physics.Linecast(office, toastChest, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<GlassPane>(),
                $"From the office the toast is behind a window (hit {hit.collider?.name})");
            Assert.IsFalse(Physics.Linecast(office, toastChest, GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore), "...and only a window");
            Assert.IsTrue(Physics.Linecast(billboard, toastChest, GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore), "The billboard can't see the head table");

            foreach (var eye in new[] { office, billboard })
                Assert.IsFalse(Physics.Linecast(eye, terrace, ~0, QueryTriggerInteraction.Ignore), "The terrace is in the open from both");
            Assert.That(Vector3.Distance(billboard, terrace), Is.InRange(190f, 250f));
        }

        [UnityTest]
        public IEnumerator TheToast_RunsOnItsClock_WithANote_AndTheApplauseMufflesShots()
        {
            yield return LoadAndBegin();
            var note = Object.FindFirstObjectByType<EventNote>();

            Toast.SetClock(78f);
            yield return null;
            Assert.AreEqual("The toast · in 1:12", note.Text);
            Assert.IsFalse(Victor.HasAppointment, "Still mingling");

            Toast.SetClock(125f);
            Assert.IsTrue(Victor.HasAppointment, "Heading for the head table");
            var victor = Victor;
            victor.GetComponent<NavMeshAgent>().Warp(Toast.ToastSpot.position + Vector3.left * 1.5f); // save the walk
            victor.KeepAppointment(Toast.ToastSpot); // a warp clears his path, so send him again
            float end = Time.time + 6f;
            while (!victor.IsInStillMoment && Time.time < end) yield return null;
            Assert.IsTrue(victor.IsInStillMoment, "Standing at his place, still");
            Assert.Less(Vector3.Distance(victor.transform.position, Toast.ToastSpot.position), 1f);

            Toast.SetClock(150f);
            yield return null;
            Assert.AreEqual(ToastPhase.Toast, Toast.Phase);
            Assert.AreEqual("The toast · now", note.Text);

            Toast.SetClock(166f);
            yield return null;
            Assert.IsTrue(Toast.IsApplause);
            Assert.AreEqual(0.5f, AlertManager.Current.GunshotScale, 0.001f, "A shot during the applause is half as noticeable");
            StringAssert.StartsWith("Applause", note.Text);

            Toast.SetClock(176f);
            yield return null;
            Assert.AreEqual(ToastPhase.Over, Toast.Phase);
            Assert.AreEqual(1f, AlertManager.Current.GunshotScale, 0.001f);
            Assert.IsFalse(victor.HasAppointment, "Back to mingling");
            StringAssert.Contains("in 4:34", note.Text, "The next toast, five minutes after the first");
        }

        [UnityTest]
        public IEnumerator AWindow_SlowsAndDeflectsTheFirstBullet_ThenBreaks()
        {
            yield return LoadAndBegin();
            var pane = Object.FindObjectsByType<GlassPane>(FindObjectsSortMode.None).First();
            int broken = 0;
            System.Action<GlassPane> onBroken = _ => broken++;
            GlassPane.AnyBroken += onBroken;
            float before = AlertManager.Current.Level;

            var velocity = new Vector3(0f, 0f, 800f);
            var after = pane.Shatter(pane.transform.position, velocity);
            GlassPane.AnyBroken -= onBroken;

            Assert.IsTrue(pane.IsBroken);
            Assert.AreEqual(1, broken);
            Assert.AreEqual(800f * 0.85f, after.magnitude, 1f, "Slower");
            Assert.LessOrEqual(Vector3.Angle(velocity, after), 1.25f, "Knocked a little off course");
            Assert.Greater(AlertManager.Current.Level, before, "The crash is heard");
            Assert.IsFalse(pane.GetComponent<Collider>().enabled, "The frame is empty now");
            Assert.AreEqual(after, pane.Shatter(pane.transform.position, after), "A broken pane changes nothing");
        }

        [UnityTest]
        public IEnumerator AShotDuringTheApplause_ThroughTheWindow_FinishesChapter4()
        {
            yield return LoadAndBegin();
            var mission = MissionManager.Current;
            Toast.SetClock(166f); // the applause
            var victor = Victor;
            Freeze(victor, Toast.ToastSpot.position, Vector3.forward);

            yield return Shoot(victor);

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Victor down → journal page");
            Assert.AreEqual("Grand Hotel", mission.LastPage.levelTitle);
            StringAssert.Contains("lost in the applause", string.Join(" ", mission.LastPage.notes));
            CollectionAssert.Contains(SaveStore.Data.finishedLevels, Scene, "Chapter 4 finished");
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L04_GrandHotel#0");
            CollectionAssert.DoesNotContain(SaveStore.Data.challengesMet, "L04_GrandHotel#1", "A window broke");
            Assert.IsTrue(Object.FindObjectsByType<GlassPane>(FindObjectsSortMode.None).Any(p => p.IsBroken));
        }

        [UnityTest]
        public IEnumerator AShotOnTheTerrace_FromTheBillboard_BreaksNoGlass()
        {
            yield return LoadAndBegin();
            var mission = MissionManager.Current;
            var victor = Victor;
            var terrace = RouteOf(victor).GetComponentsInChildren<Waypoint>().Single(p => p.IsStillMoment).transform.position;
            Freeze(victor, terrace, Vector3.back);

            // RB: on to the billboard
            Press(gamepad.rightShoulder);
            yield return null;
            Release(gamepad.rightShoulder);
            yield return new WaitForSeconds(2.4f);
            Assert.AreEqual("Billboard", Object.FindFirstObjectByType<VantagePointSwitcher>().Current.DisplayName);

            yield return Shoot(victor);

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Victor down → journal page");
            StringAssert.Contains("not a single window broken", string.Join(" ", mission.LastPage.notes));
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L04_GrandHotel#1");
        }

        /// <summary>Scope up, hold over for drop and wind (gusts held steady), fire, wait for the journal page.</summary>
        IEnumerator Shoot(NpcBrain target)
        {
            var wind = Object.FindFirstObjectByType<WindManager>();
            var now = wind.Current;
            wind.Configure(now.magnitude, Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg, 0f);

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            var aim = Object.FindFirstObjectByType<AimController>();
            var profile = Object.FindFirstObjectByType<RifleController>().Ballistics;
            Vector3 chest = Chest(target);
            Vector3 eye = aim.transform.position;
            Vector3 right = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(chest - eye, Vector3.up).normalized);
            float distance = Vector3.Distance(eye, chest);
            float elevation = BallisticsMath.ZeroElevation(profile);
            float drop = BallisticsMath.Flight(profile, elevation, distance).height;
            float drift = BallisticsMath.WindDrift(profile, elevation, distance, Vector3.Dot(WindManager.Sample(eye), right));
            aim.LookAt(chest - Vector3.up * drop - right * drift);
            yield return null;
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            var mission = MissionManager.Current;
            float end = Time.realtimeSinceStartup + 20f; // a kill plays the slow bullet-cam first
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);
        }
    }
}
