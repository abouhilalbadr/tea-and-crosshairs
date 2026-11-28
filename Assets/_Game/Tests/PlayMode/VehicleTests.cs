using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step 5a: vehicles. A convoy drives its road keeping its gap and slowing for bends, stops at the
    /// checkpoint, its passenger gets out, stands still and gets back in before it leaves; two tyre hits
    /// stop the convoy and alarm the street; a bullet on a tyre counts; a shot through a car window
    /// breaks it and still reaches the person inside.
    /// </summary>
    public class VehicleTests : InputTestFixture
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
            Time.timeScale = 1f;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load()
        {
            SceneManager.LoadScene("VehicleTest");
            yield return null;
            yield return null;
        }

        static Convoy Convoy => Object.FindFirstObjectByType<Convoy>();
        static CarPassenger Passenger => Object.FindFirstObjectByType<CarPassenger>();

        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Convoy_DrivesItsRoad_KeepsItsGap_AndSlowsForBends()
        {
            yield return Load();
            var convoy = Convoy;
            var passenger = Passenger.GetComponent<NpcBrain>();
            Assert.IsTrue(passenger.IsRiding, "The passenger starts in the car");

            float start = convoy.Distance;
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(convoy.Distance, start + 3f, "It drives");
            float gap = Vector3.Distance(convoy.Vehicles[0].transform.position, convoy.Vehicles[1].transform.position);
            Assert.That(gap, Is.InRange(convoy.Gap - 1f, convoy.Gap + 0.5f), "One car behind the other");
            Assert.Less(Vector3.Distance(passenger.transform.position, convoy.Vehicles[1].transform.position), 1.5f, "The passenger rides along");

            var path = convoy.Path;
            float corner = path.NearestDistance(new Vector3(60f, 0f, 115f));
            float straight = path.NearestDistance(new Vector3(0f, 0f, 190f));
            Assert.Less(convoy.SpeedLimitAt(corner), convoy.SpeedLimitAt(straight) - 3f, "Slower for the bend");
        }

        [UnityTest]
        public IEnumerator AtTheCheckpoint_ThePassengerGetsOut_StandsStill_AndGetsBackIn()
        {
            yield return Load();
            var convoy = Convoy;
            var passenger = Passenger;
            var brain = passenger.GetComponent<NpcBrain>();

            yield return WaitFor(() => convoy.HaltedAt == "the checkpoint", 15f);
            Assert.AreEqual("the checkpoint", convoy.HaltedAt);
            Assert.Less(Vector3.Distance(convoy.Vehicles[0].transform.position, new Vector3(0f, 0f, 108f)), 3f, "The lead car stops level with the checkpoint");

            yield return WaitFor(() => brain.IsInStillMoment, 5f);
            Assert.IsFalse(brain.IsRiding, "Out of the car");
            Assert.IsTrue(brain.IsInStillMoment, "Standing still beside it");
            Assert.Greater(Vector3.Distance(brain.transform.position, convoy.Vehicles[1].transform.position), 2.5f);

            yield return WaitFor(() => convoy.HaltedAt.Length == 0, 15f);
            Assert.IsTrue(brain.IsRiding, "Back in before it leaves");
            yield return new WaitForSeconds(1f);
            Assert.Greater(convoy.Speed, 0.5f, "On its way again");
        }

        [UnityTest]
        public IEnumerator TwoTyreHits_StopTheConvoy_AndAlarmTheStreet()
        {
            yield return Load();
            var convoy = Convoy;
            yield return new WaitForSeconds(1f);
            var suv = convoy.Vehicles[1];

            suv.HitTyre(suv.transform.position);
            yield return null;
            Assert.IsFalse(convoy.IsForcedStop, "One hit isn't enough");
            suv.HitTyre(suv.transform.position);
            Assert.IsTrue(convoy.IsForcedStop);
            Assert.GreaterOrEqual(AlertManager.Current.Level, 67f, "Straight to Alarmed");

            yield return WaitFor(() => convoy.Speed == 0f, 4f);
            float at = convoy.Distance;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(at, convoy.Distance, 0.01f, "Held where it stopped");
        }

        [UnityTest]
        public IEnumerator ABulletOnATyre_CountsAsATyreHit()
        {
            yield return Load();
            var convoy = Convoy;
            yield return WaitFor(() => convoy.HaltedAt == "the checkpoint", 15f);
            var suv = convoy.Vehicles[1];
            // The front tyre on the near (left) side, facing the tower
            var tyre = suv.GetComponentsInChildren<Tyre>().OrderBy(t => Vector3.Distance(t.transform.position, Camera.main.transform.position)).First();

            yield return Shoot(tyre.transform.position);
            Assert.AreEqual(1, suv.TyreHits);
        }

        [UnityTest]
        public IEnumerator AShotThroughACarWindow_BreaksIt_AndReachesThePassenger()
        {
            yield return Load();
            var convoy = Convoy;
            yield return new WaitForSeconds(0.5f);
            convoy.ForceStop(30f); // hold the SUV still on the straight, passenger inside
            yield return WaitFor(() => convoy.Speed == 0f, 4f);
            var brain = Passenger.GetComponent<NpcBrain>();
            Assert.IsTrue(brain.IsRiding);

            yield return Shoot(brain.transform.Find("Head").position);
            var window = convoy.Vehicles[1].transform.Find("Window Left").GetComponent<GlassPane>();
            Assert.IsTrue(window.IsBroken, "The near window shattered");
            Assert.IsTrue(brain.IsDown, "The bullet carried on into the passenger");
        }

        /// <summary>Scope up, hold breath, aim straight at a point (about 120 m: no hold-over needed), fire once.</summary>
        IEnumerator Shoot(Vector3 point)
        {
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            Press(gamepad.leftStickButton);
            yield return new WaitForSeconds(0.3f);
            Object.FindFirstObjectByType<AimController>().LookAt(point);
            yield return null;
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            Release(gamepad.leftStickButton);
            yield return new WaitForSeconds(1f);
            Release(gamepad.leftTrigger);
        }
    }
}
