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
    /// Step 5e: Embassy Gala. Two targets and a body double; only the real Dealer takes the silver briefcase
    /// at the gazebo; drop one and the other runs (on Calm after a few seconds' freeze); the page waits
    /// for both. Two quick kills with the double untouched meet both challenges.
    /// </summary>
    public class Level7Tests : InputTestFixture
    {
        const string Scene = "L07_EmbassyGala";
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            Difficulty.ForgetLoaded();
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            Difficulty.ForgetLoaded();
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

        static HandoverEvent Handover => HandoverEvent.Current;
        static NpcBrain Dealer => Handover.Dealer;
        static NpcBrain Buyer => Handover.Buyer;
        static NpcBrain BodyDouble => NpcBrain.All.Single(n => n.GetComponent<Decoy>() != null);

        [UnityTest]
        public IEnumerator Dossier_NamesBothTargets_AndTheDoubleDressesLikeTheDealer()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "Embassy Gala must be in Build Settings");
            yield return Load(begin: false);

            Assert.AreEqual(2, NpcBrain.All.Count(n => n.IsTarget), "Two targets");
            Assert.IsFalse(BodyDouble.IsTarget, "The double is not a target");
            var dealerLook = Dealer.GetComponent<NpcAppearance>().Current;
            var doubleLook = BodyDouble.GetComponent<NpcAppearance>().Current;
            Assert.AreEqual(dealerLook.jacket, doubleLook.jacket);
            Assert.AreEqual(dealerLook.tieColor, doubleLook.tieColor);
            Assert.AreEqual(Buyer, Handover.Holder, "She brings the case");

            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("The Dealer & The Buyer", texts);
            StringAssert.Contains("navy tuxedo", texts);
            StringAssert.Contains("red evening dress", texts);
            StringAssert.Contains("Both targets within 5 s · Leave the decoy untouched", texts);
        }

        [UnityTest]
        public IEnumerator Handover_BothStandStill_OnlyTheRealDealerTakesTheCase_InViewOfAllThree()
        {
            yield return Load();
            yield return BringThemToTheGazebo();

            Handover.SetClock(Handover.HandoverAt + 1f);
            Assert.AreEqual(HandoverPhase.Handover, Handover.Phase);
            yield return null; // the note updates
            Assert.AreEqual("The handover · now", Object.FindFirstObjectByType<EventNote>().Text);
            Assert.AreEqual(Buyer, Handover.Holder);

            Handover.SetClock(Handover.HandoverAt + Handover.HandoverSeconds / 2f + 0.5f);
            Assert.AreEqual(Dealer, Handover.Holder, "Halfway through, the case changes hands");
            Assert.AreEqual(Dealer.transform, GameObject.Find("Silver Briefcase").transform.parent);
            Assert.IsTrue(Dealer.IsInStillMoment && Buyer.IsInStillMoment, "Both still for the whole handover");

            // Both in view of every position, 250–400 m away (people aside, nothing in the way)
            foreach (var vantage in Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None))
                foreach (var person in new[] { Dealer, Buyer })
                {
                    Vector3 eye = vantage.transform.position;
                    Vector3 chest = person.transform.position + Vector3.up * 1.15f;
                    Assert.That(Vector3.Distance(eye, chest), Is.InRange(250f, 400f), vantage.DisplayName);
                    var blocker = Physics.RaycastAll(eye, (chest - eye).normalized, Vector3.Distance(eye, chest), ~0, QueryTriggerInteraction.Ignore)
                        .FirstOrDefault(h => h.collider.GetComponentInParent<NpcBrain>() == null);
                    Assert.IsNull(blocker.collider, $"{vantage.DisplayName} should see {person.name} (blocked by {blocker.collider?.name})");
                }

            Handover.SetClock(Handover.HandoverAt + Handover.HandoverSeconds + 1f);
            Assert.AreEqual(HandoverPhase.Over, Handover.Phase);
            Assert.IsFalse(Dealer.HasAppointment || Buyer.HasAppointment, "Back to mingling");
            Assert.AreEqual(Dealer, Handover.Holder, "He keeps it");
        }

        [UnityTest]
        public IEnumerator Calm_TheBuyerFreezes_ASecondQuickShotFinishes_WithBothChallenges()
        {
            yield return Load();
            yield return BringThemToTheGazebo();
            Handover.SetClock(Handover.HandoverAt + 1f);
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);

            yield return Shoot(Dealer);
            Assert.IsTrue(Dealer.IsDown);
            yield return WaitForBulletCam();
            var mission = MissionManager.Current;
            Assert.AreEqual(MissionPhase.Playing, mission.Phase, "One down, one to go: no page yet");
            Assert.AreEqual(NpcState.Looking, Buyer.State, "On Calm she freezes for a moment");

            yield return new WaitForSeconds(1.5f); // the bolt
            yield return Shoot(Buyer);
            float end = Time.realtimeSinceStartup + 20f;
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Both down → the page");
            var page = mission.LastPage;
            Assert.AreEqual("The Dealer & The Buyer", page.targetName);
            Assert.AreEqual(2, page.shotsFired);
            CollectionAssert.Contains(page.stamps, Stamp.OneShot, "A bullet each, none wasted");
            string notes = string.Join(" ", page.notes);
            StringAssert.Contains("both down within 5 s", notes);
            StringAssert.Contains("body double went home safe", notes);
            CollectionAssert.Contains(SaveStore.Data.finishedLevels, Scene, "Chapter 7 finished");
        }

        [UnityTest]
        public IEnumerator Normal_TheBuyerRunsAtOnce_ForTheGate_AndThePageWaits()
        {
            Difficulty.Set(Difficulty.Catalog.profiles.First(p => p.displayName == "Normal"));
            yield return Load();
            yield return BringThemToTheGazebo();
            Handover.SetClock(Handover.HandoverAt + 1f);
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);

            yield return Shoot(Dealer);
            Release(gamepad.leftTrigger);
            Assert.IsTrue(Dealer.IsDown);
            yield return WaitForBulletCam();
            Assert.AreEqual(NpcState.Escape, Buyer.State, "On Normal she runs at once");

            // She doesn't stop when the town quietens, and makes it out through the gate
            float end = Time.realtimeSinceStartup + 40f;
            while (!Buyer.IsHidden && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(Buyer.IsHidden, "Out through the gate");
            Assert.Less(Buyer.transform.position.z, 256f, "The gate, not the garage");
            Assert.AreEqual(MissionPhase.Playing, MissionManager.Current.Phase, "No page with one target still out there (Normal never fails)");
        }

        /// <summary>Start the handover's walk, then put them on their spots (as if they'd walked there).</summary>
        static IEnumerator BringThemToTheGazebo()
        {
            Handover.SetClock(Handover.HandoverAt - 20f);
            yield return null;
            foreach (var (person, spot) in new[] { (Dealer, "Dealer Spot (gazebo)"), (Buyer, "Buyer Spot (gazebo)") })
            {
                var at = GameObject.Find(spot).transform;
                person.GetComponent<NavMeshAgent>().Warp(at.position);
                person.KeepAppointment(at); // Warp clears the path: ask again
            }
            Physics.SyncTransforms();
            float end = Time.realtimeSinceStartup + 5f;
            while (!(Dealer.IsInStillMoment && Buyer.IsInStillMoment) && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(Dealer.IsInStillMoment && Buyer.IsInStillMoment, "Both waiting at the gazebo");
        }

        static IEnumerator WaitForBulletCam()
        {
            var cam = Object.FindFirstObjectByType<BulletCam>();
            yield return null;
            float end = Time.realtimeSinceStartup + 20f;
            while (cam != null && cam.IsPlaying && Time.realtimeSinceStartup < end) yield return null;
        }

        IEnumerator Fire()
        {
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            yield return null;
        }

        /// <summary>Scope already up: hold over for drop and wind (gusts steadied), fire, wait for the hit.</summary>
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
            var health = target.GetComponent<Health>();
            float end = Time.realtimeSinceStartup + 20f; // the slow bullet-cam may play first
            while (!health.IsDead && Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
