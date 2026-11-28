using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.NPC;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SniperGame.Mission
{
    /// <summary>
    /// Checks the level's optional challenges when the contract ends: each one met gets a line on
    /// the journal page and is remembered in the save (the story card shows "1 of 2 challenges").
    /// Sits next to the MissionManager, which adds it automatically.
    /// </summary>
    public class ChallengeTracker : MonoBehaviour
    {
        MissionManager mission;
        bool targetWasTagged;
        bool glassBroken;
        bool lastShotInApplause;
        bool lastShotUnderThunder;
        bool targetWasMoving;
        bool guardHit;
        bool decoyHit;
        float firstTargetDownAt = -1f; // two-target contracts: when the first one dropped
        float lastTargetDownAt = -1f;

        void Awake() => mission = GetComponent<MissionManager>();

        void OnEnable()
        {
            if (mission != null) mission.Finishing += Check;
            Health.AnyDied += OnSomeoneDied;
            Health.AnyWounded += OnSomeoneWounded;
            GlassPane.AnyBroken += OnGlassBroken;
            SniperGame.Weapons.RifleController.AnyShotFired += OnShotFired;
        }

        void OnDisable()
        {
            if (mission != null) mission.Finishing -= Check;
            Health.AnyDied -= OnSomeoneDied;
            Health.AnyWounded -= OnSomeoneWounded;
            GlassPane.AnyBroken -= OnGlassBroken;
            SniperGame.Weapons.RifleController.AnyShotFired -= OnShotFired;
        }

        void OnGlassBroken(GlassPane _) => glassBroken = true;

        // The kill shot is the last one fired: remember whether the room was applauding at the time
        void OnShotFired(Vector3 _)
        {
            lastShotInApplause = ToastEvent.Current != null && ToastEvent.Current.IsApplause;
            lastShotUnderThunder = Thunderstorm.Current != null && Thunderstorm.Current.IsCovering;
        }

        void OnSomeoneDied(Health health, DamageInfo info)
        {
            OnSomeoneWounded(health, info);
            if (!health.TryGetComponent(out NpcBrain npc) || !npc.IsTarget) return;
            if (firstTargetDownAt < 0f) firstTargetDownAt = Time.time;
            lastTargetDownAt = Time.time;
            // Remember whether the target was tagged, and whether his car was moving, at the moment he went down
            targetWasTagged = health.TryGetComponent(out Taggable taggable) && taggable.IsTagged;
            var car = health.GetComponentInParent<SniperGame.Vehicles.Vehicle>();
            targetWasMoving = car != null && car.Convoy != null && car.Convoy.Speed > 0.5f;
        }

        void OnSomeoneWounded(Health health, DamageInfo info)
        {
            if (health.TryGetComponent(out Guard guard)) guardHit = true;
            if (health.TryGetComponent(out Decoy decoy)) decoyHit = true;
        }

        void Check(JournalPage page)
        {
            var level = mission.Level;
            if (level == null || level.challengeRules == null) return;
            string scene = SceneManager.GetActiveScene().name;
            for (int i = 0; i < level.challengeRules.Length; i++)
            {
                var challenge = level.challengeRules[i];
                if (!IsMet(challenge, page)) continue;
                page.notes.Add(challenge.MetNote(page.targetName));
                string key = Key(scene, i);
                if (!SaveStore.Data.challengesMet.Contains(key)) SaveStore.Data.challengesMet.Add(key);
            }
            SaveStore.Save();
        }

        bool IsMet(Challenge challenge, JournalPage page)
        {
            switch (challenge.kind)
            {
                case ChallengeKind.TrainingNoMisses:
                    var training = GetComponent<PhaseDirector>();
                    return training != null && training.FirstPhaseWithoutMiss;
                case ChallengeKind.Headshot:
                    return page.targetDown && page.headshot;
                case ChallengeKind.ZeroWitnesses:
                    return page.targetDown && (AlertManager.Current == null || AlertManager.Current.WitnessCount == 0);
                case ChallengeKind.TagTargetFirst:
                    return page.targetDown && targetWasTagged;
                case ChallengeKind.GuardsNeverAlerted:
                    return page.targetDown && !Guard.AnyAlerted;
                case ChallengeKind.ShotDuringApplause:
                    return page.targetDown && lastShotInApplause;
                case ChallengeKind.NoGlassBroken:
                    return page.targetDown && !glassBroken;
                case ChallengeKind.HitWhileMoving:
                    return page.targetDown && targetWasMoving;
                case ChallengeKind.BodyguardsUntouched:
                    return page.targetDown && !guardHit;
                case ChallengeKind.ShotUnderThunder:
                    return page.targetDown && lastShotUnderThunder;
                case ChallengeKind.OneBullet:
                    return page.targetDown && page.shotsFired == 1;
                case ChallengeKind.BothWithin:
                    return page.targetDown && firstTargetDownAt >= 0f && lastTargetDownAt - firstTargetDownAt <= challenge.value;
                case ChallengeKind.DecoyUntouched:
                    return page.targetDown && !decoyHit;
                default: // KillOver
                    return page.targetDown && page.shotDistance >= challenge.value;
            }
        }

        /// <summary>How the save remembers a met challenge: "L01_RooftopTraining#1".</summary>
        public static string Key(string scene, int index) => $"{scene}#{index}";

        /// <summary>How many of a level's challenges have ever been met.</summary>
        public static int MetCount(string scene, int total)
        {
            int count = 0;
            for (int i = 0; i < total; i++)
                if (SaveStore.Data.challengesMet.Contains(Key(scene, i))) count++;
            return count;
        }
    }
}
