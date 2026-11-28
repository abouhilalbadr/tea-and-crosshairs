using SniperGame.Core;
using SniperGame.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>
    /// Pause (Esc / Menu / Options): freezes the game and shows the settings card.
    /// Press Pause again or Resume to carry on; Restart plays the contract again from the dossier;
    /// Safehouse leaves the contract and goes home. It doesn't open over the dossier or the journal page.
    /// </summary>
    public class PauseMenu : ScreenPanel
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button homeButton;

        float timeScaleBefore = 1f;
        SettingRow[] rows;
        SettingsTabs tabs;

        protected override void Awake()
        {
            base.Awake();
            rows = GetComponentsInChildren<SettingRow>(true);
            tabs = GetComponentInChildren<SettingsTabs>(true);
            resumeButton.onClick.AddListener(Resume);
            restartButton.onClick.AddListener(MissionManager.Restart);
            if (homeButton != null) homeButton.onClick.AddListener(SceneFlow.GoHome);
        }

        void Update()
        {
            var input = GameServices.PlayerInput;
            if (input == null || !input.PausePressed) return;
            if (UiScreens.JustClosed) return; // this press was Back on a card (Settings): it's used up

            if (IsOpen) Resume();
            else if (!UiScreens.AnyOpen) Pause();
        }

        public void Pause()
        {
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true; // the town goes quiet; menu clicks still play
            foreach (var row in rows) row.Refresh();
            if (tabs != null) tabs.Show(0, false); // always open on the first page
            Open();
        }

        public void Resume()
        {
            if (!IsOpen) return;
            Time.timeScale = timeScaleBefore > 0f ? timeScaleBefore : 1f;
            AudioListener.pause = false;
            Close();
        }

        protected override void OnDisable()
        {
            if (IsOpen)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
            base.OnDisable();
        }
    }
}
