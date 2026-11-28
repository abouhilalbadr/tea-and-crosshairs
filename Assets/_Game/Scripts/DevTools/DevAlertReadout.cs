using SniperGame.Mission;
using SniperGame.NPC;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SniperGame.DevTools
{
    /// <summary>
    /// TEST ONLY. Press F2 to show the alert meter and what each person is doing, top-right.
    /// The real game never shows the meter (the town's mood tells you instead).
    /// </summary>
    public class DevAlertReadout : MonoBehaviour
    {
        [SerializeField] bool visible = true;

        GUIStyle box, row;

        void Update()
        {
            // F2 is read straight from the keyboard: this is a developer tool, not gameplay
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
                visible = !visible;
        }

        void OnGUI()
        {
            if (!visible) return;
            box ??= new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 8), alignment = TextAnchor.UpperLeft };
            row ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            row.normal.textColor = new Color(1f, 0.96f, 0.91f);

            var alert = AlertManager.Current;
            float height = 80f + NpcBrain.All.Count * 22f;
            GUILayout.BeginArea(new Rect(Screen.width - 300, 16, 284, height), box);
            GUILayout.Label(alert != null
                ? $"Alert {alert.Level:0} / 100 · {alert.State} · witnesses {alert.WitnessCount}"
                : "No AlertManager in this scene", row);
            GUILayout.Label("(F2 hides this)", row);
            foreach (var npc in NpcBrain.All)
                GUILayout.Label($"{(npc.IsTarget ? "★ " : "")}{npc.name}: {npc.State}", row);
            GUILayout.EndArea();
        }
    }
}
