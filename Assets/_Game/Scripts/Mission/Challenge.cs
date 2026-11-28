using System;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>The kinds of optional challenge a level can have (two per story level).</summary>
    public enum ChallengeKind
    {
        TrainingNoMisses, // Level 1: every still dummy, no misses
        Headshot,         // the kill shot was a headshot
        ZeroWitnesses,    // nobody saw a body or watched anyone get hit
        TagTargetFirst,   // the target was tagged with the binoculars before the kill
        KillOver,         // the kill shot was at least Value metres
        GuardsNeverAlerted, // no guard noticed a body, a hit, a near miss or your scope's glint
        ShotDuringApplause, // the kill shot was fired while the room applauded the toast
        NoGlassBroken,      // not a single window broken
        HitWhileMoving,     // the target was hit in a moving car
        BodyguardsUntouched, // no guard or bodyguard was hit
        ShotUnderThunder,   // the kill shot was covered by the thunder
        OneBullet,          // only one bullet fired all contract
        BothWithin,         // two targets down within Value seconds of each other
        DecoyUntouched      // the body double was never hit
    }

    /// <summary>
    /// One optional challenge, as data on the LevelDefinition: what it is (and a distance for
    /// KillOver). Its wording for the dossier and the journal comes from here too.
    /// </summary>
    [Serializable]
    public class Challenge
    {
        public ChallengeKind kind = ChallengeKind.Headshot;
        [Tooltip("Kill over: the distance in metres. Both within: the seconds.")]
        public float value;

        /// <summary>The dossier line: "Headshot on Kessler".</summary>
        public string Describe(string targetName) => kind switch
        {
            ChallengeKind.TrainingNoMisses => "Hit all phase 1 dummies without a miss",
            ChallengeKind.Headshot => $"Headshot on {ShortName(targetName)}",
            ChallengeKind.ZeroWitnesses => "Zero witnesses",
            ChallengeKind.TagTargetFirst => "Tag the target before shooting",
            ChallengeKind.GuardsNeverAlerted => "Guards never alerted",
            ChallengeKind.ShotDuringApplause => "Shoot during the applause",
            ChallengeKind.NoGlassBroken => "No glass broken",
            ChallengeKind.HitWhileMoving => "Hit while the convoy is moving",
            ChallengeKind.BodyguardsUntouched => "Bodyguards untouched",
            ChallengeKind.ShotUnderThunder => "Shoot under thunder cover",
            ChallengeKind.OneBullet => "Use only one bullet",
            ChallengeKind.BothWithin => $"Both targets within {Mathf.RoundToInt(value)} s",
            ChallengeKind.DecoyUntouched => "Leave the decoy untouched",
            _ => $"Kill shot over {Mathf.RoundToInt(value)} m"
        };

        /// <summary>The journal line when it's met: "Challenge met: headshot on Kessler."</summary>
        public string MetNote(string targetName) => kind switch
        {
            ChallengeKind.TrainingNoMisses => "Challenge met: every still dummy, no misses.",
            ChallengeKind.Headshot => $"Challenge met: headshot on {ShortName(targetName)}.",
            ChallengeKind.ZeroWitnesses => "Challenge met: zero witnesses.",
            ChallengeKind.TagTargetFirst => "Challenge met: tagged the target before the shot.",
            ChallengeKind.GuardsNeverAlerted => "Challenge met: the guards never noticed a thing.",
            ChallengeKind.ShotDuringApplause => "Challenge met: the shot was lost in the applause.",
            ChallengeKind.NoGlassBroken => "Challenge met: not a single window broken.",
            ChallengeKind.HitWhileMoving => "Challenge met: you hit him on the move.",
            ChallengeKind.BodyguardsUntouched => "Challenge met: the bodyguards were never touched.",
            ChallengeKind.ShotUnderThunder => "Challenge met: the shot was lost in the thunder.",
            ChallengeKind.OneBullet => "Challenge met: one bullet, that was all it took.",
            ChallengeKind.BothWithin => $"Challenge met: both down within {Mathf.RoundToInt(value)} s.",
            ChallengeKind.DecoyUntouched => "Challenge met: the body double went home safe.",
            _ => $"Challenge met: a kill shot over {Mathf.RoundToInt(value)} m."
        };

        /// <summary>"Instructor Kessler" → "Kessler".</summary>
        static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "the target";
            int space = name.LastIndexOf(' ');
            return space >= 0 ? name.Substring(space + 1) : name;
        }
    }
}
