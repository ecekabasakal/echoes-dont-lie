using System.Collections.Generic;

namespace Echoes.Levels
{
    public enum MessageSeverity { Error, Warning }

    public sealed class LevelMessage
    {
        public readonly MessageSeverity Severity;
        public readonly string Source; // file name or other source label
        public readonly int Line;      // 1-based; 0 = whole file
        public readonly int Column;    // 1-based; 0 = whole line
        public readonly string Text;
        public string RoomId { get; internal set; }

        public LevelMessage(MessageSeverity severity, string source, SourcePos pos, string text)
        {
            Severity = severity;
            Source = source;
            Line = pos.Line;
            Column = pos.Column;
            Text = text;
        }

        public bool IsError => Severity == MessageSeverity.Error;

        // e.g. "Levels/2-1.txt [room 2-1] (3,8): error: unknown header key 'mxEchoes'. ..."
        public override string ToString()
        {
            string room = string.IsNullOrEmpty(RoomId) ? "" : $" [room {RoomId}]";
            string kind = IsError ? "error" : "warning";
            return $"{Source}{room} ({Line},{Column}): {kind}: {Text}";
        }
    }

    public sealed class LevelParseResult
    {
        public readonly LevelDefinition Definition; // null when there is at least one error
        public readonly List<LevelMessage> Messages;
        public readonly List<LevelMessage> Errors = new List<LevelMessage>();
        public readonly List<LevelMessage> Warnings = new List<LevelMessage>();

        public LevelParseResult(LevelDefinition definition, List<LevelMessage> messages)
        {
            Messages = messages;
            foreach (var m in messages)
                (m.IsError ? Errors : Warnings).Add(m);
            Definition = Errors.Count == 0 ? definition : null;
        }

        public bool Success => Definition != null;

        public override string ToString() => string.Join("\n", Messages);
    }
}
