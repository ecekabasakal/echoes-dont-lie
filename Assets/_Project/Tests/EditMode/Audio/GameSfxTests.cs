using System.Collections.Generic;
using Echoes.Audio;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Loop;
using Echoes.Narrator;
using Echoes.Recording;
using Echoes.Tests.Narrator;
using Echoes.UI;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Echoes.Tests.Audio
{
    // GameSfx's hooks: each event plays exactly one sound, the right one. Driven without Play mode: the loop is
    // stepped by hand, world objects are refreshed with explicit overlaps, the clock is fixed.
    public class GameSfxTests
    {
        GameObject root;
        LoopManager loop;
        EchoSpawner spawner;
        GameSfx sfx;
        LoadedRoom room;
        float now;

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
            now = 100f;
            sfx.Clock = () => now;
            sfx.Bind(null, loop, null);
            room = new LoadedRoom(null, root.transform, null);
        }

        [TearDown]
        public void TearDown()
        {
            sfx.Unbind();
            Object.DestroyImmediate(root);
        }

        void RunMinLoop()
        {
            for (int i = 0; i < loop.Controller.MinLoopSteps; i++) loop.Controller.FixedStep();
        }

        int Total => sfx.TotalPlays;

        PressurePlate MakePlate()
        {
            var plate = new GameObject("Plate").AddComponent<PressurePlate>();
            plate.transform.SetParent(root.transform);
            plate.Build(Vector2.one);
            room.Plates.Add(plate);
            return plate;
        }

        Door MakeDoor(params PressurePlate[] plates)
        {
            var door = new GameObject("Door").AddComponent<Door>();
            door.transform.SetParent(root.transform);
            door.Build(new Vector2(1f, 3f));
            door.SetLinks(DoorLogic.Or, plates);
            room.Doors.Add(door);
            return door;
        }

        Exit MakeExit(bool fake)
        {
            var exit = new GameObject("Exit").AddComponent<Exit>();
            exit.transform.SetParent(root.transform);
            exit.Build(new Vector2(1f, 2f), fake);
            exit.Bind(loop);
            room.Exits.Add(exit);
            return exit;
        }

        static List<Collider2D> On(params Collider2D[] c) => new List<Collider2D>(c);
        static readonly List<Collider2D> Nobody = new List<Collider2D>();

        // ---------- loop end, echo created, deaths ----------

        [Test]
        public void ManualEnd_WithAnEcho_PlaysRewindAndChime_Once()
        {
            RunMinLoop();
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(1, loop.Controller.EchoesUsed);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LoopEndEcho));
            Assert.AreEqual(1, Total, "one clip: nothing else");
            Assert.AreEqual(SfxSound.LoopEndEcho, sfx.LastPlayed);
        }

        [Test]
        public void Timeout_WithAnEcho_PlaysRewindAndChime()
        {
            for (int i = 0; i <= loop.Controller.StepsPerLoop; i++) loop.Controller.FixedStep();
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LoopEndEcho));
            Assert.AreEqual(1, Total);
        }

        [Test]
        public void ALoopTooShortForAnEcho_PlaysTheRewindOnly()
        {
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(0, loop.Controller.EchoesUsed);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LoopEnd));
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.EchoCreated) + sfx.PlayCount(SfxSound.LoopEndEcho));
        }

        [Test]
        public void EchoLimitReached_PlaysTheRewindOnly()
        {
            loop.Controller.Configure(2f, 0);
            loop.Controller.Begin();
            RunMinLoop();
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LoopEnd));
            Assert.AreEqual(1, Total);
        }

        // The player's own death (PlayerController.Kill needs Awake): PlayMode SfxRunTests.

        [Test]
        public void EchoOnAHazard_PlaysEchoDied_NotThePlayersDeath()
        {
            RunMinLoop();
            spawner.GetActive(0).Kill();
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoDied));
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.Death));
            Assert.AreEqual(1, Total);
        }

        [Test]
        public void EchoDeathAndEchoCreated_InTheSameMoment_BothPlay_OnTheirOwnVoices()
        {
            RunMinLoop();
            spawner.GetActive(0).Kill();
            loop.EndLoop(LoopEndReason.Death);
            loop.Controller.FixedStep();
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoDied));
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoCreated));
            Assert.AreNotSame(sfx.VoiceOf(SfxSound.EchoDied), sfx.VoiceOf(SfxSound.EchoCreated));
            Assert.AreSame(sfx.ClipFor(SfxSound.EchoCreated), sfx.VoiceOf(SfxSound.EchoCreated).clip);
        }

        [Test]
        public void EchoInAClosedDoor_Glitches()
        {
            var door = MakeDoor(MakePlate());
            sfx.BindRoom(room, null);
            var echo = spawner.GetActive(0); // the spawner's echoes are the ones GameSfx watches
            door.Refresh(On(WorldTestUtil.BodyCollider(echo)));
            Assert.IsTrue(echo.IsDead);
            Assert.AreEqual(EchoDeathCause.ClosedDoor, echo.DeathCause);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoGlitch));
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.EchoDied));
            Assert.AreEqual(1, Total);
        }

        // ---------- plates and doors ----------

        [Test]
        public void Plate_OnAndOff_OneClickEach_EchoesQuieter()
        {
            var plate = MakePlate();
            sfx.BindRoom(room, null);
            var player = WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform));
            var echo = WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform));

            plate.Refresh(On(player));
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.PlateOn));
            Assert.AreEqual(1f, sfx.LastVolume);
            plate.Refresh(On(player));
            Assert.AreEqual(1, Total, "no sound while it stays on");

            now += 1f;
            plate.Refresh(Nobody);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.PlateOff));
            Assert.AreEqual(1f, sfx.LastVolume, "the player stepped off");

            now += 1f;
            plate.Refresh(On(echo));
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.PlateOn));
            Assert.AreEqual(SfxLibrary.EchoVolume, sfx.LastVolume, "an echo's press is quieter");
            now += 1f;
            plate.Refresh(Nobody);
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.PlateOff));
            Assert.AreEqual(SfxLibrary.EchoVolume, sfx.LastVolume);
            Assert.AreEqual(4, Total);
        }

        [Test]
        public void Plate_LoopReset_IsSilent()
        {
            var plate = MakePlate();
            sfx.BindRoom(room, null);
            plate.Refresh(On(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform))));
            now += 1f;
            plate.ResetToLoopStart();
            plate.Refresh(Nobody);
            Assert.AreEqual(1, Total, "only the press");
        }

        [Test]
        public void Door_OpenAndClose_OneSoundEach_ResetIsSilent()
        {
            var plate = MakePlate();
            var door = MakeDoor(plate);
            sfx.BindRoom(room, null);
            var echo = WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform));

            plate.Refresh(On(echo));
            door.Refresh(Nobody);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.DoorOpen));
            door.Refresh(Nobody);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.DoorOpen), "stays open: no sound");

            now += 1f;
            plate.Refresh(Nobody);
            door.Refresh(Nobody);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.DoorClose));

            now += 1f;
            plate.Refresh(On(echo));
            door.Refresh(Nobody);
            now += 1f;
            door.ResetToLoopStart();
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.DoorOpen));
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.DoorClose), "a loop reset closes silently");
        }

        [Test]
        public void ManyDoorsAndPlates_InOneStep_PlayOnceEach()
        {
            var plates = new[] { MakePlate(), MakePlate(), MakePlate() };
            var doors = new[] { MakeDoor(plates[0]), MakeDoor(plates[1]), MakeDoor(plates[2]) };
            sfx.BindRoom(room, null);
            var echo = WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform));
            foreach (var p in plates) p.Refresh(On(echo));
            foreach (var d in doors) d.Refresh(Nobody);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.PlateOn));
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.DoorOpen));

            // Within the door's repeat guard: still once. After it: again.
            now += SfxLibrary.For(SfxSound.DoorOpen).MinInterval * 0.4f;
            foreach (var p in plates) p.Refresh(Nobody);
            foreach (var d in doors) d.Refresh(Nobody);
            now += SfxLibrary.For(SfxSound.DoorOpen).MinInterval * 0.4f;
            foreach (var p in plates) p.Refresh(On(echo));
            foreach (var d in doors) d.Refresh(Nobody);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.DoorOpen), "rate-limited");
            now += 1f;
            foreach (var p in plates) p.Refresh(Nobody);
            foreach (var d in doors) d.Refresh(Nobody);
            now += 1f;
            foreach (var p in plates) p.Refresh(On(echo));
            foreach (var d in doors) d.Refresh(Nobody);
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.DoorOpen));
        }

        // ---------- exits, crash, lies ----------

        [Test]
        public void RealExit_PlaysRoomComplete_OncePerRoom()
        {
            var exit = MakeExit(false);
            sfx.BindRoom(room, null);
            var player = WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform));
            exit.Enter(player);
            now += 1f;
            exit.Enter(player);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.RoomComplete));
            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform)));
            Assert.AreEqual(1, Total, "an echo in the real exit does nothing");
        }

        [Test]
        public void FakeExit_Player_Vanishes_ThenNoRewind()
        {
            var exit = MakeExit(true);
            sfx.BindRoom(room, null);
            RunMinLoop();
            exit.Enter(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.FakeExit));
            Assert.AreEqual(1f, sfx.LastVolume);
            loop.Controller.FixedStep(); // the loop ends (Manual) and the attempt becomes an echo
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoCreated));
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.LoopEnd) + sfx.PlayCount(SfxSound.LoopEndEcho));
            Assert.AreEqual(2, Total);

            // The next loop's R ends with the rewind again.
            now += 1f;
            RunMinLoop();
            loop.EndLoop(LoopEndReason.Manual);
            loop.Controller.FixedStep();
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LoopEndEcho));
        }

        [Test]
        public void FakeExit_Echo_VanishesQuieter_AndNoDeathSound()
        {
            var exit = MakeExit(true);
            sfx.BindRoom(room, null);
            var echo = spawner.GetActive(0);
            exit.Enter(WorldTestUtil.BodyCollider(echo));
            Assert.AreEqual(EchoDeathCause.FakeExit, echo.DeathCause);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.FakeExit));
            Assert.AreEqual(SfxLibrary.EchoVolume, sfx.LastVolume);
            Assert.AreEqual(1, Total, "no echo-died or glitch on top");
        }

        [Test]
        public void CrashRoomLoad_PlaysTheCrash_AndCloseGame_PlaysTheWahWah()
        {
            var def = LevelParser.Parse(Echoes.Tests.Levels.LevelFixtures.CrashRoom, "crash").Definition;
            var crash = LevelLoader.Build(def, root.transform, loop);
            try
            {
                sfx.BindRoom(crash, null);
                Assert.AreEqual(1, sfx.PlayCount(SfxSound.FakeCrash));
                now += 1f;
                RunMinLoop();
                crash.CloseButtons[0].Touch(WorldTestUtil.BodyCollider(WorldTestUtil.MakePlayer(root.transform)));
                Assert.AreEqual(1, sfx.PlayCount(SfxSound.Death));
                loop.Controller.FixedStep();
                Assert.AreEqual(1, sfx.PlayCount(SfxSound.EchoCreated), "ends like a death: chime only");
                Assert.AreEqual(3, Total);
            }
            finally
            {
                sfx.UnbindRoom();
                crash.Unload();
            }
        }

        [Test]
        public void OrdinaryRoomLoad_IsSilent()
        {
            MakePlate();
            MakeDoor(room.Plates[0]);
            MakeExit(false);
            sfx.BindRoom(room, null);
            Assert.AreEqual(0, Total);
        }

        [Test]
        public void LieCaught_PlaysOncePerLie()
        {
            var queue = new NarratorQueue();
            var narration = new RoomNarration(NarratorRoomFixture.Scripts().Get("Narrator_T"), queue, new LieLedger());
            narration.Begin();
            sfx.BindRoom(room, narration);
            narration.EchoTouched(LieSubjects.Plate);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LieCaught));
            now += 1f;
            narration.EchoTouched(LieSubjects.Plate);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LieCaught), "already caught");
        }

        [Test]
        public void UnbindRoom_StopsListening()
        {
            var plate = MakePlate();
            sfx.BindRoom(room, null);
            sfx.UnbindRoom();
            plate.Refresh(On(WorldTestUtil.BodyCollider(WorldTestUtil.MakeEcho(root.transform))));
            Assert.AreEqual(0, Total);
        }

        // ---------- narrator ----------

        [Test]
        public void NarratorLineStart_PlaysTheLineCue()
        {
            var narrator = NarratorDirector.Create(root.transform);
            sfx.Bind(null, loop, narrator);
            narrator.Queue.Enqueue(new NarratorLine("One."));
            narrator.Queue.Enqueue(new NarratorLine("Two."));
            narrator.Queue.Tick(0.01f);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.LineCue));
            now += 5f;
            narrator.Queue.Tick(5f); // types the rest
            narrator.Queue.Tick(5f); // hold over: the next line starts
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.LineCue));
        }

        // ---------- endings ----------

        [Test]
        public void Endings_ObeyAndDisobey_PlayTheirCue()
        {
            var obey = new FinalChoice(0.1f, 50f);
            sfx.BindFinal(obey);
            var still = new FinalInput { InputEnabled = true };
            for (int i = 0; i < 10 && obey.Current == FinalChoice.State.Countdown; i++) obey.FixedStep(still);
            Assert.AreEqual(FinalChoice.State.Obeyed, obey.Current);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EndingObey));
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.EndingDisobey));

            var disobey = new FinalChoice(5f, 50f);
            sfx.BindFinal(disobey);
            disobey.FixedStep(still);                                         // arms
            disobey.FixedStep(new FinalInput { InputEnabled = true, MoveX = 1f });
            Assert.AreEqual(FinalChoice.State.Disobeyed, disobey.Current);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.EndingDisobey));
            Assert.AreEqual(2, Total);
        }

        // ---------- the player's jump, whoops and landing ----------

        [Test]
        public void PlayerSteps_WhoopsOnALedge_LandAfter_NothingForAStepDown()
        {
            for (int i = 0; i < 3; i++) sfx.StepPlayer(true, 2f, false);
            sfx.StepPlayer(false, 1.8f, false);
            sfx.StepPlayer(false, 1.4f, false);
            Assert.AreEqual(0, Total, "a small step-down so far");
            sfx.StepPlayer(true, 1.4f, false);
            Assert.AreEqual(0, Total, "landing after a small step-down is silent");

            sfx.StepPlayer(false, 1f, false);
            sfx.StepPlayer(false, 0.3f, false);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Fall));
            sfx.StepPlayer(false, -2f, false);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Fall), "once per fall");
            sfx.StepPlayer(true, -2f, false);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Land));

            now += 1f;
            sfx.StepPlayer(false, -2f, true); // a jump: no whoops, a land at the end
            sfx.StepPlayer(false, 0f, false);
            sfx.StepPlayer(false, -4f, false);
            sfx.StepPlayer(true, -4f, false);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Fall));
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.Land));
        }

        [Test]
        public void Jump_PlaysTheJumpSound_ViaTheEvent()
        {
            sfx.Play(SfxSound.Jump);
            sfx.Play(SfxSound.Jump);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.Jump), "repeat guard");
        }

        // ---------- menus ----------

        [Test]
        public void Menu_Confirm_AndMove_PlayOnTheCurrentPlayer()
        {
            Assert.AreSame(sfx, GameSfx.Current);
            var menu = MenuView.Create(root.transform, Vector2.zero, Vector2.zero, 200f);
            int submitted = 0;
            var a = menu.Add("A", () => submitted++);
            menu.Add("B", null);

            a.Button.onClick.Invoke();
            Assert.AreEqual(1, submitted);
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.UiConfirm));

            a.OnSelect(new BaseEventData(null)); // a menu selecting its first entry
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.UiMove));
            a.OnSelect(new AxisEventData(null)); // the player moved the selection
            Assert.AreEqual(1, sfx.PlayCount(SfxSound.UiMove));
        }

        // ---------- clips, voices ----------

        [Test]
        public void EverySound_HasANonEmptyClip()
        {
            foreach (SfxSound s in System.Enum.GetValues(typeof(SfxSound)))
            {
                Assert.IsNotNull(sfx.ClipFor(s), s.ToString());
                Assert.Greater(sfx.ClipFor(s).samples, 0, s.ToString());
                Assert.AreEqual(SfxSynth.SampleRate, sfx.ClipFor(s).frequency, s.ToString());
            }
            for (int i = 0; i < SfxLibrary.BlipRatios.Length; i++) Assert.IsNotNull(sfx.ClipFor(SfxSound.Blip, i));
            Assert.AreEqual(GameSfx.VoiceCount, root.GetComponents<AudioSource>().Length);
            foreach (var v in sfx.Voices) Assert.AreEqual(0f, v.spatialBlend, "2D");
        }

        [Test]
        public void Voices_AreLimited_TheLeastImportantGivesWay()
        {
            var order = new[]
            {
                SfxSound.Blip, SfxSound.PlateOn, SfxSound.Land, SfxSound.DoorOpen, SfxSound.Jump, SfxSound.LoopEnd,
            };
            foreach (var s in order) Assert.IsTrue(sfx.Play(s), s.ToString());
            var blipVoice = sfx.VoiceOf(SfxSound.Blip);

            Assert.IsTrue(sfx.Play(SfxSound.Death), "an important sound takes a voice");
            Assert.AreSame(blipVoice, sfx.VoiceOf(SfxSound.Death), "from the least important (the blip)");
            Assert.AreEqual(GameSfx.VoiceCount, root.GetComponents<AudioSource>().Length, "no new voices");

            now += 5f; // everything has finished
            var important = new[]
            {
                SfxSound.Death, SfxSound.LieCaught, SfxSound.RoomComplete, SfxSound.FakeCrash, SfxSound.EndingObey,
                SfxSound.EchoCreated,
            };
            foreach (var s in important) Assert.IsTrue(sfx.Play(s), s.ToString());
            Assert.IsFalse(sfx.Play(SfxSound.UiMove), "a minor sound does not cut more important ones");
            Assert.AreEqual(0, sfx.PlayCount(SfxSound.UiMove));
            var chimeVoice = sfx.VoiceOf(SfxSound.EchoCreated);
            Assert.IsTrue(sfx.Play(SfxSound.EndingDisobey));
            Assert.AreSame(chimeVoice, sfx.VoiceOf(SfxSound.EndingDisobey), "the least important of them gives way");

            now += 5f;
            Assert.IsTrue(sfx.Play(SfxSound.UiMove));
        }

        [Test]
        public void TheSameSound_RestartsItsOwnVoice()
        {
            sfx.Play(SfxSound.Jump);
            var voice = sfx.VoiceOf(SfxSound.Jump);
            now += SfxLibrary.For(SfxSound.Jump).MinInterval + 0.01f;
            sfx.Play(SfxSound.Jump);
            Assert.AreEqual(2, sfx.PlayCount(SfxSound.Jump));
            Assert.AreSame(voice, sfx.VoiceOf(SfxSound.Jump), "never stacks copies of itself");
        }

        // ---------- fast-forward ----------

        [Test]
        public void Pitch_PlaysNewSoundsFasterAndHigher_AndTheirVoicesFreeUpSooner()
        {
            sfx.Pitch = Echoes.Core.FastForward.SfxPitch;
            Assert.IsTrue(sfx.Play(SfxSound.LoopEnd));
            Assert.AreEqual(Echoes.Core.FastForward.SfxPitch, sfx.VoiceOf(SfxSound.LoopEnd).pitch, 1e-6f);

            // The voice is free once the sped-up clip has finished (at pitch 1 it would still play): the next sound
            // takes it (free voices are taken in order) instead of another one.
            var voice = sfx.VoiceOf(SfxSound.LoopEnd);
            now += sfx.ClipFor(SfxSound.LoopEnd).length / Echoes.Core.FastForward.SfxPitch + 0.01f;
            Assert.IsTrue(sfx.Play(SfxSound.Jump));
            Assert.AreSame(voice, sfx.VoiceOf(SfxSound.Jump));

            sfx.Pitch = 1f;
            now += 5f;
            Assert.IsTrue(sfx.Play(SfxSound.Jump));
            Assert.AreEqual(1f, sfx.VoiceOf(SfxSound.Jump).pitch, "back to normal");
        }

        [Test]
        public void Unbind_ResetsThePitch()
        {
            sfx.Pitch = Echoes.Core.FastForward.SfxPitch;
            sfx.Unbind();
            Assert.AreEqual(1f, sfx.Pitch);
            sfx.Bind(null, loop, null);
        }
    }
}
