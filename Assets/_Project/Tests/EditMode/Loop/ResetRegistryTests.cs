using Echoes.Core;
using Echoes.Loop;
using NUnit.Framework;

namespace Echoes.Tests
{
    public class ResetRegistryTests
    {
        sealed class Counter : IResettable
        {
            public int Resets;
            public void ResetToLoopStart() => Resets++;
        }

        [Test]
        public void ResetAllCallsEveryRegisteredObjectOnce()
        {
            var registry = new ResetRegistry();
            var items = new[] { new Counter(), new Counter(), new Counter() };
            foreach (var item in items) Assert.IsTrue(registry.Register(item));
            Assert.IsFalse(registry.Register(items[0]), "Registering twice is ignored.");

            registry.ResetAll();
            foreach (var item in items) Assert.AreEqual(1, item.Resets);
        }

        [Test]
        public void UnregisteredObjectsAreNotReset()
        {
            var registry = new ResetRegistry();
            var kept = new Counter();
            var removed = new Counter();
            registry.Register(kept);
            registry.Register(removed);
            Assert.IsTrue(registry.Unregister(removed));
            Assert.IsFalse(registry.Unregister(removed));

            registry.ResetAll();
            Assert.AreEqual(1, kept.Resets);
            Assert.AreEqual(0, removed.Resets);
        }

        [Test]
        public void ControllerLoopStartDrivesOneResetPerLoop()
        {
            // Same wiring as LoopManager: reset on LoopStarted.
            var registry = new ResetRegistry();
            var item = new Counter();
            registry.Register(item);
            var controller = new LoopController(0.1f, 4, 50f); // 5 steps per loop
            controller.LoopStarted += registry.ResetAll;

            controller.Begin();
            Assert.AreEqual(1, item.Resets);
            for (int i = 0; i < 5; i++) controller.FixedStep();
            Assert.AreEqual(1, item.Resets);
            controller.FixedStep(); // timeout -> loop 2
            Assert.AreEqual(2, item.Resets);
            controller.EndLoop(LoopEndReason.Manual);
            controller.EndLoop(LoopEndReason.Death);
            controller.FixedStep();
            Assert.AreEqual(3, item.Resets, "Two end requests in one step end the loop once.");
            controller.ClearEchoes();
            Assert.AreEqual(4, item.Resets);
        }
    }
}
