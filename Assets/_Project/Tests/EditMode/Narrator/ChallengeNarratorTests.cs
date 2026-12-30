using System.Collections.Generic;
using System.IO;
using Echoes.Levels;
using Echoes.Narrator;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Narrator
{
    // Narrator parts of challenge mode (decision 2026-12-30): the skip key's NarratorQueue.Skip (Q42), the
    // challenge-start line that replaces a room's first line in a challenge run, the new-record event, their
    // data checks, and the drafts in the game data.
    public class ChallengeNarratorTests
    {
        const string StartLine = "Again? Fine. This time I am counting the seconds.";
        const string RecordLine = "A new record. Your past self is slower than you now.";

        static string DataPath => Path.Combine(Application.dataPath, "_Project/Data/Narrator/Resources/EchoesNarrator.txt");

        static NarratorLine L(string text) => new NarratorLine(text);

        // ---------- skip ----------

        [Test]
        public void Skip_WhileTyping_RemovesTheLine_AndStartsTheNext()
        {
            var q = new NarratorQueue();
            var a = L("A long line that is still typing.");
            var b = L("Next.");
            q.Enqueue(a);
            q.Enqueue(b);
            q.Tick(0.1f);
            Assert.AreSame(a, q.Current);
            Assert.IsTrue(q.IsTyping);
            Assert.IsTrue(q.Skip());
            Assert.AreSame(b, q.Current, "the next line starts at once");
            Assert.AreEqual(0, q.VisibleChars, "from its first character");
        }

        [Test]
        public void Skip_WhileHolding_ClearsTheBox_WhenNothingIsQueued()
        {
            var q = new NarratorQueue();
            q.Enqueue(L("Hi."));
            for (int i = 0; i < 20; i++) q.Tick(0.05f);
            Assert.IsNotNull(q.Current);
            Assert.IsFalse(q.IsTyping, "holding");
            Assert.IsTrue(q.Skip());
            Assert.IsNull(q.Current);
            Assert.IsTrue(q.IsIdle);
            Assert.IsFalse(q.Skip(), "nothing left to skip");
        }

        [Test]
        public void Skip_TheRoomCompletedLine_EndsTheNextRoomsWait()
        {
            var q = new NarratorQueue();
            var wait = new LineReadWait();
            q.Interrupt(L("Well done. You follow instructions. I like that."));
            wait.Begin(q);
            Assert.IsTrue(wait.Waiting(q, 0.01f), "the next room waits for the line");
            q.Skip();
            Assert.IsFalse(wait.Waiting(q, 0.01f), "skipped: the next room starts at once");
        }

        // ---------- challenge-start ----------

        static RoomScript Script(string text)
        {
            var r = NarratorScriptParser.Parse(text);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Scripts.Get("N");
        }

        static List<string> Spoken(RoomScript script, RoomIntro intro)
        {
            var q = new NarratorQueue();
            new RoomNarration(script, q, new LieLedger()).Begin(intro);
            var lines = new List<string>();
            for (int guard = 0; guard < 100 && !q.IsIdle; guard++)
            {
                q.Tick(0.01f);
                if (q.Current != null && (lines.Count == 0 || lines[lines.Count - 1] != q.Current.Text)) lines.Add(q.Current.Text);
                q.Skip();
            }
            return lines;
        }

        const string WithStart = "[N]\nsay: Good. You are awake.\nsay: Second.\non challenge-start: Again?\n";

        [Test]
        public void ChallengeStart_ReplacesTheFirstLine_OnlyInAChallengeRunsFirstVisit()
        {
            var script = Script(WithStart);
            CollectionAssert.AreEqual(new[] { "Good. You are awake.", "Second." }, Spoken(script, RoomIntro.Normal));
            CollectionAssert.AreEqual(new[] { "Again?", "Second." }, Spoken(script, RoomIntro.ChallengeStart));
            CollectionAssert.AreEqual(new[] { "Second." }, Spoken(script, RoomIntro.ChallengeRepeat), "a restart in the run: neither");
        }

        [Test]
        public void ARoomWithoutChallengeStart_SpeaksAsUsual_InAChallengeRun()
        {
            var script = Script("[N]\nsay: One.\nsay: Two.\n");
            CollectionAssert.AreEqual(new[] { "One.", "Two." }, Spoken(script, RoomIntro.ChallengeStart));
            CollectionAssert.AreEqual(new[] { "One.", "Two." }, Spoken(script, RoomIntro.ChallengeRepeat));
        }

        [Test]
        public void ChallengeStart_FiresOnce_AndIsNotATriggerableRoomEvent()
        {
            var script = Script(WithStart);
            var room = new RoomNarration(script, new NarratorQueue(), new LieLedger());
            room.Begin(RoomIntro.ChallengeStart);
            Assert.IsTrue(room.HasFired(NarratorEvent.ChallengeStart));
            Assert.IsFalse(room.Trigger(NarratorEvent.ChallengeStart), "never again in this visit");
        }

        [Test]
        public void Parser_KnowsTheNewEvents()
        {
            Assert.IsTrue(NarratorEvents.TryParse("challenge-start", out var a));
            Assert.AreEqual(NarratorEvent.ChallengeStart, a);
            Assert.IsTrue(NarratorEvents.TryParse("new-record", out var b));
            Assert.AreEqual(NarratorEvent.NewRecord, b);
            Assert.AreEqual("new-record", NarratorEvents.NameOf(NarratorEvent.NewRecord));
        }

        // ---------- data checks ----------

        static LevelDefinition Room(string id, string narrator)
        {
            string text = "id: " + id + "\ntitle: T\nnarrator: " + narrator + "\n---\n#P....X#\n########\n---\nlegend:\n# wall\nP spawn\nX exit\n";
            var r = LevelParser.Parse(text, id);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        static LevelDefinition FinalRoom(string narrator)
        {
            string text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Levels/3-4.txt"));
            var r = LevelParser.Parse(text, "3-4");
            Assert.IsTrue(r.Success, r.ToString());
            Assert.IsTrue(r.Definition.IsFinalRoom);
            Assert.AreEqual(narrator, r.Definition.NarratorId);
            return r.Definition;
        }

        static List<string> Check(string scripts, params LevelDefinition[] rooms)
        {
            var parsed = NarratorScriptParser.Parse(scripts);
            Assert.IsTrue(parsed.Success, parsed.ToString());
            return NarratorDataCheck.Check(parsed.Scripts, rooms);
        }

        [Test]
        public void ChallengeStart_OverASayLine_IsFine()
        {
            CollectionAssert.IsEmpty(Check("[N_A]\nsay: Hi.\non challenge-start: Again?", Room("a", "N_A")));
        }

        [Test]
        public void ChallengeStart_OverAClaim_IsReported()
        {
            var problems = Check("[N_A]\nclaim false exit: Lie.\non challenge-start: Again?", Room("a", "N_A"));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("first line must be a 'say' line", problems[0]);
        }

        [Test]
        public void ChallengeStart_InAnUnusedScript_IsReported()
        {
            var problems = Check("[N_X]\nsay: Hi.\non challenge-start: Again?", Room("a", "N_A"));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("no room uses it", problems[0]);
        }

        [Test]
        public void NewRecord_OnlyInAFinalRoomsScript()
        {
            var problems = Check("[N_A]\nsay: Hi.\non new-record: Fast.", Room("a", "N_A"));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("no final room", problems[0]);
            string finalId = "Narrator_3_4";
            CollectionAssert.IsEmpty(Check("[" + finalId + "]\nsay: Wait.\non new-record: Fast.", FinalRoom(finalId)));
        }

        // ---------- the game data (drafts, decision 2026-12-30) ----------

        [Test]
        public void GameData_HasTheDraftChallengeLines()
        {
            var scripts = NarratorScriptParser.Parse(File.ReadAllText(DataPath)).Scripts;
            var start = scripts.Get("Narrator_1_1").Reactive(NarratorEvent.ChallengeStart);
            Assert.AreEqual(1, start.Count);
            Assert.AreEqual(StartLine, start[0].Text);
            Assert.AreEqual("Good. You are awake.", scripts.Get("Narrator_1_1").Lines[0].Text, "the line it replaces");
            var record = scripts.Get("Narrator_3_4").Reactive(NarratorEvent.NewRecord);
            Assert.AreEqual(1, record.Count);
            Assert.AreEqual(RecordLine, record[0].Text);
            Assert.LessOrEqual(StartLine.Length, 70);
            Assert.LessOrEqual(RecordLine.Length, 70);

            string text = File.ReadAllText(DataPath);
            foreach (var line in new[] { StartLine, RecordLine })
            {
                int at = text.IndexOf(line, System.StringComparison.Ordinal);
                int lineStart = text.LastIndexOf('\n', at);
                int prevStart = text.LastIndexOf('\n', lineStart - 1) + 1;
                Assert.AreEqual("// draft (challenge, awaiting Ece's approval)", text.Substring(prevStart, lineStart - prevStart).Trim(),
                    "marked as a draft: " + line);
            }
        }
    }
}
