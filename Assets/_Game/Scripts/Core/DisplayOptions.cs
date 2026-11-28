using System.Collections.Generic;
using System.Linq;
using SniperGame.Input;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>
    /// The Display settings (7f): fullscreen or a window, the screen size, and a frame limit (60 by default, which
    /// keeps a laptop cool and quiet). Applied when the game starts and whenever one changes. The editor ignores them,
    /// so Play Mode and the tests run as they always have.
    /// </summary>
    public static class DisplayOptions
    {
        static readonly int[] FrameLimits = { 30, 60, 120, -1 };

        /// <summary>The screen's sizes, smallest first, each once (whatever its refresh rates).</summary>
        public static List<Vector2Int> Sizes
        {
            get
            {
                var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct()
                    .OrderBy(s => s.x * s.y).ToList();
                if (sizes.Count == 0) sizes.Add(new Vector2Int(Screen.width, Screen.height));
                return sizes;
            }
        }

        /// <summary>The size a saved index means (-1 or out of range = the largest, the screen's own).</summary>
        public static int SizeIndex(int saved)
        {
            int count = Sizes.Count;
            return saved >= 0 && saved < count ? saved : count - 1;
        }

        public static string DescribeSize(int index)
        {
            var size = Sizes[SizeIndex(index)];
            return $"{size.x} × {size.y}";
        }

        public static string DescribeFrameLimit(int index)
        {
            int fps = FrameLimits[Mathf.Clamp(index, 0, FrameLimits.Length - 1)];
            return fps > 0 ? $"{fps} fps" : "No limit";
        }

        public static void Apply(ControlSettings settings)
        {
            if (settings == null || Application.isEditor) return;
            var size = Sizes[SizeIndex(settings.resolutionIndex)];
            Screen.SetResolution(size.x, size.y, settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameLimits[Mathf.Clamp(settings.frameLimit, 0, FrameLimits.Length - 1)];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAtStart() => Apply(SettingsStore.Active);
    }
}
