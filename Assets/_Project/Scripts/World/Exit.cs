using System;
using Echoes.Core;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Style;
using Echoes.UI;
using UnityEngine;

namespace Echoes.World
{
    // Real exit: PlayerExited(this), then RoomCompleted, when the live PLAYER enters (echoes do nothing). A room
    // may have several real exits, one legend symbol each (Symbol; its id is room id + symbol, ExitsFound).
    // Fake exit (room 2-3, decision 2026-12-14): the same doorway, but its tell light is off (decision
    // 2026-12-29: "same frame, subtle tell"; real exits have it on). Whoever enters it vanishes:
    //  - an echo is removed for the rest of the loop with the same effect as dying (Echo.Kill: it stops
    //    counting as a body at once, dissolves and leaves the "X"); EchoVanished(echo).
    //  - the player: PlayerVanished, then the loop ends (LoopEndReason.Manual, not a death) without completing
    //    the room; the player is back at the spawn at the next loop start. The recording still becomes an echo
    //    if the limit allows, and that echo replays the entry and vanishes too.
    // FakeExitEntered(body) is raised first for either.
    //
    // Built in code by the room loader: Build(size, isFake, symbol) with the transform at the rect center; the game
    // binds fake exits to the loop (Bind) so the player's entry can end it.
    public sealed class Exit : MonoBehaviour
    {
        BoxCollider2D trigger;
        LoopManager loop;

        public bool IsFake { get; private set; }
        public char Symbol { get; private set; }
        public bool TellLit { get; private set; }
        public bool IsBuilt => trigger != null;
        public LoopManager Loop => loop;

        public event Action<Exit> PlayerExited; // the real exit the player left through, before RoomCompleted
        public event Action RoomCompleted;
        public event Action<Rigidbody2D> FakeExitEntered;
        public event Action<Echo> EchoVanished;
        public event Action PlayerVanished;

        public void Build(Vector2 size, bool isFake, char symbol = '\0')
        {
            if (IsBuilt) return;
            IsFake = isFake;
            Symbol = symbol;
            gameObject.layer = Layers.Trigger;
            trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;

            BuildVisual(transform, size);
            TellLit = !isFake;
            BuildTell(transform, size, TellLit);
        }

        public const string SignText = "EXIT";
        public const int SignFontSize = 16;      // Silkscreen, as in the concept (2-tile-wide doorways)
        public const int SignMinFontSize = 8;    // Silkscreen's native size: the smallest crisp one
        public const float SignMarginPx = 3f;    // clear gap between the word and the frame's inner edges

        // The honest tell: a small lamp centred under the doorway's lintel, above the sign. Its housing (a 2 px
        // outline, TellSizePx) is the same on every exit; the inside is filled white (on) on real exits and left
        // empty (off, the room shows through) on the fake one. Sizes in reference px (40 per tile), whole pixels.
        public static readonly Vector2 TellSizePx = new Vector2(12f, 8f);
        public const float TellOutlinePx = 2f;
        public const float TellGapPx = 4f; // between the lintel and the lamp

        static void BuildTell(Transform parent, Vector2 size, bool lit)
        {
            const float px = 1f / WorldSprites.ReferencePixelsPerTile;
            var go = new GameObject("Tell") { layer = Layers.Trigger };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector2(0f,
                size.y * 0.5f - WorldSprites.ExitFrameUnits - (TellGapPx + TellSizePx.y * 0.5f) * px);
            Vector2 housing = TellSizePx * px;
            WorldSprites.AddFrame(go.transform, housing, TellOutlinePx * px, false, Layers.Trigger);
            var light = WorldSprites.AddStrip(go.transform, "Light", Vector2.zero, housing - 2f * TellOutlinePx * px * Vector2.one, Layers.Trigger);
            light.gameObject.SetActive(lit);
        }

        // Concept doorway: 4 px white frame on the left, top and right, "EXIT" centered inside. The word uses the
        // largest crisp Silkscreen size (a multiple of 8, at most SignFontSize) that fits inside the frame with
        // SignMarginPx to spare: 16 px in a 2-tile doorway, 8 px in a 1-tile one. Real and fake exits are built by
        // this one method from the size only; only the tell light (BuildTell) tells them apart.
        static void BuildVisual(Transform parent, Vector2 size)
        {
            var go = new GameObject("Visual") { layer = Layers.Trigger };
            go.transform.SetParent(parent, false);
            WorldSprites.AddFrame(go.transform, size, WorldSprites.ExitFrameUnits, true, Layers.Trigger);
            var sign = WorldLabel.Create(go.transform, "Sign", SignText, Vector2.zero, size, SignFontSize,
                UIFactory.HeadingFont, UIFactory.TextColor, TextAnchor.MiddleCenter, layer: Layers.Trigger);
            // One exact size, never wrapped or best-fit (that shrank to non-multiples of 8 and still overflowed).
            sign.resizeTextForBestFit = false;
            sign.horizontalOverflow = HorizontalWrapMode.Overflow;
            sign.verticalOverflow = VerticalWrapMode.Overflow;
            Vector2 room = SignSpacePx(size);
            for (int fontSize = SignFontSize; fontSize >= SignMinFontSize; fontSize -= 8)
            {
                sign.fontSize = fontSize;
                if (sign.preferredWidth <= room.x && sign.preferredHeight <= room.y) break;
            }
            SnapToPixels(sign);
        }

        // World-space uGUI doesn't pixel-snap: centring an odd-sized word puts its glyphs on half pixels and blurs
        // them. Shift the text by the leftover fraction so the glyph quads start on whole reference pixels (the
        // label's origin, the doorway centre, is on whole pixels: rects are whole tiles).
        static void SnapToPixels(UnityEngine.UI.Text sign)
        {
            var rt = sign.rectTransform;
            rt.anchoredPosition = Vector2.zero;
            if (!RenderedBounds(sign, out var min, out _)) return;
            rt.anchoredPosition = new Vector2(Mathf.Round(min.x) - min.x, Mathf.Round(min.y) - min.y);
        }

        // The glyph quads the sign's own text generator produces for its rect, in the text rect's space (reference
        // px, relative to its pivot), without the rect's offset. False if nothing is drawn.
        public static bool RenderedBounds(UnityEngine.UI.Text sign, out Vector2 min, out Vector2 max)
        {
            var gen = sign.cachedTextGenerator;
            gen.PopulateWithErrors(sign.text, sign.GetGenerationSettings(sign.rectTransform.rect.size), sign.gameObject);
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            var verts = gen.verts;
            int count = Mathf.Min(verts.Count, gen.characterCountVisible * 4);
            float unitsPerPixel = 1f / sign.pixelsPerUnit;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = verts[i].position * unitsPerPixel;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return count > 0;
        }

        // Space the word may use inside a doorway of `size` (world units), in reference px: the frame's inner
        // width and height (no bottom bar) minus SignMarginPx on every side.
        public static Vector2 SignSpacePx(Vector2 size)
        {
            float ppu = WorldLabel.PixelsPerUnit, frame = WorldSprites.ExitFrameUnits * ppu;
            return new Vector2(size.x * ppu - 2f * (frame + SignMarginPx), size.y * ppu - frame - 2f * SignMarginPx);
        }

        public void Bind(LoopManager loopManager) => loop = loopManager;

        // Called by OnTriggerEnter2D; public so tests can drive it without a physics step.
        public void Enter(Collider2D other)
        {
            if (!WorldBodies.TryGetLive(other, out var body, out var echo, out var player)) return;
            if (!IsFake)
            {
                if (player == null) return;
                PlayerExited?.Invoke(this);
                RoomCompleted?.Invoke();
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
