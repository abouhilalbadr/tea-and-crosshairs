using SniperGame.Audio;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// The convoy's engines, heard faintly across the valley: louder the closer you are, silent while it
    /// stands at a stop, and pitched up a little with speed. Follows the Ambience volume slider.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class EngineSound : MonoBehaviour
    {
        [SerializeField] Convoy convoy;
        [SerializeField] AudioClip clip;
        [Tooltip("Volume when you're this close (m), fading to Far Volume at Far Distance.")]
        [SerializeField, Range(0f, 1f)] float nearVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] float farVolume = 0.08f;
        [SerializeField] float nearDistance = 100f;
        [SerializeField] float farDistance = 600f;
        [Tooltip("Speed at which the engine sounds 'normal' (m/s).")]
        [SerializeField] float cruiseSpeed = 11f;

        AudioSource source;
        float level;

        void Start()
        {
            source = GetComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            if (clip != null) source.Play();
        }

        void Update()
        {
            if (source == null || convoy == null || convoy.Vehicles.Count == 0) return;
            var listener = Camera.main != null ? Camera.main.transform.position : transform.position;
            float distance = Vector3.Distance(listener, convoy.Vehicles[0].transform.position);
            float byDistance = Mathf.Lerp(nearVolume, farVolume, Mathf.InverseLerp(nearDistance, farDistance, distance));
            float bySpeed = convoy.IsGone ? 0f : Mathf.Clamp01(convoy.Speed / 3f);
            level = Mathf.MoveTowards(level, byDistance * bySpeed, Time.deltaTime);
            source.volume = level * SoundPlayer.VolumeFor(SoundCategory.Ambience);
            source.pitch = 0.85f + 0.3f * Mathf.Clamp01(convoy.Speed / cruiseSpeed);
        }
    }
}
