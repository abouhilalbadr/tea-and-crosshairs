using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// Base for a full-screen menu card: shows/hides it and registers it with UiScreens, and
    /// puts the controller's highlight on the first button so it works without a mouse.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class ScreenPanel : MonoBehaviour
    {
        [Tooltip("The button highlighted when the screen opens (controller and keyboard start here).")]
        [SerializeField] Selectable firstSelected;

        CanvasGroup group;

        public bool IsOpen { get; private set; }

        protected virtual void Awake()
        {
            group = GetComponent<CanvasGroup>();
            SetVisible(false);
        }

        protected void Open()
        {
            IsOpen = true;
            SetVisible(true);
            UiScreens.Opened(this);
            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        protected void Close()
        {
            IsOpen = false;
            SetVisible(false);
            UiScreens.Closed(this);
        }

        protected virtual void OnDisable()
        {
            if (IsOpen) UiScreens.Closed(this);
        }

        void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }
    }
}
