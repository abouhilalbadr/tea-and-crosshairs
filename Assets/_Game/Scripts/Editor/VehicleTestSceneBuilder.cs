using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the VehicleTest scene for step 5a: a loop road on a field, a checkpoint on its south
    /// straight, and a two-car convoy (a sedan in front, an SUV behind with a passenger who gets out at
    /// the checkpoint and stands beside the car). Seen from a tower north of the road, about 120 m away.
    /// Menu: SniperGame > Setup > Build Vehicle Test Scene. Safe to run again.
    /// </summary>
    public static class VehicleTestSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/VehicleTest.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/VehicleTest_NavMesh.asset";

        static readonly Vector3 Checkpoint = new Vector3(0f, 0f, 106.5f);
        static readonly Vector3 Eye = new Vector3(0f, 16.7f, 232f);

        [MenuItem("SniperGame/Setup/Build Vehicle Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            var env = new GameObject("Environment").transform;
            var field = new GameObject("Field (walkable)").transform;
            field.SetParent(env);
            Ground(field, "Grass", new Vector3(0f, 0f, 150f), new Vector2(300f, 300f), GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f)));
            Block(env, "Tower", new Vector3(0f, 7.5f, 235f), new Vector3(6f, 15f, 6f), GetMaterial("Debug_Roof", new Color(0.72f, 0.42f, 0.29f)));
            BakeNavMesh(field, NavMeshPath);

            var path = BuildRoad(env);
            var stop = new GameObject("Stop - the checkpoint").AddComponent<VehicleStop>();
            stop.transform.position = Checkpoint;
            SetString(stop, "label", "the checkpoint");
            SetFloat(stop, "seconds", 12f);

            var convoyRoot = new GameObject("Convoy");
            var lead = VehicleBuilder.Car(convoyRoot.transform, "Lead Car", new Color(0.72f, 0.24f, 0.22f), suv: false);
            var suv = VehicleBuilder.Car(convoyRoot.transform, "Middle SUV", new Color(0.14f, 0.15f, 0.18f), suv: true);
            var convoy = convoyRoot.AddComponent<Convoy>();
            SetRef(convoy, "path", path);
            SetRefArray(convoy, "vehicles", new Object[] { lead, suv });
            SetRefArray(convoy, "stops", new Object[] { stop });
            SetFloat(convoy, "startDistance", 15f);

            // The passenger: rides in the back of the SUV, gets out at the checkpoint and stands a few metres from it
            var standSpot = new GameObject("Stand Spot").transform;
            standSpot.SetParent(suv.transform, false);
            standSpot.localPosition = new Vector3(-3.2f, 0f, -0.7f);
            standSpot.localRotation = Quaternion.LookRotation(Vector3.left); // looking away from the car
            var person = (GameObject)PrefabUtility.InstantiatePrefab(NpcPrefabBuilder.BuildPerson());
            person.name = "Passenger";
            person.transform.position = new Vector3(-37f, 0f, 114f); // on the field by the road; he's seated when the scene starts
            var passenger = person.AddComponent<CarPassenger>();
            SetRef(passenger, "vehicle", suv);
            SetInt(passenger, "seat", 1); // rear left
            SetString(passenger, "getOutAt", "the checkpoint");
            SetRef(passenger, "door", suv.transform.Find("Door Left"));
            SetRef(passenger, "standSpot", standSpot);

            Vantage(new GameObject("Vantage Points").transform, "Tower", 0, Eye, Checkpoint + Vector3.up);
            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: true);
            GameObject.Find("Dev Tools").AddComponent<DevAlertReadout>();

            PeopleDresser.DressAll(DressCode.Everyday);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Vehicle test scene built: {ScenePath}");
        }

        /// <summary>A rounded loop road (VehiclePath) with a grey strip drawn along it.</summary>
        static VehiclePath BuildRoad(Transform env)
        {
            var path = new GameObject("Road (path)").AddComponent<VehiclePath>();
            Vector3[] points =
            {
                new Vector3(-40f, 0f, 110f), new Vector3(40f, 0f, 110f), new Vector3(60f, 0f, 125f), new Vector3(60f, 0f, 175f),
                new Vector3(40f, 0f, 190f), new Vector3(-40f, 0f, 190f), new Vector3(-60f, 0f, 175f), new Vector3(-60f, 0f, 125f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject($"Point {i + 1}").transform;
                p.SetParent(path.transform);
                p.position = points[i];
            }
            DrawRoad(env, path, 8f);
            return path;
        }

        /// <summary>Lays flat asphalt tiles along a path (no colliders, purely to see the road).</summary>
        internal static void DrawRoad(Transform parent, VehiclePath path, float width)
        {
            path.Build();
            var asphalt = GetMaterial("Hotel_Road", new Color(0.46f, 0.46f, 0.48f));
            var road = new GameObject("Road Surface").transform;
            road.SetParent(parent);
            const float tile = 4f;
            for (float d = 0f; d < path.Length; d += tile)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Road";
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.transform.SetParent(road);
                piece.transform.SetPositionAndRotation(path.PositionAt(d + tile / 2f) + Vector3.up * 0.03f, Quaternion.LookRotation(path.ForwardAt(d + tile / 2f)));
                piece.transform.localScale = new Vector3(width, 0.02f, tile + 0.6f);
                piece.GetComponent<Renderer>().sharedMaterial = asphalt;
            }
        }
    }
}
