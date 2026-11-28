using System;
using System.Collections.Generic;
using SniperGame.Core;

namespace SniperGame.Mission
{
    /// <summary>One story chapter: its scene, its title and its codename from the design plan.</summary>
    public class StoryChapter
    {
        public int Number;
        public string Scene;
        public string Title;
        public string Codename;
    }

    /// <summary>How a chapter looks on the story list.</summary>
    public enum ChapterState
    {
        Open,        // unlocked and playable
        ComingSoon,  // unlocked, but the level isn't built yet
        Tomorrow,    // earned today; opens tomorrow (one new chapter per day)
        Locked       // finish the chapter before it first
    }

    /// <summary>
    /// The story: eight chapters, one new one per day. Finishing your newest chapter earns the next;
    /// it opens straight away if no chapter has opened today, otherwise tomorrow. Replaying an older
    /// chapter never unlocks anything. Pure rules on the save data, so they're easy to test.
    /// </summary>
    public static class StoryProgress
    {
        public static readonly IReadOnlyList<StoryChapter> Chapters = new[]
        {
            new StoryChapter { Number = 1, Scene = "L01_RooftopTraining", Title = "Rooftop Training", Codename = "Range Day" },
            new StoryChapter { Number = 2, Scene = "L02_MarketSquare", Title = "Market Square", Codename = "The Courier" },
            new StoryChapter { Number = 3, Scene = "L03_HarborDocks", Title = "Harbor Docks", Codename = "Crosswind" },
            new StoryChapter { Number = 4, Scene = "L04_GrandHotel", Title = "Grand Hotel", Codename = "The Toast" },
            new StoryChapter { Number = 5, Scene = "L05_MountainPass", Title = "Mountain Pass", Codename = "Convoy" },
            new StoryChapter { Number = 6, Scene = "L06_RainDistrict", Title = "Rain District", Codename = "Blackout" },
            new StoryChapter { Number = 7, Scene = "L07_EmbassyGala", Title = "Embassy Gala", Codename = "Two Faces" },
            new StoryChapter { Number = 8, Scene = "L08_TheDam", Title = "The Dam", Codename = "The Long Walk" }
        };

        public static StoryChapter Find(string scene)
        {
            foreach (var chapter in Chapters)
                if (chapter.Scene == scene) return chapter;
            return null;
        }

        /// <summary>A contract in this scene was finished (target down). Earns the next chapter if it's your newest.</summary>
        public static void MarkFinished(string scene, SaveData save, DateTime now)
        {
            if (Find(scene) == null) return; // the daily contract, the range and test scenes aren't chapters
            if (!save.finishedLevels.Contains(scene)) save.finishedLevels.Add(scene);
            Refresh(save, now);
        }

        /// <summary>Opens the next chapter if it has been earned and none has opened today. True if one opened.</summary>
        public static bool Refresh(SaveData save, DateTime now)
        {
            var next = NextToEarn(save);
            if (next == null || !save.finishedLevels.Contains(Newest(save).Scene)) return false;
            string today = DailyPlan.Key(now);
            if (save.lastUnlockDate == today) return false;
            save.unlockedLevels.Add(next.Scene);
            save.lastUnlockDate = today;
            return true;
        }

        /// <summary>True while "Test mode" is on in Settings: every chapter is open, whatever the save says (the save isn't changed).</summary>
        public static bool EverythingOpen => SettingsStore.Active != null && SettingsStore.Active.testMode;

        public static ChapterState StateOf(StoryChapter chapter, SaveData save, DateTime now, Func<string, bool> isBuilt)
        {
            if (save.unlockedLevels.Contains(chapter.Scene) || EverythingOpen)
                return isBuilt(chapter.Scene) ? ChapterState.Open : ChapterState.ComingSoon;
            bool earned = chapter == NextToEarn(save) && save.finishedLevels.Contains(Newest(save).Scene);
            return earned ? ChapterState.Tomorrow : ChapterState.Locked;
        }

        /// <summary>The highest chapter you've unlocked (chapter 1 at the start).</summary>
        public static StoryChapter Newest(SaveData save)
        {
            StoryChapter newest = Chapters[0];
            foreach (var chapter in Chapters)
                if (save.unlockedLevels.Contains(chapter.Scene)) newest = chapter;
            return newest;
        }

        /// <summary>True once the last chapter (The Dam) has been finished: the story is over.</summary>
        public static bool IsComplete(SaveData save) => save.finishedLevels.Contains(Chapters[Chapters.Count - 1].Scene);

        /// <summary>One line for the map: "2 of 8 chapters open · the next opens tomorrow".</summary>
        public static string Summary(SaveData save, DateTime now)
        {
            if (EverythingOpen) return "Test mode · every chapter open (switch it off on the Help page of Settings)";
            if (IsComplete(save)) return "The story is complete · every chapter open to replay";
            int open = 0;
            foreach (var chapter in Chapters)
                if (save.unlockedLevels.Contains(chapter.Scene)) open++;
            string line = $"{open} of {Chapters.Count} chapters open";
            var next = NextToEarn(save);
            if (next != null && StateOf(next, save, now, _ => true) == ChapterState.Tomorrow) line += " · the next opens tomorrow";
            return line;
        }

        static StoryChapter NextToEarn(SaveData save)
        {
            int index = Newest(save).Number; // chapter numbers start at 1, so this is the index of the one after
            return index < Chapters.Count ? Chapters[index] : null;
        }
    }
}
