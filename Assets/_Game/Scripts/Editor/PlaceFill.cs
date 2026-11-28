using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SniperGame.NPC;
using SniperGame.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace SniperGame.Editor
{
    /// <summary>
    /// Fills the bare stretches of the places already built with street furniture from the art set: stalls,
    /// benches, trees, lamps, crates, tables, parked cars. Everything goes under one "Street Furniture" object per
    /// scene (made again from scratch each time, so the menu can be run as often as you like).
    ///
    /// A thing is only put down where it does no harm, checked against the scene itself:
    ///  - never on or beside a spot where someone stops, an exit, or the target's own walk;
    ///  - never into something already there (or another new thing);
    ///  - anything taller than a table must leave every vantage point's view of the target's walk and of every
    ///    still moment clear, so no shot the dossier promises is taken away.
    /// What stands on the ground gets a simple blocker (bullets and sight meet it) and is cut out of the walking map,
    /// so people walk round it; a tree or a lamp blocks only at its trunk.
    /// </summary>
    public static class PlaceFill
    {
        const string RootName = "Street Furniture";

        [MenuItem("SniperGame/Setup/Fill Bare Places")]
        public static string FillEverywhere()
        {
            var log = new StringBuilder();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(entry.path);
                if (PlanFor(name) == null) continue;
                var scene = OpenWithoutFurniture(entry.path);
                log.AppendLine(FillOpenScene());
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            return log.ToString();
        }

        /// <summary>
        /// Opens a scene with last time's furniture gone from the walking map too. Each thing cuts a hole in the map
        /// (even in the editor), and the holes outlive the things until the scene is loaded again; a second fill
        /// would find "no ground" exactly where the first one put its lamps and trees. So: remove, save, open again.
        /// </summary>
        static UnityEngine.SceneManagement.Scene OpenWithoutFurniture(string path)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var old = GameObject.Find(RootName);
            if (old == null) return scene;
            UnityEngine.Object.DestroyImmediate(old);
            EditorSceneManager.SaveScene(scene);
            return EditorSceneManager.OpenScene(path);
        }

        /// <summary>Fills the scene that's open (not saved: for looking at a layout before keeping it).</summary>
        public static string FillOpenScene()
        {
            string name = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var plan = PlanFor(name);
            if (plan == null) return name + ": nothing planned";
            var filler = new Filler();
            plan(filler);
            return $"{name}: {filler.Report}";
        }

        /// <summary>Opens a scene, fills it (unsaved) and saves a picture of it from a camera pose: for trying a layout.</summary>
        public static string Preview(string scene, string pngPath, Vector3 from, Vector3 lookAt, bool fill = true)
        {
            if (fill) OpenWithoutFurniture($"Assets/_Game/Scenes/{scene}.unity");
            else EditorSceneManager.OpenScene($"Assets/_Game/Scenes/{scene}.unity");
            string report = fill ? FillOpenScene() : "as it was";
            var target = new RenderTexture(1280, 800, 24);
            var rig = new GameObject("Preview Camera");
            var camera = rig.AddComponent<Camera>();
            camera.fieldOfView = 50f;
            camera.farClipPlane = 3000f;
            camera.targetTexture = target;
            rig.transform.position = from;
            rig.transform.LookAt(lookAt);
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pngPath));
            System.IO.File.WriteAllBytes(pngPath, picture.EncodeToPNG());
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rig);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(picture);
            return report;
        }

        static Action<Filler> PlanFor(string scene)
        {
            switch (scene)
            {
                case "L02_MarketSquare":
                case "Daily_Market": return MarketSquare;
                case "L03_HarborDocks":
                case "Daily_Harbor": return HarborQuay;
                case "L04_GrandHotel":
                case "Daily_Hotel": return HotelAvenue;
                case "L05_MountainPass":
                case "Daily_Mountain": return MountainPass;
                case "L07_EmbassyGala":
                case "Daily_Gala": return GalaLawn;
                default: return null;
            }
        }

        // ---------- The places ----------

        static readonly Color[] Canopies =
        {
            new Color(0.80f, 0.36f, 0.32f), new Color(0.92f, 0.64f, 0.28f), new Color(0.38f, 0.56f, 0.78f),
            new Color(0.94f, 0.90f, 0.80f), new Color(0.46f, 0.68f, 0.52f)
        };

        /// <summary>
        /// The square was a fountain and one row of stalls on bare ground. Now: benches and small trees round the
        /// fountain, a row of stalls down each side, lamps, a few café tables, pigeons by the water.
        /// </summary>
        static void MarketSquare(Filler f)
        {
            Vector3 fountain = f.Find("Fountain", new Vector3(0f, 0f, 216f));
            // Benches facing the water, and small trees further out between them
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 45f * Mathf.Deg2Rad;
                Vector3 seat = fountain + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 7.5f;
                f.Bench(seat.x, seat.z, Mathf.Atan2(fountain.x - seat.x, fountain.z - seat.z) * Mathf.Rad2Deg);
            }
            // A row of stalls down the west and east sides, facing in, each with its own canopy
            int stall = 0;
            foreach (float z in new[] { 203f, 210f, 217f, 224f, 231f })
            {
                Stall(f, -31.5f, z, 90f, stall++);
                Stall(f, 31.5f, z, -90f, stall++);
            }
            // Crates of goods beside the side stalls
            foreach (float z in new[] { 206.5f, 213.5f, 220.5f, 227.5f })
            {
                f.Put("Harbor", "Crate", -31.8f, z, z * 7f);
                f.Put("Harbor", "Crate", 31.8f, z + 0.4f, z * 11f);
            }
            // Lamps and small trees wherever they hide nothing, spread over the open ground; big trees on the grass
            // round the square
            int lamps = 0, trees = 0;
            for (float z = 200f; z <= 240f; z += 6.5f)
                for (float x = -24f; x <= 24f; x += 8f)
                {
                    bool odd = Mathf.RoundToInt((x + 24f) / 8f + (z - 200f) / 6.5f) % 2 == 1;
                    if (odd && lamps < 10 && f.Put("Town", "StreetLamp", x + 1.5f, z + 2f, x < 0f ? 90f : -90f, trunk: 0.25f) != null) lamps++;
                    if (!odd && trees < 7 && f.Put("Town", "TreeSmall", x - 2f, z + 3f, x * 31f + z, trunk: 0.5f) != null) trees++;
                }
            for (float x = -30f; x <= 30f; x += 7.5f) f.Put("Town", "TreeLarge", x, 250f, x * 13f, trunk: 0.7f, offTheWalk: true);
            for (float z = 194f; z <= 244f; z += 8f)
            {
                f.Put("Town", "TreeLarge", -37.5f, z, z * 5f, trunk: 0.7f, offTheWalk: true);
                f.Put("Town", "TreeLarge", 37.5f, z + 3f, z * 9f, trunk: 0.7f, offTheWalk: true);
            }
            // Café tables in the two north corners, benches along the south row and by the side stalls
            foreach (float x in new[] { -25f, -21.5f, 14f, 17.5f })
                foreach (float z in new[] { 236.5f, 240.5f })
                    f.Put("Hotel", "BistroTable", x, z, 90f);
            foreach (float x in new[] { -24f, -12f, 0f, 12f, 24f })
                f.Bench(x, 196.5f, 0f);
            foreach (float z in new[] { 207f, 221f, 235f })
            {
                f.Bench(-26.5f, z, 90f);
                f.Bench(26.5f, z, -90f);
            }
            for (int i = 0; i < 8; i++) // a wider ring of benches where the first ring had to leave gaps
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Vector3 seat = fountain + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 10.5f;
                f.Bench(seat.x, seat.z, Mathf.Atan2(fountain.x - seat.x, fountain.z - seat.z) * Mathf.Rad2Deg);
            }
            // Small things: pigeons by the water, a cat by a stall, balloons on two stalls
            f.Put("Town", "Pigeons", fountain.x + 5.2f, fountain.z - 3.5f, 40f, lift: 0.15f, solid: false);
            f.Put("Town", "Pigeons", fountain.x - 4.8f, fountain.z + 4.2f, 200f, lift: 0.15f, solid: false);
            f.Put("Town", "Cat", -29.6f, 213.5f, 120f, lift: 0.16f, solid: false);
            f.Put("Town", "Balloon", -29.9f, 208.3f, 0f, lift: 3.4f, solid: false);
            f.Put("Town", "Balloon", 29.9f, 222.3f, 0f, lift: 3.4f, solid: false);
        }

        static readonly Color[] ContainerPaints =
        {
            new Color(0.72f, 0.30f, 0.26f), new Color(0.26f, 0.44f, 0.68f), new Color(0.30f, 0.58f, 0.42f), new Color(0.84f, 0.56f, 0.22f)
        };

        /// <summary>
        /// The quay was an empty apron between the ship and the container yard. Now: stacks of crates where the
        /// dockers work, a few single containers waiting to be moved, lamps along it, benches by the warehouses.
        /// </summary>
        static void HarborQuay(Filler f)
        {
            f.Scatter(3, 44, -85f, 350f, 392f, 462f, (random, x, z) =>
            {
                var crate = f.Put("Harbor", "Crate", x, z, random.Next(4) * 90f);
                if (crate == null) return null;
                // A stack: a row of two to four beside it, some with another on top
                int row = 1 + random.Next(3);
                for (int i = 1; i <= row; i++)
                {
                    var next = f.Put("Harbor", "Crate", x + i * 1.34f, z + (float)random.NextDouble() * 0.1f, random.Next(4) * 90f, snug: true);
                    if (next != null && random.Next(2) == 0) f.Put("Harbor", "Crate", x + i * 1.34f - 0.3f, z, random.Next(360), lift: 0.8f, solid: false);
                }
                return crate;
            });
            f.Scatter(5, 16, -80f, 345f, 396f, 458f, (random, x, z) =>
            {
                var box = f.Put("Harbor", "ShippingContainer", x, z, random.Next(2) * 90f);
                if (box != null) ArtKit.Recolour(box, "Paint", ContainerPaints[random.Next(ContainerPaints.Length)], "Container");
                return box;
            });
            for (float x = -75f; x <= 345f; x += 30f)
            {
                f.Put("Town", "StreetLamp", x, 394f, 0f, trunk: 0.25f);
                f.Put("Town", "StreetLamp", x + 15f, 441f, 180f, trunk: 0.25f);
            }
            f.Scatter(7, 8, -80f, 340f, 390f, 394f, (random, x, z) => f.Bench(x, z, 0f));
        }

        /// <summary>
        /// The avenue in front of the hotel was a bare pavement. Now: a line of lamps and small trees along the kerb,
        /// and benches along the house fronts.
        /// </summary>
        static void HotelAvenue(Filler f)
        {
            for (float x = -38f; x <= 244f; x += 22f)
            {
                f.Put("Town", "StreetLamp", x, 276.6f, 180f, trunk: 0.25f);
                f.Put("Town", "TreeSmall", x + 11f, 277f, x * 17f, trunk: 0.5f);
            }
            for (float x = -33f; x <= 240f; x += 22f)
                if (f.Bench(x + 5.5f, 282.4f, 180f) == null) f.Bench(x + 5.5f, 280.6f, 180f); // by the house fronts, facing the avenue
        }

        /// <summary>
        /// Above the checkpoint the hillside was bare grass. Now: pines behind it, thinning out along the road. (The
        /// slopes below the roads stay open: that's where every shot at the convoy crosses.)
        /// </summary>
        static void MountainPass(Filler f)
        {
            f.Scatter(13, 34, -75f, 75f, 371f, 402f, (random, x, z) =>
                f.Put("Mountain", random.Next(3) == 0 ? "PineTreeLarge" : "PineTree", x, z, random.Next(360), trunk: 0.6f, offTheWalk: true, scale: 0.85f + (float)random.NextDouble() * 0.4f));
            f.Put("Harbor", "Crate", -8.6f, 364.2f, 20f);
            f.Put("Harbor", "Crate", -9.9f, 364.4f, 75f);
            f.Bench(12f, 365.2f, 180f);
        }

        /// <summary>
        /// The embassy's lawn was a gazebo and five tables on a field. Now: more tables, benches, garden lamps and
        /// clipped hedges, with park trees wherever they hide nothing.
        /// </summary>
        static void GalaLawn(Filler f)
        {
            f.Scatter(17, 9, -38f, 38f, 260f, 330f, (random, x, z) => f.Put("Hotel", "RoundTable", x, z, random.Next(360)));
            f.Scatter(19, 9, -40f, 40f, 258f, 332f, (random, x, z) => f.Put("Hotel", "BistroTable", x, z, random.Next(4) * 45f));
            f.Scatter(23, 12, -41f, 41f, 257f, 333f, (random, x, z) => f.Bench(x, z, random.Next(4) * 90f));
            f.Scatter(29, 10, -41f, 41f, 257f, 333f, (random, x, z) => f.Put("Later", "GardenHedge", x, z, random.Next(2) * 90f));
            f.Scatter(31, 10, -41f, 41f, 257f, 333f, (random, x, z) => f.Put("Town", "StreetLamp", x, z, random.Next(4) * 90f, trunk: 0.25f));
            f.Scatter(37, 8, -41f, 41f, 257f, 333f, (random, x, z) => f.Put("Hotel", "ParkTree", x, z, random.Next(360), trunk: 0.6f));
        }

        static void Stall(Filler f, float x, float z, float yaw, int index)
        {
            var stall = f.Put("Market", "MarketStall", x, z, yaw);
            if (stall == null) return;
            ArtKit.Recolour(stall, "Canopy", Canopies[index % Canopies.Length], "Market");
            if (index % 3 != 1) ArtKit.Place("Market", "FruitCrates", stall.transform.parent, stall.transform.position, yaw); // its pivot is the stall's
        }

        // ---------- The careful part ----------

        public class Filler
        {
            readonly Transform root;
            readonly List<Vector3> stops = new List<Vector3>();        // where anyone stops or turns
            readonly List<Vector3> exits = new List<Vector3>();
            readonly List<Vector3> targetWalk = new List<Vector3>();   // points along the target's own walk
            readonly List<Vector3> eyes = new List<Vector3>();
            readonly List<Vector3> mustSee = new List<Vector3>();
            readonly List<Bounds> placed = new List<Bounds>();
            readonly Dictionary<string, int> refused = new Dictionary<string, int>();
            int added;
            float clearOfNew = 0.5f;

            public string Report => $"{added} things added" + (refused.Count > 0 ? "; left out: " + string.Join(", ", refused.Select(r => $"{r.Value} × {r.Key}")) : "");

            public Filler()
            {
                var old = GameObject.Find(RootName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
                Physics.SyncTransforms();
                root = new GameObject(RootName).transform;

                bool daily = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("Daily");
                foreach (var point in UnityEngine.Object.FindObjectsByType<Waypoint>(FindObjectsSortMode.None))
                {
                    stops.Add(point.transform.position);
                    // Still moments (and in a daily place anyone's longer stop, since anyone can be today's target)
                    if (point.IsStillMoment || (daily && point.IdleSeconds >= 5f)) mustSee.Add(point.transform.position);
                }
                foreach (var exit in UnityEngine.Object.FindObjectsByType<NpcExit>(FindObjectsSortMode.None)) exits.Add(exit.transform.position);
                foreach (var vantage in UnityEngine.Object.FindObjectsByType<VantagePoint>(FindObjectsSortMode.None)) eyes.Add(vantage.transform.position);
                foreach (var target in UnityEngine.Object.FindObjectsByType<TargetData>(FindObjectsSortMode.None))
                {
                    var brain = target.GetComponent<NpcBrain>();
                    var route = brain != null ? new SerializedObject(brain).FindProperty("route").objectReferenceValue as WaypointRoute : null;
                    if (route == null) continue;
                    for (int i = 0; i < route.Count; i++)
                    {
                        Vector3 a = route.Get(i).transform.position, b = route.Get((i + 1) % route.Count).transform.position;
                        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.75f));
                        for (int s = 0; s < steps; s++) targetWalk.Add(Vector3.Lerp(a, b, s / (float)steps));
                    }
                    if (target.Cover != null) stops.Add(target.Cover.position);
                }
                // Every couple of metres of the target's walk has to stay in view, not only its corners
                for (int i = 0; i < targetWalk.Count; i += 3) mustSee.Add(targetWalk[i]);
                // The places a contract's big moment happens: the toast, the handover, where a passenger steps out
                foreach (var (type, field) in new[] { ("ToastEvent", "toastSpot"), ("HandoverEvent", "buyerSpot"), ("HandoverEvent", "dealerSpot"), ("CarPassenger", "standSpot") })
                    foreach (var script in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    {
                        if (script.GetType().Name != type) continue;
                        if (new SerializedObject(script).FindProperty(field)?.objectReferenceValue is Transform spot)
                        {
                            stops.Add(spot.position);
                            mustSee.Add(spot.position);
                        }
                    }
            }

            /// <summary>
            /// Tries random spots in a rectangle (always the same ones for the same seed) until <paramref name="count"/>
            /// things have been put down, or it has tried a dozen times as often. <paramref name="make"/> puts one
            /// thing at (x, z) and returns it, or null if it was left out.
            /// </summary>
            public void Scatter(int seed, int count, float xMin, float xMax, float zMin, float zMax, Func<System.Random, float, float, GameObject> make)
            {
                var random = new System.Random(seed);
                int made = 0;
                for (int tries = 0; tries < count * 12 && made < count; tries++)
                {
                    float x = xMin + (float)random.NextDouble() * (xMax - xMin), z = zMin + (float)random.NextDouble() * (zMax - zMin);
                    if (make(random, x, z) != null) made++;
                }
            }

            /// <summary>Where something already in the scene stands (by name), or a fallback.</summary>
            public Vector3 Find(string name, Vector3 fallback)
            {
                var found = GameObject.Find(name);
                return found != null ? found.transform.position : fallback;
            }

            /// <summary>A bench (its front is its +z) with a seat at each end.</summary>
            public GameObject Bench(float x, float z, float yaw)
            {
                var bench = Put("Town", "Bench", x, z, yaw);
                if (bench == null) return null;
                foreach (float side in new[] { -0.5f, 0.5f })
                {
                    var seat = new GameObject("Seat");
                    seat.transform.SetParent(bench.transform, false);
                    seat.transform.localPosition = new Vector3(side, 0f, 0.02f);
                    seat.AddComponent<SitSpot>();
                }
                return bench;
            }

            /// <summary>
            /// Puts a model down at (x, z) on the ground there, if it does no harm (see the class notes); returns null
            /// when it's left out. <paramref name="trunk"/>: for a tree or a lamp, how wide it blocks at the ground
            /// (the rest is leaves or a lamp head). <paramref name="lift"/>: how far above the ground its pivot goes.
            /// <paramref name="solid"/> false: a small thing with no blocker (pigeons, a balloon).
            /// </summary>
            public GameObject Put(string folder, string model, float x, float z, float yaw, float trunk = 0f, float lift = 0f, bool solid = true, float scale = 1f, bool offTheWalk = false, bool snug = false)
            {
                clearOfNew = snug ? 0.02f : 0.5f; // snug: right up against the last thing (a row of crates)
                var at = new Vector3(x, 0f, z);
                if (NavMesh.SamplePosition(at + Vector3.up * 2f, out var hit, 6f, NavMesh.AllAreas) && Flat(hit.position - at) < 0.4f) at.y = hit.position.y;
                else if (offTheWalk && Physics.Raycast(at + Vector3.up * 60f, Vector3.down, out var ground, 200f, ~0, QueryTriggerInteraction.Ignore)) at.y = ground.point.y;
                else return Refuse(model, "not on the ground people walk on");

                var thing = ArtKit.Place(folder, model, root, at + Vector3.up * lift, yaw);
                thing.transform.localScale = Vector3.one * scale;
                var renderers = thing.GetComponentsInChildren<Renderer>();
                var box = renderers[0].bounds;
                foreach (var r in renderers) box.Encapsulate(r.bounds);
                // What stands on the ground: the whole thing, or only its trunk
                var foot = trunk > 0f ? new Bounds(at + Vector3.up * box.size.y * 0.5f, new Vector3(trunk, box.size.y, trunk)) : box;

                string harm = !solid ? null : Harm(box, foot, at);
                if (harm != null)
                {
                    UnityEngine.Object.DestroyImmediate(thing);
                    return Refuse(model, harm);
                }
                if (solid)
                {
                    // A blocker and a hole in the walking map, in the thing's own axes
                    Vector3 size = trunk > 0f ? new Vector3(trunk, box.size.y, trunk) : LocalSize(thing, renderers);
                    Vector3 centre = trunk > 0f ? new Vector3(0f, box.size.y * 0.5f, 0f) : thing.transform.InverseTransformPoint(box.center);
                    var blocker = thing.AddComponent<BoxCollider>();
                    blocker.center = centre;
                    blocker.size = size;
                    var hole = thing.AddComponent<NavMeshObstacle>();
                    hole.shape = NavMeshObstacleShape.Box;
                    hole.center = centre;
                    hole.size = size + new Vector3(0.1f, 0f, 0.1f);
                    hole.carving = true;
                    placed.Add(foot);
                    Physics.SyncTransforms();
                }
                added++;
                return thing;
            }

            GameObject Refuse(string model, string why)
            {
                string key = $"{model} ({why})";
                refused[key] = refused.TryGetValue(key, out int n) ? n + 1 : 1;
                return null;
            }

            /// <summary>Why this thing can't go here, or null if it can.</summary>
            string Harm(Bounds box, Bounds foot, Vector3 at)
            {
                foreach (var stop in stops) if (Gap(foot, stop) < 1.7f) return "on a spot where someone stops";
                foreach (var exit in exits) if (Gap(foot, exit) < 3f) return "by a doorway people run to";
                foreach (var step in targetWalk) if (Gap(foot, step) < 1.5f) return "on the target's walk";
                foreach (var other in placed)
                {
                    var wide = other;
                    wide.Expand(new Vector3(clearOfNew, 0f, clearOfNew));
                    if (wide.Intersects(foot)) return "into another new thing";
                }
                // Something already standing there (the ground itself doesn't count: the check starts above it)
                var above = new Bounds(foot.center + Vector3.up * 0.2f, new Vector3(foot.size.x * 0.9f, Mathf.Max(0.1f, foot.size.y - 0.5f), foot.size.z * 0.9f));
                if (Physics.CheckBox(above.center, above.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return "into something already there";

                // Taller than a table: it mustn't hide the target's walk or a still moment from any vantage point
                if (box.max.y - at.y > 1.3f)
                {
                    var shadow = box;
                    shadow.Expand(new Vector3(0.7f, 0.6f, 0.7f));
                    foreach (var eye in eyes)
                        foreach (var spot in mustSee)
                            foreach (float height in new[] { 0.9f, 1.6f })
                            {
                                Vector3 from = eye + Vector3.up * 1.5f, to = spot + Vector3.up * height;
                                if (shadow.IntersectRay(new Ray(from, to - from), out float d) && d < Vector3.Distance(from, to)) return "in the way of a shot";
                            }
                }
                return null;
            }

            static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

            /// <summary>The gap on the ground between a box's edge and a point (0 inside it).</summary>
            static float Gap(Bounds box, Vector3 point)
            {
                float dx = Mathf.Max(Mathf.Abs(point.x - box.center.x) - box.extents.x, 0f);
                float dz = Mathf.Max(Mathf.Abs(point.z - box.center.z) - box.extents.z, 0f);
                return Mathf.Sqrt(dx * dx + dz * dz);
            }

            /// <summary>A thing's size in its own axes (its meshes' boxes, whichever way it's turned).</summary>
            static Vector3 LocalSize(GameObject thing, Renderer[] renderers)
            {
                var local = new Bounds();
                bool any = false;
                foreach (var r in renderers)
                {
                    var filter = r.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null) continue;
                    var toThing = thing.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    var b = filter.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = toThing.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one));
                        if (!any) { local = new Bounds(corner, Vector3.zero); any = true; }
                        else local.Encapsulate(corner);
                    }
                }
                return any ? local.size : Vector3.one;
            }
        }
    }
}
