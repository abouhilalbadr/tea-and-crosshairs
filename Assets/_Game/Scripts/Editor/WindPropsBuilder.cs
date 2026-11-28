using SniperGame.Weapons;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Placeholder props that show the wind, for the level builders: a flag on a pole, a lantern
    /// hanging from a string, and a plume of steam. None of them block bullets or people.
    /// </summary>
    public static class WindPropsBuilder
    {
        /// <summary>A pole standing at <paramref name="foot"/> with a flag at the top (WindFlag turns and lifts it).</summary>
        public static WindFlag Flag(Transform parent, string name, Vector3 foot, float poleHeight, Color cloth, float clothLength = 1.4f)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            root.position = foot;
            Shape(root, "Pole", new Vector3(0f, poleHeight / 2f, 0f), new Vector3(0.08f, poleHeight / 2f, 0.08f),
                GetMaterial("Wind_Pole", new Color(0.55f, 0.52f, 0.48f)), PrimitiveType.Cylinder);

            var pivot = new GameObject("Flag (turns with the wind)").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0f, poleHeight - 0.05f, 0f);
            // The cloth hangs from the pivot along +X, its top edge at the pivot
            Shape(pivot, "Cloth", new Vector3(clothLength / 2f, -clothLength * 0.3f, 0f), new Vector3(clothLength, clothLength * 0.6f, 0.03f),
                GetMaterial($"Wind_Flag_{ColorUtility.ToHtmlStringRGB(cloth)}", cloth));
            return pivot.gameObject.AddComponent<WindFlag>();
        }

        /// <summary>A lantern hanging from a short string below <paramref name="hook"/> (WindSway pushes it aside).</summary>
        public static WindSway Lantern(Transform parent, string name, Vector3 hook, Color glass, float stringLength = 0.5f)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent);
            pivot.position = hook;
            Shape(pivot, "String", new Vector3(0f, -stringLength / 2f, 0f), new Vector3(0.015f, stringLength / 2f, 0.015f),
                GetMaterial("Wind_Pole", new Color(0.55f, 0.52f, 0.48f)), PrimitiveType.Cylinder);
            Shape(pivot, "Lantern", new Vector3(0f, -stringLength - 0.15f, 0f), new Vector3(0.22f, 0.3f, 0.22f),
                GetMaterial($"Wind_Lantern_{ColorUtility.ToHtmlStringRGB(glass)}", glass), PrimitiveType.Sphere);
            return pivot.gameObject.AddComponent<WindSway>();
        }

        /// <summary>A plume of steam rising from <paramref name="at"/> and drifting with the wind (WindSteam).</summary>
        public static WindSteam Steam(Transform parent, string name, Vector3 at, float puffSize = 0.25f, float rate = 6f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(-90f, 0f, 0f)); // emits upwards
            var steam = go.AddComponent<ParticleSystem>();
            steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = steam.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 3.5f;
            main.startSpeed = 0.6f;
            main.startSize = puffSize;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = steam.emission;
            emission.rateOverTime = rate;
            var shape = steam.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = puffSize * 0.3f;
            var size = steam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.5f, 1.4f), new Keyframe(1f, 0f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            renderer.sharedMaterial = GetUnlitMaterial("Safehouse_Steam", new Color(0.97f, 0.96f, 0.94f));
            return go.AddComponent<WindSteam>();
        }

        /// <summary>
        /// Swaps the shapes of every flag and lantern under <paramref name="root"/> for the Market models (FlagPole,
        /// FlagPoleShort, Lantern). The wind scripts keep working: the model's cloth hangs from the same turning
        /// pivot, in the flag's colour, and the lantern model hangs from the same hook.
        /// </summary>
        public static void DressInModels(Transform root)
        {
            foreach (var flag in root.GetComponentsInChildren<WindFlag>(true))
            {
                var pivot = flag.transform;
                var pole = pivot.parent;
                float height = pivot.localPosition.y + 0.05f;
                var oldCloth = pivot.Find("Cloth");
                Color colour = ArtKit.ColourOf(oldCloth.gameObject);
                float length = oldCloth.localScale.x;
                Object.DestroyImmediate(oldCloth.gameObject);
                Object.DestroyImmediate(pole.Find("Pole").gameObject);

                // The 9 m or the 4 m pole, stretched to this one's height
                bool tall = height > 6.5f;
                var model = ArtKit.PlaceLocal("Market", tall ? "FlagPole" : "FlagPoleShort", pole);
                model.name = "Flag Pole (model)";
                model.transform.Find("Pole").localScale = new Vector3(1f, height / (tall ? 9.1f : 4.1f), 1f);
                var cloth = model.transform.Find("Cloth");
                cloth.SetParent(pivot, false);
                cloth.localPosition = Vector3.zero;
                cloth.localScale = Vector3.one * (length / 1.4f);
                ArtKit.Recolour(cloth.gameObject, "Cloth", colour, "Market");
            }

            foreach (var lantern in root.GetComponentsInChildren<WindSway>(true))
            {
                if (lantern.transform.Find("Lantern") == null) continue; // already dressed (a crane's hook)
                foreach (var part in new[] { "String", "Lantern" })
                    if (lantern.transform.Find(part) != null) Object.DestroyImmediate(lantern.transform.Find(part).gameObject);
                ArtKit.PlaceLocal("Market", "Lantern", lantern.transform).name = "Lantern (model)";
            }
        }

        static void Shape(Transform parent, string name, Vector3 local, Vector3 scale, Material mat, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
