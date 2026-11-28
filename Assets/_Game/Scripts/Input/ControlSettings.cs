using UnityEngine;

namespace SniperGame.Input
{
    public enum ScopeMode
    {
        Hold,   // scope is up while the button is held
        Toggle  // press once to raise, again to lower
    }

    /// <summary>
    /// Player-adjustable control settings: sensitivity, stick feel, aim slowdown, rumble, bullet-cam.
    /// The asset holds the DEFAULTS. The game plays with a copy (see SettingsStore) that the
    /// pause menu edits and saves to settings.json; once that file exists, it wins over the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Control Settings", fileName = "ControlSettings")]
    public class ControlSettings : ScriptableObject
    {
        /// <summary>Degrees turned per mouse count at sensitivity 1 (about 40° per inch on an 800 DPI mouse).</summary>
        public const float MouseDegreesPerCount = 0.05f;

        [Header("Mouse")]
        [Tooltip("Multiplier on mouse look speed.")]
        [Range(0.1f, 5f)] public float mouseSensitivity = 1f;
        public bool invertYMouse;

        [Header("Gamepad")]
        [Tooltip("Turn speed in degrees per second with the stick pushed all the way.")]
        [Range(40f, 400f)] public float gamepadDegreesPerSecond = 160f;
        [Tooltip("Stick movement smaller than this is ignored (stops drift).")]
        [Range(0f, 0.4f)] public float stickDeadzone = 0.12f;
        [Tooltip("1 = straight line. 2 = half-tilt gives a quarter of the speed, for fine aiming near the centre.")]
        [Range(1f, 3f)] public float stickCurveExponent = 2f;
        public bool invertYGamepad;

        [Header("Scope")]
        public ScopeMode scopeMode = ScopeMode.Hold;
        [Tooltip("Extra multiplier while scoped. Look speed is already divided by the zoom level.")]
        [Range(0.25f, 2f)] public float scopedSensitivity = 1f;

        [Header("Aim slowdown")]
        [Tooltip("Slow the turn speed slightly while the crosshair is over a person. Works on everyone, so it never reveals the target.")]
        public bool aimSlowdownGamepad = true;
        public bool aimSlowdownMouse;
        [Tooltip("Turn speed multiplier over a person. 0.6 = 40% slower.")]
        [Range(0.3f, 1f)] public float aimSlowdownMultiplier = 0.6f;

        [Header("Rumble")]
        public bool rumbleEnabled = true;
        [Range(0f, 1f)] public float rumbleStrength = 1f;

        [Header("Camera")]
        [Tooltip("Follow the bullet in slow motion on a long kill shot (over 150 m). Press Fire to skip it.")]
        public bool bulletCam = true;
        [Tooltip("Now and then something silly gets in the way (a pigeon flies through a shot). Nothing is lost: the round comes back.")]
        public bool comicMoments = true;
        [Tooltip("For trying everything out: every chapter is open on the map, and every contract has a comic moment (each kind in turn, with a note saying which and what to do).")]
        public bool testMode;

        [Header("Help")]
        [Tooltip("Show the small tips in Level 1 the first time you need each control.")]
        public bool tutorialHints = true;

        [Header("Volume (0–1)")]
        [Range(0f, 1f)] public float masterVolume = 0.8f;
        [Tooltip("Rifle, impacts, breath, menu clicks.")]
        [Range(0f, 1f)] public float effectsVolume = 1f;
        [Tooltip("The town's background sounds.")]
        [Range(0f, 1f)] public float ambienceVolume = 0.6f;
        [Tooltip("The safehouse radio.")]
        [Range(0f, 1f)] public float musicVolume = 0.5f;

        [Header("Display (the Windows game; the editor ignores these)")]
        public bool fullscreen = true;
        [Tooltip("Which of the screen's sizes, smallest first; -1 = the screen's own size.")]
        public int resolutionIndex = -1;
        [Tooltip("0 = 30, 1 = 60, 2 = 120 frames a second, 3 = no limit.")]
        [Range(0, 3)] public int frameLimit = 1;

        public bool IsAimSlowdownOn(bool usingGamepad) => usingGamepad ? aimSlowdownGamepad : aimSlowdownMouse;
    }
}
