using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// The golden-hour look shared by every scene: a low warm sun with soft shadows, a warm sky and
    /// ambient light, a gentle distance haze, and a soft colour grade (post-processing Volume).
    /// The sky material and the Volume profile live in Assets/_Game/Rendering and are created once,
    /// so you can tweak them in the Inspector and your changes are kept.
    /// </summary>
    public static class LookBuilder
    {
        const string Folder = "Assets/_Game/Rendering";
        const string ProfilePath = Folder + "/GoldenHour_Volume.asset";
        const string SkyPath = Folder + "/GoldenHour_Sky.mat";

        /// <summary>Apply the look to the open scene (call after NewScene; uses the scene's default light as the sun).</summary>
        public static void ApplyToScene()
        {
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.name = "Sun (golden hour)";
                sun.transform.rotation = Quaternion.Euler(20f, -55f, 0f); // low, from behind-right of the rooftop
                sun.color = new Color(1f, 0.87f, 0.72f);
                sun.intensity = 1.5f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.75f;
                RenderSettings.sun = sun;
            }

            RenderSettings.skybox = Sky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.66f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.77f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.40f, 0.34f, 0.28f);

            // Warm haze: 300 m away is about 14% hazy, so distance reads without hiding targets
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.88f, 0.84f, 0.78f);
            RenderSettings.fogStartDistance = 150f;
            RenderSettings.fogEndDistance = 1600f;

            var look = new GameObject("Golden Hour Look");
            var volume = look.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile();

            MatteMaterials();
            LongerShadows();
        }

        const string NightProfilePath = Folder + "/Night_Volume.asset";
        const string NightSkyPath = Folder + "/Night_Sky.mat";

        /// <summary>
        /// The night look (Rain District): a cool moon instead of the sun, a dark blue sky, a dim blue ambient,
        /// rainy haze, a colour grade that lets neon glow, and a lightning light (dark until a Thunderstorm
        /// flashes it). Returns the lightning light. Call after NewScene, instead of ApplyToScene.
        /// </summary>
        public static Light ApplyNight()
        {
            var moon = Object.FindFirstObjectByType<Light>();
            if (moon != null)
            {
                moon.name = "Moon";
                moon.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
                moon.color = new Color(0.62f, 0.72f, 0.95f);
                moon.intensity = 0.35f;
                moon.shadows = LightShadows.Soft;
                moon.shadowStrength = 0.6f;
                RenderSettings.sun = moon;
            }

            RenderSettings.skybox = NightSky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.20f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.15f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.09f);
            // Shiny wet surfaces would otherwise reflect the bright default (daytime) sky
            RenderSettings.reflectionIntensity = 0.12f;

            // Rain haze: thicker than by day, dark blue
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.12f, 0.14f, 0.20f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 900f;

            var look = new GameObject("Night Look");
            var volume = look.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = NightProfile();
            look.AddComponent<SniperGame.World.NightSettings>();

            var flash = new GameObject("Lightning").AddComponent<Light>();
            flash.type = LightType.Directional;
            flash.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            flash.color = new Color(0.85f, 0.90f, 1f);
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;

            MatteMaterials();
            LongerShadows();
            return flash;
        }

        static Material NightSky()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(NightSkyPath);
            if (sky == null)
            {
                EnsureFolder(Folder);
                sky = new Material(Shader.Find("SniperGame/Cozy Sky"));
                AssetDatabase.CreateAsset(sky, NightSkyPath);
            }
            if (sky.shader.name != "SniperGame/Cozy Sky") CozyNight(sky);
            return sky;
        }

        static VolumeProfile NightProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfilePath);
            if (profile != null) return profile;
            EnsureFolder(Folder);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, NightProfilePath);

            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var colour = Add<ColorAdjustments>(profile);
            colour.postExposure.Override(0.5f);   // dark, but readable through a scope
            colour.contrast.Override(10f);
            colour.saturation.Override(10f);
            var bloom = Add<Bloom>(profile);       // neon and lamps glow in the rain
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(1.4f);
            bloom.scatter.Override(0.7f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(new Color(0.02f, 0.03f, 0.08f));

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>Turns on post-processing (the colour grade) and edge smoothing for a camera.</summary>
        public static void SetUpCamera(Camera cam)
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;
        }

        /// <summary>
        /// The golden-hour sky: our Cozy Sky shader (a warm horizon, a blue top, soft drifting clouds lit by the sun).
        /// Every scene uses this one material, so changing it changes them all.
        /// </summary>
        static Material Sky()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (sky == null)
            {
                EnsureFolder(Folder);
                sky = new Material(Shader.Find("SniperGame/Cozy Sky"));
                AssetDatabase.CreateAsset(sky, SkyPath);
            }
            if (sky.shader.name != "SniperGame/Cozy Sky" || !Mathf.Approximately(sky.GetFloat("_CloudSoftness"), 0.07f)) CozyDay(sky);
            return sky;
        }

        /// <summary>Turns a sky material into the golden-hour Cozy Sky.</summary>
        public static void CozyDay(Material sky)
        {
            sky.shader = Shader.Find("SniperGame/Cozy Sky");
            sky.SetColor("_ZenithColor", new Color(0.30f, 0.52f, 0.84f));
            sky.SetColor("_HorizonColor", new Color(0.98f, 0.84f, 0.66f));
            sky.SetFloat("_HorizonSharpness", 1.3f);   // the warm band stays low, the blue reaches down
            sky.SetColor("_GroundColor", new Color(0.62f, 0.56f, 0.50f));
            sky.SetColor("_SunGlowColor", new Color(1.00f, 0.68f, 0.38f));
            sky.SetFloat("_SunGlow", 0.8f);
            sky.SetFloat("_SunRadius", 0.35f); // a touch bigger than the real sun (0.27°), so it reads, but never fills the scope
            sky.SetColor("_CloudLit", new Color(1.00f, 0.95f, 0.86f));
            sky.SetColor("_CloudShade", new Color(0.70f, 0.64f, 0.72f));
            sky.SetFloat("_CloudCover", 0.5f);
            sky.SetFloat("_CloudSoftness", 0.07f);
            sky.SetFloat("_CloudScale", 0.9f);
            sky.SetFloat("_Stars", 0f);
            EditorUtility.SetDirty(sky);
        }

        /// <summary>Turns a sky material into the stormy night Cozy Sky (dark clouds with moonlit edges, a few stars).</summary>
        public static void CozyNight(Material sky)
        {
            sky.shader = Shader.Find("SniperGame/Cozy Sky");
            sky.SetColor("_ZenithColor", new Color(0.04f, 0.06f, 0.12f));
            sky.SetColor("_HorizonColor", new Color(0.12f, 0.15f, 0.24f));
            sky.SetColor("_GroundColor", new Color(0.06f, 0.06f, 0.08f));
            sky.SetColor("_SunGlowColor", new Color(0.30f, 0.38f, 0.55f));
            sky.SetFloat("_SunGlow", 0.4f);
            sky.SetFloat("_SunRadius", 0.3f); // the moon
            sky.SetColor("_CloudLit", new Color(0.30f, 0.34f, 0.46f));
            sky.SetColor("_CloudShade", new Color(0.08f, 0.09f, 0.13f));
            sky.SetFloat("_CloudCover", 0.7f);   // a storm: mostly overcast, a few gaps
            sky.SetFloat("_CloudSpeed", 0.012f);
            sky.SetFloat("_Stars", 0.6f);
            EditorUtility.SetDirty(sky);
        }

        static VolumeProfile Profile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null) return profile;

            EnsureFolder(Folder);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            // Soft film-like tone mapping, keeping pastels gentle
            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);

            // A touch warmer and a little richer
            var white = Add<WhiteBalance>(profile);
            white.temperature.Override(5f);
            white.tint.Override(3f);

            var colour = Add<ColorAdjustments>(profile);
            colour.postExposure.Override(0.15f);
            colour.contrast.Override(8f);
            colour.saturation.Override(6f);
            colour.colorFilter.Override(new Color(1f, 0.985f, 0.965f));

            // A soft glow on the brightest bits (sky near the sun, the honey HUD colours)
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.88f, 0.72f));

            // Gently darker, warm corners
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.25f, 0.15f, 0.08f));

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile); // stored inside the profile asset
            return component;
        }

        /// <summary>Flat, chalky surfaces suit the low-poly style: take the plastic shine off the placeholder materials.</summary>
        static void MatteMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Game/Materials" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null || !mat.HasProperty("_Smoothness") || Mathf.Approximately(mat.GetFloat("_Smoothness"), 0.12f)) continue;
                if (mat.name.Contains("Glass") || mat.name.Contains("Wet")) continue; // these are meant to shine
                mat.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(mat);
            }
        }

        /// <summary>Shadows out to 400 m (the URP default of 50 m left the street at 100–300 m without any).</summary>
        static void LongerShadows()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset urp && urp.shadowDistance < 400f)
            {
                urp.shadowDistance = 400f;
                urp.shadowCascadeCount = 4;
                EditorUtility.SetDirty(urp);
            }
        }
    }
}
