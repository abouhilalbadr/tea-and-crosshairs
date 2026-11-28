using System.Collections.Generic;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// The cars from Kenney's Car Kit (CC0, kenney.nl; copies in Assets/_Game/Models/Vehicles/Kenney), fitted over
    /// one of our greybox cars. The kit paints everything from one colour sheet, so the body is split once into
    /// the kit's colours plus a "paint" part (our colour) and four see-through windows named like the greybox
    /// panes ("Window Left", "Window Right", "Windscreen", "Rear Window"). The split meshes are saved under
    /// Generated/Vehicles. The body stretches to the greybox size; the wheels move with it but stay round.
    /// </summary>
    public static class KenneyCar
    {
        // Where each car's paint sits on the kit's colour sheet (16 columns × 4 rows, counted from the bottom left)
        static readonly Dictionary<string, Vector2Int> PaintCell = new()
        {
            ["sedan"] = new Vector2Int(13, 2),
            ["suv"] = new Vector2Int(7, 2),
            ["taxi"] = new Vector2Int(9, 2),
            ["police"] = new Vector2Int(13, 1),
        };
        static readonly Vector2Int GlassCell = new(1, 0); // the windows, on every car
        public static readonly string[] Windows = { "Window Left", "Window Right", "Windscreen", "Rear Window" };

        /// <summary>
        /// Places kit car <paramref name="name"/> ("sedan", "suv", "taxi", "police") under <paramref name="car"/>,
        /// stretched to <paramref name="width"/> × <paramref name="height"/> × <paramref name="length"/> (ground at 0,
        /// centred), painted <paramref name="paint"/>. No colliders.
        /// </summary>
        public static GameObject Dress(Transform car, string name, Color paint, float width, float height, float length)
        {
            var model = ArtKit.PlaceLocal("Vehicles/Kenney", name, car);
            model.name = "Model";
            var body = model.transform.Find("body");
            var bodyFilter = body.GetComponent<MeshFilter>();
            var bounds = bodyFilter.sharedMesh.bounds;
            var stretch = new Vector3(width / bounds.size.x, height / (body.localPosition.y + bounds.max.y), length / bounds.size.z);

            // The wheels (and the SUV's spare) move with the stretch but keep their shape: grown as much as the
            // car grew in height, they still touch the ground and fill the wheel arches
            foreach (var wheel in model.GetComponentsInChildren<MeshFilter>())
            {
                if (wheel == bodyFilter) continue;
                var at = model.transform.InverseTransformPoint(wheel.transform.position);
                wheel.transform.SetParent(model.transform, false);
                wheel.transform.localPosition = Vector3.Scale(at, stretch);
                wheel.transform.localScale = Vector3.one * stretch.y;
            }
            body.localPosition = Vector3.Scale(body.localPosition, stretch);
            body.localScale = stretch;

            // The body in two parts (kit colours, our paint), and the glass as four windows of its own
            var kitColours = body.GetComponent<MeshRenderer>().sharedMaterial;
            var parts = Split(bodyFilter.sharedMesh, PaintCell[name], $"Assets/_Game/Generated/Vehicles/Kenney_{name}");
            bodyFilter.sharedMesh = parts["Body"];
            body.GetComponent<MeshRenderer>().sharedMaterials = new[] { kitColours, GetMaterial($"Car_{ColorUtility.ToHtmlStringRGB(paint)}", paint) };
            var glass = GetGlassMaterial("Car_Glass", new Color(0.55f, 0.68f, 0.78f, 0.35f));
            foreach (var window in Windows)
            {
                if (!parts.TryGetValue(window, out var mesh)) continue;
                var pane = new GameObject(window).transform;
                pane.SetParent(model.transform, false);
                pane.localPosition = body.localPosition;
                pane.localScale = body.localScale;
                pane.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = pane.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial = glass;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return model;
        }

        /// <summary>The space a model part takes up, as a box in <paramref name="space"/>'s coordinates.</summary>
        public static Bounds BoundsIn(Transform space, MeshFilter part)
        {
            var b = part.sharedMesh.bounds;
            var result = new Bounds(space.InverseTransformPoint(part.transform.TransformPoint(b.center)), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                result.Encapsulate(space.InverseTransformPoint(part.transform.TransformPoint(corner)));
            }
            return result;
        }

        /// <summary>
        /// Sorts the body's triangles by where they sit on the colour sheet: paint, glass (by the way it faces:
        /// the car's front is +Z, its left -X) or anything else. Saved, so every car of this kind shares them.
        /// </summary>
        static Dictionary<string, Mesh> Split(Mesh source, Vector2Int paintCell, string pathPrefix)
        {
            var verts = source.vertices;
            var uvs = source.uv;
            var tris = source.triangles;
            var groups = new Dictionary<string, List<int>>();
            void Add(string group, int i) { if (!groups.TryGetValue(group, out var list)) groups[group] = list = new List<int>(); list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]); }

            for (int i = 0; i < tris.Length; i += 3)
            {
                var uv = (uvs[tris[i]] + uvs[tris[i + 1]] + uvs[tris[i + 2]]) / 3f;
                var cell = new Vector2Int((int)(uv.x * 16f), (int)(uv.y * 4f));
                if (cell == paintCell) { Add("Paint", i); continue; }
                if (cell != GlassCell) { Add("Rest", i); continue; }
                var n = Vector3.Cross(verts[tris[i + 1]] - verts[tris[i]], verts[tris[i + 2]] - verts[tris[i]]);
                Add(Mathf.Abs(n.x) > Mathf.Abs(n.z) ? (n.x < 0f ? "Window Left" : "Window Right") : (n.z > 0f ? "Windscreen" : "Rear Window"), i);
            }

            var result = new Dictionary<string, Mesh>
            {
                ["Body"] = ArtKit.SaveMesh(Build(source, "Body", groups.GetValueOrDefault("Rest"), groups.GetValueOrDefault("Paint")), $"{pathPrefix}_Body.asset")
            };
            foreach (var window in Windows)
                if (groups.TryGetValue(window, out var list))
                    result[window] = ArtKit.SaveMesh(Build(source, window, list), $"{pathPrefix}_{window.Replace(' ', '_')}.asset");
            return result;
        }

        /// <summary>A mesh with only these triangles (one sub-mesh per list) and only the corners they use.</summary>
        static Mesh Build(Mesh source, string name, params List<int>[] subMeshes)
        {
            var verts = source.vertices;
            var normals = source.normals;
            var uvs = source.uv;
            var remap = new Dictionary<int, int>();
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var mesh = new Mesh { name = name };
            var indices = new List<int[]>();
            foreach (var list in subMeshes)
            {
                var sub = new List<int>();
                foreach (var old in list ?? new List<int>())
                {
                    if (!remap.TryGetValue(old, out int i))
                    {
                        remap[old] = i = v.Count;
                        v.Add(verts[old]);
                        n.Add(normals[old]);
                        uv.Add(uvs[old]);
                    }
                    sub.Add(i);
                }
                indices.Add(sub.ToArray());
            }
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = indices.Count;
            for (int s = 0; s < indices.Count; s++) mesh.SetTriangles(indices[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
