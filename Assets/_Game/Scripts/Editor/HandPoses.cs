using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// The right-arm poses for things held in the hand: a champagne glass at the chest, a cigarette by the
    /// shoulder between two fingers, an umbrella handle in the fist. Each was found by <see cref="Search"/>:
    /// it poses a Quaternius man's arm muscles, measures where the hand ends up and which way the knuckles and
    /// palm face, and keeps the muscles that come closest to the aim (your reference: a glass held upright by
    /// the stem in front of the chest, thumb on top). The results are written as clips: the umbrella's into the
    /// controller's HoldUp clip, the glass and cigarette ones into Resources/People, where CharacterModel finds
    /// them. The fingers are set by hand (a fist round a handle, two fingers out for a cigarette).
    /// </summary>
    public static class HandPoses
    {
        static readonly string[] ArmMuscles =
        {
            "Right Arm Down-Up", "Right Arm Front-Back", "Right Arm Twist In-Out", "Right Forearm Stretch",
            "Right Forearm Twist In-Out", "Right Hand Down-Up", "Right Hand In-Out"
        };

        /// <summary>
        /// What a pose aims for, in the person's own axes (x right, y up, z forward; metres from the feet):
        /// where the hand is, which way the knuckle line runs (little finger to index), which way the palm faces,
        /// and (when not zero) which way the fingers point.
        /// </summary>
        public struct Aim
        {
            public string name;
            public Vector3 hand, knuckles, palm, fingers;
            public (string muscle, float value)[] fingerCurl;
        }

        static readonly (string, float)[] Fist =
        {
            ("RightHand.Thumb.1 Stretched", -0.3f), ("RightHand.Thumb.2 Stretched", -0.4f), ("RightHand.Thumb.3 Stretched", -0.4f),
            ("RightHand.Index.1 Stretched", -0.8f), ("RightHand.Index.2 Stretched", -0.8f), ("RightHand.Index.3 Stretched", -0.6f),
            ("RightHand.Middle.1 Stretched", -0.8f), ("RightHand.Middle.2 Stretched", -0.8f), ("RightHand.Middle.3 Stretched", -0.6f),
            ("RightHand.Ring.1 Stretched", -0.8f), ("RightHand.Ring.2 Stretched", -0.8f), ("RightHand.Ring.3 Stretched", -0.6f),
            ("RightHand.Little.1 Stretched", -0.8f), ("RightHand.Little.2 Stretched", -0.8f), ("RightHand.Little.3 Stretched", -0.6f)
        };

        static readonly (string, float)[] Stem = // fingers round a thin stem, a little looser than a fist
        {
            ("RightHand.Thumb.1 Stretched", -0.2f), ("RightHand.Thumb.2 Stretched", -0.3f), ("RightHand.Thumb.3 Stretched", -0.3f),
            ("RightHand.Index.1 Stretched", -0.6f), ("RightHand.Index.2 Stretched", -0.65f), ("RightHand.Index.3 Stretched", -0.5f),
            ("RightHand.Middle.1 Stretched", -0.65f), ("RightHand.Middle.2 Stretched", -0.7f), ("RightHand.Middle.3 Stretched", -0.5f),
            ("RightHand.Ring.1 Stretched", -0.7f), ("RightHand.Ring.2 Stretched", -0.75f), ("RightHand.Ring.3 Stretched", -0.55f),
            ("RightHand.Little.1 Stretched", -0.75f), ("RightHand.Little.2 Stretched", -0.8f), ("RightHand.Little.3 Stretched", -0.6f)
        };

        static readonly (string, float)[] TwoFingers = // index and middle out (the cigarette between them), the rest curled
        {
            ("RightHand.Thumb.1 Stretched", -0.2f), ("RightHand.Thumb.2 Stretched", -0.2f), ("RightHand.Thumb.3 Stretched", -0.2f),
            ("RightHand.Index.1 Stretched", 0.2f), ("RightHand.Index.2 Stretched", 0.3f), ("RightHand.Index.3 Stretched", 0.3f),
            ("RightHand.Middle.1 Stretched", 0.2f), ("RightHand.Middle.2 Stretched", 0.3f), ("RightHand.Middle.3 Stretched", 0.3f),
            ("RightHand.Ring.1 Stretched", -0.8f), ("RightHand.Ring.2 Stretched", -0.8f), ("RightHand.Ring.3 Stretched", -0.6f),
            ("RightHand.Little.1 Stretched", -0.8f), ("RightHand.Little.2 Stretched", -0.8f), ("RightHand.Little.3 Stretched", -0.6f)
        };

        // Heights are as this search measures them; in the game the same pose stands 0.11 m higher (the cast is
        // scaled to 0.93, shoulders at 1.32 m). So: the glass about 20 cm below the shoulder, in front; the
        // cigarette by the shoulder, palm towards the face so it points out to the side; the umbrella at the chest.
        public static readonly Aim Glass = new Aim
        {
            name = "HoldGlass", hand = new Vector3(0.12f, 1.01f, 0.27f), knuckles = Vector3.up, palm = Vector3.left, fingerCurl = Stem
        };
        public static readonly Aim Umbrella = new Aim
        {
            name = "HoldUp", hand = new Vector3(0.16f, 1.05f, 0.22f), knuckles = Vector3.up, palm = Vector3.left, fingerCurl = Fist
        };
        // The arm hanging, held a little out from the side so the case clears the leg (and a skirt), the fist closed
        // over the handle
        public static readonly Aim Case = new Aim
        {
            name = "CarryCase", hand = new Vector3(0.27f, 0.72f, 0.02f), fingers = Vector3.down, palm = Vector3.left, fingerCurl = Fist
        };
        public static readonly Aim Cane = new Aim // resting on the crook beside the hip, palm down, fingers forward
        {
            name = "LeanCane", hand = new Vector3(0.24f, 0.8f, 0.12f), fingers = Vector3.forward, palm = Vector3.down, fingerCurl = Stem
        };
        public static readonly Aim Cigarette = new Aim
        {
            name = "HoldCigarette", hand = new Vector3(0.23f, 1.2f, 0.1f), fingers = Vector3.up, palm = Vector3.left, fingerCurl = TwoFingers
        };

        // Glancing at the time: the forearm across the front of the chest, the back of the wrist turned up to the
        // face (an empty hand does this now and then while its owner stands about)
        public static readonly Aim CheckTime = new Aim
        {
            name = "CheckTime", hand = new Vector3(0.02f, 1.06f, 0.24f), fingers = Vector3.left, palm = Vector3.down, fingerCurl = Stem
        };

        const string ModelPath = "Assets/_Game/Models/People_Quaternius/QuaterniusMen.fbx";
        const string ResourcesFolder = "Assets/_Game/Resources/People/";
        const string AnimFolder = "Assets/_Game/Animations/People/";

        /// <summary>The three poses: searched, written as clips, and reported (distance and angles off the aim).</summary>
        [MenuItem("SniperGame/Setup/Find Hand Poses (glass, cigarette, umbrella)")]
        public static string FindAll()
        {
            var report = new StringBuilder();
            foreach (var aim in new[] { Glass, Umbrella, Cigarette, Case, Cane, CheckTime })
            {
                var (muscles, line) = Search(aim);
                report.AppendLine(line);
                string path = aim.name == "HoldUp" ? AnimFolder + "HoldUp.anim" : ResourcesFolder + aim.name + ".anim";
                Write(path, aim.name, ArmMuscles.Select((m, i) => (m, muscles[i])).Concat(aim.fingerCurl));
            }
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        /// <summary>Finds the arm muscles (−1…1) that bring the hand closest to the aim; a few starts, then shrinking steps.</summary>
        public static (float[] muscles, string report) Search(Aim aim)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            try
            {
                model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = model.GetComponent<Animator>();
                var handler = new HumanPoseHandler(animator.avatar, model.transform);
                var pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                for (int i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f; // standing straight, arms relaxed
                int[] index = ArmMuscles.Select(m => System.Array.IndexOf(HumanTrait.MuscleName, m)).ToArray();
                // A clip names a finger "RightHand.Thumb.1 Stretched", the muscle list "Right Thumb 1 Stretched"
                foreach (var (m, v) in aim.fingerCurl)
                    pose.muscles[System.Array.IndexOf(HumanTrait.MuscleName, m.Replace("RightHand.", "Right ").Replace('.', ' '))] = v;
                Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);

                float Cost(float[] x, out string detail)
                {
                    for (int i = 0; i < x.Length; i++) pose.muscles[index[i]] = x[i];
                    handler.SetHumanPose(ref pose);
                    // The feet stay on the floor at the origin: measure from the model's own feet
                    float floor = Mathf.Min(Bone(HumanBodyBones.LeftFoot).position.y, Bone(HumanBodyBones.RightFoot).position.y) - 0.08f;
                    Vector3 hips = Bone(HumanBodyBones.Hips).position;
                    Vector3 hand = Bone(HumanBodyBones.RightHand).position - new Vector3(hips.x, floor, hips.z);
                    Vector3 fingers = (Bone(HumanBodyBones.RightMiddleProximal).position - Bone(HumanBodyBones.RightHand).position).normalized;
                    Vector3 knuckles = (Bone(HumanBodyBones.RightIndexProximal).position - Bone(HumanBodyBones.RightLittleProximal).position).normalized;
                    Vector3 palm = Vector3.Cross(fingers, knuckles).normalized;
                    float cost = (hand - aim.hand).magnitude * 6f + (1f - Vector3.Dot(palm, aim.palm));
                    if (aim.knuckles != Vector3.zero) cost += 1f - Vector3.Dot(knuckles, aim.knuckles);
                    if (aim.fingers != Vector3.zero) cost += 1f - Vector3.Dot(fingers, aim.fingers);
                    detail = $"hand {hand.x:0.00},{hand.y:0.00},{hand.z:0.00} (aim {aim.hand.x:0.00},{aim.hand.y:0.00},{aim.hand.z:0.00}), " +
                             $"palm off {Vector3.Angle(palm, aim.palm):0}°, knuckles off {(aim.knuckles != Vector3.zero ? Vector3.Angle(knuckles, aim.knuckles) : 0):0}°, " +
                             $"fingers off {(aim.fingers != Vector3.zero ? Vector3.Angle(fingers, aim.fingers) : 0):0}°";
                    return cost;
                }

                var random = new System.Random(11);
                float[] best = null;
                float bestCost = float.MaxValue;
                for (int start = 0; start < 24; start++)
                {
                    var x = Enumerable.Range(0, ArmMuscles.Length).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();
                    float c = Cost(x, out _);
                    for (float step = 0.25f; step > 0.004f; step *= 0.5f)
                        for (bool improved = true; improved;)
                        {
                            improved = false;
                            for (int i = 0; i < x.Length; i++)
                                foreach (float d in new[] { step, -step })
                                {
                                    float was = x[i];
                                    x[i] = Mathf.Clamp(was + d, -1f, 1f);
                                    float nc = Cost(x, out _);
                                    if (nc < c - 1e-5f) { c = nc; improved = true; }
                                    else x[i] = was;
                                }
                        }
                    if (c < bestCost) { bestCost = c; best = (float[])x.Clone(); }
                }
                Cost(best, out string detail);
                return (best, $"{aim.name}: cost {bestCost:0.000}; {detail}; muscles " + string.Join(", ", ArmMuscles.Select((m, i) => $"{m} {best[i]:0.00}")));
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        /// <summary>A one-frame looping clip holding these muscles (the asset keeps its id when rewritten).</summary>
        static void Write(string path, string name, IEnumerable<(string muscle, float value)> muscles)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name, frameRate = 30 };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            foreach (var (m, v) in muscles)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), m), AnimationCurve.Constant(0f, 1f, v));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }
    }
}
