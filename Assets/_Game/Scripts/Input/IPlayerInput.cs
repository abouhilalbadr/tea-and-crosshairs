using UnityEngine;

namespace SniperGame.Input
{
    /// <summary>
    /// Facts about the current aim that change how fast looking should feel.
    /// Gameplay fills this in; the input source uses it to scale the look speed.
    /// </summary>
    public struct AimContext
    {
        /// <summary>1 when unscoped, otherwise the scope magnification (4, 8, 12...).</summary>
        public float Magnification;

        /// <summary>True while the crosshair is over any NPC hitbox (used for aim slowdown).</summary>
        public bool IsOverTarget;

        public static AimContext Unscoped => new AimContext { Magnification = 1f };
    }

    /// <summary>
    /// Everything gameplay is allowed to know about player input.
    /// It contains no Input System types, so a touch-screen version can implement it later
    /// without changing any gameplay code.
    /// All "Pressed" values are true only on the frame the button went down.
    /// </summary>
    public interface IPlayerInput
    {
        /// <summary>
        /// Degrees to turn this frame: x = yaw (right is positive), y = pitch (up is positive).
        /// Sensitivity, stick curve, scope zoom and aim slowdown are already applied.
        /// Call it once per frame.
        /// </summary>
        Vector2 ReadLookDegrees(in AimContext context, float deltaTime);

        /// <summary>True while the scope is up (hold or toggle, depending on settings).</summary>
        bool IsScoping { get; }

        bool FirePressed { get; }
        bool HoldBreathHeld { get; }

        /// <summary>+1 zoom in, -1 zoom out, 0 nothing this frame.</summary>
        int ZoomStep { get; }

        bool ReloadPressed { get; }
        bool BinocularsPressed { get; }

        /// <summary>+1 next vantage point, -1 previous, 0 nothing this frame.</summary>
        int ChangePositionStep { get; }

        bool PausePressed { get; }

        /// <summary>The device the player touched last, for button prompts and rumble.</summary>
        ControlDevice ActiveDevice { get; }

        /// <summary>Turns off every gameplay action except Pause (used while a menu is open).</summary>
        void SetGameplayEnabled(bool enabled);
    }
}
