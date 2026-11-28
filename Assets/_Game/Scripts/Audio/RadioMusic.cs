using System;
using SniperGame.Core;
using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// The safehouse radio: plays one song from the sound library's Music list on a loop, at the
    /// Music volume. NextSong() fades to the next one and remembers it in the save, so the radio
    /// is on the same song next time.
    /// </summary>
    public class RadioMusic : MonoBehaviour
    {
        [Tooltip("Leave empty to use the Music list in the sound library.")]
        [SerializeField] AudioClip[] songs = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] float volume = 1f;
        [SerializeField] float fadeSeconds = 1.5f;

        AudioSource source;
        int index;
        int pendingIndex = -1;   // the song to switch to once the fade-out is done
        float fade;              // 0 = silent, 1 = full

        public static RadioMusic Current { get; private set; }

        /// <summary>Raised when a new song starts (the radio card shows its name).</summary>
        public event Action SongChanged;

        public AudioSource Source => source;
        public int SongCount => songs.Length;

        /// <summary>A friendly name for the song playing: "catmint_looped" → "Catmint".</summary>
        public string SongName => songs.Length == 0 ? "No music" : Pretty(songs[index].name);

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        void Start()
        {
            if (songs.Length == 0 && SoundPlayer.Library != null) songs = SoundPlayer.Library.music;
            if (songs == null || songs.Length == 0) return;

            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;

            index = Mathf.Max(0, Array.FindIndex(songs, s => s != null && s.name == SaveStore.Data.radioTrack));
            Play(index);
        }

        void Update()
        {
            if (source == null) return;

            // Fade out before a change of song, then fade the new one in
            float goal = pendingIndex >= 0 ? 0f : 1f;
            fade = Mathf.MoveTowards(fade, goal, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
            if (pendingIndex >= 0 && fade <= 0f)
            {
                Play(pendingIndex);
                pendingIndex = -1;
            }
            source.volume = volume * fade * SoundPlayer.VolumeFor(SoundCategory.Music);
        }

        /// <summary>Turn the dial: +1 next song, -1 previous.</summary>
        public void NextSong(int step = 1)
        {
            if (songs.Length == 0) return;
            int from = pendingIndex >= 0 ? pendingIndex : index;
            pendingIndex = ((from + step) % songs.Length + songs.Length) % songs.Length;
            SaveStore.Data.radioTrack = songs[pendingIndex].name;
            SaveStore.Save();
            SongChanged?.Invoke();
        }

        /// <summary>The song shown on the radio card: the one coming up if the dial was just turned.</summary>
        public string ComingSongName => pendingIndex >= 0 ? Pretty(songs[pendingIndex].name) : SongName;

        void Play(int i)
        {
            index = i;
            source.clip = songs[i];
            source.Play();
        }

        static string Pretty(string fileName)
        {
            string name = fileName.Replace("_looped", "").Replace('_', ' ').Trim();
            return name.Length == 0 ? fileName : char.ToUpper(name[0]) + name.Substring(1);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
