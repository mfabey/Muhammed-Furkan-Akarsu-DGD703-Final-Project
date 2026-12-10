using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>Creates the four TextMesh Pro font assets of the "Tabela" style, with the Turkish and Japanese characters the game needs.</summary>
    public static class FontAssetBuilder
    {
        const string FontFolder = "Assets/Fonts/";

        /// <summary>Text of the last build: how many characters went in and which ones a font does not have.</summary>
        public static string Summary = "";

        /// <summary>Builds every font listed in the style guide. Key of the result: font asset name, such as Murecho_ExtraBold_SDF.</summary>
        public static Dictionary<string, TMP_FontAsset> BuildAll(Dictionary<string, object> style)
        {
            Summary = "";
            inkMaterials.Clear();
            string characters = (string)style["tmpCharacterSet"];
            string murechoExtra = (string)style["tmpCharacterSetMurechoExtra"];
            var result = new Dictionary<string, TMP_FontAsset>();
            foreach (var pair in (Dictionary<string, object>)style["fonts"])
            {
                var entry = pair.Value as Dictionary<string, object>;
                if (entry == null || !entry.ContainsKey("file") || !entry.ContainsKey("tmpAsset")) continue;
                string file = (string)entry["file"];
                string assetName = (string)entry["tmpAsset"];
                // Arrows and check marks exist only in Murecho; the number font (M PLUS 2) never gets them.
                string set = file.StartsWith("Murecho") ? characters + murechoExtra : characters;
                result[assetName] = Build(FontFolder + file, FontFolder + assetName + ".asset", assetName, set);
            }
            return result;
        }

        static readonly Dictionary<string, Material> inkMaterials = new Dictionary<string, Material>();

        /// <summary>
        /// Material for dark text on a light plate. The project blends in linear colour space, which eats about half a
        /// pixel from each side of a dark stroke, so the face is widened: more for small text, less for large text.
        /// </summary>
        public static Material Ink(TMP_FontAsset font, float fontSize)
        {
            bool small = fontSize <= 40f;
            string path = FontFolder + font.name + (small ? "_InkSmall" : "_InkLarge") + ".mat";
            if (inkMaterials.TryGetValue(path, out Material ready) && ready != null) return ready;

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = font.material.shader;
                material.CopyPropertiesFromMaterial(font.material);
            }
            material.SetFloat(ShaderUtilities.ID_FaceDilate, small ? 0.22f : 0.09f);
            EditorUtility.SetDirty(material);
            inkMaterials[path] = material;
            return material;
        }

        static TMP_FontAsset Build(string fontPath, string assetPath, string assetName, string characters)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null && existing.HasCharacters(characters))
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
