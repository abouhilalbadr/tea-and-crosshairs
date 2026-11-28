using SniperGame.Combat;
using SniperGame.NPC;
using SniperGame.Weapons;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the prefabs for shooting: the bullet (a small model with a faint wake of air),
    /// the impact puff, and a wooden training dummy with head, body and limb hitboxes.
    /// To use a Blender model later, put it inside the prefab and delete the cube/sphere visuals,
    /// keeping the hitbox colliders (or matching new ones). These builders overwrite the prefabs,
    /// so stop running them for a prefab once it has real art.
    /// </summary>
    public static class RangePrefabBuilder
    {
        public const string BulletPath = "Assets/_Game/Prefabs/Weapons/Bullet.prefab";
        public const string PuffPath = "Assets/_Game/Prefabs/Weapons/ImpactPuff.prefab";
        public const string DummyPath = "Assets/_Game/Prefabs/Range/TrainingDummy.prefab";

        public static Projectile BuildBullet()
        {
            var root = new GameObject("Bullet");
            var projectile = root.AddComponent<Projectile>();

            // A little rifle bullet: a pointed copper tip on a brass body, only really seen in the bullet-cam.
            // About three times life size (a real one is 8 mm across), so it reads on screen.
            var model = new GameObject("Model");
            model.transform.SetParent(root.transform, false);
            model.AddComponent<MeshFilter>().sharedMesh = ArtKit.SaveMesh(BulletMesh(), "Assets/_Game/Generated/Weapons/BulletMesh.asset");
            var renderer = model.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[]
            {
                GetMaterial("Bullet_Copper", new Color(0.80f, 0.47f, 0.30f)),
                GetMaterial("Bullet_Brass", new Color(0.86f, 0.68f, 0.36f))
            };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // A thin wake of air that fades to nothing, faint through the scope so you can see the bullet drop on
            // the range (the bullet-cam hides it while riding along)
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.05f;
            trail.startWidth = 0.06f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.5f;
            trail.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(new Color(1f, 0.97f, 0.9f), 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.2f, 0.4f), new GradientAlphaKey(0f, 1f) }
            };
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.sharedMaterial = WakeMaterial();
            SetRef(projectile, "trail", trail);

            return Save(root, BulletPath).GetComponent<Projectile>();
        }

        /// <summary>
        /// The bullet's shape, turned like on a lathe around its length (z, pointing forward): a curved pointed tip
        /// (submesh 0, copper) and a straight body with a slight taper at the back (submesh 1, brass), 9 cm long.
        /// </summary>
        static Mesh BulletMesh()
        {
            const int sides = 16;
            const float radius = 0.012f;
            // Profile from the back to the tip: (z, radius); the tip curve is a quarter ellipse
            var profile = new System.Collections.Generic.List<Vector2>
            {
                new Vector2(-0.045f, 0f), new Vector2(-0.045f, radius * 0.8f), new Vector2(-0.038f, radius), new Vector2(0.005f, radius)
            };
            for (int i = 1; i <= 6; i++)
            {
                float a = i / 6f * Mathf.PI * 0.5f;
                profile.Add(new Vector2(0.005f + Mathf.Sin(a) * 0.04f, Mathf.Cos(a) * radius));
            }
            const int tipStart = 3; // profile rings from here on are copper

            var vertices = new System.Collections.Generic.List<Vector3>();
            var brass = new System.Collections.Generic.List<int>();
            var copper = new System.Collections.Generic.List<int>();
            for (int ring = 0; ring < profile.Count - 1; ring++)
            {
                var (from, to) = (profile[ring], profile[ring + 1]);
                var triangles = ring >= tipStart ? copper : brass;
                for (int s = 0; s < sides; s++)
                {
                    // Own vertices per face, so the low-poly facets stay crisp like the rest of the game
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    int v = vertices.Count;
                    vertices.Add(new Vector3(Mathf.Cos(a0) * from.y, Mathf.Sin(a0) * from.y, from.x));
                    vertices.Add(new Vector3(Mathf.Cos(a1) * from.y, Mathf.Sin(a1) * from.y, from.x));
                    vertices.Add(new Vector3(Mathf.Cos(a1) * to.y, Mathf.Sin(a1) * to.y, to.x));
                    vertices.Add(new Vector3(Mathf.Cos(a0) * to.y, Mathf.Sin(a0) * to.y, to.x));
                    triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
                }
            }
            var mesh = new Mesh { name = "BulletMesh" };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(copper, 0);
            mesh.SetTriangles(brass, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>See-through, unlit and tinted by the trail's colour and fade (URP's particle shader, alpha blended).</summary>
        static Material WakeMaterial()
        {
            const string path = "Assets/_Game/Materials/Bullet_Wake.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Bullet_Wake" };
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static ImpactPuff BuildPuff()
        {
            var root = new GameObject("ImpactPuff");
            var puff = root.AddComponent<ImpactPuff>();
            var dust = Visual("Dust", root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one,
                GetUnlitMaterial("Debug_Dust", new Color(0.86f, 0.80f, 0.68f)));
            SetRef(puff, "dust", dust);

            // For hits on people (no blood): cream scraps of cloth that puff out of the clothes and drift down,
            // inside a soft little cloud of lint big enough to see through the scope
            var flecks = Burst("Cloth Flecks", root.transform, count: 16, speed: new Vector2(0.8f, 2.2f), size: new Vector2(0.06f, 0.11f),
                lifetime: new Vector2(0.7f, 1.1f), angle: 35f, gravity: 0.3f, PrimitiveType.Cube,
                GetMaterial("Hit_Cloth", new Color(0.95f, 0.91f, 0.84f)));
            var motes = Burst("Lint Cloud", flecks.transform, count: 5, speed: new Vector2(0.3f, 0.9f), size: new Vector2(0.13f, 0.24f),
                lifetime: new Vector2(0.5f, 0.8f), angle: 70f, gravity: -0.05f, PrimitiveType.Sphere,
                GetUnlitMaterial("Hit_Dust", new Color(0.95f, 0.92f, 0.86f)));
            motes.transform.localRotation = Quaternion.identity;
            SetRef(puff, "flecks", flecks);
            return Save(root, PuffPath).GetComponent<ImpactPuff>();
        }

        /// <summary>A particle system that throws <paramref name="count"/> small meshes out in a cone once, shrinking them away.</summary>
        static ParticleSystem Burst(string name, Transform parent, int count, Vector2 speed, Vector2 size, Vector2 lifetime,
            float angle, float gravity, PrimitiveType shapeOf, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            if (shapeOf == PrimitiveType.Cube)
            {
                // Flat chips, like scraps of cloth, rather than dice
                main.startSize3D = true;
                main.startSizeX = main.startSizeY = new ParticleSystem.MinMaxCurve(size.x, size.y);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(size.x * 0.2f, size.x * 0.3f);
            }
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.05f;
            // Air slows them quickly, so they puff out and then float
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 6f;
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>(shapeOf == PrimitiveType.Cube ? "Cube.fbx" : "Sphere.fbx");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        /// <summary>A 1.8 m wooden figure: two legs, a body, two arms and a head, each its own hitbox.</summary>
        public static GameObject BuildDummy()
        {
            var wood = GetMaterial("Debug_Dummy", new Color(0.88f, 0.48f, 0.22f));
            var light = GetMaterial("Debug_DummyHead", new Color(0.96f, 0.80f, 0.62f));

            var root = new GameObject("TrainingDummy");
            root.AddComponent<Taggable>();
            root.AddComponent<Health>();
            root.AddComponent<DropOnDeath>();

            Part(root.transform, "Left Leg", PrimitiveType.Cube, new Vector3(-0.12f, 0.425f, 0f), new Vector3(0.18f, 0.85f, 0.18f), wood, HitboxRegion.Limb);
            Part(root.transform, "Right Leg", PrimitiveType.Cube, new Vector3(0.12f, 0.425f, 0f), new Vector3(0.18f, 0.85f, 0.18f), wood, HitboxRegion.Limb);
            Part(root.transform, "Body", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.46f, 0.6f, 0.26f), wood, HitboxRegion.Torso);
            Part(root.transform, "Left Arm", PrimitiveType.Cube, new Vector3(-0.31f, 1.12f, 0f), new Vector3(0.12f, 0.62f, 0.12f), wood, HitboxRegion.Limb);
            Part(root.transform, "Right Arm", PrimitiveType.Cube, new Vector3(0.31f, 1.12f, 0f), new Vector3(0.12f, 0.62f, 0.12f), wood, HitboxRegion.Limb);
            Part(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.26f, light, HitboxRegion.Head);

            // The wooden figure from Art/Town (same proportions as the hitboxes, bullseye on the chest): the boxes
            // keep their colliders but are no longer drawn
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.enabled = false;
            ArtKit.PlaceLocal("Town", "Dummy", root.transform).name = "Model";

            return Save(root, DummyPath);
        }

        static void Part(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material mat, HitboxRegion region)
        {
            var part = GameObject.CreatePrimitive(shape); // keeps its collider: that's the hitbox
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = mat;
            SetInt(part.AddComponent<Hitbox>(), "region", (int)region);
        }

        /// <summary>A visual-only shape (its collider is removed so bullets and the rangefinder ignore it).</summary>
        static GameObject Visual(string name, Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static GameObject Save(GameObject root, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
