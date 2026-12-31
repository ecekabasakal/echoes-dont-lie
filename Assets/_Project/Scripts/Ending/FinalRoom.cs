using System.Collections.Generic;
using Echoes.Core;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using Echoes.Style;
using Echoes.UI;
using Echoes.World;
using UnityEngine;

namespace Echoes.Ending
{
    // Runs room 3-4 "Do Nothing" and the ending (spec 5.1). GameManager creates it after loading a room with a
    // cracked wall (LevelDefinition.IsFinalRoom) and destroys it when another room loads or the scene ends.
    //
    // The room: the loop is stopped (no echoes, no resets; R and C do nothing, Esc pauses and stops the
    // countdown). FinalChoice runs the countdown (the room's `loop` seconds) and decides obey / disobey; the
    // narrator speaks at the top of the screen (NarratorBox.Layout.FinalInstruction) with the countdown under it
    // (EndingView). Set dressing: four waiting figures left of the spawn (concept-final.html), the light leaking
    // through the crack (CrackLight), the corridor beyond the wall drawn solid white. The camera shows the left
    // 32 columns; the corridor is off-camera to the right.
    //
    // OBEY (countdown reaches 0): the narrator's obey line, the player turns into a faint echo and the screen fills
    //   with echo figures (EchoFill) over EndingSequence.FillSeconds; then the ending text, credits, summary.
    // DISOBEY (FinalChoice "moves"): the disobey lines play glitched (NarratorBox.Glitch), the cracked wall becomes
    //   passable (it stays visible: "the wall was never solid") and the camera follows the player to the right.
    //   The narrator is gone (box cleared, countdown hidden) when its lines end or the player passes the wall,
    //   whichever is first. Reaching the corridor's end (the room's exit, drawn invisible) shows "You chose.",
    //   then credits and the summary.
    // Previous room's line (Q29.5 b): the room-completed line of the room before (3-2) plays on into 3-4; the
    // countdown (and the instruction, queued behind that line) waits until it has finished typing and its hold,
    // at most PreviousLineHold.MaxSeconds. Input stays off meanwhile (FinalChoice is not armed yet).
    // Summary: "You caught X of Y lies.   EXITS FOUND x/y" (3-4 counts nothing: `lies: not-counted`; exits found
    // survive the cleared save, GameManager.EndSummary), PLAY AGAIN / TITLE (GameManager.AddEndChoices). When the summary
    // shows, the save is cleared (GameManager.FinishGame), so the title offers NEW TEST and no CONTINUE.
    [DefaultExecutionOrder(-50)] // after LoopManager (-100), before PlayerController (0): gates this step's input
    public sealed class FinalRoom : MonoBehaviour
    {
        public const DitherMode FaintPlayerMode = DitherMode.Dots6;
        public const float CameraFollowSpeed = 10f; // tiles per second
        // Figures sort by look (one order per material: -9 .. -6), so same-material figures draw consecutively
        // and 2D batching groups them (about 4 batches instead of one per figure). Above the crack light (-100),
        // below the player (0).
        public const int FigureSortingOrderBase = -10;
        public static int FigureSortingOrderFor(DitherMode mode) => FigureSortingOrderBase + (int)mode;

        // Concept-final figure lineup, oldest to newest, left of the spawn (x centers; 3 tiles apart).
        public static readonly float[] WaitingFigureX = { 4.5f, 7.5f, 10.5f, 13.5f };
        static readonly DitherMode[] WaitingFigureModes = { DitherMode.Dots9, DitherMode.Dots6, DitherMode.Checker4, DitherMode.Checker2 };

        readonly EndingSequence sequence = new EndingSequence();
        readonly List<Exit> exits = new List<Exit>(1);
        readonly List<GameObject> fill = new List<GameObject>();

        GameManager game;
        LoadedRoom room;
        PlayerController player;
        PlayerInputReader input;
        NarratorDirector narrator;
        Camera cam;
        EndingView view;
        FinalChoice choice;
        PreviousLineHold hold = new PreviousLineHold(null);
        SpriteRenderer playerRenderer;
        Material playerMaterial;
        bool playerFaint;
        bool jumpPressed;
        bool narratorGone;
        bool cameraFollows;
        bool disposed;
        float camMinX, camMaxX;
        int fillShown;

        public FinalChoice Choice => choice;
        public EndingSequence Sequence => sequence;
        public EndingView View => view;
        public bool EndingStarted => sequence.IsStarted;
        public bool WaitingForPreviousLine => !hold.Done;
        public bool NarratorGone => narratorGone;
        public bool PlayerIsFaint => playerFaint;
        public float CorridorStartX { get; private set; }
        // The white corridor strips: hidden until the wall opens (disobey), so its first column never shows at
        // the right edge of the first view (concept-final.html: plain background right of the wall).
        public bool CorridorWhiteVisible => corridorWhite.Count > 0 && corridorWhite[0] != null && corridorWhite[0].activeSelf;
        readonly List<GameObject> corridorWhite = new List<GameObject>();
        public int FillTotal => fill.Count;
        public int FillVisible => fillShown;
        public IReadOnlyList<GameObject> FillFigures => fill;
        public IReadOnlyList<Exit> CorridorEnds => exits;

        public static FinalRoom Begin(GameManager gameManager)
        {
            var go = new GameObject("FinalRoom");
            go.transform.SetParent(gameManager.transform, false);
            var final = go.AddComponent<FinalRoom>();
            final.Setup(gameManager);
            return final;
        }

        void Setup(GameManager gameManager)
        {
            game = gameManager;
            room = game.CurrentRoom;
            player = game.Player;
            input = game.InputReader;
            narrator = game.Narrator;
            cam = game.GameCamera;
            var def = room.Definition;

            game.Loop.StopRoom(); // no loop here: no echoes, no reset, R and C do nothing
            hold = new PreviousLineHold(narrator != null ? narrator.Queue.Current : null);

            choice = new FinalChoice(def.LoopSeconds, BuildInfo.PhysicsHz);
            choice.Cue += OnCue;
            choice.Disobeyed += OnDisobeyed;
            choice.Obeyed += OnObeyed;
            sequence.PhaseChanged += OnPhaseChanged;
            if (input != null) input.JumpPressed += OnJumpPressed;

            CorridorStartX = 0f;
            foreach (var w in def.CrackedWalls) CorridorStartX = Mathf.Max(CorridorStartX, w.Rect.xMax);
            foreach (var exit in room.Exits)
            {
                if (exit == null || exit.IsFake) continue;
                exit.RoomCompleted += OnCorridorEnd;
                var visual = exit.transform.Find("Visual");
                if (visual != null) visual.gameObject.SetActive(false); // the corridor just ends
                exits.Add(exit);
            }

            BuildDressing(def);

            view = EndingView.Create(transform);
            game.AddEndChoices(view.Summary);
            view.ShowCountdown(choice.WholeSecondsLeft);

            playerRenderer = player.GetComponent<SpriteRenderer>();
            playerMaterial = playerRenderer != null ? playerRenderer.sharedMaterial : null;
            player.InputEnabled = false; // FinalChoice arms first

            FrameCamera(def);
        }

        // Left-aligned on the room (x 0 .. view width); the corridor beyond the wall stays off-camera.
        void FrameCamera(LevelDefinition def)
        {
            if (cam == null) return;
            float halfWidth = cam.orthographic ? cam.orthographicSize * cam.aspect : def.Width * 0.5f;
            camMinX = Mathf.Min(halfWidth, def.Width * 0.5f);
            camMaxX = Mathf.Max(camMinX, def.Width - halfWidth);
            var p = cam.transform.position;
            cam.transform.position = new Vector3(camMinX, p.y, p.z);
        }

        void BuildDressing(LevelDefinition def)
        {
            int floorY = def.Spawn.y;

            // White corridor: every wall cell from the corridor start on is drawn solid white over its fill.
            float cx = CorridorStartX;
            foreach (var rect in LevelLoader.MergeRects(def.Width, def.Height, (x, y) => x >= cx && def.GetTile(x, y) == TileType.Wall))
            {
                var strip = WorldSprites.AddStrip(room.Root, "CorridorWhite", LevelLoader.Center(rect), rect.size, Layers.World);
                strip.sortingOrder = 1;
                strip.gameObject.SetActive(false);
                corridorWhite.Add(strip.gameObject);
            }

            // Light through the crack: narrow end on the wall's left face, from the floor up 4.5 tiles.
            foreach (var w in def.CrackedWalls)
            {
                var light = new GameObject("CrackLight");
                light.transform.SetParent(room.Root, false);
                light.transform.localPosition = new Vector3(w.Rect.xMin, floorY + CrackLight.HeightPx / CrackLight.PixelsPerUnit * 0.5f, 0f);
                light.AddComponent<CrackLight>();
            }

            for (int i = 0; i < WaitingFigureX.Length; i++)
                CreateFigure("Waiting " + i, new Vector2(WaitingFigureX[i], floorY + 0.5f), WaitingFigureModes[i]).SetActive(true);
        }

        GameObject CreateFigure(string name, Vector2 center, DitherMode mode)
        {
            var go = new GameObject(name) { layer = Layers.Echo };
            go.transform.SetParent(room.Root, false);
            go.transform.localPosition = center;
            go.transform.localScale = FigureSprites.ScaleFor(PlayerController.BodySize);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = FigureSprites.Idle;
            r.sharedMaterial = DitherMaterials.For(mode);
            r.sortingOrder = FigureSortingOrderFor(mode);
            go.SetActive(false);
            return go;
        }

        // Obey: the figures that will fill the screen (hidden; revealed by RevealFill).
        void BuildFill()
        {
            var def = room.Definition;
            var spawn = def.Spawn;
            int floorY = spawn.y;
            int wallX = def.Width;
            foreach (var w in def.CrackedWalls) wallX = Mathf.Min(wallX, w.Rect.xMin);
            int xMin = spawn.x, xMax = spawn.x + 1;
            while (xMin - 1 >= 0 && def.GetTile(xMin - 1, floorY) == TileType.Empty) xMin--;
            while (xMax < wallX && def.GetTile(xMax, floorY) == TileType.Empty) xMax++;
            int topY = def.Height;
            if (cam != null && cam.orthographic) topY = Mathf.Min(topY, Mathf.CeilToInt(cam.transform.position.y + cam.orthographicSize));

            var occupied = new HashSet<int> { spawn.x };
            foreach (float x in WaitingFigureX) occupied.Add(Mathf.FloorToInt(x));
            foreach (var cell in EchoFill.Order(xMin, xMax, floorY, topY, occupied))
                fill.Add(CreateFigure("Fill", new Vector2(cell.X + 0.5f, cell.Y + 0.5f), cell.Mode));
        }

        void RevealFill(int count)
        {
            count = Mathf.Min(count, fill.Count);
            while (fillShown < count) fill[fillShown++].SetActive(true);
        }

        void OnJumpPressed() => jumpPressed = true;

        void FixedUpdate()
        {
            if (disposed || choice == null) return;
            if (choice.Current == FinalChoice.State.Countdown && !sequence.IsStarted
                && hold.Holding(narrator != null ? narrator.Queue.Current : null, Time.fixedDeltaTime))
            {
                jumpPressed = false; // the countdown has not started: nothing counts yet
            }
            else if (choice.Current == FinalChoice.State.Countdown && !sequence.IsStarted)
            {
                var step = new FinalInput
                {
                    InputEnabled = choice.Armed && !game.Bridge.InputBlocked,
                    MoveX = input != null ? input.MoveX : 0f,
                    JumpHeld = input != null && input.JumpHeld,
                    JumpPressed = jumpPressed,
                    Position = player.Position,
                };
                jumpPressed = false;
                choice.FixedStep(step);
            }

            // Off until FinalChoice arms, and for good once the ending starts; otherwise as the game says.
            bool allow = choice.Armed && !sequence.IsStarted && !game.Bridge.InputBlocked;
            if (player.InputEnabled != allow) player.InputEnabled = allow;
        }

        void Update()
        {
            if (disposed || choice == null) return;
            if (choice.Current == FinalChoice.State.Countdown && !sequence.IsStarted)
                view.ShowCountdown(choice.WholeSecondsLeft);

            if (choice.Current == FinalChoice.State.Disobeyed && !narratorGone
                && (narrator.Queue.IsIdle || player.Position.x >= CorridorStartX))
                SilenceNarrator();

            sequence.Tick(Time.deltaTime);
            if (sequence.Phase == EndingPhase.Filling) RevealFill(EchoFill.VisibleCount(fill.Count, sequence.FillProgress));
        }

        void LateUpdate()
        {
            if (disposed || !cameraFollows || cam == null || room == null) return;
            var p = cam.transform.position;
            float target = Mathf.Clamp(player.Position.x, camMinX, camMaxX);
            p.x = Mathf.MoveTowards(p.x, target, CameraFollowSpeed * Time.deltaTime);
            cam.transform.position = p;
        }

        void OnCue(int secondsLeft)
        {
            if (secondsLeft == 10) narrator.Trigger(NarratorEvent.Countdown10);
            else if (secondsLeft == 5) narrator.Trigger(NarratorEvent.Countdown5);
        }

        void OnDisobeyed()
        {
            cameraFollows = true;
            foreach (var strip in corridorWhite)
                if (strip != null) strip.SetActive(true);
            if (room != null)
                foreach (var wall in room.CrackedWalls)
                    if (wall != null) wall.SetPassable(true);
            narrator.Box.Glitch = true;
            if (!narrator.Trigger(NarratorEvent.Disobey, true)) SilenceNarrator();
        }

        void OnObeyed()
        {
            view.ShowCountdown(0);
            narrator.Trigger(NarratorEvent.Obey, true);
            if (playerRenderer != null)
            {
                playerRenderer.sharedMaterial = DitherMaterials.For(FaintPlayerMode);
                playerFaint = true;
            }
            BuildFill();
            StartEnding(EndingKind.Obey);
        }

        void OnCorridorEnd()
        {
            if (choice.Current != FinalChoice.State.Disobeyed || sequence.IsStarted) return;
            if (!narratorGone) SilenceNarrator();
            StartEnding(EndingKind.Disobey);
        }

        void StartEnding(EndingKind kind)
        {
            player.InputEnabled = false;
            game.EndingStarted(); // a challenge run's clock stops here
            sequence.Start(kind);
        }

        // The narrator is gone: no line, no glitch, no countdown.
        void SilenceNarrator()
        {
            narratorGone = true;
            narrator.Box.Glitch = false;
            narrator.EndRoom(false);
            view.HideCountdown();
        }

        void OnPhaseChanged(EndingPhase phase)
        {
            switch (phase)
            {
                case EndingPhase.EndingText:
                    RevealFill(fill.Count);
                    if (!narratorGone) SilenceNarrator();
                    view.ShowEndingText(sequence.Text);
                    break;
                case EndingPhase.Credits:
                    cameraFollows = false;
                    RestorePlayerLook();
                    game.ClearRoomForEnding(); // unloads the room (RoomUnloaded) and hides the player and HUD
                    view.ShowCredits();
                    break;
                case EndingPhase.Summary:
                    game.FinishGame();
                    view.ShowSummary(game.EndSummary);
                    game.ShowRunResult(view); // CHALLENGE UNLOCKED, or the challenge run's times
                    break;
            }
        }

        // GameManager unloaded the room (credits, or another room loads): drop everything that belonged to it.
        public void RoomUnloaded()
        {
            foreach (var exit in exits)
                if (exit != null) exit.RoomCompleted -= OnCorridorEnd;
            exits.Clear();
            fill.Clear(); // destroyed with the room
            fillShown = 0;
            cameraFollows = false;
            room = null;
        }

        void RestorePlayerLook()
        {
            if (!playerFaint || playerRenderer == null) return;
            playerRenderer.sharedMaterial = playerMaterial;
            playerFaint = false;
        }

        // Called by GameManager before destroying this (another room loads): stops at once, even this frame.
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            RoomUnloaded();
            if (input != null) input.JumpPressed -= OnJumpPressed;
            if (choice != null)
            {
                choice.Cue -= OnCue;
                choice.Disobeyed -= OnDisobeyed;
                choice.Obeyed -= OnObeyed;
            }
            sequence.PhaseChanged -= OnPhaseChanged;
            if (narrator != null && narrator.Box != null) narrator.Box.Glitch = false;
            RestorePlayerLook();
            enabled = false;
        }

        void OnDestroy() => Dispose();
    }

    // Holds the final room's countdown while the previous room's line is still on screen (Q29.5 b). Pure C#.
    public sealed class PreviousLineHold
    {
        public const float MaxSeconds = 4f;

        readonly NarratorLine line;

        // carried: the line on screen when the final room loaded (null = nothing to wait for).
        public PreviousLineHold(NarratorLine carried)
        {
            line = carried;
            Done = carried == null;
        }

        public bool Done { get; private set; }
        public float WaitedSeconds { get; private set; }

        // Once per fixed step with the line on screen now. True while the countdown must still wait: the
        // carried line is still current (typing or holding) and MaxSeconds have not passed.
        public bool Holding(NarratorLine current, float dt)
        {
            if (Done) return false;
            WaitedSeconds += dt;
            if (current != line || WaitedSeconds >= MaxSeconds) Done = true;
            return !Done;
        }
    }
}
