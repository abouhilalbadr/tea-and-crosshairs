using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using SniperGame.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the NpcTest scene for step (d): a street about 120 m from the rooftop with a bus
    /// shelter, kiosk, bench and three exits, a baked NavMesh, four civilians on routes and the
    /// target "Instructor Kessler" (red jacket, black cap, 20 s still moment at the bus shelter).
    /// An AlertManager runs the town's mood; F2 shows the dev readout. A MissionManager runs the
    /// contract: dossier first, the journal page when Kessler drops.
    /// Menu: SniperGame > Setup > Build NPC Test Scene. Safe to run again.
    /// </summary>
    public static class NpcTestSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/NpcTest.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/NpcTest_NavMesh.asset";
        internal const float StreetZ = 120f;

        internal static readonly Vector3 Player = new Vector3(0f, 13.7f, 0f);

        [MenuItem("SniperGame/Setup/Build NPC Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            WarmSun();
            var street = BuildTown(out var exits, out var cover);
            BakeNavMesh(street, NavMeshPath);
            BuildPeople(NpcPrefabBuilder.BuildPerson(), exits, cover);

            var vantage = new GameObject("Vantage Points").transform;
            Vantage(vantage, "Rooftop", 0, Player, new Vector3(0f, 1f, StreetZ));
            Vantage(vantage, "Water tower", 1, new Vector3(-30f, 19.7f, -5f), new Vector3(10f, 1f, StreetZ));

            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: true);
            GameObject.Find("Dev Tools").AddComponent<DevAlertReadout>();
            BuildMission();

            PeopleDresser.DressAll(DressCode.Everyday);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath); // the safehouse stays first
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] NPC test scene built: {ScenePath}");
        }

        /// <summary>Entry point for command-line builds: Unity -batchmode -executeMethod SniperGame.Editor.NpcTestSceneBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine() => Build();

        /// <summary>The contract: dossier â†’ watch â†’ journal page, using the "Street Test" level data.</summary>
        static void BuildMission()
        {
            var level = LoadOrCreateLevel("Level_StreetTest", l =>
            {
                l.title = "Street Test";
                l.location = "A quiet test street";
                l.timeOfDay = "Golden hour";
                l.target = LoadOrCreateTargetProfile("Target_Kessler");
                l.briefing = "Mara: \"Kessler walks this street every few minutes. Watch him for a while, wait until he stops at the bus shelter, and take one calm shot.\"";
                l.longShotDistance = 100f; // the street is about 120 m away
            });
            EnsureChallenges(level, new Challenge { kind = ChallengeKind.Headshot }, new Challenge { kind = ChallengeKind.ZeroWitnesses });

            var go = new GameObject("Mission");
            var mission = go.AddComponent<MissionManager>();
            var recorder = go.AddComponent<JournalRecorder>();
            SetRef(mission, "level", level);
            SetRef(mission, "difficulty", LoadOrCreateDifficulty("Calm", 6f));
            SetRef(mission, "recorder", recorder);
            SetRef(mission, "dossier", Object.FindFirstObjectByType<DossierScreen>(FindObjectsInactive.Include));
            SetRef(mission, "journal", Object.FindFirstObjectByType<JournalScreen>(FindObjectsInactive.Include));
        }

        /// <summary>Ground, the walkable street (returned, for the NavMesh), buildings and props.</summary>
        internal static Transform BuildTown(out NpcExit[] exits, out Transform cover)
        {
            var grass = GetMaterial("Debug_Ground", new Color(0.56f, 0.68f, 0.44f));
            var paving = GetMaterial("Debug_Paving", new Color(0.78f, 0.74f, 0.66f));
            var roof = GetMaterial("Debug_Roof", new Color(0.72f, 0.42f, 0.29f));
            var wall = GetMaterial("Debug_Wall", new Color(0.86f, 0.78f, 0.64f));
            var pastels = new[]
            {
                GetMaterial("Debug_Pastel_Pink", new Color(0.92f, 0.76f, 0.74f)),
                GetMaterial("Debug_Pastel_Mint", new Color(0.74f, 0.86f, 0.78f)),
                GetMaterial("Debug_Pastel_Butter", new Color(0.95f, 0.88f, 0.66f)),
                GetMaterial("Debug_Pastel_Sky", new Color(0.74f, 0.82f, 0.90f))
            };

            var env = new GameObject("Environment").transform;
            Ground(env, "Grass", new Vector3(0f, 0f, 100f), new Vector2(400f, 400f), grass);
            Block(env, "Rooftop Building", new Vector3(0f, 6f, -2f), new Vector3(8f, 12f, 8f), roof);
            Block(env, "Water Tower", new Vector3(-30f, 9f, -7.5f), new Vector3(6f, 18f, 6f), roof);

            // A row of pastel houses behind the street
            for (int i = 0; i < 8; i++)
            {
                float x = -49f + i * 14f;
                float height = 7f + (i % 3) * 2.5f;
                Block(env, $"House {i + 1}", new Vector3(x, height / 2f, StreetZ + 20f), new Vector3(12f, height, 8f), pastels[i % pastels.Length]);
            }

            // The walkable street: only this part gets a NavMesh
            var street = new GameObject("Street (walkable)").transform;
            street.SetParent(env);
            Ground(street, "Paving", new Vector3(0f, 0.02f, StreetZ), new Vector2(110f, 30f), paving);
            Block(street, "Bus Shelter Roof", new Vector3(10f, 2.4f, StreetZ + 8f), new Vector3(4f, 0.15f, 1.6f), roof);
            Block(street, "Bus Shelter Back", new Vector3(10f, 1.2f, StreetZ + 8.8f), new Vector3(4f, 2.4f, 0.1f), wall);
            Block(street, "Kiosk", new Vector3(-15f, 1.2f, StreetZ + 4f), new Vector3(2.5f, 2.4f, 2f), pastels[2]);
            Block(street, "Bench", new Vector3(-5f, 0.25f, StreetZ + 3.4f), new Vector3(2f, 0.5f, 0.6f), roof);

            var exitParent = new GameObject("Exits").transform;
            exits = new[]
            {
                Exit(exitParent, "Alley (far left)", new Vector3(-52f, 0.02f, StreetZ)),
                Exit(exitParent, "Shop Door", new Vector3(30f, 0.02f, StreetZ + 14.3f)),
                Exit(exitParent, "Metro (right)", new Vector3(52f, 0.02f, StreetZ - 8f))
            };

            // Behind the kiosk, out of the rooftop's line of sight
            cover = new GameObject("Kessler Cover (behind kiosk)").transform;
            cover.position = new Vector3(-15f, 0.02f, StreetZ + 6.3f);
            return street;
        }

        internal static void BuildPeople(GameObject personPrefab, NpcExit[] exits, Transform cover)
        {
            var routes = new GameObject("Routes").transform;
            var people = new GameObject("People").transform;
            float z = StreetZ;
            Vector3 towardsPlayer = Vector3.back;

            // The target: walks the street and stands at the bus shelter for 20 s every lap
            var kesslerRoute = Route(routes, "Kessler Route",
                (new Vector3(-35f, 0f, z), 0f, false, Vector3.right),
                (new Vector3(10f, 0f, z + 7.2f), 20f, true, towardsPlayer),
                (new Vector3(35f, 0f, z - 1f), 0f, false, Vector3.right),
                (new Vector3(5f, 0f, z - 7f), 0f, false, Vector3.left));
            var kessler = Person(personPrefab, people, "Kessler (target)", kesslerRoute);
            var data = kessler.AddComponent<TargetData>();
            SetRef(data, "profile", LoadOrCreateTargetProfile("Target_Kessler"));
            SetRef(data, "cover", cover);
            SetRef(data, "escapeExit", exits[0]);

            Person(personPrefab, people, "Stroller", Route(routes, "Stroller Route",
                (new Vector3(-40f, 0f, z - 3f), 3f, false, Vector3.forward),
                (new Vector3(40f, 0f, z - 3f), 3f, false, Vector3.forward)));

            Person(personPrefab, people, "Window Shopper", Route(routes, "Window Shopper Route",
                (new Vector3(-22f, 0f, z + 13.5f), 5f, false, Vector3.forward),
                (new Vector3(2f, 0f, z + 13.5f), 4f, false, Vector3.forward),
                (new Vector3(20f, 0f, z + 13.5f), 6f, false, Vector3.forward)));

            Person(personPrefab, people, "Bench Sitter", Route(routes, "Bench Route",
                (new Vector3(-5f, 0f, z + 2.2f), 12f, false, towardsPlayer),
                (new Vector3(-28f, 0f, z - 8f), 0f, false, Vector3.left)));

            Person(personPrefab, people, "Phone Caller", Route(routes, "Phone Route",
                (new Vector3(18f, 0f, z - 8f), 8f, false, Vector3.left),
                (new Vector3(44f, 0f, z + 4f), 3f, false, towardsPlayer),
                (new Vector3(26f, 0f, z - 11f), 0f, false, Vector3.left)));
        }
    }
}
