using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Cuts the game's sound effects out of the raw CC0 recordings in Assets/_Game/Audio/Source and saves
    /// them, named by role, into Assets/_Game/Audio/Sfx (where AudioBuilder picks them up).
    /// Alternative cuts for you to audition go to Assets/_Game/Audio/Source/Cuts; to use one, drag it
    /// into the matching slot of the SoundLibrary asset.
    /// Menu: SniperGame > Setup > Cut Sounds. Safe to run again (it overwrites the cuts).
    /// </summary>
    public static class SoundCutter
    {
        const string Source = "Assets/_Game/Audio/Source/";
        const string Sfx = "Assets/_Game/Audio/Sfx/";
        const string Alternatives = "Assets/_Game/Audio/Source/Cuts/";

        [MenuItem("SniperGame/Setup/Cut Sounds")]
        public static void CutAll()
        {
            // Rifle: the whole shot with its outdoor tail; the echo with a long dying rumble
            // The shot: a real bolt-action rifle (Lee-Enfield .303) since 7e; the old shotgun recording (shot_bsb2853.ogg) stays in Source
            Cut("shot_leeenfield_fs450853.mp3", Sfx + "shot_01.wav", startsNear: 0f, padBefore: 0.005f, tail: 1.1f, fadeOut: 0.3f);
            Cut("echo_nenadsimic.wav", Sfx + "echo.wav", startsNear: 0f, tail: 3.8f, fadeOut: 0.8f);
            Cut("reload_bsb1988.ogg", Sfx + "reload.wav", startsNear: 0.33f, padBefore: 0.3f, tail: 0.35f);

            // Bolt: two loud clacks close together (the tightest "clack-clack" group in the recording)
            Cut("bolt_lfa_equipment_clicks3.wav", Sfx + "bolt.wav", startsNear: 20.85f, mergeGap: 0.4f, tail: 0.15f);
            Cut("bolt_lfa_equipment_clicks3.wav", Alternatives + "bolt_alt_three_clacks.wav", startsNear: 2.79f, mergeGap: 0.4f, tail: 0.15f);
            Cut("bolt_lfa_equipment_clicks3.wav", Alternatives + "bolt_alt_quick_pair.wav", startsNear: 13.12f, mergeGap: 0.4f, tail: 0.15f);

            // Impacts: three of the nine canvas-bag thuds for bodies and dummies; the dirt thud for the ground
            Cut("body_bsb0576.ogg", Sfx + "impact_body_01.wav", startsNear: 0.92f, tail: 0.25f);
            Cut("body_bsb0576.ogg", Sfx + "impact_body_02.wav", startsNear: 1.77f, tail: 0.25f);
            Cut("body_bsb0576.ogg", Sfx + "impact_body_03.wav", startsNear: 3.36f, tail: 0.25f);
            Cut("ground_bsb1837.ogg", Sfx + "impact_ground_01.wav", startsNear: 0.54f, padBefore: 0.05f, tail: 0.35f);

            // Breath: one in-out pair from the slow breathing (the first of each pair is the breath in)
            Cut("breath_bsb2195.ogg", Sfx + "breath_in.wav", startsNear: 22.8f, threshold: -16f, mergeGap: 0.3f, padBefore: 0.25f, tail: 0.35f, fadeOut: 0.25f, peakDb: -3f);
            Cut("breath_bsb2195.ogg", Sfx + "breath_out.wav", startsNear: 24.1f, threshold: -16f, mergeGap: 0.3f, padBefore: 0.25f, tail: 0.35f, fadeOut: 0.25f, peakDb: -3f);
            Cut("breath_bsb2195.ogg", Alternatives + "breath_in_alt.wav", startsNear: 4.1f, threshold: -16f, mergeGap: 0.3f, padBefore: 0.25f, tail: 0.35f, fadeOut: 0.25f, peakDb: -3f);
            Cut("breath_bsb2195.ogg", Alternatives + "breath_out_alt.wav", startsNear: 5.4f, threshold: -16f, mergeGap: 0.3f, padBefore: 0.25f, tail: 0.35f, fadeOut: 0.25f, peakDb: -3f);

            Cut("page_bsb0164.ogg", Sfx + "ui_page.wav", startsNear: 0.13f, padBefore: 0.1f, tail: 0.2f, peakDb: -3f);

            // Helicopter: a steady stretch with both rotors turning (loops on the pad), and the takeoff as it fades away
            CutRange("helicopter_bsb2732.ogg", Sfx + "helicopter_idle.wav", 102f, 134f, loopCrossfade: 2f, peakDb: -4f);
            CutRange("helicopter_bsb2732.ogg", Sfx + "helicopter_takeoff.wav", 156f, 224f, fadeOut: 6f, peakDb: -1f);

            // The dam's spillway: a minute of mountain torrent with its highs rolled off, so it roars from afar
            CutRange("torrent_bsb3222.ogg", Sfx + "ambience_spillway.wav", 20f, 80f, fadeOut: 1f, peakDb: -3f, lowPassHz: 700f);

            AssetDatabase.Refresh();
            Debug.Log("[SniperGame] Sounds cut into Assets/_Game/Audio/Sfx (alternatives in Source/Cuts).");
        }

        /// <summary>Save a fixed stretch of a recording (a steady engine, a takeoff).</summary>
        static void CutRange(string sourceFile, string outPath, float startSeconds, float endSeconds,
            float loopCrossfade = 0f, float fadeOut = 0.5f, float peakDb = -1f, float lowPassHz = 0f)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Source + sourceFile);
            if (clip == null)
            {
                Debug.LogWarning($"[SoundCutter] Missing source {sourceFile}; skipped {outPath}.");
                return;
            }
            AudioSlicer.SaveRange(clip, startSeconds, endSeconds, outPath, loopCrossfade, fadeOut: fadeOut, peakDb: peakDb, lowPassHz: lowPassHz);
        }

        /// <summary>Find the sound that starts nearest <paramref name="startsNear"/> seconds and save it.</summary>
        static void Cut(string sourceFile, string outPath, float startsNear, float threshold = -24f, float mergeGap = 0.12f,
            float padBefore = 0.015f, float tail = 0.25f, float fadeOut = 0.06f, float peakDb = -1f)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Source + sourceFile);
            if (clip == null)
            {
                Debug.LogWarning($"[SoundCutter] Missing source {sourceFile}; skipped {outPath}.");
                return;
            }

            var pieces = AudioSlicer.Find(clip, threshold, mergeGap);
            if (pieces.Count == 0)
            {
                Debug.LogWarning($"[SoundCutter] No sound found in {sourceFile}; skipped {outPath}.");
                return;
            }

            var piece = pieces.OrderBy(p => Mathf.Abs(p.Start / (float)clip.frequency - startsNear)).First();
            EditorAssetUtil.EnsureFolder(System.IO.Path.GetDirectoryName(outPath).Replace('\\', '/'));
            AudioSlicer.Save(clip, piece, outPath, padBefore, tail, fadeOut, peakDb);
        }
    }
}
