using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// Someone riding in a car (Mountain Pass: the target in the middle SUV, his bodyguards behind). At
    /// the stop named in Get Out At (and, if ticked, when shot tyres stop the convoy) he climbs out, walks
    /// to his spot beside the car and stands still there (a still moment), then gets back in a few seconds
    /// before the convoy leaves. The convoy waits for him. Runs after the brain has started, so it can
    /// seat him straight away.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(NpcBrain))]
    public class CarPassenger : MonoBehaviour, Convoy.IPassenger
    {
        enum Phase { Riding, Out, WalkingBack }

        [SerializeField] Vehicle vehicle;
        [SerializeField] int seat;
        [Tooltip("Gets out when the convoy halts at this stop (its label). Empty = only at a forced stop, if ticked.")]
        [SerializeField] string getOutAt = "";
        [Tooltip("Also gets out when shot tyres stop the convoy (to look at the damage).")]
        [SerializeField] bool getOutWhenForced;
        [Tooltip("Where he gets in and out: a spot by the car's door (moves with the car).")]
        [SerializeField] Transform door;
        [Tooltip("Where he stands while the car waits, facing the way it faces (moves with the car).")]
        [SerializeField] Transform standSpot;
        [Tooltip("He heads back to the car when this many seconds of the stop are left.")]
        [SerializeField] float backInWithSecondsLeft = 4f;

        NpcBrain brain;
        Phase phase;
        string outAt = "";

        public Vehicle Vehicle => vehicle;
        public NpcBrain Brain => brain;
        public bool IsOut => phase != Phase.Riding;

        /// <summary>In the car, or not able to come back (down or gone), so the convoy needn't wait.</summary>
        public bool IsAboard => phase == Phase.Riding || !brain.IsActiveInTown;

        void Awake() => brain = GetComponent<NpcBrain>();

        void Start()
        {
            if (vehicle == null) return;
            Reseat();
            vehicle.Convoy?.Register(this);
        }

        /// <summary>Back in his seat straight away (the town has calmed down and the convoy is back).</summary>
        public void Reseat()
        {
            if (brain.IsDown || vehicle == null) return;
            brain.EnterVehicle(vehicle.Seat(seat));
            phase = Phase.Riding;
        }

        bool WantsOut(Convoy convoy)
        {
            if (convoy.Speed > 0f || convoy.HaltTimeLeft <= backInWithSecondsLeft + 3f) return false;
            return (getOutAt.Length > 0 && convoy.HaltedAt == getOutAt) || (getOutWhenForced && convoy.IsForcedStop);
        }

        void Update()
        {
            if (vehicle == null || vehicle.Convoy == null || !brain.IsActiveInTown) return;
            var convoy = vehicle.Convoy;

            switch (phase)
            {
                case Phase.Riding:
                    if (WantsOut(convoy))
                    {
                        outAt = convoy.HaltedAt;
                        brain.LeaveVehicle(door.position, door.rotation);
                        brain.KeepAppointment(standSpot);
                        phase = Phase.Out;
                    }
                    break;

                case Phase.Out:
                    if (convoy.HaltTimeLeft <= backInWithSecondsLeft || convoy.HaltedAt != outAt)
                    {
                        brain.KeepAppointment(door);
                        phase = Phase.WalkingBack;
                    }
                    break;

                case Phase.WalkingBack:
                    // At the door (standing still there): in he gets
                    if (brain.IsInStillMoment && Vector3.Distance(transform.position, door.position) < 1f)
                        Reseat();
                    break;
            }
        }
    }
}
