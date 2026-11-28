using UnityEngine;

namespace SniperGame.Weapons
{
    /// <summary>Small maths helpers for zoom and angles. Pure functions, so they are easy to test.</summary>
    public static class ScopeMath
    {
        /// <summary>A mil (milliradian) is 1/1000 of a radian: 1 m wide at 1000 m. About 0.0573 degrees.</summary>
        public const float MilToDegrees = 0.001f * Mathf.Rad2Deg;

        /// <summary>
        /// Field of view that makes things look <paramref name="magnification"/> times bigger:
        /// FOV = 2 · atan(tan(baseFov / 2) / magnification). With a 60° base, 4x gives about 16.4°.
        /// </summary>
        public static float FovForMagnification(float baseFov, float magnification)
        {
            float halfBase = baseFov * 0.5f * Mathf.Deg2Rad;
            return 2f * Mathf.Atan(Mathf.Tan(halfBase) / Mathf.Max(1f, magnification)) * Mathf.Rad2Deg;
        }

        /// <summary>How many screen pixels one mil covers at this vertical field of view.</summary>
        public static float PixelsPerMil(float verticalFov, float screenHeight)
        {
            float halfFov = verticalFov * 0.5f * Mathf.Deg2Rad;
            return screenHeight * 0.5f / Mathf.Tan(halfFov) * 0.001f;
        }

        /// <summary>
        /// Smoothly moves a zoom level towards a target. Works in log space, so going from
        /// 4x to 12x feels as even as going from 1x to 3x.
        /// </summary>
        public static float SmoothMagnification(float current, float target, float sharpness, float deltaTime)
        {
            float t = 1f - Mathf.Exp(-sharpness * deltaTime);
            return Mathf.Exp(Mathf.Lerp(Mathf.Log(current), Mathf.Log(target), t));
        }
    }
}
