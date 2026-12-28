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

        // The narrator box never covers room tiles; a room that fits between the HUD and the box (13 tiles) also
        // stays clear of the HUD.
        [TestCaseSource(nameof(RoomIds))]
        public void NarratorBox_NeverCoversTheRoom(string id)
        {
            var def = Load(id);
            if (def.IsFinalRoom) return; // narrator at the top there, no box, no HUD
            var room = HintLayout.WorldToFrame(def, new Rect(0f, 0f, def.Width, def.Height));
            var narrator = NarratorBox.Create(root.transform);
            AssertApart(room, FrameRect((RectTransform)narrator.Box.parent, narrator.Box), Eps, id + ": narrator box over the room " + room);
            var hud = CreateHud(def);
            foreach (var rt in hud.FixedRects)
            {
                var r = FrameRect(hud.Frame, rt);
                bool overlaps = room.Overlaps(r) && room.yMax > r.yMin + Eps;
                if (RoomFraming.FitsBand(def)) Assert.IsFalse(overlaps, id + ": HUD " + rt.name + " over the room");
                else if (overlaps) TestContext.Out.WriteLine($"{id}: {def.Height} tiles tall, taller than the 13-tile band: HUD {rt.name} reaches over its top wall");
            }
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
