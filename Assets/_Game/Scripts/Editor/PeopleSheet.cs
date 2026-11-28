using System.Collections.Generic;
using System.IO;
using System.Text;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// A contact sheet of everyone in the running level: one close picture each (front, or back), side by side in
    /// one PNG, to look for clothes that came out wrong. Call it in Play Mode (the people are dressed when the
    /// level starts). Returns who is in which tile, row by row.
    /// </summary>
    public static class PeopleSheet
    {
        /// <summary>"" while a strip is being taken, then where it was saved (or what went wrong).</summary>
        public static string StripResult = "";

        /// <summary>
        /// A film strip of one person: a picture every <paramref name="interval"/> game seconds, side by side, with
        /// the camera keeping its place beside them (or above, <paramref name="fromAbove"/>). For looking at how
        /// someone walks, turns or runs, frame by frame. Play Mode; read <see cref="StripResult"/> when it's done.
        /// </summary>
        public static void Strip(string pngPath, string personName, int frames = 8, float interval = 0.12f, int tile = 256, bool fromAbove = false)
        {
            StripResult = "";
            NpcBrain person = null;
            foreach (var p in NpcBrain.All) if (p.name == personName) person = p;
            if (person == null) { StripResult = "Nobody called " + personName; return; }

            var sheet = new Texture2D(frames * tile, tile, TextureFormat.RGB24, false);
            var target = new RenderTexture(tile, tile, 24);
            var rig = new GameObject("People Strip Camera");
            var camera = rig.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 32f;
            camera.targetTexture = target;
            int taken = 0;
            float next = Time.time;
            Vector3 side = person.transform.right; // kept, so a turn shows as a turn
            UnityEditor.EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                bool gone = person == null || !Application.isPlaying;
                if (!gone && Time.time < next) return;
                if (!gone)
                {
                    next = Time.time + interval;
                    Vector3 at = person.transform.position;
                    rig.transform.position = fromAbove ? at + Vector3.up * 7f : at + side * 4.2f + Vector3.up * 1.1f;
                    if (fromAbove) rig.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                    else rig.transform.LookAt(at + Vector3.up * 0.9f);
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, tile, tile), taken * tile, 0);
                    RenderTexture.active = null;
                    taken++;
                }
                if (!gone && taken < frames) return;
                UnityEditor.EditorApplication.update -= tick;
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(pngPath));
                File.WriteAllBytes(pngPath, sheet.EncodeToPNG());
                camera.targetTexture = null;
                Object.DestroyImmediate(rig);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
                StripResult = $"{taken} frames: {pngPath}";
            };
            UnityEditor.EditorApplication.update += tick;
        }

        public static string Make(string pngPath, bool fromBehind = false, int tile = 256, int columns = 8, bool faces = false)
        {
            var people = new List<NpcBrain>();
            foreach (var person in NpcBrain.All)
                if (person.IsActiveInTown) people.Add(person);
            people.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (people.Count == 0) return "Nobody here (is the level playing?)";

            int rows = Mathf.CeilToInt(people.Count / (float)columns);
            var sheet = new Texture2D(columns * tile, rows * tile, TextureFormat.RGB24, false);
            var target = new RenderTexture(tile, tile, 24);
            var rig = new GameObject("People Sheet Camera");
            var camera = rig.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.1f;
            camera.targetTexture = target;
            var names = new StringBuilder();
            try
            {
                for (int i = 0; i < people.Count; i++)
                {
                    var body = people[i].transform;
                    Vector3 from = body.forward * (fromBehind ? -3.6f : 3.6f) + body.right * 0.5f;
                    rig.transform.position = body.position + from + Vector3.up * 1.1f;
                    rig.transform.LookAt(body.position + Vector3.up * 0.9f);
                    var view = people[i].GetComponent<CharacterModel>();
                    var head = faces && view != null && view.Model != null ? view.Model.GetBoneTransform(HumanBodyBones.Head) : null;
                    if (head != null) // a portrait: the face fills the tile, a little from one side
                    {
                        Vector3 face = head.position + Vector3.up * 0.09f;
                        rig.transform.position = face + body.forward * 0.95f + body.right * 0.3f;
                        rig.transform.LookAt(face);
                    }
                    camera.Render();
                    RenderTexture.active = target;
                    int column = i % columns, row = i / columns;
                    sheet.ReadPixels(new Rect(0, 0, tile, tile), column * tile, (rows - 1 - row) * tile);
                    names.Append(i % columns == 0 ? (i == 0 ? "" : "\n") : " | ").Append(people[i].name);
                }
                RenderTexture.active = null;
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(pngPath));
                File.WriteAllBytes(pngPath, sheet.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(rig);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
            }
            return names.ToString();
        }
    }
}
