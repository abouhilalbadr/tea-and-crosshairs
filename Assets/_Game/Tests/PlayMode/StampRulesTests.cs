using NUnit.Framework;
using SniperGame.Mission;
using SniperGame.UI;

namespace SniperGame.Tests
{
    /// <summary>Checks the journal stamp rules and the wording on the page.</summary>
    public class StampRulesTests
    {
        static ContractFacts PerfectShot => new ContractFacts
        {
            TargetDown = true,
            ShotsFired = 1,
            KillingShotNumber = 1,
            Headshot = true,
            ShotDistance = 263f,
            Witnesses = 0,
            PeakAlert = AlertState.Calm,
            TargetWasStill = true
        };

        [Test]
        public void PerfectShot_EarnsEveryGoodStamp()
        {
            var stamps = StampRules.Evaluate(PerfectShot, 250f);
            CollectionAssert.AreEquivalent(new[] { Stamp.OneShot, Stamp.Clean, Stamp.LongShot, Stamp.Unseen, Stamp.Patient }, stamps);
        }

        [Test]
        public void SecondShotKill_IsNotOneShot()
        {
            var facts = PerfectShot;
            facts.ShotsFired = 2;
            facts.KillingShotNumber = 2;
            CollectionAssert.DoesNotContain(StampRules.Evaluate(facts, 250f), Stamp.OneShot);
        }

        [Test]
        public void BodyShot_IsNotClean_AndShortShot_IsNotLong()
        {
            var facts = PerfectShot;
            facts.Headshot = false;
            facts.ShotDistance = 180f;
            var stamps = StampRules.Evaluate(facts, 250f);
            CollectionAssert.DoesNotContain(stamps, Stamp.Clean);
            CollectionAssert.DoesNotContain(stamps, Stamp.LongShot);
        }

        [Test]
        public void Witnesses_OrASuspiciousTown_LoseUnseen()
        {
            var seen = PerfectShot;
            seen.Witnesses = 1;
            CollectionAssert.DoesNotContain(StampRules.Evaluate(seen, 250f), Stamp.Unseen);

            var noisy = PerfectShot;
            noisy.PeakAlert = AlertState.Suspicious;
            CollectionAssert.DoesNotContain(StampRules.Evaluate(noisy, 250f), Stamp.Unseen);
        }

        [Test]
        public void HittingACivilian_AddsMessy_ButTakesNothingAway()
        {
            var facts = PerfectShot;
            facts.CiviliansHit = 1;
            var stamps = StampRules.Evaluate(facts, 250f);
            CollectionAssert.Contains(stamps, Stamp.Messy);
            CollectionAssert.Contains(stamps, Stamp.Clean);
        }

        [Test]
        public void TargetGotAway_GetsNoStamps_ExceptMessy()
        {
            var facts = new ContractFacts { TargetDown = false, CiviliansHit = 1 };
            CollectionAssert.AreEqual(new[] { Stamp.Messy }, StampRules.Evaluate(facts, 250f));
        }

        [Test]
        public void JournalWording_IsFriendly()
        {
            var page = new JournalPage
            {
                targetName = "Instructor Kessler",
                targetDown = true,
                shotDistance = 262.6f,
                headshot = true,
                shotsFired = 1,
                secondsWatched = 130f,
                calmness = StampRules.Calmness(AlertState.Calm)
            };
            string text = JournalScreen.Describe(page);
            StringAssert.Contains("Instructor Kessler, 263 m, a headshot. 1 shot fired.", text);
            StringAssert.Contains("Watched for 2 min 10 s.", text);
            StringAssert.Contains("never noticed", text);
            StringAssert.Contains("No stamps today", text);
        }
    }
}
