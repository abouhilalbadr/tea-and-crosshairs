using System.Collections.Generic;
using System.Linq;
using SniperGame.Combat;
using SniperGame.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Makes the cars' windows read as glass. They were a pale tint so faint that the cabins looked open, as if
    /// a bullet could simply fly in. Now the glass is a stronger blue, and each pane carries two slanting streaks
    /// of light (the way glass is drawn in this kind of art), so you can see there is a window to break. The
    /// streaks are children of the pane, so they go when it shatters. VehicleBuilder calls <see cref="AddShine"/>
    /// for every car it builds; the menu does the cars in the scenes already built.
    /// </summary>
    public static class CarGlass
    {
        static readonly Color Tint = new Color(0.56f, 0.74f, 0.88f, 0.5f);
        const string ShineName = "Shine";

        [MenuItem("SniperGame/Setup/Car Glass In Built Scenes")]
        public static string ShineEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (!System.IO.File.ReadAllText(entry.path).Contains("Window Left")) continue;
                var scene = EditorSceneManager.OpenScene(entry.path);
                int count = 0;
                foreach (var vehicle in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    count += AddShine(vehicle.transform) + CloseUpperBody(vehicle.transform);
                if (count == 0) continue;
                EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{scene.name}: {count} panes and panels");
            }
            return log.ToString();
        }

        /// <summary>Gives every pane of this car its streaks (once) and the stronger glass. Returns how many panes it did.</summary>
        public static int AddShine(Transform car)
        {
            var glass = GetGlassMaterial("Car_Glass", Tint);
            if (glass.color != Tint)
            {
                glass.color = Tint;
                glass.SetFloat("_Smoothness", 0.95f);
                EditorUtility.SetDirty(glass);
            }
            var shine = GetGlassMaterial("Car_GlassShine", new Color(1f, 1f, 1f, 0.55f));

            int count = 0;
            foreach (var pane in car.GetComponentsInChildren<GlassPane>(true))
                foreach (var filter in pane.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (renderer == null || renderer.sharedMaterial != glass || filter.transform.Find(ShineName) != null) continue;
                    var streaks = Streaks(filter.sharedMesh);
                    if (streaks == null) continue;
                    var go = new GameObject(ShineName);
                    go.transform.SetParent(filter.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = streaks;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = shine;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    count++;
                }
            return count;
        }

        const string UpperBody = "Upper Body (stops bullets)";

        /// <summary>
        /// Makes the cabin's metal stop bullets. The greybox car was a body up to the window sills with windows all
        /// round; the kit car drawn over it has far less glass (only at the front of the cabin, and a small rear
        /// window), and where it shows metal instead there was nothing to stop a bullet: a shot went straight through
        /// the roof or the SUV's closed back to whoever sat inside. This adds unseen blocks for the roof, the sides
        /// behind the side windows, the back around the rear window and the corners beside the windscreen, measured
        /// from the car's own windows. What is left open is exactly the glass. Rebuilt each time; returns how many blocks.
        /// </summary>
        public static int CloseUpperBody(Transform car)
        {
            Transform left = car.Find("Window Left"), screen = car.Find("Windscreen"), rear = car.Find("Rear Window"), body = car.Find("Body"), model = car.Find("Model/body");
            if (left == null || screen == null || rear == null || body == null || model == null) return 0;
            var old = car.Find(UpperBody);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(UpperBody).transform;
            root.SetParent(car, false);

            Vector3 side = left.localPosition, sideSize = left.localScale;
            float x = Mathf.Abs(side.x), half = x + sideSize.x * 0.5f;                        // the cabin's half width
            float sill = body.localPosition.y + body.localScale.y * 0.5f;                     // the top of the lower body
            float glassTop = side.y + sideSize.y * 0.5f;
            float roofTop = KenneyCar.BoundsIn(car, model.GetComponent<MeshFilter>()).max.y;
            float glassBack = side.z - sideSize.z * 0.5f, glassFront = side.z + sideSize.z * 0.5f;
            float back = rear.localPosition.z;
            float screenBack = screen.localPosition.z - screen.localScale.z * 0.5f, screenFront = screen.localPosition.z + screen.localScale.z * 0.5f;
            float thick = Mathf.Max(rear.localScale.z, 0.08f);
            int count = 0;

            void Block(string name, Vector3 min, Vector3 max)
            {
                Vector3 size = max - min;
                if (size.x < 0.02f || size.y < 0.02f || size.z < 0.02f) return;
                var block = new GameObject(name);
                block.transform.SetParent(root, false);
                block.transform.localPosition = (min + max) * 0.5f;
                block.AddComponent<BoxCollider>().size = size;
                count++;
            }

            float rearBottom = rear.localPosition.y - rear.localScale.y * 0.5f, rearTop = rear.localPosition.y + rear.localScale.y * 0.5f;
            // (where the rear window reaches up past the side windows, as on the SUV, the roof stops in front of it)
            Block("Roof", new Vector3(-half, glassTop, rearTop > glassTop + 0.02f ? back + thick * 0.5f : back - thick * 0.5f), new Vector3(half, roofTop, screenBack));
            foreach (float s in new[] { -1f, 1f })
            {
                // The side behind the side window (the SUV's long closed flank, a saloon's rear pillar)
                Block("Side", new Vector3(Mathf.Min(s * (x - sideSize.x * 0.5f), s * half), sill, back), new Vector3(Mathf.Max(s * (x - sideSize.x * 0.5f), s * half), glassTop, glassBack));
                // The corner between the side window and the windscreen
                float inner = screen.localScale.x * 0.5f;
                Block("Front Corner", new Vector3(Mathf.Min(s * inner, s * half), sill, glassFront), new Vector3(Mathf.Max(s * inner, s * half), glassTop, Mathf.Max(screenFront, glassFront + 0.08f)));
                // The back, either side of the rear window
                float rearHalf = rear.localScale.x * 0.5f;
                Block("Back Side", new Vector3(Mathf.Min(s * rearHalf, s * half), sill, back - thick * 0.5f), new Vector3(Mathf.Max(s * rearHalf, s * half), roofTop, back + thick * 0.5f));
            }
            // The back, below and above the rear window
            Block("Back Below", new Vector3(-rear.localScale.x * 0.5f, sill, back - thick * 0.5f), new Vector3(rear.localScale.x * 0.5f, rearBottom, back + thick * 0.5f));
            Block("Back Above", new Vector3(-rear.localScale.x * 0.5f, rearTop, back - thick * 0.5f), new Vector3(rear.localScale.x * 0.5f, roofTop, back + thick * 0.5f));
            EditorUtility.SetDirty(car.gameObject);
            return count;
        }

        /// <summary>
        /// Two slanting bands cut out of a pane (a wide one and a thin one beside it), lifted a few millimetres off
        /// it on both faces. Saved next to the pane's own mesh, so every car of that kind shares them.
        /// </summary>
        static Mesh Streaks(Mesh pane)
        {
            string panePath = AssetDatabase.GetAssetPath(pane);
            if (string.IsNullOrEmpty(panePath)) return null;
            string path = panePath.Replace(".asset", "_Shine.asset");
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;

            var verts = pane.vertices;
            var tris = pane.triangles;
            if (tris.Length < 3) return null;
            // The pane's plane, and a slant across it: half along, half up
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < tris.Length; i += 3)
                normal += Vector3.Cross(verts[tris[i + 1]] - verts[tris[i]], verts[tris[i + 2]] - verts[tris[i]]);
            normal.Normalize();
            Vector3 along = Vector3.Cross(normal, Vector3.up);
            if (along.sqrMagnitude < 0.01f) along = Vector3.Cross(normal, Vector3.forward);
            along.Normalize();
            Vector3 up = Vector3.Cross(along, normal).normalized;
            Vector3 slant = (along + up * 0.9f).normalized;
            float low = verts.Min(v => Vector3.Dot(v, slant)), high = verts.Max(v => Vector3.Dot(v, slant));

            var points = new List<Vector3>();
            var indices = new List<int>();
            foreach (var (from, to) in new[] { (0.30f, 0.44f), (0.50f, 0.545f) })
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var band = new List<Vector3> { verts[tris[i]], verts[tris[i + 1]], verts[tris[i + 2]] };
                    band = Clip(band, slant, Mathf.Lerp(low, high, from), true);
                    band = Clip(band, slant, Mathf.Lerp(low, high, to), false);
                    if (band.Count < 3) continue;
                    foreach (float side in new[] { 1f, -1f }) // seen from outside and from inside
                    {
                        int first = points.Count;
                        foreach (var p in band) points.Add(p + normal * (0.004f * side));
                        for (int k = 1; k < band.Count - 1; k++)
                        {
                            indices.Add(first);
                            indices.Add(first + (side > 0f ? k : k + 1));
                            indices.Add(first + (side > 0f ? k + 1 : k));
                        }
                    }
                }
            if (indices.Count == 0) return null;

            var mesh = new Mesh { name = pane.name + " Shine" };
            mesh.SetVertices(points);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>The part of a polygon on one side of the line "dot(p, direction) = at" (Sutherland–Hodgman).</summary>
        static List<Vector3> Clip(List<Vector3> polygon, Vector3 direction, float at, bool keepAbove)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector3 a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                float da = Vector3.Dot(a, direction) - at, db = Vector3.Dot(b, direction) - at;
                bool aIn = keepAbove ? da >= 0f : da <= 0f, bIn = keepAbove ? db >= 0f : db <= 0f;
                if (aIn) result.Add(a);
                if (aIn != bIn) result.Add(Vector3.Lerp(a, b, da / (da - db)));
            }
            return result;
        }
    }
}
