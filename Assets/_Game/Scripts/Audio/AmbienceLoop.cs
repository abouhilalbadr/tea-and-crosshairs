using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// The town's background sound (birds, a breeze, distant street life), looping softly. Recordings
    /// that weren't made to loop are crossfaded into themselves, so there's never a jump at the end.
    /// Follows the Ambience volume slider live and fades in at the start.
    /// </summary>
    public class AmbienceLoop : MonoBehaviour
    {
        [Tooltip("Leave empty to use the town ambience from the sound library.")]
        [SerializeField] AudioClip clip;
        [SerializeField, Range(0f, 1f)] float volume = 0.8f;
        [SerializeField] float fadeInSeconds = 2f;
        [Tooltip("How long the end of the recording overlaps with its start.")]
        [SerializeField] float crossfadeSeconds = 4f;

        AudioSource a, b;   // two players take turns, overlapping at the seam
        AudioSource current;
        float fadeIn;

        void Start()
        {
            if (clip == null && SoundPlayer.Library != null) clip = SoundPlayer.Library.townAmbience;
            if (clip == null) return;

            a = MakeSource();
            b = MakeSource();
            current = a;
            current.Play();
        }

        AudioSource MakeSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = false;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        void Update()
        {
            if (current == null) return;
            fadeIn = Mathf.MoveTowards(fadeIn, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInSeconds));
            float level = volume * fadeIn * SoundPlayer.VolumeFor(SoundCategory.Ambience);

            float fade = Mathf.Min(crossfadeSeconds, clip.length * 0.25f);
            float left = clip.length - current.time;
            var other = current == a ? b : a;

            // Near the end, start the other player from the beginning and blend across
            if (current.isPlaying && left <= fade && !other.isPlaying)
                other.Play();

            if (other.isPlaying)
            {
                float t = Mathf.Clamp01(1f - left / fade);
                current.volume = level * Mathf.Cos(t * Mathf.PI * 0.5f);   // equal-power crossfade
                other.volume = level * Mathf.Sin(t * Mathf.PI * 0.5f);
                if (!current.isPlaying || t >= 1f)
                {
                    current.Stop();
                    current = other;
                }
            }
            else
            {
                current.volume = level;
            }
        }
    }
}
