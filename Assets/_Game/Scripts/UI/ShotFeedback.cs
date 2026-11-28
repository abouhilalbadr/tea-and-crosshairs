using SniperGame.Combat;
using SniperGame.Weapons;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A little note above the HUD card after each shot, such as "Head · 152 m · down" or "Miss",
    /// so you learn where your bullets go. Fades away after a few seconds.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ShotFeedback : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] float showSeconds = 2.5f;
        [SerializeField] float fadeSeconds = 0.6f;

        CanvasGroup group;
        float shownAt = float.NegativeInfinity;

        /// <summary>The last message shown (handy for tests).</summary>
        public string LastMessage { get; private set; }

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void OnEnable() => Projectile.Landed += OnLanded;
        void OnDisable() => Projectile.Landed -= OnLanded;

        void OnLanded(ShotReport report)
        {
            LastMessage = Describe(report);
            if (label != null) label.text = LastMessage;
            shownAt = Time.unscaledTime;
        }

        public static string Describe(ShotReport report)
        {
            if (!report.HitPerson) return "Miss";

            string part = report.Hitbox.Region switch
            {
                HitboxRegion.Head => "Head",
                HitboxRegion.Torso => "Body",
                _ => "Limb"
            };
            string result = report.Outcome switch
            {
                DamageOutcome.Killed => " · down",
                DamageOutcome.Wounded => " · wounded",
                _ => ""
            };
            return $"{part} · {Mathf.RoundToInt(report.Distance)} m{result}";
        }

        void Update()
        {
            float age = Time.unscaledTime - shownAt;
            group.alpha = age < showSeconds ? 1f : Mathf.Clamp01(1f - (age - showSeconds) / fadeSeconds);
        }
    }
}
