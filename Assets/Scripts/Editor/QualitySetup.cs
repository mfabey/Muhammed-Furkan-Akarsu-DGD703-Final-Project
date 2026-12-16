using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>
    /// The three picture quality levels behind the settings drop-down (Low, Medium, High) and their URP assets.
    /// Each step is visible on screen: render resolution, anti-aliasing, shadows and ambient occlusion.
    /// </summary>
    public static class QualitySetup
    {
        const string Folder = "Assets/Settings/";
        const string HighAsset = Folder + "PC_RPAsset.asset";
        const string MediumAsset = Folder + "Medium_RPAsset.asset";
        const string LowAsset = Folder + "Low_RPAsset.asset";
        /// <summary>Forward renderer without ambient occlusion.</summary>
        const string PlainRenderer = Folder + "Mobile_Renderer.asset";

        public static void Apply()
        {
            var high = Load<UniversalRenderPipelineAsset>(HighAsset);
            var medium = Copy(MediumAsset);
            var low = Copy(LowAsset);

            //        asset   scale  msaa  shadows  distance  map   soft   cascades
            Configure(high,   1f,    4,    true,    30f,      4096, true,  2, null);
            Configure(medium, 0.85f, 2,    true,    20f,      1024, false, 1, null);
            Configure(low,    0.6f,  1,    false,   0f,       512,  false, 1, Load<ScriptableObject>(PlainRenderer));

            SetLevels(new[] { low, medium, high });
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new Exception("Settings asset missing: " + path);
            return asset;
        }

        static UniversalRenderPipelineAsset Copy(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path) == null && !AssetDatabase.CopyAsset(HighAsset, path))
                throw new Exception("Could not create " + path);
            return Load<UniversalRenderPipelineAsset>(path);
        }

        static void Configure(UniversalRenderPipelineAsset asset, float scale, int msaa, bool shadows, float distance, int map, bool soft, int cascades, ScriptableObject renderer)
        {
            var serialized = new SerializedObject(asset);
            Find(serialized, "m_RenderScale").floatValue = scale;
            Find(serialized, "m_MSAA").intValue = msaa;
            Find(serialized, "m_MainLightShadowsSupported").boolValue = shadows;
            Find(serialized, "m_ShadowDistance").floatValue = distance;
            Find(serialized, "m_MainLightShadowmapResolution").intValue = map;
            Find(serialized, "m_SoftShadowsSupported").boolValue = soft;
            Find(serialized, "m_ShadowCascadeCount").intValue = cascades;
            if (renderer != null) Find(serialized, "m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static SerializedProperty Find(SerializedObject target, string name)
        {
            var property = target.FindProperty(name);
            if (property == null) throw new Exception("Property not found: " + target.targetObject.name + "." + name);
            return property;
        }

        static void SetLevels(UniversalRenderPipelineAsset[] pipelines)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = Find(settings, "m_QualitySettings");
            levels.arraySize = pipelines.Length;
            for (int i = 0; i < pipelines.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = GameSettings.QualityLevelNames[i];
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipelines[i];
                level.FindPropertyRelative("vSyncCount").intValue = 1;
                level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0;
            }
            int top = pipelines.Length - 1;
            Find(settings, "m_CurrentQuality").intValue = top;
            var defaults = Find(settings, "m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++) defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = top;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
