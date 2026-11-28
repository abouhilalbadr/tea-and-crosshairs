using System;
using System.Collections;
using System.Collections.Generic;
using SniperGame.Combat;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    public enum AlertState
    {
        Calm,        // 0–33: normal routines
        Suspicious,  // 34–66: people stop and look; the target hurries and skips his next still moment
        Alarmed,     // 67–99: civilians flee, the target takes cover
        Full         // 100: the target runs for his exit
    }

    /// <summary>
    /// The town's shared alert meter (0–100). Gunshots, near misses, bodies being seen and people
    /// being hit push it up; it drains slowly while things are quiet. Nothing ever fails:
    /// if the target escapes, the town calms down after about a minute and his routine starts again.
    /// One per scene; leave it out (or disable it) for practice phases without alert.
    /// </summary>
    public class AlertManager : MonoBehaviour
    {
        [Header("Alert added")]
        [SerializeField] float gunshotHeard = 20f;
        [SerializeField] float nearMiss = 25f;
        [Tooltip("A bullet landing this close (m) to someone counts as a near miss.")]
        [SerializeField] float nearMissRadius = 3f;
        [SerializeField] float bodySeen = 35f;
        [SerializeField] float civilianKilled = 40f;
        [SerializeField] float targetWounded = 30f;

        [Header("Calming down")]
        [Tooltip("Points lost per second while below Alarmed.")]
        [SerializeField] float decayPerSecond = 2f;
        [Tooltip("Alarmed doesn't drain, unless nothing has happened for this many seconds (so it never gets stuck).")]
        [SerializeField] float quietSecondsBeforeAlarmDrains = 20f;
        [Tooltip("After the target escapes, seconds until the town is calm and everyone returns.")]
        [SerializeField] float calmDownSeconds = 60f;

        public const float SpeedOfSound = 343f;

        readonly HashSet<NpcBrain> bodiesSeen = new HashSet<NpcBrain>();
        readonly HashSet<NpcBrain> witnesses = new HashSet<NpcBrain>();
        float quietTime;
        bool calmingDown;

        /// <summary>The alert manager of the open scene, or null.</summary>
        public static AlertManager Current { get; private set; }

        /// <summary>Raised when the state changes (NPC brains listen to this).</summary>
        public static event Action<AlertState> StateChanged;

        /// <summary>Raised when the town has fully calmed down after an escape: hidden people come back.</summary>
        public static event Action TownCalmed;

        /// <summary>Raised the moment the target reaches his exit.</summary>
        public static event Action TargetGotAway;

        /// <summary>True while the town is settling after the target's escape.</summary>
        public bool IsCalmingDown => calmingDown;

        /// <summary>Seconds left until the town is calm again after an escape (0 when not calming down).</summary>
        public float CalmDownRemaining { get; private set; }

        /// <summary>Seconds after the target's escape until the town is calm again (level settings can change it).</summary>
        public float CalmDownSeconds
        {
            get => calmDownSeconds;
            set => calmDownSeconds = Mathf.Max(0f, value);
        }

        public float Level { get; private set; }
        public AlertState State { get; private set; }

        /// <summary>How much of a gunshot people notice (1 = all of it; the toast's applause halves it).</summary>
        public float GunshotScale { get; set; } = 1f;

        /// <summary>The highest state reached this contract (for the Unseen stamp in step e).</summary>
        public AlertState PeakState { get; private set; }

        /// <summary>People who saw a body or watched someone get hit.</summary>
        public int WitnessCount => witnesses.Count;
        public int CiviliansKilled { get; private set; }

        /// <summary>Where the last loud thing happened (people look that way).</summary>
        public Vector3 LastNoisePosition { get; private set; }

        public static AlertState StateFor(float level) =>
            level >= 100f ? AlertState.Full :
            level >= 67f ? AlertState.Alarmed :
            level >= 34f ? AlertState.Suspicious :
            AlertState.Calm;

        void OnEnable()
        {
            Current = this;
            RifleController.AnyShotFired += OnShotFired;
            Projectile.Landed += OnBulletLanded;
            Health.AnyDied += OnSomeoneDied;
            Health.AnyWounded += OnSomeoneWounded;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            RifleController.AnyShotFired -= OnShotFired;
            Projectile.Landed -= OnBulletLanded;
            Health.AnyDied -= OnSomeoneDied;
            Health.AnyWounded -= OnSomeoneWounded;
        }

        void Update()
        {
            quietTime += Time.deltaTime;
            bool drains = State < AlertState.Alarmed || (State == AlertState.Alarmed && quietTime > quietSecondsBeforeAlarmDrains);
            if (drains && Level > 0f)
                SetLevel(Level - decayPerSecond * Time.deltaTime);
        }

        /// <summary>Push the meter up. Also used by tests and, later, scripted level events.</summary>
        public void Raise(float amount, Vector3 where)
        {
            if (calmingDown) return; // the escape already happened; the town is settling
            LastNoisePosition = where;
            quietTime = 0f;
            SetLevel(Level + amount);
        }

        public void ReportBodySeen(NpcBrain body, NpcBrain witness)
        {
            AddWitness(witness);
            if (bodiesSeen.Add(body))
                Raise(bodySeen, body.transform.position);
        }

        public void AddWitness(NpcBrain witness)
        {
            if (witness != null) witnesses.Add(witness);
        }

        /// <summary>The target reached his exit: everything settles, then the routine restarts.</summary>
        public void TargetEscaped()
        {
            TargetGotAway?.Invoke();
            if (!calmingDown) StartCoroutine(CalmDownRoutine());
        }

        IEnumerator CalmDownRoutine()
        {
            calmingDown = true;
            for (CalmDownRemaining = calmDownSeconds; CalmDownRemaining > 0f; CalmDownRemaining -= Time.deltaTime)
                yield return null;
            CalmDownRemaining = 0f;
            calmingDown = false;
            bodiesSeen.Clear();
            SetLevel(0f);
            TownCalmed?.Invoke();
        }

        void SetLevel(float value)
        {
            Level = Mathf.Clamp(value, 0f, 100f);
            AlertState next = StateFor(Level);
            if (next == State) return;
            State = next;
            if (State > PeakState) PeakState = State;
            StateChanged?.Invoke(State);
        }

        void OnShotFired(Vector3 muzzle)
        {
            // Nobody reacts until the sound reaches the nearest person
            float nearest = float.MaxValue;
            foreach (var npc in NpcBrain.All)
                if (npc.IsActiveInTown) nearest = Mathf.Min(nearest, Vector3.Distance(muzzle, npc.transform.position));
            if (nearest < float.MaxValue)
                StartCoroutine(RaiseLater(gunshotHeard * GunshotScale, muzzle, nearest / SpeedOfSound)); // covered by applause?
        }

        IEnumerator RaiseLater(float amount, Vector3 where, float delay)
        {
            float firedAt = Time.time;
            yield return new WaitForSeconds(delay);
            if (!WasForgiven(firedAt)) Raise(amount, where);
        }

        /// <summary>
        /// Nobody hears the shots fired up to now (their sound is still on its way): a comic moment that spoils a
        /// shot uses this, so the town carries on as if nothing happened.
        /// </summary>
        public static void ForgiveShotsSoFar() => forgivenUntil = Time.time;

        /// <summary>True when a shot fired at this time (Time.time) was forgiven before anyone heard it.</summary>
        public static bool WasForgiven(float firedAt) => firedAt <= forgivenUntil;

        static float forgivenUntil = -1f;

        void OnBulletLanded(ShotReport report)
        {
            if (report.HitPerson || !report.HitSomething) return; // hits are counted by who was hit
            foreach (var npc in NpcBrain.All)
            {
                if (npc.IsActiveInTown && Vector3.Distance(npc.BodyCentre, report.Point) <= nearMissRadius)
                {
                    Raise(nearMiss, report.Point);
                    return;
                }
            }
        }

        void OnSomeoneDied(Health health, DamageInfo info)
        {
            if (!health.TryGetComponent(out NpcBrain npc) || npc.IsTarget) return;
            CiviliansKilled++;
            Raise(civilianKilled, info.Point);
        }

        void OnSomeoneWounded(Health health, DamageInfo info)
        {
            if (health.TryGetComponent(out NpcBrain npc) && npc.IsTarget)
                Raise(targetWounded, info.Point);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            forgivenUntil = -1f;
            StateChanged = null;
            TownCalmed = null;
            TargetGotAway = null;
        }
    }
}
