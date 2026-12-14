using Echoes.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // Temporary start screen (until the style pass): title, NEW TEST, CONTINUE (disabled with
    // "[NO MEMORY FOUND]" when there is no save), QUIT (hidden in WebGL, where Application.Quit does nothing).
    // Lives in the Boot scene; builds its UI in code.
    public sealed class TitleMenu : MonoBehaviour
    {
        public const string Title = "ECHOES\nDON'T LIE";
        public const string NewTestLabel = "NEW TEST";
        public const string ContinueLabel = "CONTINUE";
        public const string NoSaveNote = "[NO MEMORY FOUND]";
        public const string QuitLabel = "QUIT";

        public MenuView Menu { get; private set; }

        public static bool ShowQuit => Application.platform != RuntimePlatform.WebGLPlayer;

        void Awake()
        {
            UIFactory.EnsureEventSystem();
            var canvas = UIFactory.CreateCanvas("TitleCanvas", 0, transform);
            UIFactory.CreatePanel("Background", canvas.transform, UIFactory.BackgroundColor);

            var title = UIFactory.CreateText("Title", canvas.transform, Title, 76, TextAnchor.UpperLeft);
            title.lineSpacing = 0.9f;
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(96f, -120f), new Vector2(900f, 200f));

            Menu = MenuView.Create(canvas.transform, new Vector2(0f, 1f), new Vector2(96f, -380f), 420f);
            Menu.Add(NewTestLabel, OnNewTest);
            bool hasSave = SaveData.Default.HasSave;
            Menu.Add(ContinueLabel, OnContinue, hasSave ? null : NoSaveNote, hasSave);
            if (ShowQuit) Menu.Add(QuitLabel, OnQuit);
        }

        void OnNewTest()
        {
            SaveData.Default.Clear();
            SceneFlow.StartNewGame();
        }

        void OnContinue() => SceneFlow.Continue();

        void OnQuit() => Application.Quit();
    }
}
