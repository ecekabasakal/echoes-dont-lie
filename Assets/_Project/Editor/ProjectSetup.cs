using Echoes.Core;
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

            SetupLayers();
            SetupCollisionMatrix();
            SetupWebGLGraphics();

            AssetDatabase.SaveAssets();
            Debug.Log("[Echoes] Project setup complete.");
        }

        // WebGL2 only: no WebGPU backend (its emscripten library adds build warnings; release builds must have none).
        public static readonly GraphicsDeviceType[] WebGLGraphicsAPIs = { GraphicsDeviceType.OpenGLES3 };

        public static void SetupWebGLGraphics()
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, WebGLGraphicsAPIs);
        }

        // Names layers 8-13 (see Echoes.Core.Layers). Idempotent; warns before renaming a layer that is in use.
        static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            foreach (var (index, name) in Layers.All)
            {
                var layer = layers.GetArrayElementAtIndex(index);
                if (layer.stringValue == name) continue;
                if (!string.IsNullOrEmpty(layer.stringValue))
                    Debug.LogWarning($"[Echoes] Renaming layer {index} from '{layer.stringValue}' to '{name}'.");
                layer.stringValue = name;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        // Applies Layers.CollisionMatrix to the 2D physics settings. Pairs with built-in layers are untouched.
        static void SetupCollisionMatrix()
        {
            foreach (var (a, b, collide) in Layers.CollisionMatrix)
                Physics2D.IgnoreLayerCollision(a, b, !collide);
            // Make sure SaveAssets writes the matrix to ProjectSettings/Physics2DSettings.asset.
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0]);
        }
    }
}
