using System;
using System.IO;
using UnityEngine;

namespace SniperGame.Core
{
    /// <summary>
    /// Where the save, journal and settings files live: Application.persistentDataPath, except in the editor while
    /// a preview folder is switched on (the TEA_PREVIEW_SAVES environment variable). Claude's Play Mode checks use
    /// that, so they can never touch your real progress. An environment variable, because it survives the script
    /// reload that entering Play Mode does (a static field would be wiped).
    ///
    /// A built game started with <c>-savefolder &lt;path&gt;</c> keeps its files there instead (for checking a first
    /// start on a fresh save). The first time the real folder is used, progress from the folder the game had before
    /// it was named (DefaultCompany/sniper game) is copied over, so renaming it lost nothing.
    /// </summary>
    public static class SaveFolder
    {
        public const string PreviewVariable = "TEA_PREVIEW_SAVES";
        public const string CommandLineOption = "-savefolder";

        static readonly string[] Files = { "save.json", "journal.json", "settings.json" };
        static bool broughtOver;

        public static string Root
        {
            get
            {
#if UNITY_EDITOR
                var preview = Environment.GetEnvironmentVariable(PreviewVariable);
                if (!string.IsNullOrEmpty(preview)) return preview;
#else
                var chosen = FromCommandLine();
                if (!string.IsNullOrEmpty(chosen)) return chosen;
#endif
                string root = Application.persistentDataPath;
                if (!broughtOver)
                {
                    broughtOver = true;
                    BringOverOldProgress(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(root)), "DefaultCompany", "sniper game"), root);
                }
                return root;
            }
        }

        /// <summary>
        /// Copies the save, journal and settings from <paramref name="oldFolder"/> into <paramref name="root"/>, each
        /// only if it isn't there yet (so it never overwrites newer progress). The old files stay as a backup.
        /// </summary>
        public static void BringOverOldProgress(string oldFolder, string root)
        {
            try
            {
                if (!Directory.Exists(oldFolder) || string.Equals(Path.GetFullPath(oldFolder).TrimEnd('\\', '/'), Path.GetFullPath(root).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                    return;
                foreach (var name in Files)
                {
                    string from = Path.Combine(oldFolder, name), to = Path.Combine(root, name);
                    if (!File.Exists(from) || File.Exists(to)) continue;
                    Directory.CreateDirectory(root);
                    File.Copy(from, to);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SniperGame] Couldn't bring over the old progress from {oldFolder}: {e.Message}");
            }
        }

        static string FromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], CommandLineOption, StringComparison.OrdinalIgnoreCase))
                {
                    Directory.CreateDirectory(args[i + 1]);
                    return args[i + 1];
                }
            return null;
        }

#if UNITY_EDITOR
        /// <summary>Switches the preview folder on (a folder path) or off (null), for this editor session.</summary>
        public static void UsePreviewFolder(string folder)
        {
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            Environment.SetEnvironmentVariable(PreviewVariable, string.IsNullOrEmpty(folder) ? null : folder);
        }
#endif
    }
}
