using System;
using System.Collections.Generic;
using SniperGame.Core;
using SniperGame.NPC;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Level 1's gentle tutorial: shows a tip the first time you need each control, one at a time,
    /// and moves on as soon as you've done it (or after a few seconds for advice-only tips).
    /// Switch tips off with "Tutorial hints" in the pause menu.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        [SerializeField] HintCard card;
        [SerializeField] PhaseDirector phases;
        [SerializeField] ScopeController scope;
        [SerializeField] BreathController breath;
        [SerializeField] RifleController rifle;
        [SerializeField] BinocularsController binoculars;
        [SerializeField] VantagePointSwitcher switcher;
        [Tooltip("Every tip stays at least this long, so it can be read even if you act straight away.")]
        [SerializeField] float minimumSeconds = 1.5f;

        class Hint
        {
            public string Id;
            public string Text;
            public Func<bool> Ready;      // when it becomes useful
            public Func<bool> Done;       // the player has done it (null = advice: just times out)
            public float MaxSeconds;
            public bool Finished;
        }

        readonly List<Hint> hints = new List<Hint>();
        Hint current;
        float shownAt;

        // Things the player has done
        int shotsFired;
        int misses;
        bool zoomed;
        bool usedBinoculars;
        float startZoom;
        VantagePoint firstPoint;
        int lastPhase = -1;
        float phaseStartedAt;

        /// <summary>Id of the tip on the card ("raise", "zoom", ...), or null.</summary>
        public string CurrentHintId => current?.Id;

        int Phase => phases != null && phases.PhaseRunning ? phases.CurrentIndex : -1;

        void Awake()
        {
            hints.Add(new Hint { Id = "raise", Text = "Hold {Scope} to raise the scope.",
                Ready = () => Phase == 0, Done = () => scope.IsScoped, MaxSeconds = 60f });
            hints.Add(new Hint { Id = "zoom", Text = "{Zoom} zooms in and out. Your card shows how far away the crosshair is.",
                Ready = () => scope.IsScoped, Done = () => zoomed, MaxSeconds = 10f });
            hints.Add(new Hint { Id = "breath", Text = "Hold {HoldBreath} to hold your breath and steady the aim. The orange dots show how long you have.",
                Ready = () => scope.IsScoped, Done = () => breath.IsHolding, MaxSeconds = 15f });
            hints.Add(new Hint { Id = "fire", Text = "{Fire} to shoot.",
                Ready = () => scope.IsScoped, Done = () => shotsFired > 0, MaxSeconds = 30f });
            hints.Add(new Hint { Id = "pause", Text = "{Pause} pauses the game and opens the settings.",
                Ready = () => Phase == 0 && shotsFired > 0, MaxSeconds = 6f });
            hints.Add(new Hint { Id = "drop", Text = "Missed! Far away the bullet drops, so aim a little higher: about a head's height at 300 m.",
                Ready = () => misses > 0 && Phase <= 1, MaxSeconds = 8f });
            hints.Add(new Hint { Id = "reload", Text = "{Reload} reloads: five rounds in each magazine.",
                Ready = () => rifle.InMagazine <= 1 && !rifle.IsReloading, Done = () => rifle.IsReloading || rifle.InMagazine >= 3, MaxSeconds = 15f });
            hints.Add(new Hint { Id = "lead", Text = "Moving targets: aim a little ahead of them, in the direction they're walking.",
                Ready = () => Phase == 1, MaxSeconds = 8f });
            hints.Add(new Hint { Id = "binoculars", Text = "{Binoculars} raises the binoculars: a wider view to find Kessler.",
                Ready = () => Phase == 2, Done = () => usedBinoculars, MaxSeconds = 25f });
            hints.Add(new Hint { Id = "tag", Text = "{Fire} tags the person under the crosshair. Tagged people keep a marker, even behind walls.",
                Ready = () => binoculars.IsActive, Done = () => Taggable.AllTagged.Count > 0, MaxSeconds = 12f });
            hints.Add(new Hint { Id = "tower", Text = "{ChangePosition} moves to the water tower: a better view of the bus shelter.",
                Ready = () => Phase == 2 && Time.time - phaseStartedAt > 25f, Done = () => switcher.Current != firstPoint, MaxSeconds = 15f });
        }

        void OnEnable()
        {
            RifleController.AnyShotFired += OnShot;
            Projectile.Landed += OnLanded;
        }

        void OnDisable()
        {
            RifleController.AnyShotFired -= OnShot;
            Projectile.Landed -= OnLanded;
        }

        void Start()
        {
            startZoom = scope.SelectedScopeZoom;
            firstPoint = switcher.Current;
        }

        void OnShot(Vector3 _) => shotsFired++;

        void OnLanded(ShotReport report)
        {
            if (!report.HitPerson) misses++;
        }

        void Update()
        {
            bool enabledByPlayer = SettingsStore.Active == null || SettingsStore.Active.tutorialHints;
            if (!enabledByPlayer)
            {
                if (current != null) { card.Hide(); current = null; }
                return;
            }

            // Notice what the player has done
            if (scope.SelectedScopeZoom != startZoom) zoomed = true;
            if (binoculars.IsActive) usedBinoculars = true;
            if (Phase != lastPhase)
            {
                lastPhase = Phase;
                phaseStartedAt = Time.time;
            }

            if (current != null)
            {
                float shown = Time.time - shownAt;
                bool done = current.Done != null && current.Done();
                if ((done && shown >= minimumSeconds) || shown >= current.MaxSeconds)
                {
                    current.Finished = true;
                    current = null;
                    card.Hide();
                }
                return;
            }

            if (UiScreens.AnyOpen) return; // wait until the notes and menus are closed

            foreach (var hint in hints)
            {
                if (hint.Finished || !hint.Ready()) continue;
                if (hint.Done != null && hint.Done())
                {
                    hint.Finished = true; // already did it without being told: no need to say it
                    continue;
                }
                current = hint;
                shownAt = Time.time;
                card.Show("Tip · " + hint.Text);
                return;
            }
        }
    }
}
