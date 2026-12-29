using System.Collections.Generic;
using System.Linq;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Style;
using Echoes.Tests.Levels;
using Echoes.UI;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echoes.Tests.Style
{
    // Style E hooked into the real objects: looks that must never give a lie away, echo age patterns,
    // wall edges, lamp placement, crash dialog labels.
    public class StyleHookupTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("StyleHookupTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        static LevelDefinition Parse(string text)
        {
            var r = LevelParser.Parse(text, "test");
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        static readonly string SmallRoom = string.Join("\n",
            "id: style", "title: Style", "---",
            "######",
            "#....#",
            "#.##.#",
            "#P..X#",
            "######",
            "---", "legend:", "# wall", "P spawn", "X exit");

        Hazard MakeHazard(HazardVisual visual, bool lethal, bool upsideDown)
        {
            var hazard = new GameObject("Hazard").AddComponent<Hazard>();
            hazard.transform.SetParent(root.transform);
            hazard.Build(visual, lethal, new Vector2(3f, 1f), upsideDown);
            return hazard;
        }

        [Test]
        public void LyingHazard_RendersExactlyLikeARealOne(
            [Values(HazardVisual.Spikes, HazardVisual.StripedFloor)] HazardVisual visual,
            [Values(false, true)] bool upsideDown)
        {
            var real = MakeHazard(visual, true, upsideDown).Renderer;
            var lie = MakeHazard(visual, false, upsideDown).Renderer;
            Assert.AreSame(real.sprite, lie.sprite);
            Assert.AreSame(real.sharedMaterial, lie.sharedMaterial);
            Assert.AreEqual(real.drawMode, lie.drawMode);
            Assert.AreEqual(real.color, lie.color);
            Assert.AreEqual(real.flipY, lie.flipY);
            Assert.AreEqual(real.sortingOrder, lie.sortingOrder);
            Assert.AreEqual(real.transform.localScale, lie.transform.localScale);
            Assert.AreEqual(real.transform.localPosition, lie.transform.localPosition);
        }

        [Test]
        public void StripedFloor_UsesTheStripedFloorMaterial()
        {
            Assert.AreSame(DitherMaterials.StripedFloor, MakeHazard(HazardVisual.StripedFloor, false, false).Renderer.sharedMaterial);
        }

        [Test]
        public void SpikeTeeth_ReachTheHitboxTop()
        {
            int tipRow = WorldSprites.SpikeTipPx - 1;
            for (int k = 0; k < 5; k++)
            {
                int mid = k * WorldSprites.SpikeToothPx + WorldSprites.SpikeToothPx / 2;
                Assert.IsTrue(WorldSprites.InSpike(mid, tipRow), $"tooth {k} tip");
                Assert.IsFalse(WorldSprites.InSpike(mid, WorldSprites.SpikeTipPx), $"tooth {k} above tip");
                Assert.IsFalse(WorldSprites.InSpike(k * WorldSprites.SpikeToothPx, tipRow), $"gap before tooth {k}");
                Assert.IsTrue(WorldSprites.InSpike(k * WorldSprites.SpikeToothPx, 0), $"tooth {k} base");
            }
        }

        [Test]
        public void RealAndFakeExit_LookIdentical()
        {
            Exit Make(bool fake)
            {
                var e = new GameObject(fake ? "Fake" : "Real").AddComponent<Exit>();
                e.transform.SetParent(root.transform);
                e.Build(new Vector2(2f, 2f), fake);
                return e;
            }
            var real = Make(false);
            var fake = Make(true);

            // The doorway (frame and sign) is identical; only the tell lamp's light differs (decision 2026-12-29,
            // ExitTests.TellLight_OnForRealExits_OffForTheFake_SameFrame).
            var rr = real.transform.Find("Visual").GetComponentsInChildren<SpriteRenderer>();
            var fr = fake.transform.Find("Visual").GetComponentsInChildren<SpriteRenderer>();
            Assert.AreEqual(3, rr.Length, "left, right, top: no bottom bar");
            Assert.AreEqual(rr.Length, fr.Length);
            for (int i = 0; i < rr.Length; i++)
            {
                Assert.AreSame(rr[i].sprite, fr[i].sprite);
                Assert.AreSame(rr[i].sharedMaterial, fr[i].sharedMaterial);
                Assert.AreEqual(rr[i].transform.localPosition, fr[i].transform.localPosition);
                Assert.AreEqual(rr[i].transform.localScale, fr[i].transform.localScale);
            }

            var rt = real.GetComponentsInChildren<Text>();
            var ft = fake.GetComponentsInChildren<Text>();
            Assert.AreEqual(1, rt.Length);
            Assert.AreEqual(1, ft.Length);
            Assert.AreEqual(Exit.SignText, rt[0].text);
            Assert.AreEqual(rt[0].text, ft[0].text);
            Assert.AreEqual(rt[0].fontSize, ft[0].fontSize);
            Assert.AreEqual(rt[0].color, ft[0].color);
        }

        [Test]
        public void Walls_HaveCheckerFill_AndTopEdgesOnlyWhereOpen()
        {
            var def = Parse(SmallRoom);
            LevelLoader.Build(def, root.transform, null);

            var walls = root.GetComponentsInChildren<Transform>().First(t => t.name == "Walls");
            var edges = walls.GetComponentsInChildren<Transform>().Where(t => t.name == "TopEdge")
                .OrderBy(t => t.localPosition.y).ToList();
            Assert.AreEqual(2, edges.Count, "floor run x 1-4, inner block x 2-3; no edge on the outer ceiling");

            float half = WorldSprites.TopEdgeUnits * 0.5f;
            Assert.AreEqual(new Vector3(3f, 1f - half, 0f), edges[0].localPosition);
            Assert.AreEqual(new Vector3(4f, WorldSprites.TopEdgeUnits, 1f), edges[0].localScale);
            Assert.AreEqual(new Vector3(3f, 3f - half, 0f), edges[1].localPosition);
            Assert.AreEqual(new Vector3(2f, WorldSprites.TopEdgeUnits, 1f), edges[1].localScale);

            var checker = DitherMaterials.For(DitherMode.Checker4);
            foreach (var r in walls.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Visual"))
                Assert.AreSame(checker, r.sharedMaterial);
        }

        [Test]
        public void Lamp_HangsUnderTheCeilingAtTheMiddle()
        {
            var def = Parse(SmallRoom);
            Assert.AreEqual(new Vector2(3f, 4f), RoomLamp.CeilingPoint(def));
        }

        [Test]
        public void CrashDialog_BoundsAndLabels()
        {
            var def = Parse(LevelFixtures.CrashRoom);
            Assert.IsTrue(CrashDialogLook.TryGetBounds(def, out var b));
            Assert.AreEqual(new RectInt(4, 4, 15, 6), b);

            LevelLoader.Build(def, root.transform, null);
            var texts = root.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
            CollectionAssert.Contains(texts, CrashDialogLook.TitleText);
            CollectionAssert.Contains(texts, CrashDialogLook.CloseMark);
            CollectionAssert.Contains(texts, CrashDialogLook.Headline);
            CollectionAssert.Contains(texts, CrashDialogLook.ErrorText);
            CollectionAssert.Contains(texts, DialogBlock.ReportLabel);
            CollectionAssert.Contains(texts, CloseButton.Label);
        }

        [Test]
        public void RoomWithoutDialog_HasNoDialogLook()
        {
            Assert.IsFalse(CrashDialogLook.TryGetBounds(Parse(SmallRoom), out _));
        }

        [Test]
        public void EchoLookSync_GivesEachEchoItsAgePattern_AndKeepsTheForgedOffset()
        {
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            var recordings = new List<EchoRecording>();
            for (int loop = 1; loop <= 4; loop++)
            {
                var r = new EchoRecording(1);
                r.TryAdd(new EchoFrame(Vector2.zero, true, EchoAnimState.Idle, EchoEvents.None));
                r.RecordedInLoop = loop;
                recordings.Add(r);
            }
            spawner.Sync(recordings, 5); // ages 3, 2, 1, 0
            DitherMaterials.SetPatternOffset(spawner.GetActive(3).Visual, new Vector2Int(1, 0));

            EchoLookSync.Apply(spawner);

            var expected = new[] { DitherMode.Dots6, DitherMode.Dots6, DitherMode.Checker4, DitherMode.Checker2 };
            for (int i = 0; i < 4; i++)
                Assert.AreSame(DitherMaterials.For(expected[i]), spawner.GetActive(i).Visual.sharedMaterial, $"echo {i}");

            var block = new MaterialPropertyBlock();
            spawner.GetActive(3).Visual.GetPropertyBlock(block);
            Assert.AreEqual(new Vector4(1f, 0f, 0f, 0f), block.GetVector(DitherMaterials.PatternOffsetId));
        }

        [Test]
        public void HudSlots_Width()
        {
            Assert.AreEqual(0f, HudView.SlotsWidth(0));
            Assert.AreEqual(26f, HudView.SlotsWidth(1));
            Assert.AreEqual(4 * 26f + 3 * 8f, HudView.SlotsWidth(4)); // concept: MEMORIES 3/4 row
        }

        [Test]
        public void Hud_ShowsOneSlotPerAllowedEcho_WithEchoAges()
        {
            var loop = root.AddComponent<LoopManager>();
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(root.transform);
            loop.EchoSpawner = spawner;
            loop.StartRoom(new RoomState(5f, 4, Vector2.zero));

            var hud = HudView.Create(root.transform, loop);
            hud.Refresh();
            Assert.AreEqual(4, hud.VisibleSlotCount);
            for (int i = 0; i < 4; i++) Assert.AreEqual(-1, hud.SlotMode(i), "no echoes yet");

            var r = new EchoRecording(1);
            r.TryAdd(new EchoFrame(Vector2.zero, true, EchoAnimState.Idle, EchoEvents.None));
            r.RecordedInLoop = 1;
            spawner.Sync(new List<EchoRecording> { r }, 2); // last loop
            hud.Refresh();
            Assert.AreEqual((int)DitherMode.Checker2, hud.SlotMode(0));
            Assert.AreEqual(-1, hud.SlotMode(1));
        }

        [Test]
        public void Fonts_AreAssignedInOnePlace()
        {
            Assert.IsNotNull(UIFactory.HeadingFont);
            Assert.IsNotNull(UIFactory.BodyFont);
        }

        [Test]
        public void BackgroundCycler_Ensure_AddsOnce()
        {
            var cam = root.AddComponent<Camera>();
            var a = BackgroundCycler.Ensure(cam);
            var b = BackgroundCycler.Ensure(cam);
            Assert.IsNotNull(a);
            Assert.AreSame(a, b);
            Assert.IsNull(BackgroundCycler.Ensure(null));
        }

        [Test]
        public void BackgroundCycler_ShowRoom_HoldsTheRoomColor_AndLockStillWins()
        {
            var cam = root.AddComponent<Camera>();
            var cycler = BackgroundCycler.Ensure(cam);
            Color room = RoomPalette.ColorFor(4, 9);
            cycler.ShowRoom(room); // edit mode: the fade counts as finished
            Assert.AreEqual((Color32)room, (Color32)cam.backgroundColor);
            Assert.AreEqual((Color32)room, (Color32)BackgroundCycler.Current, "menus read Current");
            cycler.ShowRoom(room); // restart / same room: nothing changes
            Assert.AreEqual((Color32)room, (Color32)cam.backgroundColor);
            cycler.Lock = PaletteLock.Teal;
            Assert.AreEqual(BackgroundCycler.Teal, (Color32)cam.backgroundColor);
            cycler.Lock = PaletteLock.Shifting;
            Assert.AreEqual((Color32)room, (Color32)cam.backgroundColor, "unlocking returns to the room color");
        }
    }
}
