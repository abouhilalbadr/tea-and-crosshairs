using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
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
    /// Step (n): the daily contract is the same all day and new each day, the street makes that
    /// person the target with a matching dossier, only the first finish goes in the journal, and
    /// the safehouse map shows today's name.
    /// </summary>
    public class DailyTests : InputTestFixture
    {
        static readonly DateTime SomeDay = new DateTime(2026, 10, 28, 9, 30, 0);

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            DailyContract.DateForTests = SomeDay;
        }

        public override void TearDown()
        {
            DailyContract.DateForTests = null;
            Time.timeScale = 1f;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            yield return null;
        }

        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        [Test]
        public void Plan_IsTheSameAllDay_AndChangesFromDayToDay()
        {
            var morning = DailyPlan.For(SomeDay);
            var evening = DailyPlan.For(SomeDay.Date.AddHours(23));
            Assert.AreEqual(morning.TargetName, evening.TargetName);
            Assert.AreEqual(morning.JacketName, evening.JacketName);
            Assert.AreEqual(morning.PickPerson(5), evening.PickPerson(5));

            var week = Enumerable.Range(0, 7).Select(d => DailyPlan.For(SomeDay.AddDays(d))).ToList();
            Assert.GreaterOrEqual(week.Select(p => p.TargetName).Distinct().Count(), 5, "A week brings new names");
            Assert.GreaterOrEqual(week.Select(p => p.PickPerson(5)).Distinct().Count(), 3, "...and different regulars");
            StringAssert.Contains("Stops at the kiosk for about 18 s", morning.Describe("the kiosk", 18f));
        }

        [UnityTest]
        public IEnumerator Street_MakesTodaysPersonTheTarget_WithAMatchingDossier()
        {
            Assert.IsTrue(SceneFlow.CanLoad(SceneFlow.Daily), "The daily street must be in Build Settings");
            yield return Load(SceneFlow.Daily);

            var plan = DailyPlan.For(SomeDay);
            var targets = NpcBrain.All.Where(n => n.IsTarget).ToList();
            Assert.AreEqual(1, targets.Count, "Exactly one target");
            Assert.AreEqual(plan.TargetName, targets[0].Target.Profile.targetName);

            var daily = Object.FindFirstObjectByType<DailyContract>();
            Assert.AreEqual(daily.Target, targets[0]);
            var dossier = Object.FindFirstObjectByType<DossierScreen>();
            var texts = string.Join("\n", dossier.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains(plan.TargetName, texts, "The dossier names today's target");
            StringAssert.Contains(daily.TargetRegular.stopPlace, texts, "...and where they stop");
        }

        [UnityTest]
        public IEnumerator OnlyTheFirstFinishOfTheDay_GoesInTheJournal()
        {
            int finishedAfterFirstRun = 0;
            for (int run = 0; run < 2; run++)
            {
                yield return Load(SceneFlow.Daily);
                var daily = Object.FindFirstObjectByType<DailyContract>();
                Assert.AreEqual(run == 1, daily.IsReplay, run == 0 ? "First run counts" : "Second run is a replay");

                Object.FindFirstObjectByType<DossierScreen>().Begin();
                yield return null;
                daily.Target.GetComponent<Health>()
                    .TakeDamage(new DamageInfo { Amount = 400f, Region = HitboxRegion.Head, Direction = Vector3.forward });
                var mission = MissionManager.Current;
                yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 8f);
                Assert.AreEqual(MissionPhase.Complete, mission.Phase);

                Assert.AreEqual(1, JournalStore.LoadAll().Count, "One page for the day, however often it's played");
                Assert.AreEqual(DailyPlan.Key(SomeDay), SaveStore.Data.dailyFinishedDate);
                if (run == 0) finishedAfterFirstRun = SaveStore.Data.contractsFinished;
                if (run == 1) StringAssert.Contains("A replay", string.Join(" ", mission.LastPage.notes));
            }
            Assert.AreEqual(finishedAfterFirstRun, SaveStore.Data.contractsFinished, "A replay isn't counted again");
        }

        [UnityTest]
        public IEnumerator Map_ShowsTodaysTarget_AndStartsTheDaily()
        {
            yield return Load(SceneFlow.Safehouse);
            var map = SafehouseMenu.Current.Map;
            map.Show();
            StringAssert.Contains(DailyPlan.For(SomeDay).TargetName, map.DailyNoteText);

            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "Daily contract");
            Assert.IsTrue(button.interactable);
            button.onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneFlow.Daily, 3f); // the scene change fades (SceneFade)
            Assert.AreEqual(SceneFlow.Daily, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Map_SaysDoneOnceTodaysPageIsWritten()
        {
            SaveStore.Data.dailyFinishedDate = DailyPlan.Key(SomeDay);
            yield return Load(SceneFlow.Safehouse);
            var map = SafehouseMenu.Current.Map;
            map.Show();
            StringAssert.Contains("Done for today", map.DailyNoteText);
        }
    }
}
