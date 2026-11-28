using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.Safehouse
{
    /// <summary>
    /// The town map card: the story (opens the chapter list), today's daily contract or the shooting
    /// range. The story line says how many chapters are open; the daily line who today's target is and
    /// where (any location whose chapter you've finished), or that today's page is already in the journal.
    /// </summary>
    public class MapScreen : ScreenPanel
    {
        [SerializeField] Button storyButton;
        [SerializeField] Button dailyButton;
        [SerializeField] Button rangeButton;
        [SerializeField] Button backButton;
        [Tooltip("The line beside the daily contract button.")]
        [SerializeField] TMP_Text dailyNote;
        [Tooltip("The line beside the story button.")]
        [SerializeField] TMP_Text storyNote;
        [Tooltip("The list of story chapters (opened by the Story button).")]
        [SerializeField] ChaptersScreen chapters;

        string dailyScene = SceneFlow.Daily; // today's daily location (worked out in Show)

        protected override void Awake()
        {
            base.Awake();
            storyButton.onClick.AddListener(OpenChapters);
            dailyButton.onClick.AddListener(() => Go(dailyScene));
            rangeButton.onClick.AddListener(() => Go(SceneFlow.Range));
            backButton.onClick.AddListener(Hide);
        }

        public string DailyNoteText => dailyNote != null ? dailyNote.text : "";
        public string StoryNoteText => storyNote != null ? storyNote.text : "";

        public void Show()
        {
            var save = SaveStore.Data;
            if (StoryProgress.Refresh(save, DailyContract.Today)) SaveStore.Save(); // a new day may open the next chapter
            if (storyNote != null) storyNote.text = StoryProgress.Summary(save, DailyContract.Today);

            // Today's daily: the place is picked once a day from the locations you've earned
            var location = DailyLocations.ForToday(save, DailyContract.Today, SceneFlow.CanLoad);
            bool ready = location.IsValid;
            if (ready)
            {
                dailyScene = location.Scene;
                SaveStore.Save();
            }
            dailyButton.interactable = ready;
            if (dailyNote != null)
            {
                dailyNote.text = !ready ? "Coming soon"
                    : DailyContract.FinishedToday ? "Done for today · replay any time"
                    : $"Today: {DailyPlan.For(DailyContract.Today).TargetName} · {location.Place}";
            }
            Open();
        }

        public void Hide()
        {
            if (IsOpen) Close();
        }

        void OpenChapters()
        {
            if (chapters == null) { Go(SceneFlow.Level1); return; }
            Hide();
            chapters.Show();
        }

        void Go(string scene)
        {
            if (!SceneFlow.CanLoad(scene))
            {
                Debug.LogWarning($"[Safehouse] The scene {scene} isn't in Build Settings yet. Build it from the SniperGame menu.");
                return;
            }
            Close();
            SceneFlow.Load(scene);
        }
    }
}
