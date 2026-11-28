using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// The settings split into pages (Aiming, Controller, Sound, Help). Click a tab, or press
    /// LB / RB (L1 / R1, or Q / E on the keyboard) while the card is open. Hidden pages stay
    /// alive (just invisible and not selectable), so every setting keeps saving.
    /// </summary>
    public class SettingsTabs : MonoBehaviour
    {
        [SerializeField] Button[] tabs = new Button[0];
        [SerializeField] CanvasGroup[] pages = new CanvasGroup[0];
        [SerializeField] Color onColor = new Color(0.89f, 0.63f, 0.31f);
        [SerializeField] Color offColor = new Color(0.91f, 0.85f, 0.74f);
        [SerializeField] Color onTextColor = new Color(0.24f, 0.15f, 0.09f);
        [SerializeField] Color offTextColor = new Color(0.55f, 0.45f, 0.36f);

        ScreenPanel panel;

        public int Current { get; private set; }
        public int Count => pages.Length;

        void Awake()
        {
            panel = GetComponentInParent<ScreenPanel>();
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => Show(index, true));
            }
            Show(0, false);
        }

        void Update()
        {
            if (panel != null && !panel.IsOpen) return;
            int step = MenuInput.ShoulderStep(); // LB / RB, or Q / E
            if (step != 0 && pages.Length > 0) Show((Current + step + pages.Length) % pages.Length, true);
        }

        /// <summary>Show one page. With <paramref name="selectFirst"/>, the controller highlight moves to its first setting.</summary>
        public void Show(int index, bool selectFirst)
        {
            Current = Mathf.Clamp(index, 0, pages.Length - 1);
            for (int i = 0; i < pages.Length; i++)
            {
                bool on = i == Current;
                pages[i].alpha = on ? 1f : 0f;
                pages[i].interactable = on;
                pages[i].blocksRaycasts = on;
                if (i < tabs.Length)
                {
                    tabs[i].targetGraphic.color = on ? onColor : offColor;
                    var label = tabs[i].GetComponentInChildren<TMP_Text>();
                    if (label != null) label.color = on ? onTextColor : offTextColor;
                }
            }
            if (selectFirst && EventSystem.current != null && FirstControl != null)
                EventSystem.current.SetSelectedGameObject(FirstControl.gameObject);
        }

        /// <summary>The first slider or switch on the page that's showing.</summary>
        public Selectable FirstControl => pages.Length == 0 ? null : pages[Current].GetComponentInChildren<Selectable>();
    }
}
