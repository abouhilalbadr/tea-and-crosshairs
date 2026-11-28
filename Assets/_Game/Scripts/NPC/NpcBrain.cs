using System.Collections.Generic;
using SniperGame.Combat;
using SniperGame.Mission;
using UnityEngine;

namespace SniperGame.NPC
{
    public enum NpcState
    {
        Patrol,   // walking to the next waypoint
        Idle,     // waiting at a waypoint
        Looking,  // stopped, turned towards a noise
        Flee,     // civilian running to the nearest exit
        Cover,    // target waiting at his cover spot
        Escape,   // target running for his exit
        Hidden,   // gone through an exit until the town calms down
        Down,     // dropped
        Riding    // sitting in a car (the car decides where he goes)
    }

    /// <summary>
    /// Decides what a person does: walk their route and pause at idle points, turn towards
    /// gunshots, and react to the town's alert. Civilians flee when alarmed; the target
    /// (an NPC with TargetData) hurries when suspicious, takes cover when alarmed and runs for his exit
    /// at full alert. Everyone who left walks back in through the doorway they left by once the town calms down.
    /// People can also ride in cars (EnterVehicle / LeaveVehicle); while riding, the car decides.
    ///
    /// Passers-by are each a little different, so a street doesn't move like clockwork: they vary their pace,
    /// take a moment (each their own) to react to an alarm, a few freeze or duck first, they run at their own
    /// speed and some glance back. Standing somewhere, people look around, check the time, and a passer-by may
    /// stop for a word with someone already standing there. The target looks about and checks the time like
    /// anyone, but his route, his stops, his pace and his reactions are exactly as his dossier says.
    /// </summary>
    [RequireComponent(typeof(NpcMotor), typeof(Health))]
    public class NpcBrain : MonoBehaviour
    {
        [SerializeField] WaypointRoute route;
        [Tooltip("Random walking speed between these (m/s). The target uses his profile's speed.")]
        [SerializeField] Vector2 walkSpeedRange = new Vector2(1.2f, 1.5f);
        [SerializeField] float runSpeed = 3.5f;
        [Tooltip("How long they stare towards a gunshot before carrying on.")]
        [SerializeField] float lookSeconds = 3f;
        [Tooltip("Speed multiplier for the target while suspicious.")]
        [SerializeField] float hurryMultiplier = 1.4f;
        [Tooltip("Speed multiplier while wounded (a limp).")]
        [SerializeField] float woundedMultiplier = 0.55f;

        static readonly List<NpcBrain> all = new List<NpcBrain>();

        NpcMotor motor;
        Health health;
        TargetData target;
        Collider[] bodyColliders;
        Renderer[] renderers;
        Taggable taggable;

        int waypointIndex;
        float timer;
        float walkSpeed;
        bool skipNextStillMoment;
        Vector3 lookPoint;
        NpcState stateBeforeLooking;
        Transform appointment; // a scheduled place to be (the toast), instead of the route
        Transform homeParent;  // where he sits in the hierarchy when not in a car
        bool runAfterLooking;  // frozen by his partner's fall: runs for it when the look is over
        bool runningForGood;   // his partner dropped: he keeps running even if the town quietens

        // A passer-by's own ways (the target has none: he is exactly as predictable as his dossier)
        bool keepsToRoutine;   // an escort or a look-alike: walks his part exactly
        float runPace = 1f;    // his own running speed, a little under or over the usual
        float legPace = 1f;    // this stretch of the route, a touch quicker or slower
        bool freezes;          // one of the few who stand rooted for a good second before running
        bool ducks;            // flinches at trouble and runs with his head down
        bool fleeAfterLooking; // stopped and staring at the trouble: runs when the look is over
        float fleeSpeed;
        float lookBackAt = -1f, lookBackUntil; // a glance over the shoulder while running
        float flinchUntil;
        float pendingLookAt = -1f;             // about to turn towards a noise (a moment after hearing it)
        Vector3 pendingLookPoint;
        Vector3 leftAt;        // where he went out of sight; he walks back in from there
        bool hasLeft;
        float returnAt = -1f;  // when he steps back out once the town is calm

        // What he's looking at while he stands or strolls
        NpcBrain gazePerson;
        Vector3 gazePoint;
        float gazeUntil, nextGaze;
        float gestureAt = float.MaxValue; // when he checks the time at this stop
        const float GestureSeconds = 2.6f;
        NpcBrain chatPartner;
        float chatUntil, nextChatCheck, noChatBefore;
        bool stoppedForAWord; // he was walking by (the other one was already standing there)
        bool walkingOver;     // on his way to the person he's about to talk to
        SitSpot seat;         // the bench seat he's sitting on, or walking to
        bool walkingToSeat;
        float sitUntil, nextSeatCheck, noSitBefore;

        /// <summary>Every person in the scene (alive, down or hidden).</summary>
        public static IReadOnlyList<NpcBrain> All => all;

        public NpcState State { get; private set; }
        public bool IsTarget => target != null;
        public TargetData Target => target;
        public bool IsDown => State == NpcState.Down;
        public bool IsHidden => State == NpcState.Hidden;

        /// <summary>Alive and on the streets (not down, not hidden).</summary>
        public bool IsActiveInTown => !IsDown && !IsHidden;

        /// <summary>The middle of the body, standing or lying down (for sight checks).</summary>
        public Vector3 BodyCentre
        {
            get
            {
                if (bodyColliders.Length == 0) return transform.position + Vector3.up;
                Bounds b = bodyColliders[0].bounds;
                foreach (var c in bodyColliders) b.Encapsulate(c.bounds);
                return b.center;
            }
        }

        public float WalkSpeed => walkSpeed;

        /// <summary>Standing at a still-moment waypoint right now (the bus shelter), or at an appointment (the toast).</summary>
        public bool IsInStillMoment => State == NpcState.Idle && (appointment != null || (route != null && route.Get(waypointIndex).IsStillMoment));

        /// <summary>True while he has somewhere to be (walking there or standing there).</summary>
        public bool HasAppointment => appointment != null;

        /// <summary>Sitting in a car.</summary>
        public bool IsRiding => State == NpcState.Riding;

        /// <summary>Was in a still moment when he dropped (for the Patient stamp).</summary>
        public bool DownedDuringStillMoment { get; private set; }

        /// <summary>An ordinary person on the street: not the target, not a guard, an escort or a look-alike.</summary>
        public bool IsPasserBy => target == null && guard == null && !keepsToRoutine;

        /// <summary>Sitting on a bench (the model sits; he's lifted off the walking map meanwhile).</summary>
        public bool IsSitting => seat != null && !walkingToSeat && State == NpcState.Idle;

        /// <summary>How high the seat he's on is (m above the ground).</summary>
        public float SeatHeight => seat != null ? seat.SeatHeight : 0.45f;

        /// <summary>Stopped for a word with someone.</summary>
        public bool IsChatting => chatPartner != null && State == NpcState.Idle;

        /// <summary>Standing somewhere, glancing at the time (the model lifts a free hand and looks down at it).</summary>
        public bool IsCheckingTime => State == NpcState.Idle && chatPartner == null && Time.time >= gestureAt && Time.time < gestureAt + GestureSeconds;

        /// <summary>How much he ducks his head and shoulders right now (0 upright to 1 a full flinch).</summary>
        public float Hunch => Time.time < flinchUntil ? 1f : ducks && State == NpcState.Flee ? 0.45f : 0f;

        /// <summary>What his eyes are on, if anything: the trouble, the person he's talking to, someone walking by.</summary>
        public bool TryGetGaze(out Vector3 point)
        {
            point = lookPoint;
            switch (State)
            {
                case NpcState.Looking:
                case NpcState.Cover:
                    return true;
                case NpcState.Flee:
                case NpcState.Escape:
                    return Time.time >= lookBackAt && Time.time < lookBackUntil;
                case NpcState.Idle:
                case NpcState.Patrol:
                    if (chatPartner != null) { point = chatPartner.EyeLevel; return true; }
                    if (Time.time >= gazeUntil) return false;
                    if (gazePerson != null && gazePerson.IsActiveInTown) gazePoint = gazePerson.EyeLevel;
                    point = gazePoint;
                    return true;
                default:
                    return false;
            }
        }

        Vector3 EyeLevel => transform.position + Vector3.up * 1.55f;

        void Awake()
        {
            motor = GetComponent<NpcMotor>();
            health = GetComponent<Health>();
            target = GetComponent<TargetData>();
            taggable = GetComponent<Taggable>();
            homeParent = transform.parent;
            bodyColliders = GetComponentsInChildren<Collider>(true);
            renderers = GetComponentsInChildren<Renderer>(true); // include the cap, even while it's switched off
            walkSpeed = target != null && target.Profile != null
                ? target.Profile.walkSpeed
                : Random.Range(walkSpeedRange.x, walkSpeedRange.y);
            keepsToRoutine = GetComponent<Escort>() != null || GetComponent<Decoy>() != null;
            if (target == null && !keepsToRoutine)
            {
                runPace = Random.Range(0.85f, 1.15f);
                freezes = Random.value < 0.15f;
                ducks = Random.value < 0.4f;
            }
            nextGaze = Time.time + Random.Range(1f, 5f);
            noChatBefore = Time.time + Random.Range(5f, 20f);
            noSitBefore = Time.time + Random.Range(6f, 30f);
        }

        void OnEnable()
        {
            all.Add(this);
            health.Died += OnDied;
            health.Damaged += OnDamaged;
            AlertManager.StateChanged += OnAlertChanged;
            AlertManager.TownCalmed += OnTownCalmed;
        }

        void OnDisable()
        {
            all.Remove(this);
            health.Died -= OnDied;
            health.Damaged -= OnDamaged;
            AlertManager.StateChanged -= OnAlertChanged;
            AlertManager.TownCalmed -= OnTownCalmed;
        }

        void Start()
        {
            StepAsideIfSharingASpot();
            // People walk around the target (so nothing nudges him off his routine) and around guards
            motor.SetPriority(target != null ? 20 : guard != null || keepsToRoutine ? 30 : Random.Range(40, 70));
            waypointIndex = route != null ? NearestWaypoint() : 0;
            WalkToCurrentWaypoint();
        }

        /// <summary>
        /// People who share a route can start in the very same spot when a place loads, two bodies in one for the
        /// first few seconds. A passer-by standing inside someone else steps 1–2.5 m aside on the walkable ground.
        /// Targets, guards, escorts, look-alikes and car passengers always stay exactly where they were put.
        /// </summary>
        void StepAsideIfSharingASpot()
        {
            if (target != null || IsGuard || GetComponent<Escort>() != null || GetComponent<Decoy>() != null
                || GetComponentInParent<SniperGame.Vehicles.Vehicle>() != null || GetComponent<UnityEngine.AI.NavMeshAgent>() is var agent && (agent == null || !agent.isOnNavMesh))
                return;
            static float Apart(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
            if (!all.Exists(o => o != this && Apart(o.transform.position, transform.position) < 0.6f)) return;
            for (int tries = 0; tries < 10; tries++)
            {
                Vector2 step = Random.insideUnitCircle.normalized * Random.Range(1f, 2.5f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(transform.position + new Vector3(step.x, 0f, step.y), out var hit, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                if (all.Exists(o => o != this && Apart(o.transform.position, hit.position) < 0.7f)) continue;
                motor.Teleport(hit.position, transform.rotation);
                return;
            }
        }

        void Update()
        {
            if (pendingLookAt >= 0f && Time.time >= pendingLookAt)
            {
                pendingLookAt = -1f;
                LookTowards(pendingLookPoint);
            }
            if (chatPartner != null && State != NpcState.Idle && State != NpcState.Looking && !walkingOver)
            {
                chatPartner = null;
            }
            if (walkingOver && State != NpcState.Patrol) walkingOver = false;
            if (walkingToSeat && State != NpcState.Patrol) LeaveSeat();

            switch (State)
            {
                case NpcState.Patrol:
                    if (walkingOver)
                    {
                        WalkOverForAWord();
                    }
                    else if (walkingToSeat)
                    {
                        if (!CanChat || seat == null) { LeaveSeat(); WalkToCurrentWaypoint(); }
                        else if (motor.Arrived) SitDown();
                    }
                    else if (motor.Arrived)
                    {
                        if (appointment != null) ArriveAtAppointment();
                        else ArriveAtWaypoint();
                    }
                    else
                    {
                        LookAbout(strolling: true);
                        MaybeStopForAWord();
                        if (!walkingOver) MaybeSitDown();
                    }
                    break;

                case NpcState.Idle:
                    if (seat != null)
                    {
                        LookAbout(strolling: false);
                        if (Time.time >= sitUntil) { StandUp(); WalkToCurrentWaypoint(); }
                        break;
                    }
                    if (chatPartner != null) { Chat(); break; }
                    LookAbout(strolling: false);
                    if (appointment == null && route == null) break; // just got out of a car, waiting to be told where to go
                    var facing = appointment != null ? appointment.forward : route.Get(waypointIndex).transform.forward;
                    motor.Face(transform.position + facing);
                    timer -= Time.deltaTime;
                    if (timer <= 0f) NextWaypoint();
                    break;

                case NpcState.Looking:
                    if (!onErrand) motor.Face(lookPoint);
                    else if (motor.Arrived) { onErrand = false; motor.Stop(); }
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Resume();
                    break;

                case NpcState.Cover:
                    motor.Face(lookPoint);
                    break;

                case NpcState.Flee:
                    // A glance over the shoulder costs him a little speed
                    motor.SetSpeed(Time.time >= lookBackAt && Time.time < lookBackUntil ? fleeSpeed * 0.8f : fleeSpeed);
                    if (motor.Arrived) Hide();
                    break;

                case NpcState.Escape:
                    if (motor.Arrived) Hide();
                    break;

                case NpcState.Hidden:
                    if (returnAt >= 0f && Time.time >= returnAt) ReturnToTown();
                    break;
            }
        }

        // ---------- Life while standing and strolling ----------

        /// <summary>Now and then his eyes go to someone nearby, or wander; the model's head follows (TryGetGaze).</summary>
        void LookAbout(bool strolling)
        {
            if (Time.time < nextGaze) return;
            nextGaze = Time.time + (strolling ? Random.Range(2.5f, 6f) : Random.Range(1.5f, 3.5f));
            gazePerson = null;
            float roll = Random.value;
            if (roll < (strolling ? 0.4f : 0.55f))
            {
                gazePerson = SomeoneInView(strolling ? 5f : 12f, strolling ? 70f : 110f);
                if (gazePerson == null) return;
                gazeUntil = Time.time + (strolling ? Random.Range(0.8f, 1.5f) : Random.Range(1.5f, 3.5f));
            }
            else if (!strolling && roll < 0.85f)
            {
                // Nothing in particular: along the street, up at a window, down at the pavement
                Vector3 way = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * transform.forward;
                gazePoint = transform.position + way * 6f + Vector3.up * Random.Range(0.6f, 2.6f);
                gazeUntil = Time.time + Random.Range(1.5f, 3f);
            }
        }

        NpcBrain SomeoneInView(float range, float halfAngle)
        {
            NpcBrain pick = null;
            int seen = 0;
            foreach (var other in all)
            {
                if (other == this || !other.IsActiveInTown || other.IsRiding) continue;
                Vector3 to = Vector3.ProjectOnPlane(other.transform.position - transform.position, Vector3.up);
                if (to.sqrMagnitude > range * range || to.sqrMagnitude < 0.25f || Vector3.Angle(transform.forward, to) > halfAngle) continue;
                if (Random.Range(0, ++seen) == 0) pick = other; // any of them, equally likely
            }
            return pick;
        }

        /// <summary>
        /// Walking near someone who is standing about (at a bench, a shop window): often he walks over and stops
        /// for a word. Only passers-by, only while the town is calm, and never with the target.
        /// </summary>
        void MaybeStopForAWord()
        {
            if (Time.time < nextChatCheck) return;
            nextChatCheck = Time.time + 0.5f;
            if (!CanChat || appointment != null || Time.time < noChatBefore) return;
            foreach (var other in all)
            {
                if (other == this || other.State != NpcState.Idle || !other.CanChat || other.chatPartner != null || other.seat != null) continue;
                if (other.route == null || other.appointment != null || other.timer < 2f) continue;
                Vector3 to = Vector3.ProjectOnPlane(other.transform.position - transform.position, Vector3.up);
                if (to.sqrMagnitude > 4.5f * 4.5f || to.sqrMagnitude < 0.8f * 0.8f) continue;
                noChatBefore = Time.time + Random.Range(20f, 50f); // not again for a while, whether or not he stops
                if (Random.value > 0.8f) return;

                // Up to a comfortable step away from him, on the side he's walking in from
                Vector3 spot = other.transform.position - to.normalized * 1.1f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 0.8f, UnityEngine.AI.NavMesh.AllAreas)) return;
                chatPartner = other;
                chatUntil = Time.time + Random.Range(7f, 13f);
                stoppedForAWord = true;
                walkingOver = true;
                motor.MoveTo(hit.position, CurrentWalkSpeed());
                other.chatPartner = this; // his own wait is on hold meanwhile: he doesn't walk off mid-sentence
                other.chatUntil = chatUntil;
                other.stoppedForAWord = false;
                return;
            }
        }

        /// <summary>On his way over to the person he's about to talk to; he stops when he gets there.</summary>
        void WalkOverForAWord()
        {
            bool stillThere = chatPartner != null && chatPartner.chatPartner == this && chatPartner.State == NpcState.Idle && Time.time < chatUntil - 3f;
            if (!stillThere)
            {
                walkingOver = false;
                chatPartner = null;
                WalkToCurrentWaypoint();
            }
            else if (motor.Arrived)
            {
                walkingOver = false;
                State = NpcState.Idle;
                motor.Stop();
            }
        }

        // ---------- Benches ----------

        /// <summary>Strolling near a free bench seat: now and then a passer-by walks over and sits for a while.</summary>
        void MaybeSitDown()
        {
            if (Time.time < nextSeatCheck) return;
            nextSeatCheck = Time.time + 0.7f;
            if (!CanChat || appointment != null || Time.time < noSitBefore) return;
            var spot = SitSpot.FreeNear(transform.position, 8f);
            if (spot == null) return;
            noSitBefore = Time.time + Random.Range(50f, 110f); // whether or not he sits this time
            if (Random.value > 0.6f) return;
            seat = spot;
            spot.Taken = this;
            walkingToSeat = true;
            motor.MoveTo(spot.StandPoint, CurrentWalkSpeed());
        }

        void SitDown()
        {
            walkingToSeat = false;
            State = NpcState.Idle;
            motor.Shutdown(); // a bench is cut out of the walking map: he's placed on it by hand
            transform.SetPositionAndRotation(seat.transform.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(seat.transform.forward, Vector3.up)));
            sitUntil = Time.time + Random.Range(12f, 30f);
        }

        /// <summary>Back on his feet in front of the bench, on the walking map again.</summary>
        void StandUp()
        {
            var was = seat;
            seat = null;
            was.Taken = null;
            motor.Teleport(was.StandPoint, transform.rotation);
        }

        /// <summary>Whatever comes next (a noise, an alarm), he's off the bench first, or no longer heading for it.</summary>
        void LeaveSeat()
        {
            if (seat == null) return;
            if (walkingToSeat)
            {
                walkingToSeat = false;
                seat.Taken = null;
                seat = null;
            }
            else if (!health.IsDead) StandUp();
        }

        bool CanChat
        {
            get
            {
                var alert = AlertManager.Current;
                return IsPasserBy && health.Current >= health.Max && (alert == null || alert.State == AlertState.Calm);
            }
        }

        void Chat()
        {
            motor.Face(chatPartner.transform.position);
            bool together = chatPartner.chatPartner == this && (chatPartner.State == NpcState.Idle || chatPartner.walkingOver);
            if (Time.time < chatUntil && together) return;
            chatPartner = null;
            if (stoppedForAWord) WalkToCurrentWaypoint(); // the one who was standing there carries on standing
        }

        // ---------- Route ----------

        int NearestWaypoint()
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < route.Count; i++)
            {
                float d = (route.Get(i).transform.position - transform.position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            return best;
        }

        void WalkToCurrentWaypoint()
        {
            if (appointment != null)
            {
                State = NpcState.Patrol;
                motor.MoveTo(appointment.position, CurrentWalkSpeed());
                return;
            }
            if (route == null || route.Count == 0) { State = NpcState.Idle; timer = float.MaxValue; return; }
            State = NpcState.Patrol;
            var point = route.Get(waypointIndex);
            // A point he only passes: no slowing for it, and he rounds the corner
            motor.MoveTo(point.transform.position, CurrentWalkSpeed(), passingThrough: point.IdleSeconds <= 0f && route.Count > 2);
        }

        void ArriveAtWaypoint()
        {
            var point = route.Get(waypointIndex);
            float wait = point.IdleSeconds;

            // A suspicious target doesn't stop at his still moment (once)
            if (point.IsStillMoment && IsTarget && skipNextStillMoment)
            {
                skipNextStillMoment = false;
                wait = 0f;
            }

            if (wait > 0f)
            {
                State = NpcState.Idle;
                timer = wait;
                motor.Stop();
                // Somewhere in a longer stop, most people check the time
                gestureAt = wait >= 5f && Random.value < 0.75f ? Time.time + Random.Range(1f, wait - GestureSeconds - 1f) : float.MaxValue;
            }
            else
            {
                NextWaypoint();
            }
        }

        // ---------- Appointments (scheduled moments like the toast) ----------

        /// <summary>
        /// Somewhere he has to be (the toast): he walks there and stands still, facing the way the spot
        /// faces, until <see cref="EndAppointment"/>. Counts as a still moment. Alarms still come first.
        /// </summary>
        public void KeepAppointment(Transform spot)
        {
            appointment = spot;
            if (State == NpcState.Patrol || State == NpcState.Idle) WalkToCurrentWaypoint();
        }

        /// <summary>The scheduled moment is over: back to the route from the nearest point.</summary>
        public void EndAppointment()
        {
            if (appointment == null) return;
            appointment = null;
            if (State != NpcState.Patrol && State != NpcState.Idle) return;
            if (route == null || route.Count == 0) return;
            waypointIndex = NearestWaypoint();
            WalkToCurrentWaypoint();
        }

        // ---------- Cars ----------

        /// <summary>Sit in a car seat: the person rides along with it until <see cref="LeaveVehicle"/>.</summary>
        public void EnterVehicle(Transform seat)
        {
            appointment = null;
            motor.Shutdown(); // the NavMesh can't follow a moving car
            transform.SetParent(seat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            State = NpcState.Riding;
        }

        /// <summary>Step out of the car onto the ground at <paramref name="at"/>; give him somewhere to go next.</summary>
        public void LeaveVehicle(Vector3 at, Quaternion facing)
        {
            transform.SetParent(homeParent, true);
            motor.Teleport(at, facing);
            State = NpcState.Idle;
            timer = float.MaxValue;
        }

        void ArriveAtAppointment()
        {
            State = NpcState.Idle;
            timer = float.MaxValue; // until EndAppointment
            motor.Stop();
        }

        void NextWaypoint()
        {
            waypointIndex = (waypointIndex + 1) % route.Count;
            if (IsPasserBy) legPace = Random.Range(0.93f, 1.07f);
            WalkToCurrentWaypoint();
        }

        float CurrentWalkSpeed()
        {
            float speed = walkSpeed * legPace;
            var alert = AlertManager.Current;
            if (IsTarget && alert != null && alert.State == AlertState.Suspicious) speed *= hurryMultiplier;
            if (!health.IsDead && health.Current < health.Max) speed *= woundedMultiplier;
            return speed;
        }

        // ---------- Reactions ----------

        /// <summary>Heard a gunshot (called by NpcPerception once the sound arrives).</summary>
        public void OnHeardShot(Vector3 from) => LookSoon(from, 0.3f);

        /// <summary>A bullet landed close by.</summary>
        public void OnStartled(Vector3 impact)
        {
            if (guard != null) guard.NoticeTrouble(impact);
            if (IsPasserBy) flinchUntil = Time.time + 0.8f;
            LookTowards(impact);
        }

        /// <summary>
        /// Turns towards a noise: the target and guards at once, a passer-by after his own split second (up to
        /// <paramref name="within"/> seconds), so a street of people doesn't turn as one.
        /// </summary>
        void LookSoon(Vector3 point, float within)
        {
            if (!IsPasserBy) { LookTowards(point); return; }
            if (State != NpcState.Patrol && State != NpcState.Idle) return;
            pendingLookPoint = point;
            pendingLookAt = Time.time + Random.Range(0.03f, within);
        }

        /// <summary>Saw a body, or saw someone get hit: civilians flee, the target takes cover, a guard stands and watches.</summary>
        public void OnSawSomethingAwful(Vector3 where)
        {
            if (IsRiding) return;
            lookPoint = where;
            if (ducks) flinchUntil = Time.time + 0.6f;
            if (guard != null) guard.NoticeTrouble(where);
            if (IsTarget) TakeCover();
            else Flee();
        }

        Guard guard;

        /// <summary>True for guards (Level 3 on): they never run away.</summary>
        public bool IsGuard => guard != null;

        /// <summary>Called by the Guard component on the same person.</summary>
        public void MakeGuard(Guard role)
        {
            guard = role;
            if (motor != null) motor.SetPriority(30); // walked around, like the guards who were on duty from the start
        }

        void LookTowards(Vector3 point)
        {
            if (State != NpcState.Patrol && State != NpcState.Idle) return;
            LeaveSeat();
            stateBeforeLooking = State;
            idleLeftAfterLooking = -1f;
            onErrand = false;
            lookPoint = point;
            State = NpcState.Looking;
            timer = lookSeconds;
            motor.Stop();
        }

        float idleLeftAfterLooking = -1f; // StopToLookAt: the wait he was in the middle of, to go back to

        /// <summary>
        /// Something has caught his eye (a comic moment: a coin on the pavement). He stops where he is and looks at
        /// it for up to <paramref name="seconds"/> or until <see cref="CarryOn"/>, then goes on exactly as he was:
        /// a wait he was in the middle of is not cut short. False if he's in no state to (running, hiding, riding).
        /// </summary>
        public bool StopToLookAt(Vector3 point, float seconds)
        {
            if (State != NpcState.Patrol && State != NpcState.Idle) return false;
            float idleLeft = State == NpcState.Idle ? timer : -1f;
            LookTowards(point);
            if (State != NpcState.Looking) return false;
            idleLeftAfterLooking = idleLeft;
            timer = seconds;
            return true;
        }

        bool onErrand; // HurryTo: on his way somewhere while "looking"

        /// <summary>
        /// While stopped by <see cref="StopToLookAt"/>: he goes over to a spot at this speed (after his hat, after a
        /// dog) and waits there. <see cref="ErrandDone"/> turns true when he has arrived, or can't go on with it.
        /// </summary>
        public bool HurryTo(Vector3 point, float speed)
        {
            if (State != NpcState.Looking || runAfterLooking || fleeAfterLooking) return false;
            lookPoint = point;
            onErrand = true;
            motor.MoveTo(point, speed);
            return true;
        }

        public bool ErrandDone => !onErrand || State != NpcState.Looking;

        /// <summary>Ends a <see cref="StopToLookAt"/> now.</summary>
        public void CarryOn()
        {
            if (State == NpcState.Looking && !runAfterLooking && !fleeAfterLooking) timer = 0f;
        }

        /// <summary>
        /// The other target just dropped (two-target contracts): he freezes for <paramref name="hesitateSeconds"/>,
        /// staring at <paramref name="danger"/>, then runs for his exit and doesn't stop until he's through it.
        /// </summary>
        public void RunForIt(Vector3 danger, float hesitateSeconds)
        {
            if (!IsTarget || !IsActiveInTown || IsRiding || State == NpcState.Escape) return;
            runningForGood = true;
            appointment = null; // the handover is off
            lookPoint = danger;
            if (hesitateSeconds <= 0f) { Escape(); return; }
            State = NpcState.Looking;
            runAfterLooking = true;
            timer = hesitateSeconds;
            motor.Stop();
        }

        void Resume()
        {
            if (runAfterLooking) { Escape(); return; }
            if (fleeAfterLooking)
            {
                Flee();
                if (State != NpcState.Looking) return; // (nowhere to run to: he carries on as he was)
            }
            if (stateBeforeLooking == NpcState.Idle) { State = NpcState.Idle; timer = Mathf.Max(idleLeftAfterLooking >= 0f ? idleLeftAfterLooking : timer, 1f); }
            else WalkToCurrentWaypoint();
            idleLeftAfterLooking = -1f;
        }

        void OnAlertChanged(AlertState alert)
        {
            pendingLookAt = -1f;
            if (alert == AlertState.Calm)
            {
                // Back to normal: people who left come back, anyone still running or hiding carries on
                fleeAfterLooking = false;
                if (State == NpcState.Hidden) ComeBackSoon();
                else if (runningForGood) return; // his partner's fall: he keeps going (or keeps staring, then goes)
                else if (State == NpcState.Cover || State == NpcState.Flee || State == NpcState.Escape) WalkToCurrentWaypoint();
                return;
            }

            returnAt = -1f; // trouble again before he stepped back out: he stays inside
            if (!IsActiveInTown || IsRiding) return; // in a car, the car decides
            var manager = AlertManager.Current;
            Vector3 noise = manager != null ? manager.LastNoisePosition : transform.position;

            switch (alert)
            {
                case AlertState.Suspicious:
                    if (IsTarget) skipNextStillMoment = true; // and he walks faster (CurrentWalkSpeed)
                    LookSoon(noise, 0.5f);
                    break;

                case AlertState.Alarmed:
                    lookPoint = noise;
                    if (IsTarget) TakeCover();
                    else FleeSoon();
                    break;

                case AlertState.Full:
                    if (IsTarget) Escape();
                    else FleeSoon();
                    break;
            }
        }

        /// <summary>
        /// The street's alarm reaches a passer-by: he stops and stares at the trouble for his own moment (a few
        /// stand rooted for a good second, some duck), and then runs. Guards hold their ground as before.
        /// </summary>
        void FleeSoon()
        {
            if (!IsPasserBy || (State != NpcState.Patrol && State != NpcState.Idle && State != NpcState.Looking)) { Flee(); return; }
            if (fleeAfterLooking) return; // already about to
            LeaveSeat();
            if (State != NpcState.Looking) stateBeforeLooking = State;
            State = NpcState.Looking;
            fleeAfterLooking = true;
            timer = freezes ? Random.Range(1.2f, 2f) : Random.Range(0.1f, 0.9f);
            if (ducks) flinchUntil = Time.time + Mathf.Min(timer, 0.7f);
            motor.Stop();
        }

        void Flee()
        {
            fleeAfterLooking = false;
            LeaveSeat();
            if (guard != null)
            {
                // Guards hold their ground and watch where the trouble was
                LookTowards(lookPoint);
                return;
            }
            if (State == NpcState.Flee || State == NpcState.Escape) return;
            var exit = NpcExit.Nearest(transform.position);
            if (exit == null) return;
            State = NpcState.Flee;
            fleeSpeed = runSpeed * runPace * WoundedFactor();
            motor.MoveTo(exit.transform.position, fleeSpeed);
            // Half of them glance back at the trouble once, a few strides in
            lookBackAt = Random.value < 0.5f ? Time.time + Random.Range(1.2f, 3f) : -1f;
            lookBackUntil = lookBackAt + Random.Range(0.7f, 1.1f);
        }

        void TakeCover()
        {
            if (target.Cover == null) { Escape(); return; }
            if (State == NpcState.Cover || State == NpcState.Escape || runAfterLooking) return; // frozen, about to run
            State = NpcState.Cover;
            motor.MoveTo(target.Cover.position, runSpeed * WoundedFactor());
        }

        void Escape()
        {
            if (State == NpcState.Escape) return;
            runAfterLooking = false;
            var exit = target.EscapeExit != null ? target.EscapeExit : NpcExit.Nearest(transform.position);
            if (exit == null) return;
            State = NpcState.Escape;
            float speed = target.Profile != null ? target.Profile.escapeSpeed : 4.5f;
            motor.MoveTo(exit.transform.position, speed * WoundedFactor());
        }

        float WoundedFactor() => health.Current < health.Max ? woundedMultiplier : 1f;

        void Hide()
        {
            bool wasEscaping = State == NpcState.Escape;
            State = NpcState.Hidden;
            runningForGood = false;
            leftAt = transform.position;
            hasLeft = true;
            returnAt = -1f;
            motor.Stop();
            SetVisible(false);
            if (wasEscaping && AlertManager.Current != null) AlertManager.Current.TargetEscaped();
        }

        void OnTownCalmed()
        {
            if (State == NpcState.Hidden) ComeBackSoon();
        }

        /// <summary>The town is calm: the target is back at once, passers-by step out one by one over the next few seconds.</summary>
        void ComeBackSoon()
        {
            if (!IsPasserBy) { ReturnToTown(); return; }
            if (returnAt < 0f) returnAt = Time.time + Random.Range(0.5f, 7f);
        }

        /// <summary>
        /// Steps back out of the doorway he left by and walks to the nearest point of his route, as if nothing had
        /// happened. (Someone who never left through a doorway starts at the beginning of his route.)
        /// </summary>
        void ReturnToTown()
        {
            returnAt = -1f;
            if (health.Current < health.Max) health.Revive(); // a wounded person heals off-screen

            var start = route != null && route.Count > 0 ? route.Get(0).transform : transform;
            if (hasLeft && route != null && route.Count > 0)
            {
                motor.Teleport(leftAt, transform.rotation);
                waypointIndex = NearestWaypoint();
                Vector3 way = Vector3.ProjectOnPlane(route.Get(waypointIndex).transform.position - leftAt, Vector3.up);
                if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(way); // facing the street, not the door
            }
            else
            {
                motor.Teleport(start.position, start.rotation);
                waypointIndex = 0;
            }
            hasLeft = false;
            SetVisible(true);
            skipNextStillMoment = false;
            legPace = 1f;
            WalkToCurrentWaypoint();
        }

        void SetVisible(bool visible)
        {
            foreach (var r in renderers) r.enabled = visible;
            foreach (var c in bodyColliders) c.enabled = visible;
            if (taggable != null) taggable.enabled = visible;
        }

        void OnDamaged(Health _, DamageInfo info)
        {
            if (health.IsDead || IsRiding) return;
            // Wounded (limb hit): the target tries to escape, a civilian runs for it
            lookPoint = info.Point - info.Direction * 50f;
            if (IsTarget) Escape();
            else Flee();
        }

        void OnDied(Health _, DamageInfo info)
        {
            DownedDuringStillMoment = IsInStillMoment;
            if (seat != null) { seat.Taken = null; seat = null; walkingToSeat = false; }
            State = NpcState.Down;
            motor.Shutdown(); // DropOnDeath handles the fall
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
