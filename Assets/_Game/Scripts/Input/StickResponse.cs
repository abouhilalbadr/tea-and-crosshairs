using UnityEngine;

namespace SniperGame.Input
{
    /// <summary>
    /// Shapes raw stick input so small movements are precise and full tilt is fast.
    /// </summary>
    public static class StickResponse
    {
        /// <summary>Most sticks never quite reach 1.0 (especially on diagonals), so treat 0.95 as full tilt.</summary>
        const float OuterZone = 0.95f;

        /// <summary>
        /// Radial dead zone, rescale the rest to 0..1, then apply a power curve.
        /// Only the length changes; the stick direction is kept exactly.
        /// </summary>
        public static Vector2 Apply(Vector2 raw, float deadzone, float curveExponent)
        {
            float magnitude = raw.magnitude;
            if (magnitude <= deadzone)
                return Vector2.zero;

            float t = Mathf.Clamp01((magnitude - deadzone) / (OuterZone - deadzone));
            return raw / magnitude * Mathf.Pow(t, curveExponent);
        }
    }
}
