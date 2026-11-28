using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SniperGame.Editor
{
    /// <summary>
    /// Takes presentation pictures from the real game (7g): a 4K render from any camera pose, with or without the
    /// game's own UI (the HUD card, the scope ring, menus). Overlay canvases normally never reach a camera render,
    /// so for the shot they are drawn by the photo camera instead, then put back. Use it in Play Mode.
    /// </summary>
    public static class PhotoTool
    {
        public const string Folder = "Branding/Screenshots";

        /// <summary>
        /// A stand-in for the player's hands while setting up a picture: the scope up (or not), a zoom step,
        /// nothing else pressed. Simulated keys don't reach an unfocused Game view, so the photos use this.
        /// Take() to stand in, set Scoping / PendingZoom, Release() to give control back to the real input.
        /// </summary>
        public class StandInInput : SniperGame.Input.IPlayerInput
        {
            public bool Scoping;
            public int PendingZoom;
            public bool HoldBreath;
            public bool Fire; // one shot: cleared once the rifle has read it
            SniperGame.Input.IPlayerInput real;

            public Vector2 ReadLookDegrees(in SniperGame.Input.AimContext context, float deltaTime) => Vector2.zero;
            public bool IsScoping => Scoping;
            public bool FirePressed { get { bool f = Fire; Fire = false; return f; } }
            public bool HoldBreathHeld => HoldBreath;
            public int ZoomStep { get { int z = PendingZoom; PendingZoom = 0; return z; } }
            public bool ReloadPressed => false;
            public bool BinocularsPressed => false;
            public int ChangePositionStep => 0;
            public bool PausePressed => false;
            public SniperGame.Input.ControlDevice ActiveDevice => SniperGame.Input.ControlDevice.KeyboardMouse;
            public void SetGameplayEnabled(bool enabled) { }

            public static StandInInput Take()
            {
                var stand = new StandInInput { real = SniperGame.Core.GameServices.PlayerInput };
                SniperGame.Core.GameServices.Register(stand);
                return stand;
            }

            public void Release() => SniperGame.Core.GameServices.Register(real);
        }

        /// <summary>What the player's camera sees right now (its pose and zoom), saved as Branding/Screenshots/&lt;name&gt;.png.</summary>
        public static string FromPlayerView(string name, bool withUi, int width = 3840, int height = 2160)
        {
            var main = Camera.main;
            return Shoot(name, main.transform.position, main.transform.rotation, main.fieldOfView, withUi, width, height);
        }

        /// <summary>A picture from any pose, saved as Branding/Screenshots/&lt;name&gt;.png. Returns the file path.</summary>
        public static string Shoot(string name, Vector3 position, Quaternion rotation, float fov, bool withUi, int width = 3840, int height = 2160)
        {
            var main = Camera.main;
            var go = new GameObject("Photo Camera");
            var cam = go.AddComponent<Camera>();
            if (main != null) cam.CopyFrom(main);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 4000f);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            go.transform.SetPositionAndRotation(position, rotation);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;

            // Overlay canvases → drawn by this camera, just for the shot
            var moved = new List<(Canvas canvas, RenderMode mode, Camera camera, float distance)>();
            if (withUi)
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.enabled) continue;
                    moved.Add((canvas, canvas.renderMode, canvas.worldCamera, canvas.planeDistance));
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = cam.nearClipPlane + 0.02f;
                }
            // Hidden cards are faded to nothing, which the rounded card shapes ignore once a camera draws them:
            // leave out everything under a fully faded group for the shot
            var culled = new List<CanvasRenderer>();
            foreach (var (canvas, _, _, _) in moved)
                foreach (var graphic in canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                {
                    if (graphic.canvasRenderer.cull || !IsFadedOut(graphic.transform)) continue;
                    graphic.canvasRenderer.cull = true;
                    culled.Add(graphic.canvasRenderer);
                }
            Canvas.ForceUpdateCanvases();
            foreach (var (canvas, _, _, _) in moved) // text rebuilds its mesh for the new canvas mode, or it renders blank
                foreach (var text in canvas.GetComponentsInChildren<TMPro.TMP_Text>()) text.ForceMeshUpdate(true, true);

            cam.Render();
            cam.Render(); // a second pass lets temporal effects and freshly moved canvases settle

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            foreach (var renderer in culled) renderer.cull = false;
            foreach (var (canvas, mode, camera, distance) in moved)
            {
                canvas.renderMode = mode;
                canvas.worldCamera = camera;
                canvas.planeDistance = distance;
            }

            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            return Path.GetFullPath(path);
        }

        /// <summary>True if this UI piece sits under a CanvasGroup faded to (almost) nothing.</summary>
        static bool IsFadedOut(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                var group = t.GetComponent<CanvasGroup>();
                if (group != null && group.alpha < 0.01f) return true;
                if (group != null && group.ignoreParentGroups) return false;
            }
            return false;
        }

        /// <summary>
        /// Saves the Game view (with whatever it shows: the bullet cam, the HUD) at moments after now, in real
        /// seconds, as &lt;name&gt;_1.png, _2.png... For moments too quick to catch by hand, like the bullet cam ride.
        /// </summary>
        public static void CatchFrames(string name, params float[] secondsFromNow)
        {
            float start = Time.realtimeSinceStartup;
            int next = 0;
            UnityEditor.EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!Application.isPlaying || next >= secondsFromNow.Length) { UnityEditor.EditorApplication.update -= tick; return; }
                if (Time.realtimeSinceStartup - start < secondsFromNow[next]) return;
                next++;
                ScreenCapture.CaptureScreenshot(Path.Combine(Folder, $"{name}_{next}.png"));
            };
            UnityEditor.EditorApplication.update += tick;
        }

        /// <summary>Raises the scope at a zoom level (0 = 4×, 1 = 8×, 2 = 12×) through a stand-in input.</summary>
        public static StandInInput RaiseScope(int zoomLevel)
        {
            var stand = StandInInput.Take();
            stand.Scoping = true;
            stand.HoldBreath = true; // a steady picture
            var scope = Object.FindFirstObjectByType<SniperGame.Weapons.ScopeController>();
            var field = typeof(SniperGame.Weapons.ScopeController).GetField("zoomIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (scope != null && field != null) field.SetValue(scope, zoomLevel);
            return stand;
        }
    }
}
