using SniperGame.Core;
using SniperGame.Input;
using UnityEngine;

namespace SniperGame.UI
{
    /// <summary>Every setting the pause menu shows.</summary>
    public enum SettingId
    {
        MouseSensitivity,
        ControllerSpeed,
        ScopedSensitivity,
        InvertYMouse,
        InvertYController,
        AimSlowdownController,
        AimSlowdownMouse,
        ToggleScope,
        Rumble,
        RumbleStrength,
        BulletCam,
        TutorialHints,
        MasterVolume,
        EffectsVolume,
        AmbienceVolume,
        MusicVolume,
        // Display (7f), added at the end so the rows already built keep their settings
        Fullscreen,
        Resolution,
        FrameLimit,
        ComicMoments,
        TestMode
    }

    /// <summary>
    /// Connects each SettingId to its value on ControlSettings, with its label, range and
    /// how to show it. On/off settings are read and written as 0 or 1.
    /// </summary>
    public static class SettingsBinding
    {
        /// <summary>The pages of the settings card, in order.</summary>
        public static readonly string[] TabNames = { "Aiming", "Controller", "Display", "Sound", "Help" };

        /// <summary>Which page a setting is on (an index into TabNames).</summary>
        public static int TabOf(SettingId id) => id switch
        {
            SettingId.MouseSensitivity or SettingId.ScopedSensitivity or SettingId.InvertYMouse or
            SettingId.AimSlowdownMouse or SettingId.ToggleScope => 0,
            SettingId.ControllerSpeed or SettingId.InvertYController or SettingId.AimSlowdownController or
            SettingId.Rumble or SettingId.RumbleStrength => 1,
            SettingId.Fullscreen or SettingId.Resolution or SettingId.FrameLimit => 2,
            SettingId.MasterVolume or SettingId.EffectsVolume or SettingId.AmbienceVolume or SettingId.MusicVolume => 3,
            _ => 4 // bullet-cam, tutorial hints, comic moments
        };

        public static bool IsOnOff(SettingId id) => id switch
        {
            SettingId.InvertYMouse or SettingId.InvertYController or SettingId.AimSlowdownController or
            SettingId.AimSlowdownMouse or SettingId.ToggleScope or SettingId.Rumble or SettingId.BulletCam or
            SettingId.TutorialHints or SettingId.Fullscreen or SettingId.ComicMoments or SettingId.TestMode => true,
            _ => false
        };

        /// <summary>Sliders that step through a short list (screen sizes, frame limits) rather than slide smoothly.</summary>
        public static bool IsStepped(SettingId id) => id == SettingId.Resolution || id == SettingId.FrameLimit;

        public static string Label(SettingId id) => id switch
        {
            SettingId.MouseSensitivity => "Mouse sensitivity",
            SettingId.ControllerSpeed => "Controller turn speed",
            SettingId.ScopedSensitivity => "Scoped sensitivity",
            SettingId.InvertYMouse => "Invert Y (mouse)",
            SettingId.InvertYController => "Invert Y (controller)",
            SettingId.AimSlowdownController => "Aim slowdown (controller)",
            SettingId.AimSlowdownMouse => "Aim slowdown (mouse)",
            SettingId.ToggleScope => "Toggle scope (instead of hold)",
            SettingId.Rumble => "Rumble",
            SettingId.RumbleStrength => "Rumble strength",
            SettingId.TutorialHints => "Tutorial hints",
            SettingId.MasterVolume => "Volume",
            SettingId.EffectsVolume => "Effects volume",
            SettingId.AmbienceVolume => "Town sounds volume",
            SettingId.MusicVolume => "Music volume",
            SettingId.Fullscreen => "Fullscreen",
            SettingId.Resolution => "Screen size",
            SettingId.FrameLimit => "Frame limit",
            SettingId.ComicMoments => "Comic moments now and then",
            SettingId.TestMode => "Test mode: all open, comics always",
            _ => "Bullet-cam on long kills"
        };

        public static Vector2 Range(SettingId id) => id switch
        {
            SettingId.MouseSensitivity => new Vector2(0.1f, 5f),
            SettingId.ControllerSpeed => new Vector2(40f, 400f),
            SettingId.ScopedSensitivity => new Vector2(0.25f, 2f),
            SettingId.RumbleStrength => new Vector2(0f, 1f),
            SettingId.Resolution => new Vector2(0f, DisplayOptions.Sizes.Count - 1),
            SettingId.FrameLimit => new Vector2(0f, 3f),
            _ => new Vector2(0f, 1f)
        };

        public static string Format(SettingId id, float value) => id switch
        {
            SettingId.ControllerSpeed => $"{value:0} °/s",
            SettingId.Resolution => DisplayOptions.DescribeSize(Mathf.RoundToInt(value)),
            SettingId.FrameLimit => DisplayOptions.DescribeFrameLimit(Mathf.RoundToInt(value)),
            SettingId.RumbleStrength or SettingId.MasterVolume or SettingId.EffectsVolume or SettingId.AmbienceVolume or
                SettingId.MusicVolume => $"{value * 100f:0}%",
            _ => IsOnOff(id) ? (value > 0.5f ? "On" : "Off") : value.ToString("0.00")
        };

        public static float Get(ControlSettings s, SettingId id) => id switch
        {
            SettingId.MouseSensitivity => s.mouseSensitivity,
            SettingId.ControllerSpeed => s.gamepadDegreesPerSecond,
            SettingId.ScopedSensitivity => s.scopedSensitivity,
            SettingId.InvertYMouse => s.invertYMouse ? 1f : 0f,
            SettingId.InvertYController => s.invertYGamepad ? 1f : 0f,
            SettingId.AimSlowdownController => s.aimSlowdownGamepad ? 1f : 0f,
            SettingId.AimSlowdownMouse => s.aimSlowdownMouse ? 1f : 0f,
            SettingId.ToggleScope => s.scopeMode == ScopeMode.Toggle ? 1f : 0f,
            SettingId.Rumble => s.rumbleEnabled ? 1f : 0f,
            SettingId.RumbleStrength => s.rumbleStrength,
            SettingId.TutorialHints => s.tutorialHints ? 1f : 0f,
            SettingId.MasterVolume => s.masterVolume,
            SettingId.EffectsVolume => s.effectsVolume,
            SettingId.AmbienceVolume => s.ambienceVolume,
            SettingId.MusicVolume => s.musicVolume,
            SettingId.Fullscreen => s.fullscreen ? 1f : 0f,
            SettingId.Resolution => DisplayOptions.SizeIndex(s.resolutionIndex),
            SettingId.FrameLimit => s.frameLimit,
            SettingId.ComicMoments => s.comicMoments ? 1f : 0f,
            SettingId.TestMode => s.testMode ? 1f : 0f,
            _ => s.bulletCam ? 1f : 0f
        };

        public static void Set(ControlSettings s, SettingId id, float value)
        {
            bool on = value > 0.5f;
            switch (id)
            {
                case SettingId.MouseSensitivity: s.mouseSensitivity = value; break;
                case SettingId.ControllerSpeed: s.gamepadDegreesPerSecond = value; break;
                case SettingId.ScopedSensitivity: s.scopedSensitivity = value; break;
                case SettingId.InvertYMouse: s.invertYMouse = on; break;
                case SettingId.InvertYController: s.invertYGamepad = on; break;
                case SettingId.AimSlowdownController: s.aimSlowdownGamepad = on; break;
                case SettingId.AimSlowdownMouse: s.aimSlowdownMouse = on; break;
                case SettingId.ToggleScope: s.scopeMode = on ? ScopeMode.Toggle : ScopeMode.Hold; break;
                case SettingId.Rumble: s.rumbleEnabled = on; break;
                case SettingId.RumbleStrength: s.rumbleStrength = value; break;
                case SettingId.BulletCam: s.bulletCam = on; break;
                case SettingId.TutorialHints: s.tutorialHints = on; break;
                case SettingId.MasterVolume: s.masterVolume = value; break;
                case SettingId.EffectsVolume: s.effectsVolume = value; break;
                case SettingId.AmbienceVolume: s.ambienceVolume = value; break;
                case SettingId.MusicVolume: s.musicVolume = value; break;
                case SettingId.Fullscreen: s.fullscreen = on; DisplayOptions.Apply(s); break;
                case SettingId.Resolution: s.resolutionIndex = Mathf.RoundToInt(value); DisplayOptions.Apply(s); break;
                case SettingId.FrameLimit: s.frameLimit = Mathf.RoundToInt(value); DisplayOptions.Apply(s); break;
                case SettingId.ComicMoments: s.comicMoments = on; break;
                case SettingId.TestMode: s.testMode = on; break;
            }
        }
    }
}
