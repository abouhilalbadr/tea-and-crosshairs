using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SniperGame.Editor
{
    /// <summary>
    /// Makes the meshes our builders save much lighter, without changing how they look. Our low-poly style is flat
    /// colours, so a corner point only needs its position and the way its face points (and a colour for the water);
    /// the extras Blender exports (tangents for bumpy textures, two sets of texture coordinates) are dropped and the
    /// direction is stored in 4 bytes instead of 12. A building goes from 56 to 16 bytes a point: about a third of
    /// the memory on the graphics card and in the build. Meshes that wear a texture (the Kenney vehicles) keep
    /// their texture coordinates. ArtKit.SaveMesh slims every mesh it saves; the menu item slims what's already there.
    /// </summary>
    public static class MeshSlimmer
    {
        const string GeneratedFolder = "Assets/_Game/Generated";

        /// <summary>Meshes in these folders wear a texture (the Kenney colour palette), so they keep their UVs.</summary>
        static bool NeedsUv(string assetPath) =>
            assetPath.Contains("/Vehicles/") || assetPath.Contains("/People/") || assetPath.Contains("/Weapons/");

        /// <summary>Rewrites <paramref name="mesh"/> in the slim layout. False if it was slim already.</summary>
        public static bool Slim(Mesh mesh, string assetPath)
        {
            bool keepUv = NeedsUv(assetPath) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0);
            bool keepColour = mesh.HasVertexAttribute(VertexAttribute.Color);
            bool hasNormals = mesh.HasVertexAttribute(VertexAttribute.Normal);

            var layout = new List<VertexAttributeDescriptor> { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3) };
            if (hasNormals) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4));
            if (keepColour) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4));
            if (keepUv) layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));

            if (IsLayout(mesh, layout)) return false;
            mesh.SetVertexBufferParams(mesh.vertexCount, layout.ToArray()); // Unity converts the existing data
            return true;
        }

        static bool IsLayout(Mesh mesh, List<VertexAttributeDescriptor> layout)
        {
            var current = mesh.GetVertexAttributes();
            if (current.Length != layout.Count) return false;
            for (int i = 0; i < current.Length; i++)
                if (current[i].attribute != layout[i].attribute || current[i].format != layout[i].format || current[i].dimension != layout[i].dimension) return false;
            return true;
        }

        /// <summary>
        /// Takes static batching off everything in the built scenes that draws a slim mesh (static batching can't
        /// combine the slim format; it only filled the Console with "unsupported vertex normal format").
        /// </summary>
        [MenuItem("SniperGame/Setup/Unbatch Slim Meshes (all scenes)")]
        public static string UnbatchEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.path);
                int changed = 0;
                foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var mesh = filter.sharedMesh;
                    if (mesh == null || !AssetDatabase.GetAssetPath(mesh).StartsWith(GeneratedFolder)) continue;
                    var flags = GameObjectUtility.GetStaticEditorFlags(filter.gameObject);
                    if ((flags & StaticEditorFlags.BatchingStatic) == 0) continue;
                    GameObjectUtility.SetStaticEditorFlags(filter.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
                    changed++;
                }
                if (changed > 0) UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{System.IO.Path.GetFileNameWithoutExtension(entry.path)}: {changed}");
            }
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            return log.ToString();
        }

        [MenuItem("SniperGame/Setup/Slim Generated Meshes")]
        static void SlimAllFromMenu()
        {
            int start = 0;
            while (true)
            {
                var (done, next, _) = SlimBatch(start, 150);
                if (done) break;
                start = next;
            }
        }

        /// <summary>
        /// Slims up to <paramref name="count"/> generated mesh assets from position <paramref name="start"/> in the list,
        /// saves them (keeping their ids, so scenes still find them) and frees the memory. Returns whether all are done.
        /// </summary>
        public static (bool done, int next, string report) SlimBatch(int start, int count)
        {
            var guids = AssetDatabase.FindAssets("t:Mesh", new[] { GeneratedFolder });
            System.Array.Sort(guids);
            int end = Mathf.Min(guids.Length, start + count), slimmed = 0;
            long before = 0, after = 0;
            for (int i = start; i < end; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(asset is Mesh mesh)) continue;
                    before += Bytes(mesh);
                    if (Slim(mesh, path))
                    {
                        EditorUtility.SetDirty(mesh);
                        AssetDatabase.SaveAssetIfDirty(mesh);
                        slimmed++;
                    }
                    after += Bytes(mesh);
                }
            }
            EditorUtility.UnloadUnusedAssetsImmediate();
            string report = $"{end}/{guids.Length} meshes looked at, {slimmed} slimmed in this batch, {before / 1048576} MB -> {after / 1048576} MB";
            Debug.Log("[SniperGame] " + report);
            return (end >= guids.Length, end, report);
        }

        static long Bytes(Mesh mesh)
        {
            long stride = 0;
            for (int s = 0; s < mesh.vertexBufferCount; s++) stride += mesh.GetVertexBufferStride(s);
            return stride * mesh.vertexCount;
        }
    }
}
