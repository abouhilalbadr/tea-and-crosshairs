using SniperGame.Core;
using UnityEngine;

namespace SniperGame.Audio
{
    public enum SoundCategory
    {
        Effects,   // rifle, impacts, breath
        Ambience,  // the town in the background
        Menu,      // clicks and pages: still heard while the game is paused
        Music      // the safehouse radio
    }

    /// <summary>
    /// Plays one-shot sounds through a small set of reusable audio sources, at the player's volume
    /// settings (master × category). Sounds can be delayed (distant impacts) and muffled (a low-pass
    /// filter for echoes and far-away thuds). One per scene; it lives on the player rig.
    /// </summary>
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] SoundLibrary library;
        [Tooltip("How many sounds can play at the same time.")]
        [SerializeField] int voices = 12;

        AudioSource[] sources;
        AudioLowPassFilter[] filters;
        int next;

        public static SoundPlayer Current { get; private set; }

        /// <summary>The sound library of the open scene (null if there's no SoundPlayer).</summary>
        public static SoundLibrary Library => Current != null ? Current.library : null;

        void Awake()
        {
            sources = new AudioSource[voices];
            filters = new AudioLowPassFilter[voices];
            for (int i = 0; i < voices; i++)
            {
                var voice = new GameObject($"Voice {i + 1}");
                voice.transform.SetParent(transform, false);
                sources[i] = voice.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f; // heard "in the head": the player is the shooter and the listener
                filters[i] = voice.AddComponent<AudioLowPassFilter>();
            }
        }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>The player's volume for a category (master × category), 0–1.</summary>
        public static float VolumeFor(SoundCategory category)
        {
            var s = SettingsStore.Active;
            if (s == null) return category == SoundCategory.Ambience ? 0.48f : category == SoundCategory.Music ? 0.4f : 0.8f;
            float part = category switch
            {
                SoundCategory.Ambience => s.ambienceVolume,
                SoundCategory.Music => s.musicVolume,
                _ => s.effectsVolume
            };
            return s.masterVolume * part;
        }

        /// <summary>
        /// Play a clip. <paramref name="delay"/> is in real seconds; <paramref name="muffle"/> 0 = clear,
        /// 1 = very dull (far away); <paramref name="pitchJitter"/> varies the pitch a little each time.
        /// Does nothing if there's no SoundPlayer or the clip is empty.
        /// </summary>
        public static void Play(AudioClip clip, SoundCategory category, float volume = 1f,
            float delay = 0f, float muffle = 0f, float pitchJitter = 0.04f)
        {
            if (Current == null || clip == null) return;
            Current.PlayOn(clip, category, volume, delay, muffle, pitchJitter);
        }

        void PlayOn(AudioClip clip, SoundCategory category, float volume, float delay, float muffle, float pitchJitter)
        {
            // Round-robin: the oldest voice is reused when all are busy
            int i = next;
            next = (next + 1) % sources.Length;

            var source = sources[i];
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume) * VolumeFor(category);
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.ignoreListenerPause = category == SoundCategory.Menu;
            filters[i].cutoffFrequency = Mathf.Lerp(22000f, 900f, Mathf.Clamp01(muffle));

            if (delay > 0f) source.PlayDelayed(delay);
            else source.Play();
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
