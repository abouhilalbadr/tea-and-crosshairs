using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.Safehouse;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SniperGame.Tests
{
    /// <summary>
    /// Steps (w) and 5g: the daily pool. The old street is always there; each story location (levels 2–8)
    /// joins once its chapter is finished; today's place is picked by the date and kept all day; every daily
    /// location makes one of its regulars the target, with a dossier naming where they stop; and the map card
    /// says where today's daily is and takes you there.
    /// </summary>
    public class DailyPoolTests : InputTestFixture
    {
        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        static readonly DateTime SomeDay = new DateTime(2026, 10, 28, 9, 30, 0);
        static readonly string[] Chapters =
        {
            "L02_MarketSquare", "L03_HarborDocks", "L04_GrandHotel",
            "L05_MountainPass", "L06_RainDistrict", "L07_EmbassyGala", "L08_TheDam"
        };
        static readonly string[] DailyScenes =
        {
            "Daily_Market", "Daily_Harbor", "Daily_Hotel", "Daily_Mountain", "Daily_Rain", "Daily_Gala", "Daily_Dam"
        };

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            DailyContract.DateForTests = SomeDay;
        }

        public override void TearDown()
        {
            DailyContract.DateForTests = null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static bool Built(string scene) => true;

        [Test]
        public void ThePool_GrowsAsChaptersAreFinished()
        {
            var save = new SaveData();
            CollectionAssert.AreEqual(new[] { SceneFlow.Daily }, DailyLocations.Pool(save, Built).Select(l => l.Scene), "At first, only the old street");

            save.finishedLevels.Add("L02_MarketSquare");
            CollectionAssert.AreEqual(new[] { SceneFlow.Daily, "Daily_Market" }, DailyLocations.Pool(save, Built).Select(l => l.Scene));

            save.finishedLevels.AddRange(new[] { "L03_HarborDocks", "L04_GrandHotel" });
            Assert.AreEqual(4, DailyLocations.Pool(save, Built).Count);
            Assert.AreEqual(1, DailyLocations.Pool(save, s => s == SceneFlow.Daily).Count, "Only built scenes count");

            save.finishedLevels.Add("L06_RainDistrict");
            CollectionAssert.Contains(DailyLocations.Pool(save, Built).Select(l => l.Scene), "Daily_Rain", "Each later chapter adds its place too");
            CollectionAssert.DoesNotContain(DailyLocations.Pool(save, Built).Select(l => l.Scene), "Daily_Mountain", "...but not before it's finished");
            save.finishedLevels.AddRange(Chapters);
            Assert.AreEqual(8, DailyLocations.Pool(save, Built).Count, "The whole story done: the street and seven places");
        }

        [Test]
        public void TodaysPlace_IsKeptAllDay_AndVariesFromDayToDay()
        {
            var save = new SaveData();
            save.finishedLevels.Add("L02_MarketSquare");
            var morning = DailyLocations.ForToday(save, SomeDay, Built);
            save.finishedLevels.AddRange(new[] { "L03_HarborDocks", "L04_GrandHotel" }); // two more chapters done by the afternoon
            var afternoon = DailyLocations.ForToday(save, SomeDay.AddHours(8), Built);
            Assert.AreEqual(morning.Scene, afternoon.Scene, "Today's place doesn't move");

            save.finishedLevels.AddRange(Chapters); // the whole story done: every place in the pool
            var months = Enumerable.Range(1, 90).Select(d => DailyLocations.ForToday(save, SomeDay.AddDays(d), Built).Scene).ToList();
            foreach (var location in DailyLocations.All)
                CollectionAssert.Contains(months, location.Scene, $"{location.Place} comes up within a few months");
        }

        [UnityTest]
        public IEnumerator EveryDailyLocation_MakesARegularTheTarget_WithAMatchingDossier()
        {
            var plan = DailyPlan.For(SomeDay);
            foreach (var scene in DailyScenes)
            {
                Assert.IsTrue(SceneFlow.CanLoad(scene), $"{scene} must be in Build Settings");
                SceneManager.LoadScene(scene);
                yield return null;
                yield return null;

                var daily = Object.FindFirstObjectByType<DailyContract>();
                Assert.IsNotNull(daily.Target, scene);
                Assert.AreEqual(1, NpcBrain.All.Count(n => n.IsTarget), $"{scene}: one target, today's");
                Assert.AreEqual(plan.TargetName, daily.Target.Target.Profile.targetName);
                Assert.AreEqual(0, Guard.All.Count, $"{scene}: no guards on a daily");
                Assert.GreaterOrEqual(Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Length, 2);
                Assert.AreEqual(DailyLocations.PlaceOf(scene), MissionManager.Current.Level.location);

                var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
                StringAssert.Contains(plan.TargetName, texts);
                StringAssert.Contains($"Stops at {daily.TargetRegular.stopPlace}", texts);
            }
        }

        [UnityTest]
        public IEnumerator Map_SaysWhereTodaysDailyIs_AndGoesThere()
        {
            // A day whose pick (with the market earned) is the market
            var day = Enumerable.Range(0, 60).Select(d => SomeDay.AddDays(d)).First(d =>
            {
                var probe = new SaveData();
                probe.finishedLevels.Add("L02_MarketSquare");
                return DailyLocations.ForToday(probe, d, Built).Scene == "Daily_Market";
            });
            DailyContract.DateForTests = day;
            SaveStore.Data.finishedLevels.Add("L02_MarketSquare");

            SceneManager.LoadScene(SceneFlow.Safehouse);
            yield return null;
            yield return null;
            var map = SafehouseMenu.Current.Map;
            map.Show();
            StringAssert.Contains(DailyPlan.For(day).TargetName, map.DailyNoteText);
            StringAssert.Contains("Market Square", map.DailyNoteText);
            Assert.AreEqual("Daily_Market", SaveStore.Data.dailyScene, "Today's pick is saved");

            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "Daily contract").onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Daily_Market", 3f); // the scene change fades (SceneFade)
            Assert.AreEqual("Daily_Market", SceneManager.GetActiveScene().name);
        }
    }
}
