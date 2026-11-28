using UnityEngine.InputSystem;

namespace SniperGame.UI
{
    /// <summary>Small menu-only button checks shared by the cards (settings tabs, journal pages).</summary>
    public static class MenuInput
    {
        /// <summary>+1 for RB / R1 / E, -1 for LB / L1 / Q, 0 otherwise (this frame).</summary>
        public static int ShoulderStep()
        {
            var pad = Gamepad.current;
            var keys = Keyboard.current;
            if ((pad != null && pad.rightShoulder.wasPressedThisFrame) || (keys != null && keys.eKey.wasPressedThisFrame)) return 1;
            if ((pad != null && pad.leftShoulder.wasPressedThisFrame) || (keys != null && keys.qKey.wasPressedThisFrame)) return -1;
            return 0;
        }
    }
}
