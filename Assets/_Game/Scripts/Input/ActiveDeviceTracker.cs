using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace SniperGame.Input
{
    /// <summary>
    /// Remembers which device the player used last and announces when it changes,
    /// so button prompts can switch between mouse, Xbox and PlayStation icons.
    /// </summary>
    public static class ActiveDeviceTracker
    {
        public static ControlDevice Current { get; private set; } = ControlDevice.KeyboardMouse;

        /// <summary>Raised when the player switches device (for example, picks up the controller).</summary>
        public static event Action<ControlDevice> Changed;

        public static void Report(ControlDevice device)
        {
            if (device == Current)
                return;
            Current = device;
            Changed?.Invoke(device);
        }

        /// <summary>
        /// Works out what kind of device this is. The base classes used here exist on every
        /// platform; the Windows-, Mac- and console-specific pad classes all derive from them.
        /// </summary>
        public static ControlDevice Classify(InputDevice device)
        {
            if (device is Gamepad)
            {
                // DualSense (PS5) derives from DualShockGamepad too, so this covers PS4 and PS5 pads.
                if (device is DualShockGamepad)
                    return ControlDevice.PlayStation;
                if (device is XInputController)
                    return ControlDevice.Xbox;
                return ControlDevice.Gamepad;
            }
            if (device is Touchscreen)
                return ControlDevice.Touch;
            return ControlDevice.KeyboardMouse;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = ControlDevice.KeyboardMouse;
            Changed = null;
        }
    }
}
