using System.Collections.Generic;
using Echoes.Audio;
using NUnit.Framework;

namespace Echoes.Tests.Audio
{
    // The "whoops" and landing rule (DECISIONS 2026-12-26): whoops once per fall that starts without a jump and
    // drops at least a tile below the take-off; land after a jump or a fall of at least a tile.
    public class FallSoundRuleTests
    {
        const float Dt = 0.02f;

        readonly List<FallSoundRule.Cue> cues = new List<FallSoundRule.Cue>();
        FallSoundRule rule;

        [SetUp]
        public void SetUp()
        {
            rule = new FallSoundRule();
            cues.Clear();
            Stand(2f, 5);
        }

        void Step(bool grounded, float y, bool jumped = false)
        {
            var cue = rule.Step(grounded, y, jumped);
            if (cue != FallSoundRule.Cue.None) cues.Add(cue);
        }

        void Stand(float y, int steps)
        {
            for (int i = 0; i < steps; i++) Step(true, y);
        }

        // Free fall from `from` to `to` (no jump), then grounded at `to`.
        void Drop(float from, float to)
        {
            float y = from, v = 0f;
            while (true)
            {
                v -= 40f * Dt;
                y += v * Dt;
                if (y <= to) break;
                Step(false, y);
            }
            Stand(to, 3);
        }

        // A jump from `ground` up to `ground + height` and down to `land`.
        void Jump(float ground, float height, float land)
        {
            Step(false, ground, jumped: true);
            int up = 10;
            for (int i = 1; i <= up; i++) Step(false, ground + height * i / up);
            for (float y = ground + height; y > land; y -= 0.25f) Step(false, y);
            Stand(land, 3);
        }

        [Test]
        public void WalkingOffALedge_OneTileOrMore_Whoops_ThenLands()
        {
            Drop(2f, -1f);
            CollectionAssert.AreEqual(new[] { FallSoundRule.Cue.Whoops, FallSoundRule.Cue.Land }, cues);
        }

        [Test]
        public void ALongFall_WhoopsOnlyOnce()
        {
            Drop(10f, 0f);
            Assert.AreEqual(1, cues.FindAll(c => c == FallSoundRule.Cue.Whoops).Count);
        }

        [Test]
        public void WhoopsComesAfterOneTileOfDrop()
        {
            Step(false, 1.5f);
            Step(false, 1.05f);
            Assert.IsEmpty(cues, "less than a tile below the take-off");
            Step(false, 1f);
            CollectionAssert.AreEqual(new[] { FallSoundRule.Cue.Whoops }, cues);
        }

        [Test]
        public void ASmallStepDown_IsSilent()
        {
            Drop(2f, 1.5f);
            Drop(1.5f, 1f);
            Assert.IsEmpty(cues);
        }

        [Test]
        public void AJump_LandsWithoutWhoops_EvenWhenLandingLower()
        {
            Jump(2f, 2.5f, -1f);
            CollectionAssert.AreEqual(new[] { FallSoundRule.Cue.Land }, cues);
        }

        [Test]
        public void AJumpOntoAHigherLedge_Lands()
        {
            Jump(2f, 2.5f, 4f);
            CollectionAssert.AreEqual(new[] { FallSoundRule.Cue.Land }, cues);
        }

        [Test]
        public void ACoyoteJumpAfterWalkingOff_IsAJump()
        {
            Step(false, 1.95f);
            Step(false, 1.9f, jumped: true);
            for (float y = 3f; y > -2f; y -= 0.25f) Step(false, y);
            Stand(-2f, 2);
            CollectionAssert.AreEqual(new[] { FallSoundRule.Cue.Land }, cues);
        }

        [Test]
        public void WalkingOverEchoHeads_TinyGaps_AreSilent()
        {
            float y = 2f;
            for (int i = 0; i < 50; i++)
            {
                Step(i % 3 != 0, y);           // grounded flickers off for a step
                y -= i % 3 == 0 ? 0.05f : 0f;  // and drops a little each time
            }
            Assert.IsEmpty(cues);
        }

        [Test]
        public void AfterReset_TheSpawnDropIsSilent_UntilOnTheGround()
        {
            Drop(2f, -1f);
            cues.Clear();
            rule.Reset();
            for (float yy = 5f; yy > 1f; yy -= 0.3f) Step(false, yy); // spawned in the air, falls 4 tiles
            Stand(1f, 3);
            Assert.IsEmpty(cues, "no whoops or land after a reset until grounded once");
            Drop(1f, -0.5f);
            CollectionAssert.AreEqual(new[] { FallSoundRule.Cue.Whoops, FallSoundRule.Cue.Land }, cues);
        }

        [Test]
        public void StandingStill_IsSilent()
        {
            Stand(2f, 200);
            Assert.IsEmpty(cues);
        }
    }
}
