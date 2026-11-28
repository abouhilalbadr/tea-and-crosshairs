using SniperGame.Input;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// The small cream "Tip" card at the bottom centre of the screen. Shows one hint at a time, with
    /// button names for the device you're using ({Scope} becomes "Right mouse", "LT" or "L2"), and
    /// fades in and out. Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HintCard : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] float fadeSpeed = 4f;

        CanvasGroup group;
        string template = "";
        bool showing;

        /// <summary>The hint text on the card right now, with the button names filled in.</summary>
        public string Text => label != null ? label.text : "";

        public bool IsShowing => showing;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        void OnEnable() => ActiveDeviceTracker.Changed += Refresh;
        void OnDisable() => ActiveDeviceTracker.Changed -= Refresh;

        public void Show(string hintTemplate)
        {
            template = hintTemplate;
            showing = true;
            Refresh(ActiveDeviceTracker.Current);
        }

        public void Hide() => showing = false;

        void Refresh(ControlDevice device)
        {
            if (label != null) label.text = ControlLabels.Format(template, device);
        }

        void Update()
        {
            // Hidden while a menu is open; it comes back when the menu closes
            bool visible = showing && !UiScreens.AnyOpen;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        }
    }
}
