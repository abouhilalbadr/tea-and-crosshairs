using System;
using SniperGame.Combat;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Quietly notes what happens during a contract (shots fired, who was hit, how far, whether the
    /// target was standing still, how calm the town stayed) and fills in the journal page at the end.
    /// </summary>
    public class JournalRecorder : MonoBehaviour
    {
        bool recording;
        float startTime;
        int kills; // targets down so far (two-target contracts)
        ContractFacts facts;

        public ContractFacts Facts => facts;

        void OnEnable()
        {
            RifleController.AnyShotFired += OnShotFired;
            Projectile.Landed += OnBulletLanded;
        }

        void OnDisable()
        {
            RifleController.AnyShotFired -= OnShotFired;
            Projectile.Landed -= OnBulletLanded;
        }

        public void Begin()
        {
            facts = default;
            kills = 0;
            startTime = Time.time;
            recording = true;
        }

        void OnShotFired(Vector3 _)
        {
            if (recording) facts.ShotsFired++;
        }

        /// <summary>The last shot doesn't count after all (a comic moment spoiled it and gave the round back).</summary>
        public void ForgetLastShot()
        {
            if (recording && facts.ShotsFired > 0) facts.ShotsFired--;
        }

        void OnBulletLanded(ShotReport report)
        {
            if (!recording || !report.HitPerson) return;
            var person = report.Hitbox.GetComponentInParent<NpcBrain>();
            if (person == null) return; // a training dummy

            if (!person.IsTarget)
            {
                facts.CiviliansHit++;
                return;
            }

            if (report.Outcome == DamageOutcome.Killed && !facts.TargetDown)
            {
                // With two targets, every kill must qualify: all headshots, all still, the shortest distance counts
                bool first = kills == 0;
                kills++;
                facts.Headshot = (first || facts.Headshot) && report.Hitbox.Region == HitboxRegion.Head;
                facts.ShotDistance = first ? report.Distance : Mathf.Min(facts.ShotDistance, report.Distance);
                facts.TargetWasStill = (first || facts.TargetWasStill) && person.DownedDuringStillMoment;
                if (!MissionManager.AllTargetsDown) return;

                facts.TargetDown = true;
                // The bolt cycle is longer than any flight, so this is the shot that landed. Counting one bullet
                // per target, "1" means no bullet was wasted (the One shot stamp)
                facts.KillingShotNumber = facts.ShotsFired - (kills - 1);
                facts.SecondsWatched = Time.time - startTime;
            }
        }

        /// <summary>Stops recording and writes the page.</summary>
        public JournalPage Finish(LevelDefinition level)
        {
            recording = false;
            var alert = AlertManager.Current;
            facts.Witnesses = alert != null ? alert.WitnessCount : 0;
            facts.PeakAlert = alert != null ? alert.PeakState : AlertState.Calm;
            if (!facts.TargetDown) facts.SecondsWatched = Time.time - startTime;

            return new JournalPage
            {
                date = DateTime.Now.ToString("ddd d MMM yyyy, HH:mm"),
                levelTitle = level != null ? level.title : "Practice",
                location = level != null ? level.location : "",
                timeOfDay = level != null ? level.timeOfDay : "",
                targetName = level != null && level.target != null ? level.TargetNames : "The target",
                targetDown = facts.TargetDown,
                shotDistance = facts.ShotDistance,
                headshot = facts.Headshot,
                shotsFired = facts.ShotsFired,
                secondsWatched = facts.SecondsWatched,
                calmness = StampRules.Calmness(facts.PeakAlert),
                stamps = StampRules.Evaluate(facts, level != null ? level.longShotDistance : 250f)
            };
        }
    }
}
