using System;
using SniperGame.Combat;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Mission
{
    public enum HandoverPhase
    {
        Waiting,  // counting down; the buyer carries the briefcase
        Handover, // both stand by the gazebo; halfway through, the briefcase changes hands
        Over      // done until the next one; the dealer keeps the briefcase
    }

    /// <summary>
    /// The Embassy Gala's timed moment. The clock starts with the contract: the buyer and the dealer walk
    /// to the gazebo a little early, stand still facing each other for 20 s at 2:00, and halfway through
    /// the silver briefcase passes from her hand to his. That's how you tell the real dealer from his body
    /// double, who never receives it. The schedule repeats every 5 minutes (the buyer has the case again).
    /// </summary>
    public class HandoverEvent : MonoBehaviour
    {
        [SerializeField] NpcBrain buyer;
        [SerializeField] NpcBrain dealer;
        [Tooltip("Where each of them stands; faces the way they'll face.")]
        [SerializeField] Transform buyerSpot;
        [SerializeField] Transform dealerSpot;
        [Tooltip("The silver briefcase (it rides in whoever's hand holds it).")]
        [SerializeField] Transform briefcase;
        [Tooltip("Where the case hangs, relative to the person carrying it.")]
        [SerializeField] Vector3 carryOffset = new Vector3(0.34f, 0.62f, 0.02f);
        [Tooltip("With a character model: where the case's origin sits from the carrying wrist (the person's axes). " +
                 "The briefcase model's origin is the top of its handle, so it's just below the wrist, in the fist.")]
        [SerializeField] Vector3 inHand = new Vector3(0.07f, -0.23f, 0f);
        [Tooltip("Seconds into the contract when the handover starts.")]
        [SerializeField] float handoverAt = 120f;
        [SerializeField] float handoverSeconds = 20f;
        [Tooltip("They head for the gazebo this many seconds before.")]
        [SerializeField] float walkLead = 30f;
        [Tooltip("The whole schedule repeats after this many seconds.")]
        [SerializeField] float cycleSeconds = 300f;

        bool sent;

        /// <summary>The handover of the open scene, or null.</summary>
        public static HandoverEvent Current { get; private set; }

        /// <summary>Seconds since the contract started.</summary>
        public float Clock { get; private set; }

        public HandoverPhase Phase { get; private set; }
        public NpcBrain Buyer => buyer;
        public NpcBrain Dealer => dealer;
        public float HandoverAt => handoverAt;
        public float HandoverSeconds => handoverSeconds;

        /// <summary>Who has the briefcase right now.</summary>
        public NpcBrain Holder { get; private set; }

        /// <summary>Raised when the phase changes.</summary>
        public event Action<HandoverPhase> PhaseChanged;

        float CycleTime => Clock % cycleSeconds;
        float HandoverEnds => handoverAt + handoverSeconds;

        /// <summary>Seconds until the next handover starts (0 while it's on).</summary>
        public float SecondsToHandover
        {
            get
            {
                float t = CycleTime;
                return t < handoverAt ? handoverAt - t : t < HandoverEnds ? 0f : cycleSeconds - t + handoverAt;
            }
        }

        /// <summary>The note's text: "The handover · in 1:12", "The handover · now".</summary>
        public string NoteText
        {
            get
            {
                if (Phase == HandoverPhase.Handover) return "The handover · now";
                int s = Mathf.CeilToInt(SecondsToHandover);
                return $"The handover · in {s / 60}:{s % 60:00}";
            }
        }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        void Start() => GiveTo(buyer);

        void Update()
        {
            if (briefcase != null && Holder != null) briefcase.gameObject.SetActive(!Holder.IsHidden); // gone through an exit with them
            var mission = MissionManager.Current;
            if (mission == null || !mission.ContractRunning || mission.Phase != MissionPhase.Playing) return;
            SetClock(Clock + Time.deltaTime);
        }

        /// <summary>Move the clock (normally it just ticks; tests and the dev tools jump ahead).</summary>
        public void SetClock(float seconds)
        {
            Clock = Mathf.Max(0f, seconds);
            float t = CycleTime;

            // Send them to the gazebo a little early; let them go when it's over
            bool due = t >= handoverAt - walkLead && t < HandoverEnds;
            if (due && !sent)
            {
                if (IsAround(buyer)) buyer.KeepAppointment(buyerSpot);
                if (IsAround(dealer)) dealer.KeepAppointment(dealerSpot);
                sent = true;
            }
            if (!due && sent)
            {
                if (buyer != null) buyer.EndAppointment();
                if (dealer != null) dealer.EndAppointment();
                sent = false;
            }

            // The case: the buyer brings it, the dealer takes it halfway through (if they're both still standing)
            bool passed = t >= handoverAt + handoverSeconds / 2f;
            if (passed && Holder == buyer && IsAround(buyer) && IsAround(dealer)) GiveTo(dealer);
            if (t < handoverAt - walkLead && Holder == dealer && IsAround(buyer) && IsAround(dealer)) GiveTo(buyer); // a new evening

            var phase = t < handoverAt ? HandoverPhase.Waiting : t < HandoverEnds ? HandoverPhase.Handover : HandoverPhase.Over;
            if (phase == Phase) return;
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        static bool IsAround(NpcBrain npc) => npc != null && npc.IsActiveInTown && !npc.GetComponent<Health>().IsDead;

        void GiveTo(NpcBrain person)
        {
            Holder = person;
            if (briefcase == null || person == null) return;
            briefcase.SetParent(person.transform, false);
            briefcase.localPosition = carryOffset;
            briefcase.localRotation = Quaternion.identity;
            // With a character model, the case rides in the right hand (its handle at the hand, clear of the leg)
            var model = person.GetComponent<CharacterModel>();
            if (model != null) model.Carry(briefcase, inHand);
        }
    }
}
