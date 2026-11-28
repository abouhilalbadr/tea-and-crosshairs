using System.Text.RegularExpressions;
using SniperGame.Input;

namespace SniperGame.UI
{
    public enum ControlAction
    {
        Look,
        Scope,
        Fire,
        HoldBreath,
        Zoom,
        Reload,
        Binoculars,
        ChangePosition,
        Pause,
        Confirm,
        Back,
        PrevTab,
        NextTab
    }

    /// <summary>
    /// The name of each button on each device: keyboard &amp; mouse, Xbox (also other pads), PlayStation.
    /// Text for now; button icons can replace these later without changing the callers.
    /// </summary>
    public static class ControlLabels
    {
        static readonly string[,] Table =
        {
            //                 Keyboard & mouse   Xbox              PlayStation
            /* Look */       { "Mouse",           "Right stick",    "Right stick" },
            /* Scope */      { "Right mouse",     "LT",             "L2" },
            /* Fire */       { "Left mouse",      "RT",             "R2" },
            /* HoldBreath */ { "Left Shift",      "L3",             "L3" },
            /* Zoom */       { "Mouse wheel",     "D-pad ↑/↓",      "D-pad ↑/↓" },
            /* Reload */     { "R",               "X",              "Square" },
            /* Binoculars */ { "B",               "Y",              "Triangle" },
            /* Position */   { "Tab",             "LB / RB",        "L1 / R1" },
            /* Pause */      { "Esc",             "Menu",           "Options" },
            /* Confirm */    { "Enter / click",   "A",              "Cross" },
            /* Back */       { "Esc",             "B",              "Circle" },
            /* PrevTab */    { "Q",               "LB",             "L1" },
            /* NextTab */    { "E",               "RB",             "R1" },
        };

        static readonly Regex Token = new Regex(@"\{(\w+)\}");

        public static string Label(ControlAction action, ControlDevice device)
        {
            int column = device == ControlDevice.KeyboardMouse ? 0 : device == ControlDevice.PlayStation ? 2 : 1;
            return Table[(int)action, column];
        }

        /// <summary>
        /// Replaces tokens such as {Fire} or {Scope} with this device's button names:
        /// "Hold {Scope} to aim" → "Hold LT to aim" on an Xbox pad. Unknown tokens are left as they are.
        /// </summary>
        public static string Format(string template, ControlDevice device) =>
            Token.Replace(template ?? "", m =>
                System.Enum.TryParse(m.Groups[1].Value, out ControlAction action) ? Label(action, device) : m.Value);
    }
}
