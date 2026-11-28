using System.Linq;
using SniperGame.Audio;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Creates the SoundLibrary asset (Assets/_Game/Audio/SoundLibrary) and fills its EMPTY slots
    /// from the clips in Assets/_Game/Audio/Sfx, matched by file name:
    ///   shot_*  echo  bolt  reload  impact_body_*  impact_ground_*  breath_in  breath_out
    ///   ui_click  ui_page  tag  ambience_town  bullet_whoosh  pigeon_flutter  pigeon_coo (the last three made in code by SynthSounds)
    /// and the Music list from every clip in Assets/_Game/Audio/Music.
    /// Slots you've filled yourself in the Inspector are never overwritten.
    /// </summary>
    public static class AudioBuilder
    {
        const string LibraryPath = "Assets/_Game/Audio/SoundLibrary.asset";
        const string SfxFolder = "Assets/_Game/Audio/Sfx";
        const string MusicFolder = "Assets/_Game/Audio/Music";

        public static SoundLibrary LoadOrCreateLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (library == null)
            {
                EnsureFolder("Assets/_Game/Audio");
                library = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            FillEmptySlots(library);
            return library;
        }

        static void FillEmptySlots(SoundLibrary library)
        {
            if (!AssetDatabase.IsValidFolder(SfxFolder)) return;
            SynthSounds.EnsureWhoosh(SfxFolder);
            SynthSounds.EnsurePigeon(SfxFolder);
            StreamLongClips(SfxFolder);
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null)
                .OrderBy(c => c.name)
                .ToArray();

            AudioClip One(string name) => clips.FirstOrDefault(c => c.name == name);
            AudioClip[] Many(string prefix) => clips.Where(c => c.name.StartsWith(prefix)).ToArray();

            if (library.shots == null || library.shots.Length == 0) library.shots = Many("shot_");
            if (library.echo == null) library.echo = One("echo");
            if (library.bolt == null) library.bolt = One("bolt");
            if (library.reload == null) library.reload = One("reload");
            if (library.bodyImpacts == null || library.bodyImpacts.Length == 0) library.bodyImpacts = Many("impact_body_");
            if (library.groundImpacts == null || library.groundImpacts.Length == 0) library.groundImpacts = Many("impact_ground_");
            if (library.bulletWhoosh == null) library.bulletWhoosh = One("bullet_whoosh");
            if (library.glassBreak == null) library.glassBreak = One("glass_break");
            if (library.applause == null) library.applause = One("applause");
            if (library.pigeonFlutter == null) library.pigeonFlutter = One("pigeon_flutter");
            if (library.pigeonCoo == null) library.pigeonCoo = One("pigeon_coo");
            if (library.breathIn == null) library.breathIn = One("breath_in");
            if (library.breathOut == null) library.breathOut = One("breath_out");
            if (library.click == null) library.click = One("ui_click");
            if (library.page == null) library.page = One("ui_page");
            if (library.tag == null) library.tag = One("tag");
            if (library.townAmbience == null) library.townAmbience = One("ambience_town");

            // Music: every clip in Audio/Music, Catmint first (the radio starts on the first one)
            if ((library.music == null || library.music.Length == 0) && AssetDatabase.IsValidFolder(MusicFolder))
            {
                StreamLongClips(MusicFolder);
                library.music = AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                    .Where(c => c != null)
                    .OrderBy(c => c.name.StartsWith("catmint") ? 0 : 1)
                    .ThenBy(c => c.name)
                    .ToArray();
            }

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The looping town sounds for a scene.</summary>
        public static GameObject AddAmbience()
        {
            var go = new GameObject("Town Sounds");
            go.AddComponent<AmbienceLoop>();
            return go;
        }

        /// <summary>Long recordings stream from disk instead of being unpacked into memory.</summary>
        static void StreamLongClips(string folder)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null || clip.length < 20f) continue;
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var settings = importer.defaultSampleSettings;
                if (settings.loadType == AudioClipLoadType.Streaming) continue;
                settings.loadType = AudioClipLoadType.Streaming;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }
}
