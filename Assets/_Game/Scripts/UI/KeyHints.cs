using SniperGame.Input;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A row of little dark key chips with words beside them, e.g. [A] choose  [Menu] settings.
    /// The chips follow the device you touched last (keyboard, Xbox or PlayStation).
    /// </summary>
    public class KeyHints : MonoBehaviour
    {
        [SerializeField] ControlAction[] actions = new ControlAction[0];
        [Tooltip("The text inside each chip, in the same order as the actions.")]
        [SerializeField] TMP_Text[] keys = new TMP_Text[0];

        void OnEnable()
        {
            ActiveDeviceTracker.Changed += Refresh;
            Refresh(ActiveDeviceTracker.Current);
        }

        void OnDisable() => ActiveDeviceTracker.Changed -= Refresh;

        void Refresh(ControlDevice device)
        {
            for (int i = 0; i < actions.Length && i < keys.Length; i++)
                if (keys[i] != null) keys[i].text = ControlLabels.Label(actions[i], device);
        }
    }
}
