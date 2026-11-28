using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Fills the open grass round a level with more town: rows of Town-kit houses along back streets, and woods out
    /// to the horizon. A house never cuts a line of sight from a vantage point to what you must see: one that would
    /// is lowered a storey at a time, and left out if even the lowest one would. Only scenery: the houses' blocks
    /// keep their colliders like every building, the trees have none.
    /// </summary>
    public sealed class TownFill
    {
        readonly GameObject prefab;
        readonly Transform parent;
        readonly Material[] pastels;
        readonly System.Random random;
        readonly Vector3[] eyes;
        readonly List<Vector3> targets;
        readonly Rect[] taken;
        int placed, lowered, skipped;

        /// <summary>Optional: called for every house once it's dressed (the block, its merged kit mesh), e.g. to light its windows at night.</summary>
        public System.Action<GameObject, GameObject> Dress;

        /// <param name="taken">Areas (x, z) already built on: the level itself, its streets, the vantage points.</param>
        public TownFill(GameObject prefab, Transform parent, Material[] pastels, System.Random random, Vector3[] eyes, List<Vector3> targets, Rect[] taken)
        {
            this.prefab = prefab;
            this.parent = parent;
            this.pastels = pastels;
            this.random = random;
            this.eyes = eyes;
            this.targets = targets;
            this.taken = taken;
        }

        /// <summary>
        /// A row of houses <paramref name="depth"/> deep at <paramref name="fixedCoord"/> (x when it runs along z),
        /// from <paramref name="from"/> to <paramref name="to"/>, with 4–8 m alleys; their shop fronts face the
        /// street at <paramref name="streetCoord"/>.
        /// </summary>
        public void Row(string name, float fixedCoord, bool alongZ, float from, float to, float depth, float streetCoord)
        {
            float at = from;
            for (int i = 0; at < to - 8f; i++)
            {
                float length = Mathf.Min(14f + random.Next(5) * 3f, to - at);
                float height = 3f * (3 + random.Next(3)); // 9, 12 or 15 m
                Vector3 centre = alongZ ? new Vector3(fixedCoord, 0f, at + length / 2f) : new Vector3(at + length / 2f, 0f, fixedCoord);
                Vector3 size = alongZ ? new Vector3(depth, height, length) : new Vector3(length, height, depth);
                at += length + 4f + random.Next(3) * 2f; // alleys of 4–8 m
                if (Overlaps(centre, size)) { skipped++; continue; }

                // Lower it until no line of sight passes through it (with its parapet)
                float original = size.y;
                while (size.y >= 6f && CutsASightLine(centre, size + Vector3.up)) size.y -= 3f;
                if (size.y < 6f) { skipped++; continue; }
                if (size.y < original) lowered++;

                var house = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                house.name = $"{name} {i + 1}";
                house.transform.position = centre;
                house.transform.localScale = size;
                house.GetComponentInChildren<Renderer>().sharedMaterial = pastels[random.Next(pastels.Length)];
                Vector3 street = alongZ ? new Vector3(streetCoord, 0f, centre.z) : new Vector3(centre.x, 0f, streetCoord);
                var kit = BuildingKit.Wrap(house, street);
                Dress?.Invoke(house, kit);
                AddDistantLook(house, kit);
                placed++;
            }
        }

        /// <summary>
        /// The house's full Town-kit look only while it's big on screen: when it shrinks below 20% of the screen's
        /// height (with the project's LOD bias of 2, about a tenth) it's drawn as its plain coloured block instead.
        /// The scope's narrow view makes houses big on screen, so through the scope they keep their windows.
        /// Keeps a few hundred houses cheap (L4: 17 ms a frame down to 6).
        /// </summary>
        static void AddDistantLook(GameObject house, GameObject kit)
        {
            var block = house.transform.GetChild(0).GetComponent<Renderer>();
            block.enabled = true;
            var lod = house.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.2f, kit.GetComponentsInChildren<Renderer>()),
                new LOD(0.004f, new[] { block })
            });
            lod.RecalculateBounds();
            CheapShadows(house);
        }

        /// <summary>Gives the filler houses in every game scene their cheap shadows, without rebuilding the levels.</summary>
        [MenuItem("SniperGame/Setup/Cheap Filler Shadows (all scenes)")]
        public static string CheapShadowsEverywhere()
        {
            var log = new System.Text.StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(entry.path);
                if (!name.StartsWith("L0") && !name.StartsWith("Daily_")) continue;
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(entry.path);
                int changed = 0;
                foreach (var lod in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                    if (CheapShadows(lod.gameObject)) changed++;
                if (changed > 0) UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                log.AppendLine($"{name}: {changed} houses");
            }
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            return log.ToString();
        }

        /// <summary>
        /// A filler house's shadow is just a box, so its detailed kit mesh (thousands of window corners, drawn again
        /// for each shadow cascade) needn't cast it: an invisible copy of its plain block casts the same shadow for a
        /// few corners. In the Gala's town this saved most of the frame. Safe to call again (does nothing twice).
        /// </summary>
        public static bool CheapShadows(GameObject house)
        {
            var lod = house.GetComponent<LODGroup>();
            if (lod == null || house.transform.Find("Shadow Box") != null) return false;
            foreach (var level in lod.GetLODs())
                foreach (var r in level.renderers)
                    if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var block = house.transform.GetChild(0);
            var shadow = Object.Instantiate(block.gameObject, house.transform);
            shadow.name = "Shadow Box";
            shadow.transform.SetLocalPositionAndRotation(block.localPosition, block.localRotation);
            shadow.transform.localScale = block.localScale;
            foreach (var c in shadow.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); // the block already blocks
            var renderer = shadow.GetComponent<Renderer>();
            renderer.enabled = true;
            renderer.forceRenderingOff = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            return true;
        }

        /// <summary>Would a building here (foot centre, size) stand on something already built, or hide part of a view?</summary>
        public bool Blocks(Vector3 foot, Vector3 size) => Overlaps(foot, size) || CutsASightLine(foot, size + Vector3.up);

        /// <summary>Would something here (foot centre, size) hide part of a view? (Ignores what's already built.)</summary>
        public bool HidesView(Vector3 foot, Vector3 size) => CutsASightLine(foot, size + Vector3.up);

        /// <summary>A line for the log: how many houses went in, were lowered, or were left out.</summary>
        public string Summary => $"{placed} houses ({lowered} lowered to keep the views), {skipped} left out";

        /// <summary>Does a box (foot centre, size) stand in a line of sight from a vantage point?</summary>
        bool CutsASightLine(Vector3 foot, Vector3 size)
        {
            var box = new Bounds(foot + Vector3.up * size.y / 2f, size);
            foreach (var eye in eyes)
                foreach (var target in targets)
                {
                    Vector3 to = target - eye;
                    if (box.IntersectRay(new Ray(eye, to), out float d) && d < to.magnitude) return true;
                }
            return false;
        }

        bool Overlaps(Vector3 foot, Vector3 size)
        {
            var box = new Rect(foot.x - size.x / 2f, foot.z - size.z / 2f, size.x, size.z);
            foreach (var t in taken)
                if (box.Overlaps(t)) return true;
            return false;
        }

        /// <summary>Paving just to look at (people walk only where the level's NavMesh is).</summary>
        public static void Paved(Transform parent, string name, Vector3 centre, Vector2 size, Material paving)
        {
            var go = Ground(parent, name, centre, size, paving);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        /// <summary>
        /// Trees on a jittered grid over <paramref name="area"/>, in clumps where a soft noise pattern is above
        /// <paramref name="openness"/> (a park is mostly lawn, woods are thick), never inside <paramref name="avoid"/>.
        /// Merged into one mesh saved as Generated/Woods/&lt;prefix&gt;_&lt;name&gt;, so a few thousand trees stay cheap. The trees
        /// stand at <paramref name="groundY"/>, and are the Town trees unless <paramref name="kinds"/> names others (pines).
        /// </summary>
        public static void Woods(Transform env, System.Random random, string prefix, string name, Rect area, float spacing, float openness, Rect avoid,
            float groundY = 0f, (string folder, string model)[] kinds = null)
        {
            Physics.SyncTransforms();
            var temp = new GameObject(name + " (trees)").transform;
            temp.SetParent(env);
            int trees = 0;
            for (float x = area.xMin; x < area.xMax; x += spacing)
                for (float z = area.yMin; z < area.yMax; z += spacing)
                {
                    float px = x + (float)(random.NextDouble() - 0.5) * spacing * 0.8f;
                    float pz = z + (float)(random.NextDouble() - 0.5) * spacing * 0.8f;
                    if (avoid.Contains(new Vector2(px, pz))) continue;
                    if (Physics.CheckBox(new Vector3(px, groundY + 4.6f, pz), new Vector3(2.2f, 4f, 2.2f))) continue; // never inside a building
                    if (Mathf.PerlinNoise(px * 0.025f + 31f, pz * 0.025f + 7f) < openness) continue; // a lawn or a clearing
                    var (folder, model) = kinds != null ? kinds[random.Next(kinds.Length)] : ("Town", random.Next(2) == 0 ? "TreeLarge" : "TreeSmall");
                    var tree = ArtKit.Place(folder, model, temp, new Vector3(px, groundY, pz), random.Next(360));
                    tree.transform.localScale = Vector3.one * (0.8f + (float)random.NextDouble() * 0.55f);
                    trees++;
                }
            var merged = ArtKit.Merge(temp.gameObject, $"Assets/_Game/Generated/Woods/{prefix}_{name.Replace(" ", "").Replace("(", "_").Replace(")", "")}.asset", name);
            merged.transform.SetParent(env, true);
            merged.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // far off: not worth the shadow passes
            Object.DestroyImmediate(temp.gameObject);
            Debug.Log($"[SniperGame] {name}: {trees} trees");
        }
    }
}
