using System;
using System.Collections.Generic;
using System.Linq;
using SniperGame.DevTools;
using SniperGame.NPC;
using SniperGame.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static SniperGame.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace SniperGame.Editor
{
    /// <summary>
    /// Shared pieces for the scene builders: golden-hour sun, placeholder blocks, vantage points,
    /// and dropping in the player (input + rig + dev tools). Call these after NewScene.
    /// </summary>
    public static class GreyboxKit
    {
        /// <summary>The golden-hour look: low warm sun, sky, haze and colour grade (see LookBuilder).</summary>
        public static void WarmSun() => LookBuilder.ApplyToScene();

        public static GameObject Block(Transform parent, string name, Vector3 position, Vector3 scale, Material mat,
            PrimitiveType shape = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (shape == PrimitiveType.Cylinder)
            {
                // Unity's cylinder comes with a capsule collider, which on a wide flat cylinder (a fountain
                // basin) turns into a tall invisible ball. Use the cylinder's own shape instead.
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.AddComponent<MeshCollider>().convex = true;
            }
            return go;
        }

        /// <summary>A flat ground plane (planes are 10 m, so size is in metres).</summary>
        public static GameObject Ground(Transform parent, string name, Vector3 centre, Vector2 sizeMetres, Material mat)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = name;
            ground.transform.SetParent(parent);
            ground.transform.position = centre;
            ground.transform.localScale = new Vector3(sizeMetres.x / 10f, 1f, sizeMetres.y / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = mat;
            return ground;
        }

        /// <summary>A vantage point at eye position, facing a spot (tilted down a little).</summary>
        public static VantagePoint Vantage(Transform parent, string name, int order, Vector3 position, Vector3 lookAt)
        {
            var go = new GameObject($"Vantage {order + 1} - {name}");
            go.transform.SetParent(parent);
            Vector3 flat = lookAt - position;
            flat.y = 0f;
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(flat) * Quaternion.Euler(4f, 0f, 0f));
            var point = go.AddComponent<VantagePoint>();
            SetString(point, "displayName", name);
            SetInt(point, "order", order);
            return point;
        }

        /// <summary>
        /// Bakes a NavMesh from the colliders under <paramref name="walkable"/> (only there, so the
        /// big ground plane and rooftops stay out of it) and saves it as an asset next to the scene.
        /// </summary>
        public static void BakeNavMesh(Transform walkable, string assetPath)
        {
            var surface = walkable.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
        }

        /// <summary>A place people run to when they panic. Uses the Exit prefab when given.</summary>
        public static NpcExit Exit(Transform parent, string name, Vector3 position, GameObject prefab = null)
        {
            var go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent) : new GameObject();
            go.name = $"Exit - {name}";
            go.transform.SetParent(parent);
            go.transform.position = position;
            return go.TryGetComponent(out NpcExit exit) ? exit : go.AddComponent<NpcExit>();
        }

        /// <summary>
        /// A looping route of waypoints: each is (position, seconds to wait, is it the target's
        /// still moment, which way to face while waiting).
        /// </summary>
        public static WaypointRoute Route(Transform parent, string name, params (Vector3 position, float idle, bool still, Vector3 facing)[] points)
        {
            var route = new GameObject(name);
            route.transform.SetParent(parent);
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                var wp = new GameObject($"Point {i + 1}{(p.still ? " (still moment)" : p.idle > 0f ? $" (wait {p.idle:0} s)" : "")}");
                wp.transform.SetParent(route.transform);
                wp.transform.SetPositionAndRotation(p.position + Vector3.up * 0.02f, Quaternion.LookRotation(p.facing));
                var waypoint = wp.AddComponent<Waypoint>();
                SetFloat(waypoint, "idleSeconds", p.idle);
                SetBool(waypoint, "stillMoment", p.still);
            }
            return route.AddComponent<WaypointRoute>();
        }

        /// <summary>Places a Person at the start of a route and gives them the route.</summary>
        public static GameObject Person(GameObject prefab, Transform parent, string name, WaypointRoute route)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            person.name = name;
            var start = route.transform.GetChild(0);
            person.transform.SetPositionAndRotation(start.position, start.rotation);
            SetRef(person.GetComponent<NpcBrain>(), "route", route);
            return person;
        }

        /// <summary>
        /// Fills a place with walkers: each person gets a route of 3–4 stops picked at random from
        /// <paramref name="spots"/> (points on the walkable ground), pausing at some of them, as if
        /// browsing. The same seed always gives the same crowd. <paramref name="outfitFor"/> can dress
        /// person i in a set outfit (dock workers in hard hats); return null for a random everyday one.
        /// </summary>
        public static List<GameObject> Crowd(GameObject prefab, Transform parent, string name, int count,
            IList<Vector3> spots, int seed, Func<int, Outfit?> outfitFor = null)
        {
            var random = new System.Random(seed);
            var group = new GameObject(name).transform;
            group.SetParent(parent);
            var routes = new GameObject($"{name} Routes").transform;
            routes.SetParent(group);
            var people = new List<GameObject>();

            for (int i = 0; i < count; i++)
            {
                int stops = Mathf.Min(spots.Count, 3 + random.Next(2));
                var picked = spots.OrderBy(_ => random.Next()).Take(stops).ToList();
                var points = picked.Select(spot =>
                {
                    float idle = random.NextDouble() < 0.5 ? 0f : 2f + (float)random.NextDouble() * 6f; // some stops are browsing
                    float angle = (float)random.NextDouble() * 360f;
                    return (spot, idle, false, Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
                }).ToArray();

                var person = Person(prefab, group, $"{name} {i + 1}", Route(routes, $"{name} {i + 1} Route", points));
                var outfit = outfitFor?.Invoke(i);
                if (outfit.HasValue) SetOutfit(person.GetComponent<NpcAppearance>(), outfit.Value);
                people.Add(person);
            }
            return people;
        }

        /// <summary>Gives a person a set outfit (saved with the scene, worn when the level starts).</summary>
        public static void SetOutfit(NpcAppearance appearance, Outfit outfit)
        {
            var so = new SerializedObject(appearance);
            so.FindProperty("usePreset").boolValue = true;
            var p = so.FindProperty("preset");
            p.FindPropertyRelative("jacket").colorValue = outfit.jacket;
            p.FindPropertyRelative("trousers").colorValue = outfit.trousers;
            p.FindPropertyRelative("hat").enumValueIndex = (int)outfit.hat;
            p.FindPropertyRelative("hatColor").colorValue = outfit.hatColor;
            p.FindPropertyRelative("backpack").boolValue = outfit.backpack;
            p.FindPropertyRelative("backpackColor").colorValue = outfit.backpackColor;
            p.FindPropertyRelative("vest").boolValue = outfit.vest;
            p.FindPropertyRelative("vestColor").colorValue = outfit.vestColor;
            p.FindPropertyRelative("glasses").boolValue = outfit.glasses;
            p.FindPropertyRelative("tie").boolValue = outfit.tie;
            p.FindPropertyRelative("tieColor").colorValue = outfit.tieColor;
            p.FindPropertyRelative("umbrella").boolValue = outfit.umbrella;
            p.FindPropertyRelative("umbrellaColor").colorValue = outfit.umbrellaColor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Rebuilds the PlayerInput, PlayerRig and GameUI prefabs and places them (GameUI = dossier,
        /// journal page, pause menu and mouse handling), plus a Dev Tools object with the F1 input panel.
        /// Removes the scene's default camera.
        /// </summary>
        public static GameObject SpawnPlayer(bool endlessSpare)
        {
            if (Camera.main != null) Object.DestroyImmediate(Camera.main.gameObject); // the rig brings its own

            var settings = LoadOrCreateControlSettings();
            var calm = EnsureDifficulties();

            var inputPrefab = PlayerRigBuilder.BuildInputPrefab(settings);
            var rigPrefab = PlayerRigBuilder.BuildRigPrefab(new PlayerRigBuilder.RigAssets
            {
                Difficulty = calm,
                Settings = settings,
                Ballistics = LoadOrCreateBallistics(),
                BulletPrefab = RangePrefabBuilder.BuildBullet(),
                PuffPrefab = RangePrefabBuilder.BuildPuff(),
                EndlessSpare = endlessSpare,
                Sounds = AudioBuilder.LoadOrCreateLibrary()
            });
            PrefabUtility.InstantiatePrefab(inputPrefab);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            PrefabUtility.InstantiatePrefab(MenuBuilder.BuildPrefab());
            AudioBuilder.AddAmbience();

            var dev = new GameObject("Dev Tools");
            SetRef(dev.AddComponent<InputDebugHUD>(), "aim", rig.GetComponent<AimController>());
            return rig;
        }
    }
}
