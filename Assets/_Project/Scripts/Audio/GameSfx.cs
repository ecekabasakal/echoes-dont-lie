using System;
using System.Collections.Generic;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using Echoes.World;
using UnityEngine;

namespace Echoes.Audio
{
    // Plays every game sound (SfxLibrary). One persistent object (Ensure), so a menu confirm that loads another
    // scene is still heard. Bound by GameManager:
    //   Bind (once per Game scene)
    //     PlayerController.Jumped                       -> Jump
    //     player steps (FallSoundRule, FixedUpdate)      -> Fall ("whoops"), Land
    //     PlayerController.Died                         -> Death
    //     LoopController.LoopEnded                      -> LoopEnd / LoopEndEcho (timer or R), EchoCreated
    //                                                      (a death or the fake exit ended it and an echo was made)
    //     Echo.Died by cause                            -> EchoDied (hazard), EchoGlitch (closed door)
    //     NarratorQueue.LineStarted                     -> LineCue (the typewriter blips wait for it)
    //     NarratorQueue typewriter (BlipCadence)        -> Blip
    //   BindRoom (every room load)
    //     PressurePlate.ActiveChanged                   -> PlateOn / PlateOff (an echo's at EchoVolume)
    //     Door.OpenChanged                              -> DoorOpen / DoorClose
    //     real Exit.RoomCompleted (not the final room)  -> RoomComplete (once per room)
    //     fake Exit.PlayerVanished / EchoVanished       -> FakeExit (the echo's at EchoVolume)
    //     CloseButton.PlayerTouched                     -> Death (it ends the loop like a death)
    //     RoomNarration.LieCaught                       -> LieCaught
    //     a room with the crash dialog loads            -> FakeCrash
    //   BindFinal: FinalChoice.Obeyed / Disobeyed       -> EndingObey / EndingDisobey
    //   MenuView / MenuEntry (PlayUi)                   -> UiMove, UiConfirm
    // Sound only: nothing here changes gameplay, and it is all outside the recording.
    //
    // Clips are made once with AudioClip.Create from float PCM (non-streaming, so WebGL can play them). At most
    // VoiceCount sounds play at once: a sound restarts its own voice if it is still playing, else takes a free
    // voice, else the voice of the least important playing sound (SfxCue.Priority), else it is skipped. Each
    // sound has a repeat guard (SfxCue.MinInterval), so many plates or doors switching together never stack.
    // Nothing allocates per frame. Pitch (fast-forward) plays every new sound faster and higher.
    // WebGL: the browser keeps audio locked until the first click / key; sounds before that are lost silently.
    // Editor and development builds log "[Sfx] <name>" for every sound played (browser console check).
    [DefaultExecutionOrder(200)] // FixedUpdate after the player and the platform carry: reads the step's result
    public sealed class GameSfx : MonoBehaviour
    {
        public const int VoiceCount = 6;
        public const float LineCueQuietSeconds = 0.1f; // the line cue's length: blips start after it

        static readonly int SoundCount = Enum.GetValues(typeof(SfxSound)).Length;

        // The one in use (Ensure, or the first built in tests); UI sounds go here.
        public static GameSfx Current { get; private set; }

        AudioClip[] clips;
        AudioClip[] blips;
        readonly AudioSource[] voices = new AudioSource[VoiceCount];
        readonly int[] voiceSound = new int[VoiceCount];
        readonly float[] voiceEnd = new float[VoiceCount];
        float[] lastPlayed;
        int[] playCounts;
        int[] lastVoice;
        string[] traceNames;
        bool built;

        readonly BlipCadence cadence = new BlipCadence();
        readonly FallSoundRule fall = new FallSoundRule();
        readonly List<Echo> watchedEchoes = new List<Echo>(8);
        PlayerController player;
        LoopManager loop;
        NarratorDirector narrator;
        NarratorQueue queue;
        LoadedRoom room;
        RoomNarration narration;
        FinalChoice choice;
        bool roomCompletePlayed;
        bool playerVanishedThisLoop;

        // Playback speed and pitch of every sound started from now on (fast-forward: faster and higher; the clips'
        // peaks, and so the MaxPeak mix, are unchanged). Unbind sets it back to 1.
        public float Pitch
        {
            get => pitch;
            set => pitch = Mathf.Max(0.1f, value);
        }
        float pitch = 1f;

        // Tests: a fixed clock instead of Time.unscaledTime.
        public Func<float> Clock { get; set; }

        // Tests and the dev trace: how often each sound has played, and the last one.
        public int PlayCount(SfxSound sound) { EnsureBuilt(); return playCounts[(int)sound]; }
        public SfxSound? LastPlayed { get; private set; }
        public float LastVolume { get; private set; }
        public int TotalPlays { get; private set; }
        public AudioSource VoiceOf(SfxSound sound) { EnsureBuilt(); int v = lastVoice[(int)sound]; return v >= 0 ? voices[v] : null; }
        public IReadOnlyList<AudioSource> Voices { get { EnsureBuilt(); return voices; } }
        public AudioClip ClipFor(SfxSound sound, int blipVariant = 0)
        {
            EnsureBuilt();
            return sound == SfxSound.Blip ? blips[blipVariant] : clips[(int)sound];
        }

        // The persistent player (play mode: survives scene loads). Created on first use.
        public static GameSfx Ensure()
        {
            if (Current != null) return Current;
            var go = new GameObject("Sfx");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            var sfx = go.AddComponent<GameSfx>();
            sfx.EnsureBuilt();
            return sfx;
        }

        // Menus: plays on the current player, if there is one.
        public static void PlayUi(SfxSound sound)
        {
            if (Current != null) Current.Play(sound);
        }

        void Awake() => EnsureBuilt();

        // Awake does not run in EditMode tests, so every entry point builds too.
        void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (Current == null) Current = this;

            clips = new AudioClip[SoundCount];
            lastPlayed = new float[SoundCount];
            playCounts = new int[SoundCount];
            lastVoice = new int[SoundCount];
            traceNames = new string[SoundCount];
            for (int i = 0; i < SoundCount; i++)
            {
                string soundName = ((SfxSound)i).ToString();
                traceNames[i] = "[Sfx] " + soundName;
                lastPlayed[i] = float.NegativeInfinity;
                lastVoice[i] = -1;
                if (i != (int)SfxSound.Blip) clips[i] = CreateClip("sfx_" + soundName, SfxSynth.Render(SfxLibrary.Cues[i].Notes));
            }
            blips = new AudioClip[SfxLibrary.BlipRatios.Length];
            for (int i = 0; i < blips.Length; i++) blips[i] = CreateClip("sfx_blip_" + i, SfxSynth.Render(SfxLibrary.BlipVariant(i)));
            clips[(int)SfxSound.Blip] = blips[0];

            for (int v = 0; v < VoiceCount; v++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                voices[v] = source;
                voiceSound[v] = -1;
                voiceEnd[v] = float.NegativeInfinity;
            }

            // The generated scenes have no AudioListener on the camera; without one nothing is heard.
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        static AudioClip CreateClip(string clipName, float[] data)
        {
            var clip = AudioClip.Create(clipName, data.Length, 1, SfxSynth.SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- binding ----------

        public void Bind(PlayerController playerController, LoopManager loopManager, NarratorDirector narratorDirector)
        {
            EnsureBuilt();
            Unbind();
            player = playerController;
            loop = loopManager;
            narrator = narratorDirector;
            queue = narrator != null ? narrator.Queue : null;
            if (player != null)
            {
                player.Jumped += OnJumped;
                player.Died += OnPlayerDied;
            }
            if (loop != null)
            {
                loop.Controller.LoopEnded += OnLoopEnded;
                loop.Controller.LoopStarted += OnLoopStarted; // after LoopManager's own handler synced the echoes
            }
            if (queue != null) queue.LineStarted += OnLineStarted;
            WatchEchoes();
        }

        public void Unbind()
        {
            UnbindRoom();
            if (player != null)
            {
                player.Jumped -= OnJumped;
                player.Died -= OnPlayerDied;
            }
            if (loop != null)
            {
                loop.Controller.LoopEnded -= OnLoopEnded;
                loop.Controller.LoopStarted -= OnLoopStarted;
            }
            if (queue != null) queue.LineStarted -= OnLineStarted;
            for (int i = 0; i < watchedEchoes.Count; i++)
                if (watchedEchoes[i] != null) watchedEchoes[i].Died -= OnEchoDied;
            watchedEchoes.Clear();
            player = null;
            loop = null;
            narrator = null;
            queue = null;
            cadence.Reset();
            fall.Reset();
            pitch = 1f;
        }

        // A freshly built room (after its narration began). narration may be null (no script).
        public void BindRoom(LoadedRoom loadedRoom, RoomNarration roomNarration)
        {
            EnsureBuilt();
            UnbindRoom();
            room = loadedRoom;
            narration = roomNarration;
            roomCompletePlayed = false;
            playerVanishedThisLoop = false;
            fall.Reset();
            if (narration != null) narration.LieCaught += OnLieCaught;
            if (room == null) return;

            bool finalRoom = room.Definition != null && room.Definition.IsFinalRoom;
            foreach (var plate in room.Plates) if (plate != null) plate.ActiveChanged += OnPlateChanged;
            foreach (var door in room.Doors) if (door != null) door.OpenChanged += OnDoorChanged;
            foreach (var exit in room.Exits)
            {
                if (exit == null) continue;
                if (exit.IsFake)
                {
                    exit.PlayerVanished += OnPlayerVanished;
                    exit.EchoVanished += OnEchoVanished;
                }
                else if (!finalRoom) exit.RoomCompleted += OnRoomCompleted;
            }
            foreach (var button in room.CloseButtons) if (button != null) button.PlayerTouched += OnCloseGame;

            if (room.DialogBlocks.Count > 0 || room.CloseButtons.Count > 0) Play(SfxSound.FakeCrash);
        }

        public void UnbindRoom()
        {
            if (narration != null) narration.LieCaught -= OnLieCaught;
            narration = null;
            if (choice != null)
            {
                choice.Obeyed -= OnObeyed;
                choice.Disobeyed -= OnDisobeyed;
                choice = null;
            }
            if (room == null) return;
            foreach (var plate in room.Plates) if (plate != null) plate.ActiveChanged -= OnPlateChanged;
            foreach (var door in room.Doors) if (door != null) door.OpenChanged -= OnDoorChanged;
            foreach (var exit in room.Exits)
            {
                if (exit == null) continue;
                exit.PlayerVanished -= OnPlayerVanished;
                exit.EchoVanished -= OnEchoVanished;
                exit.RoomCompleted -= OnRoomCompleted;
            }
            foreach (var button in room.CloseButtons) if (button != null) button.PlayerTouched -= OnCloseGame;
            room = null;
        }

        // The final room's choice (after BindRoom for that room).
        public void BindFinal(FinalChoice finalChoice)
        {
            EnsureBuilt();
            if (choice != null)
            {
                choice.Obeyed -= OnObeyed;
                choice.Disobeyed -= OnDisobeyed;
            }
            choice = finalChoice;
            if (choice == null) return;
            choice.Obeyed += OnObeyed;
            choice.Disobeyed += OnDisobeyed;
        }

        void OnDestroy()
        {
            Unbind();
            if (Current == this) Current = null;
            if (clips != null) foreach (var clip in clips) if (clip != null) Destroy(clip); // blips[0] is in clips too
            if (blips != null) for (int i = 1; i < blips.Length; i++) if (blips[i] != null) Destroy(blips[i]);
        }

        // Echoes are pooled and only ever added: active echo i is always the same object, so subscribing to
        // the new ones each loop covers them all.
        void WatchEchoes()
        {
            var spawner = loop != null ? loop.EchoSpawner : null;
            if (spawner == null) return;
            while (watchedEchoes.Count < spawner.ActiveCount)
            {
                var echo = spawner.GetActive(watchedEchoes.Count);
                echo.Died += OnEchoDied;
                watchedEchoes.Add(echo);
            }
        }

        // ---------- events ----------

        void OnJumped() => Play(SfxSound.Jump);

        void OnPlayerDied()
        {
            fall.Reset();
            Play(SfxSound.Death);
        }

        void OnCloseGame() => Play(SfxSound.Death);

        void OnLoopStarted()
        {
            playerVanishedThisLoop = false;
            fall.Reset();
            WatchEchoes();
        }

        // The timer or R: the rewind, with the chime when the attempt became an echo (one clip, so they never
        // clash). A death or the fake exit already made their own sound: only the chime is added.
        void OnLoopEnded(LoopEndReason reason, bool echoCreated)
        {
            if (reason == LoopEndReason.Death || playerVanishedThisLoop)
            {
                if (echoCreated) Play(SfxSound.EchoCreated);
                return;
            }
            Play(echoCreated ? SfxSound.LoopEndEcho : SfxSound.LoopEnd);
        }

        void OnEchoDied(Echo echo)
        {
            switch (echo.DeathCause)
            {
                case EchoDeathCause.Hazard: Play(SfxSound.EchoDied); break;
                case EchoDeathCause.ClosedDoor: Play(SfxSound.EchoGlitch); break;
                // FakeExit: OnEchoVanished plays the vanish.
            }
        }

        void OnPlateChanged(PressurePlate plate, bool active, bool byPlayer) =>
            Play(active ? SfxSound.PlateOn : SfxSound.PlateOff, byPlayer ? 1f : SfxLibrary.EchoVolume);

        void OnDoorChanged(Door door, bool open) => Play(open ? SfxSound.DoorOpen : SfxSound.DoorClose);

        void OnRoomCompleted()
        {
            if (roomCompletePlayed) return;
            roomCompletePlayed = true;
            Play(SfxSound.RoomComplete);
        }

        void OnPlayerVanished()
        {
            playerVanishedThisLoop = true;
            Play(SfxSound.FakeExit);
        }

        void OnEchoVanished(Echo echo) => Play(SfxSound.FakeExit, SfxLibrary.EchoVolume);

        void OnLieCaught(NarratorLine line, int index) => Play(SfxSound.LieCaught);

        void OnObeyed() => Play(SfxSound.EndingObey);
        void OnDisobeyed() => Play(SfxSound.EndingDisobey);

        void OnLineStarted(NarratorLine line)
        {
            Play(SfxSound.LineCue);
            cadence.Quiet(LineCueQuietSeconds);
        }

        // One player step for the whoops / landing rule; FixedUpdate feeds it, tests call it directly.
        public void StepPlayer(bool grounded, float y, bool jumpedThisStep)
        {
            switch (fall.Step(grounded, y, jumpedThisStep))
            {
                case FallSoundRule.Cue.Whoops: Play(SfxSound.Fall); break;
                case FallSoundRule.Cue.Land: Play(SfxSound.Land); break;
            }
        }

        void FixedUpdate()
        {
            if (player == null || !player.isActiveAndEnabled || player.IsDead) return;
            StepPlayer(player.IsGrounded, player.Position.y, player.JumpedThisStep);
        }

        // After NarratorDirector.Update has advanced the typewriter this frame.
        void LateUpdate()
        {
            var line = queue != null ? queue.Current : null;
            if (cadence.Update(line != null ? line.Text : null, queue != null ? queue.VisibleChars : 0, narrator != null ? narrator.DeltaTime : Time.deltaTime, out int variant))
                Play(SfxSound.Blip, 1f, variant);
        }

        // ---------- playing ----------

        // Plays a sound now (subject to its repeat guard and the voice limit). False if it was skipped.
        public bool Play(SfxSound sound) => Play(sound, 1f, 0);

        public bool Play(SfxSound sound, float volume, int blipVariant = 0)
        {
            EnsureBuilt();
            int i = (int)sound;
            var cue = SfxLibrary.Cues[i];
            float now = Clock != null ? Clock() : Time.unscaledTime;
            if (now - lastPlayed[i] < cue.MinInterval) return false;

            int v = PickVoice(i, cue.Priority, now);
            if (v < 0) return false;
            lastPlayed[i] = now;

            var clip = sound == SfxSound.Blip ? blips[blipVariant] : clips[i];
            var source = voices[v];
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.Play();
            voiceSound[v] = i;
            voiceEnd[v] = now + clip.length / pitch;
            lastVoice[i] = v;
            playCounts[i]++;
            TotalPlays++;
            LastPlayed = sound;
            LastVolume = volume;
#if UNITY_EDITOR || DEBUG
            Debug.Log(traceNames[i]);
#endif
            return true;
        }

        // The sound's own voice if it is still playing; else a free voice; else the least important playing
        // voice (ties: the one ending first) if it is not more important than this sound; else none.
        int PickVoice(int sound, int priority, float now)
        {
            int free = -1, steal = -1;
            for (int v = 0; v < VoiceCount; v++)
            {
                bool busy = voiceEnd[v] > now;
                if (busy && voiceSound[v] == sound) return v;
                if (!busy)
                {
                    if (free < 0) free = v;
                    continue;
                }
                if (steal < 0) { steal = v; continue; }
                int p = SfxLibrary.Cues[voiceSound[v]].Priority, ps = SfxLibrary.Cues[voiceSound[steal]].Priority;
                if (p < ps || (p == ps && voiceEnd[v] < voiceEnd[steal])) steal = v;
            }
            if (free >= 0) return free;
            return steal >= 0 && SfxLibrary.Cues[voiceSound[steal]].Priority <= priority ? steal : -1;
        }
    }
}
