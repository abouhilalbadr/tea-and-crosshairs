using SniperGame.Core;
using SniperGame.Input;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Player
{
    /// <summary>
    /// Turns the player's view with the look input, inside the current vantage point's limits.
    /// Sits on the player rig root; the camera is a child (WeaponSway wobbles the camera on top).
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class AimController : MonoBehaviour
    {
        [SerializeField] ScopeController scope;
        [SerializeField] AimTargetProbe probe;

        float yaw, pitch;
        VantagePoint current;

        /// <summary>When true, look input is ignored (while fading between vantage points).</summary>
        public bool Locked { get; set; }

        public VantagePoint CurrentPoint => current;
        public float Yaw => yaw;
        public float Pitch => pitch;

        /// <summary>Degrees turned last frame (for the debug overlay).</summary>
        public Vector2 LastLookDegrees { get; private set; }

        void Start()
        {
            // Without a vantage point, start from wherever the rig was placed
            if (current == null)
            {
                yaw = transform.eulerAngles.y;
                pitch = -Mathf.DeltaAngle(0f, transform.eulerAngles.x);
            }
        }

        /// <summary>Moves the rig to a vantage point and faces its default direction.</summary>
        public void SnapTo(VantagePoint point)
        {
            current = point;
            yaw = point.CenterYaw;
            pitch = point.StartPitch;
            transform.SetPositionAndRotation(point.transform.position, Quaternion.Euler(-pitch, yaw, 0f));
        }

        /// <summary>Points the view straight at a spot in the world (still inside the limits).</summary>
        public void LookAt(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
        }

        void Update()
        {
            var input = GameServices.PlayerInput;
            LastLookDegrees = Vector2.zero;

            if (input != null && !Locked)
            {
                var context = new AimContext
                {
                    Magnification = scope != null ? scope.CurrentMagnification : 1f,
                    IsOverTarget = probe != null && probe.IsOverTarget
                };
                LastLookDegrees = input.ReadLookDegrees(context, Time.deltaTime);
                yaw += LastLookDegrees.x;
                pitch += LastLookDegrees.y;
            }

            AimLimits limits = current != null ? current.Limits : AimLimits.Default;
            float centerYaw = current != null ? current.CenterYaw : yaw;
            Vector2 clamped = limits.Clamp(centerYaw, yaw, pitch);
            yaw = clamped.x;
            pitch = clamped.y;

            transform.rotation = Quaternion.Euler(-pitch, yaw, 0f);
        }
    }
}
