using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.Player;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (o): the little scenes on the old street. Each has journal words in the catalog; keeping
    /// the scope on one for a moment spots it (saved, a note and a chime, a journal page); one already
    /// found isn't spotted again.
    /// </summary>
    public class CuriosityTests : InputTestFixture
    {
        Gamepad gamepad;
        int foundEvents;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            DailyContract.DateForTests = new DateTime(2026, 10, 28);
            gamepad = InputSystem.AddDevice<Gamepad>();
            foundEvents = 0;
            CuriositySpotter.Found += CountFound;
        }

        public override void TearDown()
        {
            CuriositySpotter.Found -= CountFound;
            DailyContract.DateForTests = null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        void CountFound(Curiosity _) => foundEvents++;

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Start the daily contract (no training phases in the way) and aim at a curiosity through the scope.</summary>
        IEnumerator ScopeOn(string id)
        {
            yield return Load(SceneFlow.Daily);
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;
            var curiosity = Object.FindObjectsByType<Curiosity>(FindObjectsSortMode.None).First(c => c.Id == id);
            Object.FindFirstObjectByType<AimController>().LookAt(curiosity.Centre);
            Press(gamepad.leftTrigger); // raise the scope
        }

        [UnityTest]
        public IEnumerator EveryCuriosity_HasItsJournalWords()
        {
            yield return Load(SceneFlow.Level1);
            var catalog = CuriosityCatalog.Instance;
            Assert.IsNotNull(catalog, "The catalog must be in Assets/_Game/Resources");
            var placed = Object.FindObjectsByType<Curiosity>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(placed.Length, 5, "Five to ten little scenes");
            Assert.AreEqual(placed.Length, placed.Select(c => c.Id).Distinct().Count(), "Every id is different");
            foreach (var c in placed)
            {
                var entry = catalog.Find(c.Id);
                Assert.IsNotNull(entry, $"{c.Id} needs a catalog entry");
                Assert.IsNotEmpty(entry.title);
                Assert.IsNotEmpty(entry.note);
            }
        }

        [UnityTest]
        public IEnumerator KeepingTheScopeOnOne_SpotsIt_AndItGetsAJournalPage()
        {
            yield return ScopeOn("chalk-sun");
            yield return WaitFor(() => SaveStore.Data.curiositiesFound.Contains("chalk-sun"), 5f);
            Release(gamepad.leftTrigger);

            CollectionAssert.Contains(SaveStore.Data.curiositiesFound, "chalk-sun", "Spotted and saved");
            Assert.AreEqual(1, foundEvents);
            Assert.AreEqual(1, SaveStore.Data.curiosityDates.Count, "With the day it was found");
            yield return null;
            var note = Object.FindFirstObjectByType<CuriosityNote>();
            StringAssert.Contains("A chalk sun", note.TitleText);
            Assert.IsTrue(note.IsShowing, "The note shows");

            SaveStore.ForgetLoaded(); // "restart the game"
            var pages = JournalBookPages.Build(JournalStore.LoadAll(), SaveStore.Data.curiositiesFound,
                SaveStore.Data.curiosityDates, CuriosityCatalog.Instance);
            Assert.IsTrue(pages.Any(p => p.title == "A chalk sun" && p.body.Contains("chalk")), "A page in the journal book");
            StringAssert.Contains("1 of", pages[0].body, "The first page counts it");
        }

        [UnityTest]
        public IEnumerator AQuickGlance_DoesntCount()
        {
            yield return ScopeOn("chalk-sun");
            yield return new WaitForSeconds(0.6f);
            Release(gamepad.leftTrigger); // lowered the scope too soon
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0, foundEvents);
        }

        [UnityTest]
        public IEnumerator OneAlreadyFound_IsntSpottedAgain()
        {
            SaveStore.Data.curiositiesFound.Add("chalk-sun");
            yield return ScopeOn("chalk-sun");
            yield return new WaitForSeconds(2.2f);
            Release(gamepad.leftTrigger);
            Assert.AreEqual(0, foundEvents);
            Assert.AreEqual(1, SaveStore.Data.curiositiesFound.Count(id => id == "chalk-sun"));
        }
    }
}
