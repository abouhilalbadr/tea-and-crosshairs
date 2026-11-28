using System.Collections;
using System.Collections.Generic;
using SniperGame.Mission;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// What a person notices:
    ///  - Hearing: gunshots arrive at the speed of sound (343 m/s), so someone 300 m away
    ///    reacts about 0.9 s after the shot, often after the bullet has landed.
    ///  - Near misses: a bullet landing within a few metres startles them.
    ///  - Sight: a cone in front of them (40 m). Seeing a body, or seeing someone get hit,
    ///    makes them a witness and raises the alert.
    /// </summary>
    [RequireComponent(typeof(NpcBrain))]
    public class NpcPerception : MonoBehaviour
    {
        [SerializeField] float sightRange = 40f;
        [Tooltip("Half the width of the view cone, in degrees (60 = a 120° cone).")]
        [SerializeField] float sightHalfAngle = 60f;
        [SerializeField] float eyeHeight = 1.6f;
        [Tooltip("Seconds between looks around for bodies.")]
        [SerializeField] float scanInterval = 0.3f;
        [Tooltip("A bullet landing this close (m) startles them.")]
        [SerializeField] float startleRadius = 3f;

        NpcBrain brain;
        float nextScan;
        readonly HashSet<NpcBrain> bodiesNoticed = new HashSet<NpcBrain>();

        void Awake() => brain = GetComponent<NpcBrain>();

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

        void Update()
        {
            if (Time.time < nextScan) return;
            nextScan = Time.time + scanInterval;
            ScanNow();
        }

        /// <summary>Look around for bodies right now (normally done every scan interval).</summary>
        public void ScanNow()
        {
            if (!brain.IsActiveInTown) return;
            foreach (var other in NpcBrain.All)
            {
                if (other == brain || !other.IsDown || bodiesNoticed.Contains(other)) continue;
                if (!CanSee(other.BodyCentre)) continue;

                bodiesNoticed.Add(other);
                AlertManager.Current?.ReportBodySeen(other, brain);
                brain.OnSawSomethingAwful(other.BodyCentre);
            }
        }

        void OnShotFired(Vector3 muzzle)
        {
            if (!brain.IsActiveInTown) return;
            if (AlertManager.Current != null && AlertManager.Current.GunshotScale < 0.25f) return; // lost in the thunder
            float delay = Vector3.Distance(muzzle, transform.position) / AlertManager.SpeedOfSound;
            StartCoroutine(HearLater(muzzle, delay));
        }

        IEnumerator HearLater(Vector3 muzzle, float delay)
        {
            float firedAt = Time.time;
            yield return new WaitForSeconds(delay);
            if (brain.IsActiveInTown && !AlertManager.WasForgiven(firedAt)) brain.OnHeardShot(muzzle);
        }

        void OnBulletLanded(ShotReport report)
        {
            if (!brain.IsActiveInTown || !report.HitSomething) return;

            if (report.HitPerson)
            {
                var victim = report.Hitbox.GetComponentInParent<NpcBrain>();
                if (victim == brain || victim == null) return; // being hit is handled by the brain itself
                if (CanSee(report.Point))
                {
                    AlertManager.Current?.AddWitness(brain);
                    brain.OnSawSomethingAwful(report.Point);
                }
            }
            else if (Vector3.Distance(brain.BodyCentre, report.Point) <= startleRadius)
            {
                brain.OnStartled(report.Point);
            }
        }

        /// <summary>Change how far and how wide this person sees (guards see further).</summary>
        public void SetSight(float range, float halfAngle)
        {
            sightRange = range;
            sightHalfAngle = halfAngle;
        }

        public float SightRange => sightRange;

        /// <summary>True if the point is within range, inside the view cone, and not behind a wall.</summary>
        public bool CanSee(Vector3 point) => CanSee(point, sightRange);

        /// <summary>As CanSee, with a different range (a guard can spot a scope's glint much further away than a body).</summary>
        public bool CanSee(Vector3 point, float range)
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 toPoint = point - eye;
            float distance = toPoint.magnitude;
            if (distance > range || distance < 0.01f) return false;

            Vector3 flat = Vector3.ProjectOnPlane(toPoint, Vector3.up);
            if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, flat) > sightHalfAngle) return false;

            // Stop the check just short of the point, so the body's own colliders don't count as a wall.
            // Windows don't block the view.
            return !Physics.Raycast(eye, toPoint / distance, distance - 0.5f, SniperGame.Combat.GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.89f, 0.63f, 0.31f, 0.6f);
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 left = Quaternion.Euler(0f, -sightHalfAngle, 0f) * transform.forward * sightRange;
            Vector3 right = Quaternion.Euler(0f, sightHalfAngle, 0f) * transform.forward * sightRange;
            Gizmos.DrawLine(eye, eye + left);
            Gizmos.DrawLine(eye, eye + right);
        }
    }
}
