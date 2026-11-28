using SniperGame.Mission;
using SniperGame.World;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Pieces for night levels: rain that follows the camera, street lamps that really light the street,
    /// wet shiny paving, and a thunderstorm. Use after LookBuilder.ApplyNight.
    /// </summary>
    public static class NightKitBuilder
    {
        /// <summary>Rain streaks in a box above whichever position you're at (RainFall moves it with the camera).</summary>
        public static RainFall Rain(float dropsPerSecond = 1400f)
        {
            var go = new GameObject("Rain");
            var rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 1.8f;
            main.startSpeed = 0f;
            main.startSize = 0.05f;
            main.maxParticles = 5000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.82f, 0.95f, 0.4f);
            var emission = rain.emission;
            emission.rateOverTime = dropsPerSecond;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 1f, 50f);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(-9f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch; // streaks along the fall
            renderer.velocityScale = 0.08f;
            renderer.lengthScale = 2f;
            // Never wider than a sliver of the screen, so drops right in front of the scope don't become bars at 12x
            renderer.maxParticleSize = 0.006f;
            renderer.sharedMaterial = RainMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.AddComponent<RainFall>();
        }

        static Material RainMaterial()
        {
            const string path = "Assets/_Game/Materials/Night_Rain.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetFloat("_Surface", 1f); // transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>A street lamp: a post, a glowing shade and a warm point light that lights the ground below.</summary>
        public static Light StreetLamp(Transform parent, Vector3 foot, float height = 5f, float range = 16f, float intensity = 4f)
        {
            var lamp = new GameObject("Street Lamp").transform;
            lamp.SetParent(parent);
            lamp.position = foot;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Post";
            post.transform.SetParent(lamp, false);
            post.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            post.transform.localScale = new Vector3(0.14f, height / 2f, 0.14f);
            post.GetComponent<Renderer>().sharedMaterial = GetMaterial("Night_LampPost", new Color(0.18f, 0.19f, 0.22f));
            Object.DestroyImmediate(post.GetComponent<Collider>());
            var shade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shade.name = "Shade";
            shade.transform.SetParent(lamp, false);
            shade.transform.localPosition = new Vector3(0f, height, 0f);
            shade.transform.localScale = Vector3.one * 0.45f;
            shade.GetComponent<Renderer>().sharedMaterial = GetEmissiveMaterial("Night_LampGlow", new Color(1f, 0.82f, 0.55f), 4f);
            Object.DestroyImmediate(shade.GetComponent<Collider>());

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(lamp, false);
            light.transform.localPosition = new Vector3(0f, height - 0.3f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.80f, 0.55f);
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>Wet paving: dark and shiny, so lamps and neon reflect in it.</summary>
        public static Material WetGround(string name, Color color)
        {
            var mat = GetMaterial($"Wet_{name}", color);
            mat.color = color;
            mat.SetFloat("_Smoothness", 0.5f); // shiny enough to catch the lamps, not a mirror
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>A thunderstorm that flashes the given lightning light; the rumble is optional (silent if missing).</summary>
        public static Thunderstorm Storm(Light lightning, AudioClip rumble = null)
        {
            var storm = new GameObject("Thunderstorm").AddComponent<Thunderstorm>();
            SetRef(storm, "lightning", lightning);
            if (rumble != null) SetRef(storm, "rumble", rumble);
            return storm;
        }
    }
}
