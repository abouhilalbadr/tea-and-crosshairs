using System;
using System.Collections.Generic;
using SniperGame.Core;

namespace SniperGame.Mission
{
    /// <summary>
    /// Where the daily contract can take place. The old street is always there; each story location
    /// joins once you've finished its chapter. Today's place is picked from the date (like the target)
    /// and remembered in the save, so it stays put all day even if a new location joins in the afternoon.
    /// </summary>
    public static class DailyLocations
    {
        public readonly struct Location
        {
            /// <summary>The daily scene, e.g. "Daily_Market".</summary>
            public readonly string Scene;
            /// <summary>As the map says it: "Market Square".</summary>
            public readonly string Place;
            /// <summary>The story chapter that has to be finished first (empty = always there).</summary>
            public readonly string Chapter;

            public Location(string scene, string place, string chapter)
            {
                Scene = scene;
                Place = place;
                Chapter = chapter;
            }

            public bool IsValid => !string.IsNullOrEmpty(Scene);
        }

        public static readonly Location[] All =
        {
            new Location(SceneFlow.Daily, "The old street", ""),
            new Location("Daily_Market", "Market Square", "L02_MarketSquare"),
            new Location("Daily_Harbor", "Harbor Docks", "L03_HarborDocks"),
            new Location("Daily_Hotel", "The Grand Hotel", "L04_GrandHotel"),
            new Location("Daily_Mountain", "Mountain Pass", "L05_MountainPass"),
            new Location("Daily_Rain", "Rain District", "L06_RainDistrict"),
            new Location("Daily_Gala", "Embassy Gala", "L07_EmbassyGala"),
            new Location("Daily_Dam", "The Dam", "L08_TheDam")
        };

        /// <summary>The places open for dailies: built, and their chapter finished.</summary>
        public static List<Location> Pool(SaveData save, Func<string, bool> isBuilt)
        {
            var pool = new List<Location>();
            foreach (var location in All)
            {
                bool earned = location.Chapter.Length == 0 || save.finishedLevels.Contains(location.Chapter);
                if (earned && isBuilt(location.Scene)) pool.Add(location);
            }
            return pool;
        }

        /// <summary>
        /// Today's place. Picked from the date the first time it's asked for each day, then kept in the
        /// save (save it afterwards). Not valid if nothing is built.
        /// </summary>
        public static Location ForToday(SaveData save, DateTime today, Func<string, bool> isBuilt)
        {
            var pool = Pool(save, isBuilt);
            if (pool.Count == 0) return default;

            string key = DailyPlan.Key(today);
            if (save.dailyDate == key)
                foreach (var kept in pool)
                    if (kept.Scene == save.dailyScene) return kept;

            var pick = pool[new Random(DailyPlan.For(today).Seed * 17 + 3).Next(pool.Count)];
            save.dailyDate = key;
            save.dailyScene = pick.Scene;
            return pick;
        }

        /// <summary>The place a daily scene is in ("Market Square"), or empty.</summary>
        public static string PlaceOf(string scene)
        {
            foreach (var location in All)
                if (location.Scene == scene) return location.Place;
            return "";
        }
    }
}
