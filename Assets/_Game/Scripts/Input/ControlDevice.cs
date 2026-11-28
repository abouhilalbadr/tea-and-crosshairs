namespace SniperGame.Input
{
    /// <summary>
    /// The kind of device the player used most recently.
    /// UI uses this to pick button prompts (mouse icons, Xbox letters or PlayStation shapes).
    /// </summary>
    public enum ControlDevice
    {
        KeyboardMouse,
        Xbox,
        PlayStation,
        Gamepad,  // any other controller; shown with Xbox-style prompts
        Touch     // reserved for the future mobile version
    }

    public static class ControlDeviceExtensions
    {
        /// <summary>True for every kind of controller (Xbox, PlayStation or other).</summary>
        public static bool IsGamepad(this ControlDevice device) =>
            device is ControlDevice.Xbox or ControlDevice.PlayStation or ControlDevice.Gamepad;
    }
}
