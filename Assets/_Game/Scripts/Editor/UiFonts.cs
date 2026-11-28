using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SniperGame.Editor
{
    /// <summary>
    /// The game's fonts, from the logo kit: Fredoka SemiBold for titles and HUD numbers,
    /// Nunito for body text and menus (Bold for buttons and labels). Files are in Assets/_Game/UI/Fonts.
    /// All text is drawn with TextMeshPro "SDF" font assets made from those files, which stay sharp at
    /// any size and any screen resolution. The font assets are created once next to the .ttf files.
    /// </summary>
    public static class UiFonts
    {
        const string Folder = "Assets/_Game/UI/Fonts";

        /// <summary>Every letter the game uses today, drawn into the font atlas up front (others are added as needed).</summary>
        const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "°·‹›…–—‘’“”×←→↑↓éèêàçöüï";

        public static TMP_FontAsset Title => Sdf("Fredoka-SemiBold");
        public static TMP_FontAsset Body => Sdf("Nunito-Regular");
        public static TMP_FontAsset Bold => Sdf("Nunito-Bold");

        /// <summary>
        /// Picks the font for a text: big bold text gets Fredoka, other bold text Nunito Bold, the rest
        /// Nunito Regular. Italic is kept as a style; bold comes from the real bold fonts.
        /// </summary>
        public static TMP_FontAsset For(int size, FontStyle style, out FontStyles useStyle)
        {
            useStyle = style == FontStyle.Italic ? FontStyles.Italic : FontStyles.Normal;
            if (style == FontStyle.Bold) return size >= 26 ? Title : Bold;
            return Body;
        }

        /// <summary>The TextMeshPro alignment matching an old-style TextAnchor.</summary>
        public static TextAlignmentOptions Align(TextAnchor anchor) => anchor switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            _ => TextAlignmentOptions.BottomRight
        };

        /// <summary>
        /// A label with the game's look: given font, size, colour and alignment, wrapping onto new lines,
        /// never cut off, and not catching clicks.
        /// </summary>
        public static TextMeshProUGUI AddLabel(GameObject go, string text, int size, Color color, TextAnchor alignment, TMP_FontAsset font = null, FontStyles style = FontStyles.Normal)
        {
            var label = go.AddComponent<TextMeshProUGUI>();
            label.font = font != null ? font : Body;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.text = text;
            label.alignment = Align(alignment);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Loads the SDF font asset for a .ttf in the fonts folder, making it the first time.</summary>
        static TMP_FontAsset Sdf(string fileName)
        {
            string path = $"{Folder}/{fileName} SDF.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset != null) return asset;

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Folder}/{fileName}.ttf");
            if (font == null)
            {
                Debug.LogWarning($"[UiFonts] {fileName}.ttf is missing from {Folder}; using TextMeshPro's default font.");
                return TMP_Settings.defaultFontAsset;
            }

            // 90 pt glyphs with generous padding: crisp from small labels up to big titles
            asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = $"{fileName} SDF";
            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTextures[0].name = $"{fileName} SDF Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = $"{fileName} SDF Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.TryAddCharacters(Characters, out _);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
