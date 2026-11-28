using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SniperGame.Editor
{
    /// <summary>
    /// Draws the placeholder UI shapes (circle, rounded card, scope and binocular masks) as PNG
    /// files in Assets/_Game/UI/Placeholder, once. To restyle the UI, paint over those PNGs
    /// (keep the size and the transparent holes); the builders won't overwrite an existing file.
    /// </summary>
    public static class PlaceholderSprites
    {
        const string Folder = "Assets/_Game/UI/Placeholder";

        static readonly Color MaskColor = new Color(0.06f, 0.045f, 0.035f); // warm near-black

        // The menu shapes are drawn at 4× detail (256 px) but import at 400 pixels per unit, so they keep
        // the same size on screen as the old 64 px ones while their edges stay smooth on big screens.
        const int Detail = 4;

        public static Sprite Circle() =>
            Ensure("Circle", 64 * Detail, 64 * Detail, Vector4.zero,
                (x, y) => White(1f - CircleDistance(x, y, 32f * Detail, 32f * Detail, 32f * Detail - 1f)), 100f * Detail);

        /// <summary>A white rounded square; 9-sliced, so it stretches to any card size.</summary>
        public static Sprite RoundedCard() =>
            Ensure("RoundedCard", 64 * Detail, 64 * Detail, Vector4.one * 24f * Detail,
                (x, y) => White(0.5f - RoundedBoxDistance(x, y, 64f * Detail, 20f * Detail)), 100f * Detail);

        /// <summary>Square lens mask: clear circle, soft dark vignette towards the rim, dark outside.</summary>
        public static Sprite ScopeMask() =>
            Ensure("ScopeMask", 1024, 1024, Vector4.zero, (x, y) =>
                LensMask(x, y, 1024f, new[] { new Vector2(0.5f, 0.5f) }, 0.48f));

        /// <summary>Two overlapping lens circles, twice as wide as tall.</summary>
        public static Sprite BinocularMask() =>
            Ensure("BinocularMask", 1024, 512, Vector4.zero, (x, y) =>
                LensMask(x, y, 512f, new[] { new Vector2(0.72f, 0.5f), new Vector2(1.28f, 0.5f) }, 0.46f));

        static Color White(float alpha) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));

        static float CircleDistance(int x, int y, float cx, float cy, float radius) =>
            Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - radius + 0.5f;

        /// <summary>Signed distance (pixels) to a rounded square: negative inside.</summary>
        static float RoundedBoxDistance(int x, int y, float size, float radius)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - new Vector2(size, size) * 0.5f;
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - Vector2.one * (size * 0.5f - radius - 1f);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        /// <summary>Lens mask pixel. Positions are measured in "heights" so circles stay round.</summary>
        static Color LensMask(int x, int y, float height, Vector2[] centres, float radius)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / height;
            float d = float.MaxValue;
            foreach (var c in centres)
                d = Mathf.Min(d, Vector2.Distance(p, c) - radius);

            const float vignette = 0.12f;         // width of the darkening ring inside the rim
            float softness = 2f / height;          // anti-aliased edge, about 2 pixels
            float inner = Mathf.Clamp01((d + vignette) / vignette);
            float alpha = inner * inner * 0.55f;
            float outside = Mathf.Clamp01(d / softness + 0.5f);
            alpha = Mathf.Lerp(alpha, 1f, outside);

            return new Color(MaskColor.r, MaskColor.g, MaskColor.b, alpha);
        }

        static Sprite Ensure(string name, int width, int height, Vector4 border, Func<int, int, Color> pixel, float pixelsPerUnit = 100f)
        {
            string path = $"{Folder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool olderSmallerVersion = existing != null && existing.width < width; // redraw the old low-detail shapes once
            if (!File.Exists(path) || olderSmallerVersion)
            {
                EditorAssetUtil.EnsureFolder(Folder);
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        pixels[y * width + x] = pixel(x, y);
                tex.SetPixels(pixels);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.textureCompression = TextureImporterCompression.Uncompressed; // clean edges, tiny files anyway
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
