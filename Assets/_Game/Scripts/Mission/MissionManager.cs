using System;
using System.Collections;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.NPC;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SniperGame.Mission
{
    public enum MissionPhase
    {
        Briefing,  // the dossier is open
        Playing,
        Complete   // the journal page is open
    }

    /// <summary>
    /// Runs one contract: shows the dossier, applies the level's settings (wind, calm-down time),
    /// waits for the target to drop, then fills in and shows the journal page.
    /// If the target escapes, nothing fails: the town calms and his routine restarts. Only on a
    /// Focus difficulty (with its timer) does an escape or running out of time end the contract.
    /// </summary>
    [RequireComponent(typeof(ChallengeTracker))] // checks the level's optional challenges at the end
    public class MissionManager : MonoBehaviour
    {
        [SerializeField] LevelDefinition level;
        [SerializeField] DifficultyProfile difficulty;
        [SerializeField] JournalRecorder recorder;
        [SerializeField] DossierScreen dossier;
        [SerializeField] JournalScreen journal;
        [Tooltip("Real seconds between the target dropping and the journal page (after any bullet-cam).")]
        [SerializeField] float pageDelay = 2.5f;
        [Tooltip("Off for training levels: a PhaseDirector starts the contract (the target hunt) in its last phase.")]
        [SerializeField] bool contractStartsAtBegin = true;

        public static MissionManager Current { get; private set; }

        /// <summary>Raised when the journal page has been written (tests and, later, the safehouse use it).</summary>
        public static event Action<JournalPage> Completed;

        /// <summary>Raised when the dossier closes and play starts (a PhaseDirector starts phase 1 here).</summary>
        public event Action Began;

        /// <summary>Raised when the target hunt starts (at Begin, or in the last training phase).</summary>
        public event Action ContractStarted;

        /// <summary>Raised just before the page is saved and shown, so others can add notes (challenges).</summary>
        public event Action<JournalPage> Finishing;

        public MissionPhase Phase { get; private set; }
        public LevelDefinition Level => level;
        public JournalPage LastPage { get; private set; }
        public float FocusTimeLeft { get; private set; }

        /// <summary>True once the target hunt is on (from Begin, or from the last training phase).</summary>
        public bool ContractRunning { get; private set; }

        /// <summary>The difficulty for this contract: the player's choice, or this scene's fallback.</summary>
        public DifficultyProfile ActiveDifficulty => Difficulty.Current != null ? Difficulty.Current : difficulty;

        /// <summary>
        /// False for a replay of a contract whose page is already in the journal (today's daily, done
        /// once): the page still shows at the end, but isn't saved or counted again.
        /// </summary>
        public bool WritesJournal { get; set; } = true;

        /// <summary>Swap in the level data before the contract starts (the daily contract makes its own each day).</summary>
        public void UseLevel(LevelDefinition newLevel) => level = newLevel;

        /// <summary>True on Focus: the timer runs, and an escape ends the contract.</summary>
        public bool UsesFocusTimer => ActiveDifficulty != null && ActiveDifficulty.focusTimer;

        // The comic moments come along with every contract (added here, so the built scenes needn't be touched)
        void Awake()
        {
            if (!TryGetComponent<ComicDirector>(out _)) gameObject.AddComponent<ComicDirector>();
        }

        void OnEnable()
        {
            Current = this;
            Health.AnyDied += OnSomeoneDied;
            AlertManager.TargetGotAway += OnTargetGotAway;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            Health.AnyDied -= OnSomeoneDied;
            AlertManager.TargetGotAway -= OnTargetGotAway;
        }

        void Start()
        {
            ApplyLevelSettings();
            Phase = MissionPhase.Briefing;
            if (dossier != null) dossier.Show(level, Begin);
            else Begin();
        }

        void ApplyLevelSettings()
        {
            if (level == null) return;
            var wind = FindFirstObjectByType<WindManager>();
            if (wind == null) wind = new GameObject("Wind").AddComponent<WindManager>();
            float windScale = ActiveDifficulty != null ? ActiveDifficulty.windMultiplier : 1f; // Calm gentler, Focus stronger
            wind.Configure(level.windSpeed * windScale, level.windDirection, level.windGusts);

            if (AlertManager.Current != null) AlertManager.Current.CalmDownSeconds = level.calmDownSeconds;
        }

        /// <summary>Close the dossier and start watching.</summary>
        public void Begin()
        {
            if (Phase != MissionPhase.Briefing) return;
            ApplyLevelSettings(); // again: the difficulty may have been changed on the dossier
            Phase = MissionPhase.Playing;
            Began?.Invoke();
            if (contractStartsAtBegin) StartContract();
        }

        /// <summary>Start the target hunt: from now on shots count for the journal and stamps.</summary>
        public void StartContract()
        {
            if (ContractRunning || Phase != MissionPhase.Playing) return;
            ContractRunning = true;
            FocusTimeLeft = level != null ? level.focusTimerSeconds : 0f;
            if (level != null && AlertManager.Current != null) AlertManager.Current.CalmDownSeconds = level.calmDownSeconds;
            recorder.Begin();
            ContractStarted?.Invoke();
        }

        void Update()
        {
            if (!ContractRunning || Phase != MissionPhase.Playing || !UsesFocusTimer) return;
            FocusTimeLeft -= Time.deltaTime;
            if (FocusTimeLeft <= 0f) Finish();
        }

        void OnSomeoneDied(Health health, DamageInfo info)
        {
            if (ContractRunning && Phase == MissionPhase.Playing && health.TryGetComponent(out NpcBrain npc) && npc.IsTarget && AllTargetsDown)
                StartCoroutine(FinishAfterAMoment());
        }

        /// <summary>True once every target in the scene is down (one, or both on a two-target contract).</summary>
        public static bool AllTargetsDown
        {
            get
            {
                foreach (var npc in NpcBrain.All)
                    if (npc.IsTarget && !npc.GetComponent<Health>().IsDead) return false;
                return true;
            }
        }

        void OnTargetGotAway()
        {
            // On Calm and Normal his routine simply restarts; Focus ends the contract
            if (ContractRunning && Phase == MissionPhase.Playing && UsesFocusTimer) Finish();
        }

        IEnumerator FinishAfterAMoment()
        {
            var bulletCam = FindFirstObjectByType<BulletCam>();
            yield return null; // let the bullet-cam start if this shot triggers it
            while (bulletCam != null && bulletCam.IsPlaying) yield return null;
            yield return new WaitForSecondsRealtime(pageDelay);
            Finish();
        }

        void Finish()
        {
            if (Phase == MissionPhase.Complete) return;
            Phase = MissionPhase.Complete;
            LastPage = recorder.Finish(level);
            LastPage.difficulty = ActiveDifficulty != null ? ActiveDifficulty.displayName : "";
            Finishing?.Invoke(LastPage);
            if (LastPage.targetDown && level != null && !string.IsNullOrEmpty(level.closingNote))
                LastPage.notes.Add(level.closingNote); // the end of the story: Mara's last note
            if (WritesJournal)
            {
                JournalStore.Append(LastPage);
                if (LastPage.targetDown)
                {
                    SaveStore.Data.contractsFinished++;
                    SaveStore.Save();
                }
            }
            if (LastPage.targetDown)
            {
                // A story chapter finished: the next one may open (one new chapter per day)
                StoryProgress.MarkFinished(SceneManager.GetActiveScene().name, SaveStore.Data, DateTime.Now);
                SaveStore.Save();
            }
            Completed?.Invoke(LastPage);
            if (journal != null) journal.Show(LastPage, Restart);
        }

        /// <summary>Play the contract again from the dossier.</summary>
        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            Completed = null;
        }
    }
}
