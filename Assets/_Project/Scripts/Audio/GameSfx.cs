using System.Collections.Generic;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Player;
using Echoes.Recording;
using UnityEngine;

namespace Echoes.Audio
{
    // Plays the game's four generated sounds (DECISIONS Q16). Added by GameManager and bound to its
    // persistent rig:
    //   PlayerController.Jumped                         -> jump
    //   LoopController.LoopEnded with echoCreated       -> echo created
    //   PlayerController.Died / Echo.Died (each echo)   -> death
    //   NarratorQueue typewriter (BlipCadence)          -> narrator blip
    // Clips are made once in Awake with AudioClip.Create from float PCM (non-streaming, so WebGL can play
    // them). One 2D AudioSource plays everything with PlayOneShot; nothing allocates per frame. Until the
    // browser unlocks audio (first user gesture) WebGL plays nothing, without errors.
    public sealed class GameSfx : MonoBehaviour
    {
        // The same sound again within this window is skipped (e.g. several echoes dying on one step), so
        // overlapping copies never stack towards clipping.
        public const float RepeatGuardSeconds = 0.05f;

        enum Sound { Jump, EchoCreated, Death, Count }

        readonly AudioClip[] clips = new AudioClip[(int)Sound.Count];
        readonly float[] lastPlayed = new float[(int)Sound.Count];
        AudioClip[] blips;
        AudioSource source;

        readonly BlipCadence cadence = new BlipCadence();
        readonly List<Echo> watchedEchoes = new List<Echo>(8);
        PlayerController player;
        LoopManager loop;
        NarratorDirector narrator;

        void Awake()
        {
            clips[(int)Sound.Jump] = CreateClip("sfx_jump", SfxLibrary.Jump);
            clips[(int)Sound.EchoCreated] = CreateClip("sfx_echo_created", SfxLibrary.EchoCreated);
            clips[(int)Sound.Death] = CreateClip("sfx_death", SfxLibrary.Death);
            blips = new AudioClip[SfxLibrary.BlipRatios.Length];
            for (int i = 0; i < blips.Length; i++) blips[i] = CreateClip("sfx_blip_" + i, SfxLibrary.BlipVariant(i));
            for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = float.NegativeInfinity;

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;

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

        void OnJumped() => Play(Sound.Jump);
        void OnDied() => Play(Sound.Death);
        void OnEchoDied(Echo _) => Play(Sound.Death);

        void OnLoopEnded(LoopEndReason reason, bool echoCreated)
        {
            if (echoCreated) Play(Sound.EchoCreated);
        }

        void Play(Sound sound)
        {
            float now = Time.unscaledTime;
            if (now - lastPlayed[(int)sound] < RepeatGuardSeconds) return;
            lastPlayed[(int)sound] = now;
            source.PlayOneShot(clips[(int)sound]);
        }

        // After NarratorDirector.Update has advanced the typewriter this frame.
        void LateUpdate()
        {
            var queue = narrator != null ? narrator.Queue : null;
            var line = queue != null ? queue.Current : null;
            if (cadence.Update(line != null ? line.Text : null, queue != null ? queue.VisibleChars : 0, Time.deltaTime, out int variant))
                source.PlayOneShot(blips[variant]);
        }
    }
}
