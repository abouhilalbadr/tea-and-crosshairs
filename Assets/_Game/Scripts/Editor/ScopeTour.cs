using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SniperGame.Editor
{
    /// <summary>
    /// A picture tour of the level that's playing: from every vantage point, the wide view and the view through
    /// the scope at 8× (where the point faces), plus the frame time. For checking the look of a whole level at
    /// once. Call it in Play Mode, a few seconds after the contract has started.
    /// </summary>
    public static class ScopeTour
    {
        public static string Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var report = new StringBuilder($"{scene}: {Time.smoothDeltaTime * 1000f:F1} ms a frame, {UnityStats.triangles / 1000000f:F1}M triangles. ");
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var points = Object.FindObjectsByType<SniperGame.Player.VantagePoint>(FindObjectsSortMode.None);
            System.Array.Sort(points, (a, b) => string.CompareOrdinal(a.name, b.name));
            int i = 1;
            foreach (var point in points)
            {
                var pose = point.transform;
                Shot(pose.position, pose.rotation, 60f, Path.Combine(folder, $"{scene}_{i}_view.jpg"));
                Shot(pose.position, pose.rotation, 7.5f, Path.Combine(folder, $"{scene}_{i}_scope.jpg")); // 8×
                i++;
            }
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = true;
            return report.Append($"{points.Length} vantage points.").ToString();
        }

        static void Shot(Vector3 position, Quaternion rotation, float fov, string file)
        {
            var main = Camera.main;
            var go = new GameObject("Tour Camera");
            var cam = go.AddComponent<Camera>();
            if (main != null) cam.CopyFrom(main);
            cam.depth = 50f;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 4000f;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.transform.SetPositionAndRotation(position, rotation);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToJPG(85));
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
