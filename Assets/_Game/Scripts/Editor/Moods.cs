using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Each place's own time of day (Milestone 7d), on top of the shared golden-hour look (LookBuilder): the sun's
    /// height, direction and colour, the ambient light, the haze, the sky (its own Cozy Sky material) and the colour
    /// grade (its own Volume profile). All warm and cosy, but a morning market, a bright harbour, an evening toast,
    /// a crisp mountain, a sunset gala and the dam at dusk. The sun always sits behind or beside the vantage points,
    /// never in the scope. A daily place wears its level's mood. Numbers are rewritten on every build, so tweak them here.
    /// The Rain District keeps its stormy night (LookBuilder.ApplyNight); the safehouse its own window light.
    /// </summary>
    public static class Moods
    {
        const string Folder = "Assets/_Game/Rendering/Moods";

        public class Mood
        {
            public string name;
            // The sun: height above the horizon, and the compass direction its light travels (0 = towards +Z)
            public float sunHeight, sunHeading, sunIntensity = 1.5f, shadowStrength = 0.75f;
            public Color sunColour;
            public Color ambientSky, ambientEquator, ambientGround;
            public Color fogColour;
            public float fogStart = 150f, fogEnd = 1600f;
            // Sky
            public Color zenith, horizon, sunGlowColour, cloudLit, cloudShade;
            public float sunGlow = 0.8f, cloudCover = 0.5f, stars;
            // Colour grade
            public float temperature = 5f, tint = 3f, exposure = 0.15f, contrast = 8f, saturation = 6f;
        }

        // Which mood each scene wears
        static readonly Dictionary<string, string> SceneMood = new Dictionary<string, string>
        {
            { "L01_RooftopTraining", "Street" }, { "Daily_Street", "Street" },
            { "L02_MarketSquare", "Market" }, { "Daily_Market", "Market" },
            { "L03_HarborDocks", "Harbor" }, { "Daily_Harbor", "Harbor" },
            { "L04_GrandHotel", "Hotel" }, { "Daily_Hotel", "Hotel" },
            { "L05_MountainPass", "Mountain" }, { "Daily_Mountain", "Mountain" },
            { "L07_EmbassyGala", "Gala" }, { "Daily_Gala", "Gala" },
            { "L08_TheDam", "Dam" }, { "Daily_Dam", "Dam" },
            { "ScopeTest", "Range" }
        };

        static readonly Dictionary<string, Mood> All = new Dictionary<string, Mood>
        {
            // The old street: late-afternoon gold, as it has always looked (the reference)
            ["Street"] = new Mood
            {
                name = "Street", sunHeight = 20f, sunHeading = 305f, sunColour = new Color(1f, 0.87f, 0.72f),
                ambientSky = new Color(0.58f, 0.66f, 0.80f), ambientEquator = new Color(0.84f, 0.77f, 0.68f), ambientGround = new Color(0.40f, 0.34f, 0.28f),
                fogColour = new Color(0.88f, 0.84f, 0.78f),
                zenith = new Color(0.30f, 0.52f, 0.84f), horizon = new Color(0.98f, 0.84f, 0.66f), sunGlowColour = new Color(1f, 0.68f, 0.38f),
                cloudLit = new Color(1f, 0.95f, 0.86f), cloudShade = new Color(0.70f, 0.64f, 0.72f)
            },
            // Market Square: morning gold, a higher sun than the street, a fresher blue sky and fewer clouds
            ["Market"] = new Mood
            {
                name = "Market", sunHeight = 30f, sunHeading = 35f, sunIntensity = 1.6f, sunColour = new Color(1f, 0.92f, 0.79f),
                ambientSky = new Color(0.60f, 0.70f, 0.84f), ambientEquator = new Color(0.85f, 0.79f, 0.70f), ambientGround = new Color(0.40f, 0.35f, 0.29f),
                fogColour = new Color(0.89f, 0.85f, 0.78f), fogStart = 180f, fogEnd = 1800f,
                zenith = new Color(0.30f, 0.55f, 0.88f), horizon = new Color(0.97f, 0.86f, 0.70f), sunGlowColour = new Color(1f, 0.80f, 0.54f), sunGlow = 0.6f,
                cloudLit = new Color(1f, 0.97f, 0.90f), cloudShade = new Color(0.74f, 0.70f, 0.76f), cloudCover = 0.38f,
                temperature = 3f, tint = 2f, exposure = 0.12f, saturation = 10f
            },
            // Harbor Docks: a bright sea breeze, a clear blue sky, a cool sea haze that reaches far
            ["Harbor"] = new Mood
            {
                name = "Harbor", sunHeight = 38f, sunHeading = 300f, sunIntensity = 1.65f, sunColour = new Color(1f, 0.93f, 0.82f),
                ambientSky = new Color(0.58f, 0.70f, 0.88f), ambientEquator = new Color(0.80f, 0.79f, 0.74f), ambientGround = new Color(0.38f, 0.36f, 0.32f),
                fogColour = new Color(0.80f, 0.85f, 0.88f), fogStart = 200f, fogEnd = 2200f,
                zenith = new Color(0.22f, 0.46f, 0.84f), horizon = new Color(0.88f, 0.88f, 0.86f), sunGlowColour = new Color(1f, 0.86f, 0.62f), sunGlow = 0.5f,
                cloudLit = new Color(1f, 0.99f, 0.96f), cloudShade = new Color(0.72f, 0.74f, 0.82f), cloudCover = 0.42f,
                temperature = 0f, tint = 0f, exposure = 0.1f, contrast = 9f, saturation = 10f
            },
            // Grand Hotel: the evening terrace for the toast, a low orange sun and a pink-peach sky
            ["Hotel"] = new Mood
            {
                name = "Hotel", sunHeight = 12f, sunHeading = 320f, sunIntensity = 1.4f, sunColour = new Color(1f, 0.78f, 0.58f), shadowStrength = 0.7f,
                ambientSky = new Color(0.56f, 0.58f, 0.78f), ambientEquator = new Color(0.90f, 0.74f, 0.64f), ambientGround = new Color(0.40f, 0.32f, 0.28f),
                fogColour = new Color(0.92f, 0.80f, 0.72f),
                zenith = new Color(0.36f, 0.44f, 0.72f), horizon = new Color(1f, 0.76f, 0.58f), sunGlowColour = new Color(1f, 0.62f, 0.38f), sunGlow = 1.1f,
                cloudLit = new Color(1f, 0.86f, 0.76f), cloudShade = new Color(0.62f, 0.54f, 0.68f), cloudCover = 0.5f,
                temperature = 12f, tint = 5f, exposure = 0.18f, saturation = 8f
            },
            // Mountain Pass: a crisp clear afternoon, a deep blue sky and a cool far haze
            ["Mountain"] = new Mood
            {
                name = "Mountain", sunHeight = 35f, sunHeading = 345f, sunIntensity = 1.7f, sunColour = new Color(1f, 0.93f, 0.82f),
                ambientSky = new Color(0.56f, 0.68f, 0.88f), ambientEquator = new Color(0.78f, 0.79f, 0.76f), ambientGround = new Color(0.36f, 0.34f, 0.30f),
                fogColour = new Color(0.78f, 0.84f, 0.90f), fogStart = 250f, fogEnd = 3000f,
                zenith = new Color(0.22f, 0.45f, 0.85f), horizon = new Color(0.85f, 0.88f, 0.90f), sunGlowColour = new Color(1f, 0.86f, 0.64f), sunGlow = 0.5f,
                cloudLit = new Color(1f, 1f, 0.97f), cloudShade = new Color(0.72f, 0.75f, 0.84f), cloudCover = 0.32f,
                temperature = -3f, tint = 0f, exposure = 0.12f, contrast = 10f, saturation = 10f
            },
            // Embassy Gala: sunset, a very low rosy sun, a violet-peach sky and a warm haze
            ["Gala"] = new Mood
            {
                name = "Gala", sunHeight = 9f, sunHeading = 10f, sunIntensity = 1.3f, sunColour = new Color(1f, 0.68f, 0.50f), shadowStrength = 0.65f,
                ambientSky = new Color(0.54f, 0.54f, 0.76f), ambientEquator = new Color(0.90f, 0.70f, 0.62f), ambientGround = new Color(0.40f, 0.31f, 0.30f),
                fogColour = new Color(0.90f, 0.76f, 0.70f), fogStart = 300f, fogEnd = 2400f, // a clear view to the gazebo
                zenith = new Color(0.30f, 0.35f, 0.64f), horizon = new Color(1f, 0.68f, 0.52f), sunGlowColour = new Color(1f, 0.56f, 0.36f), sunGlow = 1.4f,
                cloudLit = new Color(1f, 0.80f, 0.68f), cloudShade = new Color(0.52f, 0.45f, 0.62f), cloudCover = 0.55f,
                temperature = 11f, tint = 5f, exposure = 0.18f, contrast = 10f, saturation = 9f
            },
            // The Dam: dusk in clear mountain air, the sun on the horizon, deep blue overhead, the first faint stars
            ["Dam"] = new Mood
            {
                name = "Dam", sunHeight = 8f, sunHeading = 80f, sunIntensity = 1.2f, sunColour = new Color(1f, 0.72f, 0.56f), shadowStrength = 0.65f,
                ambientSky = new Color(0.46f, 0.50f, 0.70f), ambientEquator = new Color(0.78f, 0.66f, 0.64f), ambientGround = new Color(0.32f, 0.28f, 0.28f),
                fogColour = new Color(0.74f, 0.70f, 0.74f), fogStart = 700f, fogEnd = 4500f, // the Broker is 600–850 m away
                zenith = new Color(0.18f, 0.26f, 0.52f), horizon = new Color(0.98f, 0.72f, 0.56f), sunGlowColour = new Color(1f, 0.58f, 0.40f), sunGlow = 1.2f,
                cloudLit = new Color(1f, 0.82f, 0.72f), cloudShade = new Color(0.44f, 0.42f, 0.58f), cloudCover = 0.35f, stars = 0.12f,
                temperature = 8f, tint = 5f, exposure = 0.25f, saturation = 8f
            },
            // The practice range: a soft morning
            ["Range"] = new Mood
            {
                name = "Range", sunHeight = 28f, sunHeading = 20f, sunIntensity = 1.55f, sunColour = new Color(1f, 0.93f, 0.82f),
                ambientSky = new Color(0.60f, 0.70f, 0.84f), ambientEquator = new Color(0.82f, 0.79f, 0.72f), ambientGround = new Color(0.40f, 0.36f, 0.30f),
                fogColour = new Color(0.86f, 0.87f, 0.84f), fogStart = 180f, fogEnd = 1800f,
                zenith = new Color(0.34f, 0.58f, 0.88f), horizon = new Color(0.95f, 0.89f, 0.78f), sunGlowColour = new Color(1f, 0.82f, 0.56f), sunGlow = 0.6f,
                cloudLit = new Color(1f, 0.98f, 0.93f), cloudShade = new Color(0.74f, 0.73f, 0.80f), cloudCover = 0.4f,
                temperature = 2f, tint = 2f, exposure = 0.18f, saturation = 7f
            }
        };

        /// <summary>Lights the open scene with the mood for <paramref name="sceneName"/> (nothing if it has none). Call after the look is set.</summary>
        public static void ApplyFor(string sceneName)
        {
            if (SceneMood.TryGetValue(sceneName, out var key)) Apply(All[key]);
        }

        static void Apply(Mood m)
        {
            var sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(m.sunHeight, m.sunHeading, 0f);
                sun.color = m.sunColour;
                sun.intensity = m.sunIntensity;
                sun.shadowStrength = m.shadowStrength;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m.ambientSky;
            RenderSettings.ambientEquatorColor = m.ambientEquator;
            RenderSettings.ambientGroundColor = m.ambientGround;
            RenderSettings.fogColor = m.fogColour;
            RenderSettings.fogStartDistance = m.fogStart;
            RenderSettings.fogEndDistance = m.fogEnd;
            RenderSettings.skybox = Sky(m);
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (volume.isGlobal) volume.sharedProfile = Grade(m);
        }

        /// <summary>The mood's own Cozy Sky material: the golden-hour sky, recoloured.</summary>
        static Material Sky(Mood m)
        {
            string path = $"{Folder}/Sky_{m.name}.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                EnsureFolder(Folder);
                sky = new Material(Shader.Find("SniperGame/Cozy Sky"));
                AssetDatabase.CreateAsset(sky, path);
            }
            LookBuilder.CozyDay(sky);
            sky.SetColor("_ZenithColor", m.zenith);
            sky.SetColor("_HorizonColor", m.horizon);
            sky.SetColor("_SunGlowColor", m.sunGlowColour);
            sky.SetFloat("_SunGlow", m.sunGlow);
            sky.SetColor("_CloudLit", m.cloudLit);
            sky.SetColor("_CloudShade", m.cloudShade);
            sky.SetFloat("_CloudCover", m.cloudCover);
            sky.SetFloat("_Stars", m.stars);
            EditorUtility.SetDirty(sky);
            return sky;
        }

        /// <summary>The mood's own colour grade: the golden-hour grade (tone mapping, white balance, colour, bloom, vignette) retuned.</summary>
        static VolumeProfile Grade(Mood m)
        {
            string path = $"{Folder}/Look_{m.name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                EnsureFolder(Folder);
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            Get<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var white = Get<WhiteBalance>(profile);
            white.temperature.Override(m.temperature);
            white.tint.Override(m.tint);
            var colour = Get<ColorAdjustments>(profile);
            colour.postExposure.Override(m.exposure);
            colour.contrast.Override(m.contrast);
            colour.saturation.Override(m.saturation);
            colour.colorFilter.Override(new Color(1f, 0.985f, 0.965f));
            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.88f, 0.72f));
            var vignette = Get<Vignette>(profile);
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.25f, 0.15f, 0.08f));
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing)) return existing;
            var component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile); // stored inside the profile asset
            return component;
        }

        /// <summary>Re-lights every built scene that has a mood, without rebuilding it.</summary>
        [MenuItem("SniperGame/Setup/Apply Moods (all scenes)")]
        public static string ApplyEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(entry.path);
                if (!SceneMood.ContainsKey(name)) continue;
                var scene = EditorSceneManager.OpenScene(entry.path);
                ApplyFor(name);
                EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{name}: {SceneMood[name]}");
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            return log.ToString();
        }
    }
}
