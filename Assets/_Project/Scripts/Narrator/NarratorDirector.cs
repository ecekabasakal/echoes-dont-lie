using Echoes.Levels;
using Echoes.Loop;
using Echoes.Player;
using Echoes.Recording;
using Echoes.UI;
using Echoes.World;
using UnityEngine;

namespace Echoes.Narrator
{
    // The narrator in the Game scene (NarratorSystem in spec 6.4): owns the line queue and the narrator box,
    // and for each room visit a RoomNarration plus a LieProbe, wired to the room's events:
    //   LoopEnded (echo created)          -> first-echo; loop-limit when the last allowed echo was created
    //   PlayerController.Died             -> first-death
    //   Exit.EchoVanished / PlayerVanished -> fake-exit lie caught + fake-exit-echo / fake-exit-player
    //   CloseButton.EchoTouched           -> close-button lie caught;  PlayerTouched -> close-button event
    //   ForgedEchoModifier.SteppedOff     -> forged-stepped-off; LeftPlateCovered -> forged-plate lie caught
    //   RoomCompleted(exit symbol) (GameManager) -> exit-<symbol> if the room has it, else room-completed,
    //                                       replacing whatever is on screen
    //   Zone.PlayerEntered                -> zone-<symbol> (echoes never enter a zone, for the narrator)
    //   PlayerController.IsOnEcho (polled) -> player-on-echo
    //   Trigger(e) (Ending.FinalRoom)     -> the final room's countdown-10 / countdown-5 / disobey / obey
    //   BeginRoom(.., RoomIntro)          -> challenge-start instead of the first line (challenge run, GameManager)
    //   Speak(script, NewRecord)          -> new-record on the challenge summary (GameManager)
    // The final room (3-4) shows its lines at the top of the screen (NarratorBox.Layout.FinalInstruction).
    // A room without a script (no `narrator:` header, or no section for it) has no narrator at all.
    public sealed class NarratorDirector : MonoBehaviour
    {
        public const string ResourceName = "EchoesNarrator"; // Data/Narrator/Resources/EchoesNarrator.txt

        readonly NarratorQueue queue = new NarratorQueue();
        NarratorScriptSet scripts = NarratorScriptSet.Empty;
        LieLedger ledger = new LieLedger();
        NarratorBox box;
        LieProbe probe;

        RoomNarration room;
        LoadedRoom loaded;
        LoopController controller;
        PlayerController player;

        public NarratorQueue Queue => queue;
        public NarratorBox Box => box;
        public NarratorScriptSet Scripts => scripts;
        public LieLedger Ledger => ledger;
        public RoomNarration Room => room;
        public LieProbe Probe => probe;

        public static NarratorDirector Create(Transform parent)
        {
            var go = new GameObject("Narrator");
            go.transform.SetParent(parent, false);
            var director = go.AddComponent<NarratorDirector>();
            director.box = NarratorBox.Create(go.transform);
            director.probe = go.AddComponent<LieProbe>();
            return director;
        }

        // Parses the narrator data (errors are logged; the lines that parsed still play).
        public static NarratorScriptSet LoadScripts(string text, string sourceName)
        {
            var result = NarratorScriptParser.Parse(text, sourceName);
            if (!result.Success) Debug.LogError("[Echoes] Narrator data has errors (those lines are skipped):\n" + result);
            return result.Scripts;
        }

        public static NarratorScriptSet LoadFromResources()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null)
            {
                Debug.LogWarning($"[Echoes] Narrator data Resources/{ResourceName}.txt not found; rooms play without a narrator.");
                return NarratorScriptSet.Empty;
            }
            return LoadScripts(asset.text, "Narrator/Resources/" + ResourceName + ".txt");
        }

        public void SetScripts(NarratorScriptSet set) => scripts = set ?? NarratorScriptSet.Empty;

        public void SetLedger(LieLedger lieLedger) => ledger = lieLedger ?? new LieLedger();

        // Starts the narration for a freshly built room. Lines still on screen (e.g. the previous room's
        // completed line) finish first.
        public void BeginRoom(LoadedRoom loadedRoom, LoopManager loop, PlayerController playerController,
            RoomIntro intro = RoomIntro.Normal)
        {
            EndRoom(true);
            if (box != null)
            {
                bool finalRoom = loadedRoom != null && loadedRoom.Definition != null && loadedRoom.Definition.IsFinalRoom;
                box.SetLayout(finalRoom ? NarratorBox.Layout.FinalInstruction : NarratorBox.Layout.Box);
                box.Glitch = false;
            }
            var script = loadedRoom != null ? scripts.Get(loadedRoom.Definition?.NarratorId) : null;
            if (script == null) return;

            loaded = loadedRoom;
            room = new RoomNarration(script, queue, ledger);
            controller = loop != null ? loop.Controller : null;
            player = playerController;

            if (controller != null) controller.LoopEnded += OnLoopEnded;
            if (player != null) player.Died += OnPlayerDied;
            foreach (var exit in loaded.Exits)
            {
                if (exit == null || !exit.IsFake) continue;
                exit.EchoVanished += OnEchoVanished;
                exit.PlayerVanished += OnPlayerVanished;
            }
            foreach (var button in loaded.CloseButtons)
            {
                if (button == null) continue;
                button.EchoTouched += OnCloseButtonEcho;
                button.PlayerTouched += OnCloseButtonPlayer;
            }
            foreach (var zone in loaded.Zones)
                if (zone != null) zone.PlayerEntered += OnZoneEntered;
            if (loaded.ForgedEchoes != null)
            {
                loaded.ForgedEchoes.SteppedOff += OnForgedSteppedOff;
                loaded.ForgedEchoes.LeftPlateCovered += OnForgedPlateCovered;
            }
            if (probe == null) probe = gameObject.AddComponent<LieProbe>();
            probe.Bind(room, loaded, controller, loop != null ? loop.EchoSpawner : null);

            room.Begin(intro);
        }

        // The skip key (Enter / Numpad Enter / gamepad East, decision 2026-12-30 Q42): the line on screen goes
        // away and the next queued one starts. False if nothing was on screen.
        public bool SkipLine() => queue.Skip();

        // Outside a room (the challenge summary): speaks script `scriptId`'s lines for `e` in the bottom box.
        // False if the script has none.
        public bool Speak(string scriptId, NarratorEvent e)
        {
            var script = scripts.Get(scriptId);
            var lines = script != null ? script.Reactive(e) : null;
            if (lines == null || lines.Count == 0) return false;
            if (box != null)
            {
                box.SetLayout(NarratorBox.Layout.Box);
                box.Glitch = false;
            }
            for (int i = 0; i < lines.Count; i++) queue.Enqueue(lines[i]);
            return true;
        }

        // Stops listening to the room. keepCurrentLine: the line on screen finishes (room switch after the
        // room-completed line); otherwise the box is cleared too (restart, quit, end of demo).
        public void EndRoom(bool keepCurrentLine)
        {
            if (keepCurrentLine) queue.ClearPending();
            else queue.ClearAll();
            if (room == null) return;

            if (probe != null) probe.Unbind();
            if (controller != null) controller.LoopEnded -= OnLoopEnded;
            if (player != null) player.Died -= OnPlayerDied;
            if (loaded != null)
            {
                foreach (var exit in loaded.Exits)
                {
                    if (exit == null) continue;
                    exit.EchoVanished -= OnEchoVanished;
                    exit.PlayerVanished -= OnPlayerVanished;
                }
                foreach (var button in loaded.CloseButtons)
                {
                    if (button == null) continue;
                    button.EchoTouched -= OnCloseButtonEcho;
                    button.PlayerTouched -= OnCloseButtonPlayer;
                }
                foreach (var zone in loaded.Zones)
                    if (zone != null) zone.PlayerEntered -= OnZoneEntered;
                if (loaded.ForgedEchoes != null)
                {
                    loaded.ForgedEchoes.SteppedOff -= OnForgedSteppedOff;
                    loaded.ForgedEchoes.LeftPlateCovered -= OnForgedPlateCovered;
                }
            }
            room = null;
            loaded = null;
            controller = null;
            player = null;
        }

        // The player reached a real exit: the room-completed line replaces whatever is on screen (or the box
        // clears if the room has none), so it can play on while the next room loads. With the exit's legend
        // symbol, that exit's `on exit-<symbol>` lines are spoken instead, if the room has any
        // (RoomNarration.TriggerExit).
        public void RoomCompleted(char exitSymbol = '\0')
        {
            if (room == null) queue.ClearAll();
            else if (exitSymbol == '\0') room.Trigger(NarratorEvent.RoomCompleted, true);
            else room.TriggerExit(exitSymbol);
        }

        // Speaks a room event's lines (once per visit), e.g. the final room's events. False if the room has no
        // script or the event already fired.
        public bool Trigger(NarratorEvent e, bool interrupt = false) => room != null && room.Trigger(e, interrupt);

        void OnDestroy() => EndRoom(false);

        // Narrator time: the game's scaled time (it stops while paused) without fast-forward's speed-up: lines
        // always type and hold at normal speed (decision 2026-12-30). GameManager sets Pace to 1 / FastForward.Speed
        // while fast-forward is on. The typewriter blips (GameSfx) follow the same time.
        public float Pace { get; set; } = 1f;
        public float DeltaTime => Time.deltaTime * Pace;

        void Update()
        {
            queue.Tick(DeltaTime);
            if (box != null) box.Show(queue);
        }

        // Nothing more is queued after the room-completed line.
        bool Completed => room.HasFired(NarratorEvent.RoomCompleted);

        void FixedUpdate()
        {
            if (room != null && player != null && player.IsOnEcho && !Completed) room.Trigger(NarratorEvent.PlayerOnEcho);
        }

        void OnZoneEntered(Zone zone)
        {
            if (room != null && !Completed) room.TriggerZone(zone.Symbol);
        }

        void OnLoopEnded(LoopEndReason reason, bool echoCreated)
        {
            if (room == null || !echoCreated) return;
            room.Trigger(NarratorEvent.FirstEcho);
            if (controller.MaxEchoes > 0 && controller.EchoesUsed >= controller.MaxEchoes)
                room.Trigger(NarratorEvent.LoopLimit);
        }

        void OnPlayerDied() => room?.Trigger(NarratorEvent.FirstDeath);

        void OnEchoVanished(Echo echo)
        {
            if (room == null) return;
            room.EchoTouched(LieSubjects.FakeExit);
            room.Trigger(NarratorEvent.FakeExitEcho);
        }

        void OnPlayerVanished() => room?.Trigger(NarratorEvent.FakeExitPlayer);

        void OnCloseButtonEcho(Echo echo) => room?.EchoTouched(LieSubjects.CloseButton);

        void OnCloseButtonPlayer() => room?.Trigger(NarratorEvent.CloseButton);

        void OnForgedSteppedOff(Echo echo, PressurePlate plate) => room?.Trigger(NarratorEvent.ForgedSteppedOff);

        void OnForgedPlateCovered(Echo forged, PressurePlate plate, Echo other) => room?.EchoTouched(LieSubjects.ForgedPlate);
    }
}
