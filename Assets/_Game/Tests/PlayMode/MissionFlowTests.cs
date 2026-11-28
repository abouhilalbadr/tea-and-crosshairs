using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.Input;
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
using UnityEngine.UI;

namespace SniperGame.Tests
{
    /// <summary>
    /// The step (e) checks: dossier → play → journal page with the right stamps (controller only),
    /// hitting a civilian adds Messy, settings sliders change values and survive a restart,
    /// and prompts switch when you change device.
    /// </summary>
    public class MissionFlowTests : InputTestFixture
    {
        Gamepad gamepad;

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
            ActiveDeviceTracker.Report(ControlDevice.KeyboardMouse);
            base.TearDown();
        }

        IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>
        /// Ask the person to stand still (so the test's aim is exact, not a lead guess),
        /// raise the scope, aim at the body and fire once.
        /// </summary>
        IEnumerator ShootAt(NpcBrain person)
        {
            person.enabled = false; // stop deciding where to walk
            var agent = person.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            Object.FindFirstObjectByType<AimController>().LookAt(person.transform.Find("Body").position); // the chest
            yield return null;
            yield return null;
            yield return Tap(gamepad.rightTrigger);
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float realSeconds)
        {
            float end = Time.realtimeSinceStartup + realSeconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Dossier_Play_JournalPage_WithTheRightStamps_ControllerOnly()
        {
            yield return Load("NpcTest");
            var mission = MissionManager.Current;
            var dossier = Object.FindFirstObjectByType<DossierScreen>();
            var scope = Object.FindFirstObjectByType<ScopeController>();

            Assert.AreEqual(MissionPhase.Briefing, mission.Phase);
            Assert.IsTrue(dossier.IsOpen, "The contract starts with the dossier");

            // Gameplay is off while the dossier is open
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(scope.IsScoped, "No aiming while reading the dossier");
            Release(gamepad.leftTrigger);
            yield return null;

            // A (the controller's confirm button) presses the highlighted Begin button
            yield return Tap(gamepad.buttonSouth);
            yield return null;
            Assert.AreEqual(MissionPhase.Playing, mission.Phase);
            Assert.IsFalse(dossier.IsOpen);
            Assert.IsTrue(ActiveDeviceTracker.Current.IsGamepad(), "Pressing A in a menu switches prompts to the controller");

            var kessler = NpcBrain.All.First(n => n.IsTarget);
            string landed = "no bullet landed";
            System.Action<ShotReport> note = r => landed =
                $"hit {(r.Collider ? r.Collider.name : "nothing")} on {(r.Collider && r.Collider.transform.parent ? r.Collider.transform.parent.name : "-")}, outcome {r.Outcome}, at {r.Distance:0.0} m";
            Projectile.Landed += note;
            yield return ShootAt(kessler);
            yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 8f);
            Projectile.Landed -= note;

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, $"Kessler should drop and the journal page appear ({landed})");
            var page = mission.LastPage;
            Assert.IsTrue(page.targetDown);
            Assert.AreEqual(1, page.shotsFired);
            CollectionAssert.Contains(page.stamps, Stamp.OneShot);
            CollectionAssert.Contains(page.stamps, Stamp.LongShot, "Over the test level's 100 m");
            CollectionAssert.DoesNotContain(page.stamps, Stamp.Messy);
            Assert.IsTrue(Object.FindFirstObjectByType<JournalScreen>().IsOpen);
            Assert.AreEqual(1, JournalStore.LoadAll().Count, "The page is saved to the journal file");
            Release(gamepad.leftTrigger);
        }

        [UnityTest]
        public IEnumerator HittingACivilian_AddsTheMessyNote()
        {
            yield return Load("NpcTest");
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;

            var civilian = NpcBrain.All.First(n => !n.IsTarget && n.name == "Stroller");
            var civilianHealth = civilian.GetComponent<Health>();
            yield return ShootAt(civilian);
            yield return WaitFor(() => civilianHealth.IsDead, 2f);
            Assert.IsTrue(civilianHealth.IsDead, "The shot should hit the stroller");

            // End the contract by dropping Kessler directly (no second shot needed for this check)
            NpcBrain.All.First(n => n.IsTarget).GetComponent<Health>()
                .TakeDamage(new DamageInfo { Amount = 400f, Region = HitboxRegion.Head, Direction = Vector3.forward });
            var mission = MissionManager.Current;
            yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 6f);

            CollectionAssert.Contains(mission.LastPage.stamps, Stamp.Messy);
            Release(gamepad.leftTrigger);
        }

        [UnityTest]
        public IEnumerator Pause_SlidersChangeSettings_AndTheyStayAfterRestarting()
        {
            yield return Load("ScopeTest");
            var pause = Object.FindFirstObjectByType<PauseMenu>();

            yield return Tap(gamepad.startButton);
            Assert.IsTrue(pause.IsOpen, "Menu / Start opens the pause card");
            Assert.AreEqual(0f, Time.timeScale, "The game is frozen while paused");

            var rows = pause.GetComponentsInChildren<SettingRow>(true);
            rows.First(r => r.Setting == SettingId.MouseSensitivity).Slider.value = 2.5f;
            rows.First(r => r.Setting == SettingId.BulletCam).Toggle.isOn = false;
            Assert.AreEqual(2.5f, SettingsStore.Active.mouseSensitivity, 0.001f, "Applies straight away");
            Assert.IsTrue(File.Exists(TestFiles.SettingsPath), "Saved to the settings file");

            yield return Tap(gamepad.startButton);
            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);

            // "Restart the game": forget the loaded copy and load again from the file
            SettingsStore.ForgetLoaded();
            var reloaded = SettingsStore.Resolve(ScriptableObject.CreateInstance<ControlSettings>());
            Assert.AreEqual(2.5f, reloaded.mouseSensitivity, 0.001f);
            Assert.IsFalse(reloaded.bulletCam);
        }

        [Test]
        public void Prompts_SwitchWithTheDevice()
        {
            var go = new GameObject("Prompt", typeof(RectTransform));
            var text = go.AddComponent<TMPro.TextMeshProUGUI>();
            var prompt = go.AddComponent<ControlPrompt>();
            prompt.Template = "{Scope} to aim · {Fire} to shoot";

            ActiveDeviceTracker.Report(ControlDevice.KeyboardMouse);
            Assert.AreEqual("Right mouse to aim · Left mouse to shoot", text.text);
            ActiveDeviceTracker.Report(ControlDevice.Xbox);
            Assert.AreEqual("LT to aim · RT to shoot", text.text);
            ActiveDeviceTracker.Report(ControlDevice.PlayStation);
            Assert.AreEqual("L2 to aim · R2 to shoot", text.text);

            Object.DestroyImmediate(go);
        }
    }
}
