using SniperGame.Audio;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.Safehouse
{
    /// <summary>
    /// The radio card: turn the dial to another song (◀ ▶) and set the music and overall volume.
    /// Your choice of song is remembered for next time.
    /// </summary>
    public class RadioScreen : ScreenPanel
    {
        [SerializeField] TMP_Text songName;
        [SerializeField] Button previousButton;
        [SerializeField] Button nextButton;
        [SerializeField] Button backButton;

        SettingRow[] rows;

        protected override void Awake()
        {
            base.Awake();
            rows = GetComponentsInChildren<SettingRow>(true);
            previousButton.onClick.AddListener(() => Turn(-1));
            nextButton.onClick.AddListener(() => Turn(1));
            backButton.onClick.AddListener(Hide);
        }

        public void Show()
        {
            foreach (var row in rows) row.Refresh();
            ShowSong();
            Open();
        }

        public void Hide()
        {
            if (IsOpen) Close();
        }

        void Turn(int step)
        {
            if (RadioMusic.Current != null) RadioMusic.Current.NextSong(step);
            ShowSong();
        }

        void ShowSong()
        {
            var radio = RadioMusic.Current;
            songName.text = radio != null ? radio.ComingSongName : "No music";
            bool canTurn = radio != null && radio.SongCount > 1;
            previousButton.interactable = nextButton.interactable = canTurn;
        }
    }
}
