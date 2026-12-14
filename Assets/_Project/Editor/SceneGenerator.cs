using Echoes.Core;
using Echoes.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Echoes.EditorTools
{
    // Tools/Echoes/Generate Scenes: writes the Boot and Game scenes from code and puts them in the build
    // settings (Boot first). Re-running overwrites both scenes; don't edit them by hand.
    //   Boot: camera + TitleMenu (the temporary start screen).
    //   Game: camera (orthographic, Pixel Perfect Camera at 1280x720, 40 px per tile = 32x18 tiles visible)
    //         + GameManager (builds loop, player, HUD and menus at runtime from the RoomCatalog).
    public static class SceneGenerator
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public static string BootPath => $"{ScenesFolder}/{SceneFlow.BootScene}.unity";
        public static string GamePath => $"{ScenesFolder}/{SceneFlow.GameScene}.unity";

        public const int ReferenceWidth = 1280;
        public const int ReferenceHeight = 720;
        public const int PixelsPerTile = 40; // 1280 / 32 tiles, 720 / 18 tiles

        [MenuItem("Tools/Echoes/Generate Scenes")]
        public static void GenerateMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Generate();
            Debug.Log($"[Echoes] Generated {BootPath} and {GamePath} and added them to the build settings.");
        }

        public static void Generate()
        {
            var catalog = LevelTools.RebuildCatalog();

            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(false);
            new GameObject("TitleMenu").AddComponent<TitleMenu>();
            Save(boot, BootPath);

            var game = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera(true);
            var manager = new GameObject("GameManager").AddComponent<GameManager>();
            manager.SetCatalog(catalog, cam);
            EditorUtility.SetDirty(manager);
            Save(game, GamePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootPath, true),
                new EditorBuildSettingsScene(GamePath, true),
            };
            AssetDatabase.SaveAssets();
        }

        // Generates the scenes only if one is missing or the build settings don't list them (build script).
        public static void EnsureScenes()
        {
            bool ok = System.IO.File.Exists(BootPath) && System.IO.File.Exists(GamePath)
                && EditorBuildSettings.scenes.Length >= 2
                && EditorBuildSettings.scenes[0].path == BootPath
                && EditorBuildSettings.scenes[1].path == GamePath;
            if (!ok) Generate();
        }

        static Camera CreateCamera(bool pixelPerfect)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = ReferenceHeight * 0.5f / PixelsPerTile; // 9 tiles: 18 rows visible
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UIFactory.BackgroundColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.GetUniversalAdditionalCameraData(); // adds it if URP has not yet

            if (pixelPerfect)
            {
                var ppc = go.AddComponent<PixelPerfectCamera>();
                ppc.assetsPPU = PixelsPerTile;
                ppc.refResolutionX = ReferenceWidth;
                ppc.refResolutionY = ReferenceHeight;
                ppc.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
                ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            }
            return cam;
        }

        static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new System.InvalidOperationException($"Could not save scene {path}.");
        }
    }
}
