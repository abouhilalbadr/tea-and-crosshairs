using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// Every sound the game plays, in one asset (Assets/_Game/Audio/SoundLibrary). To swap a placeholder
    /// for a better sound, drop the new clip into the slot in the Inspector. Empty slots are simply silent.
    /// Slots with a list pick one at random each time, so repeated sounds don't feel robotic.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        [Header("Rifle")]
        public AudioClip[] shots = new AudioClip[0];
        [Tooltip("The shot rolling back off the buildings, played a moment after the shot, softer and duller.")]
        public AudioClip echo;
        public AudioClip bolt;
        public AudioClip reload;

        [Header("Impacts (heard a moment later: sound travels at 343 m/s)")]
        public AudioClip[] bodyImpacts = new AudioClip[0];
        public AudioClip[] groundImpacts = new AudioClip[0];

        [Header("Bullet cam")]
        [Tooltip("Rushing air as the camera rides with the bullet (made in code: SynthSounds).")]
        public AudioClip bulletWhoosh;

        [Header("World")]
        [Tooltip("A window pane shattering (heard a moment later, like impacts).")]
        public AudioClip glassBreak;
        [Tooltip("Guests applauding after the toast (Grand Hotel).")]
        public AudioClip applause;

        [Header("Comic moments (made in code: SynthSounds)")]
        [Tooltip("A startled clatter of wings.")]
        public AudioClip pigeonFlutter;
        [Tooltip("An indignant coo.")]
        public AudioClip pigeonCoo;

        [Header("Breath")]
        public AudioClip breathIn;
        public AudioClip breathOut;

        [Header("Menus and binoculars")]
        public AudioClip click;
        public AudioClip page;
        public AudioClip tag;

        [Header("Ambience")]
        public AudioClip townAmbience;

        [Header("Music (the safehouse radio plays these, one at a time)")]
        public AudioClip[] music = new AudioClip[0];

        /// <summary>A random clip from a list (null if the list is empty).</summary>
        public static AudioClip Pick(AudioClip[] clips) =>
            clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
    }
}
