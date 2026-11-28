using SniperGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace SniperGame.Input
{
    /// <summary>
    /// The PC input source: reads keyboard, mouse and gamepad through the generated
    /// GameInputActions class and answers the IPlayerInput questions gameplay asks.
    /// Put one in each scene (the scene builders do this for you).
    /// </summary>
    [DefaultExecutionOrder(-100)] // runs before gameplay scripts, so this frame's button states are ready
    public class PcPlayerInput : MonoBehaviour, IPlayerInput
    {
        [SerializeField] ControlSettings settings;

        /// <summary>Mouse movement smaller than this (in pixels) won't switch prompts away from the controller.</summary>
        const float MouseSwitchThreshold = 3f;

        GameInputActions actions;
        InputAction[] allActions;
        bool scopeToggledOn;
        System.IDisposable anyButton;

        public ControlSettings Settings => settings;

        // IPlayerInput: values are refreshed once per frame in Update
        public bool IsScoping { get; private set; }
        public bool FirePressed { get; private set; }
        public bool HoldBreathHeld { get; private set; }
        public int ZoomStep { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool BinocularsPressed { get; private set; }
        public int ChangePositionStep { get; private set; }
        public bool PausePressed { get; private set; }
        public ControlDevice ActiveDevice => ActiveDeviceTracker.Current;

        void Awake()
        {
            if (settings == null)
                Debug.LogWarning("[PcPlayerInput] No ControlSettings assigned; using default values.", this);
            settings = SettingsStore.Resolve(settings); // the player's saved copy, not the defaults asset

            actions = new GameInputActions();
            allActions = actions.Gameplay.Get().actions.ToArray();
        }

        void OnEnable()
        {
            actions.Gameplay.Enable();
            GameServices.Register(this);

            // Any button on any device also switches prompts, even while a menu has gameplay switched off
            anyButton = InputSystem.onAnyButtonPress.Call(control => ActiveDeviceTracker.Report(ActiveDeviceTracker.Classify(control.device)));
        }

        void OnDisable()
        {
            actions.Gameplay.Disable();
            GameServices.Unregister(this);
            anyButton?.Dispose();
        }

        void OnDestroy() => actions?.Dispose();

        void Update()
        {
            var g = actions.Gameplay;

            if (settings.scopeMode == ScopeMode.Toggle)
            {
                if (g.Scope.WasPressedThisFrame())
                    scopeToggledOn = !scopeToggledOn;
                IsScoping = scopeToggledOn;
            }
            else
            {
                IsScoping = g.Scope.IsPressed();
            }

            FirePressed = g.Fire.WasPressedThisFrame();
            HoldBreathHeld = g.HoldBreath.IsPressed();
            ZoomStep = (g.ZoomIn.WasPressedThisFrame() ? 1 : 0) - (g.ZoomOut.WasPressedThisFrame() ? 1 : 0);
            ReloadPressed = g.Reload.WasPressedThisFrame();
            BinocularsPressed = g.Binoculars.WasPressedThisFrame();
            PausePressed = g.Pause.WasPressedThisFrame();

            ChangePositionStep = 0;
            if (g.ChangePosition.WasPressedThisFrame())
            {
                // Tab and RB give +1, LB gives -1
                float value = g.ChangePosition.ReadValue<float>();
                ChangePositionStep = value > 0.1f ? 1 : value < -0.1f ? -1 : 0;
            }

            TrackActiveDevice();
        }

        public Vector2 ReadLookDegrees(in AimContext context, float deltaTime)
        {
            bool usingGamepad = ActiveDevice.IsGamepad();
            Vector2 degrees = Vector2.zero;

            // Mouse: the delta is already "how far it moved this frame", so no deltaTime here.
            var look = actions.Gameplay.Look;
            if (look.activeControl != null && look.activeControl.device is Mouse)
            {
                Vector2 mouse = look.ReadValue<Vector2>() * (settings.mouseSensitivity * ControlSettings.MouseDegreesPerCount);
                if (settings.invertYMouse) mouse.y = -mouse.y;
                degrees += mouse;
            }

            // Gamepad: read the raw stick (skipping Unity's built-in dead zone) so our own
            // dead zone and response curve from ControlSettings are the only shaping applied.
            if (usingGamepad && Gamepad.current != null && look.enabled)
            {
                Vector2 raw = Gamepad.current.rightStick.ReadUnprocessedValue();
                Vector2 shaped = StickResponse.Apply(raw, settings.stickDeadzone, settings.stickCurveExponent);
                Vector2 stick = shaped * (settings.gamepadDegreesPerSecond * deltaTime);
                if (settings.invertYGamepad) stick.y = -stick.y;
                degrees += stick;
            }

            // Scoped: divide by the zoom so the reticle moves the same distance on screen at 4x, 8x and 12x.
            if (context.Magnification > 1.01f)
                degrees *= settings.scopedSensitivity / context.Magnification;

            if (context.IsOverTarget && settings.IsAimSlowdownOn(usingGamepad))
                degrees *= settings.aimSlowdownMultiplier;

            return degrees;
        }

        public void SetGameplayEnabled(bool enabled)
        {
            var pause = actions.Gameplay.Pause;
            foreach (var action in allActions)
            {
                if (action == pause) continue; // Pause always works, so the menu can be closed
                if (enabled) action.Enable();
                else action.Disable();
            }
            if (!enabled) scopeToggledOn = false;
        }

        /// <summary>Reports the device behind any action used this frame, so prompts can switch.</summary>
        void TrackActiveDevice()
        {
            var look = actions.Gameplay.Look;
            foreach (var action in allActions)
            {
                var control = action.activeControl;
                if (control == null || !action.WasPerformedThisFrame())
                    continue;

                // Ignore tiny mouse nudges, so bumping the desk doesn't flip the prompts back to the mouse
                if (action == look && control.device is Mouse &&
                    look.ReadValue<Vector2>().sqrMagnitude < MouseSwitchThreshold * MouseSwitchThreshold)
                    continue;

                ActiveDeviceTracker.Report(ActiveDeviceTracker.Classify(control.device));
            }
        }
    }
}
