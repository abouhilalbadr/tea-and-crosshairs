using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Audio;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Safehouse;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (l): the safehouse opens with the map highlighted and music playing, the controller moves
    /// between objects, the map starts Level 1, the journal page and the pause menu lead back home,
    /// the radio changes song and remembers it, and the door asks before quitting.
    /// </summary>
    public class SafehouseTests : InputTestFixture
    {
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            yield return null; // the menu selects the map one frame after Start
        }

        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        static Button FindButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(b => b.name == name);

        static SafehouseHotspot Hotspot(HotspotKind kind) =>
            Object.FindObjectsByType<SafehouseHotspot>(FindObjectsSortMode.None).First(h => h.Kind == kind);

        static GameObject Selected => EventSystem.current.currentSelectedGameObject;

        [UnityTest]
        public IEnumerator OpensWithTheMapHighlighted_AndMusicPlaying()
        {
            Assert.IsTrue(SceneFlow.CanLoad(SceneFlow.Safehouse), "The safehouse must be in Build Settings");
            yield return Load(SceneFlow.Safehouse);

            var menu = SafehouseMenu.Current;
            Assert.IsNotNull(menu);
            Assert.AreEqual(HotspotKind.Map, Selected.GetComponent<HotspotButton>().Hotspot.Kind, "The map is highlighted first");
            Assert.IsTrue(Hotspot(HotspotKind.Map).IsHighlighted);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "The mouse is free in the safehouse");

            var radio = RadioMusic.Current;
            Assert.IsNotNull(radio);
            Assert.GreaterOrEqual(radio.SongCount, 2, "All the downloaded songs are on the radio");
            Assert.IsTrue(radio.Source.isPlaying, "Music plays");

            SettingsStore.Active.musicVolume = 0f;
            yield return null;
            Assert.AreEqual(0f, radio.Source.volume, 0.0001f, "The music follows its volume slider");
        }

        [UnityTest]
        public IEnumerator Controller_MovesBetweenObjects_OpensAndClosesTheMap()
        {
            yield return Load(SceneFlow.Safehouse);
            var map = SafehouseMenu.Current.Map;
            var first = Selected;

            yield return Tap(gamepad.dpad.right);
            Assert.AreEqual(HotspotKind.Journal, Selected.GetComponent<HotspotButton>().Hotspot.Kind, "Right from the map: the journal");
            yield return Tap(gamepad.dpad.up);
            Assert.AreEqual(first, Selected, "Up from the desk: back to the map");

            // Back to the map, then A opens it and B closes it again
            EventSystem.current.SetSelectedGameObject(first);
            yield return null;
            yield return Tap(gamepad.buttonSouth);
            Assert.IsTrue(map.IsOpen, "A on the map opens the map card");
            yield return Tap(gamepad.buttonEast);
            Assert.IsFalse(map.IsOpen, "B closes it");
            yield return null;
            Assert.AreEqual(first, Selected, "The highlight goes back to the map");
        }

        [UnityTest]
        public IEnumerator EscOrStart_OpensSettings_AndAgainGoesBack()
        {
            yield return Load(SceneFlow.Safehouse);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var settings = SafehouseMenu.Current.Settings;
            Assert.IsFalse(settings.IsOpen);

            yield return Tap(keyboard.escapeKey);
            Assert.IsTrue(settings.IsOpen, "Esc in the room opens Settings (as the hint card says)");
            yield return Tap(keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(settings.IsOpen, "Esc again is Back, and doesn't open it straight away again");

            yield return Tap(gamepad.startButton);
            Assert.IsTrue(settings.IsOpen, "The controller's Menu / Options button opens it too");
            yield return Tap(gamepad.buttonEast);
            yield return null;
            Assert.IsFalse(settings.IsOpen, "B goes back");
            Assert.AreEqual(SceneFlow.Safehouse, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator EscPausesALevel_AndEscAgainResumes()
        {
            yield return Load(SceneFlow.Range);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pause = Object.FindFirstObjectByType<PauseMenu>();
            yield return Tap(keyboard.escapeKey);
            Assert.IsTrue(pause.IsOpen, "Esc pauses");
            yield return Tap(keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(pause.IsOpen, "Esc again resumes, and doesn't pause straight away again");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Map_StartsLevel1()
        {
            yield return Load(SceneFlow.Safehouse);
            SafehouseMenu.Current.Choose(Hotspot(HotspotKind.Map));
            Assert.IsTrue(SafehouseMenu.Current.Map.IsOpen);

            FindButton("Rooftop Training").onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneFlow.Level1, 3f); // the scene change fades (SceneFade)
            Assert.AreEqual(SceneFlow.Level1, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator JournalPage_LeadsBackToTheSafehouse()
        {
            yield return Load("NpcTest");
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;
            NpcBrain.All.First(n => n.IsTarget).GetComponent<Health>()
                .TakeDamage(new DamageInfo { Amount = 400f, Region = HitboxRegion.Head, Direction = Vector3.forward });
            var mission = MissionManager.Current;
            yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 8f);
            Assert.IsTrue(Object.FindFirstObjectByType<JournalScreen>().IsOpen);

            FindButton("Back to the safehouse").onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneFlow.Safehouse, 3f); // the scene change fades (SceneFade)
            Assert.AreEqual(SceneFlow.Safehouse, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator PauseMenu_GoesHome_AndUnfreezesTime()
        {
            yield return Load(SceneFlow.Range);
            var pause = Object.FindFirstObjectByType<PauseMenu>();
            yield return Tap(gamepad.startButton);
            Assert.IsTrue(pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);

            FindButton("Safehouse").onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneFlow.Safehouse, 3f); // the scene change fades (SceneFade)
            Assert.AreEqual(SceneFlow.Safehouse, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale, "Time runs again at home");
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator Radio_ChangesSong_AndRemembersIt()
        {
            yield return Load(SceneFlow.Safehouse);
            var radio = RadioMusic.Current;
            string firstSong = radio.Source.clip.name;

            SafehouseMenu.Current.Choose(Hotspot(HotspotKind.Radio));
            Assert.IsTrue(SafehouseMenu.Current.Radio.IsOpen);
            FindButton("Next ›").onClick.Invoke();

            string chosen = SaveStore.Data.radioTrack;
            Assert.IsNotEmpty(chosen);
            Assert.AreNotEqual(firstSong, chosen, "The dial moves to the next song");
            yield return WaitFor(() => radio.Source.clip.name == chosen, 5f);
            Assert.AreEqual(chosen, radio.Source.clip.name, "It fades over to the new song");

            SaveStore.ForgetLoaded(); // "restart the game"
            Assert.AreEqual(chosen, SaveStore.Data.radioTrack, "The radio remembers the song");
        }

        [UnityTest]
        public IEnumerator SettingsTabs_RBTurnsThePage_AndHiddenSettingsStillSave()
        {
            yield return Load(SceneFlow.Safehouse);
            var settings = SafehouseMenu.Current.Settings;
            settings.Show();
            var tabs = settings.GetComponentInChildren<SettingsTabs>();
            Assert.AreEqual(0, tabs.Current, "Opens on Aiming");
            Assert.AreEqual(SettingId.MouseSensitivity, Selected.GetComponentInParent<SettingRow>().Setting);

            yield return Tap(gamepad.rightShoulder);
            Assert.AreEqual(1, tabs.Current, "RB goes to the Controller page");
            Assert.AreEqual(SettingsBinding.TabNames[1], "Controller");
            Assert.AreEqual(1, SettingsBinding.TabOf(Selected.GetComponentInParent<SettingRow>().Setting), "The highlight moves to that page");
            yield return Tap(gamepad.leftShoulder);
            yield return Tap(gamepad.leftShoulder);
            Assert.AreEqual(tabs.Count - 1, tabs.Current, "LB from the first page wraps round to Help");

            // A switch on a page that isn't showing still saves
            var rows = settings.GetComponentsInChildren<SettingRow>(true);
            Assert.AreEqual(System.Enum.GetValues(typeof(SettingId)).Length, rows.Length, "Every setting is on a page");
            rows.First(r => r.Setting == SettingId.Rumble).Toggle.isOn = false;
            Assert.IsFalse(SettingsStore.Active.rumbleEnabled);
        }

        [UnityTest]
        public IEnumerator Door_AsksFirst_AndBackMeansStay()
        {
            yield return Load(SceneFlow.Safehouse);
            var message = SafehouseMenu.Current.Message;
            SafehouseMenu.Current.Choose(Hotspot(HotspotKind.Door));
            Assert.IsTrue(message.IsOpen);
            Assert.AreEqual("Stay a while", message.PrimaryButton.GetComponentInChildren<TMPro.TMP_Text>().text, "The safe answer comes first");

            yield return Tap(gamepad.buttonEast);
            Assert.IsFalse(message.IsOpen, "B means stay");
            Assert.AreEqual(SceneFlow.Safehouse, SceneManager.GetActiveScene().name);
        }

        static JournalPage Page(string target, float distance, params Stamp[] stamps) => new JournalPage
        {
            date = "28 Oct 2026", levelTitle = "Rooftop Training", difficulty = "Calm", targetName = target, targetDown = true,
            shotDistance = distance, headshot = true, shotsFired = 1, secondsWatched = 95f, calmness = "The street never noticed.",
            stamps = new System.Collections.Generic.List<Stamp>(stamps)
        };

        [UnityTest]
        public IEnumerator JournalBook_OpensOnTheLatestPages_AndTurns()
        {
            // Three contracts → four book pages (summary + 3): two spreads
            JournalStore.Append(Page("Kessler", 231f, Stamp.OneShot));
            JournalStore.Append(Page("Kessler", 248f));
            JournalStore.Append(Page("Kessler", 262f, Stamp.OneShot, Stamp.Clean));
            yield return Load(SceneFlow.Safehouse);
            var book = SafehouseMenu.Current.Book;

            SafehouseMenu.Current.Choose(Hotspot(HotspotKind.Journal));
            Assert.IsTrue(book.IsOpen);
            Assert.AreEqual(4, book.PageCount);
            Assert.AreEqual(1, book.Spread, "Opens on the latest pages");
            StringAssert.Contains("Kessler, 262 m", book.Right.BodyText, "The newest contract is the last page");
            Assert.AreEqual(2, CountStampBadges(book.Right), "Its two stamps are shown");

            yield return Tap(gamepad.leftShoulder);
            Assert.AreEqual(0, book.Spread, "LB turns back");
            Assert.AreEqual("Field journal", book.Left.Title, "The first page sums up the journal");
            StringAssert.Contains("3 contracts written up, 3 finished", book.Left.BodyText);
            StringAssert.Contains("3 stamps collected", book.Left.BodyText);
            yield return Tap(gamepad.leftShoulder);
            Assert.AreEqual(0, book.Spread, "Nothing before the first page");

            yield return Tap(gamepad.rightShoulder);
            Assert.AreEqual(1, book.Spread, "RB turns forward");
            yield return Tap(gamepad.buttonEast);
            Assert.IsFalse(book.IsOpen, "B closes the book");
        }

        [UnityTest]
        public IEnumerator JournalBook_WithNoPages_SaysHowToStart()
        {
            yield return Load(SceneFlow.Safehouse);
            var book = SafehouseMenu.Current.Book;
            book.Show();
            Assert.AreEqual(1, book.PageCount);
            StringAssert.Contains("Your first contract will start the journal", book.Left.BodyText);
            Assert.AreEqual("", book.Right.BodyText, "The other side stays blank");
        }

        /// <summary>Stamp badges showing on one page of the book (the hidden template doesn't count).</summary>
        static int CountStampBadges(BookPageView page) =>
            page.GetComponentsInChildren<RoundedRect>().Count(r => r.transform.parent != null && r.transform.parent.name == "Stamps");

        [UnityTest]
        public IEnumerator Kettle_Steams()
        {
            yield return Load(SceneFlow.Safehouse);
            var menu = SafehouseMenu.Current;
            menu.Choose(Hotspot(HotspotKind.Kettle));
            yield return null;
            Assert.IsTrue(Object.FindFirstObjectByType<ParticleSystem>().isPlaying, "Steam rises from the kettle");
        }
    }
}
