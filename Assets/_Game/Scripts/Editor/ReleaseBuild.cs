using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// The Windows game (7i): names it "Tea &amp; Crosshairs" with the Teacup Scope icon and builds every scene in
    /// Build Settings except the test scenes (the play mode tests still load those, so they stay in the list for the
    /// editor). Writes Builds/TeaAndCrosshairs/build-result.txt when it's done, so a long build can be checked on.
    /// </summary>
    public static class ReleaseBuild
    {
        public const string ProductName = "Tea & Crosshairs";
        public const string Folder = "Builds/TeaAndCrosshairs";
        public const string Exe = Folder + "/TeaAndCrosshairs.exe";
        const string IconPath = "Assets/_Game/UI/Logo/tea-and-crosshairs-app-icon-1024.png";

        /// <summary>Scenes only the tests use: left out of the game.</summary>
        public static readonly string[] TestScenes = { "NpcTest", "SampleScene", "VehicleTest", "NightTest" };

        public static string[] GameScenes => EditorBuildSettings.scenes
            .Where(s => s.enabled && !TestScenes.Contains(Path.GetFileNameWithoutExtension(s.path)))
            .Select(s => s.path).ToArray();

        /// <summary>The game's name (the window title, and the folder its save lives in) and its icon.</summary>
        public static void ApplyIdentity()
        {
            PlayerSettings.productName = ProductName;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Packs the built game into an installer (Tools/Installer/TeaAndCrosshairs.iss, made by Inno Setup in
        /// Tools/InnoSetup): Builds/Installer/TeaAndCrosshairs-Setup.exe plus its .bin parts. Runs in the background;
        /// Builds/Installer/installer-result.txt says when it's done. Build the Windows Game first.
        /// </summary>
        [MenuItem("SniperGame/Build/Windows Installer")]
        public static string Installer()
        {
            string compiler = Path.GetFullPath("Tools/InnoSetup/ISCC.exe"), script = Path.GetFullPath("Tools/Installer/TeaAndCrosshairs.iss");
            if (!File.Exists(compiler)) return "Inno Setup isn't in Tools/InnoSetup.";
            if (!File.Exists(Exe)) return "Build the Windows Game first.";
            Directory.CreateDirectory("Builds/Installer");
            string result = Path.GetFullPath("Builds/Installer/installer-result.txt");
            File.WriteAllText(result, "building");
            var run = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo(compiler, $"/Q \"{script}\"")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true },
                EnableRaisingEvents = true
            };
            run.Exited += (_, __) => File.WriteAllText(result, run.ExitCode == 0 ? "Succeeded" : "Failed: " + run.StandardError.ReadToEnd());
            run.Start();
            return "Making the installer (a few minutes)…";
        }

        [MenuItem("SniperGame/Build/Windows Game")]
        public static string Build()
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode first.";
            // An open scene with unsaved changes pops a dialog that silently stalls the build
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) return $"Save or close '{EditorSceneManager.GetSceneAt(i).name}' first.";

            ApplyIdentity();
            Directory.CreateDirectory(Folder);
            string resultFile = Path.Combine(Folder, "build-result.txt");
            File.WriteAllText(resultFile, "building");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = GameScenes,
                locationPathName = Exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            var summary = report.summary;
            string result = $"{summary.result} in {summary.totalTime:hh\\:mm\\:ss}, {summary.totalSize / 1048576} MB, {summary.totalErrors} errors, {summary.totalWarnings} warnings\n"
                + $"{GameScenes.Length} scenes: {string.Join(", ", GameScenes.Select(Path.GetFileNameWithoutExtension))}";
            File.WriteAllText(resultFile, result);
            Debug.Log("[SniperGame] Windows game: " + result);
            return result;
        }
    }
}
