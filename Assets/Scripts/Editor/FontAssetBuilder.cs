using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>Creates the TextMesh Pro font asset used by the menus, with the Turkish and Japanese characters the game needs.</summary>
    public static class FontAssetBuilder
    {
        public const string TitleFontPath = "Assets/Fonts/DelaGothicOne_Regular.ttf";
        public const string TitleAssetPath = "Assets/Fonts/DelaGothicOne_Regular_SDF.asset";
        public const string BodyFontPath = "Assets/Fonts/BIZUDPGothic_Bold.ttf";
        public const string BodyAssetPath = "Assets/Fonts/BIZUDPGothic_Bold_SDF.asset";

        const string Turkish = "ÇĞİÖŞÜçğıöşü";
        const string Symbols = "¥·…↑→←↓▶×♪✓✗’“”–";
        // Extra characters from the style guide (Docs/UiStyle.json, tmpCharacterSet).
        const string StyleGuide = "号番白線内側までお下さギ渋谷池袋品川東京上野秋葉原";
        // Every Japanese character used in the menus and in the in-game pop-ups and signs.
        const string Japanese = "いうがくけしじすせただでなのまみもゅりるんアィイギグッデドピムメュリロンー乗先出口完定宿屋延押新方時次混璧発秒車込遅閉降電駆";

        /// <summary>Text of the last build: how many characters went in and which ones the font does not have.</summary>
        public static string Summary = "";

        public static string Characters()
        {
            var builder = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) builder.Append(c);
            foreach (char c in Turkish + Symbols + Japanese + StyleGuide)
                if (builder.ToString().IndexOf(c) < 0) builder.Append(c);
            return builder.ToString();
        }

        public static TMP_FontAsset BuildTitle() { return Build(TitleFontPath, TitleAssetPath, "DelaGothicOne_Regular_SDF"); }

        public static TMP_FontAsset BuildBody() { return Build(BodyFontPath, BodyAssetPath, "BIZUDPGothic_Bold_SDF"); }

        static TMP_FontAsset Build(string fontPath, string assetPath, string assetName)
        {
            string characters = Characters();
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null && existing.characterTable.Count >= characters.Length - 8)
            {
                Summary += assetName + " kept, characters=" + existing.characterTable.Count + "; ";
                return existing;
            }
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);

            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null) throw new System.Exception("Font file missing: " + fontPath);

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 48, 5, GlyphRenderMode.SDFAA, 2048, 1024, AtlasPopulationMode.Dynamic, false);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = assetName + "_Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.atlasTexture.name = assetName + "_Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);

            asset.TryAddCharacters(characters, out string missing);
            // Static: the atlas is final and the build does not depend on the source font at run time.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(asset.atlasTexture);
            EditorUtility.SetDirty(asset.material);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Summary += assetName + " built, characters=" + asset.characterTable.Count + "/" + characters.Length + " missing='" + missing + "'; ";
            return asset;
        }
    }
}
