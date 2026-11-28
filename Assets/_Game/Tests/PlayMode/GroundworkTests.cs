using System.Collections;
using System.Linq;
using NUnit.Framework;
using SniperGame.Core;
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
    /// Step (q): challenges are data on the level (dossier wording, checked at the end, remembered in
    /// the save), and people can wear the dossiers' extras (hard hat, backpack, vest, glasses).
    /// </summary>
    public class GroundworkTests : InputTestFixture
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
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Object.DestroyImmediate(root);
            base.TearDown();
        }

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        [Test]
        public void Challenges_DescribeThemselves()
        {
            Assert.AreEqual("Headshot on Kessler", new Challenge { kind = ChallengeKind.Headshot }.Describe("Instructor Kessler"));
            Assert.AreEqual("Kill shot over 400 m", new Challenge { kind = ChallengeKind.KillOver, value = 400f }.Describe(""));
            Assert.AreEqual("Tag the target before shooting", new Challenge { kind = ChallengeKind.TagTargetFirst }.Describe(""));
            StringAssert.Contains("no misses", new Challenge { kind = ChallengeKind.TrainingNoMisses }.MetNote(""));
        }

        [UnityTest]
        public IEnumerator Level1_ListsItsTwoChallenges_InTheDossier()
        {
            yield return Load(SceneFlow.Level1);
            var level = MissionManager.Current.Level;
            Assert.AreEqual(2, level.challengeRules.Length);
            var texts = string.Join("\n", Object.FindFirstObjectByType<DossierScreen>().GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("Optional: Hit all phase 1 dummies without a miss · Headshot on Kessler", texts);
        }

        [UnityTest]
        public IEnumerator TaggingTheTargetFirst_AndALongShot_AreBothMet()
        {
            yield return Load("NpcTest");
            var mission = MissionManager.Current;
            var level = mission.Level;
            var original = level.challengeRules; // the level asset is shared: put it back afterwards
            try
            {
                level.challengeRules = new[]
                {
                    new Challenge { kind = ChallengeKind.TagTargetFirst },
                    new Challenge { kind = ChallengeKind.KillOver, value = 50f },
                    new Challenge { kind = ChallengeKind.KillOver, value = 5000f } // impossible: stays unmet
                };
                Object.FindFirstObjectByType<DossierScreen>().Begin();
                yield return null;

                var kessler = NpcBrain.All.First(n => n.IsTarget);
                kessler.GetComponent<Taggable>().Tag();
                kessler.enabled = false; // stand still so the test's aim is exact
                var agent = kessler.GetComponent<NavMeshAgent>();
                agent.isStopped = true;
                agent.velocity = Vector3.zero;

                Press(gamepad.leftTrigger);
                yield return new WaitForSeconds(0.4f);
                Object.FindFirstObjectByType<AimController>().LookAt(kessler.transform.Find("Body").position);
                yield return null;
                yield return null;
                Press(gamepad.rightTrigger);
                yield return null;
                Release(gamepad.rightTrigger);
                yield return WaitFor(() => mission.Phase == MissionPhase.Complete, 8f);
                Release(gamepad.leftTrigger);

                Assert.AreEqual(MissionPhase.Complete, mission.Phase);
                var notes = string.Join(" ", mission.LastPage.notes);
                StringAssert.Contains("tagged the target", notes);
                StringAssert.Contains("over 50 m", notes);
                StringAssert.DoesNotContain("5000", notes);
                CollectionAssert.AreEquivalent(new[] { "NpcTest#0", "NpcTest#1" }, SaveStore.Data.challengesMet, "Remembered in the save");
            }
            finally
            {
                level.challengeRules = original;
            }
        }

        [UnityTest]
        public IEnumerator People_CanWearTheDossiersExtras()
        {
            yield return Load("NpcTest");
            var person = NpcBrain.All.First(n => !n.IsTarget);
            var look = person.GetComponent<NpcAppearance>();
            look.Apply(new Outfit
            {
                jacket = Color.white, trousers = Color.black,
                hat = HatStyle.HardHat, hatColor = new Color(1f, 0.5f, 0f),
                backpack = true, backpackColor = Color.grey, vest = true, vestColor = Color.yellow, glasses = true
            });
            Assert.IsTrue(person.transform.Find("Hard Hat").gameObject.activeSelf);
            Assert.IsFalse(person.transform.Find("Cap").gameObject.activeSelf, "A hard hat instead of the cap");
            Assert.IsTrue(person.transform.Find("Backpack").gameObject.activeSelf);
            Assert.IsTrue(person.transform.Find("High-vis Vest").gameObject.activeSelf);
            Assert.IsTrue(person.transform.Find("Glasses").gameObject.activeSelf);
            Assert.IsNull(person.transform.Find("Hard Hat").GetComponentInChildren<Collider>(), "Extras never change what a bullet hits");

            // A target profile's extras go on too
            var profile = ScriptableObject.CreateInstance<TargetProfile>();
            profile.wearsHat = false;
            profile.backpack = true;
            profile.glasses = true;
            var other = NpcBrain.All.First(n => !n.IsTarget && n != person);
            other.gameObject.AddComponent<TargetData>().Assign(profile, null, null);
            Assert.IsTrue(other.transform.Find("Backpack").gameObject.activeSelf);
            Assert.IsTrue(other.transform.Find("Glasses").gameObject.activeSelf);
            Assert.IsFalse(other.transform.Find("Cap").gameObject.activeSelf);
        }
    }
}
