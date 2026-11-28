using System.IO;
using System.Linq;
using SniperGame.Core;
using SniperGame.DevTools;
using TMPro;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Records the trailer (7h) with Unity's Recorder: Play Mode on a fresh throwaway save, the TrailerDirector plays
    /// the approved script, and the Game view goes to Branding/Video/trailer.mp4 in 4K, 60 frames a second, with
    /// sound. The fixed frame rate means loading and slow frames never show. Stops and leaves Play Mode by itself.
    /// </summary>
    [InitializeOnLoad]
    public static class VideoRecording
    {
        const string PendingKey = "TeaVideoPending";
        const string VideoFolder = "Branding/Video";

        static RecorderController recorder;

        static VideoRecording() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem("SniperGame/Video/Record Trailer")]
        public static string RecordTrailer() => Record("trailer");

        /// <summary>One real contract (Harbor Docks, Calm), uncut, with only the game's own sound.</summary>
        [MenuItem("SniperGame/Video/Record Gameplay")]
        public static string RecordGameplay() => Record("gameplay");

        static string Record(string video)
        {
            if (EditorApplication.isPlaying) return "Stop Play Mode first.";
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) return $"Save or close '{EditorSceneManager.GetSceneAt(i).name}' first.";

            // A fresh save every time, so the curiosity is still to find and the journal holds just this run's pages
            string saves = Path.GetFullPath("Temp/VideoSaves");
            if (Directory.Exists(saves)) Directory.Delete(saves, true);
            SaveFolder.UsePreviewFolder(saves);

            Directory.CreateDirectory(VideoFolder);
            SessionState.SetString(PendingKey, video);
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Safehouse.unity");
            EditorApplication.EnterPlaymode();
            return $"Recording the {video}…";
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            string video = SessionState.GetString(PendingKey, "");
            if (change == PlayModeStateChange.EnteredPlayMode && video != "")
            {
                SessionState.EraseString(PendingKey);
                Start(video);
                var director = new GameObject("Trailer Director").AddComponent<TrailerDirector>();
                director.gameplay = video == "gameplay";
                director.titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/UI/Fonts/Fredoka-SemiBold SDF.asset");
                director.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/UI/Logo/tea-and-crosshairs-stacked-color-1200.png");
                director.music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Music/first_light_particles.wav");
                // The voice-over lines (Tools/voiceover/make_voice.py writes them), in order
                director.voice = AssetDatabase.FindAssets("vo_ t:AudioClip", new[] { "Assets/_Game/Audio/Voice" })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
                director.Finished += () =>
                {
                    Stop();
                    EditorApplication.ExitPlaymode();
                };
                // Safety stop: if the script ever breaks off, don't keep filming a frozen frame for ever
                int lastFrame = video == "gameplay" ? 60 * 300 : 60 * 120, startFrame = Time.frameCount;
                EditorApplication.CallbackFunction watchdog = null;
                watchdog = () =>
                {
                    if (!EditorApplication.isPlaying) { EditorApplication.update -= watchdog; return; }
                    if (Time.frameCount - startFrame < lastFrame) return;
                    EditorApplication.update -= watchdog;
                    Debug.LogWarning($"[SniperGame] The {video} ran past its length; stopped the recording.");
                    Stop();
                    EditorApplication.ExitPlaymode();
                };
                EditorApplication.update += watchdog;
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Stop();
                SaveFolder.UsePreviewFolder(null);
            }
        }

        static void Start(string fileName)
        {
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = fileName;
            movie.Enabled = true;
            // 4K at a high bitrate: the low-poly edges stay clean and nothing goes blocky (the first cut at 1080p,
            // ordinary quality, looked soft)
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
                TargetBitRate = 60f
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 3840, OutputHeight = 2160 };
            movie.AudioInputSettings.PreserveAudio = true;
            movie.OutputFile = Path.GetFullPath(Path.Combine(VideoFolder, fileName));
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = 60f;
            settings.CapFrameRate = true;

            recorder = new RecorderController(settings);
            recorder.PrepareRecording();
            recorder.StartRecording();
            Debug.Log($"[SniperGame] Recording {fileName}.mp4");
        }

        static void Stop()
        {
            if (recorder == null || !recorder.IsRecording()) return;
            recorder.StopRecording();
            recorder = null;
            Debug.Log("[SniperGame] Recording saved in " + VideoFolder);
        }
    }
}
