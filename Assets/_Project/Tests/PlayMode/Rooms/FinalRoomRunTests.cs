using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echoes.Core;
using Echoes.Ending;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.UI;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoes.Tests
{
    // Room 3-4 and the ending through the real Game setup (GameManager, the game's narrator data), with physics.
    // "Moving" is driven by moving the player (position change), since tests have no keyboard; the input part
    // of the move rule is covered by FinalChoiceTests (EditMode).
    public class FinalRoomRunTests
    {
        const string SaveKey = "echoes.tests.finalRoomRun";
        const float TimeoutSeconds = 40f;

        const string ShortRoom = @"id: fr
title: Before The End
loop: 15
maxEchoes: 0
---
########
#......#
#......#
#P....X#
########
---
legend:
# wall
P spawn
X exit
";

        const string NarratedRoom = @"id: fr
title: Before The End
loop: 15
maxEchoes: 0
narrator: Narrator_FR
---
########
#......#
#......#
#P....X#
########
---
legend:
# wall
P spawn
X exit
";

        const string CompletedLine = "So now you watch yourself. Good. Keep watching."; // as 3-2's

        GameObject go;
        GameManager game;
        SaveData save;

        static RoomSource FileSource(string id)
        {
            string path = Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt");
            return new RoomSource("Levels/" + id + ".txt", File.ReadAllText(path));
        }

        // lies: a saved lie ledger to start with (2 told, 1 caught), so the summary has something to show.
        IEnumerator StartGame(List<RoomSource> sources, string narratorText = null)
        {
            save = new SaveData(SaveKey);
            save.Clear();
            var lies = new LieLedger();
            lies.MarkTold("Narrator_1_4#0");
            lies.MarkCaught("Narrator_2_1#0");
            save.SaveLies(lies.Serialize());

            go = new GameObject("Game");
            go.SetActive(false);
            game = go.AddComponent<GameManager>();
            game.Configure(sources, save, false);
            go.SetActive(true);
            if (narratorText != null) game.ConfigureNarrator(narratorText);
            yield return null; // Start (game narrator data from Resources)
            game.LoadRoom(0);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (go != null) Object.Destroy(go);
            var eventSystem = GameObject.Find("EventSystem");
            if (eventSystem != null) Object.Destroy(eventSystem);
            save?.Clear();
            save?.Exits.ClearAll(); // exits found survive Clear by design
            save?.Challenge.ClearAll(); // finishing a normal run unlocks challenge mode
        }

        IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        void ShortenEnding()
        {
            var s = game.Final.Sequence;
            s.FillSeconds = 1f;
            s.TextSeconds = 0.5f;
            s.CreditsSeconds = 0.5f;
        }

        [UnityTest]
        public IEnumerator Room3_4_StartsTheCountdown_WithTheFinalInstructionOnTop()
        {
            yield return StartGame(new List<RoomSource> { FileSource("3-4") });
            Assert.IsNotNull(game.Final, "3-4 runs as the final room");
            Assert.IsFalse(game.Loop.IsRunning, "no loop: R and C do nothing");
            Assert.IsFalse(game.Hud.gameObject.activeSelf);
            Assert.AreEqual(NarratorBox.Layout.FinalInstruction, game.Narrator.Box.CurrentLayout);
            Assert.IsTrue(game.Final.View.CountdownVisible);
            Assert.AreEqual("15", game.Final.View.CountdownText);
            yield return WaitUntil(() => game.Narrator.Box.VisibleText.StartsWith("THIS TIME"), "the instruction");
            Assert.IsFalse(game.CurrentRoom.CrackedWalls[0].IsPassable);
            Assert.IsFalse(game.Final.CorridorWhiteVisible, "the white corridor stays hidden until the wall opens");
            Assert.AreEqual(2, game.Ledger.ToldCount, "3-4 tells no counted lie (2 were told before it)");
        }

        // Q29.5 b: the previous room's completed line is not cut when 3-4 loads; the countdown and the
        // instruction wait until it has typed and held (at most PreviousLineHold.MaxSeconds).
        [UnityTest]
        public IEnumerator PreviousRoomsCompletedLine_FinishesBeforeTheCountdownStarts()
        {
            string data = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Narrator/Resources/EchoesNarrator.txt"))
                + "\n[Narrator_FR]\non room-completed: " + CompletedLine + "\n";
            yield return StartGame(new List<RoomSource> { new RoomSource("fr", NarratedRoom), FileSource("3-4") }, data);
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");

            Exit exit = null;
            foreach (var e in game.CurrentRoom.Exits)
                if (!e.IsFake) exit = e;
            game.Player.ResetTo(exit.transform.position);
            yield return WaitUntil(() => game.Final != null, "3-4 to load");
            float loadedAt = Time.time;

            var carried = game.Narrator.Queue.Current;
            Assert.IsNotNull(carried, "the completed line plays on into 3-4");
            Assert.AreEqual(CompletedLine, carried.Text);
            Assert.IsTrue(game.Final.WaitingForPreviousLine);

            yield return WaitUntil(() => game.Final.Choice.Step > 0, "the countdown to start");
            Assert.AreNotSame(carried, game.Narrator.Queue.Current, "the line had finished typing and its hold first");
            Assert.That(Time.time - loadedAt, Is.GreaterThan(1f).And.LessThan(PreviousLineHold.MaxSeconds + 0.5f));
            Assert.AreEqual(FinalChoice.State.Countdown, game.Final.Choice.Current, "nothing counted as moving meanwhile");
            yield return WaitUntil(() => game.Narrator.Box.VisibleText.StartsWith("THIS TIME"), "the instruction after it");
        }

        [UnityTest]
        public IEnumerator Room3_4_WithoutAPreviousLine_StartsTheCountdownAtOnce()
        {
            yield return StartGame(new List<RoomSource> { FileSource("3-4") });
            Assert.IsFalse(game.Final.WaitingForPreviousLine);
            yield return WaitUntil(() => game.Final.Choice.Step > 0, "the countdown to start");
        }

        [UnityTest]
        public IEnumerator Obey_NoMoveFor15Seconds_FillsWithEchoes_ThenEndingCreditsSummary()
        {
            yield return StartGame(new List<RoomSource> { FileSource("3-4") });
            ShortenEnding();
            Time.timeScale = 4f; // 15 s of countdown in about 4 s
            int toldBefore = game.Ledger.ToldCount;
            int obeySounds = game.Sfx.PlayCount(Echoes.Audio.SfxSound.EndingObey);

            yield return WaitUntil(() => game.Final.Choice.Current != FinalChoice.State.Countdown, "the countdown to end");
            Assert.AreEqual(FinalChoice.State.Obeyed, game.Final.Choice.Current);
            Assert.AreEqual(obeySounds + 1, game.Sfx.PlayCount(Echoes.Audio.SfxSound.EndingObey), "the obey ending sound");
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.Countdown10));
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.Countdown5));
            Assert.IsTrue(game.Narrator.Room.HasFired(NarratorEvent.Obey));
            Assert.IsTrue(game.Final.PlayerIsFaint, "the player becomes a faint echo");
            Assert.IsFalse(game.Player.InputEnabled);
            Assert.Greater(game.Final.FillTotal, 300);
            // Batching: one sorting order per material, so same-material figures draw consecutively.
            var orderOf = new Dictionary<Material, int>();
            foreach (var figure in game.Final.FillFigures)
            {
                var r = figure.GetComponent<SpriteRenderer>();
                if (orderOf.TryGetValue(r.sharedMaterial, out int order)) Assert.AreEqual(order, r.sortingOrder);
                else orderOf[r.sharedMaterial] = r.sortingOrder;
            }
            Assert.AreEqual(4, orderOf.Count, "four echo looks");
            Assert.AreEqual(4, new HashSet<int>(orderOf.Values).Count, "one order per material");

            yield return WaitUntil(() => game.Final.View.EndingTextVisible, "the ending text");
            Assert.AreEqual(game.Final.FillTotal, game.Final.FillVisible, "the screen is full");
            Assert.AreEqual("You stayed. Someone else will use you.", game.Final.View.EndingText);
            yield return null;
            Assert.IsFalse(game.Narrator.Box.IsVisible, "the narrator is gone");

            yield return WaitUntil(() => game.Final.View.Credits.IsShown, "the credits");
            Assert.IsNull(game.CurrentRoom, "the room is gone");
            Assert.IsFalse(game.Player.gameObject.activeSelf);

            yield return WaitUntil(() => game.Final.View.Summary.IsShown, "the summary");
            Assert.IsFalse(game.Final.View.Credits.IsShown);
            Assert.AreEqual(toldBefore, game.Ledger.ToldCount, "3-4 adds nothing to the lie totals");
            Assert.AreEqual("You caught 1 of 2 lies.   EXITS FOUND 0/0", game.Final.View.Summary.NoteText, "only 3-4 here: no exit to find");
            Assert.IsFalse(save.HasSave, "the finished game clears the save");
            Assert.IsFalse(game.IsEndOfDemo);
        }

        [UnityTest]
        public IEnumerator Disobey_Move_OpensTheWall_CorridorEnd_ShowsYouChose()
        {
            yield return StartGame(new List<RoomSource> { FileSource("3-4") });
            ShortenEnding();
            var final = game.Final;
            var wall = game.CurrentRoom.CrackedWalls[0];
            yield return WaitUntil(() => final.Choice.Armed, "the move detector to arm");
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(FinalChoice.State.Countdown, final.Choice.Current, "standing still is not a move");

            game.Player.ResetTo(game.Player.Position + new Vector2(1f, 0f)); // the player moves
            yield return WaitUntil(() => final.Choice.Current != FinalChoice.State.Countdown, "the move to count");
            Assert.AreEqual(FinalChoice.State.Disobeyed, final.Choice.Current);
            Assert.IsTrue(wall.IsPassable);
            Assert.IsTrue(final.CorridorWhiteVisible, "the white corridor shows once the wall opens");
            Assert.IsFalse(wall.GetComponent<BoxCollider2D>().enabled, "the wall is passable");
            Assert.IsTrue(game.Narrator.Box.Glitch);
            // Wait for enough typed characters to compare (batchmode frames are fast: 1 char after the first one).
            yield return WaitUntil(() => game.Narrator.Box.VisibleText.Length >= 4, "the glitched line");
            StringAssert.StartsWith("Do n", game.Narrator.Box.VisibleText);
            Assert.IsFalse(final.EndingStarted);

            // Walk through the wall: from its left side, push the player right along the floor at walking speed
            // (real physics: a solid wall would stop it).
            float y = game.Player.Position.y;
            game.Player.ResetTo(new Vector2(wall.transform.position.x - 1.5f, y));
            var body = game.Player.GetComponent<Rigidbody2D>();
            float deadline = Time.time + 3f;
            while (game.Player.Position.x < final.CorridorStartX + 0.5f && Time.time < deadline)
            {
                body.linearVelocity = new Vector2(game.Player.Tuning.moveSpeed, body.linearVelocity.y);
                yield return new WaitForFixedUpdate();
            }
            Assert.GreaterOrEqual(game.Player.Position.x, final.CorridorStartX + 0.5f, "through the wall");
            yield return null;
            Assert.IsTrue(final.NarratorGone, "no narrator in the corridor");
            Assert.IsFalse(game.Narrator.Box.IsVisible);
            Assert.IsFalse(final.View.CountdownVisible);

            game.Player.ResetTo(final.CorridorEnds[0].transform.position);
            yield return WaitUntil(() => final.View.EndingTextVisible, "the corridor's end");
            Assert.AreEqual("You chose.", final.View.EndingText);
            Assert.IsFalse(game.Player.InputEnabled);

            yield return WaitUntil(() => final.View.Summary.IsShown, "credits, then the summary");
            Assert.AreEqual("You caught 1 of 2 lies.   EXITS FOUND 0/0", final.View.Summary.NoteText, "only 3-4 here: no exit to find");
            Assert.IsFalse(save.HasSave);
        }

        [UnityTest]
        public IEnumerator AfterTheLastRoom_TheFinalRoomLoads_NotTheEndOfDemo()
        {
            yield return StartGame(new List<RoomSource> { new RoomSource("fr", ShortRoom), FileSource("3-4") });
            yield return WaitUntil(() => !game.Bridge.InputBlocked, "input");
            Exit exit = game.CurrentRoom.Exits[0];
            game.Player.ResetTo(exit.transform.position);
            yield return WaitUntil(() => game.RoomIndex == 1, "the next room");
            Assert.IsFalse(game.IsEndOfDemo);
            Assert.IsNotNull(game.Final);
            Assert.AreEqual("3-4", game.CurrentDefinition.Id);
        }

        [UnityTest]
        public IEnumerator RestartRoom_StartsAFreshCountdown()
        {
            yield return StartGame(new List<RoomSource> { FileSource("3-4") });
            yield return WaitUntil(() => game.Final.Choice.Step > 10, "a few steps");
            var first = game.Final;

            game.RestartRoom(); // the pause menu's RESTART ROOM
            Assert.AreNotSame(first, game.Final);
            Assert.IsFalse(first.enabled, "the old one stops at once");
            Assert.AreEqual(0, game.Final.Choice.Step);
            Assert.AreEqual(FinalChoice.State.Countdown, game.Final.Choice.Current);
            yield return null;
            Assert.IsTrue(first == null, "and is destroyed");
        }

        // Decision 2026-12-29: the demo-only DEV label shows in the rooms but not in 3-4, the ending or the credits.
        [UnityTest]
        public IEnumerator DevLabel_Hidden_InTheFinalRoom_TheEndingAndTheCredits()
        {
            yield return StartGame(new List<RoomSource> { new RoomSource("fr", ShortRoom), FileSource("3-4") });
            yield return null;
            Assert.IsNotNull(game.DevJump, "the dev room jump exists in the editor");
            Assert.IsTrue(game.DevJump.LabelShown, "shown in an ordinary room");

            game.LoadRoom(1);
            yield return null;
            Assert.IsFalse(game.DevJump.LabelShown, "hidden in 3-4");

            ShortenEnding();
            Time.timeScale = 4f;
            yield return WaitUntil(() => game.Final.View.EndingTextVisible, "the ending text");
            Assert.IsFalse(game.DevJump.LabelShown, "hidden on the ending screen");
            yield return WaitUntil(() => game.Final.View.Credits.IsShown, "the credits");
            Assert.IsFalse(game.DevJump.LabelShown, "hidden in the credits");
            yield return WaitUntil(() => game.Final.View.Summary.IsShown, "the summary");
            Assert.IsFalse(game.DevJump.LabelShown, "hidden on the summary");

            Assert.IsTrue(game.DevJump.Jump(-1), "the keys still work");
            yield return null;
            Assert.IsTrue(game.DevJump.LabelShown, "back in an ordinary room");
        }

        [UnityTest]
        public IEnumerator DevRoomJump_FromTheFinalRoom_LoadsThePreviousRoom()
        {
            yield return StartGame(new List<RoomSource> { new RoomSource("fr", ShortRoom), FileSource("3-4") });
            game.LoadRoom(1);
            var final = game.Final;
            Assert.IsNotNull(final);
            // Moves only count once the detector has armed (its reference position is taken then).
            yield return WaitUntil(() => final.Choice.Armed, "the move detector to arm");
            game.Player.ResetTo(game.Player.Position + new Vector2(1f, 0f)); // disobey: glitch on
            yield return WaitUntil(() => final.Choice.Current == FinalChoice.State.Disobeyed, "the move");

            Assert.IsTrue(game.DevJump.Jump(-1)); // PageUp
            Assert.AreEqual(0, game.RoomIndex);
            Assert.IsNull(game.Final, "the final room is gone");
            Assert.IsTrue(game.Loop.IsRunning);
            Assert.IsTrue(game.Hud.gameObject.activeSelf);
            Assert.AreEqual(NarratorBox.Layout.Box, game.Narrator.Box.CurrentLayout);
            Assert.IsFalse(game.Narrator.Box.Glitch);
            yield return null;
        }
    }
}
