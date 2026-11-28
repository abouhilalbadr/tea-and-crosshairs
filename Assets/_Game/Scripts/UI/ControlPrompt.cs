using SniperGame.Input;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A text with button names that follow the device you touched last. Write the template with
    /// tokens like "{Scope} to aim · {Fire} to shoot"; it becomes "Right mouse to aim · Left mouse to shoot",
    /// "LT to aim · RT to shoot" or "L2 to aim · R2 to shoot".
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class ControlPrompt : MonoBehaviour
    {
        [TextArea(1, 6)]
        [SerializeField] string template = "{Fire} to shoot";

        TMP_Text text;

        public string Template
        {
            get => template;
            set { template = value; Refresh(ActiveDeviceTracker.Current); }
        }

        void Awake() => text = GetComponent<TMP_Text>();

        void OnEnable()
        {
            ActiveDeviceTracker.Changed += Refresh;
            Refresh(ActiveDeviceTracker.Current);
        }

        void OnDisable() => ActiveDeviceTracker.Changed -= Refresh;

        void Refresh(ControlDevice device)
        {
            if (text != null) text.text = ControlLabels.Format(template, device);
        }
    }
}
