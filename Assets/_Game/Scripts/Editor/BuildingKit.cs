using System.Collections.Generic;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Dresses a greybox building block in the Town kit (Art/Town, 3 m pieces): window, plain, door and shop-front
    /// walls on all four sides, a corner column on each corner, and a flat roof with a low parapet. One piece per
    /// storey per 3 m, stretched a little to fit the block exactly. The facade takes the block's colour, and the
    /// whole building is merged into one mesh (saved under Assets/_Game/Generated/Buildings), so a town stays fast.
    /// The block keeps its collider as the invisible blocker; the kit has none.
    /// </summary>
    public static class BuildingKit
    {
        const float Piece = 3f;
        const string GeneratedFolder = "Assets/_Game/Generated/Buildings/";

        /// <summary>A gap in the walls for a model that takes their place (a bakery front, a gate, a rooftop ledge).</summary>
        public struct Opening
        {
            public Vector3 point;   // on the face, in world space (for the roof: on the roof edge)
            public float width;     // along the face
            public float minY, maxY; // which storeys (by their base height); the roof parapet sits at the block's top

            public Opening(Vector3 point, float width, float minY = 0f, float maxY = 1000f)
            {
                this.point = point;
                this.width = width;
                this.minY = minY;
                this.maxY = maxY;
            }
        }

        /// <summary>
        /// Wraps <paramref name="block"/> (a BuildingBlock: pivot at its foot centre, scaled to size) in the kit.
        /// <paramref name="street"/> (optional) is a point on the street: the side facing it gets doors and shop
        /// fronts on the ground floor. Returns the merged building.
        /// </summary>
        public static GameObject Wrap(GameObject block, Vector3? street = null, Opening[] openings = null, bool parapet = true)
        {
            Vector3 size = block.transform.localScale;
            Vector3 foot = block.transform.position;
            Color facade = ArtKit.ColourOf(block);
            var random = new System.Random(Hash(block.name + foot));

            var temp = new GameObject(block.name + " (kit)");
            temp.transform.position = foot;
            int storeys = Mathf.Max(1, Mathf.RoundToInt(size.y / Piece));
            float storeyHeight = size.y / storeys;

            // The four faces: outward normal, centre of the face at ground level, length along the face
            var faces = new (Vector3 normal, Vector3 centre, float length)[]
            {
                (Vector3.forward, foot + Vector3.forward * size.z / 2f, size.x),
                (Vector3.back, foot + Vector3.back * size.z / 2f, size.x),
                (Vector3.right, foot + Vector3.right * size.x / 2f, size.z),
                (Vector3.left, foot + Vector3.left * size.x / 2f, size.z)
            };
            Vector3 front = Vector3.zero;
            if (street.HasValue)
            {
                Vector3 toStreet = street.Value - foot;
                toStreet.y = 0f;
                float best = -2f;
                foreach (var f in faces)
                    if (Vector3.Dot(f.normal, toStreet.normalized) > best) { best = Vector3.Dot(f.normal, toStreet.normalized); front = f.normal; }
            }

            foreach (var face in faces)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(face.length / Piece));
                float pieceLength = face.length / count;
                var along = Vector3.Cross(Vector3.up, face.normal); // to the face's right, looking at it from outside
                var turn = Quaternion.LookRotation(face.normal);
                bool isFront = face.normal == front;
                for (int storey = 0; storey < storeys; storey++)
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 at = face.centre + along * (-face.length / 2f + (i + 0.5f) * pieceLength) + Vector3.up * storey * storeyHeight;
                        if (Blocked(openings, at, pieceLength)) continue;
                        string piece = storey > 0 ? (random.Next(4) == 0 ? "Wall" : "WindowWall")
                            : isFront ? (i % 3 == 1 ? "DoorWall" : random.Next(2) == 0 ? "ShopFront" : "WindowWall")
                            : (random.Next(3) == 0 ? "Wall" : "WindowWall");
                        Add(temp.transform, piece, at, turn, new Vector3(pieceLength / Piece, storeyHeight / Piece, 1f));
                    }
                if (!parapet) continue;
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = face.centre + along * (-face.length / 2f + (i + 0.5f) * pieceLength) + Vector3.up * size.y;
                    if (Blocked(openings, at, pieceLength)) continue;
                    // A flat roof piece reaches 3 m in from the parapet; squash it on narrow blocks
                    float depth = Mathf.Min(1f, (Vector3.Dot(face.normal, Vector3.forward) != 0f ? size.z : size.x) / (2f * Piece));
                    Add(temp.transform, "FlatRoof", at, turn, new Vector3(pieceLength / Piece, 1f, depth));
                }
            }

            // Corner columns, one per storey, and the roof between the parapets
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    for (int storey = 0; storey < storeys; storey++)
                        Add(temp.transform, "Corner", foot + new Vector3(sx * size.x / 2f, storey * storeyHeight, sz * size.z / 2f), Quaternion.identity,
                            new Vector3(1f, storeyHeight / Piece, 1f));
            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "Roof Fill";
            Object.DestroyImmediate(fill.GetComponent<Collider>());
            fill.transform.SetParent(temp.transform, false);
            fill.transform.position = foot + Vector3.up * (size.y + 0.04f);
            fill.transform.localScale = new Vector3(size.x - 0.4f, 0.08f, size.z - 0.4f);
            fill.GetComponent<Renderer>().sharedMaterial = RoofMaterial();

            ArtKit.Recolour(temp, "Facade", facade, "Kit");
            string key = $"{Sanitize(block.name)}_{foot.x:0}_{foot.z:0}_{size.x:0}x{size.y:0}x{size.z:0}";
            var merged = ArtKit.Merge(temp, GeneratedFolder + key + ".asset", block.name + " (kit)");
            merged.transform.SetParent(block.transform, true);
            Object.DestroyImmediate(temp);
            ArtKit.HideKeepCollider(block.transform.GetChild(0).gameObject); // the block itself: still blocks, no longer drawn
            return merged;
        }

        static void Add(Transform parent, string piece, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var go = ArtKit.Place("Town", piece, parent, position);
            go.transform.rotation = rotation;
            go.transform.localScale = scale;
        }

        /// <summary>The flat roof's own material (from the kit's FlatRoof), for the fill between the parapets.</summary>
        static Material RoofMaterial()
        {
            foreach (var r in ArtKit.Model("Town", "FlatRoof").GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name == "Roof") return m;
            return null;
        }

        static bool Blocked(Opening[] openings, Vector3 at, float pieceLength)
        {
            if (openings == null) return false;
            foreach (var o in openings)
            {
                Vector3 d = at - o.point;
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat < o.width / 2f + pieceLength / 2f - 0.3f && at.y >= o.minY - 0.01f && at.y <= o.maxY + 0.01f) return true;
            }
            return false;
        }

        static int Hash(string s)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char c in s) h = (h ^ c) * 16777619;
                return h;
            }
        }

        static string Sanitize(string s)
        {
            var chars = new List<char>();
            foreach (char c in s) chars.Add(char.IsLetterOrDigit(c) ? c : '_');
            return new string(chars.ToArray());
        }
    }
}
