using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Audio
{
    /// <summary>
    /// The rifle's sounds: the crack of the shot, its echo rolling back off the buildings a moment
    /// later (softer and duller; each place can set its own with PlaceAcoustics), the bolt being worked, and the reload.
    /// </summary>
    public class RifleSounds : MonoBehaviour
    {
        [SerializeField] RifleController rifle;

        [Header("Shot")]
        [SerializeField, Range(0f, 1f)] float shotVolume = 0.9f;

        [Header("Echo")]
        [SerializeField, Range(0f, 1f)] float echoVolume = 0.45f;
        [Tooltip("Seconds after the shot before the echo returns.")]
        [SerializeField] float echoDelay = 0.35f;
        [SerializeField, Range(0f, 1f)] float echoMuffle = 0.6f;

        [Header("Bolt and reload")]
        [Tooltip("Seconds after the shot before the bolt is worked.")]
        [SerializeField] float boltDelay = 0.45f;
        [SerializeField, Range(0f, 1f)] float boltVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] float reloadVolume = 0.7f;

        void OnEnable()
        {
            rifle.Fired += OnFired;
            rifle.ReloadStarted += OnReload;
        }

        void OnDisable()
        {
            rifle.Fired -= OnFired;
            rifle.ReloadStarted -= OnReload;
        }

        void OnFired(ShotLaunch _)
        {
            var library = SoundPlayer.Library;
            if (library == null) return;
            SoundPlayer.Play(SoundLibrary.Pick(library.shots), SoundCategory.Effects, shotVolume, pitchJitter: 0.03f);
            var place = PlaceAcoustics.Current; // this place's echo, if it has its own
            SoundPlayer.Play(library.echo, SoundCategory.Effects,
                place != null ? place.echoVolume : echoVolume,
                place != null ? place.echoDelay : echoDelay,
                place != null ? place.echoMuffle : echoMuffle, 0.06f);
            SoundPlayer.Play(library.bolt, SoundCategory.Effects, boltVolume, boltDelay);
        }

        void OnReload()
        {
            var library = SoundPlayer.Library;
            if (library != null) SoundPlayer.Play(library.reload, SoundCategory.Effects, reloadVolume);
        }
    }
}
