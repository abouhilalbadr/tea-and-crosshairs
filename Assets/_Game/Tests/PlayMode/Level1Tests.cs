using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Plays Level 1 "Rooftop Training" start to finish with only a (simulated) controller:
    /// dossier, phase 1 still dummies (with hold-over), phase 2 moving dummies (with lead),
    /// the final exam on Kessler, and the journal page with the challenge note.
    /// The test aims by setting the view directly (the stick itself is tested elsewhere).
    /// </summary>
    public class Level1Tests : InputTestFixture
    {
        Gamepad gamepad;
        AimController aim;
        RifleController rifle;
        MissionManager mission;
        PhaseDirector director;
        NoteScreen note;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings or journal
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("L01_RooftopTraining");
            yield return null;
            yield return null;
            aim = Object.FindFirstObjectByType<AimController>();
            rifle = aim.GetComponent<RifleController>();
            mission = MissionManager.Current;
            director = Object.FindFirstObjectByType<PhaseDirector>();
            note = Object.FindFirstObjectByType<NoteScreen>();
            SettingsStore.Active.bulletCam = false; // keeps the test quick; the bullet-cam has its own tests
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float realSeconds)
        {
            float end = Time.realtimeSinceStartup + realSeconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>
        /// Shoot like a player would: scope up, hold breath, aim at the chest with hold-over for the
        /// drop and lead for movement, fire, then wait for the bolt.
        /// </summary>
        IEnumerator Shoot(Transform target, System.Func<Vector3> velocity)
        {
            Press(gamepad.leftTrigger);
            Press(gamepad.leftStickButton);
            yield return new WaitForSeconds(0.5f);

            // Track the target for a few frames, like a player keeping the crosshair on it,
            // then pull the trigger. The shot leaves next frame, so lead by one frame more.
            for (int i = 0; i < 4; i++)
            {
                AimAt(target, velocity(), i == 3 ? Time.deltaTime : 0f);
                if (i == 3) Press(gamepad.rightTrigger);
                yield return null;
            }
            Release(gamepad.rightTrigger);
            Release(gamepad.leftStickButton);
            yield return new WaitForSeconds(1.3f); // bolt
        }

        /// <summary>Aim at the chest, held over for the drop and led for movement.</summary>
        void AimAt(Transform target, Vector3 velocity, float extraLeadSeconds)
        {
            var profile = rifle.Ballistics;
            Vector3 chest = target.Find("Body").position;
            float distance = Vector3.Distance(aim.transform.position, chest);
            var flight = BallisticsMath.Flight(profile, BallisticsMath.ZeroElevation(profile), distance);
            aim.LookAt(chest + velocity * (flight.time + extraLeadSeconds) - Vector3.up * flight.height);
        }

        [UnityTest]
        public IEnumerator WholeLevel_PlaysStartToFinish_WithOnlyAController()
        {
            yield return Load();
            Assert.AreEqual(MissionPhase.Briefing, mission.Phase);
            Assert.IsFalse(GameObject.Find("Dummy 100 m"), "Phase objects stay hidden until their phase");

            // Dossier → A
            yield return Tap(gamepad.buttonSouth);
            yield return null;
            Assert.IsTrue(note.IsOpen, "Mara's phase 1 note follows the dossier");
            Assert.AreEqual(0, director.CurrentIndex);
            Assert.IsFalse(mission.ContractRunning, "Practice shots don't count for the journal");

            // ---------- Phase 1: four still dummies ----------
            yield return Tap(gamepad.buttonSouth);
            Assert.IsTrue(director.PhaseRunning);
            foreach (var name in new[] { "Dummy 100 m", "Dummy 150 m", "Dummy 220 m", "Dummy 300 m" })
            {
                var dummy = GameObject.Find(name);
                yield return Shoot(dummy.transform, () => Vector3.zero);
                Assert.IsTrue(dummy.GetComponent<Health>().IsDead, $"{name} should be down");
            }
            Release(gamepad.leftTrigger);

            yield return WaitFor(() => note.IsOpen, 6f);
            Assert.AreEqual(1, director.CurrentIndex, "Phase 2 note");

            // ---------- Phase 2: two moving dummies ----------
            yield return Tap(gamepad.buttonSouth);
            foreach (var mover in Object.FindObjectsByType<RailMover>(FindObjectsSortMode.None).OrderBy(m => m.transform.position.z))
            {
                yield return WaitFor(() => mover.Velocity.sqrMagnitude > 1f, 2f); // mid-rail, not turning round
                yield return Shoot(mover.transform, () => mover.Velocity);
                Assert.IsTrue(mover.GetComponent<Health>().IsDead, $"{mover.transform.parent.name} should be down (led the target)");
            }
            Release(gamepad.leftTrigger);

            yield return WaitFor(() => note.IsOpen, 6f);
            Assert.AreEqual(2, director.CurrentIndex, "Final exam note");

            // ---------- Phase 3: the final exam ----------
            yield return Tap(gamepad.buttonSouth);
            Assert.IsTrue(mission.ContractRunning);
            Assert.IsNotNull(AlertManager.Current, "The alert switches on for the exam");
            Assert.IsFalse(GameObject.Find("Dummy 100 m"), "Practice dummies are cleared away");
            Assert.AreEqual(5, NpcBrain.All.Count);
            Assert.AreEqual(5, rifle.InMagazine, "Mara restocked the rifle");

            var kessler = NpcBrain.All.First(n => n.IsTarget);
            kessler.enabled = false; // stand still for the test's shot
            var agent = kessler.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            yield return Shoot(kessler.transform, () => Vector3.zero);
            Release(gamepad.leftTrigger);

            yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 8f);
            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Kessler down → journal page");
            var page = mission.LastPage;
            Assert.AreEqual("Rooftop Training", page.levelTitle);
            Assert.IsTrue(page.targetDown);
            Assert.AreEqual(1, page.shotsFired, "Only the exam shot counts");
            CollectionAssert.Contains(page.stamps, Stamp.OneShot);
            Assert.IsTrue(page.notes.Any(n => n.Contains("no misses")), "Phase 1 without a miss is noted as a challenge");
            CollectionAssert.Contains(SniperGame.Core.SaveStore.Data.finishedLevels, "L01_RooftopTraining", "Chapter 1 is finished");
            CollectionAssert.Contains(SniperGame.Core.SaveStore.Data.challengesMet, "L01_RooftopTraining#0", "The no-misses challenge is remembered");
            CollectionAssert.Contains(SniperGame.Core.SaveStore.Data.unlockedLevels, "L02_MarketSquare", "...which opens chapter 2 (the first unlock of the day)");
        }

        [UnityTest]
        public IEnumerator TowerB_SeesTheBusShelter()
        {
            yield return Load();
            yield return Tap(gamepad.buttonSouth); // dossier
            yield return Tap(gamepad.buttonSouth); // phase 1 note

            yield return Tap(gamepad.rightShoulder);
            yield return new WaitForSeconds(2.3f);
            Assert.AreEqual("Water tower (B)", aim.CurrentPoint.DisplayName);

            // A clear line from the tower's eye to where Kessler stands still
            Vector3 eye = Camera.main.transform.position;
            Vector3 shelter = new Vector3(5.2f, 1.2f, 258f);
            Assert.IsFalse(Physics.Linecast(eye, shelter, ~0, QueryTriggerInteraction.Ignore), "Nothing should block the tower's view of the shelter");
        }
    }
}
