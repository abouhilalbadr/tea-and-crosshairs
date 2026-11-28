using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace SniperGame.Editor
{
    /// <summary>
    /// A contact sheet of a recorded video (7h), for checking it without watching it all: frames at the given
    /// seconds, 400×225 each, four to a row, saved as a PNG. Uses Unity's own VideoPlayer, so call it in Play Mode
    /// (an empty scene is enough); <see cref="Done"/> turns true when the PNG is written.
    /// </summary>
    public static class VideoContactSheet
    {
        /// <summary>One frame at full HD, to look at fine detail (text edges) that a contact sheet is too small for.</summary>
        public static void OneFrame(string video, string png, float second) => Make(video, png, new[] { second }, 1920, 1080, 1);

        public static bool Done { get; private set; }
        public static string Report { get; private set; } = "";

        static VideoPlayer player; // kept alive while it works

        public static void Make(string video, string png, float[] seconds, int W = 400, int H = 225, int Columns = 4)
        {
            Done = false;
            Report = "";
            int rows = Mathf.CeilToInt(seconds.Length / (float)Columns);
            var sheet = new Texture2D(Columns * W, rows * H, TextureFormat.RGB24, false);
            var rt = new RenderTexture(W, H, 0);
            var frame = new Texture2D(W, H, TextureFormat.RGB24, false);
            int next = 0;
            long wanted = 0;

            player = new GameObject("Contact Sheet Player").AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.url = Path.GetFullPath(video);
            player.renderMode = VideoRenderMode.APIOnly;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.sendFrameReadyEvents = true;
            player.skipOnDrop = false;
            player.errorReceived += (p, message) => { Report = "error: " + message; Done = true; };

            void SeekNext()
            {
                wanted = (long)(Mathf.Min(seconds[next], (float)player.length - 0.1f) * player.frameRate);
                player.frame = wanted;
            }

            player.prepareCompleted += p =>
            {
                Report = $"{p.length:0.0} s, {p.width}×{p.height}, {p.frameRate:0.#} fps";
                SeekNext();
                p.Play();
            };
            player.frameReady += (p, index) =>
            {
                if (index < wanted - 1) return; // still on its way to the frame we asked for
                Graphics.Blit(p.texture, rt);
                RenderTexture.active = rt;
                frame.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                int x = (next % Columns) * W, y = (rows - 1 - next / Columns) * H; // the first row at the top
                sheet.SetPixels(x, y, W, H, frame.GetPixels());
                next++;
                if (next < seconds.Length) { SeekNext(); return; }

                p.Stop();
                sheet.Apply();
                File.WriteAllBytes(png, sheet.EncodeToPNG());
                Object.Destroy(p.gameObject);
                Done = true;
            };
            player.Prepare();
        }
    }
}
