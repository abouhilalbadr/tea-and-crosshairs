using System;
using System.Collections.Generic;

namespace SniperGame.Mission
{
    /// <summary>The journal stamps. No points or grades: just little notes about how it went.</summary>
    public enum Stamp
    {
        OneShot,   // the first bullet was the one that counted
        Clean,     // a headshot on the target
        LongShot,  // over the level's long-shot distance
        Unseen,    // no witnesses and the alert never went past Calm
        Patient,   // waited for one of the target's still moments
        Messy      // a civilian was hit (nothing is taken away)
    }

    /// <summary>The facts gathered during a contract, from which the stamps are worked out.</summary>
    public struct ContractFacts
    {
        public bool TargetDown;
        public int ShotsFired;
        /// <summary>Which shot (1 = first) brought the target down.</summary>
        public int KillingShotNumber;
        public bool Headshot;
        public float ShotDistance;
        public int Witnesses;
        public AlertState PeakAlert;
        public bool TargetWasStill;
        public int CiviliansHit;
        public float SecondsWatched;
    }

    /// <summary>One filled-in journal page. Saved to the journal file, shown at the end of a contract.</summary>
    [Serializable]
    public class JournalPage
    {
        public string date;
        public string levelTitle;
        public string location;
        public string timeOfDay;
        public string targetName;
        /// <summary>Calm, Normal or Focus.</summary>
        public string difficulty;
        public bool targetDown;
        public float shotDistance;
        public bool headshot;
        public int shotsFired;
        public float secondsWatched;
        public string calmness;
        public List<Stamp> stamps = new List<Stamp>();
        /// <summary>Extra lines, such as challenges met ("Challenge: headshot on Kessler").</summary>
        public List<string> notes = new List<string>();
    }
}
