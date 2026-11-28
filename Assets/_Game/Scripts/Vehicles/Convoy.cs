using System;
using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// Drives one or more cars along a VehiclePath, one behind the other at a fixed gap (a lone car is a
    /// convoy of one). The lead car sets the pace: it slows for bends, stops at each VehicleStop for its
    /// time and waits until everyone who got out is back in. A forced stop (shot tyres) halts everyone.
    /// DriveAway sends the convoy off fast until it's out of sight; ComeBack puts it back at the start.
    /// Runs before the bullets each frame, so a shot sees the cars where they are drawn.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class Convoy : MonoBehaviour
    {
        [SerializeField] VehiclePath path;
        [Tooltip("Lead car first.")]
        [SerializeField] Vehicle[] vehicles = new Vehicle[0];
        [SerializeField] VehicleStop[] stops = new VehicleStop[0];
        [Tooltip("Metres between one car and the next.")]
        [SerializeField] float gap = 12f;
        [Tooltip("Where along the road the lead car starts (m).")]
        [SerializeField] float startDistance;

        [Header("Speed (m/s)")]
        [SerializeField] float cruiseSpeed = 11f;
        [SerializeField] float bendSpeed = 5f;
        [Tooltip("A bend this sharp (degrees per metre) or sharper is taken at Bend Speed.")]
        [SerializeField] float sharpTurn = 4f;
        [Tooltip("How far ahead the driver looks for bends (m).")]
        [SerializeField] float lookAhead = 25f;
        [SerializeField] float acceleration = 2.5f;
        [SerializeField] float braking = 4f;

        [Header("Waiting")]
        [Tooltip("The longest it waits for someone to get back in (s).")]
        [SerializeField] float passengerWaitLimit = 25f;
        [Tooltip("Driving away: this fast, and out of sight after this far (m).")]
        [SerializeField] float awaySpeed = 18f;
        [SerializeField] float awayDistance = 350f;

        readonly List<IPassenger> passengers = new List<IPassenger>();
        float[] stopDistances = new float[0];
        int nextStop = -1;
        float waited;
        float awayDriven;
        float clearOfStop; // metres still to drive after leaving a stop before looking for the next one

        public VehiclePath Path => path;
        public IReadOnlyList<Vehicle> Vehicles => vehicles;
        public float Gap => gap;

        /// <summary>How far along the road the lead car is (m, wrapped round on a loop).</summary>
        public float Distance { get; private set; }
        public float Speed { get; private set; }

        /// <summary>Seconds left of the current stop (0 when driving).</summary>
        public float HaltTimeLeft { get; private set; }

        /// <summary>The stop it's halted at ("the checkpoint"), "forced" after shot tyres, or empty while driving.</summary>
        public string HaltedAt { get; private set; } = "";

        public bool IsForcedStop => HaltedAt == "forced";
        public bool IsDrivingAway { get; private set; }
        public bool IsGone { get; private set; }

        /// <summary>Raised when the convoy comes to a halt at a stop (or a forced stop).</summary>
        public event Action<string> Halted;

        /// <summary>Something that may be outside the car and must be back in before the convoy leaves.</summary>
        public interface IPassenger { bool IsAboard { get; } }

        void Awake()
        {
            foreach (var v in vehicles) if (v != null) v.Convoy = this;
        }

        void Start()
        {
            if (path == null) return;
            path.Build();
            stopDistances = new float[stops.Length];
            for (int i = 0; i < stops.Length; i++) stopDistances[i] = path.NearestDistance(stops[i].transform.position);
            Distance = path.Wrap(startDistance);
            nextStop = NextStopAfter(Distance);
            Speed = SpeedLimitAt(Distance); // already on its way when the level starts
            PlaceCars();
        }

        public void Register(IPassenger passenger)
        {
            if (!passengers.Contains(passenger)) passengers.Add(passenger);
        }

        bool AllAboard()
        {
            foreach (var p in passengers) if (!p.IsAboard) return false;
            return true;
        }

        /// <summary>Stop where it is (shot tyres), for this many seconds.</summary>
        public void ForceStop(float seconds)
        {
            if (IsDrivingAway || IsGone) return;
            HaltedAt = "forced";
            HaltTimeLeft = Mathf.Max(HaltTimeLeft, seconds);
            Halted?.Invoke(HaltedAt);
        }

        /// <summary>Off it goes, fast, ignoring stops, until it's out of sight.</summary>
        public void DriveAway()
        {
            if (IsDrivingAway || IsGone) return;
            IsDrivingAway = true;
            HaltedAt = "";
            HaltTimeLeft = 0f;
            awayDriven = 0f;
        }

        /// <summary>Back at the start of the road, visible, driving its normal route.</summary>
        public void ComeBack()
        {
            IsDrivingAway = false;
            IsGone = false;
            HaltedAt = "";
            HaltTimeLeft = 0f;
            Speed = 0f;
            clearOfStop = 0f;
            Distance = path.Wrap(startDistance);
            nextStop = NextStopAfter(Distance);
            foreach (var v in vehicles) v.SetVisible(true);
            PlaceCars();
        }

        /// <summary>Put the lead car at d along the road, driving (tests and dev tools skip ahead with this).</summary>
        public void JumpTo(float d)
        {
            HaltedAt = "";
            HaltTimeLeft = 0f;
            clearOfStop = 0f;
            Distance = path.Wrap(d);
            Speed = SpeedLimitAt(Distance);
            nextStop = NextStopAfter(Distance);
            PlaceCars();
        }

        /// <summary>Everyone who rides in this convoy and may get out.</summary>
        public IReadOnlyList<IPassenger> Passengers => passengers;

        /// <summary>The speed the driver allows himself at d: slower when a bend is coming.</summary>
        public float SpeedLimitAt(float d)
        {
            float sharpest = 0f;
            for (float a = 0f; a <= lookAhead; a += 2f) sharpest = Mathf.Max(sharpest, path.TurnRateAt(d + a));
            return Mathf.Lerp(cruiseSpeed, bendSpeed, Mathf.Clamp01(sharpest / sharpTurn));
        }

        void Update()
        {
            if (path == null || IsGone) return;
            float dt = Time.deltaTime;

            if (IsDrivingAway) DriveAwayStep(dt);
            else if (HaltedAt.Length > 0) HaltStep(dt);
            else DriveStep(dt);

            PlaceCars();
        }

        void DriveStep(float dt)
        {
            float target = SpeedLimitAt(Distance);

            // Brake in time for the next stop
            if (nextStop >= 0)
            {
                float toStop = Ahead(stopDistances[nextStop]);
                float stoppingDistance = Speed * Speed / (2f * braking);
                if (toStop <= stoppingDistance + 0.5f) target = 0f;
                if (toStop < 0.6f || (target == 0f && Speed < 0.3f && toStop < 3f))
                {
                    Speed = 0f;
                    HaltedAt = stops[nextStop].Label;
                    HaltTimeLeft = stops[nextStop].Seconds;
                    waited = 0f;
                    Halted?.Invoke(HaltedAt);
                    return;
                }
            }
            Move(target, dt);
        }

        void HaltStep(float dt)
        {
            if (Speed > 0f)
            {
                // A forced stop: brake hard where we are
                Speed = Mathf.MoveTowards(Speed, 0f, braking * 1.5f * dt);
                Distance = path.Wrap(Distance + Speed * dt);
                return;
            }
            HaltTimeLeft = Mathf.Max(0f, HaltTimeLeft - dt);
            if (HaltTimeLeft > 0f) return;

            // Time's up: go once everyone is back in (or after waiting long enough)
            waited += dt;
            if (!AllAboard() && waited < passengerWaitLimit) return;
            HaltedAt = "";
            nextStop = -1;
            clearOfStop = 5f; // pull away before looking for the next stop (we may have halted just short of this one)
        }

        void DriveAwayStep(float dt)
        {
            Speed = Mathf.MoveTowards(Speed, awaySpeed, acceleration * 1.5f * dt);
            float step = Speed * dt;
            Distance = path.Wrap(Distance + step);
            awayDriven += step;
            if (awayDriven < awayDistance) return;
            IsGone = true;
            foreach (var v in vehicles) v.SetVisible(false);
        }

        void Move(float target, float dt)
        {
            float rate = target < Speed ? braking : acceleration;
            Speed = Mathf.MoveTowards(Speed, target, rate * dt);
            float step = Speed * dt;
            Distance = path.Wrap(Distance + step);
            if (clearOfStop > 0f)
            {
                clearOfStop -= step;
                if (clearOfStop <= 0f) nextStop = NextStopAfter(Distance);
            }
        }

        /// <summary>Metres from the lead car forward to d along the road.</summary>
        float Ahead(float d)
        {
            float a = d - Distance;
            if (path.Loop) a = (a % path.Length + path.Length) % path.Length;
            return a;
        }

        int NextStopAfter(float d)
        {
            int best = -1;
            float bestAhead = float.MaxValue;
            for (int i = 0; i < stopDistances.Length; i++)
            {
                float a = stopDistances[i] - d;
                if (path.Loop) a = (a % path.Length + path.Length) % path.Length;
                else if (a < 0f) continue;
                if (a < bestAhead) { bestAhead = a; best = i; }
            }
            return best;
        }

        void PlaceCars()
        {
            for (int i = 0; i < vehicles.Length; i++)
            {
                if (vehicles[i] == null) continue;
                float d = Distance - i * gap;
                Vector3 forward = path.ForwardAt(d);
                vehicles[i].transform.SetPositionAndRotation(path.PositionAt(d), Quaternion.LookRotation(forward));
            }
            Physics.SyncTransforms(); // so a bullet fired this frame sees the cars (and their passengers) where they are
        }
    }
}
