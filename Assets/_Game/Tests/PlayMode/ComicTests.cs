using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Input;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// The comic moments: a pigeon takes a shot that was going to hit the target, and it costs nothing (no alarm,
    /// the round comes back, the shot isn't counted); the next shot is an ordinary one. The countdown in the save
    /// decides which contracts have a moment, and the Settings switch turns them off.
    /// </summary>
    public class ComicTests : InputTestFixture
    {
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear();
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            ActiveDeviceTracker.Report(ControlDevice.KeyboardMouse);
            base.TearDown();
        }

        static IEnumerator Load(string scene = "NpcTest")
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        /// <summary>A on the dossier's Begin button, as a player would (so the dossier is closed and play is on).</summary>
        IEnumerator Begin()
        {
            Press(gamepad.buttonSouth);
            yield return null;
            Release(gamepad.buttonSouth);
            yield return null;
            yield return null;
            Assert.AreEqual(MissionPhase.Playing, MissionManager.Current.Phase);
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float realSeconds)
        {
            float end = Time.realtimeSinceStartup + realSeconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>
        /// Stand the person still, raise the scope, aim at the chest (or <paramref name="above"/> metres over the
        /// hat) and fire once; then lower the scope. <paramref name="thenFree"/>: he may move again once the shot is off.
        /// </summary>
        IEnumerator ShootAt(NpcBrain person, float above = 0f, bool thenFree = false)
        {
            person.enabled = false;
            var agent = person.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            Vector3 point = above > 0f ? person.GetComponent<CharacterModel>().HatCentre + Vector3.up * above : person.transform.Find("Body").position;
            Object.FindFirstObjectByType<AimController>().LookAt(point);
            yield return null;
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            if (thenFree) person.enabled = true;
            yield return null;
            Release(gamepad.leftTrigger);
        }

        /// <summary>After a moment that spoiled a shot: nothing was lost and nobody noticed.</summary>
        static void AssertCostNothing(NpcBrain target, RifleController rifle, int rounds)
        {
            Assert.AreEqual(1f, Time.timeScale, "Time runs normally again");
            Assert.IsFalse(Object.FindFirstObjectByType<BulletCam>().IsPlaying, "The view is back at the rifle");
            Assert.IsFalse(target.GetComponent<Health>().IsDead, "He is unharmed");
            Assert.AreEqual(rounds, rifle.InMagazine, "The round comes back");
            if (AlertManager.Current != null) Assert.AreEqual(AlertState.Calm, AlertManager.Current.PeakState, "Nobody noticed");
            Assert.AreEqual(MissionPhase.Playing, MissionManager.Current.Phase);
        }

        [UnityTest]
        public IEnumerator LuckyDuck_HeBendsDownForACoin_AndTheShotCostsNothing()
        {
            yield return Load();
            ComicDirector.ForceNext = ComicKind.LuckyDuck;
            yield return Begin();
            var director = MissionManager.Current.GetComponent<ComicDirector>();
            var rifle = Object.FindFirstObjectByType<RifleController>();
            var kessler = NpcBrain.All.First(n => n.IsTarget);
            var body = kessler.GetComponent<CharacterModel>();
            int rounds = rifle.InMagazine;

            yield return ShootAt(kessler, thenFree: true);
            yield return WaitFor(() => director.Played, 2f);
            Assert.IsTrue(director.Played, "He ducks a shot that was going to hit him");
            yield return WaitFor(() => body.Stoop > 0.9f, 4f);
            Assert.Greater(body.Stoop, 0.9f, "He is right down before the bullet gets there");
            yield return WaitFor(() => !director.IsPlaying, 12f);
            Assert.IsFalse(director.IsPlaying, "The little film ends by itself");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0f, body.Stoop, "He is standing again");
            Assert.AreNotEqual(NpcState.Looking, kessler.State, "And on his way");
            AssertCostNothing(kessler, rifle, rounds);
        }

        [UnityTest]
        public IEnumerator HatChase_ANearMissTakesHisHat_HeFetchesIt_AndItCostsNothing()
        {
            yield return Load();
            ComicDirector.ForceNext = ComicKind.HatChase;
            yield return Begin();
            var director = MissionManager.Current.GetComponent<ComicDirector>();
            var rifle = Object.FindFirstObjectByType<RifleController>();
            var kessler = NpcBrain.All.First(n => n.IsTarget);
            var body = kessler.GetComponent<CharacterModel>();
            Assert.IsNotNull(body.Hat, "Kessler wears a cap");
            int rounds = rifle.InMagazine;

            // A hit is not the hat chase's cue: it only forgives a miss. So: just over his cap
            yield return ShootAt(kessler, above: 0.45f, thenFree: true);
            yield return WaitFor(() => director.Played, 2f);
            Assert.IsTrue(director.Played, "A miss just over his cap takes the cap");
            yield return WaitFor(() => !director.IsPlaying, 16f);
            Assert.IsFalse(director.IsPlaying, "The little film ends by itself");
            Assert.IsNotNull(body.Hat, "The cap is back on his head");
            Assert.AreEqual(kessler.transform, body.Hat.parent);
            yield return new WaitForSeconds(2f);
            AssertCostNothing(kessler, rifle, rounds);
        }

        [UnityTest]
        public IEnumerator StreetGag_ADogCrossesTheSquare_AndSpottingItIsTheMoment()
        {
            yield return Load("L02_MarketSquare");
            ComicDirector.ForceNext = ComicKind.StreetGag;
            ComicDirector.GagWait = 0.5f;
            StreetGags.AlwaysWatching = true; // as if it were in the scope the whole time
            yield return Begin();
            var director = MissionManager.Current.GetComponent<ComicDirector>();
            Assert.IsTrue(director.Armed);

            yield return WaitFor(() => Object.FindFirstObjectByType<SniperGame.World.TrottingDog>() != null, 6f);
            Assert.IsNotNull(Object.FindFirstObjectByType<SniperGame.World.TrottingDog>(), "A dog comes out of a doorway");
            yield return WaitFor(() => director.Played, 40f);
            Assert.IsTrue(director.Played, "Seen through the scope, it counts as this contract's moment");
            Assert.IsNull(Object.FindFirstObjectByType<SniperGame.World.TrottingDog>(), "The dog is gone through another doorway");
            Assert.AreEqual(AlertState.Calm, AlertManager.Current.PeakState, "The street takes it calmly");
            Assert.GreaterOrEqual(SaveStore.Data.contractsUntilComic, 3);
        }

        [UnityTest]
        public IEnumerator TestMode_OpensEveryChapter_AndEveryContractHasAMoment_EachKindInTurn()
        {
            yield return Load();
            ComicDirector.OnlyWhenForced = false;
            var lastChapter = StoryProgress.Chapters[StoryProgress.Chapters.Count - 1];
            Assert.AreEqual(ChapterState.Locked, StoryProgress.StateOf(lastChapter, new SaveData(), System.DateTime.Now, _ => true));
            SettingsStore.Active.testMode = true;
            Assert.AreEqual(ChapterState.Open, StoryProgress.StateOf(lastChapter, new SaveData(), System.DateTime.Now, _ => true), "Test mode opens every chapter");

            yield return Begin();
            var director = MissionManager.Current.GetComponent<ComicDirector>();
            Assert.IsTrue(director.Armed);
            Assert.AreEqual(ComicKind.Pigeon, director.Kind);

            yield return Load();
            ComicDirector.OnlyWhenForced = false;
            yield return Begin();
            director = MissionManager.Current.GetComponent<ComicDirector>();
            Assert.IsTrue(director.Armed);
            Assert.AreEqual(ComicKind.LuckyDuck, director.Kind, "The next contract has the next kind");
        }

        [UnityTest]
        public IEnumerator Pigeon_TakesTheShot_CostsNothing_AndTheNextShotIsOrdinary()
        {
            yield return Load();
            SettingsStore.Active.bulletCam = false; // keeps the second shot quick
            ComicDirector.ForceNext = ComicKind.Pigeon;
            var mission = MissionManager.Current;
            yield return Begin();
            var director = mission.GetComponent<ComicDirector>();
            Assert.IsTrue(director.Armed, "A forced moment is armed when the contract starts");

            var rifle = Object.FindFirstObjectByType<RifleController>();
            var kessler = NpcBrain.All.First(n => n.IsTarget);
            int rounds = rifle.InMagazine;

            yield return ShootAt(kessler);
            yield return WaitFor(() => director.Played, 2f);
            Assert.IsTrue(director.Played, "The pigeon takes a shot that was going to hit the target");
            Assert.IsTrue(Object.FindFirstObjectByType<BulletCam>().IsPlaying, "The moment is shown through the bullet camera");
            yield return WaitFor(() => !director.IsPlaying, 12f);
            Assert.IsFalse(director.IsPlaying, "The little film ends by itself");
            Assert.AreEqual(1f, Time.timeScale, "Time runs normally again");
            Assert.IsFalse(Object.FindFirstObjectByType<BulletCam>().IsPlaying, "The view is back at the rifle");

            // Long enough for the bang to have reached everyone, had it not been forgiven
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(kessler.GetComponent<Health>().IsDead, "The bullet never reached him");
            Assert.AreEqual(rounds, rifle.InMagazine, "The round comes back");
            if (AlertManager.Current != null)
            {
                Assert.AreEqual(0f, AlertManager.Current.Level, 0.01f, "Nobody noticed");
                Assert.AreEqual(AlertState.Calm, AlertManager.Current.PeakState);
            }
            Assert.AreEqual(MissionPhase.Playing, mission.Phase);
            Assert.GreaterOrEqual(SaveStore.Data.contractsUntilComic, 3, "Never two in a row: at least two plain contracts before the next");

            // Once per contract: the second shot goes through
            yield return ShootAt(kessler);
            yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 10f);
            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "The second shot is an ordinary one");
            var page = mission.LastPage;
            Assert.IsTrue(page.targetDown);
            Assert.AreEqual(1, page.shotsFired, "The spoiled shot isn't counted");
            CollectionAssert.Contains(page.stamps, Stamp.OneShot);
            Assert.IsTrue(page.notes.Any(n => n.Contains("pigeon")), "The journal page has a line about it");
        }

        [UnityTest]
        public IEnumerator SwitchedOffInSettings_NothingIsArmed()
        {
            yield return Load();
            SettingsStore.Active.comicMoments = false;
            ComicDirector.ForceNext = ComicKind.Pigeon;
            var mission = MissionManager.Current;
            yield return Begin();
            Assert.IsFalse(mission.GetComponent<ComicDirector>().Armed);
        }

        [UnityTest]
        public IEnumerator TheSaveCountsDown_ToTheNextMoment()
        {
            yield return Load();
            ComicDirector.OnlyWhenForced = false; // by the countdown, as in the real game
            SaveStore.Data.contractsUntilComic = 2;
            var mission = MissionManager.Current;
            yield return Begin();
            Assert.IsFalse(mission.GetComponent<ComicDirector>().Armed, "Two to go: not this contract");
            Assert.AreEqual(1, SaveStore.Data.contractsUntilComic);

            yield return Load();
            ComicDirector.OnlyWhenForced = false;
            mission = MissionManager.Current;
            yield return Begin();
            Assert.IsTrue(mission.GetComponent<ComicDirector>().Armed, "The countdown reached this contract");
            Assert.AreEqual(0, SaveStore.Data.contractsUntilComic, "It stays at 0 until a moment has really played");
        }
    }
}
