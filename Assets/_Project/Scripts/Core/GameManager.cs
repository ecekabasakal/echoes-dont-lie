using System.Collections.Generic;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using Echoes.Style;
using Echoes.UI;
using Echoes.World;
using UnityEngine;

namespace Echoes.Core
{
    // Runs the Game scene: builds the loop, player, HUD and menus in code, plays the rooms in catalog order,
    // saves progress, and shows "end of demo" after the last available room.
    //
    // Room flow: LoadRoom(i) builds the room and starts loop 1. When the player reaches a real exit (a room may
    // have several, one legend symbol each: the exit is saved as found, ExitsFound, and its `on exit-<symbol>`
    // line is spoken instead of room-completed if the room has one) the loop
    // stops, the room-completed line starts, and the next room loads (or the end-of-demo screen shows) once
    // every line queued at that moment has been shown and the last has finished typing, plus a short beat
    // (LineReadWait, decision 2026-12-29): the next room's loop timer never runs while those lines still type.
    //
    // Narrator (NarratorDirector): data from Resources/EchoesNarrator.txt (or ConfigureNarrator). Each room
    // load starts a narration for the room's `narrator:` script; the room-completed line keeps playing into
    // the next room. The lie bookkeeping (LieLedger) is saved with the progress and shown on the end screen.
    //
    // Final room (3-4, a room with a cracked wall): no lamp, no HUD, its exit does not complete the room;
    // Ending.FinalRoom runs it and the ending (credits, summary, PLAY AGAIN / TITLE). The previous room's completed
    // line plays on; FinalRoom holds the countdown until it has finished (Q29.5 b). The end-of-demo screen
    // shows only if the room list ends without a final room.
    public sealed class GameManager : MonoBehaviour
    {
        public const string EndOfDemoHeading = "END OF DEMO";
        public const string PlayAgainLabel = "PLAY AGAIN";
        public const string TitleLabel = "TITLE";
        public const string PausedHeading = "PAUSED";
        public const string ResumeLabel = "RESUME";
        public const string RestartRoomLabel = "RESTART ROOM";
        public const string QuitLabel = "QUIT";

        [SerializeField] RoomCatalog catalog;
        [SerializeField] Camera gameCamera;
        [SerializeField] bool autoStart = true;

        readonly List<LevelDefinition> rooms = new List<LevelDefinition>();
        RoomSequence sequence;
        SaveData save = SaveData.Default;
        bool configured;
        NarratorScriptSet narratorScripts;
        LieLedger ledger;
        bool keepNarratorLine;
        List<string> realExitIds = new List<string>();
        readonly LineReadWait completedLineWait = new LineReadWait();

        Transform roomParent;
        LoadedRoom room;
        bool advancePending;
        bool paused;
        int enableInputInFrames;

        public LoopManager Loop { get; private set; }
        public PlayerController Player { get; private set; }
        public PlayerInputReader InputReader { get; private set; }
        public PlayerLoopBridge Bridge { get; private set; }
        public HudView Hud { get; private set; }
        public OverlayScreen PauseScreen { get; private set; }
        public OverlayScreen EndScreen { get; private set; }
        public NarratorDirector Narrator { get; private set; }
        public LieLedger Ledger => ledger;

        public int RoomIndex { get; private set; } = -1;
        public int RoomCount => rooms.Count;
        public LoadedRoom CurrentRoom => room;
        public LevelDefinition CurrentDefinition => room?.Definition;
        public bool IsPaused => paused;
        // The room is completed and the switch waits for the room-completed line (LineReadWait).
        public bool IsWaitingForCompletedLine => advancePending && completedLineWait.Active;
        public bool IsEndOfDemo => EndScreen != null && EndScreen.IsShown;
        public FinalRoom Final { get; private set; }
        public bool IsEnding => Final != null && Final.EndingStarted;
        public GameJuice Juice { get; private set; }
        public Echoes.Audio.GameSfx Sfx { get; private set; }
        public Camera GameCamera => gameCamera != null ? gameCamera : Camera.main;
        public DevRoomJump DevJump { get; private set; } // null in release builds
        public FastForward FastForward { get; private set; }

        public void SetCatalog(RoomCatalog roomCatalog, Camera cam)
        {
            catalog = roomCatalog;
            gameCamera = cam;
        }

        // Tests and tools: play these rooms instead of the catalog, with this save slot (null = don't save).
        // Call before the first frame (autoStart off), then LoadRoom.
        public void Configure(IReadOnlyList<RoomSource> sources, SaveData saveData, bool startAutomatically)
        {
            autoStart = startAutomatically;
            save = saveData;
            ParseRooms(sources);
        }

        // Tests and tools: use this narrator data instead of Resources/EchoesNarrator.txt (null or "" = no
        // narrator). Call before LoadRoom.
        public void ConfigureNarrator(string text)
        {
            narratorScripts = string.IsNullOrEmpty(text)
                ? NarratorScriptSet.Empty
                : NarratorDirector.LoadScripts(text, "narrator (configured)");
            if (Narrator != null) Narrator.SetScripts(narratorScripts);
        }

        void Awake()
        {
            BuildRig();
        }

        void Start()
        {
            BackgroundCycler.Ensure(gameCamera != null ? gameCamera : Camera.main);
            if (!configured) ParseRooms(catalog != null ? catalog.ToSources() : new List<RoomSource>());
            EnsureNarrator();
            if (!autoStart) return;

            if (rooms.Count == 0)
            {
                Debug.LogError("[Echoes] GameManager: no playable rooms (check the RoomCatalog / Tools/Echoes/Validate All Levels).", this);
                ShowEndOfDemo();
                return;
            }

            bool resume = SceneFlow.PendingStart == SceneFlow.StartMode.Continue && save != null;
            LoadRoom(resume ? sequence.ContinueIndex(save.CurrentRoomId) : 0);
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (InputReader != null) InputReader.PausePressed -= TogglePause;
            UnloadRoom();
            if (Sfx != null) Sfx.Unbind();
        }

        void ParseRooms(IReadOnlyList<RoomSource> sources)
        {
            configured = true;
            rooms.Clear();
            var ids = new List<string>();
            foreach (var src in sources)
            {
                var result = LevelParser.Parse(src.Text, src.Name);
                if (!result.Success)
                {
                    Debug.LogError($"[Echoes] Room {src.Name} has errors and is skipped:\n{result}");
                    continue;
                }
                rooms.Add(result.Definition);
                ids.Add(result.Definition.Id);
            }
            sequence = new RoomSequence(ids);
            realExitIds = ExitsFound.RealExitIds(rooms);
        }

        void BuildRig()
        {
            roomParent = new GameObject("Rooms").transform;
            roomParent.SetParent(transform, false);

            var loopGo = new GameObject("Loop");
            loopGo.transform.SetParent(transform, false);
            Loop = loopGo.AddComponent<LoopManager>();
            var spawnerGo = new GameObject("Echoes");
            spawnerGo.transform.SetParent(loopGo.transform, false);
            Loop.EchoSpawner = spawnerGo.AddComponent<EchoSpawner>();
            spawnerGo.AddComponent<EchoLookSync>(); // Style E: echo dither by age

            var playerGo = new GameObject("Player") { layer = Layers.Player };
            playerGo.SetActive(false);
            playerGo.transform.SetParent(transform, false);
            playerGo.AddComponent<Rigidbody2D>();
            playerGo.AddComponent<BoxCollider2D>();
            playerGo.AddComponent<SpriteRenderer>();
            InputReader = playerGo.AddComponent<PlayerInputReader>();
            Player = playerGo.AddComponent<PlayerController>();
            playerGo.AddComponent<Echoes.Style.PlayerFigure>(); // human figure frames, visual only
            Bridge = playerGo.AddComponent<PlayerLoopBridge>();
            playerGo.SetActive(true);
            Player.InputEnabled = false;

            Bridge.Bind(Player, InputReader, Loop);
            Juice = gameObject.AddComponent<GameJuice>(); // death shake, dissolve and landing specks (visual only)
            Juice.Bind(Player, Loop, () => GameCamera, () => paused || IsEnding || IsEndOfDemo);
            InputReader.PausePressed += TogglePause;

            UIFactory.EnsureEventSystem();
            Hud = HudView.Create(transform, Loop);
            Hud.ClearHoldProgress = () => InputReader.ClearHoldProgress;

            PauseScreen = OverlayScreen.Create(transform, "PauseMenu", PausedHeading, UIFactory.OverlayColor, 20);
            PauseScreen.Add(ResumeLabel, Resume);
            PauseScreen.Add(RestartRoomLabel, RestartRoom);
            PauseScreen.Add(QuitLabel, QuitToTitle);

            // Clear: the last room's fixed camera background shows through (the room and player are gone by then).
            EndScreen = OverlayScreen.Create(transform, "EndOfDemo", EndOfDemoHeading, Color.clear, 30);
            AddEndChoices(EndScreen);

            Narrator = NarratorDirector.Create(transform);

            Sfx = Echoes.Audio.GameSfx.Ensure(); // sound effects (persistent: menu sounds survive scene loads)
            Sfx.Bind(Player, Loop, Narrator);
            DevJump = DevRoomJump.Attach(this); // editor and development builds only
            FastForward = gameObject.AddComponent<FastForward>(); // hold F while standing still: 3x
            FastForward.Bind(this);
            FastForwardView.Attach(gameObject, () => FastForward != null && FastForward.IsActive, GameCamera); // >> and tape jitter
        }

        // Narrator data and the saved lie bookkeeping, once (before the first room).
        void EnsureNarrator()
        {
            if (narratorScripts == null) narratorScripts = NarratorDirector.LoadFromResources();
            Narrator.SetScripts(narratorScripts);
            if (ledger != null) return;
            ledger = LieLedger.Deserialize(save != null ? save.Lies : null);
            ledger.Changed += SaveLies;
            Narrator.SetLedger(ledger);
        }

        void SaveLies() => save?.SaveLies(ledger.Serialize());

        public void LoadRoom(int index) => LoadRoom(index, false);

        // advancing: the natural switch after a completed room, whose line plays on into this one. Any other load
        // (restart, CONTINUE, dev jump, even during the wait for that line) starts with a clear narrator box.
        void LoadRoom(int index, bool advancing)
        {
            if (!advancing) keepNarratorLine = false;
            if (index < 0 || index >= rooms.Count)
            {
                Debug.LogError($"[Echoes] GameManager: room index {index} is out of range (0..{rooms.Count - 1}).", this);
                return;
            }

            SetPaused(false);
            UnloadRoom();
            DestroyFinal();
            EndScreen.Hide();
            advancePending = false;
            completedLineWait.Cancel();

            var def = rooms[index];
            RoomIndex = index;
            room = LevelLoader.Build(def, roomParent, Loop);
            if (!def.IsFinalRoom) RoomLamp.Add(def, room.Root);
            RoomAmbience.Build(def, room.Root); // pipes, pillars, dust (Section 7.4); dust only in the final room
            Juice.Clear();
            foreach (var exit in room.Exits)
            {
                if (exit.IsFake) exit.Bind(Loop);
                else if (!def.IsFinalRoom) exit.PlayerExited += OnRoomCompleted;
            }

            var state = room.CreateRoomState();
            Player.gameObject.SetActive(true);
            Bridge.SpawnPoint = state.SpawnPoint;
            // Input comes back a couple of frames later, so the menu press that loaded the room (RESTART ROOM,
            // CONTINUE) doesn't also jump or end the loop.
            Player.InputEnabled = false;
            Bridge.InputBlocked = true;
            enableInputInFrames = 2;
            Loop.StartRoom(state);
            EnsureNarrator();
            Narrator.BeginRoom(room, Loop, Player);
            if (Sfx != null) Sfx.BindRoom(room, Narrator.Room);
            Juice.BindRoom(room, Narrator.Room); // plate specks, lie-caught pulse (visual only)

            FrameCamera(def);
            // One fixed background per room, warmer later in the order (RoomPalette); restarting keeps it.
            BackgroundCycler.Ensure(GameCamera)?.ShowRoom(RoomPalette.ColorFor(index, rooms.Count));
            Hud.gameObject.SetActive(!def.IsFinalRoom);
            Hud.SetRoom(def);
            save?.SaveRoom(def.Id);
            if (def.IsFinalRoom)
            {
                Final = FinalRoom.Begin(this);
                if (Sfx != null) Sfx.BindFinal(Final.Choice);
                Juice.BindFinal(Final); // countdown pulse, crack specks, corridor footsteps (visual only)
            }
        }

        void UnloadRoom()
        {
            if (FastForward != null) FastForward.Interrupt();
            if (room == null) return;
            if (Final != null) Final.RoomUnloaded();
            if (Narrator != null) Narrator.EndRoom(keepNarratorLine);
            keepNarratorLine = false;
            if (Sfx != null) Sfx.UnbindRoom();
            if (Juice != null) Juice.UnbindRoom();
            foreach (var exit in room.Exits)
            {
                if (exit == null) continue;
                exit.PlayerExited -= OnRoomCompleted;
                exit.Bind(null);
            }
            if (Loop != null) Loop.StopRoom();
            room.Unload();
            room = null;
        }

        // The player left through a real exit (several per room, one legend symbol each).
        void OnRoomCompleted(Exit exit)
        {
            if (advancePending || !Loop.IsRunning) return;
            FastForward.Interrupt(); // the completed line is read at 1x
            save?.Exits.MarkFound(ExitsFound.IdFor(room.Definition.Id, exit.Symbol)); // EXITS FOUND, across runs
            Loop.StopRoom();
            Player.InputEnabled = false;
            Bridge.InputBlocked = true;
            // Frozen where it touched the exit until the next room's loop resets it (PlayerController.ResetTo):
            // momentum can't carry it onto a hazard while the completed line is read.
            Player.Freeze();
            // CONTINUE after closing the game during the wait resumes the next room, not the finished one.
            int next = sequence.Next(RoomIndex);
            if (next != RoomSequence.EndOfDemo) save?.SaveRoom(rooms[next].Id);
            Narrator.RoomCompleted(exit.Symbol); // its `on exit-<symbol>` line, else room-completed
            keepNarratorLine = true; // the room-completed line's hold plays on into the next room
            completedLineWait.Begin(Narrator.Queue);
            advancePending = true; // switch rooms in Update, outside the physics callback, once the line is read
        }

        void Update()
        {
            if (enableInputInFrames > 0 && --enableInputInFrames == 0 && !paused && room != null && !advancePending)
            {
                Player.InputEnabled = true;
                Bridge.InputBlocked = false;
            }

            if (!advancePending || completedLineWait.Waiting(Narrator.Queue, Narrator.DeltaTime)) return;
            advancePending = false;
            int next = sequence.Next(RoomIndex);
            if (next == RoomSequence.EndOfDemo) ShowEndOfDemo();
            else LoadRoom(next, true);
        }

        void ShowEndOfDemo()
        {
            SetPaused(false);
            UnloadRoom();
            Narrator.EndRoom(false);
            Player.gameObject.SetActive(false);
            Hud.gameObject.SetActive(false);
            EndScreen.SetNote(EndSummary); // the lie count and EXITS FOUND, like the ending
            EndScreen.Show();
        }

        // The end summary (decision 2026-12-29): the lie count next to "EXITS FOUND x/y", where y counts the real
        // exits of every room in the play order but the final one and x those the player has ever used.
        public string EndSummary => ExitsFound.WithLies(LiesSummary(ledger), ExitsSummary);

        public string ExitsSummary => ExitsFound.SummaryText(save != null ? save.Exits.CountFound(realExitIds) : 0, realExitIds.Count);

        // "You caught X of Y lies." once the narrator has told at least one lie; otherwise nothing.
        public static string LiesSummary(LieLedger lies) =>
            lies != null && lies.ToldCount > 0 ? lies.Summary : null;

        void FrameCamera(LevelDefinition def)
        {
            var cam = gameCamera != null ? gameCamera : Camera.main;
            if (cam == null) return;
            var center = RoomFraming.CameraCenter(def); // between the HUD and the narrator box
            cam.transform.position = new Vector3(center.x, center.y, cam.transform.position.z);
        }

        // ---------- pause ----------

        void TogglePause()
        {
            if (room == null || advancePending || IsEndOfDemo || IsEnding) return;
            if (paused) Resume();
            else SetPaused(true);
        }

        public void Resume() => SetPaused(false);

        void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (value) FastForward.Interrupt();
            ApplyTimeScale();
            Hud.HintSuppressed = value; // the PAUSED heading would cover it
            if (value)
            {
                Player.InputEnabled = false;
                Bridge.InputBlocked = true;
                PauseScreen.Show();
            }
            else
            {
                PauseScreen.Hide();
                // One frame later, so the button press that resumed doesn't also jump or end the loop.
                enableInputInFrames = 2;
            }
        }

        // The one place the game sets Time.timeScale (SceneFlow.LoadTitle and OnDestroy reset it to 1 on the way
        // out): pause wins, else fast-forward's speed while it is active, else 1. Sounds follow fast-forward.
        internal void ApplyTimeScale()
        {
            bool fast = FastForward != null && FastForward.IsActive;
            Time.timeScale = FastForward.TimeScaleFor(paused, fast);
            if (Sfx != null) Sfx.Pitch = fast ? FastForward.SfxPitch : 1f;
            if (Narrator != null) Narrator.Pace = fast ? 1f / FastForward.Speed : 1f; // lines at normal speed
        }

        public void RestartRoom()
        {
            if (RoomIndex >= 0) LoadRoom(RoomIndex);
        }

        // A scene load takes effect at the end of the frame: the first of two choices made in one frame (a click
        // and Enter, TITLE and PLAY AGAIN) wins, the rest do nothing. The new scene brings a new GameManager.
        bool leaving;

        bool Leave()
        {
            if (leaving) return false;
            leaving = true;
            return true;
        }

        void QuitToTitle()
        {
            if (Leave()) SceneFlow.LoadTitle();
        }

        // ---------- final room and ending (Ending.FinalRoom) ----------

        public void BackToTitle() => QuitToTitle();

        // PLAY AGAIN (decision 2026-12-30): a fresh run from the first room, as the title's NEW TEST (the saved run
        // and its lie record are cleared; the exits found stay).
        public void PlayAgain()
        {
            if (!Leave()) return;
            save?.Clear();
            SceneFlow.StartNewGame();
        }

        // The choices after a finished run: the ending's summary and the end-of-demo screen. PLAY AGAIN selected.
        // Either one ends the scene (Leave).
        public void AddEndChoices(OverlayScreen screen)
        {
            screen.Menu.SetDefault(screen.Add(PlayAgainLabel, PlayAgain));
            screen.Add(TitleLabel, BackToTitle);
        }

        // The credits start: the room, the player, the HUD and the narrator go away; FinalRoom keeps showing the
        // ending screens.
        internal void ClearRoomForEnding()
        {
            SetPaused(false);
            UnloadRoom();
            Narrator.EndRoom(false);
            Player.gameObject.SetActive(false);
            Hud.gameObject.SetActive(false);
        }

        // The game is finished (the summary is on screen): the save is cleared, so the title shows CONTINUE
        // [NO MEMORY FOUND] and NEW TEST starts over.
        internal void FinishGame() => save?.Clear();

        void DestroyFinal()
        {
            if (Final == null) return;
            Final.Dispose();
            Destroy(Final.gameObject);
            Final = null;
        }
    }
}
