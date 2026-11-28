using System;
using SniperGame.Audio;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Mission
{
    public enum ToastPhase
    {
        Waiting,   // counting down to the toast
        Toast,     // he's speaking, glass raised: standing still
        Applause,  // the room claps: a gunshot is half as noticeable
        Over       // done until the next one
    }

    /// <summary>
    /// The Grand Hotel's timed moment. The clock starts with the contract: the speaker walks to his
    /// place at the head table a little early, gives the toast at 2:30 (15 s, standing still), the
    /// guests applaud for 10 s (gunshots count half), then he goes back to mingling. The schedule
    /// repeats every 5 minutes, so on Calm nothing is ever missed for good.
    /// </summary>
    public class ToastEvent : MonoBehaviour
    {
        [SerializeField] NpcBrain speaker;
        [Tooltip("Where he stands for the toast; faces the way he'll face.")]
        [SerializeField] Transform toastSpot;
        [Tooltip("Seconds into the contract when the toast starts.")]
        [SerializeField] float toastAt = 150f;
        [SerializeField] float toastSeconds = 15f;
        [SerializeField] float applauseSeconds = 10f;
        [Tooltip("He heads for the head table this many seconds before the toast.")]
        [SerializeField] float walkLead = 30f;
        [Tooltip("The whole schedule repeats after this many seconds.")]
        [SerializeField] float cycleSeconds = 300f;
        [Tooltip("Share of a gunshot's alert during the applause.")]
        [SerializeField, Range(0f, 1f)] float applauseGunshotScale = 0.5f;

        bool sent;

        /// <summary>The toast of the open scene, or null.</summary>
        public static ToastEvent Current { get; private set; }

        /// <summary>Seconds since the contract started.</summary>
        public float Clock { get; private set; }

        public ToastPhase Phase { get; private set; }
        public bool IsApplause => Phase == ToastPhase.Applause;
        public NpcBrain Speaker => speaker;
        public Transform ToastSpot => toastSpot;
        public float ToastAt => toastAt;
        public float ToastSeconds => toastSeconds;
        public float ApplauseSeconds => applauseSeconds;

        /// <summary>Raised when the phase changes (the note and the applause listen).</summary>
        public event Action<ToastPhase> PhaseChanged;

        float CycleTime => Clock % cycleSeconds;
        float ToastEnds => toastAt + toastSeconds + applauseSeconds;

        /// <summary>Seconds until the next toast starts (0 while it's on).</summary>
        public float SecondsToToast
        {
            get
            {
                float t = CycleTime;
                return t < toastAt ? toastAt - t : t < ToastEnds ? 0f : cycleSeconds - t + toastAt;
            }
        }

        /// <summary>The note's text: "The toast · in 1:12", "The toast · now", "Applause".</summary>
        public string NoteText
        {
            get
            {
                switch (Phase)
                {
                    case ToastPhase.Toast: return "The toast · now";
                    case ToastPhase.Applause: return "Applause · shots are muffled";
                    default:
                        int s = Mathf.CeilToInt(SecondsToToast);
                        return $"The toast · in {s / 60}:{s % 60:00}";
                }
            }
        }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
            if (AlertManager.Current != null) AlertManager.Current.GunshotScale = 1f;
        }

        void Update()
        {
            var mission = MissionManager.Current;
            if (mission == null || !mission.ContractRunning || mission.Phase != MissionPhase.Playing) return;
            SetClock(Clock + Time.deltaTime);
        }

        /// <summary>Move the clock (normally it just ticks; tests and the dev tools jump ahead).</summary>
        public void SetClock(float seconds)
        {
            Clock = Mathf.Max(0f, seconds);
            float t = CycleTime;

            // Send him to the head table a little early; let him go when the applause is over
            bool due = t >= toastAt - walkLead && t < ToastEnds;
            if (speaker != null && due && !sent) { speaker.KeepAppointment(toastSpot); sent = true; }
            if (speaker != null && !due && sent) { speaker.EndAppointment(); sent = false; }

            var phase = t < toastAt ? ToastPhase.Waiting
                : t < toastAt + toastSeconds ? ToastPhase.Toast
                : t < ToastEnds ? ToastPhase.Applause
                : ToastPhase.Over;
            if (phase == Phase) return;

            Phase = phase;
            if (AlertManager.Current != null) AlertManager.Current.GunshotScale = IsApplause ? applauseGunshotScale : 1f;
            if (IsApplause && SoundPlayer.Library != null)
                SoundPlayer.Play(SoundPlayer.Library.applause, SoundCategory.Ambience, volume: 0.7f);
            PhaseChanged?.Invoke(phase);
        }
    }
}
