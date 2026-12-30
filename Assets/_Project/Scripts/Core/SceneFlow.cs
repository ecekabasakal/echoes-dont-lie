#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
using System;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoes.Core
{
    // Scene switching. Boot = start screen; Game = rooms, HUD, pause and the end-of-demo screen.
    public static class SceneFlow
    {
        public const string BootScene = "Boot";
        public const string GameScene = "Game";

        // Challenge: a time-trial run from the first room (challenge mode), apart from the saved normal run.
        public enum StartMode { NewGame, Continue, Challenge }

        // Read by GameManager when the Game scene starts. Continue is also the default when the Game scene
        // is played directly in the editor.
        public static StartMode PendingStart { get; private set; } = StartMode.Continue;

#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        // Tests: called with the scene's name instead of loading it, so a menu choice can be checked without
        // leaving the test scene (and without touching the player's save). null = load the scene. Not in builds.
        public static Action<string> LoadSceneOverride { get; set; }
#endif

        public static void StartNewGame()
        {
            PendingStart = StartMode.NewGame;
            Load(GameScene);
        }

        public static void StartChallenge()
        {
            PendingStart = StartMode.Challenge;
            Load(GameScene);
        }

        public static void Continue()
        {
            PendingStart = StartMode.Continue;
            Load(GameScene);
        }

        public static void LoadTitle()
        {
            Time.timeScale = 1f;
            Load(BootScene);
        }

        static void Load(string scene)
        {
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
            if (LoadSceneOverride != null)
            {
                LoadSceneOverride(scene);
                return;
            }
#endif
            SceneManager.LoadScene(scene);
        }

        // Settings that apply to every scene (Section 6.1: 60 fps target).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAppSettings()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1; // follow the browser's refresh rate
#else
            Application.targetFrameRate = BuildInfo.TargetFrameRate;
#endif
        }
    }
}
