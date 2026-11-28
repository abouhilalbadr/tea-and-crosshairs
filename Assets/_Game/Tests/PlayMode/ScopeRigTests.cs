using System.Collections;
using NUnit.Framework;
using SniperGame.Player;
using SniperGame.Weapons;
using SniperGame.NPC;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Loads the ScopeTest scene with a simulated controller and checks the step (b) rig:
    /// scope zoom, binocular tagging, breath, vantage switching and turn limits.
    /// </summary>
    public class ScopeRigTests : InputTestFixture
    {
        Gamepad gamepad;
        AimController aim;
        ScopeController scope;
        BinocularsController binoculars;
        BreathController breath;
        AimTargetProbe probe;
        VantagePointSwitcher switcher;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            Time.timeScale = 1f;
            base.TearDown();
        }

        IEnumerator LoadScene()
        {
            SceneManager.LoadScene("ScopeTest");
            yield return null;
            yield return null;
            aim = Object.FindFirstObjectByType<AimController>();
            scope = aim.GetComponent<ScopeController>();
            binoculars = aim.GetComponent<BinocularsController>();
            breath = aim.GetComponent<BreathController>();
            probe = aim.GetComponent<AimTargetProbe>();
            switcher = aim.GetComponent<VantagePointSwitcher>();
        }

        static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        Vector3 BodyOf(string dummyName) => GameObject.Find(dummyName).transform.Find("Body").position;

        [UnityTest]
        public IEnumerator Scope_RaisesTo4x_AndZoomsTo12x()
        {
            yield return LoadScene();
            Press(gamepad.leftTrigger);
            yield return Wait(0.6f);

            Assert.IsTrue(scope.IsScoped);
            Assert.AreEqual(4f, scope.CurrentMagnification, 0.05f);
            Assert.AreEqual(16.43f, Camera.main.fieldOfView, 0.1f);
            Assert.AreEqual(1f, GameObject.Find("Scope View").GetComponent<CanvasGroup>().alpha, 0.01f, "Scope overlay should be showing");

            yield return Tap(gamepad.dpad.up);
            yield return Tap(gamepad.dpad.up);
            yield return Wait(0.6f);
            Assert.AreEqual(12f, scope.CurrentMagnification, 0.1f);

            Release(gamepad.leftTrigger);
            yield return Wait(0.6f);
            Assert.IsFalse(scope.IsScoped);
            Assert.AreEqual(60f, Camera.main.fieldOfView, 0.3f);
        }

        [UnityTest]
        public IEnumerator Binoculars_Zoom6x_AndFireTagsThePerson()
        {
            yield return LoadScene();
            aim.LookAt(BodyOf("Dummy 150 m"));
            yield return Tap(gamepad.buttonNorth);
            yield return Wait(0.6f);

            Assert.IsTrue(binoculars.IsActive);
            Assert.AreEqual(6f, scope.CurrentMagnification, 0.05f);
            Assert.IsTrue(probe.IsOverTarget, "The probe should see the dummy's hitbox");
            Assert.AreEqual(150f, probe.Distance, 2f);

            yield return Tap(gamepad.rightTrigger);
            var person = GameObject.Find("Dummy 150 m").GetComponent<Taggable>();
            Assert.IsTrue(person.IsTagged);
            Assert.Contains(person, (System.Collections.ICollection)Taggable.AllTagged);

            yield return Tap(gamepad.buttonNorth);
            Assert.IsFalse(binoculars.IsActive);
        }

        [UnityTest]
        public IEnumerator Scope_CannotRaiseWhileBinocularsAreUp()
        {
            yield return LoadScene();
            yield return Tap(gamepad.buttonNorth);
            Press(gamepad.leftTrigger);
            yield return Wait(0.3f);
            Assert.IsFalse(scope.IsScoped);
            Assert.AreEqual(6f, scope.TargetMagnification);
            Release(gamepad.leftTrigger);
        }

        [UnityTest]
        public IEnumerator HoldBreath_WhileScoped_SteadiesAndDrains()
        {
            yield return LoadScene();
            Press(gamepad.leftTrigger);
            yield return Wait(0.5f);
            Press(gamepad.leftStickButton);
            yield return Wait(1f);

            Assert.IsTrue(breath.IsHolding);
            Assert.Less(breath.Breath01, 0.95f);
            Assert.AreEqual(0.1f, breath.SwayMultiplier, 0.0001f);

            Release(gamepad.leftStickButton);
            Release(gamepad.leftTrigger);
            yield return null;
            Assert.IsFalse(breath.IsHolding);
        }

        [UnityTest]
        public IEnumerator HoldBreath_DoesNothingWhenNotZoomed()
        {
            yield return LoadScene();
            Press(gamepad.leftStickButton);
            yield return Wait(0.5f);
            Assert.IsFalse(breath.IsHolding);
            Assert.AreEqual(1f, breath.Breath01, 0.0001f);
            Release(gamepad.leftStickButton);
        }

        [UnityTest]
        public IEnumerator RightShoulder_FadesToNextVantagePoint()
        {
            yield return LoadScene();
            Assert.AreEqual("Rooftop", switcher.Current.DisplayName);

            yield return Tap(gamepad.rightShoulder);
            Assert.IsTrue(switcher.IsSwitching);
            Assert.IsTrue(aim.Locked, "Aiming is frozen during the fade");

            yield return Wait(2.3f);
            Assert.IsFalse(switcher.IsSwitching);
            Assert.AreEqual("Water tower", switcher.Current.DisplayName);
            Assert.AreEqual(switcher.Current.transform.position, aim.transform.position);
            Assert.AreEqual(0f, Object.FindFirstObjectByType<ScreenFader>().GetComponent<CanvasGroup>().alpha, 0.01f);

            yield return Tap(gamepad.leftShoulder);
            yield return Wait(2.3f);
            Assert.AreEqual("Rooftop", switcher.Current.DisplayName, "LB goes back");
        }

        [UnityTest]
        public IEnumerator Turning_StopsAtTheVantageLimits()
        {
            yield return LoadScene();
            float centre = switcher.Current.CenterYaw;
            Set(gamepad.rightStick, new Vector2(1f, 0f));
            yield return Wait(1.5f); // 160°/s for 1.5 s would be 240° without limits
            Set(gamepad.rightStick, Vector2.zero);

            Assert.AreEqual(switcher.Current.Limits.yawHalfRange, Mathf.DeltaAngle(centre, aim.Yaw), 0.01f);
        }
    }
}
