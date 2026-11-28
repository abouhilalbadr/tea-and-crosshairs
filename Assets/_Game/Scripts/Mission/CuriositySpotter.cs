using System;
using SniperGame.Core;
using SniperGame.Player;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// Spots curiosities: while the scope or the binoculars are up, keeping the crosshair on one
    /// for about 1.5 s finds it. It's saved straight away, gets a journal page, and the Found event
    /// lets the note card and the chime react. Walls in the way block the view. Lives on the player rig.
    /// </summary>
    public class CuriositySpotter : MonoBehaviour
    {
        [SerializeField] ScopeController scope;
        [SerializeField] BinocularsController binoculars;
        [Tooltip("The camera the player looks through (the aim direction).")]
        [SerializeField] Camera view;
        [Tooltip("Seconds of looking needed to spot one.")]
        [SerializeField] float lookSeconds = 1.5f;

        Curiosity watching;
        float watched;
        Curiosity[] curiosities = new Curiosity[0]; // the ones in this level, found once: they never move

        void Start() => curiosities = FindObjectsByType<Curiosity>(FindObjectsSortMode.None);

        /// <summary>Raised when a curiosity is spotted for the first time.</summary>
        public static event Action<Curiosity> Found;

        /// <summary>The curiosity being looked at right now (null if none), and for how long.</summary>
        public Curiosity Watching => watching;
        public float WatchedSeconds => watched;

        public static bool IsFound(string id) => SaveStore.Data.curiositiesFound.Contains(id);

        void Update()
        {
            bool viewing = (scope != null && scope.IsScoped) || (binoculars != null && binoculars.IsActive);
            var looked = viewing && !UiScreens.AnyOpen && view != null ? LookedAt(view.transform.position, view.transform.forward) : null;

            if (looked != watching)
            {
                watching = looked;
                watched = 0f;
            }
            if (watching == null) return;

            watched += Time.deltaTime;
            if (watched >= lookSeconds) Spot(watching);
        }

        /// <summary>The not-yet-found curiosity under the crosshair, if one is in plain view.</summary>
        Curiosity LookedAt(Vector3 eye, Vector3 forward)
        {
            Curiosity best = null;
            float bestAngle = float.MaxValue;
            foreach (var c in curiosities)
            {
                if (IsFound(c.Id)) continue;
                Vector3 toIt = c.Centre - eye;
                float distance = toIt.magnitude;
                if (distance < 1f) continue;
                float angle = Vector3.Angle(forward, toIt);
                float allowed = Mathf.Atan2(c.Radius, distance) * Mathf.Rad2Deg; // how big it looks from here
                if (angle > allowed || angle >= bestAngle) continue;

                // A wall or roof in the way hides it (the curiosity's own shapes don't count)
                if (Physics.Raycast(eye, toIt / distance, out var hit, distance - c.Radius, SniperGame.Combat.GlassPane.SeeThroughMask, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(c.transform)) continue;

                best = c;
                bestAngle = angle;
            }
            return best;
        }

        void Spot(Curiosity curiosity)
        {
            watching = null;
            watched = 0f;
            if (IsFound(curiosity.Id)) return;
            SaveStore.Data.curiositiesFound.Add(curiosity.Id);
            SaveStore.Data.curiosityDates.Add(DateTime.Now.ToString("ddd d MMM yyyy"));
            SaveStore.Save();
            Found?.Invoke(curiosity);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Found = null;
    }
}
