using System.Linq;
using SniperGame.Core;
using SniperGame.Input;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>Small helpers shared by the scene and prefab builders.</summary>
    public static class EditorAssetUtil
    {
        public const string ControlSettingsPath = "Assets/_Game/Data/Input/ControlSettings.asset";
        public const string DifficultyFolder = "Assets/_Game/Data/Difficulty";
        public const string BallisticsPath = "Assets/_Game/Data/Weapons/Ballistics_Rifle.asset";
        public const string TargetFolder = "Assets/_Game/Data/Targets";
        public const string LevelFolder = "Assets/_Game/Data/Levels";
        const string MaterialFolder = "Assets/_Game/Materials/Debug";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        public static ControlSettings LoadOrCreateControlSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ControlSettings>(ControlSettingsPath);
            if (settings != null) return settings;

            EnsureFolder(System.IO.Path.GetDirectoryName(ControlSettingsPath).Replace('\\', '/'));
            settings = ScriptableObject.CreateInstance<ControlSettings>();
            AssetDatabase.CreateAsset(settings, ControlSettingsPath);
            return settings;
        }

        /// <summary>
        /// Loads a difficulty asset ("Calm", "Normal" or "Focus"), creating it the first time with the
        /// design-doc values. Your Inspector edits are kept after that.
        /// </summary>
        public static DifficultyProfile LoadOrCreateDifficulty(string name, float breathHoldSeconds)
        {
            string path = $"{DifficultyFolder}/Difficulty_{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(path);
            if (profile != null) return profile;

            EnsureFolder(DifficultyFolder);
            profile = ScriptableObject.CreateInstance<DifficultyProfile>();
            profile.displayName = name;
            profile.breathHoldSeconds = breathHoldSeconds;
            switch (name)
            {
                case "Normal":
                    profile.description = "The standard numbers: 4 s breath, normal sway and wind, no timer.";
                    profile.swayMultiplier = 1f;
                    profile.windMultiplier = 1f;
                    break;
                case "Focus":
                    profile.description = "Stronger wind and sway, and a timer: the target leaves for good when it runs out.";
                    profile.swayMultiplier = 1.3f;
                    profile.windMultiplier = 1.5f;
                    profile.focusTimer = true;
                    break;
                default:
                    profile.description = "Gentle wind, slower sway, 6 s breath, no timer.";
                    profile.swayMultiplier = 0.8f;
                    profile.windMultiplier = 0.5f;
                    profile.windOnHud = true; // only Calm shows the wind on the card
                    profile.partnerHesitationSeconds = 4f; // time for a second bolt before he runs
                    break;
            }
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        /// <summary>
        /// Makes sure Calm, Normal and Focus exist and are listed (in that order) in the catalog the game
        /// loads at runtime: Assets/_Game/Resources/DifficultyCatalog. Returns Calm, the default.
        /// </summary>
        public static DifficultyProfile EnsureDifficulties()
        {
            var calm = LoadOrCreateDifficulty("Calm", 6f);
            var normal = LoadOrCreateDifficulty("Normal", 4f);
            var focus = LoadOrCreateDifficulty("Focus", 4f);

            const string catalogPath = "Assets/_Game/Resources/DifficultyCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<DifficultyCatalog>(catalogPath);
            if (catalog == null)
            {
                EnsureFolder("Assets/_Game/Resources");
                catalog = ScriptableObject.CreateInstance<DifficultyCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            if (catalog.profiles == null || catalog.profiles.Length == 0)
            {
                catalog.profiles = new[] { calm, normal, focus };
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            return calm;
        }

        /// <summary>Loads the rifle's ballistics asset, creating it with the design-doc values the first time.</summary>
        public static BallisticsProfile LoadOrCreateBallistics()
        {
            var profile = AssetDatabase.LoadAssetAtPath<BallisticsProfile>(BallisticsPath);
            if (profile != null) return profile;

            EnsureFolder(System.IO.Path.GetDirectoryName(BallisticsPath).Replace('\\', '/'));
            profile = ScriptableObject.CreateInstance<BallisticsProfile>();
            AssetDatabase.CreateAsset(profile, BallisticsPath);
            return profile;
        }

        /// <summary>Loads a target profile from Assets/_Game/Data/Targets, creating it (Kessler's defaults) the first time.</summary>
        public static TargetProfile LoadOrCreateTargetProfile(string fileName) => LoadOrCreateTargetProfile(fileName, null);

        /// <summary>
        /// Loads a target profile. The first time, creates it and lets <paramref name="fillIn"/> set
        /// its values; after that your Inspector edits are kept.
        /// </summary>
        public static TargetProfile LoadOrCreateTargetProfile(string fileName, System.Action<TargetProfile> fillIn)
        {
            string path = $"{TargetFolder}/{fileName}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<TargetProfile>(path);
            if (profile != null) return profile;

            EnsureFolder(TargetFolder);
            profile = ScriptableObject.CreateInstance<TargetProfile>();
            fillIn?.Invoke(profile);
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        /// <summary>
        /// Loads a level definition from Assets/_Game/Data/Levels. The first time, creates it and lets
        /// <paramref name="fillIn"/> set its values; after that your Inspector edits are kept.
        /// </summary>
        public static LevelDefinition LoadOrCreateLevel(string fileName, System.Action<LevelDefinition> fillIn)
        {
            string path = $"{LevelFolder}/{fileName}.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (level != null) return level;

            EnsureFolder(LevelFolder);
            level = ScriptableObject.CreateInstance<LevelDefinition>();
            fillIn?.Invoke(level);
            AssetDatabase.CreateAsset(level, path);
            return level;
        }

        /// <summary>
        /// Gives a level its optional challenges if it has none yet (so your own edits in the
        /// Inspector are kept). Pass none for a level without challenges.
        /// </summary>
        public static void EnsureChallenges(LevelDefinition level, params Challenge[] challenges)
        {
            if (level.challengeRules != null && level.challengeRules.Length > 0) return;
            level.challengeRules = challenges;
            EditorUtility.SetDirty(level);
        }

        /// <summary>A plain coloured URP material, created once and reused.</summary>
        public static Material GetMaterial(string name, Color color) =>
            GetMaterial(name, color, "Universal Render Pipeline/Lit");

        /// <summary>A flat colour that ignores lighting (tracers, puffs).</summary>
        public static Material GetUnlitMaterial(string name, Color color) =>
            GetMaterial(name, color, "Universal Render Pipeline/Unlit");

        /// <summary>A surface that glows (neon, lamp shades): <paramref name="glow"/> above 1 blooms at night.</summary>
        public static Material GetEmissiveMaterial(string name, Color color, float glow = 3f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            EnsureFolder(MaterialFolder);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * glow);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>See-through, glossy glass (window panes). The colour's alpha is how much of it you see.</summary>
        public static Material GetGlassMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            EnsureFolder(MaterialFolder);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            // URP Lit, switched to Transparent / Alpha blending (what the material Inspector does)
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_Smoothness", 0.9f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material GetMaterial(string name, Color color, string shaderName)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            EnsureFolder(MaterialFolder);
            var shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
            mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Sets a private [SerializeField] object reference, as if dragged in the Inspector.</summary>
        public static void SetRef(Object component, string field, Object value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefArray(Object component, string field, Object[] values)
        {
            var so = new SerializedObject(component);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object component, string field, float value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector3(Object component, string field, Vector3 value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).vector3Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInt(Object component, string field, int value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object component, string field, bool value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object component, string field, string value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Puts a scene first in Build Settings (the scene the game opens with) and drops entries whose scene file no longer exists.</summary>
        public static void AddSceneToBuildSettingsFirst(string path)
        {
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.path != path && System.IO.File.Exists(s.path))
                .ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Adds a scene to Build Settings if it's missing (at the end), keeping the order of the others.</summary>
        public static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes
                .Where(s => System.IO.File.Exists(s.path))
                .ToList();
            if (!scenes.Any(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
