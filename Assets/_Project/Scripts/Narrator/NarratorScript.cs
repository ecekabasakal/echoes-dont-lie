using System;
using System.Collections.Generic;

namespace Echoes.Narrator
{
    // One room's narrator script: the lines spoken when the room starts (in file order), the reactive lines
    // per event, and its lies. Id = the level header's `narrator:` value (e.g. Narrator_1_4).
    public sealed class RoomScript
    {
        readonly List<NarratorLine> lines = new List<NarratorLine>();
        readonly List<NarratorLine> lies = new List<NarratorLine>();
        readonly List<string> lieKeys = new List<string>();
        readonly List<NarratorLine>[] reactive = new List<NarratorLine>[NarratorEvents.Count];
        readonly Dictionary<char, List<NarratorLine>> zoneReactive = new Dictionary<char, List<NarratorLine>>();
        readonly Dictionary<char, List<NarratorLine>> exitReactive = new Dictionary<char, List<NarratorLine>>();

        public RoomScript(string id)
        {
            Id = id;
        }

        public string Id { get; }

        // False for rooms whose lies never count (3-4, `lies: not-counted`).
        public bool CountsLies { get; internal set; } = true;

        public IReadOnlyList<NarratorLine> Lines => lines;

        // Claims with isTrue = false, in file order. Counted only when CountsLies.
        public IReadOnlyList<NarratorLine> Lies => lies;

        public int CountedLies => CountsLies ? lies.Count : 0;

        static readonly NarratorLine[] none = new NarratorLine[0];

        public IReadOnlyList<NarratorLine> Reactive(NarratorEvent e) =>
            reactive[(int)e] != null ? (IReadOnlyList<NarratorLine>)reactive[(int)e] : none;

        // Lines for "on zone-<symbol>", in file order (empty if none).
        public IReadOnlyList<NarratorLine> ZoneReactive(char symbol) =>
            zoneReactive.TryGetValue(symbol, out var list) ? (IReadOnlyList<NarratorLine>)list : none;

        // Zone symbols this script has lines for.
        public IEnumerable<char> ZoneSymbols => zoneReactive.Keys;

        // Lines for "on exit-<symbol>", in file order (empty if none): spoken instead of room-completed when the
        // player leaves through that exit.
        public IReadOnlyList<NarratorLine> ExitReactive(char symbol) =>
            exitReactive.TryGetValue(symbol, out var list) ? (IReadOnlyList<NarratorLine>)list : none;

        // Exit symbols this script has lines for.
        public IEnumerable<char> ExitSymbols => exitReactive.Keys;

        // Save key of lie `index` (0-based among this room's lies): "<script id>#<index>". Built once.
        public string LieKey(int index) => lieKeys[index];

        // What the room's claims say about a subject (first claim with deadly/safe wins); None if nothing.
        public ClaimSays SaysAbout(string subject)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].Subject == subject && lines[i].Says != ClaimSays.None) return lines[i].Says;
            return ClaimSays.None;
        }

        internal void AddLine(NarratorLine line)
        {
            lines.Add(line);
            if (!line.IsLie) return;
            lieKeys.Add(Id + "#" + lies.Count);
            lies.Add(line);
        }

        internal void AddReactive(NarratorEvent e, NarratorLine line)
        {
            var list = reactive[(int)e] ?? (reactive[(int)e] = new List<NarratorLine>(1));
            list.Add(line);
        }

        internal void AddZoneReactive(char symbol, NarratorLine line) => AddBySymbol(zoneReactive, symbol, line);

        internal void AddExitReactive(char symbol, NarratorLine line) => AddBySymbol(exitReactive, symbol, line);

        static void AddBySymbol(Dictionary<char, List<NarratorLine>> bySymbol, char symbol, NarratorLine line)
        {
            if (!bySymbol.TryGetValue(symbol, out var list)) bySymbol[symbol] = list = new List<NarratorLine>(1);
            list.Add(line);
        }
    }

    // All room scripts from one data file.
    public sealed class NarratorScriptSet
    {
        readonly Dictionary<string, RoomScript> rooms = new Dictionary<string, RoomScript>();

        public static readonly NarratorScriptSet Empty = new NarratorScriptSet();

        public int Count => rooms.Count;
        public IEnumerable<RoomScript> Rooms => rooms.Values;

        // Null for a null/empty id or an id with no script (the room plays without a narrator).
        public RoomScript Get(string id) =>
            !string.IsNullOrEmpty(id) && rooms.TryGetValue(id, out var s) ? s : null;

        public bool Contains(string id) => Get(id) != null;

        internal void Add(RoomScript script) => rooms[script.Id] = script;
    }

    public sealed class NarratorParseResult
    {
        public NarratorScriptSet Scripts;
        public readonly List<string> Errors = new List<string>();
        public bool Success => Errors.Count == 0;
        public override string ToString() => string.Join("\n", Errors);
    }

    // Parses the narrator data file (format at the top of Data/Narrator/Resources/EchoesNarrator.txt).
    // Never throws for bad input: bad lines are reported in Errors and skipped, the rest still loads.
    public static class NarratorScriptParser
    {
        public const string NotCounted = "not-counted";

        static readonly char[] BadIdChars = { ' ', '\t', '|', '#' };

        public static NarratorParseResult Parse(string text, string sourceName = "narrator")
        {
            var result = new NarratorParseResult { Scripts = new NarratorScriptSet() };
            if (string.IsNullOrEmpty(text)) return result;

            RoomScript current = null;
            string[] rows = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int n = 0; n < rows.Length; n++)
            {
                int lineNo = n + 1;
                string row = rows[n].Trim();
                if (row.Length == 0 || row.StartsWith("//", StringComparison.Ordinal)) continue;

                if (row[0] == '[')
                {
                    if (row.Length < 3 || row[row.Length - 1] != ']')
                    {
                        Error(result, sourceName, lineNo, $"bad section header '{row}' (expected [<script id>])");
                        current = null;
                        continue;
                    }
                    string id = row.Substring(1, row.Length - 2).Trim();
                    if (id.Length == 0 || id.IndexOfAny(BadIdChars) >= 0)
                    {
                        Error(result, sourceName, lineNo, $"bad script id '{id}' (no spaces, '|' or '#')");
                        current = null;
                        continue;
                    }
                    if (result.Scripts.Contains(id))
                    {
                        Error(result, sourceName, lineNo, $"script '{id}' is defined twice");
                        current = null;
                        continue;
                    }
                    current = new RoomScript(id);
                    result.Scripts.Add(current);
                    continue;
                }

                int colon = row.IndexOf(':');
                if (colon < 0)
                {
                    Error(result, sourceName, lineNo, $"expected '<keyword>: <text>', got '{row}'");
                    continue;
                }
                if (current == null)
                {
                    Error(result, sourceName, lineNo, "line outside a [<script id>] section");
                    continue;
                }

                string[] head = row.Substring(0, colon).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                string body = row.Substring(colon + 1).Trim();
                string keyword = head.Length > 0 ? head[0] : "";

                switch (keyword)
                {
                    case "say":
                        if (!ExpectArgs(result, sourceName, lineNo, head, 0) || !ExpectText(result, sourceName, lineNo, body)) break;
                        current.AddLine(new NarratorLine(body, sourceLine: lineNo));
                        break;

                    case "claim":
                        ParseClaim(result, sourceName, lineNo, head, body, current);
                        break;

                    case "on":
                        if (!ExpectArgs(result, sourceName, lineNo, head, 1) || !ExpectText(result, sourceName, lineNo, body)) break;
                        bool zoneEvent = head[1].StartsWith(NarratorEvents.ZonePrefix, StringComparison.Ordinal);
                        if (zoneEvent || head[1].StartsWith(NarratorEvents.ExitPrefix, StringComparison.Ordinal))
                        {
                            string prefix = zoneEvent ? NarratorEvents.ZonePrefix : NarratorEvents.ExitPrefix;
                            string symbol = head[1].Substring(prefix.Length);
                            if (symbol.Length != 1 || symbol[0] == '.')
                            {
                                Error(result, sourceName, lineNo, $"'{head[1]}': expected '{prefix}<symbol>' with the {(zoneEvent ? "zone" : "exit")}'s one-character legend symbol");
                                break;
                            }
                            var line = new NarratorLine(body, sourceLine: lineNo);
                            if (zoneEvent) current.AddZoneReactive(symbol[0], line);
                            else current.AddExitReactive(symbol[0], line);
                            break;
                        }
                        if (!NarratorEvents.TryParse(head[1], out var e))
                        {
                            Error(result, sourceName, lineNo, $"unknown event '{head[1]}'. Events: {NarratorEvents.AllNames}, {NarratorEvents.ZonePrefix}<symbol>, {NarratorEvents.ExitPrefix}<symbol>");
                            break;
                        }
                        current.AddReactive(e, new NarratorLine(body, sourceLine: lineNo));
                        break;

                    case "lies":
                        if (!ExpectArgs(result, sourceName, lineNo, head, 0)) break;
                        if (body != NotCounted)
                        {
                            Error(result, sourceName, lineNo, $"'lies:' takes only '{NotCounted}'");
                            break;
                        }
                        current.CountsLies = false;
                        break;

                    default:
                        Error(result, sourceName, lineNo, $"unknown keyword '{keyword}' (say, claim, on, lies)");
                        break;
                }
            }
            return result;
        }

        // claim <true|false> <subject> [deadly|safe]: <text>
        static void ParseClaim(NarratorParseResult result, string src, int lineNo, string[] head, string body, RoomScript room)
        {
            if (head.Length < 3 || head.Length > 4)
            {
                Error(result, src, lineNo, "expected 'claim <true|false> <subject> [deadly|safe]: <text>'");
                return;
            }
            bool isTrue;
            if (head[1] == "true") isTrue = true;
            else if (head[1] == "false") isTrue = false;
            else
            {
                Error(result, src, lineNo, $"claim truth must be 'true' or 'false', got '{head[1]}'");
                return;
            }
            string subject = head[2];
            if (!LieSubjects.IsKnown(subject))
            {
                Error(result, src, lineNo, $"unknown subject '{subject}'. Subjects: {LieSubjects.AllNames}");
                return;
            }
            var says = ClaimSays.None;
            if (head.Length == 4)
            {
                if (head[3] == "deadly") says = ClaimSays.Deadly;
                else if (head[3] == "safe") says = ClaimSays.Safe;
                else
                {
                    Error(result, src, lineNo, $"expected 'deadly' or 'safe' after the subject, got '{head[3]}'");
                    return;
                }
                if (!LieSubjects.IsHazard(subject))
                {
                    Error(result, src, lineNo, $"'{head[3]}' is only for hazard subjects ({LieSubjects.StripedFloor}, {LieSubjects.Spikes})");
                    return;
                }
            }
            if (!ExpectText(result, src, lineNo, body)) return;
            room.AddLine(new NarratorLine(body, true, isTrue, subject, says, lineNo));
        }

        static bool ExpectArgs(NarratorParseResult result, string src, int lineNo, string[] head, int count)
        {
            if (head.Length - 1 == count) return true;
            Error(result, src, lineNo, count == 0
                ? $"'{head[0]}' takes no arguments before ':'"
                : $"'{head[0]}' takes {count} argument(s) before ':'");
            return false;
        }

        static bool ExpectText(NarratorParseResult result, string src, int lineNo, string body)
        {
            if (body.Length > 0) return true;
            Error(result, src, lineNo, "empty text");
            return false;
        }

        static void Error(NarratorParseResult result, string src, int lineNo, string message) =>
            result.Errors.Add($"{src} ({lineNo}): error: {message}");
    }
}
