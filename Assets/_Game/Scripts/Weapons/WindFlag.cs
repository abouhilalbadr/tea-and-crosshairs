using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>
    /// A flag (or a pennant, a windsock) that shows the wind: it turns to point downwind, hangs limp
    /// in still air and stands out straight in a strong wind, fluttering with the gusts.
    /// Put it on the flag's pivot (where it meets the pole); the cloth hangs along its local +X.
    /// </summary>
    public class WindFlag : MonoBehaviour
    {
        [Tooltip("Wind speed (m/s) at which the flag stands out straight.")]
        [SerializeField] float fullAt = 7f;
        [Tooltip("How much it flutters, in degrees.")]
        [SerializeField] float flutter = 6f;
        [Tooltip("How quickly it follows the wind.")]
        [SerializeField] float follow = 3f;

        float yaw;
        float lift;   // 0 = hanging down, 1 = straight out
        float seed;

        /// <summary>How far it stands out (0 limp, 1 straight), for tests.</summary>
        public float Lift => lift;

        /// <summary>Which way it points (compass degrees, 0 = +Z), for tests.</summary>
        public float Yaw => yaw;

        void Start()
        {
            seed = Random.value * 100f;
            Snap();
        }

        void Snap()
        {
            var wind = WindManager.Sample(transform.position);
            float speed = new Vector2(wind.x, wind.z).magnitude;
            if (speed > 0.05f) yaw = Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg;
            lift = LiftFor(speed);
            Pose(0f);
        }

        /// <summary>How far a flag stands out at this wind speed: even a light breeze lifts it a little.</summary>
        float LiftFor(float speed) => Mathf.Sqrt(Mathf.Clamp01(speed / fullAt));

        void Update()
        {
            var wind = WindManager.Sample(transform.position);
            float speed = new Vector2(wind.x, wind.z).magnitude;
            float k = 1f - Mathf.Exp(-follow * Time.deltaTime);
            if (speed > 0.05f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg, k);
            lift = Mathf.Lerp(lift, LiftFor(speed), k);
            Pose(Mathf.Sin(Time.time * (4f + 6f * lift) + seed) * flutter * Mathf.Clamp01(speed / 2f));
        }

        void Pose(float wobble)
        {
            // Local +X points downwind once turned by the yaw (minus 90°, as +X is 90° from +Z);
            // then it droops: 80° down when limp, level when the wind is strong
            float droop = Mathf.Lerp(80f, 0f, lift);
            transform.rotation = Quaternion.Euler(0f, yaw - 90f + wobble, -droop);
        }
    }
}
