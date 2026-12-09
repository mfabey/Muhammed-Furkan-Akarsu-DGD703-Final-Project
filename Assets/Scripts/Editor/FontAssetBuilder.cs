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
        public const string FontPath = "Assets/Fonts/MPlusRounded1c_Bold.ttf";
        public const string AssetPath = "Assets/Fonts/MPlusRounded1c_Bold_SDF.asset";

        const string Turkish = "ÇĞİÖŞÜçğıöşü";
        const string Symbols = "¥·…↑→♪✓✗’“”–";
        // Every Japanese character used in the menus and in the in-game pop-ups and signs.
        const string Japanese = "いうがくけしじすせただでなのまみもゅりるんアィイギグッデドピムメュリロンー乗先出口完定宿屋延押新方時次混璧発秒車込遅閉降電駆";

        /// <summary>Text of the last build: how many characters went in and which ones the font does not have.</summary>
        public static string Summary = "";

        public static string Characters()
        {
            var builder = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) builder.Append(c);
            builder.Append(Turkish).Append(Symbols).Append(Japanese);
            return builder.ToString();
        }

        public static TMP_FontAsset Build()
        {
            string characters = Characters();
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (existing != null && existing.characterTable.Count >= characters.Length - 8)
            {
                Summary = "font asset kept, characters=" + existing.characterTable.Count;
                return existing;
            }
            if (existing != null) AssetDatabase.DeleteAsset(AssetPath);

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new System.Exception("Font file missing: " + FontPath);

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            asset.name = "MPlusRounded1c_Bold_SDF";
            AssetDatabase.CreateAsset(asset, AssetPath);
            asset.material.name = "MPlusRounded1c_Bold_SDF_Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.atlasTexture.name = "MPlusRounded1c_Bold_SDF_Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);

            asset.TryAddCharacters(characters, out string missing);
            // Static: the atlas is final and the build does not depend on the source font at run time.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(asset.atlasTexture);
            EditorUtility.SetDirty(asset.material);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Summary = "font asset built, characters=" + asset.characterTable.Count + "/" + characters.Length + " missing='" + missing + "'";
            return asset;
        }
    }
}
