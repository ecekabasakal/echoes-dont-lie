using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Echoes.EditorTools
{
    // Command-line builds:
    //   Unity -batchmode -quit -projectPath . -executeMethod Echoes.EditorTools.BuildScript.BuildWebGL [-echoesDev]
    //   Unity -batchmode -quit -projectPath . -executeMethod Echoes.EditorTools.BuildScript.BuildMacOS [-echoesDev]
    // Output: Builds/WebGL (demo: Builds/WebGL-demo), Builds/macOS (git-ignored). -echoesDev makes a development build. -echoesDemo makes a
    // release build with the room jump (PgUp/PgDn) for demos (scripting define ECHOES_DEMO); never publish it.
    // Before building: rooms are validated (any error fails the build), the RoomCatalog is refreshed and the
    // Boot/Game scenes are generated if missing. In batchmode the editor exits with 1 on any failure.
    public static class BuildScript
    {
        public const string DevArg = "-echoesDev";
        public const string DemoArg = "-echoesDemo";
        public const string WebGLPath = "Builds/WebGL";
        public const string WebGLDemoPath = "Builds/WebGL-demo";
        public const string MacOSPath = "Builds/macOS/EchoesDontLie.app";

        [MenuItem("Tools/Echoes/Build/WebGL")]
        public static void BuildWebGL() => Run(BuildTarget.WebGL, BuildTargetGroup.WebGL, IsDemo ? WebGLDemoPath : WebGLPath);

        [MenuItem("Tools/Echoes/Build/macOS")]
        public static void BuildMacOS() => Run(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, MacOSPath);

        public static bool IsDevelopment => Array.IndexOf(Environment.GetCommandLineArgs(), DevArg) >= 0;
        public static bool IsDemo => Array.IndexOf(Environment.GetCommandLineArgs(), DemoArg) >= 0;

        static void Run(BuildTarget target, BuildTargetGroup group, string output)
        {
            bool ok;
            try
            {
                ok = Build(target, group, output, IsDevelopment);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                ok = false;
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(BuildTarget target, BuildTargetGroup group, string output, bool development)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
            {
                Debug.LogError($"[Echoes] Build: the {target} build module is not installed (Unity Hub > Installs > 6000.6.9f1 > Add modules).");
                return false;
            }

            if (LevelTools.ValidateAll(out string report) > 0)
            {
                Debug.LogError("[Echoes] Build stopped: room files have errors.\n" + report);
                return false;
            }
            Debug.Log(report);
            LevelTools.RebuildCatalog();
            SceneGenerator.EnsureScenes();

            var previousExceptions = PlayerSettings.WebGL.exceptionSupport;
            if (target == BuildTarget.WebGL) ConfigureWebGL(development);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneGenerator.BootPath, SceneGenerator.GamePath },
                locationPathName = output,
                target = target,
                targetGroup = group,
                options = development ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = IsDemo ? new[] { "ECHOES_DEMO" } : null,
            };

            BuildReport buildReport;
            try
            {
                buildReport = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                // Exception support differs between dev and release; keep ProjectSettings stable.
                PlayerSettings.WebGL.exceptionSupport = previousExceptions;
            }

            var summary = buildReport.summary;
            bool ok = summary.result == BuildResult.Succeeded;
            string msg = $"[Echoes] Build {target} ({(development ? "development" : IsDemo ? "demo" : "release")}): {summary.result}, " +
                         $"{summary.totalErrors} errors, {summary.totalWarnings} warnings, {summary.totalSize / (1024 * 1024)} MB, " +
                         $"{summary.totalTime.TotalSeconds:0} s -> {output}";
            if (ok) Debug.Log(msg);
            else Debug.LogError(msg);
            return ok;
        }

        // GitHub Pages serves no Content-Encoding headers for .gz files, so Gzip needs the decompression
        // fallback (the loader decompresses in JavaScript). Template Assets/WebGLTemplates/Echoes: the canvas fills
        // the window at 16:9 (letterboxed, no scrollbars) and game keys don't scroll the page. 1280x720 default size.
        static void ConfigureWebGL(bool development)
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:Echoes";
            ProjectSetup.SetupWebGLGraphics(); // WebGL2 only
            PlayerSettings.WebGL.exceptionSupport = development
                ? WebGLExceptionSupport.FullWithStacktrace
                : WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            // Safari stability (2026-12-16): start with a heap above what the game uses (the dev build measured
            // 192 MB), so the browser never grows the WebAssembly memory while playing, and cap it at 1 GB instead
            // of 2 GB. Default GPU preference (no forced switch to the discrete GPU). No IndexedDB data caching.
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.Default;
            PlayerSettings.WebGL.dataCaching = false;
        }
    }
}
