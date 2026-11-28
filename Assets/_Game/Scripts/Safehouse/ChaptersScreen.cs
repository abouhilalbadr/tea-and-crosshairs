using System;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.Safehouse
{
    /// <summary>
    /// The story card: the eight chapters, each with a line saying whether it's open, coming soon
    /// (unlocked but not built yet), opening tomorrow, or still locked. Open chapters start when chosen.
    /// Back returns to the town map.
    /// </summary>
    public class ChaptersScreen : ScreenPanel
    {
        [Tooltip("One button per chapter, in chapter order.")]
        [SerializeField] Button[] chapterButtons = new Button[0];
        [Tooltip("The line beside each button, in the same order.")]
        [SerializeField] TMP_Text[] chapterNotes = new TMP_Text[0];
        [SerializeField] Button backButton;
        [Tooltip("Back opens this again (the town map).")]
        [SerializeField] MapScreen map;

        /// <summary>Tests fake which levels are built. Null = check Build Settings.</summary>
        public static Func<string, bool> IsBuiltForTests;

        static bool IsBuilt(string scene) => IsBuiltForTests != null ? IsBuiltForTests(scene) : SceneFlow.CanLoad(scene);

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < chapterButtons.Length && i < StoryProgress.Chapters.Count; i++)
            {
                string scene = StoryProgress.Chapters[i].Scene;
                chapterButtons[i].onClick.AddListener(() => Play(scene));
            }
            backButton.onClick.AddListener(Back);
        }

        public string NoteFor(int chapterIndex) => chapterNotes[chapterIndex].text;
        public Button ButtonFor(int chapterIndex) => chapterButtons[chapterIndex];

        public void Show()
        {
            var save = SaveStore.Data;
            if (StoryProgress.Refresh(save, DailyContract.Today)) SaveStore.Save(); // a new day may open the next chapter
            for (int i = 0; i < chapterButtons.Length && i < StoryProgress.Chapters.Count; i++)
            {
                var chapter = StoryProgress.Chapters[i];
                var state = StoryProgress.StateOf(chapter, save, DailyContract.Today, IsBuilt);
                chapterButtons[i].interactable = state == ChapterState.Open;
                chapterNotes[i].text = state switch
                {
                    ChapterState.Open => $"Chapter {chapter.Number} · {chapter.Codename}" +
                                         (save.finishedLevels.Contains(chapter.Scene) ? " · finished" : "") +
                                         ChallengeLine(chapter.Scene),
                    ChapterState.ComingSoon => $"Chapter {chapter.Number} · unlocked, coming soon",
                    ChapterState.Tomorrow => $"Chapter {chapter.Number} · opens tomorrow",
                    _ => $"Chapter {chapter.Number} · locked"
                };
            }
            Open();
        }

        /// <summary>" · 1 of 2 challenges" once any of the chapter's two challenges has been met.</summary>
        static string ChallengeLine(string scene)
        {
            const int perChapter = 2; // every story level has two optional challenges
            int met = ChallengeTracker.MetCount(scene, perChapter);
            return met > 0 ? $" · {met} of {perChapter} challenges" : "";
        }

        public void Hide()
        {
            if (IsOpen) Close();
        }

        void Back()
        {
            Hide();
            if (map != null) map.Show();
        }

        void Play(string scene)
        {
            if (!IsBuilt(scene) || !SceneFlow.CanLoad(scene)) return;
            Close();
            SceneFlow.Load(scene);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsBuiltForTests = null;
    }
}
