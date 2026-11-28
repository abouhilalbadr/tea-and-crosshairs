using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Shared helpers for Milestone 6: put a Blender model (Assets/_Game/Models/&lt;Folder&gt;) where a placeholder
    /// stood, recolour its named materials, and turn a placeholder into an invisible blocker. The rule for the
    /// level art: the greybox shapes keep their colliders (so sight lines, cover, the NavMesh and the tests stay
    /// as they were) and the models are only the picture on top, with no colliders of their own.
    /// </summary>
    public static class ArtKit
    {
        const string ModelRoot = "Assets/_Game/Models/";

        /// <summary>The model asset, e.g. Model("Town", "Kiosk").</summary>
        public static GameObject Model(string folder, string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}{folder}/{name}.fbx");

        /// <summary>
        /// Places a model at a spot (pivot as its README says), turned <paramref name="yaw"/> degrees, with no
        /// colliders. Unpacked, so a builder can recolour or rearrange it freely.
        /// </summary>
        public static GameObject Place(string folder, string name, Transform parent, Vector3 position, float yaw = 0f, string objectName = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Model(folder, name), parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = objectName ?? name;
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            return go;
        }

        /// <summary>As Place, but in the parent's own space (a model that drops in at a placeholder root's local 0).</summary>
        public static GameObject PlaceLocal(string folder, string name, Transform parent, Vector3 localPosition = default, float localYaw = 0f)
        {
            var go = Place(folder, name, parent, Vector3.zero);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
            return go;
        }

        /// <summary>
        /// Gives every renderer under <paramref name="root"/> a recoloured copy of the material with this name
        /// (e.g. "Facade" → a pink facade). The copies are saved as "&lt;prefix&gt;_&lt;name&gt;_&lt;hex&gt;" so the same
        /// colour is shared.
        /// </summary>
        public static void Recolour(GameObject root, string materialName, Color color, string prefix = "Art")
        {
            Material tinted = null;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != materialName) continue;
                    tinted ??= Tinted(mats[i], color, prefix);
                    mats[i] = tinted;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>A saved copy of <paramref name="source"/> in another colour (shared by everything that uses that colour).</summary>
        public static Material Tinted(Material source, Color color, string prefix = "Art")
        {
            string path = $"Assets/_Game/Materials/{prefix}_{source.name}_{ColorUtility.ToHtmlStringRGB(color)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            EnsureFolder("Assets/_Game/Materials");
            mat = new Material(source) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// Stops a placeholder from being drawn but keeps its colliders: it becomes the invisible blocker under a
        /// model (bullets, sight lines and the NavMesh still meet the same shape).
        /// </summary>
        public static void HideKeepCollider(GameObject placeholder)
        {
            foreach (var r in placeholder.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        /// <summary>
        /// Removes a placeholder's renderers for good (colliders and components stay). For things whose scripts
        /// switch every renderer back on (a car showing itself again), where HideKeepCollider wouldn't last.
        /// </summary>
        public static void StripRenderers(GameObject placeholder)
        {
            foreach (var r in placeholder.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r);
        }

        /// <summary>The colour a placeholder was painted (its first renderer's base colour), to carry over to the model.</summary>
        public static Color ColourOf(GameObject placeholder)
        {
            var r = placeholder.GetComponentInChildren<Renderer>(true);
            var m = r != null ? r.sharedMaterial : null;
            return m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        }

        /// <summary>
        /// Merges every mesh under <paramref name="root"/> into one mesh (one sub-mesh per material), saved as an
        /// asset at <paramref name="assetPath"/> so the scene can keep it. Keeps the existing asset's id when it's
        /// rebuilt, so other scenes that use it stay linked. Returns the object that draws it.
        /// </summary>
        public static GameObject Merge(GameObject root, string assetPath, string name)
        {
            // Grouped by material name: every kit piece brings its own copy of "Trim", "Glass"..., one is enough
            var byMaterial = new Dictionary<string, (Material material, List<CombineInstance> list)>();
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || mf.sharedMesh == null) continue;
                var mats = r.sharedMaterials;
                for (int s = 0; s < mf.sharedMesh.subMeshCount && s < mats.Length; s++)
                {
                    if (mats[s] == null) continue;
                    if (!byMaterial.TryGetValue(mats[s].name, out var group)) byMaterial[mats[s].name] = group = (mats[s], new List<CombineInstance>());
                    group.list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = toRoot * mf.transform.localToWorldMatrix });
                }
            }

            var parts = new List<CombineInstance>();
            var materials = new List<Material>();
            foreach (var group in byMaterial.Values)
            {
                var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                part.CombineMeshes(group.list.ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
                materials.Add(group.material);
            }
            var merged = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            merged.CombineMeshes(parts.ToArray(), false, false);
            merged.RecalculateBounds();
            foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            merged = SaveMesh(merged, assetPath);

            var drawn = new GameObject(name);
            drawn.transform.SetParent(root.transform.parent, false);
            drawn.transform.SetPositionAndRotation(root.transform.position, root.transform.rotation);
            drawn.AddComponent<MeshFilter>().sharedMesh = merged;
            drawn.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            // Not BatchingStatic: it's one mesh already, and Unity's static batching can't take the slim vertex format
            // (it only warned "unsupported vertex normal format" and skipped it)
            GameObjectUtility.SetStaticEditorFlags(drawn, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return drawn;
        }

        /// <summary>
        /// Saves a generated mesh at <paramref name="assetPath"/>. When it's rebuilt the existing asset keeps its id,
        /// so the scenes that use it stay linked. Saved slim (MeshSlimmer: only what flat colours need). Returns the saved mesh.
        /// </summary>
        public static Mesh SaveMesh(Mesh mesh, string assetPath)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            MeshSlimmer.Slim(mesh, assetPath);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
