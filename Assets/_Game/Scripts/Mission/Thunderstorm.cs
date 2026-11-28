using SniperGame.Audio;
using UnityEngine;

namespace SniperGame.Mission
{
    /// <summary>
    /// A storm with thunder about every 40 s (Rain District). First the lightning flashes, then the thunder
    /// rolls in a moment later; a shot fired from just before the rumble until a second after it is lost
    /// in the noise: it raises a tenth of the usual alert and nobody turns to look. Watch for the flash,
    /// then squeeze.
    /// </summary>
    public class Thunderstorm : MonoBehaviour
    {
        [Tooltip("Average seconds between thunder, and how much it varies either way.")]
        [SerializeField] float interval = 40f;
        [SerializeField] float jitter = 10f;
        [Tooltip("Seconds from the flash to the rumble.")]
        [SerializeField] float flashToRumble = 1.2f;
        [Tooltip("The shot is covered from this long before the rumble starts ...")]
        [SerializeField] float coverBefore = 0.3f;
        [Tooltip("... until this long after it.")]
        [SerializeField] float coverAfter = 1f;
        [Tooltip("Share of a gunshot's alert while the thunder covers it.")]
        [SerializeField, Range(0f, 1f)] float coveredGunshotScale = 0.1f;
        [Tooltip("The light that flashes (a directional light, dark the rest of the time).")]
        [SerializeField] Light lightning;
        [SerializeField] float flashIntensity = 2.5f;
        [SerializeField] AudioClip rumble;
        [SerializeField, Range(0f, 1f)] float rumbleVolume = 0.8f;

        float clock;
        float nextFlash;
        float flashAt = -100f;
        bool coverOn;
        System.Random random = new System.Random(606);

        /// <summary>The storm of the open scene, or null.</summary>
        public static Thunderstorm Current { get; private set; }

        /// <summary>True while thunder is covering gunshots.</summary>
        public bool IsCovering => coverOn;

        /// <summary>Seconds until the next lightning flash.</summary>
        public float SecondsToFlash => nextFlash - clock;

        float RumbleAt => flashAt + flashToRumble;

        void OnEnable()
        {
            Current = this;
            nextFlash = clock + interval * 0.5f; // the first one comes a little sooner
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            SetCover(false);
        }

        /// <summary>Flash right now (tests and the dev tools use this).</summary>
        public void FlashNow() => nextFlash = clock;

        void Update()
        {
            clock += Time.deltaTime;

            if (clock >= nextFlash)
            {
                flashAt = clock;
                nextFlash = clock + interval + ((float)random.NextDouble() * 2f - 1f) * jitter;
            }

            // Two quick flickers, then dark
            if (lightning != null)
            {
                float t = clock - flashAt;
                float flicker = t < 0.08f ? 1f : t < 0.16f ? 0.2f : t < 0.3f ? 0.8f : Mathf.Max(0f, 1f - (t - 0.3f) * 4f) * 0.3f;
                lightning.intensity = flicker * flashIntensity;
            }

            // The rumble: start the sound, and cover gunshots around it
            if (clock - Time.deltaTime < RumbleAt && clock >= RumbleAt && rumble != null)
                SoundPlayer.Play(rumble, SoundCategory.Ambience, volume: rumbleVolume, pitchJitter: 0.1f);
            SetCover(clock >= RumbleAt - coverBefore && clock <= RumbleAt + coverAfter);
        }

        void SetCover(bool on)
        {
            if (coverOn == on) return;
            coverOn = on;
            if (AlertManager.Current != null) AlertManager.Current.GunshotScale = on ? coveredGunshotScale : 1f;
        }
    }
}
