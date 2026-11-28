using System.Linq;
using SniperGame.Mission;
using UnityEditor;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;

namespace SniperGame.Editor
{
    /// <summary>
    /// The little scenes hidden along the old street (Level 1 and the daily contract share them):
    /// a cat on the bus shelter, washing across an alley, a rooftop garden, a runaway balloon,
    /// pigeons on the bench and a chalk sun, each a Town model from Art/Town (no colliders, so bullets
    /// pass). Also keeps the CuriosityCatalog (the journal's words)
    /// in Assets/_Game/Resources: missing entries are added, your edits to existing ones are kept.
    /// </summary>
    public static class CuriosityBuilder
    {
        const string CatalogPath = "Assets/_Game/Resources/CuriosityCatalog.asset";
        const string Place = "The old street";

        static readonly CuriosityCatalog.Entry[] Defaults =
        {
            new CuriosityCatalog.Entry { id = "cat-shelter", place = Place, title = "A cat asleep on the bus shelter",
                note = "Curled up on the warm roof of the bus shelter, one ear twitching whenever someone walked past. It never once looked up." },
            new CuriosityCatalog.Entry { id = "washing-line", place = Place, title = "Washing between the houses",
                note = "Someone's laundry strung across the street between two windows: a pink shirt, a blue towel, a yellow sock. It swayed gently the whole time." },
            new CuriosityCatalog.Entry { id = "rooftop-garden", place = Place, title = "A garden on a roof",
                note = "Tomato plants, a sunflower and one small chair, high above the street. Somebody's quiet place." },
            new CuriosityCatalog.Entry { id = "balloon-kiosk", place = Place, title = "A runaway balloon",
                note = "A red balloon caught on the kiosk roof, bobbing in the breeze. Someone small is probably still looking for it." },
            new CuriosityCatalog.Entry { id = "pigeons-bench", place = Place, title = "Pigeons on the bench",
                note = "Three pigeons sharing the bench by the street, waiting very patiently for crumbs." },
            new CuriosityCatalog.Entry { id = "chalk-sun", place = Place, title = "A chalk sun",
                note = "A big yellow sun drawn in chalk on the paving. The next rain will wash it away, so it's good someone saw it." }
        };

        /// <summary>The catalog asset, created or topped up with any missing entries.</summary>
        public static CuriosityCatalog EnsureCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CuriosityCatalog>(CatalogPath);
            if (catalog == null)
            {
                EnsureFolder("Assets/_Game/Resources");
                catalog = ScriptableObject.CreateInstance<CuriosityCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            var missing = Defaults.Where(d => catalog.Find(d.id) == null).ToArray();
            if (missing.Length > 0)
            {
                catalog.entries = catalog.entries.Concat(missing).ToArray();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            return catalog;
        }

        /// <summary>Places the old street's six curiosities (call after the town is built).</summary>
        public static void BuildOldStreet()
        {
            EnsureCatalog();
            var root = new GameObject("Curiosities").transform;
            Cat(root);
            Washing(root);
            Garden(root);
            Balloon(root);
            Pigeons(root);
            ChalkSun(root);
        }

        // ---------- The scenes ----------

        // Each scene is a Town model whose pivot is the curiosity's centre (Art/Town/README.md), so it drops in at local 0

        static void Cat(Transform root)
        {
            // On the bus shelter roof (the roof's top is at 2.475 m); curled up asleep, its head towards the rooftop
            var c = Curiosity(root, "cat-shelter", new Vector3(6.2f, 2.62f, 258f), 1.2f);
            ArtKit.PlaceLocal("Town", "Cat", c);
        }

        static void Washing(Transform root)
        {
            // Strung across the street between upstairs windows, so the clothes face the rooftop
            var c = Curiosity(root, "washing-line", new Vector3(-4.5f, 7.2f, 140f), 3f);
            ArtKit.PlaceLocal("Town", "WashingLine", c);
        }

        static void Garden(Transform root)
        {
            // On the roof of the first house on the right (11 m tall, centred at z 102)
            var c = Curiosity(root, "rooftop-garden", new Vector3(13f, 11.6f, 102f), 2.5f);
            ArtKit.PlaceLocal("Town", "RooftopGarden", c);
        }

        static void Balloon(Transform root)
        {
            // Caught on the kiosk: its roof is at 2.86 m, and the string reaches 1.7 m down from the balloon
            var c = Curiosity(root, "balloon-kiosk", new Vector3(-5f, 4.56f, 270f), 1.2f);
            ArtKit.PlaceLocal("Town", "Balloon", c);
        }

        static void Pigeons(Transform root)
        {
            // On the bench by the street (its seat is 0.5 m high)
            var c = Curiosity(root, "pigeons-bench", new Vector3(-7f, 0.65f, 200f), 1.4f);
            ArtKit.PlaceLocal("Town", "Pigeons", c);
        }

        static void ChalkSun(Transform root)
        {
            // Drawn on the paving, easiest to see from above; big, because from the rooftop the street is seen at a low angle
            var c = Curiosity(root, "chalk-sun", new Vector3(1.5f, 0.03f, 165f), 3f);
            ArtKit.PlaceLocal("Town", "ChalkSun", c);
        }

        // ---------- Helpers ----------

        static Transform Curiosity(Transform root, string id, Vector3 centre, float radius)
        {
            var go = new GameObject($"Curiosity - {id}");
            go.transform.SetParent(root);
            go.transform.position = centre;
            var curiosity = go.AddComponent<SniperGame.Mission.Curiosity>();
            SetString(curiosity, "id", id);
            SetFloat(curiosity, "radius", radius);
            return go.transform;
        }
    }
}
