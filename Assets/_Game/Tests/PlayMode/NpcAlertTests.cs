using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Loads the NpcTest street (with simulated input, so a real controller can't interfere) and
    /// checks the step (d) list: routes and idle stops, reacting to a shot a moment later,
    /// seeing a body, and the target running to his exit at full alert, then coming back.
    /// Time is sped up where people need to walk a long way.
    /// </summary>
    public class NpcAlertTests : InputTestFixture
    {
        Gamepad gamepad;
        AlertManager alert;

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

        IEnumerator LoadStreet()
        {
            SceneManager.LoadScene("NpcTest");
            yield return null;
            yield return null;
            alert = AlertManager.Current;
            Assert.IsNotNull(alert, "The street needs an AlertManager");

            // The contract opens with the dossier (gameplay off): press Begin
            var dossier = Object.FindFirstObjectByType<SniperGame.UI.DossierScreen>();
            if (dossier != null) dossier.Begin();
            yield return null;
        }

        static NpcBrain Npc(string name) => NpcBrain.All.First(n => n.name == name);
        static NpcBrain Kessler => NpcBrain.All.First(n => n.IsTarget);

        static IEnumerator WaitGameSeconds(float seconds, System.Func<bool> until = null)
        {
            float end = Time.time + seconds;
            while (Time.time < end && (until == null || !until()))
                yield return null;
        }

        [Test]
        public void AlertStates_MatchTheDesignRanges()
        {
            Assert.AreEqual(AlertState.Calm, AlertManager.StateFor(0f));
            Assert.AreEqual(AlertState.Calm, AlertManager.StateFor(33.9f));
            Assert.AreEqual(AlertState.Suspicious, AlertManager.StateFor(34f));
            Assert.AreEqual(AlertState.Suspicious, AlertManager.StateFor(66.9f));
            Assert.AreEqual(AlertState.Alarmed, AlertManager.StateFor(67f));
            Assert.AreEqual(AlertState.Alarmed, AlertManager.StateFor(99.9f));
            Assert.AreEqual(AlertState.Full, AlertManager.StateFor(100f));
        }

        [UnityTest]
        public IEnumerator People_WalkTheirRoutes_AndPauseAtIdlePoints()
        {
            yield return LoadStreet();
            Assert.AreEqual(5, NpcBrain.All.Count);
            Vector3 strollerStart = Npc("Stroller").transform.position;

            Time.timeScale = 4f;
            bool someoneIdled = false;
            float end = Time.time + 14f;
            while (Time.time < end)
            {
                someoneIdled |= NpcBrain.All.Any(n => n.State == NpcState.Idle);
                yield return null;
            }

            Assert.IsTrue(someoneIdled, "Someone should stop at an idle point (the bench, a shop window)");
            Assert.Greater(Vector3.Distance(strollerStart, Npc("Stroller").transform.position), 5f, "The stroller should have walked");
            Assert.AreEqual(AlertState.Calm, alert.State);
        }

        [UnityTest]
        public IEnumerator Gunshot_IsHeardAMomentLater()
        {
            yield return LoadStreet();
            var aim = Object.FindFirstObjectByType<AimController>();

            // Raise the scope and fire into the sky, so nothing is hit and nobody is nearly hit
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            aim.LookAt(aim.transform.position + new Vector3(0f, 40f, 100f));
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);

            Assert.AreEqual(0f, alert.Level, 0.001f, "The sound can't have reached anyone yet (about 0.3 s to the street)");

            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(20f, alert.Level, 1.5f, "Gunshot heard = +20");
            Assert.IsTrue(NpcBrain.All.Any(n => n.State == NpcState.Looking), "People should turn towards the shot");
            Release(gamepad.leftTrigger);
        }

        [UnityTest]
        public IEnumerator SeeingABody_RaisesTheMeter_AndTheWitnessFlees()
        {
            yield return LoadStreet();
            var victim = Npc("Stroller");
            victim.GetComponent<Health>().TakeDamage(new DamageInfo { Amount = 200f, Direction = Vector3.forward, Point = victim.transform.position });
            Assert.AreEqual(40f, alert.Level, 0.5f, "Civilian down = +40");
            yield return new WaitForSeconds(0.6f); // let the body drop

            // Put a passer-by 6 m away, looking straight at the body
            var witness = Npc("Window Shopper");
            Vector3 body = victim.BodyCentre;
            Vector3 spot = body + new Vector3(6f, 0f, 0f);
            NavMesh.SamplePosition(spot, out NavMeshHit hit, 3f, NavMesh.AllAreas);
            witness.GetComponent<NpcMotor>().Teleport(hit.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(body - hit.position, Vector3.up)));
            witness.GetComponent<NpcPerception>().ScanNow();

            Assert.GreaterOrEqual(alert.Level, 72f, "Body seen = +35 on top (less a second of draining)");
            Assert.AreEqual(AlertState.Alarmed, alert.State);
            Assert.GreaterOrEqual(alert.WitnessCount, 1);
            Assert.AreEqual(NpcState.Flee, witness.State);
        }

        [UnityTest]
        public IEnumerator FullAlert_TargetRunsToHisExit_ThenTheTownCalmsAndHeReturns()
        {
            yield return LoadStreet();
            alert.CalmDownSeconds = 3f;
            var kessler = Kessler;

            alert.Raise(100f, kessler.transform.position);
            yield return null;
            Assert.AreEqual(AlertState.Full, alert.State);
            Assert.AreEqual(NpcState.Escape, kessler.State);
            Assert.AreEqual(4.5f, kessler.GetComponent<NavMeshAgent>().speed, 0.01f, "Escape speed from the profile");

            Time.timeScale = 5f;
            yield return WaitGameSeconds(40f, () => kessler.IsHidden);
            Assert.IsTrue(kessler.IsHidden, "He should reach the alley and disappear");
            Vector3 alley = kessler.transform.position;

            yield return WaitGameSeconds(5f, () => alert.State == AlertState.Calm);
            yield return null;
            Assert.AreEqual(AlertState.Calm, alert.State, "No fail: the town calms down");
            Assert.AreEqual(0f, alert.Level, 0.5f);
            Assert.AreEqual(NpcState.Patrol, kessler.State, "His routine starts again");
            Assert.Less(Vector3.Distance(kessler.transform.position, alley), 3f,
                "He steps back out of the alley he left by (no popping up in the middle of the street)");

            // Passers-by step out one by one over the next few seconds
            yield return WaitGameSeconds(9f, () => NpcBrain.All.All(n => !n.IsHidden));
            Assert.IsTrue(NpcBrain.All.All(n => !n.IsHidden), "Everyone who fled comes back");
        }

        [UnityTest]
        public IEnumerator Alarm_PassersByReactOneByOne_NotAsOne()
        {
            yield return LoadStreet();
            var passersBy = NpcBrain.All.Where(n => n.IsPasserBy).ToList();
            Assert.GreaterOrEqual(passersBy.Count, 3);
            alert.Raise(70f, Vector3.zero);

            // Note the moment each one starts to run
            var started = new System.Collections.Generic.Dictionary<NpcBrain, float>();
            float end = Time.time + 3f;
            while (Time.time < end && started.Count < passersBy.Count)
            {
                foreach (var person in passersBy)
                    if (!started.ContainsKey(person) && (person.State == NpcState.Flee || person.IsHidden)) started[person] = Time.time;
                yield return null;
            }
            Assert.AreEqual(passersBy.Count, started.Count, "Everyone runs within a couple of seconds");
            Assert.Greater(started.Values.Max() - started.Values.Min(), 0.05f, "…but not all in the same instant");
        }

        [UnityTest]
        public IEnumerator StreetMoodNote_TellsYouWhatTheStreetIsDoing()
        {
            yield return LoadStreet();
            alert.CalmDownSeconds = 3f;
            var note = Object.FindFirstObjectByType<SniperGame.UI.StreetMoodNote>();
            var kessler = Kessler;

            alert.Raise(70f, kessler.transform.position);
            yield return null;
            StringAssert.Contains("running for the doorways", note.Message);
            Assert.IsTrue(note.IsShowing);

            alert.Raise(30f, kessler.transform.position);
            yield return null;
            StringAssert.Contains("making a run for it", note.Message);

            Time.timeScale = 5f;
            yield return WaitGameSeconds(40f, () => kessler.IsHidden);
            yield return null;
            StringAssert.Contains("slipped away", note.Message);
            StringAssert.Contains("calm again in", note.Message, "A countdown, so the wait isn't a mystery");
            Assert.IsTrue(note.IsShowing);

            yield return WaitGameSeconds(5f, () => alert.State == AlertState.Calm);
            yield return null;
            StringAssert.Contains("All calm again", note.Message);
            StringAssert.Contains("back on the usual walk", note.Message);
        }

        [UnityTest]
        public IEnumerator StreetMoodNote_OnceTheTargetIsDown_NeverSaysHesHidingOrRunning()
        {
            yield return LoadStreet();
            var note = Object.FindFirstObjectByType<SniperGame.UI.StreetMoodNote>();
            var kessler = Kessler;
            kessler.GetComponent<Health>().TakeDamage(new DamageInfo { Amount = 500f, Direction = Vector3.forward, Point = kessler.transform.position });
            Assert.IsTrue(kessler.IsDown);
            yield return null;

            alert.Raise(100f, kessler.transform.position);
            yield return null;
            StringAssert.Contains("running for the doorways", note.Message);
            StringAssert.DoesNotContain("hiding", note.Message);
            StringAssert.DoesNotContain("run for it", note.Message);
        }

        [UnityTest]
        public IEnumerator Alarmed_TargetTakesCover_CiviliansFlee()
        {
            yield return LoadStreet();
            alert.Raise(70f, Vector3.zero);
            yield return null;
            Assert.AreEqual(NpcState.Cover, Kessler.State, "The target reacts at once, as his dossier says");
            // Passers-by each take their own moment (a few freeze for a second or two) before they run
            yield return WaitGameSeconds(2.5f, () => NpcBrain.All.Where(n => !n.IsTarget).All(n => n.State == NpcState.Flee || n.IsHidden));
            Assert.IsTrue(NpcBrain.All.Where(n => !n.IsTarget).All(n => n.State == NpcState.Flee || n.IsHidden));
        }

        [UnityTest]
        public IEnumerator Suspicious_TargetHurries()
        {
            yield return LoadStreet();
            var kessler = Kessler;
            float normal = kessler.WalkSpeed;
            alert.Raise(50f, Vector3.zero); // stays Suspicious while he looks (it drains 2 per second)
            yield return null;
            Assert.AreEqual(NpcState.Looking, kessler.State, "First he stops and looks towards the noise");

            Time.timeScale = 4f;
            yield return WaitGameSeconds(4f, () => kessler.State == NpcState.Patrol);
            Assert.AreEqual(normal * 1.4f, kessler.GetComponent<NavMeshAgent>().speed, 0.05f, "Then he walks on, faster");
        }

        [UnityTest]
        public IEnumerator Meter_DrainsSlowlyWhenQuiet()
        {
            yield return LoadStreet();
            alert.Raise(30f, Vector3.zero);
            float start = alert.Level;
            yield return WaitGameSeconds(2f);
            Assert.AreEqual(start - 4f, alert.Level, 0.6f, "−2 per second while below Alarmed");
        }

        [UnityTest]
        public IEnumerator WoundedTarget_RaisesTheMeter_AndTriesToEscape()
        {
            yield return LoadStreet();
            var kessler = Kessler;
            kessler.GetComponent<Health>().TakeDamage(new DamageInfo { Amount = 45f, Region = HitboxRegion.Limb, Direction = Vector3.forward, Point = kessler.transform.position });
            yield return null;
            Assert.AreEqual(30f, alert.Level, 0.5f, "Target wounded = +30");
            Assert.AreEqual(NpcState.Escape, kessler.State);
            Assert.Less(kessler.GetComponent<NavMeshAgent>().speed, 4.5f, "He limps");
        }
    }
}
