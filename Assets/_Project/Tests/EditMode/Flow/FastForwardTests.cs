using Echoes.Core;
using NUnit.Framework;

namespace Echoes.Tests.Flow
{
    // FastForward's rules (decision 2026-12-30). The game wiring (timeScale, keys, rooms) is in PlayMode
    // FastForwardRunTests.
    public class FastForwardTests
    {
        static FastForward.Conditions Standing() => new FastForward.Conditions
        {
            Focused = true,
            LoopRunning = true,
            Grounded = true,
        };

        [Test]
        public void StandingStill_InARunningLoop_IsAllowed() =>
            Assert.IsTrue(FastForward.Allowed(Standing()));

        [Test]
        public void MoveOrJumpInput_OrMoving_IsNot()
        {
            var c = Standing(); c.MoveX = 1f;
            Assert.IsFalse(FastForward.Allowed(c), "move right");
            c = Standing(); c.MoveX = -0.3f;
            Assert.IsFalse(FastForward.Allowed(c), "a slight stick tilt left");
            c = Standing(); c.JumpInput = true;
            Assert.IsFalse(FastForward.Allowed(c), "jump held or pressed");
            c = Standing(); c.VelocityX = 2f;
            Assert.IsFalse(FastForward.Allowed(c), "still sliding after letting go");
            c = Standing(); c.VelocityX = FastForward.StillSpeed * 0.5f;
            Assert.IsTrue(FastForward.Allowed(c), "roughly still");
            c = Standing(); c.Grounded = false;
            Assert.IsFalse(FastForward.Allowed(c), "airborne");
        }

        [Test]
        public void NotWhilePaused_Blocked_LineWait_FinalRoom_Dead_Frozen_EndPending_Unfocused_OrNoLoop()
        {
            var c = Standing(); c.Paused = true; Assert.IsFalse(FastForward.Allowed(c), "paused");
            c = Standing(); c.InputBlocked = true; Assert.IsFalse(FastForward.Allowed(c), "input blocked (room load, line wait)");
            c = Standing(); c.FinalRoom = true; Assert.IsFalse(FastForward.Allowed(c), "final room");
            c = Standing(); c.Dead = true; Assert.IsFalse(FastForward.Allowed(c), "dead");
            c = Standing(); c.Frozen = true; Assert.IsFalse(FastForward.Allowed(c), "frozen at the exit");
            c = Standing(); c.EndPending = true; Assert.IsFalse(FastForward.Allowed(c), "R pressed / died this frame");
            c = Standing(); c.Focused = false; Assert.IsFalse(FastForward.Allowed(c), "window lost focus");
            c = Standing(); c.LoopRunning = false; Assert.IsFalse(FastForward.Allowed(c), "no running loop");
        }

        [Test]
        public void Evaluate_NeedsTheKey_AndALatchNeedsARelease()
        {
            bool latched = false;
            Assert.IsFalse(FastForward.Evaluate(ref latched, false, true), "F not held");
            Assert.IsTrue(FastForward.Evaluate(ref latched, true, true), "F held, allowed");
            Assert.IsFalse(FastForward.Evaluate(ref latched, true, false), "F held, not allowed (moving)");
            Assert.IsTrue(FastForward.Evaluate(ref latched, true, true), "standing still again with F held: back on");

            latched = true; // interrupted (loop restart, pause, room load) while F was held
            Assert.IsFalse(FastForward.Evaluate(ref latched, true, true), "still held: stays off");
            Assert.IsFalse(FastForward.Evaluate(ref latched, false, true), "released");
            Assert.IsFalse(latched, "a release clears the latch");
            Assert.IsTrue(FastForward.Evaluate(ref latched, true, true), "pressed again");
        }

        [Test]
        public void TimeScale_PauseWins_ElseSpeedWhileActive_Else1()
        {
            Assert.AreEqual(3f, FastForward.Speed);
            Assert.AreEqual(0f, FastForward.TimeScaleFor(true, true));
            Assert.AreEqual(0f, FastForward.TimeScaleFor(true, false));
            Assert.AreEqual(FastForward.Speed, FastForward.TimeScaleFor(false, true));
            Assert.AreEqual(1f, FastForward.TimeScaleFor(false, false));
        }
    }
}
