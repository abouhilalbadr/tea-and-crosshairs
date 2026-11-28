using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Vehicles;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step 5b: Mountain Pass. Moreau rides in the middle SUV with two bodyguards behind; at the checkpoint
    /// he steps out to smoke, in view of both positions (350–550 m); shot tyres stop the convoy and he gets
    /// out with the street alarmed; at full alert the convoy races off and comes back once things calm
    /// down; a shot at the checkpoint finishes chapter 5 with the bodyguards untouched; and a shot through
    /// the window of the moving SUV meets "Hit while the convoy is moving".
    /// </summary>
    public class Level5Tests : InputTestFixture
    {
        const string Scene = "L05_MountainPass";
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

        static Convoy Convoy => Object.FindFirstObjectByType<Convoy>();
        static CarPassenger Moreau => Object.FindObjectsByType<CarPassenger>(FindObjectsSortMode.None).First(p => p.GetComponent<TargetData>() != null);
        static float StopDistance => Convoy.Path.NearestDistance(Object.FindFirstObjectByType<VehicleStop>().transform.position);

        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator ThePass_HasTheConvoy_MoreauInTheMiddle_BodyguardsBehind()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "Mountain Pass must be in Build Settings");
            yield return Load(begin: false);
            var convoy = Convoy;
            Assert.AreEqual(3, convoy.Vehicles.Count, "A three-car convoy");
            var moreau = Moreau;
            Assert.AreEqual("Ilan Moreau", moreau.GetComponent<TargetData>().Profile.targetName);
            Assert.IsTrue(moreau.Brain.IsRiding);
            Assert.AreSame(convoy.Vehicles[1], moreau.GetComponentInParent<Vehicle>(), "In the middle SUV");
            Assert.AreEqual(2, Guard.All.Count, "Two bodyguards");
            Assert.IsTrue(Guard.All.All(g => g.GetComponentInParent<Vehicle>() == convoy.Vehicles[2]), "Riding behind him");
            Assert.AreEqual(2, Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Length, "Radio mast and rock ledge");

            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("Ilan Moreau", texts);
            StringAssert.Contains("Grey suit, sunglasses", texts);
            StringAssert.Contains("Hit while the convoy is moving · Bodyguards untouched", texts);
        }

        [UnityTest]
        public IEnumerator AtTheCheckpoint_MoreauStepsOutToSmoke_InViewOfBothPositions()
        {
            yield return Load();
            var convoy = Convoy;
            convoy.JumpTo(StopDistance - 60f);
            yield return WaitFor(() => convoy.HaltedAt == "the checkpoint", 15f);
            Assert.AreEqual("the checkpoint", convoy.HaltedAt);

            var moreau = Moreau.Brain;
            yield return WaitFor(() => moreau.IsInStillMoment, 8f);
            Assert.IsFalse(moreau.IsRiding, "Out of the car");
            Assert.IsTrue(moreau.IsInStillMoment, "Smoking, standing still");

            var chest = moreau.BodyCentre;
            foreach (var vantage in Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None))
            {
                Vector3 eye = vantage.transform.position;
                Assert.That(Vector3.Distance(eye, chest), Is.InRange(350f, 550f), vantage.DisplayName);
                // The first thing the line meets should be Moreau himself
                bool seen = !Physics.Linecast(eye, chest, out var hit, SniperGame.Combat.GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore)
                            || hit.transform.IsChildOf(moreau.transform);
                Assert.IsTrue(seen, $"{vantage.DisplayName} should see him (blocked by {hit.collider?.name} on {hit.transform?.root.name})");
            }
        }

        [UnityTest]
        public IEnumerator ShotTyres_StopTheConvoy_HeGetsOut_AndTheStreetIsAlarmed()
        {
            yield return Load();
            var convoy = Convoy;
            convoy.JumpTo(StopDistance - 300f); // on the middle row, well before the checkpoint
            yield return new WaitForSeconds(0.5f);
            var suv = convoy.Vehicles[1];
            suv.HitTyre(suv.transform.position);
            suv.HitTyre(suv.transform.position);
            Assert.IsTrue(convoy.IsForcedStop);
            Assert.GreaterOrEqual(AlertManager.Current.Level, 67f, "Straight to Alarmed");

            var moreau = Moreau.Brain;
            yield return WaitFor(() => !moreau.IsRiding, 6f);
            Assert.IsFalse(moreau.IsRiding, "He gets out to look");
        }

        [UnityTest]
        public IEnumerator AtFullAlert_TheConvoyRacesOff_ThenComesBack()
        {
            yield return Load();
            var convoy = Convoy;
            AlertManager.Current.CalmDownSeconds = 2f;
            AlertManager.Current.Raise(100f, convoy.Vehicles[1].transform.position);
            yield return null;
            Assert.IsTrue(convoy.IsDrivingAway, "Off it goes with him inside");

            yield return WaitFor(() => convoy.IsGone, 30f);
            Assert.IsTrue(convoy.IsGone, "Out of sight: he got away");
            yield return WaitFor(() => !convoy.IsGone, 6f);
            Assert.IsFalse(convoy.IsGone, "Back once the valley has calmed down");
            Assert.IsTrue(Moreau.Brain.IsRiding, "With him in his seat");
        }

        [UnityTest]
        public IEnumerator AShotAtTheCheckpoint_FromTheMast_FinishesChapter5_BodyguardsUntouched()
        {
            yield return Load();
            var convoy = Convoy;
            convoy.JumpTo(StopDistance - 40f);
            var moreau = Moreau.Brain;
            yield return WaitFor(() => moreau.IsInStillMoment, 15f);
            Assert.IsTrue(moreau.IsInStillMoment);

            yield return Shoot(moreau, Vector3.zero, head: false);

            var mission = MissionManager.Current;
            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Moreau down → journal page");
            Assert.AreEqual("Mountain Pass", mission.LastPage.levelTitle);
            StringAssert.Contains("the bodyguards were never touched", string.Join(" ", mission.LastPage.notes));
            CollectionAssert.Contains(SaveStore.Data.finishedLevels, Scene, "Chapter 5 finished");
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L05_MountainPass#1");
            CollectionAssert.DoesNotContain(SaveStore.Data.challengesMet, "L05_MountainPass#0", "He was standing still");
        }

        [UnityTest]
        public IEnumerator AShotThroughTheWindowOfTheMovingSuv_MeetsHitWhileMoving()
        {
            yield return Load();
            var convoy = Convoy;
            // Slow the convoy right down (it still counts as moving), so the test's lead is exact
            foreach (var field in new[] { "cruiseSpeed", "bendSpeed" })
                typeof(Convoy).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(convoy, 0.8f);
            // The top row, well before the checkpoint: heading east, so his side window (he sits rear right) faces the
            // mast. (On the middle row the SUV drives away from the mast, and only its closed back shows: no way in.)
            convoy.JumpTo(StopDistance - 90f);
            yield return new WaitForSeconds(1f);
            Assert.That(convoy.Speed, Is.InRange(0.6f, 0.9f));

            var moreau = Moreau.Brain;
            var window = moreau.GetComponentInParent<SniperGame.Vehicles.Vehicle>().transform.Find("Window Right").GetComponent<SniperGame.Combat.GlassPane>();
            yield return Shoot(moreau, convoy.Path.ForwardAt(convoy.Distance - convoy.Gap) * convoy.Speed, head: true);

            var mission = MissionManager.Current;
            Assert.IsTrue(window.IsBroken, "The bullet went in through his side window (the car's metal stops bullets)");
            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Moreau down → journal page");
            StringAssert.Contains("you hit him on the move", string.Join(" ", mission.LastPage.notes));
            CollectionAssert.Contains(SaveStore.Data.challengesMet, "L05_MountainPass#0");
        }

        [UnityTest]
        public IEnumerator FromBehind_TheSuvsMetalStopsTheBullet()
        {
            yield return Load();
            var convoy = Convoy;
            foreach (var field in new[] { "cruiseSpeed", "bendSpeed" })
                typeof(Convoy).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(convoy, 0.8f);
            convoy.JumpTo(StopDistance - 330f); // the middle row: driving away from the mast, its closed back towards you
            yield return new WaitForSeconds(1f);

            var moreau = Moreau.Brain;
            string landed = "nothing";
            System.Action<SniperGame.Weapons.ShotReport> note = r =>
                landed = r.Collider != null ? $"{r.Collider.name} of {(r.Collider.transform.parent != null ? r.Collider.transform.parent.name : "-")}" : "nothing";
            SniperGame.Weapons.Projectile.Landed += note;
            yield return Shoot(moreau, convoy.Path.ForwardAt(convoy.Distance - convoy.Gap) * convoy.Speed, head: true, wait: 3f);
            SniperGame.Weapons.Projectile.Landed -= note;

            Assert.IsFalse(moreau.GetComponent<SniperGame.Combat.Health>().IsDead, $"A shot at him through the back of the SUV must not reach him (it landed on {landed})");
            StringAssert.Contains("Upper Body", landed, "It stops on the cabin's metal");
            Assert.AreEqual(MissionPhase.Playing, MissionManager.Current.Phase);
        }

        /// <summary>From the radio mast: scope up, hold breath, hold over for drop and wind (gusts steadied), lead a mover, fire, wait for the page.</summary>
        IEnumerator Shoot(NpcBrain target, Vector3 velocity, bool head, float wait = 20f)
        {
            var wind = Object.FindFirstObjectByType<WindManager>();
            var now = wind.Current;
            wind.Configure(now.magnitude, Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg, 0f);

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            Press(gamepad.leftStickButton);
            yield return new WaitForSeconds(0.3f);
            var aim = Object.FindFirstObjectByType<AimController>();
            var profile = Object.FindFirstObjectByType<RifleController>().Ballistics;
            Vector3 point = head ? target.transform.Find("Head").position : target.transform.Find("Body").position;
            Vector3 eye = aim.transform.position;
            Vector3 right = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(point - eye, Vector3.up).normalized);
            float distance = Vector3.Distance(eye, point);
            float elevation = BallisticsMath.ZeroElevation(profile);
            var flight = BallisticsMath.Flight(profile, elevation, distance);
            float drift = BallisticsMath.WindDrift(profile, elevation, distance, Vector3.Dot(WindManager.Sample(eye), right));
            aim.LookAt(point + velocity * (flight.time + 2f * Time.deltaTime) - Vector3.up * flight.height - right * drift);
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            Release(gamepad.leftStickButton);
            var mission = MissionManager.Current;
            float end = Time.realtimeSinceStartup + wait; // a kill may play the slow bullet-cam first
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);
        }
    }
}
