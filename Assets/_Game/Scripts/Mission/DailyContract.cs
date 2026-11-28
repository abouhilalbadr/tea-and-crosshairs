using System;
using SniperGame.Core;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Runs the daily contract on the old street. When the scene loads it works out today's plan
    /// (DailyPlan), makes one of the street's regulars the target in today's outfit, and writes a
    /// matching dossier. Same target all day; replays are fine, but only the first finish of the
    /// day goes in the journal.
    /// Runs before everything else in the scene, so the people know who the target is when they wake up.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class DailyContract : MonoBehaviour
    {
        /// <summary>One of the street's regulars, with the place they stop for a while on each lap.</summary>
        [Serializable]
        public class Regular
        {
            public NpcBrain person;
            [Tooltip("Where they stand still, as the dossier says it: \"the kiosk\".")]
            public string stopPlace = "the bus shelter";
            [Tooltip("Roughly how long they stand there (match the waypoint's wait).")]
            public float stopSeconds = 18f;
        }

        [SerializeField] Regular[] regulars = new Regular[0];
        [SerializeField] MissionManager mission;
        [Tooltip("The street's level data; today's copy gets today's target.")]
        [SerializeField] LevelDefinition level;
        [Tooltip("Where the target waits when the town is alarmed.")]
        [SerializeField] Transform cover;
        [Tooltip("Where the target runs at full alert.")]
        [SerializeField] NpcExit escapeExit;

        /// <summary>Tests set a fixed day here. Null = the real date.</summary>
        public static DateTime? DateForTests;
        public static DateTime Today => DateForTests ?? DateTime.Now;

        /// <summary>True once today's daily is in the journal.</summary>
        public static bool FinishedToday => SaveStore.Data.dailyFinishedDate == DailyPlan.Key(Today);

        public DailyPlan Plan { get; private set; }
        public NpcBrain Target { get; private set; }
        public Regular TargetRegular { get; private set; }
        /// <summary>Today's daily was already finished: this run is just for fun.</summary>
        public bool IsReplay { get; private set; }

        void Awake()
        {
            Plan = DailyPlan.For(Today);
            if (regulars.Length == 0 || mission == null || level == null) return;

            TargetRegular = regulars[Plan.PickPerson(regulars.Length)];
            Target = TargetRegular.person;

            var profile = ScriptableObject.CreateInstance<TargetProfile>();
            profile.name = Plan.TargetName;
            profile.targetName = Plan.TargetName;
            profile.description = Plan.Describe(TargetRegular.stopPlace, TargetRegular.stopSeconds);
            profile.jacketColor = Plan.JacketColor;
            profile.trousersColor = Plan.TrousersColor;
            profile.wearsHat = Plan.WearsHat;
            profile.hatColor = Plan.HatColor;
            profile.accessory = "";
            Target.gameObject.AddComponent<TargetData>().Assign(profile, cover, escapeExit);

            var todays = Instantiate(level);
            todays.name = $"{level.name} ({Plan.DateKey})";
            todays.target = profile;
            mission.UseLevel(todays);

            IsReplay = FinishedToday;
            mission.WritesJournal = !IsReplay;
            mission.Finishing += AddNote;
            MissionManager.Completed += OnCompleted;
        }

        void OnDestroy()
        {
            if (mission != null) mission.Finishing -= AddNote;
            MissionManager.Completed -= OnCompleted;
        }

        void AddNote(JournalPage page) =>
            page.notes.Add(IsReplay ? "A replay: today's page is already in your journal." : "Today's daily contract.");

        void OnCompleted(JournalPage page)
        {
            // Done for today once today's target is down (an escape on Focus doesn't count)
            bool targetDown = Target != null && Target.TryGetComponent(out SniperGame.Combat.Health health) && health.IsDead;
            if (IsReplay || !targetDown) return;
            SaveStore.Data.dailyFinishedDate = DailyPlan.Key(Today);
            SaveStore.Save();
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => DateForTests = null;
    }
}
