using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// A box of air with its own wind (The Dam: the canyon funnels it one way, the dam crest another).
    /// Its wind follows the level's: the same base speed times <see cref="speedFactor"/>, turned by
    /// <see cref="directionOffset"/>, with its own gusts. So difficulty scaling still applies. Bullets,
    /// flags and steam inside the box feel this wind instead. The box is centred on this object and
    /// turns with it; <see cref="size"/> is in metres.
    /// </summary>
    public class WindArea : MonoBehaviour
    {
        [SerializeField] Vector3 size = new Vector3(100f, 100f, 100f);
        [Tooltip("This area's wind speed as a share of the level's (1.5 = half as strong again).")]
        [SerializeField, Range(0f, 3f)] float speedFactor = 1f;
        [Tooltip("Degrees to turn the level's wind direction by in here.")]
        [SerializeField, Range(-180f, 180f)] float directionOffset;
        [Tooltip("How much gusts change the speed in here, as a fraction.")]
        [SerializeField, Range(0f, 1f)] float gustStrength = 0.3f;
        [Tooltip("A different number for each area, so their gusts don't rise and fall together.")]
        [SerializeField] float noiseSeed = 5f;

        /// <summary>The wind in this area right now (world space, m/s).</summary>
        public Vector3 Current { get; private set; }

        public Vector3 Size => size;

        void OnEnable()
        {
            WindManager.Register(this);
            Refresh();
        }

        void OnDisable() => WindManager.Unregister(this);

        void Update() => Refresh();

        /// <summary>True if the point is inside the box.</summary>
        public bool Contains(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(transform.rotation) * (point - transform.position);
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        void Refresh()
        {
            var level = WindManager.Active;
            if (level == null) { Current = Vector3.zero; return; }
            float t = Time.time * level.GustSpeed;
            float speed = level.BaseSpeed * speedFactor * (1f + (Mathf.PerlinNoise(t, noiseSeed) * 2f - 1f) * gustStrength);
            float angle = level.Direction + directionOffset + (Mathf.PerlinNoise(noiseSeed + 7.1f, t) * 2f - 1f) * level.DirectionWobble;
            Current = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Mathf.Max(0f, speed);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.4f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
