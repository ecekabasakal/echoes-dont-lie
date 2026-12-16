using Echoes.Audio;
using Echoes.Loop;
using Echoes.Recording;
using Echoes.Tests.Narrator;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Audio
{
    // GameSfx's hooks (release fix: no echo-created sound in WebGL). Driven without Play mode: the loop is
    // stepped by hand, echoes are killed directly.
    public class GameSfxTests
    {
        GameObject root;
        LoopManager loop;
        EchoSpawner spawner;
        GameSfx sfx;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("GameSfxTests");
            loop = root.AddComponent<LoopManager>();
            spawner = NarratorRoomFixture.Spawner(root.transform, new Vector2(1f, 1f));
            loop.EchoSpawner = spawner;
            loop.Controller.Configure(2f, 2);
            loop.Controller.RecordSource = new TestRecordSource(Vector2.zero);
            loop.Controller.Begin();
            sfx = root.AddComponent<GameSfx>();
            sfx.Bind(null, loop, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        void RunMinLoop()
        {
            for (int i = 0; i < loop.Controller.MinLoopSteps; i++) loop.Controller.FixedStep();
        }

        [Test]
        public void EndingALoopWithAnEcho_PlaysTheEchoSound()
        {
            RunMinLoop();
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(1, loop.Controller.EchoesUsed);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoCreated));
            Assert.AreEqual(SfxSound.EchoCreated, sfx.LastPlayed);
        }

        [Test]
        public void ALoopTooShortForAnEcho_PlaysNoEchoSound()
        {
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(0, loop.Controller.EchoesUsed);
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.EchoCreated));
        }

        [Test]
        public void DeathAndEchoCreated_InTheSameMoment_BothPlay_OnTheirOwnSources()
        {
            RunMinLoop();
            spawner.GetActive(0).Kill();           // a death ...
            loop.EndLoop(LoopEndReason.Death);
            loop.Controller.FixedStep();           // ... and the echo created, same frame (same unscaled time)
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Death));
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoCreated));
            Assert.AreNotSame(sfx.SourceFor(SfxSound.Death), sfx.SourceFor(SfxSound.EchoCreated),
                "one voice per sound: nothing cuts or replaces the chime");
            Assert.AreSame(sfx.ClipFor(SfxSound.EchoCreated), sfx.SourceFor(SfxSound.EchoCreated).clip);
        }

        [Test]
        public void TheSameSoundTwiceInOneMoment_PlaysOnce()
        {
            sfx.Play(SfxSound.Jump);
            sfx.Play(SfxSound.Jump);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Jump));
        }

        [Test]
        public void EverySound_HasANonEmptyClip_AndItsOwnSource()
        {
            foreach (SfxSound s in System.Enum.GetValues(typeof(SfxSound)))
            {
                Assert.IsNotNull(sfx.ClipFor(s), s.ToString());
                Assert.Greater(sfx.ClipFor(s).samples, 0, s.ToString());
                Assert.IsNotNull(sfx.SourceFor(s), s.ToString());
                Assert.AreEqual(0f, sfx.SourceFor(s).spatialBlend, "2D");
            }
            Assert.AreEqual(4, root.GetComponents<AudioSource>().Length);
        }
    }
}
