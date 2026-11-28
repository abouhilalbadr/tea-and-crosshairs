using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SniperGame.Mission;
using SniperGame.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SniperGame.Core
{
    /// <summary>
    /// A speed test for a Windows build: start the game with <c>-speedcheck</c> and it visits every place in the
    /// build (the safehouse, the range, the eight levels and the daily places), stands at each vantage point with everyone in
    /// town out and about, and times the frames. Then it writes <c>speedcheck.csv</c> next to the .exe and quits.
    /// vSync is off so the numbers show the real cost; the save, journal and settings go to throwaway files.
    /// A view slower than 60 frames a second is broken down: what each part of the scene costs, and whether the
    /// time goes to the scripts (CPU) or the graphics card (needs Frame Timing Stats on in the Player settings).
    /// Does nothing in a normal game.
    /// </summary>
    public class SpeedCheck : MonoBehaviour
    {
        const float SettleSeconds = 1.5f;
        const float MeasureSeconds = 4f;
        const float SlowMs = 16.7f; // slower than 60 frames a second: break it down

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-speedcheck") && !args.Contains("-speedcheck-only")) return;
            var go = new GameObject("Speed Check");
            DontDestroyOnLoad(go);
            go.AddComponent<SpeedCheck>();
        }

        IEnumerator Start()
        {
            string temp = Path.Combine(Application.temporaryCachePath, "speedcheck");
            Directory.CreateDirectory(temp);
            SaveStore.UseFileForTests(Path.Combine(temp, "save.json"));
            JournalStore.UseFileForTests(Path.Combine(temp, "journal.json"));
            SettingsStore.UseFileForTests(Path.Combine(temp, "settings.json"));
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

            // "-speedcheck-only Gala" checks only the places whose scene name contains "Gala"
            var args = Environment.GetCommandLineArgs();
            int onlyAt = Array.IndexOf(args, "-speedcheck-only");
            string only = onlyAt >= 0 && onlyAt + 1 < args.Length ? args[onlyAt + 1] : null;

            var report = new StringBuilder($"place,view,average ms,95% of frames under ms,worst ms\n");
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string name = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
                if (name != "Safehouse" && name != SceneFlow.Range && !name.StartsWith("L0") && !name.StartsWith("Daily_")) continue; // skip test scenes
                if (only != null && !name.Contains(only)) continue;

                yield return SceneManager.LoadSceneAsync(i);
                yield return new WaitForSecondsRealtime(1f);
                StartPlaying();
                yield return new WaitForSecondsRealtime(SettleSeconds);
                report.AppendLine($"{name},people: {People()},,,");

                var aim = FindFirstObjectByType<AimController>();
                var points = FindObjectsByType<VantagePoint>(FindObjectsSortMode.None).OrderBy(p => p.name).ToArray();
                if (aim == null || points.Length == 0)
                {
                    yield return Measure(report, name, "room");
                    continue;
                }
                foreach (var point in points)
                {
                    aim.SnapTo(point);
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    var frames = new List<float>();
                    yield return Measure(report, name, point.name.Replace(',', ' '), frames);
                    if (frames.Average() > SlowMs) yield return Breakdown(report, name, frames.Average());
                }
            }

            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "speedcheck.csv"), report.ToString());
            Application.Quit();
        }

        /// <summary>
        /// How many people are on the place's walking map and how many are moving: a built game can switch someone on
        /// before the map is loaded ("no valid NavMesh"), and then they never walk.
        /// </summary>
        static string People()
        {
            var agents = FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None);
            int on = agents.Count(a => a.isOnNavMesh), moving = agents.Count(a => a.velocity.magnitude > 0.1f);
            return $"{agents.Length} in all {on} on their walking map {moving} walking";
        }

        /// <summary>Skip the dossier, start the contract and send everyone out (Level 1 keeps its people back until later).</summary>
        static void StartPlaying()
        {
            var mission = FindFirstObjectByType<MissionManager>();
            if (mission != null)
            {
                mission.Begin();
                mission.StartContract();
            }
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name.StartsWith("Phase ")) root.SetActive(true);
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false; // the dossier card
        }

        static IEnumerator Measure(StringBuilder report, string place, string view, List<float> frames = null, float seconds = MeasureSeconds)
        {
            frames ??= new List<float>();
            var cpu = new List<double>();
            var gpu = new List<double>();
            var timing = new FrameTiming[1];
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    cpu.Add(timing[0].cpuMainThreadFrameTime);
                    gpu.Add(timing[0].gpuFrameTime);
                }
            }
            frames.Sort();
            float average = frames.Average();
            float p95 = frames[Mathf.Min(frames.Count - 1, (int)(frames.Count * 0.95f))];
            string split = cpu.Count > 0 ? $" (scripts and CPU {cpu.Average():F1} / graphics card {gpu.Average():F1})" : "";
            report.AppendLine($"{place},{view}{split},{average:F1},{p95:F1},{frames[frames.Count - 1]:F1}");
        }

        /// <summary>
        /// For a slow view: switch off one thing at a time (the sun's shadows, everyone in town, each part of the
        /// scenery) and note how much each one costs, so we know what to make cheaper.
        /// </summary>
        static IEnumerator Breakdown(StringBuilder report, string place, float baseline)
        {
            var parts = new List<(string name, System.Action off, System.Action on)>();
            var sun = FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional && l.shadows != LightShadows.None);
            if (sun != null)
            {
                var shadows = sun.shadows;
                parts.Add(("sun shadows", () => sun.shadows = LightShadows.None, () => sun.shadows = shadows));
            }
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == "Environment")
                    foreach (Transform child in root.transform)
                    {
                        var go = child.gameObject;
                        if (go.activeSelf) parts.Add(($"scenery: {go.name}", () => go.SetActive(false), () => go.SetActive(true)));
                    }
                else if (root.name == "People" && root.activeSelf)
                    parts.Add(("everyone in town", () => root.SetActive(false), () => root.SetActive(true)));
            }

            foreach (var (name, off, on) in parts)
            {
                off();
                yield return null;
                var frames = new List<float>();
                var scratch = new StringBuilder();
                yield return Measure(scratch, place, name, frames, 1.5f);
                on();
                float saved = baseline - frames.Average();
                if (saved > 1f) report.AppendLine($"{place},  without {name.Replace(',', ' ')} saves {saved:F1} ms,,,");
            }
        }
    }
}
