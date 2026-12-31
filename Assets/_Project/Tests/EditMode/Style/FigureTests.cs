using Echoes.Player;
using Echoes.Recording;
using Echoes.Style;
using Echoes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Style
{
    public class FigureTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("FigureTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void EveryPose_IsAFull16x20Grid()
        {
            for (int p = 0; p < FigureFrames.PoseCount; p++)
                for (int y = 0; y < FigureFrames.Height; y++)
                    for (int x = 0; x < FigureFrames.Width; x++)
                        Assert.DoesNotThrow(() => FigureFrames.IsOn((FigurePose)p, x, y), $"pose {(FigurePose)p} ({x},{y})");
        }

        [Test]
        public void GroundedPoses_FillTheColliderTopToBottom()
        {
            foreach (var pose in new[] { FigurePose.Idle, FigurePose.Walk1, FigurePose.Walk2, FigurePose.Walk3, FigurePose.Walk4 })
            {
                Assert.IsTrue(RowHasPixel(pose, 0), $"{pose}: head on the top row (standing on a head reads right)");
                Assert.IsTrue(RowHasPixel(pose, FigureFrames.Height - 1), $"{pose}: feet on the bottom row");
            }
            Assert.IsFalse(RowHasPixel(FigurePose.Jump, FigureFrames.Height - 1), "jump: feet tucked up");
        }

        [TestCase(EchoAnimState.Idle, 0.1f, FigurePose.Idle)]
        [TestCase(EchoAnimState.Jump, 3f, FigurePose.Jump)]
        [TestCase(EchoAnimState.Fall, 3f, FigurePose.Jump)]
        [TestCase(EchoAnimState.Run, 0.1f, FigurePose.Walk1)]
        [TestCase(EchoAnimState.Run, 0.6f, FigurePose.Walk2)]
        [TestCase(EchoAnimState.Run, 1.1f, FigurePose.Walk3)]
        [TestCase(EchoAnimState.Run, 1.6f, FigurePose.Walk4)]
        [TestCase(EchoAnimState.Run, 2.1f, FigurePose.Walk1)]
        [TestCase(EchoAnimState.Run, -0.1f, FigurePose.Walk4)]
        [TestCase(EchoAnimState.Run, -2.1f, FigurePose.Walk4)]
        public void Select_PicksPoseFromStateAndPosition(EchoAnimState state, float x, FigurePose expected) =>
            Assert.AreEqual(expected, FigureFrames.Select(state, x));

        [Test]
        public void Sprites_MatchTheColliderSize_CenteredPivot()
        {
            Assert.AreEqual(PlayerController.BodySize, FigureSprites.Size);
            for (int p = 0; p < FigureFrames.PoseCount; p++)
            {
                var s = FigureSprites.For((FigurePose)p);
                Assert.AreEqual(new Rect(s.rect.x, 0f, FigureFrames.Width, FigureFrames.Height), s.rect);
                Assert.AreEqual(FigureSprites.PixelsPerUnit, s.pixelsPerUnit);
                Assert.AreEqual(new Vector2(FigureFrames.Width / 2f, FigureFrames.Height / 2f), s.pivot);
                Assert.AreEqual(Vector3.zero, s.bounds.center, "centered: flipX mirrors in place");
                Assert.AreSame(s.texture, FigureSprites.Idle.texture, "one atlas");
            }
            Assert.AreSame(FigureSprites.Idle, PlayerPlaceholderSprite.Get());
            Assert.AreEqual(Vector3.one, FigureSprites.ScaleFor(PlayerController.BodySize));
        }

        [Test]
        public void SpritePixels_AreTheFrameData()
        {
            var s = FigureSprites.For(FigurePose.Walk2);
            var tex = s.texture;
            for (int y = 0; y < FigureFrames.Height; y++)
                for (int x = 0; x < FigureFrames.Width; x++)
                {
                    bool on = tex.GetPixel((int)s.rect.x + x, FigureFrames.Height - 1 - y).a > 0.5f;
                    Assert.AreEqual(FigureFrames.IsOn(FigurePose.Walk2, x, y), on, $"({x},{y})");
                }
        }

        [Test]
        public void Echo_ShowsTheRecordedPose_AndFacing()
        {
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, 0.1f);
            var recording = new EchoRecording(4);
            recording.TryAdd(new EchoFrame(new Vector2(0.1f, 1f), true, EchoAnimState.Idle, EchoEvents.None));
            recording.TryAdd(new EchoFrame(new Vector2(0.6f, 1f), false, EchoAnimState.Run, EchoEvents.None));
            recording.TryAdd(new EchoFrame(new Vector2(0.6f, 2f), false, EchoAnimState.Jump, EchoEvents.None));
            recording.TryAdd(new EchoFrame(new Vector2(0.6f, 2f), false, EchoAnimState.Jump, EchoEvents.None));
            recording.RecordedInLoop = 1;
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();

            Assert.AreSame(FigureSprites.For(FigurePose.Idle), echo.Visual.sprite);
            Assert.IsFalse(echo.Visual.flipX);
            Assert.AreEqual(Vector3.one, echo.Visual.transform.localScale);

            echo.ReplayStep(0); // targets frame 1
            Assert.AreSame(FigureSprites.For(FigurePose.Walk2), echo.Visual.sprite);
            Assert.IsTrue(echo.Visual.flipX, "recorded facing left = mirrored");

            echo.ReplayStep(1);
            Assert.AreSame(FigureSprites.For(FigurePose.Jump), echo.Visual.sprite);
        }

        [Test]
        public void ForgedEcho_WalksItsStepOff_EvenOverAnIdleRecording()
        {
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, 0.1f);
            var recording = new EchoRecording(40);
            for (int i = 0; i < 40; i++)
                recording.TryAdd(new EchoFrame(new Vector2(0.1f, 1f), true, EchoAnimState.Idle, EchoEvents.None));
            recording.RecordedInLoop = 1;
            echo.Bind(recording, 0);
            echo.SetForgery(new ForgedDeviation(1, 5, 1f, 50f));
            echo.ResetToLoopStart();
            for (int step = 0; step <= 8; step++) echo.ReplayStep(step);
            Assert.AreNotSame(FigureSprites.For(FigurePose.Idle), echo.Visual.sprite, "walking, not sliding");
            for (int step = 9; step <= 30; step++) echo.ReplayStep(step);
            Assert.AreSame(FigureSprites.For(FigurePose.Idle), echo.Visual.sprite, "idle again after the step-off");
        }

        [Test]
        public void PlayerFigure_FollowsTheController()
        {
            var go = new GameObject("Player");
            go.transform.SetParent(root.transform);
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<PlayerController>();
            var figure = go.AddComponent<PlayerFigure>();
            figure.Apply(); // no Awake in EditMode: not grounded, so airborne
            Assert.AreEqual(FigurePose.Jump, figure.Pose);
            Assert.AreSame(FigureSprites.For(FigurePose.Jump), go.GetComponent<SpriteRenderer>().sprite);
            Assert.IsFalse(go.GetComponent<SpriteRenderer>().flipX, "facing right by default");
        }

        [Test]
        public void Player_DrawsInFrontOfEchoes()
        {
            var go = new GameObject("Player");
            go.transform.SetParent(root.transform);
            var playerRenderer = go.AddComponent<SpriteRenderer>();
            go.AddComponent<PlayerController>();
            go.AddComponent<PlayerFigure>().Apply();
            var echo = new GameObject("Echo").AddComponent<Echo>();
            echo.transform.SetParent(root.transform);
            echo.Build(PlayerController.BodySize, Vector2.zero, 0.1f);
            Assert.AreEqual(playerRenderer.sortingLayerID, echo.Visual.sortingLayerID);
            Assert.Greater(playerRenderer.sortingOrder, echo.Visual.sortingOrder,
                "an echo overlapping the player (same spawn) must not dither the player");
            Assert.Greater(WorldLabel.DefaultSortingOrder, playerRenderer.sortingOrder, "EXIT signs stay readable over the player");
            Assert.Greater(JuiceParticles.SortingOrder, WorldLabel.DefaultSortingOrder, "specks above the labels");
        }

        [Test]
        public void UiFigure_IsTheIdleMaskTimesThePattern()
        {
            var s = FigureSprites.Ui(DitherMode.Solid);
            Assert.AreEqual(FigureFrames.Width * FigureSprites.UiScale, (int)s.rect.width);
            Assert.AreEqual(FigureFrames.Height * FigureSprites.UiScale, (int)s.rect.height);
            int k = FigureSprites.UiScale;
            for (int y = 0; y < FigureFrames.Height; y++)
                for (int x = 0; x < FigureFrames.Width; x++)
                    Assert.AreEqual(FigureFrames.IsOn(FigurePose.Idle, x, y),
                        s.texture.GetPixel(x * k, (FigureFrames.Height - 1 - y) * k).a > 0.5f, $"({x},{y})");
        }

        [Test]
        public void Fonts_AreSilkscreenAndVT323()
        {
            StringAssert.Contains("Silkscreen", UIFactory.HeadingFont.name);
            StringAssert.Contains("VT323", UIFactory.BodyFont.name);
        }

        static bool RowHasPixel(FigurePose pose, int yTop)
        {
            for (int x = 0; x < FigureFrames.Width; x++)
                if (FigureFrames.IsOn(pose, x, yTop)) return true;
            return false;
        }
    }
}
