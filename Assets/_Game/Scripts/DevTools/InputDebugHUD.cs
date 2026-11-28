using SniperGame.Player;
using SniperGame.Core;
using SniperGame.Input;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SniperGame.DevTools
{
    /// <summary>
    /// TEST ONLY. Press F1 to show a panel listing every action, its button on the device
    /// you used last, and lights it up when it fires. Handy for checking controllers.
    /// The real button prompts come in step (e).
    /// </summary>
    public class InputDebugHUD : MonoBehaviour
    {
        [SerializeField] AimController aim;
        [SerializeField] bool visible;

        const float FlashSeconds = 0.35f;

        // Row names, in ControlAction order; the button names come from ControlLabels
        static readonly string[] Rows =
        {
            "Look", "Scope", "Fire", "Hold breath", "Zoom in / out", "Reload", "Binoculars", "Change position", "Pause"
        };

        readonly float[] lastFlash = new float[9];
        readonly string[] lastDetail = new string[9];
        GUIStyle box, title, row, rowLit;

        void Update()
        {
            // F1 is read straight from the keyboard: this is a developer tool, not gameplay
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
                visible = !visible;

            var input = GameServices.PlayerInput;
            if (input == null) return;

            if (aim != null && aim.LastLookDegrees.sqrMagnitude > 0.0001f) Flash(0, $"{aim.LastLookDegrees.x:+0.00;-0.00} / {aim.LastLookDegrees.y:+0.00;-0.00}°");
            if (input.IsScoping) Flash(1, "held");
            if (input.FirePressed) Flash(2, "pressed");
            if (input.HoldBreathHeld) Flash(3, "held");
            if (input.ZoomStep != 0) Flash(4, input.ZoomStep > 0 ? "zoom in" : "zoom out");
            if (input.ReloadPressed) Flash(5, "pressed");
            if (input.BinocularsPressed) Flash(6, "pressed");
            if (input.ChangePositionStep != 0) Flash(7, input.ChangePositionStep > 0 ? "next" : "previous");
            if (input.PausePressed) Flash(8, "pressed");
        }

        void Flash(int index, string detail)
        {
            lastFlash[index] = Time.unscaledTime;
            lastDetail[index] = detail;
        }

        void OnGUI()
        {
            var input = GameServices.PlayerInput;
            if (!visible || input == null) return;
            BuildStyles();

            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            ControlDevice device = input.ActiveDevice;

            GUILayout.BeginArea(new Rect(16, 16, 440, 330), box);
            GUILayout.Label($"Input check (F1) · {DeviceName(device)}", title);
            GUILayout.Space(4);

            for (int i = 0; i < Rows.Length; i++)
            {
                bool lit = Time.unscaledTime - lastFlash[i] < FlashSeconds;
                string detail = lit ? $"  ← {lastDetail[i]}" : "";
                string button = ControlLabels.Label((ControlAction)i, device);
                GUILayout.Label($"{Rows[i],-16} {button,-14}{detail}", lit ? rowLit : row);
            }
            GUILayout.EndArea();
        }

        static string DeviceName(ControlDevice device) => device switch
        {
            ControlDevice.KeyboardMouse => "Keyboard & mouse",
            ControlDevice.Xbox => "Xbox controller",
            ControlDevice.PlayStation => "PlayStation controller",
            ControlDevice.Gamepad => "Controller",
            _ => device.ToString()
        };

        void BuildStyles()
        {
            if (box != null) return;
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.11f, 0.08f, 0.06f, 0.82f));
            bg.Apply();

            box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            box.normal.background = bg;
            title = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(1f, 0.96f, 0.91f);
            row = new GUIStyle(GUI.skin.label) { fontSize = 13, font = Font.CreateDynamicFontFromOSFont("Consolas", 13) };
            row.normal.textColor = new Color(0.85f, 0.8f, 0.74f);
            rowLit = new GUIStyle(row);
            rowLit.normal.textColor = new Color(0.89f, 0.63f, 0.31f); // honey, from the game palette
        }
    }
}
