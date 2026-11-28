using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// The thud of the bullet landing, heard from the rooftop a moment later (sound travels at
    /// 343 m/s, so a hit at 300 m reaches you about 0.9 s after it happens), quieter and duller the
    /// further away it is. Bodies and dummies sound different from the ground and walls.
    /// </summary>
    public class ImpactSounds : MonoBehaviour
    {
        public const float SpeedOfSound = 343f;

        [Tooltip("Volume of a hit right next to you, and of one this far away (m).")]
        [SerializeField, Range(0f, 1f)] float nearVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] float farVolume = 0.35f;
        [SerializeField] float farDistance = 400f;
        [Tooltip("How dull a hit at the far distance sounds (0 = clear, 1 = very muffled).")]
        [SerializeField, Range(0f, 1f)] float farMuffle = 0.75f;

        void OnEnable() => Projectile.Landed += OnLanded;
        void OnDisable() => Projectile.Landed -= OnLanded;

        void OnLanded(ShotReport report)
        {
            var library = SoundPlayer.Library;
            if (library == null || !report.HitSomething) return;

            var clip = SoundLibrary.Pick(report.HitPerson ? library.bodyImpacts : library.groundImpacts);
            float far = Mathf.Clamp01(report.Distance / farDistance);
            SoundPlayer.Play(clip, SoundCategory.Effects,
                volume: Mathf.Lerp(nearVolume, farVolume, far),
                delay: report.Distance / SpeedOfSound,
                muffle: Mathf.Lerp(0f, farMuffle, far),
                pitchJitter: 0.08f);
        }
    }
}
