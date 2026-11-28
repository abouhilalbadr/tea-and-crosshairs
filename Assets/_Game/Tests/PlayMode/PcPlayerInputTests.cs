using System.Collections;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Loads the ScopeTest scene with simulated devices and checks that each action
    /// reaches gameplay through IPlayerInput, and that device switching works.
    /// </summary>
    public class PcPlayerInputTests : InputTestFixture
    {
        Keyboard keyboard;
        Mouse mouse;
        Gamepad gamepad;

        IPlayerInput Input => GameServices.PlayerInput;

        /// <summary>The base class swaps in a fresh, simulated input system first; then we add our fake devices.</summary>
        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        /// <summary>Remove the scene's objects while the simulated input system still exists, then restore the real one.</summary>
        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator LoadScene()
        {
            SceneManager.LoadScene("ScopeTest");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneRegistersInputAndHaptics()
        {
            yield return LoadScene();
            Assert.IsNotNull(Input, "PcPlayerInput did not register with GameServices");
            Assert.IsInstanceOf<GamepadHaptics>(GameServices.Haptics);
        }

        [UnityTest]
        public IEnumerator RightTrigger_FiresAndSwitchesToGamepad()
        {
            yield return LoadScene();
            Press(gamepad.rightTrigger);
            yield return null;
            Assert.IsTrue(Input.FirePressed, "RT should fire");
            Assert.IsTrue(Input.ActiveDevice.IsGamepad(), "Device should switch to controller");
            yield return null;
            Assert.IsFalse(Input.FirePressed, "Fire is only true on the frame it was pressed");
            Release(gamepad.rightTrigger);
        }

        [UnityTest]
        public IEnumerator BigMouseMove_SwitchesBackToKeyboardMouse()
        {
            yield return LoadScene();
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);

            Set(mouse.delta, new Vector2(40f, 0f));
            yield return null;
            Assert.AreEqual(ControlDevice.KeyboardMouse, Input.ActiveDevice);
        }

        [UnityTest]
        public IEnumerator PlayStationPad_IsRecognised()
        {
            yield return LoadScene();
            // The base PlayStation pad type: real PS4/PS5 pads derive from it. (The HID-specific
            // DualShock4GamepadHID can't take simulated presses in tests because of its raw report format.)
            var ps4 = InputSystem.AddDevice<DualShockGamepad>();
            Assert.AreEqual(ControlDevice.PlayStation, ActiveDeviceTracker.Classify(InputSystem.AddDevice<DualShock4GamepadHID>()),
                "A real PS4 pad type must be classed as PlayStation");
            Press(ps4.rightTrigger);
            yield return null;
            Assert.AreEqual(ControlDevice.PlayStation, Input.ActiveDevice);
            Release(ps4.rightTrigger);
        }

        [UnityTest]
        public IEnumerator XboxPad_IsRecognised()
        {
            yield return LoadScene();
            var xbox = InputSystem.AddDevice<XInputController>();
            Press(xbox.rightTrigger);
            yield return null;
            Assert.AreEqual(ControlDevice.Xbox, Input.ActiveDevice);
            Release(xbox.rightTrigger);
        }

        [UnityTest]
        public IEnumerator ChangePosition_TabAndShoulders()
        {
            yield return LoadScene();
            Press(keyboard.tabKey);
            yield return null;
            Assert.AreEqual(1, Input.ChangePositionStep, "Tab = next position");
            Release(keyboard.tabKey);
            yield return null;

            Press(gamepad.leftShoulder);
            yield return null;
            Assert.AreEqual(-1, Input.ChangePositionStep, "LB = previous position");
            Release(gamepad.leftShoulder);
            yield return null;

            Press(gamepad.rightShoulder);
            yield return null;
            Assert.AreEqual(1, Input.ChangePositionStep, "RB = next position");
            Release(gamepad.rightShoulder);
        }

        [UnityTest]
        public IEnumerator ScopeHold_And_ZoomSteps()
        {
            yield return LoadScene();
            Press(mouse.rightButton);
            yield return null;
            Assert.IsTrue(Input.IsScoping, "Right mouse held = scoped");

            Press(gamepad.dpad.up);
            yield return null;
            Assert.AreEqual(1, Input.ZoomStep, "D-pad up = zoom in");
            Release(gamepad.dpad.up);

            Release(mouse.rightButton);
            yield return null;
            Assert.IsFalse(Input.IsScoping, "Released = unscoped (hold mode)");
        }

        [UnityTest]
        public IEnumerator ButtonsReachGameplay()
        {
            yield return LoadScene();
            Press(keyboard.leftShiftKey);
            Press(keyboard.rKey);
            Press(gamepad.buttonNorth);
            yield return null;
            Assert.IsTrue(Input.HoldBreathHeld, "Shift = hold breath");
            Assert.IsTrue(Input.ReloadPressed, "R = reload");
            Assert.IsTrue(Input.BinocularsPressed, "Y = binoculars");
            Release(keyboard.leftShiftKey);
            Release(keyboard.rKey);
            Release(gamepad.buttonNorth);
        }

        [UnityTest]
        public IEnumerator Pause_DisablesGameplayButNotPause()
        {
            yield return LoadScene();
            Input.SetGameplayEnabled(false);
            Press(gamepad.rightTrigger);
            Press(gamepad.startButton);
            yield return null;
            Assert.IsFalse(Input.FirePressed, "Fire must be ignored while paused");
            Assert.IsTrue(Input.PausePressed, "Pause must still work so the menu can close");
            Release(gamepad.rightTrigger);
            Release(gamepad.startButton);
            Input.SetGameplayEnabled(true);
        }

        [UnityTest]
        public IEnumerator Look_IsSlowerWhenScoped()
        {
            yield return LoadScene();
            Press(gamepad.buttonSouth); // make the controller the active device
            yield return null;
            Release(gamepad.buttonSouth);

            Set(gamepad.rightStick, new Vector2(1f, 0f));
            yield return null;
            float unscoped = Input.ReadLookDegrees(AimContext.Unscoped, 0.016f).x;
            float scoped = Input.ReadLookDegrees(new AimContext { Magnification = 8f }, 0.016f).x;
            float slowed = Input.ReadLookDegrees(new AimContext { Magnification = 1f, IsOverTarget = true }, 0.016f).x;

            Assert.Greater(unscoped, 0f, "Right stick should turn right");
            Assert.AreEqual(unscoped / 8f, scoped, 0.0001f, "8x scope = 1/8 turn speed");
            Assert.AreEqual(unscoped * 0.6f, slowed, 0.0001f, "Aim slowdown on gamepad = 60% speed");
        }
    }
}
