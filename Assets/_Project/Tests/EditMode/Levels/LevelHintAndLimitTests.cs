using System.Linq;
using Echoes.Levels;
using NUnit.Framework;

namespace Echoes.Tests.Levels
{
    // Header key 'hint:' (repeatable) and the validator's loop / maxEchoes limits.
    public class LevelHintAndLimitTests
    {
        static string Room(params string[] headerLines) => string.Join("\n",
            new[] { "id: t", "title: Test" }.Concat(headerLines).Concat(new[]
            {
                "---", ".....", "P...X", "#####", "---", "legend:", "# wall", "P spawn", "X exit",
            }));

        static LevelParseResult Parse(params string[] headerLines) => LevelParser.Parse(Room(headerLines), "test.txt");

        [Test]
        public void NoHint_GivesNoLines()
        {
            var r = Parse();
            Assert.IsTrue(r.Success, r.ToString());
            Assert.AreEqual(0, r.Definition.Hints.Count);
        }

        [Test]
        public void OneHint()
        {
            var r = Parse("hint: JUMP ON YOUR ECHO'S HEAD");
            Assert.IsTrue(r.Success, r.ToString());
            CollectionAssert.AreEqual(new[] { "JUMP ON YOUR ECHO'S HEAD" }, r.Definition.Hints);
        }

        [Test]
        public void SeveralHints_KeepFileOrder_AndAreNotDuplicateKeyErrors()
        {
            var r = Parse("hint: FIRST", "loop: 10", "hint: SECOND: WITH COLON", "hint:   THIRD  ");
            Assert.IsTrue(r.Success, r.ToString());
            CollectionAssert.AreEqual(new[] { "FIRST", "SECOND: WITH COLON", "THIRD" }, r.Definition.Hints);
        }

        [Test]
        public void HintWithUnicode_IsKept()
        {
            var r = Parse("hint: A/D OR ←/→ MOVE · SPACE JUMP");
            Assert.IsTrue(r.Success, r.ToString());
            Assert.AreEqual("A/D OR ←/→ MOVE · SPACE JUMP", r.Definition.Hints[0]);
        }

        [Test]
        public void EmptyHint_IsAnError()
        {
            var r = Parse("hint:");
            Assert.IsFalse(r.Success);
            Assert.IsTrue(r.Errors.Any(e => e.Text.Contains("'hint' has no value")), r.ToString());
        }

        [Test]
        public void OtherKeys_StillRejectDuplicates()
        {
            var r = Parse("loop: 10", "loop: 12");
            Assert.IsFalse(r.Success);
            Assert.IsTrue(r.Errors.Any(e => e.Text.Contains("set twice")), r.ToString());
        }

        [Test]
        public void HintKey_IsCaseSensitive()
        {
            var r = Parse("Hint: X");
            Assert.IsFalse(r.Success);
        }

        [TestCase("loop: 120", false)]
        [TestCase("loop: 120.5", true)]
        [TestCase("maxEchoes: 16", false)]
        [TestCase("maxEchoes: 17", true)]
        public void Limits_WarnAboveMaximum(string header, bool warns)
        {
            var r = Parse(header);
            Assert.IsTrue(r.Success, "limits are warnings, the room still loads: " + r);
            bool warned = r.Warnings.Any(w => w.Text.Contains("unusually"));
            Assert.AreEqual(warns, warned, r.ToString());
        }
    }
}
