using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// The settings card outside a contract (in the safehouse): the same sliders and switches as
    /// the pause menu, with a Back button. Changes apply straight away and are saved.
    /// </summary>
    public class SettingsScreen : ScreenPanel
    {
        [SerializeField] Button backButton;

        SettingRow[] rows;
        SettingsTabs tabs;

        protected override void Awake()
        {
            base.Awake();
            rows = GetComponentsInChildren<SettingRow>(true);
            tabs = GetComponentInChildren<SettingsTabs>(true);
            backButton.onClick.AddListener(Hide);
        }

        public void Show()
        {
            foreach (var row in rows) row.Refresh();
            if (tabs != null) tabs.Show(0, false); // always open on the first page
            Open();
        }

        public void Hide()
        {
            if (IsOpen) Close();
        }
    }
}
