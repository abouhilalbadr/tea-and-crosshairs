using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SniperGame.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Mends what still looked wrong on the Quaternius cast up close:
    ///  - a backpack on the women was a plain cube (the men's model has its own): now the art set's Backpack;
    ///  - a cap was a flat disc with a slab for a peak: now the art set's Cap;
    ///  - a tie worn over clothes without one of their own was a flat bar: now the art set's Tie;
    ///  - the punk outfit's ripped trousers showed skin through the holes, which read as broken: the holes are
    ///    painted in the trousers' colour;
    ///  - the faces had eyes and eyebrows but no mouth, and the women's hardly a nose: each gets a small mouth,
    ///    and a nose where the face is flat, measured onto that head and fixed to its head bone.
    /// Each stand-in keeps its object and renderer, so the outfit still shows, hides and colours it as before.
    /// PeopleDresser calls <see cref="Fix"/> for everyone it dresses; the menu mends the scenes already built.
    /// </summary>
    public static class ClothesFix
    {
        // The Backpack model is made for our own (deeper) figure: squeezed front to back about the wearer's back,
        // so its straps lie on the chest instead of standing out in front of it
        const float BackpackDepth = 0.58f;
        const float PlaceholderBack = -0.14f; // the placeholder figure's back, where the pack rests
        const string Generated = "Assets/_Game/Generated/People/";

        [MenuItem("SniperGame/Setup/Mend Clothes And Faces In Built Scenes")]
        public static string FixEverywhere()
        {
            var log = new StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                var scene = EditorSceneManager.OpenScene(entry.path);
                int mended = 0;
                foreach (var view in Object.FindObjectsByType<CharacterModel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    mended += Fix(view);
                if (mended == 0) continue;
                EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{scene.name}: {mended}");
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            return log.ToString();
        }

        /// <summary>Mends one person; returns how many things changed (0 when already done).</summary>
        public static int Fix(CharacterModel view)
        {
            var root = view.transform;
            int mended = 0;
            mended += Swap(root.Find("Backpack/Pack"), "Backpack", new Vector3(0f, 1.19f, PlaceholderBack * (1f - BackpackDepth)), new Vector3(1f, 1f, BackpackDepth));
            mended += Swap(root.Find("Cap/Crown"), "Cap", new Vector3(0f, 1.675f, 0f), Vector3.one * 0.95f);
            mended += Empty(root.Find("Cap/Peak")); // the Cap model has its own
            mended += Swap(root.Find("Tie/Tie"), "Tie", new Vector3(0f, 1.25f, 0.004f), Vector3.one); // the knot at the collar
            mended += EverydayClothesForPunkWomen(view);
            mended += PatchTornTrousers(view);
            mended += Face(view, out _);
            return mended;
        }

        /// <summary>
        /// The women's punk outfit is half a white top over a black one, a bare middle and platform boots, which
        /// read as broken clothes. A woman wearing it keeps her hair and gets the everyday outfit: each punk part
        /// (top, trousers, shoes) becomes the Casual one, on the same bones, and the outfit's colours move over.
        /// </summary>
        static int EverydayClothesForPunkWomen(CharacterModel view)
        {
            var model = view.transform.Find("Model");
            if (model == null) return 0;
            var parts = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var top = parts.FirstOrDefault(r => r.name == "Punk_Body");
            if (top == null || AssetDatabase.GetAssetPath(top.sharedMesh) != PeopleDresser.WomenPath) return 0;

            var wardrobe = AssetDatabase.LoadAssetAtPath<GameObject>(PeopleDresser.WomenPath).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(t.name)) bones[t.name] = t;

            SkinnedMeshRenderer legs = null;
            foreach (var part in parts)
            {
                if (!part.name.StartsWith("Punk_") || part.name == "Punk_Head") continue;
                string name = "Casual_" + part.name.Substring("Punk_".Length);
                var source = wardrobe.FirstOrDefault(r => r.name == name);
                if (source == null) continue;
                part.sharedMesh = source.sharedMesh;
                part.sharedMaterials = source.sharedMaterials;
                part.bones = source.bones.Select(b => bones[b.name]).ToArray();
                part.rootBone = bones[source.rootBone.name];
                part.localBounds = source.localBounds;
                part.name = name;
                if (name == "Casual_Legs") legs = part;
                EditorUtility.SetDirty(part);
            }
            PeopleDresser.SetTints(view, "jacket", top, PeopleDresser.Biggest(top, "Skin", "Hair", "Eye", "Tie", "Worker_Vest"));
            PeopleDresser.SetTints(view, "trousers", legs, PeopleDresser.Biggest(legs, "Skin", "Hair"));
            EditorUtility.SetDirty(view);
            return 1;
        }

        /// <summary>Gives a stand-in the art set's model: its mesh and materials, at this place in its group.</summary>
        static int Swap(Transform part, string modelName, Vector3 position, Vector3 scale)
        {
            if (part == null) return 0;
            var filter = part.GetComponent<MeshFilter>();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Models/People/{modelName}.fbx").GetComponentInChildren<MeshFilter>();
            if (filter == null) return 0;
            if (filter.sharedMesh == source.sharedMesh && part.localPosition == position && part.localScale == scale) return 0;
            filter.sharedMesh = source.sharedMesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            part.localPosition = position;
            part.localRotation = Quaternion.identity;
            part.localScale = scale;
            EditorUtility.SetDirty(part.gameObject);
            return 1;
        }

        /// <summary>Stops a stand-in drawing (its renderer stays, since the outfit still refers to it).</summary>
        static int Empty(Transform part)
        {
            var filter = part != null ? part.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null) return 0;
            filter.sharedMesh = null;
            EditorUtility.SetDirty(filter);
            return 1;
        }

        /// <summary>The punk trousers' holes (their "Skin" patches) take the trousers' colour.</summary>
        static int PatchTornTrousers(CharacterModel view)
        {
            var model = view.transform.Find("Model");
            if (model == null) return 0;
            var legs = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Punk_Legs");
            if (legs == null) return 0;
            int holes = System.Array.FindIndex(legs.sharedMaterials, m => m != null && m.name.StartsWith("Skin"));
            if (holes < 0) return 0;

            var so = new SerializedObject(view);
            var tints = so.FindProperty("trousers");
            for (int i = 0; i < tints.arraySize; i++)
            {
                var tint = tints.GetArrayElementAtIndex(i);
                if (tint.FindPropertyRelative("renderer").objectReferenceValue == legs && tint.FindPropertyRelative("slot").intValue == holes) return 0;
            }
            tints.arraySize++;
            var added = tints.GetArrayElementAtIndex(tints.arraySize - 1);
            added.FindPropertyRelative("renderer").objectReferenceValue = legs;
            added.FindPropertyRelative("slot").intValue = holes;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }

        // ---------- Faces ----------

        // Heads that already have a mouth of their own (lips on the punk, a gap in the beard)
        static readonly string[] HasMouth = { "Punk_Head", "Adventurer_Head" };

        /// <summary>
        /// A mouth (and a nose, on a flat face) for this head, measured in its rest pose: the eyes and the chin give
        /// the heights, the skin in front of them gives the surface. Both follow the head bone.
        /// </summary>
        public static int Face(CharacterModel view, out string measured)
        {
            measured = "";
            var root = view.transform;
            var model = root.Find("Model");
            var animator = model != null ? model.GetComponent<Animator>() : null;
            var head = model != null ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name.EndsWith("_Head")) : null;
            if (head == null || animator == null || animator.avatar == null) return 0;
            var bone = PeopleDresser.Bone(model, animator.avatar, "Head");
            if (bone == null || bone.Find("Mouth") != null || bone.Find("No Mouth") != null) return 0;

            int skinSlot = Slot(head, "Skin"), eyeSlot = Slot(head, "Eye");
            if (eyeSlot < 0) eyeSlot = Slot(head, "Brown"); // the punk's eyes
            if (eyeSlot < 0) eyeSlot = Slot(head, "Eyebrows");
            var skin = Triangles(head, root, skinSlot);
            var eyes = Triangles(head, root, eyeSlot);
            if (skin.Count == 0 || eyes.Count == 0) return 0;

            // The face's own skin, where a line straight back from in front of it first meets it (the faces are
            // too coarse to go by their corners alone)
            float Surface(float x, float y)
            {
                float best = float.NegativeInfinity;
                for (int i = 0; i < skin.Count; i += 3)
                {
                    Vector3 a = skin[i], b = skin[i + 1], c = skin[i + 2];
                    float d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                    if (Mathf.Abs(d) < 1e-9f) continue;
                    float u = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (y - c.y)) / d;
                    float v = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (y - c.y)) / d;
                    if (u < 0f || v < 0f || u + v > 1f) continue;
                    best = Mathf.Max(best, u * a.z + v * b.z + (1f - u - v) * c.z);
                }
                return best;
            }

            float eyeY = eyes.Average(p => p.y);
            // Down the middle of the face from the eyes: the chin is where the skin last stands near the face's
            // front before it falls away to the neck
            float faceZ = Surface(0f, eyeY - 0.045f);
            if (float.IsNegativeInfinity(faceZ)) return 0;
            float chinY = eyeY - 0.06f;
            for (float y = eyeY - 0.06f; y > eyeY - 0.2f; y -= 0.002f)
            {
                if (Surface(0f, y) < faceZ - 0.03f) break;
                chinY = y;
            }
            float drop = eyeY - chinY;
            float mouthY = eyeY - drop * 0.68f, mouthZ = Surface(0f, mouthY);
            // The nose: the furthest-forward point between the eyes and the mouth, against the cheeks beside it
            float noseY = eyeY - drop * 0.36f, noseZ = float.NegativeInfinity;
            for (float y = eyeY - drop * 0.2f; y > eyeY - drop * 0.5f; y -= 0.002f)
            {
                float z = Surface(0f, y);
                if (z > noseZ) { noseZ = z; noseY = y; }
            }
            float sides = (Surface(-0.022f, noseY) + Surface(0.022f, noseY)) * 0.5f;
            float standsOut = noseZ - sides;
            measured = $"{head.name}: eyes {eyeY:F3}, chin {chinY:F3}, mouth at {mouthY:F3}/{mouthZ:F3}, nose at {noseY:F3} stands out {standsOut * 1000f:F0} mm";

            int added = 0;
            if (!HasMouth.Contains(head.name))
            {
                Attach("Mouth", MouthMesh(), MouthMaterial(), bone, root, new Vector3(0f, mouthY, mouthZ + 0.0015f));
                added++;
            }
            else new GameObject("No Mouth").transform.SetParent(bone, false); // looked at, so not looked at again
            if (standsOut < 0.006f && skinSlot >= 0)
            {
                Attach("Nose", NoseMesh(), head.sharedMaterials[skinSlot], bone, root, new Vector3(0f, noseY, Mathf.Max(noseZ, sides) - 0.001f));
                added++;
            }
            return Mathf.Max(added, 1);
        }

        static void Attach(string name, Mesh mesh, Material material, Transform bone, Transform root, Vector3 at)
        {
            var part = new GameObject(name);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            part.transform.SetPositionAndRotation(root.TransformPoint(at), root.rotation);
            part.transform.SetParent(bone, true); // keeps its place and size, and from now on turns with the head
        }

        static int Slot(SkinnedMeshRenderer part, string material)
        {
            var mats = part.sharedMaterials;
            for (int i = 0; i < mats.Length && i < part.sharedMesh.subMeshCount; i++)
                if (mats[i] != null && mats[i].name == material && part.sharedMesh.GetSubMesh(i).indexCount > 0) return i;
            return -1;
        }

        static Mesh mouthMesh, noseMesh; // made once per run

        /// <summary>
        /// One material's triangles of a part as it stands now, three corners each, in the person's own space
        /// (baked the way PeopleDresser measures the models).
        /// </summary>
        static List<Vector3> Triangles(SkinnedMeshRenderer part, Transform root, int slot)
        {
            var corners = new List<Vector3>();
            if (slot < 0) return corners;
            var baked = new Mesh();
            part.BakeMesh(baked, false);
            var verts = baked.vertices;
            foreach (int i in baked.GetTriangles(slot))
                corners.Add(root.InverseTransformPoint(part.transform.position + part.transform.rotation * verts[i]));
            Object.DestroyImmediate(baked);
            return corners;
        }

        /// <summary>A small closed-lip smile: a thin band, a little wider than the nose, curving up and back at its ends.</summary>
        static Mesh MouthMesh()
        {
            if (mouthMesh != null) return mouthMesh;
            const int steps = 8;
            const float halfWidth = 0.021f, height = 0.0065f, smile = 0.004f, wrap = 0.006f;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps * 2f - 1f;
                float h = height * (1f - 0.7f * t * t) * 0.5f;
                var middle = new Vector3(t * halfWidth, smile * t * t, -wrap * t * t);
                points.Add(middle + Vector3.up * h);
                points.Add(middle - Vector3.up * h);
                if (i == steps) break;
                int a = i * 2;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 }); // seen from both sides
            }
            var mesh = new Mesh { name = "Mouth" };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(points.Select(_ => Vector3.forward).ToList());
            mesh.RecalculateBounds();
            return mouthMesh = Save(mesh, "Face_Mouth.asset");
        }

        /// <summary>A small soft wedge: the bridge between the eyes, the tip, and the two sides down to the face.</summary>
        static Mesh NoseMesh()
        {
            if (noseMesh != null) return noseMesh;
            Vector3 bridge = new Vector3(0f, 0.024f, 0f), tip = new Vector3(0f, -0.006f, 0.017f), under = new Vector3(0f, -0.012f, 0.002f);
            Vector3 left = new Vector3(-0.012f, -0.011f, 0f), right = new Vector3(0.012f, -0.011f, 0f);
            var faces = new[] { bridge, left, tip, bridge, tip, right, left, under, tip, right, tip, under };
            var mesh = new Mesh { name = "Nose" };
            mesh.SetVertices(faces);
            mesh.SetTriangles(Enumerable.Range(0, faces.Length).ToArray(), 0);
            // Shared, rounded shading: each corner faces out from the middle of the wedge
            Vector3 centre = new Vector3(0f, 0f, -0.004f);
            mesh.SetNormals(faces.Select(p => (p - centre).normalized).ToList());
            mesh.RecalculateBounds();
            return noseMesh = Save(mesh, "Face_Nose.asset");
        }

        static Mesh Save(Mesh mesh, string file)
        {
            Directory.CreateDirectory(Generated);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(Generated + file);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, Generated + file);
                return mesh;
            }
            // The same asset again (so every face already built picks up a new shape)
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        static Material MouthMaterial()
        {
            const string path = Generated + "Face_Mouth.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Directory.CreateDirectory(Generated);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Face_Mouth" };
            material.SetColor("_BaseColor", new Color(0.50f, 0.27f, 0.25f));
            material.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
