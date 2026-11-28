using SniperGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// One line of the settings: a slider (or an on/off switch) bound to a setting, with its value
    /// in a small chip. The line gets a soft honey band while its control is highlighted, and
    /// pointing at the line with the mouse highlights it. Changes apply straight away and are saved.
    /// </summary>
    public class SettingRow : MonoBehaviour, IPointerEnterHandler
    {
        [SerializeField] SettingId setting;
        [SerializeField] Slider slider;
        [SerializeField] Toggle toggle;
        [SerializeField] TMP_Text valueText;
        [Tooltip("The band behind the line, shown while its control is highlighted.")]
        [SerializeField] Graphic band;

        bool refreshing;

        public SettingId Setting => setting;
        public Slider Slider => slider;
        public Toggle Toggle => toggle;
        Selectable Control => slider != null ? slider : toggle;

        void Update()
        {
            if (band == null) return;
            var events = EventSystem.current;
            band.enabled = events != null && Control != null && events.currentSelectedGameObject == Control.gameObject;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Control != null && Control.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(Control.gameObject);
        }

        void Awake()
        {
            if (slider != null)
            {
                Vector2 range = SettingsBinding.Range(setting);
                slider.wholeNumbers = SettingsBinding.IsStepped(setting);
                slider.minValue = range.x;
                slider.maxValue = range.y;
                slider.onValueChanged.AddListener(Apply);
            }
            if (toggle != null) toggle.onValueChanged.AddListener(on => Apply(on ? 1f : 0f));
        }

        void OnEnable() => Refresh();

        /// <summary>Show the current value (called when the menu opens).</summary>
        public void Refresh()
        {
            var settings = SettingsStore.Active;
            if (settings == null) return;
            refreshing = true;
            float value = SettingsBinding.Get(settings, setting);
            if (slider != null) slider.value = value;
            if (toggle != null) toggle.isOn = value > 0.5f;
            ShowValue(value);
            refreshing = false;
        }

        void Apply(float value)
        {
            var settings = SettingsStore.Active;
            if (refreshing || settings == null) return;
            SettingsBinding.Set(settings, setting, value);
            SettingsStore.Save();
            ShowValue(value);
        }

        void ShowValue(float value)
        {
            if (valueText != null) valueText.text = SettingsBinding.Format(setting, value);
        }
    }
}
