using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Turns what happened into journal stamps and friendly wording. Pure functions with no
    /// Unity objects involved, so the rules are easy to read and to test.
    /// </summary>
    public static class StampRules
    {
        public static List<Stamp> Evaluate(ContractFacts facts, float longShotDistance)
        {
            var stamps = new List<Stamp>();
            if (facts.TargetDown)
            {
                if (facts.KillingShotNumber == 1) stamps.Add(Stamp.OneShot);
                if (facts.Headshot) stamps.Add(Stamp.Clean);
                if (facts.ShotDistance >= longShotDistance) stamps.Add(Stamp.LongShot);
                if (facts.Witnesses == 0 && facts.PeakAlert == AlertState.Calm) stamps.Add(Stamp.Unseen);
                if (facts.TargetWasStill) stamps.Add(Stamp.Patient);
            }
            if (facts.CiviliansHit > 0) stamps.Add(Stamp.Messy);
            return stamps;
        }

        public static string Title(Stamp stamp) => stamp switch
        {
            Stamp.OneShot => "One shot",
            Stamp.Clean => "Clean",
            Stamp.LongShot => "Long shot",
            Stamp.Unseen => "Unseen",
            Stamp.Patient => "Patient",
            _ => "Messy"
        };

        /// <summary>How calm the town stayed, in words.</summary>
        public static string Calmness(AlertState peak) => peak switch
        {
            AlertState.Calm => "The town never noticed a thing.",
            AlertState.Suspicious => "A few heads turned, then the town settled.",
            AlertState.Alarmed => "People ran for the doorways.",
            _ => "The whole street was in uproar."
        };

        /// <summary>"2 min 10 s" style, rounded to whole seconds.</summary>
        public static string Duration(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            int minutes = total / 60;
            int rest = total % 60;
            return minutes > 0 ? $"{minutes} min {rest} s" : $"{rest} s";
        }
    }
}
