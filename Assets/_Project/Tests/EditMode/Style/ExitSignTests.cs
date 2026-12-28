using System.Collections.Generic;
using System.IO;
using Echoes.Levels;
using Echoes.Style;
using Echoes.UI;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.Tests.Style
{
    // The "EXIT" word always fits inside its doorway's frame with a clear margin, for every real and fake exit
    // in every room of the play order, in a crisp Silkscreen size; real and fake exits of one size look the same.
    public class ExitSignTests
    {
        const float Eps = 1e-3f;

        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("ExitSignTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static IEnumerable<string> RoomIds() =>
            RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt")));

        [TestCaseSource(nameof(RoomIds))]
        public void EverySign_FitsInsideItsDoorFrame(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            var r = LevelParser.Parse(File.ReadAllText(path), id);
            Assert.IsTrue(r.Success, r.ToString());
            var room = LevelLoader.Build(r.Definition, root.transform, null);
            Assert.Greater(room.Exits.Count, 0, id + " has an exit");
            foreach (var exit in room.Exits)
            {
                var signs = exit.GetComponentsInChildren<Text>(true);
                Assert.AreEqual(1, signs.Length);
                var sign = signs[0];
                Vector2 door = exit.GetComponent<BoxCollider2D>().size;
                string what = $"{id} {(exit.IsFake ? "fake" : "real")} exit {door.x}x{door.y}";

                Assert.AreEqual(Exit.SignText, sign.text, what);
                Assert.AreSame(UIFactory.HeadingFont, sign.font, what);
                Assert.IsFalse(sign.resizeTextForBestFit, what + ": one exact size");
                Assert.AreEqual(0, sign.fontSize % 8, what + ": Silkscreen is crisp at multiples of 8");
                Assert.That(sign.fontSize, Is.InRange(Exit.SignMinFontSize, Exit.SignFontSize), what);

                // The glyphs as the sign's own text generator lays them out, in the label's space (ref px from the
                // doorway centre): inside the frame's inner edges (4 px frame left/right/top, open bottom) minus
                // the margin.
                Canvas.ForceUpdateCanvases();
                Assert.IsTrue(Exit.RenderedBounds(sign, out var min, out var max), what + ": nothing drawn");
                Vector2 offset = sign.rectTransform.anchoredPosition;
                min += offset;
                max += offset;
                float ppu = WorldLabel.PixelsPerUnit, frame = WorldSprites.ExitFrameUnits * ppu, m = Exit.SignMarginPx;
                float halfW = door.x * ppu * 0.5f, halfH = door.y * ppu * 0.5f;
                string box = $"glyphs x {min.x:0.##}..{max.x:0.##}, y {min.y:0.##}..{max.y:0.##}";
                Assert.GreaterOrEqual(min.x, -halfW + frame + m - Eps, $"{what}: {box} over the left frame");
                Assert.LessOrEqual(max.x, halfW - frame - m + Eps, $"{what}: {box} over the right frame");
                Assert.LessOrEqual(max.y, halfH - frame - m + Eps, $"{what}: {box} over the top frame");
                Assert.GreaterOrEqual(min.y, -halfH + m - Eps, $"{what}: {box} below the doorway");

                // Crisp: the glyph quads start on whole reference pixels, and so does the doorway centre they hang on.
                Assert.AreEqual(Mathf.Round(min.x), min.x, Eps, $"{what}: glyphs on a half pixel ({box})");
                Assert.AreEqual(Mathf.Round(min.y), min.y, Eps, $"{what}: glyphs on a half pixel ({box})");
                Vector2 centrePx = (Vector2)exit.transform.localPosition * ppu;
                Assert.AreEqual(Mathf.Round(centrePx.x), centrePx.x, Eps, what + ": doorway centre off the pixel grid");
                Assert.AreEqual(Mathf.Round(centrePx.y), centrePx.y, Eps, what + ": doorway centre off the pixel grid");
                Assert.AreEqual(Vector3.zero, sign.transform.parent.localPosition, what);
                TestContext.Out.WriteLine($"{what}: font {sign.fontSize}, {box}, nudge {offset}");
            }
        }

        // The size depends on the doorway only: a 2-wide door keeps the concept's 16 px, a 1-wide door gets 8 px,
        // and a fake exit gets exactly what a real one of that size gets.
        [TestCase(2f, 3f, 16)]
        [TestCase(2f, 2f, 16)]
        [TestCase(1f, 2f, 8)]
        [TestCase(1f, 3f, 8)]
        public void SignSize_DependsOnTheDoorOnly(float w, float h, int expected)
        {
            int Built(bool fake)
            {
                var e = new GameObject("Exit").AddComponent<Exit>();
                e.transform.SetParent(root.transform);
                e.Build(new Vector2(w, h), fake);
                return e.GetComponentInChildren<Text>().fontSize;
            }
            Assert.AreEqual(expected, Built(false));
            Assert.AreEqual(expected, Built(true), "fake exits look identical");
        }
    }
}
