using System.Collections.Generic;
using SniperGame.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Each place's sound (Milestone 7e), on top of what its builder already sets up (the town, market, harbour,
    /// mountain, rain, gala and canyon ambiences): the shot's echo (PlaceAcoustics: a quick slap in a street, a long
    /// roll at the dam, little over open water), an extra ambience layer where a place was missing one (the hotel's
    /// café terrace, the dam's spillway), and the range's countryside instead of the town. Like Moods, keyed by scene
    /// name, called by the builders before they save, and re-applied to built scenes from the menu.
    /// </summary>
    public static class SoundScapes
    {
        const string Sfx = "Assets/_Game/Audio/Sfx/";

        class Scape
        {
            public float echoDelay, echoVolume, echoMuffle;
            public string extraLayer;       // a second ambience, looping softly
            public float extraVolume = 0.4f;
            public string townClip;         // replaces the default town ambience
        }

        static readonly Scape Street = new Scape { echoDelay = 0.3f, echoVolume = 0.45f, echoMuffle = 0.6f };
        static readonly Scape Market = new Scape { echoDelay = 0.25f, echoVolume = 0.5f, echoMuffle = 0.55f };     // an enclosed square
        static readonly Scape Harbor = new Scape { echoDelay = 0.6f, echoVolume = 0.25f, echoMuffle = 0.75f };     // open water, far warehouses
        static readonly Scape Hotel = new Scape { echoDelay = 0.3f, echoVolume = 0.45f, echoMuffle = 0.6f, extraLayer = "ambience_terrace.ogg", extraVolume = 0.35f };
        static readonly Scape Mountain = new Scape { echoDelay = 1.1f, echoVolume = 0.5f, echoMuffle = 0.8f };     // a long roll off the slopes
        static readonly Scape Rain = new Scape { echoDelay = 0.3f, echoVolume = 0.35f, echoMuffle = 0.7f };        // the rain dampens it
        static readonly Scape Gala = new Scape { echoDelay = 0.4f, echoVolume = 0.45f, echoMuffle = 0.65f };
        static readonly Scape Dam = new Scape { echoDelay = 1.4f, echoVolume = 0.55f, echoMuffle = 0.8f, extraLayer = "ambience_spillway.wav", extraVolume = 0.5f };
        static readonly Scape Range = new Scape { echoDelay = 0.7f, echoVolume = 0.3f, echoMuffle = 0.75f, townClip = "ambience_countryside.ogg" }; // open fields

        static readonly Dictionary<string, Scape> SceneScape = new Dictionary<string, Scape>
        {
            { "L01_RooftopTraining", Street }, { "Daily_Street", Street },
            { "L02_MarketSquare", Market }, { "Daily_Market", Market },
            { "L03_HarborDocks", Harbor }, { "Daily_Harbor", Harbor },
            { "L04_GrandHotel", Hotel }, { "Daily_Hotel", Hotel },
            { "L05_MountainPass", Mountain }, { "Daily_Mountain", Mountain },
            { "L06_RainDistrict", Rain }, { "Daily_Rain", Rain },
            { "L07_EmbassyGala", Gala }, { "Daily_Gala", Gala },
            { "L08_TheDam", Dam }, { "Daily_Dam", Dam },
            { "ScopeTest", Range }
        };

        /// <summary>Sets up the open scene's echo and extra sound for <paramref name="sceneName"/>. Safe to call again.</summary>
        public static void ApplyFor(string sceneName)
        {
            if (!SceneScape.TryGetValue(sceneName, out var s)) return;

            var acoustics = Object.FindFirstObjectByType<PlaceAcoustics>();
            if (acoustics == null) acoustics = new GameObject("Place Acoustics").AddComponent<PlaceAcoustics>();
            acoustics.echoDelay = s.echoDelay;
            acoustics.echoVolume = s.echoVolume;
            acoustics.echoMuffle = s.echoMuffle;
            EditorUtility.SetDirty(acoustics);

            var extra = GameObject.Find("Extra Sounds");
            if (s.extraLayer == null)
            {
                if (extra != null) Object.DestroyImmediate(extra);
            }
            else
            {
                if (extra == null) extra = new GameObject("Extra Sounds");
                var loop = extra.GetComponent<AmbienceLoop>() ?? extra.AddComponent<AmbienceLoop>();
                SetRef(loop, "clip", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + s.extraLayer));
                SetFloat(loop, "volume", s.extraVolume);
            }

            if (s.townClip != null)
            {
                var town = GameObject.Find("Town Sounds");
                if (town != null) SetRef(town.GetComponent<AmbienceLoop>(), "clip", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + s.townClip));
            }
        }

        /// <summary>Gives every built scene its echo and sounds, without rebuilding it.</summary>
        [MenuItem("SniperGame/Setup/Apply Sound Scapes (all scenes)")]
        public static string ApplyEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(entry.path);
                if (!SceneScape.ContainsKey(name)) continue;
                var scene = EditorSceneManager.OpenScene(entry.path);
                ApplyFor(name);
                EditorSceneManager.SaveScene(scene);
                log.AppendLine(name);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            return log.ToString();
        }
    }
}
