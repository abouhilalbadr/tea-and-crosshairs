using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// While its card is open, the menus' Back key (Esc, or B / Circle on a controller) presses
    /// the card's Back button. Put it next to the ScreenPanel.
    /// </summary>
    [RequireComponent(typeof(ScreenPanel))]
    public class BackOnCancel : MonoBehaviour
    {
        [SerializeField] Button backButton;

        ScreenPanel panel;

        void Awake() => panel = GetComponent<ScreenPanel>();

        void Update()
        {
            if (!panel.IsOpen || backButton == null || !backButton.interactable) return;
            var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            var cancel = module != null && module.cancel != null ? module.cancel.action : null;
            if (cancel != null && cancel.WasPressedThisFrame()) backButton.onClick.Invoke();
        }
    }
}
