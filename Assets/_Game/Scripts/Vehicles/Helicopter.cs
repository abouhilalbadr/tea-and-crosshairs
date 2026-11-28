using SniperGame.Audio;
using SniperGame.Mission;
using UnityEngine;

namespace SniperGame.Vehicles
{
    /// <summary>
    /// The Broker's helicopter on its pad at the end of the dam (The Dam). Its rotors turn and you hear
    /// it idling across the canyon, faintly at 850 m. When the Broker gets away it lifts off, climbs and
    /// flies off down the valley until it's out of sight; once things have calmed down it's back on the
    /// pad. Follows the Ambience volume slider.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class Helicopter : MonoBehaviour
    {
        [SerializeField] Transform mainRotor;
        [SerializeField] Transform tailRotor;
        [Tooltip("Rotor turns per second while idling on the pad.")]
        [SerializeField] float idleTurns = 4f;
        [SerializeField] AudioClip idleLoop;
        [SerializeField] AudioClip takeoff;
        [Tooltip("Volume when you're this close (m), fading to Far Volume at Far Distance.")]
        [SerializeField, Range(0f, 1f)] float nearVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] float farVolume = 0.06f;
        [SerializeField] float nearDistance = 60f;
        [SerializeField] float farDistance = 900f;
        [Header("Leaving")]
        [Tooltip("Which way it flies off (flat, world space).")]
        [SerializeField] Vector3 awayDirection = Vector3.forward;
        [SerializeField] float climbHeight = 35f;
        [SerializeField] float climbSeconds = 6f;
        [SerializeField] float flySpeed = 40f;
        [Tooltip("Hidden once it's this far away (m).")]
        [SerializeField] float goneDistance = 900f;

        AudioSource source;
        Renderer[] renderers;
        Vector3 home;
        Quaternion homeRotation;
        float leftAt = -1f;

        /// <summary>True from the moment it lifts off until it's back on its pad.</summary>
        public bool IsLeaving => leftAt >= 0f;

        /// <summary>How far it has gone (m).</summary>
        public float DistanceOut => Vector3.Distance(transform.position, home);

        void Awake()
        {
            home = transform.position;
            homeRotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>(true);
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.spatialBlend = 0f; // volume follows distance below, so the faint sound still carries 850 m
            source.playOnAwake = false;
        }

        void OnEnable()
        {
            AlertManager.TargetGotAway += LiftOff;
            AlertManager.TownCalmed += ComeBack;
        }

        void OnDisable()
        {
            AlertManager.TargetGotAway -= LiftOff;
            AlertManager.TownCalmed -= ComeBack;
        }

        void Start() => PlayLoop(idleLoop);

        /// <summary>He's aboard: up and away.</summary>
        public void LiftOff()
        {
            if (IsLeaving) return;
            leftAt = Time.time;
            transform.rotation = Quaternion.LookRotation(new Vector3(awayDirection.x, 0f, awayDirection.z).normalized);
            if (takeoff != null)
            {
                source.clip = takeoff;
                source.loop = false;
                source.Play();
            }
        }

        void ComeBack()
        {
            leftAt = -1f;
            transform.SetPositionAndRotation(home, homeRotation);
            foreach (var r in renderers) r.enabled = true;
            PlayLoop(idleLoop);
        }

        void PlayLoop(AudioClip clip)
        {
            if (clip == null) return;
            source.clip = clip;
            source.loop = true;
            source.Play();
        }

        void Update()
        {
            float spin = idleTurns * 360f * Time.deltaTime * (IsLeaving ? 1.3f : 1f);
            if (mainRotor != null) mainRotor.Rotate(0f, spin, 0f, Space.Self);
            if (tailRotor != null) tailRotor.Rotate(spin * 1.5f, 0f, 0f, Space.Self);

            if (IsLeaving && DistanceOut < goneDistance)
            {
                // Climb straight up first, then off down the valley, picking up speed
                float t = Time.time - leftAt;
                float height = climbHeight * Mathf.SmoothStep(0f, 1f, t / climbSeconds);
                float forward = t > climbSeconds * 0.6f ? flySpeed * 0.5f * Mathf.Pow(t - climbSeconds * 0.6f, 2f) / climbSeconds : 0f;
                transform.position = home + Vector3.up * height + transform.forward * Mathf.Min(forward, goneDistance + 10f);
                if (DistanceOut >= goneDistance)
                    foreach (var r in renderers) r.enabled = false; // out of sight
            }

            var listener = Camera.main != null ? Camera.main.transform.position : transform.position;
            float distance = Vector3.Distance(listener, transform.position);
            float level = Mathf.Lerp(nearVolume, farVolume, Mathf.InverseLerp(nearDistance, farDistance, distance));
            if (IsLeaving && DistanceOut >= goneDistance) level = 0f;
            source.volume = level * SoundPlayer.VolumeFor(SoundCategory.Ambience);
        }
    }
}
