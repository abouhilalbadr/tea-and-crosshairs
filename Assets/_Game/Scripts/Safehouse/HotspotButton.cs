using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SniperGame.Safehouse
{
    /// <summary>
    /// An invisible button that sits over a safehouse object on screen, so the mouse, keyboard and
    /// controller all choose objects the same way as menu buttons. Pointing at it selects it;
    /// the selected object lights up and its name shows in the caption.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class HotspotButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] SafehouseHotspot hotspot;
        [SerializeField] Camera view;
        [Tooltip("Extra room around the object, in screen pixels (at 1080p), so small things are easy to point at.")]
        [SerializeField] float padding = 18f;
        [Tooltip("A small dot shown above the object while it's highlighted (easy to see on pale objects).")]
        [SerializeField] GameObject marker;

        RectTransform rect;
        RectTransform parentRect;

        public SafehouseHotspot Hotspot => hotspot;
        public Button Button { get; private set; }

        void Awake()
        {
            rect = (RectTransform)transform;
            parentRect = (RectTransform)rect.parent;
            Button = GetComponent<Button>();
            Button.onClick.AddListener(() => SafehouseMenu.Current?.Choose(hotspot));
            if (marker != null) marker.SetActive(false);
        }

        void LateUpdate() => FollowObject();

        /// <summary>Cover the object's outline on screen (the camera is fixed, but the window can be resized).</summary>
        void FollowObject()
        {
            if (hotspot == null || view == null) return;
            var b = hotspot.WorldBounds;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 screen = view.WorldToScreenPoint(corner);
                if (screen.z <= 0f) continue; // behind the camera
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screen, null, out var local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            if (min.x > max.x) return;

            // The parent stretches over the whole canvas, so "local" is in canvas units (1080 high)
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = (min + max) * 0.5f;
            rect.sizeDelta = (max - min) + Vector2.one * padding * 2f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // Pointing at an object selects it, so mouse and controller share one highlight
            if (EventSystem.current != null && Button.interactable)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            hotspot.SetHighlighted(true);
            if (marker != null) marker.SetActive(true);
            SafehouseMenu.Current?.ShowCaption(hotspot);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            hotspot.SetHighlighted(false);
            if (marker != null) marker.SetActive(false);
        }
    }
}
