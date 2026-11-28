using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SniperGame.Tests
{
    /// <summary>Step (k): the save file, and Calm / Normal / Focus changing breath, wind and the timer.</summary>
    public class DifficultyTests : UnityEngine.InputSystem.InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            Difficulty.ForgetLoaded();
            base.TearDown();
        }

        static DifficultyProfile Profile(string name) => Difficulty.Catalog.Find(name);

        IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        [Test]
        public void Save_SurvivesARestart()
        {
            SaveStore.Data.curiositiesFound.Add("cat-on-the-roof");
            SaveStore.Data.contractsFinished = 3;
            SaveStore.Save();

            SaveStore.ForgetLoaded(); // "restart the game"
            CollectionAssert.Contains(SaveStore.Data.curiositiesFound, "cat-on-the-roof");
            Assert.AreEqual(3, SaveStore.Data.contractsFinished);
            CollectionAssert.Contains(SaveStore.Data.unlockedLevels, "L01_RooftopTraining", "Level 1 is always unlocked");
        }

        [Test]
        public void Calm_IsTheDefault_AndAChoiceIsRemembered()
        {
            Assert.IsNotNull(Difficulty.Catalog, "The catalog must be in Assets/_Game/Resources");
            Assert.AreEqual("Calm", Difficulty.Current.displayName);
            CollectionAssert.AreEqual(new[] { "Calm", "Normal", "Focus" }, Difficulty.Catalog.profiles.Select(p => p.displayName));

            Difficulty.Set(Profile("Normal"));
            SaveStore.ForgetLoaded();
            Difficulty.ForgetLoaded(); // "restart the game"
            Assert.AreEqual("Normal", Difficulty.Current.displayName);
        }

        [Test]
        public void Profiles_MatchTheDesign()
        {
            var calm = Profile("Calm");
            var normal = Profile("Normal");
            var focus = Profile("Focus");
            Assert.AreEqual(6f, calm.breathHoldSeconds);
            Assert.AreEqual(4f, normal.breathHoldSeconds);
            Assert.Less(calm.swayMultiplier, normal.swayMultiplier);
            Assert.Greater(focus.swayMultiplier, normal.swayMultiplier);
            Assert.Less(calm.windMultiplier, normal.windMultiplier);
            Assert.Greater(focus.windMultiplier, normal.windMultiplier);
            Assert.IsFalse(calm.focusTimer);
            Assert.IsFalse(normal.focusTimer);
            Assert.IsTrue(focus.focusTimer);
        }

        [UnityTest]
        public IEnumerator DossierButtons_ChooseAndSaveTheDifficulty()
        {
            yield return Load("NpcTest");
            var picker = Object.FindFirstObjectByType<DifficultyPicker>();
            var buttons = picker.GetComponentsInChildren<Button>();
            Assert.AreEqual(3, buttons.Length);

            buttons[2].onClick.Invoke(); // Focus
            Assert.AreEqual("Focus", Difficulty.Current.displayName);
            SaveStore.ForgetLoaded();
            Assert.AreEqual("Focus", SaveStore.Data.difficulty, "Saved to the save file");
        }

        [UnityTest]
        public IEnumerator BreathHold_FollowsTheDifficulty()
        {
            yield return Load("ScopeTest");
            var breath = Object.FindFirstObjectByType<BreathController>();
            var meter = (BreathMeter)typeof(BreathController).GetField("meter", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(breath);

            yield return null;
            Assert.AreEqual(6f, meter.HoldSeconds, "Calm: 6 s");
            Difficulty.Set(Profile("Normal"));
            yield return null;
            Assert.AreEqual(4f, meter.HoldSeconds, "Normal: 4 s");
        }

        [UnityTest]
        public IEnumerator Focus_RunsTheTimer_AndCalmDoesNot()
        {
            Difficulty.Set(Profile("Focus"));
            yield return Load("NpcTest");
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;

            var mission = MissionManager.Current;
            Assert.IsTrue(mission.UsesFocusTimer);
            float start = mission.FocusTimeLeft;
            Assert.Greater(start, 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(mission.FocusTimeLeft, start, "The Focus timer counts down");
            Assert.AreEqual(1f, Object.FindFirstObjectByType<FocusTimerNote>().GetComponent<CanvasGroup>().alpha, "The countdown note shows");

            Difficulty.Set(Profile("Calm"));
            yield return null;
            Assert.IsFalse(mission.UsesFocusTimer, "No timer on Calm");
            Assert.AreEqual(0f, Object.FindFirstObjectByType<FocusTimerNote>().GetComponent<CanvasGroup>().alpha);
        }

        [UnityTest]
        public IEnumerator Wind_ScalesWithTheDifficulty()
        {
            Difficulty.Set(Profile("Focus"));
            yield return Load("NpcTest");
            var level = MissionManager.Current.Level;
            float originalWind = level.windSpeed;
            try
            {
                level.windSpeed = 4f; // the level asset is shared: put it back afterwards
                Object.FindFirstObjectByType<DossierScreen>().Begin();
                yield return null;
                float wind = Object.FindFirstObjectByType<WindManager>().Current.magnitude;
                Assert.That(wind, Is.InRange(4f * 1.5f * 0.65f, 4f * 1.5f * 1.35f), "Focus: 1.5 × the level's 4 m/s, give or take the gusts");
            }
            finally
            {
                level.windSpeed = originalWind;
            }
        }
    }
}
