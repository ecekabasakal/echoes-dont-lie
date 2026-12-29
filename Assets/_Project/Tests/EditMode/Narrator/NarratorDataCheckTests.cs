using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Narrator;
using NUnit.Framework;

namespace Echoes.Tests.Narrator
{
    // NarratorDataCheck (Validate All Levels and the game-data test): `on exit-<symbol>` must name a real exit and
    // `on zone-<symbol>` a zone of every room using the script; otherwise the line would fail silently.
    public class NarratorDataCheckTests
    {
        static LevelDefinition Room(string id, string narrator, string row, string legend)
        {
            string text = "id: " + id + "\ntitle: T\nnarrator: " + narrator + "\n---\n" + row + "\n#########\n---\nlegend:\n# wall\nP spawn\nX exit\n" + legend;
            var r = LevelParser.Parse(text, id);
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        static List<string> Check(string script, params LevelDefinition[] rooms)
        {
            var parsed = NarratorScriptParser.Parse(script);
            Assert.IsTrue(parsed.Success, parsed.ToString());
            return NarratorDataCheck.Check(parsed.Scripts, rooms);
        }

        [Test]
        public void RealExitsAndZones_AreFine()
        {
            var room = Room("a", "N_A", "#P.Z.X.O#", "O exit\nZ zone");
            CollectionAssert.IsEmpty(Check("[N_A]\non exit-X: Left.\non exit-O: Right.\non zone-Z: In.", room));
        }

        [Test]
        public void ExitLine_ForAMissingExit_IsReported()
        {
            var room = Room("a", "N_A", "#P.....X#", "");
            var problems = Check("[N_A]\non exit-O: Never said.", room);
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("'on exit-O'", problems[0]);
            StringAssert.Contains("room 'a'", problems[0]);
        }

        [Test]
        public void ExitLine_ForAFakeExit_IsReported()
        {
            var room = Room("a", "N_A", "#P...E.X#", "E fake-exit");
            Assert.AreEqual(1, Check("[N_A]\non exit-E: Fake.", room).Count);
        }

        [Test]
        public void ZoneLine_ForAMissingZone_IsReported()
        {
            var room = Room("a", "N_A", "#P.....X#", "");
            StringAssert.Contains("'on zone-Q'", Check("[N_A]\non zone-Q: Nowhere.", room)[0]);
        }

        [Test]
        public void EveryRoomUsingTheScript_NeedsTheExit()
        {
            var withO = Room("a", "N_A", "#P...O.X#", "O exit");
            var withoutO = Room("b", "N_A", "#P.....X#", "");
            var problems = Check("[N_A]\non exit-O: Right.", withO, withoutO);
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("room 'b'", problems[0]);
        }

        [Test]
        public void ExitLines_InAScriptNoRoomUses_AreReported()
        {
            var room = Room("a", "N_A", "#P.....X#", "");
            StringAssert.Contains("no room uses it", Check("[N_A]\nsay: Hi.\n[N_B]\non exit-X: Left.", room)[0]);
        }

        [Test]
        public void ScriptWithoutExitOrZoneLines_IsNeverReported()
        {
            var room = Room("a", "N_A", "#P.....X#", "");
            CollectionAssert.IsEmpty(Check("[N_A]\nsay: Hi.\n[N_Unused]\nsay: Nobody hears this.", room));
        }
    }
}
