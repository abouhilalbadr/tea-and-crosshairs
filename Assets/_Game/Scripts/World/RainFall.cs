using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.World
{
    /// <summary>
    /// Rain around wherever you're looking from: a box of falling streaks that follows the camera (so it
    /// rains at every position without filling the whole level with particles), slanted by the wind.
    /// Needs a ParticleSystem on the same object (set up by the level builder).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class RainFall : MonoBehaviour
    {
        [Tooltip("How far above the camera the rain starts (m).")]
        [SerializeField] float height = 12f;
        [Tooltip("How fast the drops fall (m/s).")]
        [SerializeField] float fallSpeed = 9f;

        ParticleSystem rain;
        Camera view;

        public ParticleSystem Particles => rain;

        void Awake() => rain = GetComponent<ParticleSystem>();

        void LateUpdate()
        {
            if (view == null || !view.isActiveAndEnabled) view = Camera.main;
            if (view == null) return;
            transform.position = view.transform.position + Vector3.up * height;

            // Drops fall straight down, pushed sideways by the wind
            var velocity = rain.velocityOverLifetime;
            Vector3 wind = WindManager.Sample(transform.position);
            velocity.x = new ParticleSystem.MinMaxCurve(wind.x);
            velocity.y = new ParticleSystem.MinMaxCurve(-fallSpeed);
            velocity.z = new ParticleSystem.MinMaxCurve(wind.z);
        }
    }
}
