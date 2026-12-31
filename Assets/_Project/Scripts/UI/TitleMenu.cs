using Echoes.Core;
using Echoes.Style;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.UI
{
    // Title screen, laid out like docs/concept/concept-title.html (1280x720 reference, positions from its CSS):
    //   tagline, "ECHOES / DON'T LIE", subtitle at left 96 top 130; menu at left 96 top 400 (440 wide):
    //   NEW TEST, CONTINUE (disabled with "[NO MEMORY FOUND]" when there is no save), CHALLENGE (only once challenge
    //   mode is unlocked: SaveData.Challenge, decision 2026-12-30), RESET PROGRESS (only when
    //   there is something to reset: SaveData.HasProgress), QUIT (hidden in WebGL, where Application.Quit does
    //   nothing). No OPTIONS (decision 2026-12-14). RESET PROGRESS (decision 2026-12-29) swaps the menu for a
    //   second step in its place: "RESET PROGRESS?" over YES / NO, NO selected; NO or Esc goes back, YES clears
    //   the saved run and the exits found (SaveData.ResetAll) and rebuilds the menu (no CONTINUE, no RESET).
    //   Echo-age figure lineup at left 700, dithered floor band at top 600. Background: the camera's BackgroundCycler.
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
        public const string ChallengeLabel = "CHALLENGE";
        public const string ResetLabel = "RESET PROGRESS";
        public const string ResetPrompt = "RESET PROGRESS?";
        public const string YesLabel = "YES";
        public const string NoLabel = "NO";

        const float MenuLeft = 96f, MenuTop = 400f, MenuWidth = 440f;

        // Figure lineup, oldest memory to now: the three echo looks (spec 7.3; the concept's extra 9 px dots figure
        // dropped with the echo look) and the solid player.
        static readonly DitherMode[] Lineup = { DitherMode.Dots6, DitherMode.Checker4, DitherMode.Checker2, DitherMode.Solid };

        SaveData save = SaveData.Default;
        RectTransform root;
        GameObject confirm;

        public MenuView Menu { get; private set; }
        public MenuEntry ResetEntry { get; private set; } // null when there is nothing to reset
        public MenuEntry ChallengeEntry { get; private set; } // null until challenge mode is unlocked
        public MenuView ConfirmMenu { get; private set; }
        public bool IsConfirmingReset => confirm.activeSelf;

        // Tests: a save slot other than the player's. Set it on an inactive object, before Awake.
        public SaveData Save { get => save; set => save = value ?? SaveData.Default; }

        public static bool ShowQuit => Application.platform != RuntimePlatform.WebGLPlayer;

        void Awake()
        {
            UIFactory.EnsureEventSystem();
            Echoes.Audio.GameSfx.Ensure(); // menu sounds; persistent, so the NEW TEST confirm plays on into the game
            BackgroundCycler.Ensure(Camera.main);
            var canvas = UIFactory.CreateCanvas("TitleCanvas", 0, transform);
            root = UIFactory.CreateFrame(canvas.transform); // the 16:9 view; bars around it stay plain

            BuildFloor(root);
            BuildLineup(root);

            var tagline = UIFactory.CreateText("Tagline", root, Tagline, 25, TextAnchor.UpperLeft);
            tagline.color = UIFactory.TextDimColor;
            UIFactory.PlaceTopLeft(tagline.rectTransform, 96f, 130f, 900f, 30f);

            var title = UIFactory.CreateText("Title", root, Title, 72, TextAnchor.UpperLeft, UIFactory.HeadingFont);
            title.lineSpacing = 0.85f; // Silkscreen line height is 1.28 em: two rows stay above the subtitle
            UIFactory.PlaceTopLeft(title.rectTransform, 96f, 174f, 900f, 152f);

            var subtitle = UIFactory.CreateText("Subtitle", root, Subtitle, 30, TextAnchor.UpperLeft);
            UIFactory.PlaceTopLeft(subtitle.rectTransform, 96f, 340f, 900f, 36f);

            BuildMenu();
            BuildConfirm();
        }

        void BuildMenu()
        {
            if (Menu != null)
            {
                Menu.gameObject.SetActive(false);
                Destroy(Menu.gameObject);
            }
            Menu = MenuView.Create(root, new Vector2(0f, 1f), new Vector2(MenuLeft, -MenuTop), MenuWidth);
            Menu.Add(NewTestLabel, OnNewTest);
            bool hasSave = save.HasSave;
            Menu.Add(ContinueLabel, OnContinue, hasSave ? null : NoSaveNote, hasSave);
            ChallengeEntry = save.Challenge.Unlocked ? Menu.Add(ChallengeLabel, OnChallenge) : null;
            ResetEntry = save.HasProgress ? Menu.Add(ResetLabel, AskReset) : null;
            if (ShowQuit) Menu.Add(QuitLabel, OnQuit);
            Menu.SelectFirst();
        }

        // The second step, in the menu's place: the question as a plain row in the entries' font, then YES / NO.
        void BuildConfirm()
        {
            var rt = UIFactory.CreateRect("ResetConfirm", root);
            UIFactory.Stretch(rt);
            confirm = rt.gameObject;
            confirm.SetActive(false);

            var prompt = UIFactory.CreateText("Prompt", rt, ResetPrompt, MenuView.FontSize, TextAnchor.MiddleLeft,
                UIFactory.HeadingFont);
            UIFactory.PlaceTopLeft(prompt.rectTransform, MenuLeft + 16f, MenuTop, MenuWidth - 16f, MenuView.ItemHeight);

            float top = MenuTop + MenuView.ItemHeight + MenuView.ItemGap; // one row below the question
            ConfirmMenu = MenuView.Create(rt, new Vector2(0f, 1f), new Vector2(MenuLeft, -top), MenuWidth);
            ConfirmMenu.Add(YesLabel, ConfirmReset);
            ConfirmMenu.SetDefault(ConfirmMenu.Add(NoLabel, CancelReset));
            ConfirmMenu.Cancelled = CancelReset;
        }

        void AskReset()
        {
            Menu.gameObject.SetActive(false);
            confirm.SetActive(true); // the confirm menu wakes on NO
        }

        void CancelReset()
        {
            if (!IsConfirmingReset) return;
            confirm.SetActive(false);
            Menu.gameObject.SetActive(true);
            Menu.Select(ResetEntry);
        }

        void ConfirmReset()
        {
            save.ResetAll();
            confirm.SetActive(false);
            BuildMenu();
        }

        // Concept: left 0, top 600, 1280x120, border-top 4px white, 4px checker fill, whole element at 50%.
        static void BuildFloor(Transform root)
        {
            var half = new Color(1f, 1f, 1f, 0.5f);
            var fill = UIFactory.CreateBox("Floor", root, half, 0f, 604f, UIFactory.ReferenceWidth, 116f);
            Pattern(fill, DitherMode.Checker4);
            UIFactory.CreateBox("FloorEdge", root, half, 0f, 600f, UIFactory.ReferenceWidth, 4f);
        }

        // Concept: figures from left 700, bottoms at top 592 (470 + 122). Human figure (approved 2026-12-16) at
        // 6 reference px per figure pixel, 96 x 120; spaced 112 apart (the concept's 98 would let the arms touch).
        static void BuildLineup(Transform root)
        {
            const float firstCenter = 783f, spacing = 112f, bottom = 592f; // right edge as with five figures
            float w = FigureFrames.Width * FigureSprites.UiScale, h = FigureFrames.Height * FigureSprites.UiScale;
            for (int i = 0; i < Lineup.Length; i++)
            {
                var image = UIFactory.CreateBox("Figure " + i, root, Color.white, firstCenter + i * spacing - w * 0.5f, bottom - h, w, h);
                image.sprite = FigureSprites.Ui(Lineup[i]);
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
            save.Clear();
            SceneFlow.StartNewGame();
        }

        void OnContinue() => SceneFlow.Continue();

        // A challenge run: its own start mode; the saved normal run stays for CONTINUE.
        void OnChallenge() => SceneFlow.StartChallenge();

        void OnQuit() => Application.Quit();
    }
}
