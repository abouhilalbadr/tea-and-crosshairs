using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Combat;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SniperGame.Tests
{
    /// <summary>
    /// Step (t): guards. They see further, never run away, raise the alert extra when they notice trouble
    /// themselves, and catch the glint of a scope held on them for 3 s (with a warning tip first).
    /// Uses the NPC test street, turning one walker into a guard for each test.
    /// </summary>
    public class GuardTests : InputTestFixture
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
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        /// <summary>Load the test street, start the contract, and make one walker a guard standing still.</summary>
        IEnumerator StreetWithAGuard(System.Action<Guard> ready)
        {
            SceneManager.LoadScene("NpcTest");
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;

            var person = NpcBrain.All.First(n => !n.IsTarget);
            var agent = person.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            var guard = person.gameObject.AddComponent<Guard>();
            yield return null;
            ready(guard);
        }

        static void Freeze(NpcBrain npc)
        {
            npc.enabled = false;
            var agent = npc.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        [UnityTest]
        public IEnumerator Guards_SeeFurther_AndNeverRunAway()
        {
            Guard guard = null;
            yield return StreetWithAGuard(g => guard = g);
            Assert.AreEqual(60f, guard.GetComponent<NpcPerception>().SightRange, "Guards watch further than civilians (40 m)");
            Assert.IsTrue(guard.Brain.IsGuard);

            AlertManager.Current.Raise(80f, guard.transform.position + guard.transform.forward * 10f); // Alarmed
            yield return new WaitForSeconds(0.5f);
            Assert.AreNotEqual(NpcState.Flee, guard.Brain.State, "Civilians flee; a guard stands and watches");
        }

        [UnityTest]
        public IEnumerator AGuardWhoSeesABody_RaisesTheAlertExtra()
        {
            Guard guard = null;
            yield return StreetWithAGuard(g => guard = g);
            Freeze(guard.Brain);
            // An open stretch of the street, looking along it (nothing in the way)
            guard.GetComponent<NavMeshAgent>().Warp(new Vector3(0f, 0f, 112f));
            guard.transform.rotation = Quaternion.LookRotation(Vector3.right);

            // Someone drops right in front of the guard (left switched on, so his fall registers)
            var victim = NpcBrain.All.First(n => !n.IsTarget && n != guard.Brain);
            victim.GetComponent<NavMeshAgent>().Warp(guard.transform.position + guard.transform.forward * 6f);
            Physics.SyncTransforms(); // his colliders move with him before he falls
            victim.GetComponent<Health>().TakeDamage(new DamageInfo { Amount = 400f, Region = HitboxRegion.Torso, Direction = Vector3.forward });
            yield return null;
            float afterKill = AlertManager.Current.Level;
            guard.GetComponent<NpcPerception>().ScanNow();

            var eye = guard.transform.position + Vector3.up * 1.6f;
            Assert.IsTrue(guard.Alerted, $"victim down={victim.IsDown}, {Vector3.Distance(eye, victim.BodyCentre):F1} m, " +
                $"{Vector3.Angle(guard.transform.forward, Vector3.ProjectOnPlane(victim.BodyCentre - eye, Vector3.up)):F0}°, " +
                $"guard active={guard.Brain.IsActiveInTown}, sees={guard.GetComponent<NpcPerception>().CanSee(victim.BodyCentre)}");
            Assert.IsTrue(Guard.AnyAlerted);
            Assert.GreaterOrEqual(AlertManager.Current.Level - afterKill, 35f + 25f - 0.1f, "A body seen (35) plus the guard's extra (25)");
        }

        [UnityTest]
        public IEnumerator HoldingTheScopeOnAGuard_GetsAWarning_ThenHeCatchesTheGlint()
        {
            Guard guard = null;
            yield return StreetWithAGuard(g => guard = g);
            // Everyone stands still: a passer-by walking in front of the guard hides the glint from him for a moment
            // (as it should), which would start his three seconds again
            foreach (var person in NpcBrain.All.ToList()) Freeze(person);

            // The guard faces the rooftop (the player)
            var view = Camera.main.transform;
            var toPlayer = view.position - guard.transform.position;
            toPlayer.y = 0f;
            guard.transform.rotation = Quaternion.LookRotation(toPlayer);
            Vector3 stoodAt = guard.transform.position;
            Assert.Less(Vector3.Distance(view.position, guard.transform.position), 150f, "Within glint range");

            Press(gamepad.leftTrigger); // scope up
            yield return new WaitForSeconds(0.3f);
            Object.FindFirstObjectByType<AimController>().LookAt(guard.Brain.BodyCentre);

            var hint = Object.FindFirstObjectByType<HintCard>();
            float levelWhenCaught = -1f;
            System.Action<Guard> caught = _ => levelWhenCaught = AlertManager.Current.Level;
            Guard.CaughtGlint += caught;
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(guard.Alerted, "Not yet");
            StringAssert.Contains("glint", hint.Text, "A warning first");

            yield return new WaitForSeconds(1.5f);
            var glint = Object.FindFirstObjectByType<ScopeGlint>();
            var toView = view.position - guard.transform.position;
            string state = $"held {glint.Seconds:F2} s on {(glint.Watched != null ? glint.Watched.name : "nobody")}, guard moved " +
                $"{Vector3.Distance(guard.transform.position, stoodAt):F2} m, faces {Vector3.Angle(guard.transform.forward, Vector3.ProjectOnPlane(toView, Vector3.up)):F0}° off the player, " +
                $"aim {Vector3.Angle(view.forward, guard.Brain.BodyCentre - view.position):F2}° off him";
            Release(gamepad.leftTrigger);
            Guard.CaughtGlint -= caught;
            Assert.IsTrue(guard.Alerted, "After 3 s he catches the glint: " + state);
            Assert.GreaterOrEqual(levelWhenCaught, 50f - 0.1f, "The glint adds 50 to the alert");
        }

        [UnityTest]
        public IEnumerator AQuickLook_IsSafe_AndAGuardFacingAwayCantSeeTheGlint()
        {
            Guard guard = null;
            yield return StreetWithAGuard(g => guard = g);
            Freeze(guard.Brain);
            var view = Camera.main.transform;
            var awayFromPlayer = guard.transform.position - view.position;
            awayFromPlayer.y = 0f;
            guard.transform.rotation = Quaternion.LookRotation(awayFromPlayer); // his back to you

            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.3f);
            Object.FindFirstObjectByType<AimController>().LookAt(guard.Brain.BodyCentre);
            yield return new WaitForSeconds(3.5f);
            Release(gamepad.leftTrigger);
            Assert.IsFalse(guard.Alerted, "He can't see your scope from behind");
            Assert.IsFalse(Guard.AnyAlerted);
        }

        [Test]
        public void GuardsChallenge_IsWorded()
        {
            Assert.AreEqual("Guards never alerted", new Challenge { kind = ChallengeKind.GuardsNeverAlerted }.Describe(""));
        }
    }
}
