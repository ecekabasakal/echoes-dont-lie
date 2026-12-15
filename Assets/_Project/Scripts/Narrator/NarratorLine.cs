namespace Echoes.Narrator
{
    // What a claim says about a hazard subject, for the reactive events "echo died on a hazard the narrator
    // called safe" and "echo survived a hazard the narrator called deadly". None for every other claim.
    public enum ClaimSays { None, Deadly, Safe }

    // One spoken narrator line (Section 4.5). Claims carry the hidden isTrue flag and the room object they are
    // about (LieSubjects). A lie = a claim that is not true; only lies are counted for "You caught X of Y lies."
    public sealed class NarratorLine
    {
        public readonly string Text;
        public readonly bool IsClaim;
        public readonly bool IsTrue;
        public readonly string Subject; // null for non-claims
        public readonly ClaimSays Says;
        public readonly int SourceLine; // line in the data file, for messages

        public NarratorLine(string text, bool isClaim = false, bool isTrue = true, string subject = null,
            ClaimSays says = ClaimSays.None, int sourceLine = 0)
        {
            Text = text ?? "";
            IsClaim = isClaim;
            IsTrue = !isClaim || isTrue;
            Subject = isClaim ? subject : null;
            Says = isClaim ? says : ClaimSays.None;
            SourceLine = sourceLine;
        }

        public bool IsLie => IsClaim && !IsTrue;

        public override string ToString() => Text;
    }
}
