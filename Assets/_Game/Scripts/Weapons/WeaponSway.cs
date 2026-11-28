using SniperGame.Core;
using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// A slow, gentle wobble of the view (about ±0.6 mil), like a rifle resting on breathing shoulders.
    /// Put it on the camera (a child of the rig). Holding breath calms it; running out of breath makes it bigger.
    /// Also plays the small upward recoil kick after each shot.
    /// </summary>
    [DefaultExecutionOrder(-3)] // after BreathController
    public class WeaponSway : MonoBehaviour
    {
        [SerializeField] BreathController breath;

        [Tooltip("Sway size in mils (1 mil = 1 m at 1000 m).")]
        [SerializeField] float amplitudeMils = 0.6f;
        [Tooltip("How fast the sway drifts. Lower = lazier.")]
        [SerializeField] float speed = 0.35f;
        [Tooltip("How quickly the sway grows or calms when breath changes.")]
        [SerializeField] float multiplierSharpness = 5f;

        [Header("Recoil")]
        [Tooltip("How far the view jumps up after a shot, in mils.")]
        [SerializeField] float kickMils = 8f;
        [Tooltip("How quickly the view settles back after the kick.")]
        [SerializeField] float kickRecovery = 6f;

        float multiplier = 1f;
        Vector2 seed;
        Vector2 kick;

        /// <summary>The current sway offset in mils (x = right, y = up), recoil included.</summary>
        public Vector2 OffsetMils { get; private set; }

        void Awake() => seed = new Vector2(Random.value * 100f, Random.value * 100f);

        /// <summary>Jolt the view up a little (called by the rifle when it fires).</summary>
        public void Kick() => kick += new Vector2(Random.Range(-0.15f, 0.15f) * kickMils, kickMils);

        void Update()
        {
            float target = breath != null ? breath.SwayMultiplier : 1f;
            multiplier = Mathf.Lerp(multiplier, target, 1f - Mathf.Exp(-multiplierSharpness * Time.deltaTime));
            kick = Vector2.Lerp(kick, Vector2.zero, 1f - Mathf.Exp(-kickRecovery * Time.deltaTime));

            // Two Perlin noise channels; PerlinNoise gives roughly 0..1, so remap to -1..1
            float t = Time.time * speed;
            float x = Mathf.PerlinNoise(seed.x, t) * 2f - 1f;
            float y = Mathf.PerlinNoise(t, seed.y) * 2f - 1f;

            // Calm sways less, Focus more
            float difficultyScale = Difficulty.Current != null ? Difficulty.Current.swayMultiplier : 1f;
            OffsetMils = new Vector2(x, y) * (amplitudeMils * multiplier * difficultyScale) + kick;
            Vector2 degrees = OffsetMils * ScopeMath.MilToDegrees;
            transform.localRotation = Quaternion.Euler(-degrees.y, degrees.x, 0f);
        }
    }
}
