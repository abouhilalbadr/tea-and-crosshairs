using System;
using UnityEngine;

namespace SniperGame.Player
{
    /// <summary>How far the player may turn from a vantage point.</summary>
    [Serializable]
    public struct AimLimits
    {
        [Tooltip("Degrees you can turn left or right of the vantage point's facing. 180 = all the way round.")]
        [Range(5f, 180f)] public float yawHalfRange;
        [Tooltip("Lowest you can look, in degrees (negative = down).")]
        [Range(-89f, 0f)] public float minPitch;
        [Tooltip("Highest you can look, in degrees.")]
        [Range(0f, 89f)] public float maxPitch;

        public static AimLimits Default => new AimLimits { yawHalfRange = 70f, minPitch = -45f, maxPitch = 30f };

        /// <summary>Keeps yaw within range of <paramref name="centerYaw"/> and pitch between the limits.</summary>
        public Vector2 Clamp(float centerYaw, float yaw, float pitch)
        {
            if (yawHalfRange < 180f)
            {
                float offset = Mathf.Clamp(Mathf.DeltaAngle(centerYaw, yaw), -yawHalfRange, yawHalfRange);
                yaw = centerYaw + offset;
            }
            return new Vector2(yaw, Mathf.Clamp(pitch, minPitch, maxPitch));
        }
    }

    /// <summary>
    /// A spot the player can shoot from. Place it where the eyes should be, facing the
    /// middle of the view. Points are visited in <see cref="order"/> (Tab / RB = next, LB = previous).
    /// </summary>
    public class VantagePoint : MonoBehaviour
    {
        [SerializeField] string displayName = "Rooftop";
        [SerializeField] int order;
        [SerializeField] AimLimits limits = AimLimits.Default;

        public string DisplayName => displayName;
        public int Order => order;
        public AimLimits Limits => limits;

        /// <summary>The yaw the limits are centred on (the way this point faces).</summary>
        public float CenterYaw => transform.eulerAngles.y;

        /// <summary>The pitch the view starts at when arriving (from this point's own tilt).</summary>
        public float StartPitch => -Mathf.DeltaAngle(0f, transform.eulerAngles.x);

        void OnDrawGizmos()
        {
            // An eye marker plus lines showing the left/right turn limits
            Gizmos.color = new Color(0.89f, 0.63f, 0.31f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Vector3 left = Quaternion.Euler(0f, CenterYaw - limits.yawHalfRange, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, CenterYaw + limits.yawHalfRange, 0f) * Vector3.forward;
            Gizmos.DrawLine(transform.position, transform.position + left * 6f);
            Gizmos.DrawLine(transform.position, transform.position + right * 6f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 10f);
        }
    }
}
