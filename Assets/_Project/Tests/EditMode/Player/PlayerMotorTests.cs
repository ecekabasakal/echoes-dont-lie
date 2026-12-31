using Echoes.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests
{
    public class PlayerMotorTests
    {
        const float Dt = 0.02f; // 50 Hz, spec 6.1

        static PlayerTuning Tuning() => new PlayerTuning { coyoteTime = 0.1f, jumpBufferTime = 0.12f };

        static PlayerMotorInput Press(bool held = true) => new PlayerMotorInput(0f, true, held);
        static PlayerMotorInput Hold() => new PlayerMotorInput(0f, false, true);
        static PlayerMotorInput None() => default;

        /// <summary>Flat floor at y = 0; integrates the motor's velocity like a minimal physics step.</summary>
        sealed class FloorSim
        {
            public readonly PlayerMotor Motor = new PlayerMotor(Tuning());
            public Vector2 Pos;
            public Vector2 Vel;
            public bool Grounded => Pos.y <= 0f;

            public void Step(PlayerMotorInput input)
            {
                Vel = Motor.Step(Vel, input, Grounded, Dt);
                Pos += Vel * Dt;
                if (Pos.y < 0f)
                {
                    Pos.y = 0f;
                    if (Vel.y < 0f) Vel.y = 0f;
                }
            }
        }

        [Test]
        public void DefaultForgivenessValuesAreInsideSpecRanges()
        {
            var t = new PlayerTuning();
            Assert.That(t.coyoteTime, Is.InRange(0.06f, 0.12f));
            Assert.That(t.jumpBufferTime, Is.InRange(0.08f, 0.15f));
            Assert.That(t.coyoteTime, Is.EqualTo(0.1f).Within(1e-6f));
            Assert.That(t.jumpBufferTime, Is.EqualTo(0.12f).Within(1e-6f));
        }

        [Test]
        public void GroundedJumpPressJumps()
        {
            var m = new PlayerMotor(Tuning());
            Vector2 v = m.Step(Vector2.zero, Press(), true, Dt);
            Assert.IsTrue(m.JumpedThisStep);
            Assert.That(v.y, Is.EqualTo(m.Tuning.jumpVelocity));
        }

        // Leaves the ground, then presses jump on airborne step n (n * 20 ms after leaving).
        static bool JumpAfterLeavingGround(int airborneStepsBeforePress)
        {
            var m = new PlayerMotor(Tuning());
            Vector2 v = m.Step(Vector2.zero, None(), true, Dt);
            for (int i = 1; i < airborneStepsBeforePress; i++)
            {
                v = m.Step(v, None(), false, Dt);
                Assert.IsFalse(m.JumpedThisStep);
            }
            m.Step(v, Press(), false, Dt);
            return m.JumpedThisStep;
        }

        [TestCase(1)] // 0.02 s
        [TestCase(4)] // 0.08 s
        public void CoyoteTimeAllowsJumpShortlyAfterLeavingGround(int airborneSteps)
        {
            Assert.IsTrue(JumpAfterLeavingGround(airborneSteps));
        }

        [TestCase(6)]  // 0.12 s
        [TestCase(20)] // 0.40 s
        public void CoyoteTimeExpiresAfterWindow(int airborneSteps)
        {
            Assert.IsFalse(JumpAfterLeavingGround(airborneSteps));
        }

        // The configured 0.10 s is the real window: 5 steps of 20 ms after leaving the ground still jump.
        [Test]
        public void CoyoteEdge_PressOnFifthAirborneStepJumps_SixthDoesNot()
        {
            Assert.IsTrue(JumpAfterLeavingGround(5), "0.10 s after leaving the ground");
            Assert.IsFalse(JumpAfterLeavingGround(6), "0.12 s after leaving the ground");
        }

        // Presses jump in the air, then lands n steps (n * 20 ms) later.
        static bool LandingJumpsAfterBufferedPress(int stepsUntilLanding)
        {
            var m = new PlayerMotor(Tuning());
            Vector2 v = new Vector2(0f, -5f);
            v = m.Step(v, Press(false), false, Dt);
            Assert.IsFalse(m.JumpedThisStep, "pressing in the air without coyote time must not jump");
            for (int i = 1; i < stepsUntilLanding; i++)
            {
                v = m.Step(v, None(), false, Dt);
                Assert.IsFalse(m.JumpedThisStep);
            }
            m.Step(v, None(), true, Dt);
            return m.JumpedThisStep;
        }

        [TestCase(1)] // 0.02 s
        [TestCase(3)] // 0.06 s
        [TestCase(5)] // 0.10 s
        public void JumpBufferTriggersJumpOnLanding(int stepsUntilLanding)
        {
            Assert.IsTrue(LandingJumpsAfterBufferedPress(stepsUntilLanding));
        }

        [TestCase(7)]  // 0.14 s
        [TestCase(25)] // 0.50 s
        public void JumpBufferExpires(int stepsUntilLanding)
        {
            Assert.IsFalse(LandingJumpsAfterBufferedPress(stepsUntilLanding));
        }

        // The configured 0.12 s is the real window: a press 6 steps of 20 ms before landing still jumps.
        [Test]
        public void BufferEdge_PressSixStepsBeforeLandingJumps_SevenDoesNot()
        {
            Assert.IsTrue(LandingJumpsAfterBufferedPress(6), "pressed 0.12 s before landing");
            Assert.IsFalse(LandingJumpsAfterBufferedPress(7), "pressed 0.14 s before landing");
        }

        static float ApexAfterHoldingFor(int holdSteps)
        {
            var sim = new FloorSim();
            sim.Step(None()); // settle on the floor
            sim.Step(Press());
            Assert.IsTrue(sim.Motor.JumpedThisStep);
            float apex = 0f;
            for (int i = 0; i < 200; i++)
            {
                sim.Step(i < holdSteps ? Hold() : None());
                apex = Mathf.Max(apex, sim.Pos.y);
            }
            Assert.IsTrue(sim.Grounded, "should have landed");
            return apex;
        }

        [Test]
        public void VariableJumpEarlyReleaseGivesLowerApex()
        {
            float full = ApexAfterHoldingFor(200);
            float tap = ApexAfterHoldingFor(0);
            float mid = ApexAfterHoldingFor(5);

            var t = new PlayerTuning();
            float ideal = t.jumpVelocity * t.jumpVelocity / (2f * t.Gravity);
            // Discrete integration overshoots v^2 / 2g by at most one step of travel.
            Assert.That(full, Is.InRange(ideal, ideal + t.jumpVelocity * Dt), "full jump apex should match v^2 / 2g");
            Assert.That(mid, Is.LessThan(full - 0.1f));
            Assert.That(tap, Is.LessThan(mid));
            Assert.That(tap, Is.GreaterThan(0.2f), "a tap still gives a small hop");
        }

        [Test]
        public void NoDoubleJumpInTheAir()
        {
            var sim = new FloorSim();
            sim.Step(None());
            sim.Step(Press());
            Assert.IsTrue(sim.Motor.JumpedThisStep);

            int jumps = 1;
            for (int i = 0; i < 200; i++)
            {
                // Mash jump while rising and around the apex (both well above the floor).
                bool press = i == 5 || i == 10 || i == 17 || i == 18;
                float vyBefore = sim.Vel.y;
                sim.Step(press ? Press() : Hold());
                if (sim.Motor.JumpedThisStep) jumps++;
                if (press) Assert.That(sim.Vel.y, Is.LessThan(vyBefore), $"press at step {i} must not add upward velocity");
            }
            Assert.AreEqual(1, jumps);
            Assert.IsTrue(sim.Grounded);
        }

        [Test]
        public void GroundContactWhileRisingFromJumpDoesNotAllowSecondJump()
        {
            // E.g. rising up through an echo's one-way head collider: the probe reports ground.
            var m = new PlayerMotor(Tuning());
            Vector2 v = m.Step(Vector2.zero, Press(), true, Dt);
            Assert.IsTrue(m.JumpedThisStep);
            for (int i = 0; i < 6; i++) v = m.Step(v, Hold(), false, Dt);
            Assert.That(v.y, Is.GreaterThan(0f));

            v = m.Step(v, Press(), true, Dt);
            Assert.IsFalse(m.JumpedThisStep);
            Assert.IsFalse(m.IsGrounded);
        }

        [Test]
        public void ResetClearsCoyoteAndBuffer()
        {
            var m = new PlayerMotor(Tuning());
            m.Step(Vector2.zero, Press(), false, Dt);
            Assert.That(m.JumpBufferTimer, Is.GreaterThan(0f));
            m.Reset();
            Assert.That(m.JumpBufferTimer, Is.EqualTo(0f));
            Assert.That(m.CoyoteTimer, Is.EqualTo(0f));
            m.Step(Vector2.zero, None(), true, Dt);
            Assert.IsFalse(m.JumpedThisStep);
        }

        [Test]
        public void RunReachesMoveSpeedAndStops()
        {
            var m = new PlayerMotor(Tuning());
            Vector2 v = Vector2.zero;
            for (int i = 0; i < 50; i++) v = m.Step(v, new PlayerMotorInput(1f, false, false), true, Dt);
            Assert.That(v.x, Is.EqualTo(m.Tuning.moveSpeed).Within(1e-4f));
            for (int i = 0; i < 50; i++) v = m.Step(v, None(), true, Dt);
            Assert.That(v.x, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void SameInputsGiveSameVelocities()
        {
            var a = new FloorSim();
            var b = new FloorSim();
            for (int i = 0; i < 300; i++)
            {
                var input = new PlayerMotorInput(Mathf.Sin(i * 0.1f), i % 37 == 0, i % 37 < 12);
                a.Step(input);
                b.Step(input);
                Assert.AreEqual(a.Vel, b.Vel);
                Assert.AreEqual(a.Pos, b.Pos);
            }
        }
    }

    public class PlayerGroundProbeTests
    {
        const float HeadTop = 1f;

        [Test]
        public void StandingOnTopOfAnEchoHeadIsGround()
        {
            Assert.IsTrue(PlayerController.CountsAsEchoHeadGround(HeadTop, 0f, HeadTop));
            Assert.IsTrue(PlayerController.CountsAsEchoHeadGround(HeadTop + 0.02f, -3f, HeadTop), "falling onto it");
            Assert.IsTrue(PlayerController.CountsAsEchoHeadGround(HeadTop - 0.04f, 0f, HeadTop), "within the epsilon");
        }

        [Test]
        public void FeetInsideTheHeadStripFromTheSideAreNotGround()
        {
            // Head strip is 0.1 high: feet at its middle entered from the side.
            Assert.IsFalse(PlayerController.CountsAsEchoHeadGround(HeadTop - 0.05f - 1e-3f, 0f, HeadTop));
            Assert.IsFalse(PlayerController.CountsAsEchoHeadGround(HeadTop - 0.08f, -1f, HeadTop));
        }

        [Test]
        public void MovingUpThroughAHeadIsNotGround()
        {
            Assert.IsFalse(PlayerController.CountsAsEchoHeadGround(HeadTop, 2f, HeadTop));
        }

        [Test]
        public void RidingARisingHeadIsGround()
        {
            Assert.IsTrue(PlayerController.CountsAsEchoHeadGround(HeadTop, 3f, HeadTop, headVelocityY: 3f));
            Assert.IsFalse(PlayerController.CountsAsEchoHeadGround(HeadTop, 5f, HeadTop, headVelocityY: 3f));
        }

        // One-way heads (spec 4.3): solid only while the feet are at or above the head's top.
        [Test]
        public void HeadIsSolidOnlyWhileTheFeetAreAtOrAboveItsTop()
        {
            Assert.IsTrue(PlayerController.IsEchoHeadSolid(HeadTop + 1f, HeadTop), "above it: lands on it");
            Assert.IsTrue(PlayerController.IsEchoHeadSolid(HeadTop + 0.015f, HeadTop), "standing on it");
            Assert.IsTrue(PlayerController.IsEchoHeadSolid(HeadTop - 0.04f, HeadTop), "within the epsilon");
        }

        [Test]
        public void HeadIsNotSolidWhileTheFeetAreBelowItsTop()
        {
            Assert.IsFalse(PlayerController.IsEchoHeadSolid(HeadTop - 0.05f - 1e-3f, HeadTop), "inside the strip");
            Assert.IsFalse(PlayerController.IsEchoHeadSolid(HeadTop - 1f, HeadTop), "standing inside the echo (stack)");
            Assert.IsFalse(PlayerController.IsEchoHeadSolid(HeadTop - 2f, HeadTop), "under a stack's top head");
        }

        // Step-up onto an echo head at foot level (developer decision 2026-12-28). Player box x 0..0.8, feet at 1,
        // walking right at 6 tiles/s (0.12 per step); a head x 0.9..1.7 just in reach this step.
        const float StepDt = 0.02f;
        const float C = PlayerController.EchoHeadStepUpClearance;

        [Test]
        public void EchoHeadStepUp_LiftsAWalkingPlayerOntoAHeadJustAboveTheFeet()
        {
            var walkRight = new Vector2(6f, 0f);
            Assert.AreEqual(0.02f + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, walkRight, StepDt, 0.9f, 1.7f, 1.02f), 1e-5f);
            Assert.AreEqual(0.045f + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, walkRight, StepDt, 0.9f, 1.7f, 1.045f), 1e-5f);
            Assert.AreEqual(0.02f + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, new Vector2(-6f, 0f), StepDt, -0.9f, -0.1f, 1.02f), 1e-5f,
                "walking left into it");
            Assert.AreEqual(0.02f + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, Vector2.zero, StepDt, 0.5f, 1.3f, 1.02f), 1e-5f,
                "already overlapping it");
        }

        [Test]
        public void EchoHeadStepUp_Boundaries()
        {
            var walkRight = new Vector2(6f, 0f);
            float eps = PlayerController.EchoHeadTopEpsilon;
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, walkRight, StepDt, 0.9f, 1.7f, 1f), "up == 0: standing level, no lift");
            Assert.AreEqual(eps + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 0f, walkRight, StepDt, 0.9f, 1.7f, eps), 1e-6f,
                "up == EchoHeadTopEpsilon: still solid, lifted");
            float vEps = PlayerController.EchoHeadVelocityEpsilon;
            Assert.AreEqual(0.02f + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, new Vector2(6f, vEps), StepDt, 0.9f, 1.7f, 1.02f), 1e-5f,
                "relative vy == EchoHeadVelocityEpsilon: not rising, lifted");
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(1.7f, 2.5f, 1f, Vector2.zero, StepDt, 0.9f, 1.7f, 1.02f),
                "minX == headMaxX: touching, not overlapping");
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0.1f, 0.9f, 1f, Vector2.zero, StepDt, 0.9f, 1.7f, 1.02f),
                "maxX == headMinX: touching, not overlapping");
        }

        [Test]
        public void EchoHeadStepUp_LeavesEverythingElseAlone()
        {
            var walkRight = new Vector2(6f, 0f);
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0f, 0.8f, 1.01f, walkRight, StepDt, 0.9f, 1.7f, 1f), "standing on or above it");
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, walkRight, StepDt, 0.9f, 1.7f, 1.08f), "too high: not solid, walk through");
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, walkRight, StepDt, 0.95f, 1.75f, 1.02f), "out of reach this step");
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, new Vector2(-6f, 0f), StepDt, 0.9f, 1.7f, 1.02f), "walking away");
            Assert.AreEqual(0f, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, new Vector2(6f, 3f), StepDt, 0.9f, 1.7f, 1.02f), "rising");
            Assert.AreEqual(0.02f + C, PlayerController.EchoHeadStepUp(0f, 0.8f, 1f, new Vector2(6f, 3f), StepDt, 0.9f, 1.7f, 1.02f, 3f), 1e-5f,
                "rising with the head (lift): still lifted");
        }
    }
}
