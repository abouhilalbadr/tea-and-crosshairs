using SniperGame.NPC;
using SniperGame.UI;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// The glint of your scope: keep the scope on a guard who is facing you, within 150 m, for 3 s and he
    /// catches the reflection (the alert jumps and he looks your way). Halfway there a gentle tip warns
    /// you, so you can look away in time. Lives on the player rig.
    /// </summary>
    public class ScopeGlint : MonoBehaviour
    {
        [SerializeField] ScopeController scope;
        [Tooltip("The camera you aim with.")]
        [SerializeField] Camera view;
        [Tooltip("The tip card used for the warning.")]
        [SerializeField] HintCard hint;
        [SerializeField] float range = 150f;
        [SerializeField] float secondsToCatch = 3f;
        [SerializeField] float warnAfter = 1.5f;
        [Tooltip("How close to the crosshair counts as \"on him\", in metres around his body.")]
        [SerializeField] float onHimRadius = 1.5f;

        Guard watched;
        float seconds;
        bool warned;
        float hideTipAt = -1f;

        /// <summary>The guard you're holding the scope on, and for how long (for tests).</summary>
        public Guard Watched => watched;
        public float Seconds => seconds;

        void Update()
        {
            if (hideTipAt > 0f && Time.time >= hideTipAt)
            {
                hideTipAt = -1f;
                if (hint != null) hint.Hide();
            }

            var guard = scope != null && scope.IsScoped && !UiScreens.AnyOpen && view != null ? GuardOnCrosshair() : null;
            if (guard != watched)
            {
                Reset();
                watched = guard;
            }
            if (watched == null) return;

            seconds += Time.deltaTime;
            if (!warned && seconds >= warnAfter)
            {
                warned = true;
                if (hint != null) hint.Show("Careful · the guard can see the glint of your scope");
            }
            if (seconds >= secondsToCatch)
            {
                watched.CatchGlint(view.transform.position);
                if (hint != null) hint.Show("The guard spotted the glint of your scope");
                hideTipAt = Time.time + 3f;
                warned = false;
                watched = null;
                seconds = 0f;
            }
        }

        void Reset()
        {
            if (warned && hint != null && hideTipAt < 0f) hint.Hide();
            warned = false;
            seconds = 0f;
            watched = null;
        }

        /// <summary>A guard (who hasn't noticed you yet) under the crosshair, close enough, and able to see you.</summary>
        Guard GuardOnCrosshair()
        {
            Vector3 eye = view.transform.position;
            Vector3 forward = view.transform.forward;
            foreach (var guard in Guard.All)
            {
                if (guard.Alerted) continue;
                Vector3 toHim = guard.Brain.BodyCentre - eye;
                float distance = toHim.magnitude;
                if (distance > range || distance < 1f) continue;
                float allowed = Mathf.Atan2(onHimRadius, distance) * Mathf.Rad2Deg;
                if (Vector3.Angle(forward, toHim) > allowed) continue;
                if (guard.CouldSee(eye, range)) return guard;
            }
            return null;
        }
    }
}
