using SniperGame.NPC;
using SniperGame.Player;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the level-building placeholder prefabs: a building block (stands on the ground, scale it
    /// to size), a vantage point, an exit, and a rail dummy (a training dummy gliding along a rail).
    /// Swap in Blender models later by editing the prefab (keep its root and components).
    /// These builders overwrite the prefabs, so stop running them for a prefab once it has real art.
    /// </summary>
    public static class LevelPrefabBuilder
    {
        public const string BuildingPath = "Assets/_Game/Prefabs/Level/BuildingBlock.prefab";
        public const string VantagePath = "Assets/_Game/Prefabs/Level/VantagePoint.prefab";
        public const string ExitPath = "Assets/_Game/Prefabs/Level/Exit.prefab";
        public const string RailDummyPath = "Assets/_Game/Prefabs/Range/RailDummy.prefab";

        /// <summary>A 1 m cube whose pivot is at the bottom centre, so scaling it makes a building standing on the ground.</summary>
        public static GameObject BuildBuilding()
        {
            var root = new GameObject("BuildingBlock");
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Block";
            block.transform.SetParent(root.transform, false);
            block.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            block.GetComponent<Renderer>().sharedMaterial = GetMaterial("Debug_Wall", new Color(0.86f, 0.78f, 0.64f));
            return Save(root, BuildingPath);
        }

        public static GameObject BuildVantage()
        {
            var root = new GameObject("VantagePoint");
            root.AddComponent<VantagePoint>();
            return Save(root, VantagePath);
        }

        public static GameObject BuildExit()
        {
            var root = new GameObject("Exit");
            root.AddComponent<NpcExit>();
            return Save(root, ExitPath);
        }

        /// <summary>A 10 m rail along its red axis with a training dummy riding it (the dummy prefab, nested).</summary>
        public static GameObject BuildRailDummy(GameObject dummyPrefab)
        {
            const float length = 10f;
            var root = new GameObject("RailDummy");

            // The track (Art/Town RailTrack: pivot at this root, running 10 m along +X); just for show, no collider
            ArtKit.PlaceLocal("Town", "RailTrack", root.transform).name = "Rail";

            var dummy = (GameObject)PrefabUtility.InstantiatePrefab(dummyPrefab, root.transform);
            dummy.name = "Dummy";
            dummy.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // faces back down the rail's blue axis
            var mover = dummy.AddComponent<RailMover>();
            SetFloat(mover, "length", length);
            // On the rail it rides a little trolley: the RailDummy model in place of the standing one
            dummy.transform.Find("Model").gameObject.SetActive(false);
            ArtKit.PlaceLocal("Town", "RailDummy", dummy.transform).name = "Model (on the rail)";

            return Save(root, RailDummyPath);
        }

        static GameObject Save(GameObject root, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
