using System.Collections.Generic;
using Echoes.Loop;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class PlatformPathTests
    {
        static readonly Vector2 Start = new Vector2(8.5f, 3.5f);
        static readonly Vector2 Offset = new Vector2(6f, 0f);

        [Test]
        public void AtStartOnStepZero_AtEndHalfwayThrough_BackAtStartAfterOnePeriod()
        {
            var path = new PlatformPath(Start, Offset, 4f, 50f); // 200 steps per cycle
            Assert.AreEqual(Start, path.PositionAt(0));
            Assert.AreEqual(Start + Offset * 0.5f, path.PositionAt(50));
            Assert.AreEqual(path.End, path.PositionAt(100));
            Assert.AreEqual(Start + Offset * 0.5f, path.PositionAt(150));
            Assert.AreEqual(Start, path.PositionAt(200));
            Assert.IsTrue(path.PositionAt(37) == path.PositionAt(237), "one period later");
        }

        [Test]
        public void StaysBetweenStartAndEnd()
        {
            var path = new PlatformPath(Start, new Vector2(-3f, 5f), 1.37f, 50f);
            for (int step = 0; step < 1000; step++)
            {
                float p = path.ProgressAt(step);
                Assert.That(p, Is.InRange(0f, 1f), $"step {step}");
            }
        }

        [Test]
        public void SameStep_SamePosition_AcrossTwoLoops()
        {
            // Loop length (2.3 s) is not a multiple of the period (0.9 s): the cycle still restarts each loop.
            var path = new PlatformPath(Start, Offset, 0.9f, 50f);
            var controller = new LoopController(2.3f, 2, 50f);
            var loops = new List<List<Vector2>>();
            controller.LoopStarted += () => loops.Add(new List<Vector2>());
            controller.StepStarted += step => loops[loops.Count - 1].Add(path.PositionAt(step + 1));
            controller.Begin();

            for (int i = 0; i < controller.StepsPerLoop * 2 + 1; i++) controller.FixedStep();

            Assert.GreaterOrEqual(loops.Count, 2);
            Assert.AreEqual(controller.StepsPerLoop, loops[0].Count);
            CollectionAssert.AreEqual(loops[0], loops[1]);
            Assert.AreEqual(path.PositionAt(1), loops[1][0]);
        }

        [Test]
        public void InvalidPeriod_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new PlatformPath(Start, Offset, 0f, 50f));
        }
    }

    public class MovingPlatformTests
    {
        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("MovingPlatformTests");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void Build_KinematicWorldBody_AtPathStart_AndResetReturnsThere()
        {
            var path = new PlatformPath(new Vector2(9f, 3.5f), new Vector2(6f, 0f), 4f, 50f);
            var platform = new GameObject("Platform").AddComponent<MovingPlatform>();
            platform.transform.SetParent(root.transform);
            platform.Build(new Vector2(2f, 1f), path);

            var body = platform.GetComponent<Rigidbody2D>();
            Assert.AreEqual(RigidbodyType2D.Kinematic, body.bodyType);
            Assert.AreEqual(Core.Layers.World, platform.gameObject.layer);
            Assert.AreEqual(path.Start, body.position);

            var controller = new LoopController(1f, 0, 50f);
            platform.Bind(controller);
            controller.Begin();
            controller.FixedStep();
            controller.FixedStep();
            Assert.AreEqual(1, platform.LastStep);

            platform.transform.position = new Vector3(0f, 0f, 0f);
            body.position = Vector2.zero;
            platform.ResetToLoopStart();
            Assert.AreEqual(path.Start, body.position);
            Assert.AreEqual(path.Start, (Vector2)platform.transform.position);
            Assert.AreEqual(-1, platform.LastStep);

            platform.Unbind();
            controller.FixedStep();
            Assert.AreEqual(-1, platform.LastStep);
        }
    }
}
