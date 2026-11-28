using System;
using System.Collections;
using System.Linq;
using SniperGame.Combat;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>One step of a training level, introduced by a note from Mara.</summary>
    [Serializable]
    public class TrainingPhase
    {
        public string title = "Phase 1 · Still targets";
        [TextArea(3, 8)] public string note = "";
        [Tooltip("Switched on when this phase starts and off when the next one starts (dummies, rails, people).")]
        public GameObject[] objects = new GameObject[0];
        [Tooltip("Dummies that must all be down to finish the phase. Leave empty for the contract phase.")]
        public Health[] targets = new Health[0];
        [Tooltip("The real contract: the alert switches on and the target hunt begins (journal and stamps count from here).")]
        public bool isContract;
    }

    /// <summary>
    /// Runs a training level in phases (Level 1: still dummies, moving dummies, then the final exam).
    /// Each phase opens with Mara's note; the rifle is restocked; the phase ends when all its dummies
    /// are down. The last phase starts the contract on the MissionManager. Also notes the level's
    /// challenges on the journal page.
    /// </summary>
    public class PhaseDirector : MonoBehaviour
    {
        [SerializeField] MissionManager mission;
        [SerializeField] NoteScreen notes;
        [Tooltip("Switched on only for the contract phase (no alert while practising on dummies).")]
        [SerializeField] AlertManager alert;
        [SerializeField] RifleController rifle;
        [SerializeField] TrainingPhase[] phases = new TrainingPhase[0];
        [Tooltip("Real seconds to watch the last dummy drop before the next note.")]
        [SerializeField] float pauseBetweenPhases = 1.5f;

        int index = -1;
        int shotsThisPhase;
        bool firstPhaseWithoutMiss;

        /// <summary>The phase being played (0 = first), or -1 before the first note.</summary>
        public int CurrentIndex => index;
        public TrainingPhase Current => index >= 0 && index < phases.Length ? phases[index] : null;
        public int PhaseCount => phases.Length;

        /// <summary>True while a phase is being played (not during its note or the pause after it).</summary>
        public bool PhaseRunning { get; private set; }

        void Awake()
        {
            foreach (var phase in phases)
                foreach (var go in phase.objects)
                    if (go != null) go.SetActive(false);
            if (alert != null) alert.enabled = false;
        }

        void OnEnable()
        {
            mission.Began += StartNextPhase;
            RifleController.AnyShotFired += CountShot;
        }

        void OnDisable()
        {
            mission.Began -= StartNextPhase;
            RifleController.AnyShotFired -= CountShot;
        }

        void CountShot(Vector3 _)
        {
            if (PhaseRunning) shotsThisPhase++;
        }

        void StartNextPhase()
        {
            if (index + 1 >= phases.Length) return;
            index++;
            var phase = phases[index];
            if (notes != null) notes.Show(phase.title, phase.note, () => BeginPhase(phase));
            else BeginPhase(phase);
        }

        void BeginPhase(TrainingPhase phase)
        {
            // Clear away the previous phase's dummies and bring in this one's
            if (index > 0)
                foreach (var go in phases[index - 1].objects)
                    if (go != null) go.SetActive(false);
            foreach (var go in phase.objects)
                if (go != null) go.SetActive(true);

            if (rifle != null) rifle.Restock();
            shotsThisPhase = 0;
            PhaseRunning = true;

            if (phase.isContract)
            {
                if (alert != null) alert.enabled = true;
                mission.StartContract();
            }
        }

        void Update()
        {
            var phase = Current;
            if (!PhaseRunning || phase == null) return;

            // Never get stuck without rounds while practising
            if (!phase.isContract && rifle != null && rifle.InMagazine == 0 && rifle.Spare == 0 && !rifle.IsReloading)
                rifle.Restock();

            if (phase.isContract || phase.targets.Length == 0) return;
            if (phase.targets.All(t => t == null || t.IsDead))
            {
                PhaseRunning = false;
                if (index == 0) firstPhaseWithoutMiss = shotsThisPhase <= phase.targets.Length;
                StartCoroutine(NextAfterAPause());
            }
        }

        IEnumerator NextAfterAPause()
        {
            var bulletCam = FindFirstObjectByType<BulletCam>();
            yield return null;
            while (bulletCam != null && bulletCam.IsPlaying) yield return null;
            yield return new WaitForSecondsRealtime(pauseBetweenPhases);
            StartNextPhase();
        }

        /// <summary>Phase 1 was cleared without a single miss (the Level 1 challenge; the ChallengeTracker reads it).</summary>
        public bool FirstPhaseWithoutMiss => firstPhaseWithoutMiss;
    }
}
