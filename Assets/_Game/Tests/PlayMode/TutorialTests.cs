using System.Collections;
using NUnit.Framework;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>Checks Level 1's tips: they appear when needed, name the right buttons, move on when done, and can be switched off.</summary>
    public class TutorialTests : InputTestFixture
    {
        Gamepad gamepad;
        TutorialDirector tutorial;
        HintCard card;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>Load Level 1 and get past the dossier and Mara's phase 1 note, with the controller.</summary>
        IEnumerator StartPhase1()
        {
            SceneManager.LoadScene("L01_RooftopTraining");
            yield return null;
            yield return null;
            tutorial = Object.FindFirstObjectByType<TutorialDirector>();
            card = Object.FindFirstObjectByType<HintCard>();
            Assert.IsNotNull(tutorial, "Level 1 should have a TutorialDirector");

            yield return Tap(gamepad.buttonSouth); // dossier
            yield return Tap(gamepad.buttonSouth); // phase 1 note
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstTip_TellsYouToRaiseTheScope_WithTheControllerButton()
        {
            yield return StartPhase1();
            Assert.AreEqual("raise", tutorial.CurrentHintId);
            Assert.IsTrue(card.IsShowing);
            StringAssert.Contains("Hold LT to raise the scope", card.Text, "The button name follows the controller");
        }

        [UnityTest]
        public IEnumerator Tips_MoveOn_OnceYouDoTheThing()
        {
            yield return StartPhase1();
            Assert.AreEqual("raise", tutorial.CurrentHintId);

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(2f); // the tip stays at least 1.5 s so it can be read
            Assert.AreEqual("zoom", tutorial.CurrentHintId, "Scope up → the next tip is about zooming");

            yield return Tap(gamepad.dpad.up);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual("breath", tutorial.CurrentHintId);
            StringAssert.Contains("L3", card.Text);
            Release(gamepad.leftTrigger);
        }

        [UnityTest]
        public IEnumerator Tips_CanBeSwitchedOff()
        {
            yield return StartPhase1();
            Assert.IsTrue(card.IsShowing);

            SettingsStore.Active.tutorialHints = false;
            yield return null;
            Assert.IsFalse(card.IsShowing);
            Assert.IsNull(tutorial.CurrentHintId);
        }
    }
}
