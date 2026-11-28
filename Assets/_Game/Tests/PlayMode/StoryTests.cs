using System;
using System.Collections;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.Safehouse;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (p): eight chapters, one new one per day. Finishing your newest chapter earns the next
    /// (straight away if none opened today, otherwise tomorrow); replays don't unlock anything; the
    /// safehouse's story card shows open / coming soon / tomorrow / locked.
    /// </summary>
    public class StoryTests : UnityEngine.InputSystem.InputTestFixture
    {
        static readonly DateTime Day1 = new DateTime(2026, 10, 28, 20, 0, 0);
        static readonly DateTime Day2 = Day1.AddDays(1);
        const string L1 = "L01_RooftopTraining", L2 = "L02_MarketSquare", L3 = "L03_HarborDocks";

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
        }

        public override void TearDown()
        {
            DailyContract.DateForTests = null;
            ChaptersScreen.IsBuiltForTests = null;
            // Only clear a scene a test loaded: Unity's own test scene holds the test runner, and destroying it
            // stops every test after this one ("coroutine runner not set")
            var scene = SceneManager.GetActiveScene();
            if (!scene.name.StartsWith("InitTestScene"))
                foreach (var root in scene.GetRootGameObjects())
                    Object.DestroyImmediate(root);
            base.TearDown();
        }

        static ChapterState State(int index, SaveData save, DateTime now) =>
            StoryProgress.StateOf(StoryProgress.Chapters[index], save, now, scene => true);

        [Test]
        public void EightChapters_StartingWithRooftopTraining()
        {
            Assert.AreEqual(8, StoryProgress.Chapters.Count);
            Assert.AreEqual(L1, StoryProgress.Chapters[0].Scene);
            Assert.AreEqual("The Dam", StoryProgress.Chapters[7].Title);
            var save = new SaveData();
            Assert.AreEqual(ChapterState.Open, State(0, save, Day1), "Chapter 1 is open from the start");
            Assert.AreEqual(ChapterState.Locked, State(1, save, Day1));
        }

        [Test]
        public void FinishingTheNewest_OpensTheNext_ButOnlyOnePerDay()
        {
            var save = new SaveData();
            StoryProgress.MarkFinished(L1, save, Day1);
            CollectionAssert.Contains(save.unlockedLevels, L2, "The first unlock of the day is straight away");

            StoryProgress.MarkFinished(L2, save, Day1);
            CollectionAssert.DoesNotContain(save.unlockedLevels, L3, "A second chapter the same day waits");
            Assert.AreEqual(ChapterState.Tomorrow, State(2, save, Day1));
            Assert.IsFalse(StoryProgress.Refresh(save, Day1.AddHours(3)), "Still the same day");
            StringAssert.Contains("the next opens tomorrow", StoryProgress.Summary(save, Day1));

            Assert.IsTrue(StoryProgress.Refresh(save, Day2), "A new day opens it");
            CollectionAssert.Contains(save.unlockedLevels, L3);
            Assert.AreEqual(ChapterState.Open, State(2, save, Day2));
            StringAssert.StartsWith("3 of 8 chapters open", StoryProgress.Summary(save, Day2));
        }

        [Test]
        public void ReplayingAnOlderChapter_UnlocksNothing()
        {
            var save = new SaveData();
            StoryProgress.MarkFinished(L1, save, Day1);
            StoryProgress.MarkFinished(L1, save, Day2); // played chapter 1 again the next day
            CollectionAssert.DoesNotContain(save.unlockedLevels, L3, "Only finishing your newest chapter earns the next");
            Assert.AreEqual(2, save.unlockedLevels.Count);
            StoryProgress.MarkFinished("Daily_Street", save, Day2);
            Assert.AreEqual(2, save.unlockedLevels.Count, "The daily contract isn't a chapter");
        }

        [UnityTest]
        public IEnumerator StoryCard_ShowsEachChaptersState()
        {
            DailyContract.DateForTests = Day1;
            ChaptersScreen.IsBuiltForTests = scene => scene == L1; // only Level 1 exists so far
            StoryProgress.MarkFinished(L1, SaveStore.Data, Day1);  // → chapter 2 unlocked today
            SaveStore.Save();

            SceneManager.LoadScene(SceneFlow.Safehouse);
            yield return null;
            yield return null;
            var map = SafehouseMenu.Current.Map;
            map.Show();
            StringAssert.StartsWith("2 of 8 chapters open", map.StoryNoteText);

            var chapters = Object.FindFirstObjectByType<ChaptersScreen>();
            chapters.Show();
            Assert.IsTrue(chapters.ButtonFor(0).interactable, "Chapter 1 can be played");
            StringAssert.Contains("finished", chapters.NoteFor(0));
            Assert.IsFalse(chapters.ButtonFor(1).interactable, "Chapter 2 isn't built yet");
            StringAssert.Contains("coming soon", chapters.NoteFor(1));
            StringAssert.Contains("locked", chapters.NoteFor(2));
        }
    }
}
