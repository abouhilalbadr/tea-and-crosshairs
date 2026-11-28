using System;
using SniperGame.Mission;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// One car: its seats, and its tyres. Two bullets in its tyres stop the whole convoy for a while and
    /// send the town's alert straight to Alarmed. Its windows are GlassPanes, so a shot through them
    /// slows and drifts like any window. Driven by a Convoy.
    /// </summary>
    public class Vehicle : MonoBehaviour
    {
        [Tooltip("Where people sit (their feet go here).")]
        [SerializeField] Transform[] seats = new Transform[0];
        [SerializeField] int tyreHitsToStop = 2;
        [Tooltip("How long a car with shot tyres holds the convoy up (s).")]
        [SerializeField] float forcedStopSeconds = 40f;
        [Tooltip("The alert jumps to at least this (Alarmed starts at 67).")]
        [SerializeField] float alarmLevel = 70f;

        Renderer[] renderers;
        Collider[] colliders;

        public Convoy Convoy { get; internal set; }
        public int TyreHits { get; private set; }
        public bool TyresShot => TyreHits >= tyreHitsToStop;

        /// <summary>Raised when a car's tyres are shot out.</summary>
        public static event Action<Vehicle> AnyTyresShot;

        public Transform Seat(int index) => seats[Mathf.Clamp(index, 0, seats.Length - 1)];

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        void OnEnable() => Projectile.Landed += OnLanded;
        void OnDisable() => Projectile.Landed -= OnLanded;

        void OnLanded(ShotReport report)
        {
            if (!report.HitSomething || report.Collider == null) return;
            if (report.Collider.TryGetComponent(out Tyre tyre) && tyre.Vehicle == this) HitTyre(report.Point);
        }

        /// <summary>A bullet in one of the tyres.</summary>
        public void HitTyre(Vector3 point)
        {
            TyreHits++;
            if (TyreHits != tyreHitsToStop) return;
            Convoy?.ForceStop(forcedStopSeconds);
            var alert = AlertManager.Current;
            if (alert != null && alert.Level < alarmLevel) alert.Raise(alarmLevel - alert.Level, point);
            AnyTyresShot?.Invoke(this);
        }

        /// <summary>Show or hide the car (out of sight after driving away). Its own parts only, not the people in it.</summary>
        public void SetVisible(bool visible)
        {
            foreach (var r in renderers) if (r != null) r.enabled = visible && !IsBrokenGlass(r);
            foreach (var c in colliders) if (c != null && !IsBrokenGlass(c)) c.enabled = visible;
        }

        // A window's own glass, or the model's glass that rides under it
        static bool IsBrokenGlass(Component part)
        {
            var pane = part.GetComponentInParent<SniperGame.Combat.GlassPane>();
            return pane != null && pane.IsBroken;
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyTyresShot = null;
    }
}
