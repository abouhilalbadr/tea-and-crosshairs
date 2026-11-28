using System.IO;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// A checking tool for things that happen over a few seconds in Play Mode (a bullet-cam ride, a comic moment):
    /// takes a picture through whichever game camera is showing every so often (in real time, so slow motion
    /// doesn't stretch it) and lays the pictures out on one sheet, left to right, top to bottom. No HUD on them.
    /// </summary>
    public static class GameFilm
    {
        /// <summary>Empty while recording; then the file's path, or what went wrong.</summary>
        public static string Result = "";

        public static void Record(string pngPath, int frames = 12, float interval = 0.4f, int columns = 4, int tileWidth = 480, int tileHeight = 270)
        {
            Result = "";
            int rows = Mathf.CeilToInt(frames / (float)columns);
            var sheet = new Texture2D(columns * tileWidth, rows * tileHeight, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            var tile = new RenderTexture(tileWidth, tileHeight, 24) { hideFlags = HideFlags.HideAndDontSave };
            var copy = new GameObject("Film Camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            copy.enabled = false;
            int taken = 0;
            double next = EditorApplication.timeSinceStartup;

            void Finish(string result)
            {
                EditorApplication.update -= Tick;
                Object.DestroyImmediate(copy.gameObject);
                Object.DestroyImmediate(tile);
                Object.DestroyImmediate(sheet);
                Result = result;
            }

            void Tick()
            {
                if (!EditorApplication.isPlaying) { Finish("Play Mode stopped before the film was done"); return; }
                if (EditorApplication.timeSinceStartup < next) return;
                next += interval;

                Camera showing = null;
                foreach (var cam in Camera.allCameras)
                    if (cam.enabled && cam.targetTexture == null && (showing == null || cam.depth > showing.depth)) showing = cam;
                if (showing == null) return;

                copy.CopyFrom(showing);
                copy.targetTexture = tile;
                copy.Render();
                var before = RenderTexture.active;
                RenderTexture.active = tile;
                sheet.ReadPixels(new Rect(0, 0, tileWidth, tileHeight), (taken % columns) * tileWidth, (rows - 1 - taken / columns) * tileHeight);
                RenderTexture.active = before;
                copy.targetTexture = null;

                if (++taken < frames) return;
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(pngPath));
                File.WriteAllBytes(pngPath, sheet.EncodeToPNG());
                Finish(pngPath);
            }

            EditorApplication.update += Tick;
        }
    }
}
