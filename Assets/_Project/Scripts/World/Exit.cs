using System;
using Echoes.Core;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Style;
using Echoes.UI;
using UnityEngine;

namespace Echoes.World
{
    // Real exit: RoomCompleted when the live PLAYER enters (echoes do nothing).
    // Fake exit (room 2-3, decision 2026-12-14): looks identical. Whoever enters it vanishes:
    //  - an echo is removed for the rest of the loop with the same effect as dying (Echo.Kill: it stops
    //    counting as a body at once, dissolves and leaves the "X"); EchoVanished(echo).
    //  - the player: PlayerVanished, then the loop ends (LoopEndReason.Manual, not a death) without completing
    //    the room; the player is back at the spawn at the next loop start. The recording still becomes an echo
    //    if the limit allows, and that echo replays the entry and vanishes too.
    // FakeExitEntered(body) is raised first for either.
    //
    // Built in code by the room loader: Build(size, isFake) with the transform at the rect center; the game
    // binds fake exits to the loop (Bind) so the player's entry can end it.
    public sealed class Exit : MonoBehaviour
    {
        BoxCollider2D trigger;
        LoopManager loop;

        public bool IsFake { get; private set; }
        public bool IsBuilt => trigger != null;
        public LoopManager Loop => loop;

        public event Action RoomCompleted;
        public event Action<Rigidbody2D> FakeExitEntered;
        public event Action<Echo> EchoVanished;
        public event Action PlayerVanished;

        public void Build(Vector2 size, bool isFake)
        {
            if (IsBuilt) return;
            IsFake = isFake;
            gameObject.layer = Layers.Trigger;
            trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;

            BuildVisual(transform, size);
        }

        public const string SignText = "EXIT";
        public const int SignFontSize = 16;

        // Concept doorway: 4 px white frame on the left, top and right, "EXIT" centered inside. Real and fake
        // exits are built by this one method from the size only, so they can never look different.
        static void BuildVisual(Transform parent, Vector2 size)
        {
            var go = new GameObject("Visual") { layer = Layers.Trigger };
            go.transform.SetParent(parent, false);
            WorldSprites.AddFrame(go.transform, size, WorldSprites.ExitFrameUnits, true, Layers.Trigger);
            WorldLabel.Create(go.transform, "Sign", SignText, Vector2.zero, size, SignFontSize,
                UIFactory.HeadingFont, UIFactory.TextColor, TextAnchor.MiddleCenter, layer: Layers.Trigger);
        }

        public void Bind(LoopManager loopManager) => loop = loopManager;

        // Called by OnTriggerEnter2D; public so tests can drive it without a physics step.
        public void Enter(Collider2D other)
        {
            if (!WorldBodies.TryGetLive(other, out var body, out var echo, out var player)) return;
            if (!IsFake)
            {
                if (player != null) RoomCompleted?.Invoke();
                return;
            }

            FakeExitEntered?.Invoke(body);
            if (echo != null)
            {
                echo.Kill(EchoDeathCause.FakeExit);
                EchoVanished?.Invoke(echo);
            }
            else
            {
                PlayerVanished?.Invoke();
                if (loop != null) loop.EndLoop(LoopEndReason.Manual);
            }
        }

        void OnTriggerEnter2D(Collider2D other) => Enter(other);
    }
}
