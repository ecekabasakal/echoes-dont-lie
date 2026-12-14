using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echoes.EditorTools
{
    // Idempotent project configuration. Run from the menu or in batchmode:
    // Unity -batchmode -quit -projectPath <path> -executeMethod Echoes.EditorTools.ProjectSetup.Run
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/_Project/Settings";
        const string RendererPath = SettingsDir + "/Renderer2D.asset";
        const string UrpAssetPath = SettingsDir + "/URP-2D.asset";

        [MenuItem("Tools/Echoes/Setup Project")]
        public static void Run()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            Time.fixedDeltaTime = 0.02f;

            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (renderer == null)
            {
                // Mirrors URP's Renderer2DMenus, minus post-process data (internal; not needed for our 1-bit look).
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
            }

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[Echoes] Project setup complete.");
        }
    }
}
