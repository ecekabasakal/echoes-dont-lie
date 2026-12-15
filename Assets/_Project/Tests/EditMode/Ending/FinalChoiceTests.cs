using System.Collections.Generic;
using Echoes.Ending;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Ending
{
    public class FinalChoiceTests
    {
        const float Hz = 50f;
        static readonly Vector2 Spawn = new Vector2(16.5f, 4.5f);

        static FinalInput Still(bool enabled = true) => new FinalInput { InputEnabled = enabled, Position = Spawn };

        static FinalChoice Armed(float seconds = 15f)
        {
            var c = new FinalChoice(seconds, Hz);
            c.FixedStep(Still());
            Assert.IsTrue(c.Armed);
            return c;
        }

        [Test]
        public void Countdown_ObeysAfterExactlyTheRoomLoopLength()
        {
            var c = new FinalChoice(15f, Hz);
            int obeyed = 0, disobeyed = 0;
            c.Obeyed += () => obeyed++;
            c.Disobeyed += () => disobeyed++;
            Assert.AreEqual(750, c.CountdownSteps);
            Assert.AreEqual(15, c.WholeSecondsLeft);

            for (int i = 0; i < 749; i++) c.FixedStep(Still());
            Assert.AreEqual(FinalChoice.State.Countdown, c.Current);
            Assert.AreEqual(1, c.WholeSecondsLeft);

            c.FixedStep(Still());
            Assert.AreEqual(FinalChoice.State.Obeyed, c.Current);
            Assert.AreEqual(0, c.WholeSecondsLeft);
            Assert.AreEqual(1, obeyed);

            for (int i = 0; i < 10; i++) c.FixedStep(new FinalInput { InputEnabled = true, MoveX = 1f, Position = Spawn + Vector2.right * 3f });
            Assert.AreEqual(FinalChoice.State.Obeyed, c.Current, "decided once");
            Assert.AreEqual(1, obeyed);
            Assert.AreEqual(0, disobeyed);
        }

        [Test]
        public void Countdown_ShowsWholeSecondsCountingDown()
        {
            var c = new FinalChoice(15f, Hz);
            c.FixedStep(Still());
            Assert.AreEqual(15, c.WholeSecondsLeft, "14.98 s left still shows 15");
            for (int i = 1; i < 50; i++) c.FixedStep(Still());
            Assert.AreEqual(14, c.WholeSecondsLeft);
        }

        [Test]
        public void Cues_FireAtTenAndFiveSecondsLeft_OnceEach()
        {
            var c = new FinalChoice(15f, Hz);
            var cues = new List<(int seconds, int step)>();
            c.Cue += s => cues.Add((s, c.Step));
            for (int i = 0; i < 750; i++) c.FixedStep(Still());
            Assert.AreEqual(2, cues.Count);
            Assert.AreEqual((10, 250), cues[0]);
            Assert.AreEqual((5, 500), cues[1]);
        }

        [Test]
        public void Cues_StopOnceThePlayerMoved()
        {
            var c = Armed();
            int cues = 0;
            c.Cue += _ => cues++;
            c.FixedStep(new FinalInput { InputEnabled = true, MoveX = -1f, Position = Spawn });
            for (int i = 0; i < 800; i++) c.FixedStep(Still());
            Assert.AreEqual(FinalChoice.State.Disobeyed, c.Current);
            Assert.AreEqual(0, cues);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        [TestCase(0.25f)]
        public void MoveInput_IsDisobeying(float moveX)
        {
            var c = Armed();
            int disobeyed = 0;
            c.Disobeyed += () => disobeyed++;
            c.FixedStep(new FinalInput { InputEnabled = true, MoveX = moveX, Position = Spawn });
            Assert.AreEqual(FinalChoice.State.Disobeyed, c.Current);
            Assert.AreEqual(1, disobeyed);
        }

        [Test]
        public void TinyStickDrift_IsNotAMove()
        {
            var c = Armed();
            for (int i = 0; i < 100; i++) c.FixedStep(new FinalInput { InputEnabled = true, MoveX = FinalChoice.MoveInputThreshold, Position = Spawn });
            Assert.AreEqual(FinalChoice.State.Countdown, c.Current);
        }

        [Test]
        public void JumpPress_IsDisobeying()
        {
            var c = Armed();
            c.FixedStep(new FinalInput { InputEnabled = true, JumpPressed = true, JumpHeld = true, Position = Spawn });
            Assert.AreEqual(FinalChoice.State.Disobeyed, c.Current);
        }

        [Test]
        public void InputWhileDisabled_IsNotAMove_PositionStillIs()
        {
            var c = Armed();
            c.FixedStep(new FinalInput { InputEnabled = false, MoveX = 1f, JumpPressed = true, Position = Spawn });
            Assert.AreEqual(FinalChoice.State.Countdown, c.Current, "paused / between rooms");
            c.FixedStep(new FinalInput { InputEnabled = false, Position = Spawn + new Vector2(0.2f, 0f) });
            Assert.AreEqual(FinalChoice.State.Disobeyed, c.Current);
        }

        [Test]
        public void Position_SidewaysOrUpBeyondEpsilon_IsAMove_FallingIsNot()
        {
            float e = FinalChoice.PositionEpsilon;
            Assert.IsFalse(FinalChoice.IsMove(Spawn, new FinalInput { Position = Spawn + new Vector2(e * 0.8f, e * 0.8f) }));
            Assert.IsTrue(FinalChoice.IsMove(Spawn, new FinalInput { Position = Spawn + new Vector2(e * 1.2f, 0f) }));
            Assert.IsTrue(FinalChoice.IsMove(Spawn, new FinalInput { Position = Spawn + new Vector2(-e * 1.2f, 0f) }));
            Assert.IsTrue(FinalChoice.IsMove(Spawn, new FinalInput { Position = Spawn + new Vector2(0f, e * 1.2f) }));
            Assert.IsFalse(FinalChoice.IsMove(Spawn, new FinalInput { Position = Spawn + new Vector2(0f, -1f) }));
        }

        [Test]
        public void KeyHeldFromThePreviousRoom_DoesNotCount_UntilReleased()
        {
            var c = new FinalChoice(15f, Hz);
            var held = new FinalInput { InputEnabled = false, MoveX = 1f, Position = Spawn };
            for (int i = 0; i < 10; i++) c.FixedStep(held);
            Assert.IsFalse(c.Armed);
            Assert.AreEqual(FinalChoice.State.Countdown, c.Current);
            Assert.AreEqual(10, c.Step, "the countdown runs meanwhile");

            var released = new FinalInput { InputEnabled = false, Position = Spawn + new Vector2(0.01f, 0f) };
            c.FixedStep(released);
            Assert.IsTrue(c.Armed);
            Assert.AreEqual(released.Position, c.Anchor);
            c.FixedStep(Still());
            Assert.AreEqual(FinalChoice.State.Countdown, c.Current, "0.01 from the anchor");
        }

        [Test]
        public void KeyHeldPastTheGrace_Arms_ThenCountsAsAMove()
        {
            var c = new FinalChoice(15f, Hz);
            int grace = Mathf.CeilToInt(FinalChoice.ArmGraceSeconds * Hz - 1e-3f);
            for (int i = 0; i < grace; i++) c.FixedStep(new FinalInput { InputEnabled = false, MoveX = 1f, Position = Spawn });
            Assert.IsFalse(c.Armed);
            c.FixedStep(new FinalInput { InputEnabled = false, MoveX = 1f, Position = Spawn });
            Assert.IsTrue(c.Armed);
            Assert.AreEqual(FinalChoice.State.Countdown, c.Current);
            c.FixedStep(new FinalInput { InputEnabled = true, MoveX = 1f, Position = Spawn });
            Assert.AreEqual(FinalChoice.State.Disobeyed, c.Current);
        }

        [Test]
        public void MoveInTheLastStep_DisobeyWins()
        {
            var c = new FinalChoice(15f, Hz);
            int obeyed = 0;
            c.Obeyed += () => obeyed++;
            for (int i = 0; i < 749; i++) c.FixedStep(Still());
            c.FixedStep(new FinalInput { InputEnabled = true, MoveX = 1f, Position = Spawn });
            Assert.AreEqual(FinalChoice.State.Disobeyed, c.Current);
            Assert.AreEqual(0, obeyed);
        }

        [Test]
        public void Countdown_UsesTheRoomLength()
        {
            var c = new FinalChoice(3f, Hz);
            Assert.AreEqual(150, c.CountdownSteps);
            int cues = 0;
            c.Cue += _ => cues++;
            for (int i = 0; i < 150; i++) c.FixedStep(Still());
            Assert.AreEqual(FinalChoice.State.Obeyed, c.Current);
            Assert.AreEqual(0, cues, "cues beyond the countdown never fire");
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FinalChoice(0f, Hz));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FinalChoice(15f, 0f));
        }
    }
}
