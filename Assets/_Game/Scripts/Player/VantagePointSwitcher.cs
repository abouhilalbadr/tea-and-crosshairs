using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SniperGame.Core;
using SniperGame.UI;
using UnityEngine;

namespace SniperGame.Player
{
    /// <summary>
    /// Moves the player between vantage points with a soft fade (about 2 s in total).
    /// Tab / RB = next point, LB = previous. If the list is left empty, it uses every
    /// VantagePoint in the scene, sorted by their Order number.
    /// </summary>
    public class VantagePointSwitcher : MonoBehaviour
    {
        [SerializeField] AimController aim;
        [SerializeField] ScreenFader fader;
        [SerializeField] List<VantagePoint> points = new List<VantagePoint>();

        [Header("Fade (seconds)")]
        [SerializeField] float fadeOutSeconds = 0.7f;
        [SerializeField] float blackSeconds = 0.5f;
        [SerializeField] float fadeInSeconds = 0.8f;

        int index;

        public bool IsSwitching { get; private set; }
        public VantagePoint Current => points.Count > 0 ? points[index] : null;

        void Start()
        {
            if (points.Count == 0)
                points = FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).OrderBy(p => p.Order).ToList();

            if (points.Count > 0)
                aim.SnapTo(points[0]);
            else
                Debug.LogWarning("[VantagePointSwitcher] No VantagePoint in the scene; the view stays where the rig is.", this);
        }

        void Update()
        {
            var input = GameServices.PlayerInput;
            if (input == null || IsSwitching || points.Count < 2) return;

            int step = input.ChangePositionStep;
            if (step != 0)
                StartCoroutine(SwitchRoutine(step));
        }

        IEnumerator SwitchRoutine(int step)
        {
            IsSwitching = true;
            aim.Locked = true; // also lowers the scope and binoculars

            int next = (index + step + points.Count) % points.Count;
            if (fader != null)
            {
                fader.SetCaption(points[next].DisplayName);
                yield return fader.FadeTo(1f, fadeOutSeconds);
            }

            index = next;
            aim.SnapTo(points[index]);
            yield return new WaitForSecondsRealtime(blackSeconds);

            if (fader != null)
                yield return fader.FadeTo(0f, fadeInSeconds);

            aim.Locked = false;
            IsSwitching = false;
        }
    }
}
