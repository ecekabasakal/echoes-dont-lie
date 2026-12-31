using System.Collections.Generic;
using System.IO;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Style;
using Echoes.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echoes.Tests.Style
{
    // Room hints (level header 'hint:') sit in open air: clear of every tile and room object, the ceiling pipes
    // and lamp, the HUD and the narrator box, wrapped without anything cut off. Checked for every room in the
    // play order with its own hint, and with a long stand-in hint so a room edited later still has space.
    public class HintLayoutTests
    {
        const string StandInHint = "STAND ON THE PLATE, THEN PRESS R. YOUR ECHO STAYS.";
        const float Eps = 0.01f;

        GameObject root;
        static float cameraPxPerUnit; // from the Game scene's camera (CameraScale), not from HintLayout
        static Vector2 cameraRef;     // the Pixel Perfect Camera's reference resolution

        // The Game scene's camera and Pixel Perfect Camera: 1280x720 reference, 40 px per tile, so a frame pixel
        // maps to 1/40 tile. Its scale is what the world checks below use, independent of HintLayout's mapping.
        [OneTimeSetUp]
        public void CameraScale()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Additive);
            try
            {
                Camera cam = null;
                foreach (var go in scene.GetRootGameObjects())
                    if (cam == null) cam = go.GetComponentInChildren<Camera>();
                Assert.IsNotNull(cam, "Game scene camera");
                Assert.IsTrue(cam.orthographic);
                var ppc = cam.GetComponent<PixelPerfectCamera>();
                Assert.IsNotNull(ppc, "pixel-perfect camera");
                Assert.AreEqual((int)UIFactory.ReferenceWidth, ppc.refResolutionX);
                Assert.AreEqual((int)UIFactory.ReferenceHeight, ppc.refResolutionY);
                Assert.AreEqual(PixelPerfectCamera.CropFrame.StretchFill, ppc.cropFrame, "16:9 view, letterboxed like the UI frame");
                cameraPxPerUnit = ppc.refResolutionY / (2f * cam.orthographicSize);
                cameraRef = new Vector2(ppc.refResolutionX, ppc.refResolutionY);
                Assert.AreEqual(ppc.assetsPPU, cameraPxPerUnit, 1e-4f, "scene ortho size matches the pixel-perfect PPU");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [SetUp]
        public void SetUp() => root = new GameObject("HintLayoutTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static string DataPath(string relative) => Path.Combine(Application.dataPath, "_Project/Data", relative);

        static IEnumerable<string> RoomIds() =>
            RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt")));

        static LevelDefinition Load(string id)
        {
            var r = LevelParser.Parse(File.ReadAllText(DataPath("Levels/" + id + ".txt")), id);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        [TestCaseSource(nameof(RoomIds))]
        public void RoomHint_SitsInOpenAir_AndFits(string id)
        {
            var def = Load(id);
            if (def.IsFinalRoom) return; // the final room hides the HUD: no hint
            var hud = CreateHud(def);
            hud.SetRoom(def);
            if (def.Hints.Count == 0)
            {
                Assert.IsFalse(hud.HintVisible);
                return;
            }
            AssertHintPlaced(def, hud, def.Hints);
        }

        [TestCaseSource(nameof(RoomIds))]
        public void LongStandInHint_AlsoFits(string id)
        {
            var def = Load(id);
            if (def.IsFinalRoom) return; // the final room hides the HUD: no hint
            def.Hints.Clear();
            def.Hints.Add(StandInHint);
            var hud = CreateHud(def);
            hud.SetRoom(def);
            AssertHintPlaced(def, hud, def.Hints);
        }

        [Test]
        public void NarrowRoom_WrapsOntoMoreLines_StillClear()
        {
            var r = LevelParser.Parse(
                "id: t\ntitle: T\nhint: " + StandInHint + "\nhint: SECOND LINE\n---\n" +
                "##############\n" +
                "#............#\n" +
                "#............#\n" +
                "#............#\n" +
                "#............#\n" +
                "#............#\n" +
                "#............#\n" +
                "#P..........X#\n" +
                "##############\n" +
                "---\nlegend:\n# wall\nP spawn\nX exit\n", "t");
            Assert.IsTrue(r.Success, r.ToString());
            var def = r.Definition;
            var hud = CreateHud(def);
            hud.SetRoom(def);
            AssertHintPlaced(def, hud, def.Hints);
            Assert.GreaterOrEqual(hud.HintPlacement.Lines, 3, "one paragraph wraps, the second starts its own line");
        }

        // Every List<> in LevelDefinition is either avoided by the hint (a room object: ObjectRects places it)
        // or explicitly ignored. A new kind (decor: avoided; zone: ignored) can't slip through unplaced.
        [Test]
        public void EveryLevelObjectList_IsAvoidedOrExplicitlyIgnored()
        {
            var avoided = new List<string>();
            foreach (var f in HintLayout.ObjectListFields()) avoided.Add(f.Name);
            foreach (var f in typeof(LevelDefinition).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                if (HintLayout.ListElementType(f.FieldType) == null) continue;
                bool ignored = System.Array.IndexOf(HintLayout.IgnoredLists, f.Name) >= 0;
                Assert.IsTrue(ignored != avoided.Contains(f.Name), f.Name + " must be avoided or ignored (exactly one)");
            }
            CollectionAssert.IsEmpty(HintLayout.UnplaceableLists(), "avoided lists whose items have no rect or cells");
            foreach (var name in new[] { "Exits", "Plates", "Doors", "Hazards", "MovingPlatforms", "CrackedWalls", "Dialogs", "DialogButtons", "Decors" })
                CollectionAssert.Contains(avoided, name);
            foreach (var name in HintLayout.IgnoredLists)
                CollectionAssert.Contains(new[] { "Spawns", "ForgedEchoes", "Hints", "Zones" }, name, "only things never drawn are ignored");
        }

        // Screen sizes the game is checked at: the 16:9 reference, the web page at other sizes (the page keeps the
        // canvas 16:9), and non-16:9 screens (desktop/editor windows: letterboxed or pillarboxed).
        static readonly Vector2Int[] ScreenSizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(640, 360), // 16:9
            new Vector2Int(1280, 800), new Vector2Int(1024, 768), new Vector2Int(800, 600), new Vector2Int(2560, 1080),
        };

        // No HUD element and not the narrator box ever covers any of a room's tiles (walls included), on screen,
        // at every screen size above. The room goes to the screen through the camera (placed as RoomFraming says,
        // checked in RoomRunTests; scale and 16:9 stretch-fill crop from the Game scene's Pixel Perfect Camera), the
        // UI through the canvas scaler (Expand) and its centred 1280x720 frame. The final room has no HUD and no box.
        [TestCaseSource(nameof(RoomIds))]
        public void RoomTiles_ClearOfHudAndNarratorBox_OnScreen(string id)
        {
            var def = Load(id);
            if (def.IsFinalRoom) return;
            var hud = CreateHud(def);
            var narrator = NarratorBox.Create(root.transform);
            var scaler = hud.GetComponent<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);

            var ui = new List<(string, RectTransform, RectTransform)>();
            foreach (var rt in hud.FixedRects) ui.Add(("HUD " + rt.name, hud.Frame, rt));
            ui.Add(("narrator box", (RectTransform)narrator.Box.parent, narrator.Box));

            var failures = new List<string>();
            foreach (var size in ScreenSizes)
            {
                var room = RoomOnScreen(def, size);
                foreach (var (what, frame, rt) in ui)
                {
                    var r = UiOnScreen(scaler, frame, rt, size);
                    var tolerance = Eps * Mathf.Min(size.x / UIFactory.ReferenceWidth, size.y / UIFactory.ReferenceHeight);
                    if (room.xMin < r.xMax - tolerance && r.xMin < room.xMax - tolerance && room.yMin < r.yMax - tolerance && r.yMin < room.yMax - tolerance)
                        failures.Add($"{size.x}x{size.y}: {what} {r} over the room's tiles {room}");
                }
            }
            Assert.IsEmpty(failures, id + " (" + def.Width + "x" + def.Height + " tiles):\n" + string.Join("\n", failures));
        }

        // Fast-forward's ">>" (UI/FastForwardView) sits clear of every HUD element and of the room's tiles, on
        // screen at every size above, and its text fits its rect (so the rect check covers the glyphs).
        [TestCaseSource(nameof(RoomIds))]
        public void FastForwardArrows_ClearOfHudAndRoomTiles_OnScreen(string id)
        {
            var def = Load(id);
            if (def.IsFinalRoom) return;
            var hud = CreateHud(def);
            hud.SetRoom(def);
            Assert.IsEmpty(ArrowsOverlaps(hud, RoomOnScreen, def), id);
        }

        // The widest MEMORIES row (8 slots) still leaves the arrows clear.
        [Test]
        public void FastForwardArrows_ClearOfHud_WithAllSlots()
        {
            var hud = CreateHud(null);
            Assert.AreEqual(HudView.MaxSlots, hud.VisibleSlotCount);
            Assert.IsEmpty(ArrowsOverlaps(hud, null, null));
        }

        List<string> ArrowsOverlaps(HudView hud, System.Func<LevelDefinition, Vector2Int, Rect> roomOnScreen, LevelDefinition def)
        {
            var host = new GameObject("FastForward");
            host.transform.SetParent(root.transform, false);
            var ff = FastForwardView.Attach(host, () => true);
            ff.Tick(0f);
            Assert.IsTrue(ff.ArrowsLit);
            var label = ff.ArrowsLabel;
            Assert.AreSame(UIFactory.HeadingFont, label.font);
            Assert.LessOrEqual(label.preferredWidth, ff.ArrowsRect.rect.width + Eps, "arrows text fits its rect");
            Assert.LessOrEqual(label.preferredHeight, ff.ArrowsRect.rect.height + Eps);
            var arrowsFrame = FrameRect(ff.Frame, ff.ArrowsRect);
            Assert.GreaterOrEqual(UIFactory.ReferenceHeight - arrowsFrame.yMin, 0f);
            Assert.LessOrEqual(UIFactory.ReferenceHeight - arrowsFrame.yMin, RoomFraming.BandTop, "inside the HUD band");

            var scaler = hud.GetComponent<CanvasScaler>();
            var ffScaler = ff.Frame.GetComponentInParent<CanvasScaler>();
            var failures = new List<string>();
            foreach (var size in ScreenSizes)
            {
                var arrows = UiOnScreen(ffScaler, ff.Frame, ff.ArrowsRect, size);
                var others = new List<(string, Rect)>();
                foreach (var rt in hud.FixedRects)
                    others.Add(("HUD " + rt.name, UiOnScreen(scaler, hud.Frame, rt, size)));
                if (roomOnScreen != null) others.Add(("room tiles", roomOnScreen(def, size)));
                var tolerance = Eps * Mathf.Min(size.x / UIFactory.ReferenceWidth, size.y / UIFactory.ReferenceHeight);
                foreach (var (what, r) in others)
                    if (arrows.xMin < r.xMax - tolerance && r.xMin < arrows.xMax - tolerance && arrows.yMin < r.yMax - tolerance && r.yMin < arrows.yMax - tolerance)
                        failures.Add($"{size.x}x{size.y}: arrows {arrows} over {what} {r}");
            }
            return failures;
        }

        // Challenge mode's run time (UI/RunTimerView) sits in the HUD band clear of every HUD element, the ">>",
        // the narrator box and the room's tiles, on screen at every size above, with its widest text inside its rects.
        [TestCaseSource(nameof(RoomIds))]
        public void RunTimer_ClearOfHudArrowsAndRoomTiles_OnScreen(string id)
        {
            var def = Load(id);
            if (def.IsFinalRoom) return; // the HUD (and the run timer with it) is hidden there
            var hud = CreateHud(def);
            hud.SetRoom(def);
            Assert.IsEmpty(RunTimerOverlaps(hud, def), id);
        }

        // The widest MEMORIES row (8 slots) and the arrows showing still leave the run timer clear.
        [Test]
        public void RunTimer_ClearOfHudAndArrows_WithAllSlots()
        {
            var hud = CreateHud(null);
            Assert.AreEqual(HudView.MaxSlots, hud.VisibleSlotCount);
            Assert.IsEmpty(RunTimerOverlaps(hud, null));
        }

        List<string> RunTimerOverlaps(HudView hud, LevelDefinition def)
        {
            var ffHost = new GameObject("FastForward");
            ffHost.transform.SetParent(root.transform, false);
            var ff = FastForwardView.Attach(ffHost, () => true);
            ff.Tick(0f);
            Assert.IsTrue(ff.ArrowsLit);

            var timer = RunTimerView.Attach(root, () => 5999.99f);
            timer.Tick();
            Assert.IsTrue(timer.Visible);
            Assert.AreEqual(RunTimerView.WidestTime, timer.TimeText);
            foreach (var label in new[] { timer.TimeLabel, timer.Label })
            {
                var rt = label.rectTransform;
                Assert.LessOrEqual(label.preferredWidth, rt.rect.width + Eps, label.name + " text fits its rect");
                Assert.LessOrEqual(label.preferredHeight, rt.rect.height + Eps, label.name);
                var f = FrameRect(timer.Frame, rt);
                Assert.GreaterOrEqual(UIFactory.ReferenceHeight - f.yMax, 0f, label.name + " inside the frame");
                Assert.LessOrEqual(UIFactory.ReferenceHeight - f.yMin, RoomFraming.BandTop, label.name + " inside the HUD band");
            }
            // The loop label's text fits its (narrowed) rect even at three-digit loops.
            var loopText = hud.Frame.Find("Loop").GetComponent<Text>();
            loopText.text = "SECONDS / LOOP 999";
            Assert.LessOrEqual(loopText.preferredWidth, loopText.rectTransform.rect.width + Eps, "loop label fits");

            var narrator = NarratorBox.Create(root.transform);
            var scaler = hud.GetComponent<CanvasScaler>();
            var ffScaler = ff.Frame.GetComponentInParent<CanvasScaler>();
            var timerScaler = timer.Frame.GetComponentInParent<CanvasScaler>();
            var narratorScaler = narrator.Box.GetComponentInParent<CanvasScaler>();
            var failures = new List<string>();
            foreach (var size in ScreenSizes)
            {
                var others = new List<(string, Rect)>();
                foreach (var rt in hud.FixedRects)
                    others.Add(("HUD " + rt.name, UiOnScreen(scaler, hud.Frame, rt, size)));
                others.Add(("arrows", UiOnScreen(ffScaler, ff.Frame, ff.ArrowsRect, size)));
                others.Add(("narrator box", UiOnScreen(narratorScaler, (RectTransform)narrator.Box.parent, narrator.Box, size)));
                if (def != null) others.Add(("room tiles", RoomOnScreen(def, size)));
                var tolerance = Eps * Mathf.Min(size.x / UIFactory.ReferenceWidth, size.y / UIFactory.ReferenceHeight);
                foreach (var mine in new[] { timer.TimeRectTransform, timer.LabelRectTransform })
                {
                    var t = UiOnScreen(timerScaler, timer.Frame, mine, size);
                    foreach (var (what, r) in others)
                        if (t.xMin < r.xMax - tolerance && r.xMin < t.xMax - tolerance && t.yMin < r.yMax - tolerance && r.yMin < t.yMax - tolerance)
                            failures.Add($"{size.x}x{size.y}: {mine.name} {t} over {what} {r}");
                }
                var a = UiOnScreen(timerScaler, timer.Frame, timer.TimeRectTransform, size);
                var b = UiOnScreen(timerScaler, timer.Frame, timer.LabelRectTransform, size);
                if (a.xMax > b.xMin + tolerance) failures.Add($"{size.x}x{size.y}: run time {a} runs into its label {b}");
            }
            return failures;
        }

        // The room's tile bounds in screen pixels: Pixel Perfect Camera, stretch-fill crop (the 1280x720 view
        // scaled to fit, centred), camera at RoomFraming.CameraCenter.
        static Rect RoomOnScreen(LevelDefinition def, Vector2Int screen)
        {
            float zoom = Mathf.Min(screen.x / cameraRef.x, screen.y / cameraRef.y);
            var view = new Vector2((screen.x - cameraRef.x * zoom) * 0.5f, (screen.y - cameraRef.y * zoom) * 0.5f);
            Vector2 cam = RoomFraming.CameraCenter(def);
            Vector2 ToScreen(Vector2 world) => view + zoom * ((world - cam) * cameraPxPerUnit + cameraRef * 0.5f);
            return Rect.MinMaxRect(ToScreen(Vector2.zero).x, ToScreen(Vector2.zero).y,
                ToScreen(new Vector2(def.Width, def.Height)).x, ToScreen(new Vector2(def.Width, def.Height)).y);
        }

        // A UI element's rect in screen pixels: Expand scale factor, the canvas filling the screen, the frame
        // placed in it by its own anchors.
        static Rect UiOnScreen(CanvasScaler scaler, RectTransform frame, RectTransform rt, Vector2Int screen)
        {
            var refRes = scaler.referenceResolution;
            float scale = Mathf.Min(screen.x / refRes.x, screen.y / refRes.y);
            var canvas = new Vector2(screen.x / scale, screen.y / scale);
            Vector2 frameMin = Vector2.Scale(canvas, frame.anchorMin) + frame.anchoredPosition - Vector2.Scale(frame.sizeDelta, frame.pivot);
            Assert.AreEqual(frame.anchorMin, frame.anchorMax, "frame has a fixed size");
            var r = FrameRect(frame, rt);
            return new Rect((frameMin + r.position) * scale, r.size * scale);
        }

        [Test]
        public void Wrap_KeepsEveryWord_AndRespectsTheWidth()
        {
            System.Func<string, Vector2> measure = s => new Vector2(s.Length * 10f, 30f);
            string text = HintLayout.Wrap(new[] { "AAAA BBBB CCCC DDDD", "EE" }, 95f, measure, out int lines);
            Assert.AreEqual("AAAA BBBB\nCCCC DDDD\nEE", text);
            Assert.AreEqual(3, lines);
        }

        [Test]
        public void AllInGameUi_IsLaidOutInsideTheReferenceFrame()
        {
            var canvas = UIFactory.CreateCanvas("T", 0, root.transform);
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode, "the 1280x720 frame always fits the screen");

            var hud = CreateHud(null);
            var frameRect = new Rect(0f, 0f, UIFactory.ReferenceWidth, UIFactory.ReferenceHeight);
            foreach (var rt in hud.FixedRects) AssertInside(frameRect, FrameRect(hud.Frame, rt), rt.name);
            var narrator = NarratorBox.Create(root.transform);
            AssertInside(frameRect, FrameRect((RectTransform)narrator.Box.parent, narrator.Box), "narrator box");
        }

        HudView CreateHud(LevelDefinition def)
        {
            var loop = root.AddComponent<LoopManager>();
            loop.StartRoom(new RoomState(15f, def != null ? Mathf.Min(def.MaxEchoes, HudView.MaxSlots) : HudView.MaxSlots, Vector2.zero));
            var hud = HudView.Create(root.transform, loop);
            hud.Refresh();
            return hud;
        }

        void AssertHintPlaced(LevelDefinition def, HudView hud, IReadOnlyList<string> hints)
        {
            Assert.IsTrue(hud.HintVisible, def.Id + ": no space found for the hint");
            var label = hud.HintLabel;
            Assert.AreEqual(HintLayout.FontSize, label.fontSize);
            Assert.AreEqual(TextAnchor.UpperCenter, label.alignment);
            Assert.AreSame(UIFactory.BodyFont, label.font);

            // Nothing dropped or cut off: same words, and the text's own size fits its rect.
            Assert.AreEqual(string.Join(" ", hints).Replace(" ", ""), label.text.Replace("\n", "").Replace(" ", ""), def.Id);
            var frame = FrameRect(hud.Frame, hud.HintRect);
            TestContext.Out.WriteLine($"{def.Id}: hint at {frame} (frame px), {hud.HintPlacement.Lines} line(s): {label.text.Replace('\n', '|')}");
            Assert.LessOrEqual(label.preferredWidth, frame.width + Eps, def.Id + " width");
            Assert.LessOrEqual(label.preferredHeight, frame.height + Eps, def.Id + " height");

            // Screen: clear of the HUD and the narrator box (all in the same 1280x720 frame).
            foreach (var rt in hud.FixedRects)
                AssertApart(frame, FrameRect(hud.Frame, rt), 0f, def.Id + " vs HUD " + rt.name);
            var narrator = NarratorBox.Create(root.transform);
            AssertApart(frame, FrameRect((RectTransform)narrator.Box.parent, narrator.Box), 0f, def.Id + " vs narrator box");

            // World: inside the room, half a tile (a whole tile sideways) from everything solid or interactive.
            // Frame -> world through the camera's position and the Game scene camera's scale.
            Vector2 cam = RoomFraming.CameraCenter(def);
            var world = new Rect(cam.x + (frame.xMin - UIFactory.ReferenceWidth * 0.5f) / cameraPxPerUnit,
                cam.y + (frame.yMin - UIFactory.ReferenceHeight * 0.5f) / cameraPxPerUnit,
                frame.width / cameraPxPerUnit, frame.height / cameraPxPerUnit);
            var room = new Rect(0f, 0f, def.Width, def.Height);
            Assert.IsTrue(world.xMin >= room.xMin && world.xMax <= room.xMax && world.yMin >= room.yMin && world.yMax <= room.yMax,
                def.Id + ": hint outside the room " + world);
            float mx = HintLayout.MarginX / cameraPxPerUnit, my = HintLayout.Margin / cameraPxPerUnit;
            var clear = new Rect(world.xMin - mx, world.yMin - my, world.width + 2f * mx, world.height + 2f * my);
            foreach (var (what, r) in Solids(def)) AssertApart(clear, r, Eps, def.Id + ": hint " + world + " too close to " + what + " " + r);
        }

        // Independent of HintLayout.Obstacles: everything the hint must not touch, in world tiles.
        static IEnumerable<(string, Rect)> Solids(LevelDefinition def)
        {
            for (int y = 0; y < def.Height; y++)
                for (int x = 0; x < def.Width; x++)
                    if (def.GetTile(x, y) == TileType.Wall) yield return ("wall", new Rect(x, y, 1f, 1f));
            foreach (var o in def.Exits) yield return ("exit", ToRect(o.Rect));
            foreach (var o in def.Plates) yield return ("plate", ToRect(o.Rect));
            foreach (var o in def.Doors) yield return ("door", ToRect(o.Rect));
            foreach (var o in def.CrackedWalls) yield return ("cracked wall", ToRect(o.Rect));
            foreach (var o in def.DialogButtons) yield return ("dialog button", ToRect(o.Rect));
            foreach (var o in def.Decors) yield return ("decor", ToRect(o.Rect));
            foreach (var h in def.Hazards) foreach (var c in h.Cells) yield return ("hazard", new Rect(c.x, c.y, 1f, 1f));
            foreach (var d in def.Dialogs) foreach (var c in d.Cells) yield return ("dialog", new Rect(c.x, c.y, 1f, 1f));
            if (def.Dialogs.Count > 0)
            {
                // The dialog's body is filled: its whole bounding box.
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var d in def.Dialogs)
                    foreach (var c in d.Cells) { x0 = Mathf.Min(x0, c.x); y0 = Mathf.Min(y0, c.y); x1 = Mathf.Max(x1, c.x + 1); y1 = Mathf.Max(y1, c.y + 1); }
                yield return ("dialog box", Rect.MinMaxRect(x0, y0, x1, y1));
            }
            foreach (var mp in def.MovingPlatforms)
            {
                // Every position along the path (start to end), not just the ends.
                for (float t = 0f; t <= 1f + 1e-4f; t += 0.05f)
                    yield return ("platform path", new Rect(mp.Rect.x + mp.Offset.x * t, mp.Rect.y + mp.Offset.y * t, mp.Rect.width, mp.Rect.height));
            }
            var ambience = RoomAmbience.Generate(def);
            foreach (var p in ambience.Pipes) yield return ("ceiling pipes", p);
            foreach (var p in ambience.Pillars) yield return ("dotted pillar", p);
            var lamp = RoomLamp.CeilingPoint(def);
            float headW = LampFlicker.HeadWidthPx / HintLayout.PixelsPerTile, headH = LampFlicker.HeadHeightPx / HintLayout.PixelsPerTile;
            yield return ("lamp head", new Rect(lamp.x - headW * 0.5f, lamp.y - headH, headW, headH));
        }

        [Test]
        public void BalancedWrap_LeavesNoOrphan()
        {
            System.Func<string, float> measure = t => t.Length * 10f;
            const string text = "STAY STILL UNTIL THE TIMER ENDS. THAT IS ALL.";
            var lines = TextWrap.Balanced(text, 380f, measure); // greedy: 38 + 7 characters
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual(text, string.Join(" ", lines));
            Assert.LessOrEqual(Mathf.Abs(lines[0].Length - lines[1].Length), 8, string.Join("|", lines));
            CollectionAssert.AreEqual(new[] { 20 }, TextWrap.BreakIndices(text, 380f, measure));
        }

        // The final instruction (3-4) breaks into even rows: neither row is a short orphan.
        [Test]
        public void FinalInstruction_WrapsIntoEvenRows()
        {
            var box = NarratorBox.Create(root.transform);
            box.SetLayout(NarratorBox.Layout.FinalInstruction);
            const string text = "STAY STILL UNTIL THE TIMER ENDS. THAT IS ALL.";
            var q = new Echoes.Narrator.NarratorQueue();
            q.Enqueue(new Echoes.Narrator.NarratorLine(text));
            q.Tick(0f);
            q.Tick(text.Length / q.CharsPerSecond + 1e-4f);
            box.Show(q, 0f);
            Assert.AreEqual(text, box.VisibleText);
            var rows = box.LineText.Split('\n');
            Assert.AreEqual(2, rows.Length, box.LineText);
            Assert.AreEqual(text, string.Join(" ", rows));
            Assert.GreaterOrEqual(Mathf.Min(rows[0].Length, rows[1].Length), text.Length / 3, "no orphan: " + box.LineText);
        }

        // WebGL page (release and demo builds use this template): 16:9 fit, no page scrolling, game keys kept.
        [Test]
        public void WebGLTemplate_FitsTheWindow_AndStopsPageScrolling()
        {
            string html = File.ReadAllText(Path.Combine(Application.dataPath, "WebGLTemplates/Echoes/index.html"));
            StringAssert.Contains("overflow: hidden", html);
            StringAssert.Contains("h * 16 / 9", html);
            StringAssert.Contains("preventDefault", html);
            StringAssert.Contains("requestFullscreen", html);
            StringAssert.Contains("webkitRequestFullscreen", html);
            StringAssert.DoesNotContain("SetFullscreen", html, "Unity's SetFullscreen alerts when the browser refuses");
            StringAssert.Contains("rel=\"icon\" type=\"image/png\" href=\"data:image/png;base64,", html);
            StringAssert.Contains(":fullscreen", html);
            foreach (var key in new[] { "ArrowUp", "ArrowDown", "PageUp", "PageDown", "\" \"" })
                StringAssert.Contains(key, html);
        }

        static Rect ToRect(RectInt r) => new Rect(r.x, r.y, r.width, r.height);

        // A RectTransform's rect in frame pixels (bottom-left origin), via its corners in the frame's space.
        static Rect FrameRect(RectTransform frame, RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = frame.InverseTransformPoint(corners[0]), max = frame.InverseTransformPoint(corners[2]);
            var offset = new Vector2(frame.rect.width * frame.pivot.x, frame.rect.height * frame.pivot.y);
            return Rect.MinMaxRect(min.x + offset.x, min.y + offset.y, max.x + offset.x, max.y + offset.y);
        }

        static void AssertApart(Rect a, Rect b, float eps, string message) =>
            Assert.IsFalse(a.xMin < b.xMax - eps && b.xMin < a.xMax - eps && a.yMin < b.yMax - eps && b.yMin < a.yMax - eps, message);

        static void AssertInside(Rect outer, Rect inner, string message) =>
            Assert.IsTrue(inner.xMin >= outer.xMin - Eps && inner.xMax <= outer.xMax + Eps && inner.yMin >= outer.yMin - Eps && inner.yMax <= outer.yMax + Eps,
                message + " " + inner + " outside " + outer);
    }
}
