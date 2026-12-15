using Echoes.Core;
using Echoes.Style;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // Title screen, laid out like docs/concept/concept-title.html (1280x720 reference, positions from its CSS):
    //   tagline, "ECHOES / DON'T LIE", subtitle at left 96 top 130; menu at left 96 top 400 (440 wide):
    //   NEW TEST, CONTINUE (disabled with "[NO MEMORY FOUND]" when there is no save), QUIT (hidden in WebGL,
    //   where Application.Quit does nothing). No OPTIONS (decision 2026-12-14). Echo-age figure lineup at left
    //   700, dithered floor band at top 600. Background: the camera's BackgroundCycler.
    // Not built (decisions): the ceiling pipe band and dust (ambient, only if time is left), the narrator line
    // and the version label (no approved text yet).
    // Lives in the Boot scene; builds its UI in code.
    public sealed class TitleMenu : MonoBehaviour
    {
        public const string Tagline = "A GAME THAT LIES TO YOU";
        public const string Title = "ECHOES\nDON'T LIE";
        public const string Subtitle = "The narrator will lie. Your memories won't.";
        public const string NewTestLabel = "NEW TEST";
        public const string ContinueLabel = "CONTINUE";
        public const string NoSaveNote = "[NO MEMORY FOUND]";
        public const string QuitLabel = "QUIT";

        // Figure lineup, oldest memory to now (concept: radial 9px, radial 6px, checker 4px, checker 2px, solid).
        static readonly DitherMode[] Lineup = { DitherMode.Dots9, DitherMode.Dots6, DitherMode.Checker4, DitherMode.Checker2, DitherMode.Solid };

        public MenuView Menu { get; private set; }

        public static bool ShowQuit => Application.platform != RuntimePlatform.WebGLPlayer;

        void Awake()
        {
            UIFactory.EnsureEventSystem();
            BackgroundCycler.Ensure(Camera.main);
            var canvas = UIFactory.CreateCanvas("TitleCanvas", 0, transform);
            var root = canvas.transform;

            BuildFloor(root);
            BuildLineup(root);

            var tagline = UIFactory.CreateText("Tagline", root, Tagline, 26, TextAnchor.UpperLeft);
            tagline.color = UIFactory.TextDimColor;
            UIFactory.PlaceTopLeft(tagline.rectTransform, 96f, 130f, 900f, 30f);

            var title = UIFactory.CreateText("Title", root, Title, 76, TextAnchor.UpperLeft, UIFactory.HeadingFont);
            title.lineSpacing = 0.9f;
            UIFactory.PlaceTopLeft(title.rectTransform, 96f, 174f, 900f, 152f);

            var subtitle = UIFactory.CreateText("Subtitle", root, Subtitle, 30, TextAnchor.UpperLeft);
            UIFactory.PlaceTopLeft(subtitle.rectTransform, 96f, 340f, 900f, 36f);

            Menu = MenuView.Create(root, new Vector2(0f, 1f), new Vector2(96f, -400f), 440f);
            Menu.Add(NewTestLabel, OnNewTest);
            bool hasSave = SaveData.Default.HasSave;
            Menu.Add(ContinueLabel, OnContinue, hasSave ? null : NoSaveNote, hasSave);
            if (ShowQuit) Menu.Add(QuitLabel, OnQuit);
        }

        // Concept: left 0, top 600, 1280x120, border-top 4px white, 4px checker fill, whole element at 50%.
        static void BuildFloor(Transform root)
        {
            var half = new Color(1f, 1f, 1f, 0.5f);
            var fill = UIFactory.CreateBox("Floor", root, half, 0f, 604f, UIFactory.ReferenceWidth, 116f);
            Pattern(fill, DitherMode.Checker4);
            UIFactory.CreateBox("FloorEdge", root, half, 0f, 600f, UIFactory.ReferenceWidth, 4f);
        }

        // Concept: left 700, top 470, figures 54 wide (head 40x40, 6 gap, body 54x76), 44 apart, bottoms aligned.
        static void BuildLineup(Transform root)
        {
            const float left = 700f, top = 470f, width = 54f, gap = 44f;
            for (int i = 0; i < Lineup.Length; i++)
            {
                float x = left + i * (width + gap);
                Pattern(UIFactory.CreateBox("Head " + i, root, Color.white, x + 7f, top, 40f, 40f), Lineup[i]);
                Pattern(UIFactory.CreateBox("Body " + i, root, Color.white, x, top + 46f, width, 76f), Lineup[i]);
            }
        }

        static void Pattern(Image image, DitherMode mode)
        {
            if (mode == DitherMode.Solid) return;
            image.sprite = StyleSprites.UiPattern(mode);
            image.type = Image.Type.Tiled;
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
