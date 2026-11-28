using System.Collections;
using System.Linq;
using NUnit.Framework;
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
    /// Step 5f: The Dam, the last chapter. Two wind areas blowing almost opposite ways; the Broker's four
    /// bodyguards open and close gaps around him; one shot from the canyon ridge (850 m) through both winds
    /// meets both challenges and ends the story (Mara's last note, the journal's epilogue).
    /// </summary>
    public class Level8Tests : InputTestFixture
    {
        const string Scene = "L08_TheDam";
        Gamepad gamepad;

        public override void Setup()
        {
            base.Setup();
            TestFiles.Clear(); // never touch the real settings, journal or save
            Difficulty.ForgetLoaded();
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            Difficulty.ForgetLoaded();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load(bool begin = true)
        {
            SceneManager.LoadScene(Scene);
            yield return null;
            yield return null;
            if (!begin) yield break;
            Object.FindFirstObjectByType<DossierScreen>().Begin();
            yield return null;
        }

        static NpcBrain Broker => NpcBrain.All.First(n => n.IsTarget);
        static Escort[] Escorts => Object.FindObjectsByType<Escort>(FindObjectsSortMode.None);
        static Vector3 RidgeEye => Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).Single(v => v.DisplayName == "Canyon ridge").transform.position;

        [UnityTest]
        public IEnumerator Dossier_TheBroker_FourBodyguards_TwoPositions()
        {
            Assert.IsTrue(SceneFlow.CanLoad(Scene), "The Dam must be in Build Settings");
            yield return Load(begin: false);
            Assert.AreEqual("The Broker", Broker.Target.Profile.targetName);
            Assert.IsTrue(Broker.GetComponent<Gait>().Limp, "He walks with a cane");
            Assert.AreEqual(4, Escorts.Length);
            Assert.IsTrue(Escorts.All(e => e.Protectee == Broker && e.GetComponent<Guard>() != null), "Four bodyguards around him");

            var vantages = Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None);
            Vector3 railing = RailingSpot() + Vector3.up * 1.15f;
            Assert.That(Vector3.Distance(vantages.Single(v => v.DisplayName == "Canyon ridge").transform.position, railing), Is.InRange(840f, 860f));
            Assert.That(Vector3.Distance(vantages.Single(v => v.DisplayName == "Spillway tower").transform.position, railing), Is.InRange(590f, 610f));

            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("Charcoal overcoat, white hair, walks with a cane", texts);
            StringAssert.Contains("Kill shot over 800 m · Use only one bullet", texts);
        }

        [UnityTest]
        public IEnumerator TheCanyon_AndTheDam_BlowAlmostOppositeWays()
        {
            yield return Load();
            Vector3 canyon = WindManager.Sample(RidgeEye);
            Vector3 dam = WindManager.Sample(RailingSpot() + Vector3.up);
            Vector3 reservoir = WindManager.Sample(new Vector3(0f, 45f, -300f));
            Assert.Greater(canyon.magnitude, dam.magnitude, "The canyon funnels it harder");
            Assert.Less(Vector3.Dot(canyon.normalized, dam.normalized), -0.5f, "Over the dam it blows the other way");
            Assert.AreEqual(WindManager.Active.Current, reservoir, "Over the reservoir: the level's own wind");

            // A shot from the ridge spends about half its way in each
            int inCanyon = 0;
            for (int i = 0; i < 20; i++)
                if (Object.FindObjectsByType<WindArea>(FindObjectsSortMode.None).Single(a => a.name.Contains("Canyon"))
                        .Contains(Vector3.Lerp(RidgeEye, RailingSpot(), (i + 0.5f) / 20f))) inCanyon++;
            Assert.That(inCanyon, Is.InRange(7, 13));
        }

        [UnityTest]
        public IEnumerator AtTheRailing_TheGapsBetweenHisGuardsOpenAndClose()
        {
            yield return Load();
            yield return StandAtTheRailing();
            yield return new WaitForSeconds(2f); // the guards settle into their ring

            int clear = 0, blocked = 0;
            float end = Time.time + 10f; // more than one swing of the ring
            while (Time.time < end)
            {
                if (LineIsClear(RidgeEye, Broker)) clear++; else blocked++;
                yield return null;
            }
            float open = clear / (float)(clear + blocked);
            Assert.That(open, Is.InRange(0.1f, 0.9f), $"Gaps should open and close (open {open:P0} of the time)");
            Assert.IsTrue(Broker.IsInStillMoment, "He's still at the railing");
        }

        [UnityTest]
        public IEnumerator OneShotFromTheRidge_ThroughBothWinds_EndsTheStory()
        {
            yield return Load();
            yield return StandAtTheRailing();
            // Step his guards back a few metres (the gaps have their own test), and still the gusts so the aim holds
            foreach (var escort in Escorts)
            {
                escort.enabled = false;
                escort.GetComponent<NavMeshAgent>().Warp(escort.transform.position + Vector3.left * 8f);
            }
            StillTheGusts();
            Physics.SyncTransforms();
            Press(gamepad.leftTrigger);
            yield return new WaitForSeconds(0.4f);
            // Hold breath, as you would at 850 m: a mil of sway is most of a metre there, wider than his chest
            Press(gamepad.leftStickButton);
            yield return new WaitForSeconds(0.8f);

            var aim = Object.FindFirstObjectByType<AimController>();
            Vector3 chest = Broker.transform.Find("Body").position;
            aim.LookAt(SolveAim(aim.transform, chest));
            yield return null;
            aim.LookAt(SolveAim(aim.transform, chest)); // once more, from exactly where the view now is
            yield return null;
            Press(gamepad.rightTrigger);
            yield return null;
            Release(gamepad.rightTrigger);
            Release(gamepad.leftStickButton);

            var mission = MissionManager.Current;
            float end = Time.realtimeSinceStartup + 25f; // the slow bullet-cam plays first
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Release(gamepad.leftTrigger);

            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "The Broker down → the last page");
            var page = mission.LastPage;
            Assert.Greater(page.shotDistance, 800f);
            string notes = string.Join(" ", page.notes);
            StringAssert.Contains("a kill shot over 800 m", notes);
            StringAssert.Contains("one bullet", notes);
            StringAssert.Contains("that's the last of his names", notes, "Mara's last note");

            Assert.IsTrue(StoryProgress.IsComplete(SaveStore.Data), "The story is complete");
            StringAssert.StartsWith("The story is complete", StoryProgress.Summary(SaveStore.Data, System.DateTime.Now));
            var book = JournalBookPages.Build(JournalStore.LoadAll(), null, null, null, StoryProgress.IsComplete(SaveStore.Data));
            Assert.AreEqual("The last page", book[book.Count - 2].title, "The journal closes with the epilogue...");
            Assert.AreEqual("Thank you for playing", book.Last().title, "...and a thank-you facing it");
            StringAssert.Contains("The story is complete.", book.First().body);
        }

        [UnityTest]
        public IEnumerator Focus_HeBoardsAfterAMinuteAndAHalf()
        {
            Difficulty.Set(Difficulty.Catalog.profiles.First(p => p.displayName == "Focus"));
            yield return Load();
            var mission = MissionManager.Current;
            Assert.AreEqual(90f, mission.FocusTimeLeft, 0.5f);
            Time.timeScale = 20f;
            float end = Time.realtimeSinceStartup + 15f;
            while (mission.Phase != MissionPhase.Complete && Time.realtimeSinceStartup < end) yield return null;
            Time.timeScale = 1f;
            Assert.AreEqual(MissionPhase.Complete, mission.Phase, "Time's up: he's aboard");
            Assert.IsFalse(mission.LastPage.targetDown);
            Assert.IsFalse(StoryProgress.IsComplete(SaveStore.Data), "No ending without the Broker");
        }

        // ---------- Helpers ----------

        /// <summary>The midpoint railing: the Broker's still moment.</summary>
        static Vector3 RailingSpot() => Object.FindObjectsByType<Waypoint>(FindObjectsSortMode.None).First(p => p.IsStillMoment).transform.position;

        /// <summary>Put him at the midpoint railing (as if he'd walked there), standing still, his guards around him.</summary>
        static IEnumerator StandAtTheRailing()
        {
            var spot = Object.FindObjectsByType<Waypoint>(FindObjectsSortMode.None).First(p => p.IsStillMoment).transform;
            Broker.GetComponent<NavMeshAgent>().Warp(spot.position);
            Broker.KeepAppointment(spot); // a standing appointment: stays until told otherwise
            foreach (var escort in Escorts) escort.GetComponent<NavMeshAgent>().Warp(escort.Slot);
            Physics.SyncTransforms();
            float end = Time.realtimeSinceStartup + 5f;
            while (!Broker.IsInStillMoment && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(Broker.IsInStillMoment);
        }

        /// <summary>Nothing but the Broker himself between the eye and his chest (a guard's body counts as in the way).</summary>
        static bool LineIsClear(Vector3 eye, NpcBrain target)
        {
            Vector3 chest = target.transform.Find("Body").position;
            var hits = Physics.RaycastAll(eye, (chest - eye).normalized, Vector3.Distance(eye, chest) - 0.05f, ~0, QueryTriggerInteraction.Ignore);
            return hits.All(h => h.collider.GetComponentInParent<NpcBrain>() == target);
        }

        static void StillTheGusts()
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var manager = WindManager.Active;
            typeof(WindManager).GetField("gustStrength", flags).SetValue(manager, 0f);
            typeof(WindManager).GetField("directionWobble", flags).SetValue(manager, 0f);
            foreach (var area in Object.FindObjectsByType<WindArea>(FindObjectsSortMode.None))
                typeof(WindArea).GetField("gustStrength", flags).SetValue(area, 0f);
        }

        /// <summary>
        /// Where to put the crosshair so the bullet lands on <paramref name="target"/>: fly a pretend bullet the way the
        /// rifle would (zero elevation, the real winds along the way), see where it passes, and correct; a few rounds.
        /// </summary>
        static Vector3 SolveAim(Transform eye, Vector3 target)
        {
            var profile = Object.FindFirstObjectByType<RifleController>().Ballistics;
            float zero = BallisticsMath.ZeroElevation(profile);
            Vector3 aimPoint = target;
            for (int round = 0; round < 6; round++)
            {
                Vector3 forward = (aimPoint - eye.position).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                var s = new BulletState { Position = eye.position, Velocity = Quaternion.AngleAxis(-zero, right) * forward * profile.muzzleSpeed };
                Vector3 toTarget = target - eye.position;
                float range = toTarget.magnitude;
                Vector3 line = toTarget / range;
                while (Vector3.Dot(s.Position - eye.position, line) < range && s.Time < profile.maxFlightSeconds)
                    BallisticsMath.Advance(ref s, profile, Time.fixedDeltaTime, 0, out _);
                Vector3 miss = s.Position - target;
                aimPoint -= miss - Vector3.Dot(miss, line) * line; // only the sideways and up/down part
            }
            return aimPoint;
        }
    }
}
