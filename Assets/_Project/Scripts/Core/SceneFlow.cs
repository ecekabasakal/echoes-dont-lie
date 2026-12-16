using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoes.Core
{
    // Scene switching. Boot = start screen; Game = rooms, HUD, pause and the end-of-demo screen.
    public static class SceneFlow
    {
        public const string BootScene = "Boot";
        public const string GameScene = "Game";

        public enum StartMode { NewGame, Continue }

        // Read by GameManager when the Game scene starts. Continue is also the default when the Game scene
        // is played directly in the editor.
        public static StartMode PendingStart { get; private set; } = StartMode.Continue;

        public static void StartNewGame()
        {
            PendingStart = StartMode.NewGame;
            SceneManager.LoadScene(GameScene);
        }

        public static void Continue()
        {
            PendingStart = StartMode.Continue;
            SceneManager.LoadScene(GameScene);
        }

        public static void LoadTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(BootScene);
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
