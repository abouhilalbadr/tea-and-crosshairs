using SniperGame.Core;
using SniperGame.Player;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// The small cream "paper note" card in the bottom-left, shown while the scope or binoculars
    /// are up: distance to whatever is under the crosshair (the rangefinder), four breath dots,
    /// and the rounds left (pips for the magazine, a number for the spares). During a reload the
    /// rounds slide back into the magazine one by one, so no text is needed.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HudCard : MonoBehaviour
    {
        [SerializeField] AimTargetProbe probe;
        [SerializeField] ScopeController scope;
        [SerializeField] BinocularsController binoculars;
        [SerializeField] BreathController breath;
        [SerializeField] RifleController rifle;

        [SerializeField] TMP_Text distanceText;
        [SerializeField] Graphic[] breathDots;
        [SerializeField] Graphic[] roundPips;
        [SerializeField] TMP_Text spareText;
        [Tooltip("\"Wind 5 m/s →\": shown on difficulties that have Wind On Hud (Calm).")]
        [SerializeField] TMP_Text windText;
        [Tooltip("The camera you aim with, to say which way the wind pushes the bullet.")]
        [SerializeField] Camera view;

        [SerializeField] Color dotFull = new Color(0.89f, 0.55f, 0.25f);   // warm orange
        [SerializeField] Color dotEmpty = new Color(0.82f, 0.76f, 0.66f);  // faded paper
        [SerializeField] Color dotWinded = new Color(0.75f, 0.42f, 0.35f); // dusty red while out of breath
        [SerializeField] Color roundColor = new Color(0.72f, 0.55f, 0.28f); // brass

        [Tooltip("Seconds between rangefinder updates (0.1 = ten times a second).")]
        [SerializeField] float distanceInterval = 0.1f;
        [SerializeField] float fadeSpeed = 8f;
        [Tooltip("Seconds a round takes to slide into place during a reload.")]
        [SerializeField] float roundSlideSeconds = 0.2f;
        [Tooltip("How far below its spot (px) a round starts its slide.")]
        [SerializeField] float roundSlideDistance = 12f;

        CanvasGroup group;
        float nextDistanceUpdate;
        int shownMetres = int.MinValue;
        Vector2[] pipHome;      // where each round pip normally sits
        float[] pipArrived;     // Time.time each pip was loaded during the current reload (-1 = not yet)

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;

            if (roundPips == null) return;
            pipHome = new Vector2[roundPips.Length];
            pipArrived = new float[roundPips.Length];
            for (int i = 0; i < roundPips.Length; i++)
            {
                pipHome[i] = roundPips[i].rectTransform.anchoredPosition;
                pipArrived[i] = -1f;
            }
        }

        void Update()
        {
            bool show = (scope != null && scope.IsScoped) || (binoculars != null && binoculars.IsActive);
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);

            if (Time.unscaledTime >= nextDistanceUpdate)
            {
                nextDistanceUpdate = Time.unscaledTime + distanceInterval;
                UpdateDistance();
                UpdateWind();
            }
            UpdateBreathDots();
            UpdateAmmo();
        }

        void UpdateDistance()
        {
            int metres = probe != null && probe.HasHit ? Mathf.RoundToInt(probe.Distance) : -1;
            if (metres == shownMetres || distanceText == null) return;
            shownMetres = metres;
            distanceText.text = metres >= 0 ? $"{metres} m" : "– m";
        }

        /// <summary>The text for the wind line: how strong, and which way it pushes the bullet across your view.</summary>
        /// <remarks>On the HUD, the wind is averaged along the shot, so a level with wind areas still shows one honest number.</remarks>
        public static string WindLine(Vector3 wind, Vector3 viewRight)
        {
            float speed = new Vector2(wind.x, wind.z).magnitude;
            if (speed < 0.3f) return "No wind";
            float across = Vector3.Dot(wind, viewRight);
            string arrow = across > 0.3f ? " →" : across < -0.3f ? " ←" : "";
            return $"Wind {speed:0.#} m/s{arrow}";
        }

        void UpdateWind()
        {
            if (windText == null) return;
            var difficulty = Difficulty.Current;
            bool show = difficulty != null && difficulty.windOnHud;
            windText.enabled = show;
            if (!show) return;
            var right = view != null ? view.transform.right : Vector3.right;
            // The wind the bullet would feel on its way to whatever is under the crosshair (it can cross two winds at the Dam)
            Vector3 from = view != null ? view.transform.position : transform.position;
            Vector3 forward = view != null ? view.transform.forward : transform.forward;
            float reach = probe != null && probe.HasHit ? probe.Distance : 400f;
            windText.text = WindLine(WindManager.AverageAlong(from, from + forward * reach), right);
        }

        void UpdateBreathDots()
        {
            if (breath == null || breathDots == null) return;
            int count = breathDots.Length;
            for (int i = 0; i < count; i++)
            {
                // Each dot covers a quarter of the breath; the one being used fades smoothly
                float fill = Mathf.Clamp01(breath.Breath01 * count - i);
                Color empty = breath.IsWinded ? dotWinded : dotEmpty;
                breathDots[i].color = Color.Lerp(empty, dotFull, fill);
            }
        }

        void UpdateAmmo()
        {
            if (rifle == null || roundPips == null) return;

            // During a reload the missing rounds slide into the magazine one by one, spread over the reload
            int filled = rifle.InMagazine;
            if (rifle.IsReloading)
            {
                int adding = rifle.RoundsAfterReload - rifle.InMagazine;
                // The last round lands a little before the reload ends, so you see it settle
                filled += Mathf.Min(adding, Mathf.FloorToInt(rifle.Reload01 * adding * 1.15f));
            }

            // Pips go pale while the bolt is cycling: "not ready yet"
            Color ready = rifle.IsCyclingBolt ? Color.Lerp(roundColor, dotEmpty, 0.55f) : roundColor;
            for (int i = 0; i < roundPips.Length; i++)
            {
                bool loading = rifle.IsReloading && i >= rifle.InMagazine;
                if (!loading) pipArrived[i] = -1f;
                else if (i < filled && pipArrived[i] < 0f) pipArrived[i] = Time.time;

                // 0 → 1 as the round slides up into place (1 for rounds that were already there)
                float slide = !loading ? 1f
                    : pipArrived[i] < 0f ? 0f
                    : Mathf.Clamp01((Time.time - pipArrived[i]) / roundSlideSeconds);
                float eased = 1f - (1f - slide) * (1f - slide);

                bool hasRound = i < filled;
                roundPips[i].color = hasRound ? Color.Lerp(dotEmpty, ready, eased) : dotEmpty;
                roundPips[i].rectTransform.anchoredPosition = pipHome[i] + Vector2.down * (hasRound ? (1f - eased) * roundSlideDistance : 0f);
            }

            if (spareText != null)
                spareText.text = rifle.EndlessSpare ? "+∞" : $"+{rifle.Spare}";
        }
    }
}
