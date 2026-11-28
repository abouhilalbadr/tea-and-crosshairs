using SniperGame.Combat;
using SniperGame.NPC;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// Builds the placeholder Person prefab: a small rounded figure (legs, body, arms, head, and optional
    /// extras: a cap or hard hat, a backpack, a high-vis vest, glasses),
    /// each body part its own hitbox, walking on the NavMesh with a brain and senses.
    /// Civilians and the target use the same prefab; the target just gets a TargetData in the scene.
    /// To swap in a Blender model later, put it inside the prefab and remove the shape visuals,
    /// keeping (or matching) the hitbox colliders.
    /// </summary>
    public static class NpcPrefabBuilder
    {
        public const string PersonPath = "Assets/_Game/Prefabs/NPC/Person.prefab";

        public static GameObject BuildPerson()
        {
            // White cloth, tinted per person by NpcAppearance
            var cloth = GetMaterial("Debug_Cloth", Color.white);
            var skin = GetMaterial("Debug_Skin", new Color(0.93f, 0.76f, 0.62f));

            var root = new GameObject("Person");
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = 1.4f;
            agent.angularSpeed = 360f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.2f;

            root.AddComponent<NpcMotor>();
            root.AddComponent<Health>();
            root.AddComponent<DropOnDeath>();
            root.AddComponent<Taggable>();
            var appearance = root.AddComponent<NpcAppearance>();
            root.AddComponent<NpcBrain>();
            root.AddComponent<NpcPerception>();
            root.AddComponent<Gait>(); // legs and arms swing as they walk

            var leftLeg = Part(root.transform, "Left Leg", PrimitiveType.Capsule, new Vector3(-0.11f, 0.43f, 0f), new Vector3(0.18f, 0.43f, 0.18f), cloth, HitboxRegion.Limb);
            var rightLeg = Part(root.transform, "Right Leg", PrimitiveType.Capsule, new Vector3(0.11f, 0.43f, 0f), new Vector3(0.18f, 0.43f, 0.18f), cloth, HitboxRegion.Limb);
            var body = Part(root.transform, "Body", PrimitiveType.Capsule, new Vector3(0f, 1.15f, 0f), new Vector3(0.48f, 0.34f, 0.3f), cloth, HitboxRegion.Torso);
            var leftArm = Part(root.transform, "Left Arm", PrimitiveType.Capsule, new Vector3(-0.32f, 1.1f, 0f), new Vector3(0.13f, 0.32f, 0.13f), cloth, HitboxRegion.Limb);
            var rightArm = Part(root.transform, "Right Arm", PrimitiveType.Capsule, new Vector3(0.32f, 1.1f, 0f), new Vector3(0.13f, 0.32f, 0.13f), cloth, HitboxRegion.Limb);
            Part(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0f), Vector3.one * 0.26f, skin, HitboxRegion.Head);

            // A flat cap with a little peak; no collider, so head shots still hit the head
            var hat = new GameObject("Cap");
            hat.transform.SetParent(root.transform, false);
            var crown = Visual(hat.transform, "Crown", PrimitiveType.Cylinder, new Vector3(0f, 1.74f, 0f), new Vector3(0.27f, 0.05f, 0.27f), cloth);
            var peak = Visual(hat.transform, "Peak", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0.16f), new Vector3(0.2f, 0.02f, 0.12f), cloth);
            hat.SetActive(false);

            // Extras the dossiers can mention; none have colliders, so they never change what a bullet hits
            var hardHat = new GameObject("Hard Hat");
            hardHat.transform.SetParent(root.transform, false);
            var dome = Visual(hardHat.transform, "Dome", PrimitiveType.Sphere, new Vector3(0f, 1.73f, 0f), new Vector3(0.3f, 0.2f, 0.3f), cloth);
            var brim = Visual(hardHat.transform, "Brim", PrimitiveType.Cylinder, new Vector3(0f, 1.7f, 0.02f), new Vector3(0.36f, 0.012f, 0.38f), cloth);
            hardHat.SetActive(false);

            var backpack = new GameObject("Backpack");
            backpack.transform.SetParent(root.transform, false);
            var pack = Visual(backpack.transform, "Pack", PrimitiveType.Cube, new Vector3(0f, 1.18f, -0.22f), new Vector3(0.34f, 0.42f, 0.16f), cloth);
            backpack.SetActive(false);

            var vest = new GameObject("High-vis Vest");
            vest.transform.SetParent(root.transform, false);
            var vestBody = Visual(vest.transform, "Vest", PrimitiveType.Capsule, new Vector3(0f, 1.16f, 0f), new Vector3(0.5f, 0.3f, 0.32f), cloth);
            vest.SetActive(false);

            var glasses = new GameObject("Glasses");
            glasses.transform.SetParent(root.transform, false);
            Visual(glasses.transform, "Frames", PrimitiveType.Cube, new Vector3(0f, 1.65f, 0.12f), new Vector3(0.2f, 0.05f, 0.03f),
                GetMaterial("Debug_Glasses", new Color(0.12f, 0.12f, 0.14f)));
            glasses.SetActive(false);

            var tie = new GameObject("Tie");
            tie.transform.SetParent(root.transform, false);
            var tieBody = Visual(tie.transform, "Tie", PrimitiveType.Cube, new Vector3(0f, 1.28f, 0.16f), new Vector3(0.07f, 0.3f, 0.03f), cloth);
            tie.SetActive(false);

            // An open umbrella held up in the right hand; no collider, and high enough that a shot from a
            // rooftop still passes under it to the body
            var umbrella = new GameObject("Umbrella");
            umbrella.transform.SetParent(root.transform, false);
            Visual(umbrella.transform, "Handle", PrimitiveType.Cylinder, new Vector3(0.22f, 1.55f, 0.12f), new Vector3(0.03f, 0.5f, 0.03f),
                GetMaterial("Debug_UmbrellaHandle", new Color(0.30f, 0.22f, 0.16f)));
            var canopy = Visual(umbrella.transform, "Canopy", PrimitiveType.Sphere, new Vector3(0.12f, 2.08f, 0.06f), new Vector3(1.05f, 0.28f, 1.05f), cloth);
            umbrella.SetActive(false);

            SetRefArray(appearance, "jacket", new Object[] { R(body), R(leftArm), R(rightArm) });
            SetRefArray(appearance, "trousers", new Object[] { R(leftLeg), R(rightLeg) });
            SetRef(appearance, "hat", hat);
            SetRefArray(appearance, "hatRenderers", new Object[] { R(crown), R(peak) });
            SetRef(appearance, "hardHat", hardHat);
            SetRefArray(appearance, "hardHatRenderers", new Object[] { R(dome), R(brim) });
            SetRef(appearance, "backpack", backpack);
            SetRefArray(appearance, "backpackRenderers", new Object[] { R(pack) });
            SetRef(appearance, "vest", vest);
            SetRefArray(appearance, "vestRenderers", new Object[] { R(vestBody) });
            SetRef(appearance, "glasses", glasses);
            SetRef(appearance, "tie", tie);
            SetRefArray(appearance, "tieRenderers", new Object[] { R(tieBody) });
            SetRef(appearance, "umbrella", umbrella);
            SetRefArray(appearance, "umbrellaRenderers", new Object[] { R(canopy) });

            EnsureFolder("Assets/_Game/Prefabs/NPC");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PersonPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Renderer R(GameObject go) => go.GetComponent<Renderer>();

        static GameObject Part(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material mat, HitboxRegion region)
        {
            var part = GameObject.CreatePrimitive(shape); // keeps its collider: that's the hitbox
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = mat;
            SetInt(part.AddComponent<Hitbox>(), "region", (int)region);
            return part;
        }

        static GameObject Visual(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
