using SniperGame.DevTools;
using SniperGame.Mission;
using SniperGame.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the NightTest scene for step 5c: the NPC test street at night, in the rain, with wet paving,
    /// street lamps, a thunderstorm, and one walker (the Stroller) limping. Seen from the same rooftop.
    /// Menu: SniperGame > Setup > Build Night Test Scene. Safe to run again.
    /// </summary>
    public static class NightTestSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/NightTest.unity";
        const string NavMeshPath = "Assets/_Game/Scenes/NightTest_NavMesh.asset";

        [MenuItem("SniperGame/Setup/Build Night Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Everything below loads or creates assets, so it must come after NewScene
            var lightning = LookBuilder.ApplyNight();
            var street = NpcTestSceneBuilder.BuildTown(out var exits, out var cover);
            street.Find("Paving").GetComponent<Renderer>().sharedMaterial = NightKitBuilder.WetGround("Paving", new Color(0.13f, 0.13f, 0.15f));
            BakeNavMesh(street, NavMeshPath);
            NpcTestSceneBuilder.BuildPeople(NpcPrefabBuilder.BuildPerson(), exits, cover);
            SetBool(GameObject.Find("Stroller").GetComponent<Gait>(), "limp", true);

            // Lamps along both sides of the street
            var lamps = new GameObject("Street Lamps").transform;
            float z = NpcTestSceneBuilder.StreetZ;
            for (float x = -40f; x <= 40f; x += 16f)
            {
                NightKitBuilder.StreetLamp(lamps, new Vector3(x, 0f, z - 13f));
                NightKitBuilder.StreetLamp(lamps, new Vector3(x + 8f, 0f, z + 11f));
            }

            Vantage(new GameObject("Vantage Points").transform, "Rooftop", 0, NpcTestSceneBuilder.Player, new Vector3(0f, 1f, z));
            new GameObject("Alert").AddComponent<AlertManager>();
            SpawnPlayer(endlessSpare: true);
            GameObject.Find("Dev Tools").AddComponent<DevAlertReadout>();
            NightKitBuilder.Rain();
            NightKitBuilder.Storm(lightning);

            PeopleDresser.DressAll(DressCode.Everyday);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SniperGame] Night test scene built: {ScenePath}");
        }
    }
}
