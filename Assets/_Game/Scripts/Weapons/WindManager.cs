using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// The level's wind. One per scene; bullets ask it for the wind wherever they are.
    /// Speed wanders gently around the base value (gusts) and the direction wobbles a little.
    /// No WindManager in the scene = still air (Level 1). WindAreas give parts of a level their own wind.
    /// </summary>
    public class WindManager : MonoBehaviour
    {
        [Tooltip("Average wind speed in m/s. 0 = still air.")]
        [SerializeField, Range(0f, 12f)] float baseSpeed;
        [Tooltip("Compass direction the wind blows TOWARDS, in degrees (0 = along +Z, 90 = along +X).")]
        [SerializeField, Range(0f, 360f)] float direction = 90f;
        [Tooltip("How much gusts change the speed, as a fraction of the base speed.")]
        [SerializeField, Range(0f, 1f)] float gustStrength = 0.3f;
        [Tooltip("How quickly gusts come and go. Lower = slower changes.")]
        [SerializeField, Range(0.01f, 1f)] float gustSpeed = 0.1f;
        [Tooltip("How far the direction swings either way, in degrees.")]
        [SerializeField, Range(0f, 45f)] float directionWobble = 8f;

        static WindManager active;
        static readonly System.Collections.Generic.List<WindArea> areas = new System.Collections.Generic.List<WindArea>();

        /// <summary>The wind right now (world space, m/s), outside any wind area.</summary>
        public Vector3 Current { get; private set; }

        /// <summary>The level's wind before gusts (wind areas scale and turn it).</summary>
        public float BaseSpeed => baseSpeed;
        public float Direction => direction;
        public float GustSpeed => gustSpeed;
        public float DirectionWobble => directionWobble;

        /// <summary>The wind manager of the open scene, or null.</summary>
        public static WindManager Active => active;

        /// <summary>Wind at a position: a wind area's own wind if the point is inside one (The Dam), else the level's.</summary>
        public static Vector3 Sample(Vector3 position)
        {
            if (active == null) return Vector3.zero;
            foreach (var area in areas)
                if (area.Contains(position)) return area.Current;
            return active.Current;
        }

        /// <summary>The average wind along a line (what a bullet flying it would feel), from a few samples.</summary>
        public static Vector3 AverageAlong(Vector3 from, Vector3 to, int samples = 16)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < samples; i++)
                sum += Sample(Vector3.Lerp(from, to, (i + 0.5f) / samples));
            return sum / samples;
        }

        internal static void Register(WindArea area) { if (!areas.Contains(area)) areas.Add(area); }
        internal static void Unregister(WindArea area) => areas.Remove(area);

        void OnEnable()
        {
            active = this;
            Refresh();
        }

        /// <summary>Set the wind from the level's settings.</summary>
        public void Configure(float speed, float towardsDegrees, float gusts)
        {
            baseSpeed = Mathf.Max(0f, speed);
            direction = towardsDegrees;
            gustStrength = Mathf.Clamp01(gusts);
            Refresh();
        }

        void OnDisable()
        {
            if (active == this) active = null;
        }

        void Update() => Refresh();

        void Refresh()
        {
            float t = Time.time * gustSpeed;
            float speed = baseSpeed * (1f + (Mathf.PerlinNoise(t, 3.7f) * 2f - 1f) * gustStrength);
            float angle = direction + (Mathf.PerlinNoise(11.3f, t) * 2f - 1f) * directionWobble;
            Current = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Mathf.Max(0f, speed);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            active = null;
            areas.Clear();
        }
    }
}
