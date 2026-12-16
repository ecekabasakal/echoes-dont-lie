using System.Collections.Generic;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Audio
{
    // The game's four generated sounds (DECISIONS Q16).
    public enum SfxSound { Jump, EchoCreated, Death, Blip }

    // Plays the four sounds. Added by GameManager and bound to its persistent rig:
    //   PlayerController.Jumped                         -> jump
    //   LoopController.LoopEnded with echoCreated       -> echo created
    //   PlayerController.Died / Echo.Died (each echo)   -> death
    //   NarratorQueue typewriter (BlipCadence)          -> narrator blip
    // Clips are made once with AudioClip.Create from float PCM (non-streaming, so WebGL can play them).
    // Each sound has its own 2D AudioSource (clip + Play), so sounds that start together never share or cut
    // each other's voice: a loop that ends in a death plays the death crunch, then (one step later) the
    // echo chime, while the first-echo line starts its blips. Peaks are levelled (SfxLibrary) so the chime is
    // the loudest and is not buried under the crunch or the blips. Nothing allocates per frame.
    // WebGL: the browser keeps audio locked until the first click / key; sounds before that are lost silently.
    // Editor and development builds log "[Sfx] <name>" for every sound played (browser console check).
    public sealed class GameSfx : MonoBehaviour
    {
        // The same sound again within this window is skipped (e.g. several echoes dying on one step), so
        // copies never stack. Each sound has its own window: a death never blocks the echo chime.
        public const float RepeatGuardSeconds = 0.05f;

        const int SoundCount = 4;
        static readonly string[] TraceNames = { "[Sfx] jump", "[Sfx] echo created", "[Sfx] death", "[Sfx] narrator blip" };

        readonly AudioClip[] clips = new AudioClip[SoundCount]; // Blip slot unused: blips has the variants
        readonly AudioSource[] sources = new AudioSource[SoundCount];
        readonly float[] lastPlayed = new float[SoundCount];
        readonly int[] playCounts = new int[SoundCount];
        AudioClip[] blips;
        bool built;

        readonly BlipCadence cadence = new BlipCadence();
        readonly List<Echo> watchedEchoes = new List<Echo>(8);
        PlayerController player;
        LoopManager loop;
        NarratorDirector narrator;

        // Tests and the dev trace: how often each sound has played, and the last one.
        public int PlayCount(SfxSound sound) => playCounts[(int)sound];
        public SfxSound? LastPlayed { get; private set; }
        public AudioSource SourceFor(SfxSound sound) { EnsureBuilt(); return sources[(int)sound]; }
        public AudioClip ClipFor(SfxSound sound, int blipVariant = 0)
        {
            EnsureBuilt();
            return sound == SfxSound.Blip ? blips[blipVariant] : clips[(int)sound];
        }

        void Awake() => EnsureBuilt();

        // Awake does not run in EditMode tests, so Bind builds too.
        void EnsureBuilt()
        {
            if (built) return;
            built = true;
            clips[(int)SfxSound.Jump] = CreateClip("sfx_jump", SfxLibrary.Jump);
            clips[(int)SfxSound.EchoCreated] = CreateClip("sfx_echo_created", SfxLibrary.EchoCreated);
            clips[(int)SfxSound.Death] = CreateClip("sfx_death", SfxLibrary.Death);
            blips = new AudioClip[SfxLibrary.BlipRatios.Length];
            for (int i = 0; i < blips.Length; i++) blips[i] = CreateClip("sfx_blip_" + i, SfxLibrary.BlipVariant(i));
            for (int i = 0; i < SoundCount; i++)
            {
                lastPlayed[i] = float.NegativeInfinity;
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.clip = clips[i];
                sources[i] = source;
            }

            // The generated scenes have no AudioListener on the camera; without one nothing is heard.
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        static AudioClip CreateClip(string clipName, in SfxParams p)
        {
            float[] data = SfxSynth.Render(p);
            var clip = AudioClip.Create(clipName, data.Length, 1, SfxSynth.SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Bind(PlayerController playerController, LoopManager loopManager, NarratorDirector narratorDirector)
        {
            EnsureBuilt();
            Unbind();
            player = playerController;
            loop = loopManager;
            narrator = narratorDirector;
            if (player != null)
            {
                player.Jumped += OnJumped;
                player.Died += OnDied;
            }
            if (loop != null)
            {
                loop.Controller.LoopEnded += OnLoopEnded;
                loop.Controller.LoopStarted += WatchEchoes; // after LoopManager's own handler synced the echoes
            }
            WatchEchoes();
        }

        void Unbind()
        {
            if (player != null)
            {
                player.Jumped -= OnJumped;
                player.Died -= OnDied;
            }
            if (loop != null)
            {
                loop.Controller.LoopEnded -= OnLoopEnded;
                loop.Controller.LoopStarted -= WatchEchoes;
            }
            for (int i = 0; i < watchedEchoes.Count; i++)
                if (watchedEchoes[i] != null) watchedEchoes[i].Died -= OnEchoDied;
            watchedEchoes.Clear();
            player = null;
            loop = null;
            narrator = null;
            cadence.Reset();
        }

        void OnDestroy()
        {
            Unbind();
            foreach (var clip in clips) if (clip != null) Destroy(clip);
            if (blips != null) foreach (var clip in blips) if (clip != null) Destroy(clip);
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

        void OnJumped() => Play(SfxSound.Jump);
        void OnDied() => Play(SfxSound.Death);
        void OnEchoDied(Echo _) => Play(SfxSound.Death);

        void OnLoopEnded(LoopEndReason reason, bool echoCreated)
        {
            if (echoCreated) Play(SfxSound.EchoCreated);
        }

        // Plays a sound now (subject to the repeat guard). Blips play their first variant; the typewriter
        // picks variants itself.
        public void Play(SfxSound sound) => Play(sound, 0);

        void Play(SfxSound sound, int blipVariant)
        {
            EnsureBuilt();
            int i = (int)sound;
            float now = Time.unscaledTime;
            if (now - lastPlayed[i] < RepeatGuardSeconds) return;
            lastPlayed[i] = now;

            var source = sources[i];
            if (sound == SfxSound.Blip) source.clip = blips[blipVariant];
            source.Play(); // restarts this sound's own voice; other sounds keep playing
            playCounts[i]++;
            LastPlayed = sound;
#if UNITY_EDITOR || DEBUG
            Debug.Log(TraceNames[i]);
#endif
        }

        // After NarratorDirector.Update has advanced the typewriter this frame.
        void LateUpdate()
        {
            var queue = narrator != null ? narrator.Queue : null;
            var line = queue != null ? queue.Current : null;
            if (cadence.Update(line != null ? line.Text : null, queue != null ? queue.VisibleChars : 0, Time.deltaTime, out int variant))
                Play(SfxSound.Blip, variant);
        }
    }
}
