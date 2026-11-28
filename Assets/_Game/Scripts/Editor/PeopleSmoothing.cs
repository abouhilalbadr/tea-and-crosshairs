using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Smooths the cast's shading when their models are imported. The Quaternius people are flat-shaded: every
    /// little panel of a sleeve or a trouser leg is lit on its own, so up close (through the scope) a person looks
    /// made of squares. Here each corner takes the average direction of the panels that meet at it, unless they
    /// meet at a sharp edge (a hem, a collar), which stays crisp. Done by position, because the women's model keeps
    /// a separate corner for every panel, which Unity's own smoothing doesn't join.
    /// </summary>
    public class PeopleSmoothing : AssetPostprocessor
    {
        const string Folder = "Assets/_Game/Models/People_Quaternius/";
        const float SharpEdge = 75f; // panels meeting at more than this many degrees keep their edge

        const float Matte = 0.08f; // cloth, skin and hair: the models' default half-gloss made a smooth suit look like wet leather

        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = SharpEdge;
        }

        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith(Folder)) return;
            var done = new HashSet<Mesh>();
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (skin.sharedMesh != null && done.Add(skin.sharedMesh)) Smooth(skin.sharedMesh);
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && done.Add(filter.sharedMesh)) Smooth(filter.sharedMesh);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", Matte);
        }

        static void Smooth(Mesh mesh)
        {
            var points = mesh.vertices;
            var triangles = mesh.triangles;
            int faces = triangles.Length / 3;

            // Each panel's direction, as long as its area (so big panels count for more)
            var faceNormals = new Vector3[faces];
            for (int f = 0; f < faces; f++)
            {
                Vector3 a = points[triangles[f * 3]], b = points[triangles[f * 3 + 1]], c = points[triangles[f * 3 + 2]];
                faceNormals[f] = Vector3.Cross(b - a, c - a);
            }

            // The panels around each point in space (whichever of the mesh's corners sit there)
            var around = new Dictionary<Vector3Int, List<int>>();
            var own = new Vector3[points.Length];
            for (int f = 0; f < faces; f++)
                for (int k = 0; k < 3; k++)
                {
                    int v = triangles[f * 3 + k];
                    own[v] += faceNormals[f];
                    var key = Key(points[v]);
                    if (!around.TryGetValue(key, out var list)) around[key] = list = new List<int>();
                    list.Add(f);
                }

            float limit = Mathf.Cos(SharpEdge * Mathf.Deg2Rad);
            var normals = new Vector3[points.Length];
            for (int v = 0; v < points.Length; v++)
            {
                Vector3 mine = own[v].normalized, sum = Vector3.zero;
                if (around.TryGetValue(Key(points[v]), out var list))
                    foreach (int f in list)
                        if (Vector3.Dot(faceNormals[f].normalized, mine) >= limit) sum += faceNormals[f];
                normals[v] = sum.sqrMagnitude > 1e-12f ? sum.normalized : mine;
            }
            mesh.normals = normals;
        }

        // Points closer than a tenth of a millimetre are the same point
        static Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
    }
}
