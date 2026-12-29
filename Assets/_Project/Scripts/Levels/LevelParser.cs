using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Echoes.Levels
{
    // Parses a room text file (docs/LEVEL_FORMAT.md) into a LevelDefinition, then runs LevelValidator.
    // Never throws for bad input: every problem becomes a LevelMessage with line and column.
    public static class LevelParser
    {
        public const string Separator = "---";

        public static readonly string[] HeaderKeys = { "id", "title", "loop", "maxEchoes", "narrator", "displayedLoop", "hint" };

        // Header keys that may appear more than once; each occurrence adds one entry, in file order.
        public static readonly string[] RepeatableHeaderKeys = { "hint" };
        public static readonly string[] BlockNames = { "legend", "links", "forged" };

        public static LevelParseResult Parse(string text, string sourceName) => new Parser(text, sourceName).Run();

        enum Kind { Wall, Spawn, Exit, FakeExit, Plate, Door, Hazard, Platform, CrackedWall, Dialog, CloseButton, ReportButton, Decor, Zone }

        static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
        {
            { "wall", Kind.Wall },
            { "spawn", Kind.Spawn },
            { "exit", Kind.Exit },
            { "fake-exit", Kind.FakeExit },
            { "plate", Kind.Plate },
            { "door", Kind.Door },
            { "hazard", Kind.Hazard },
            { "platform", Kind.Platform },
            { "cracked-wall", Kind.CrackedWall },
            { "dialog", Kind.Dialog },
            { "close-button", Kind.CloseButton },
            { "report-button", Kind.ReportButton },
            { "decor", Kind.Decor },
            { "zone", Kind.Zone },
        };

        const string KindList = "wall, spawn, exit, fake-exit, plate, door, hazard, platform, cracked-wall, dialog, close-button, report-button, decor, zone";

        public static readonly string[] ForgedKeys = { "echo", "at", "action", "dx" };

        static readonly Dictionary<string, HazardVisual> Visuals = new Dictionary<string, HazardVisual>
        {
            { "red-floor", HazardVisual.RedFloor },
            { "spikes", HazardVisual.Spikes },
            { "striped-floor", HazardVisual.StripedFloor },
        };

        public static readonly Dictionary<string, DecorKind> DecorLooks = new Dictionary<string, DecorKind>
        {
            { "pipe", DecorKind.Pipe },
            { "cable", DecorKind.Cable },
            { "rail", DecorKind.Rail },
            { "vent", DecorKind.Vent },
            { "sign", DecorKind.Sign },
            { "crate", DecorKind.Crate },
            { "window", DecorKind.Window },
        };

        const string DecorLookList = "pipe, cable, rail, vent, sign, crate, window";

        sealed class LegendEntry
        {
            public char Symbol;
            public Kind Kind;
            public string KindName;
            public SourcePos Pos;
            public bool Used;
            public HazardVisual Visual;
            public Lethality Lethality;
            public Vector2Int Offset;
            public float Period;
            public DecorKind Look;
        }

        sealed class LinkEntry
        {
            public char Door;
            public SourcePos Pos;
            public DoorLogic Logic;
            public readonly List<char> Plates = new List<char>();
            public readonly List<SourcePos> PlatePositions = new List<SourcePos>();
        }

        struct Token
        {
            public string Text;
            public int Column; // 1-based
        }

        sealed class Parser
        {
            readonly string[] lines;
            readonly string source;
            readonly List<LevelMessage> messages = new List<LevelMessage>();
            readonly LevelDefinition def = new LevelDefinition();

            readonly List<string> rows = new List<string>();
            readonly List<int> rowLines = new List<int>(); // 0-based line index of each grid row
            readonly List<LegendEntry> legend = new List<LegendEntry>();
            readonly List<LinkEntry> links = new List<LinkEntry>();
            readonly HashSet<string> seenBlocks = new HashSet<string>();
            int errorCount;

            public Parser(string text, string sourceName)
            {
                source = string.IsNullOrEmpty(sourceName) ? "<level>" : sourceName;
                text = text ?? "";
                if (text.Length > 0 && text[0] == '﻿') text = text.Substring(1);
                lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            }

            public LevelParseResult Run()
            {
                int next = ParseHeader();
                if (next >= 0) next = ParseGrid(next);
                if (next >= 0) ParseBlocks(next);

                if (errorCount == 0) Build();
                if (errorCount == 0) messages.AddRange(LevelValidator.Validate(def, source));

                foreach (var m in messages) m.RoomId = def.Id;
                return new LevelParseResult(def, messages);
            }

            // ---------- messages ----------

            static SourcePos At(int lineIndex, int column) => new SourcePos(lineIndex + 1, column);

            void Error(SourcePos pos, string text)
            {
                errorCount++;
                messages.Add(new LevelMessage(MessageSeverity.Error, source, pos, text));
            }

            void Warn(SourcePos pos, string text) =>
                messages.Add(new LevelMessage(MessageSeverity.Warning, source, pos, text));

            // ---------- header ----------

            int ParseHeader()
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    string raw = lines[i];
                    string t = raw.Trim();
                    if (t == Separator)
                    {
                        RequireHeaderKey("id", i);
                        RequireHeaderKey("title", i);
                        return i + 1;
                    }
                    if (t.Length == 0 || t.StartsWith("//", StringComparison.Ordinal)) continue;

                    int keyCol = FirstNonSpace(raw) + 1;
                    int colon = raw.IndexOf(':');
                    if (colon < 0)
                    {
                        Error(At(i, keyCol), $"expected 'key: value' in the header, got '{t}' (did you forget the '---' line before the grid?)");
                        continue;
                    }

                    string key = raw.Substring(0, colon).Trim();
                    string value = raw.Substring(colon + 1).Trim();
                    int valueCol = value.Length > 0 ? raw.IndexOf(value, colon + 1, StringComparison.Ordinal) + 1 : colon + 2;

                    if (Array.IndexOf(HeaderKeys, key) < 0)
                    {
                        Error(At(i, keyCol), $"unknown header key '{key}'. Valid keys (case-sensitive): {string.Join(", ", HeaderKeys)}");
                        continue;
                    }
                    bool repeatable = Array.IndexOf(RepeatableHeaderKeys, key) >= 0;
                    if (!repeatable && def.HeaderPositions.TryGetValue(key, out var first))
                    {
                        Error(At(i, keyCol), $"header key '{key}' is set twice (first on line {first.Line})");
                        continue;
                    }
                    var pos = At(i, valueCol);
                    if (!def.HeaderPositions.ContainsKey(key)) def.HeaderPositions[key] = pos;
                    if (value.Length == 0)
                    {
                        Error(pos, $"header key '{key}' has no value");
                        continue;
                    }

                    switch (key)
                    {
                        case "id": def.Id = value; break;
                        case "title": def.Title = value; break;
                        case "narrator": def.NarratorId = value; break;
                        case "hint": def.Hints.Add(value); break;
                        case "loop":
                            if (TryParseFloat(value, out float loop)) def.LoopSeconds = loop;
                            else Error(pos, $"loop must be a number of seconds (e.g. 'loop: 15' or 'loop: 12.5'), got '{value}'");
                            break;
                        case "displayedLoop":
                            if (TryParseFloat(value, out float shown)) def.DisplayedLoopSeconds = shown;
                            else Error(pos, $"displayedLoop must be a number of seconds (e.g. 'displayedLoop: 15'), got '{value}'");
                            break;
                        case "maxEchoes":
                            if (TryParseInt(value, out int max)) def.MaxEchoes = max;
                            else Error(pos, $"maxEchoes must be a whole number (e.g. 'maxEchoes: 4'), got '{value}'");
                            break;
                    }
                }

                Error(At(lines.Length - 1, 1), "missing '---' line between the header and the grid");
                return -1;
            }

            void RequireHeaderKey(string key, int separatorIndex)
            {
                if (!def.HeaderPositions.ContainsKey(key))
                    Error(At(separatorIndex, 1), $"missing required header key '{key}' (add '{key}: ...' above this line)");
            }

            // ---------- grid ----------

            int ParseGrid(int start)
            {
                def.GridPos = At(start, 1);
                int width = -1;
                for (int i = start; i < lines.Length; i++)
                {
                    string row = lines[i].TrimEnd();
                    if (row.Trim() == Separator)
                    {
                        if (rows.Count == 0) Error(At(i, 1), "the grid is empty");
                        return i + 1;
                    }
                    if (row.Length == 0)
                    {
                        Error(At(i, 1), "empty line inside the grid; every grid row needs tiles ('.' = empty)");
                        continue;
                    }
                    int ws = IndexOfWhiteSpace(row);
                    if (ws >= 0)
                        Error(At(i, ws + 1), "whitespace inside a grid row; use '.' for empty tiles");

                    if (width < 0) width = row.Length;
                    else if (row.Length != width)
                        Error(At(i, Math.Min(row.Length, width) + 1),
                            $"grid row is {row.Length} tiles wide but the first row (line {rowLines[0] + 1}) is {width}; all rows must be the same width");

                    rows.Add(row);
                    rowLines.Add(i);
                }

                Error(At(lines.Length - 1, 1), "missing '---' line after the grid (the legend: block follows it)");
                return -1;
            }

            // ---------- blocks ----------

            void ParseBlocks(int start)
            {
                string block = null;
                for (int i = start; i < lines.Length; i++)
                {
                    string raw = lines[i];
                    string t = raw.Trim();
                    if (t.Length == 0 || t.StartsWith("//", StringComparison.Ordinal)) continue;

                    if (t.Length > 1 && t[t.Length - 1] == ':' && IndexOfWhiteSpace(t) < 0)
                    {
                        string name = t.Substring(0, t.Length - 1);
                        var pos = At(i, FirstNonSpace(raw) + 1);
                        if (Array.IndexOf(BlockNames, name) < 0)
                        {
                            Error(pos, $"unknown block '{name}:'. Valid blocks: {string.Join(", ", BlockNames)}");
                            block = "?";
                        }
                        else if (!seenBlocks.Add(name))
                        {
                            Error(pos, $"block '{name}:' appears twice");
                            block = "?";
                        }
                        else block = name;
                        continue;
                    }

                    switch (block)
                    {
                        case null:
                            Error(At(i, FirstNonSpace(raw) + 1), "expected a block name such as 'legend:' after the grid");
                            block = "?";
                            break;
                        case "legend": ParseLegendLine(i, raw); break;
                        case "links": ParseLinkLine(i, raw); break;
                        case "forged": ParseForgedLine(i, raw); break;
                    }
                }

                if (!seenBlocks.Contains("legend"))
                    Error(At(lines.Length - 1, 1), "missing 'legend:' block after the grid");
            }

            void ParseLegendLine(int i, string raw)
            {
                var toks = Tokenize(raw);
                var symTok = toks[0];
                var pos = At(i, symTok.Column);
                if (symTok.Text.Length != 1)
                {
                    Error(pos, $"legend symbol must be a single character, got '{symTok.Text}'");
                    return;
                }
                char s = symTok.Text[0];
                if (s == '.')
                {
                    Error(pos, "'.' always means an empty tile and can't be redefined");
                    return;
                }
                var existing = FindLegend(s);
                if (existing != null)
                {
                    Error(pos, $"legend symbol '{s}' is defined twice (first on line {existing.Pos.Line})");
                    return;
                }
                if (toks.Count < 2)
                {
                    Error(pos, $"legend entry '{s}' needs a kind: {KindList}");
                    return;
                }
                if (!Kinds.TryGetValue(toks[1].Text, out var kind))
                {
                    Error(At(i, toks[1].Column), $"unknown kind '{toks[1].Text}' for '{s}'. Valid kinds: {KindList}");
                    return;
                }

                var e = new LegendEntry { Symbol = s, Kind = kind, KindName = toks[1].Text, Pos = pos };
                legend.Add(e);

                var props = new Dictionary<string, Token>();
                for (int k = 2; k < toks.Count; k++)
                {
                    var tok = toks[k];
                    int eq = tok.Text.IndexOf('=');
                    if (eq <= 0 || eq == tok.Text.Length - 1)
                    {
                        Error(At(i, tok.Column), $"expected 'key=value' (no spaces around '='), got '{tok.Text}'");
                        continue;
                    }
                    string key = tok.Text.Substring(0, eq);
                    if (props.ContainsKey(key))
                    {
                        Error(At(i, tok.Column), $"property '{key}' is set twice for '{s}'");
                        continue;
                    }
                    props[key] = new Token { Text = tok.Text.Substring(eq + 1), Column = tok.Column + eq + 1 };
                }

                switch (kind)
                {
                    case Kind.Hazard: ReadHazardProps(i, e, props); break;
                    case Kind.Platform: ReadPlatformProps(i, e, props); break;
                    case Kind.Decor: ReadDecorProps(i, e, props); break;
                    default:
                        foreach (var kv in props)
                            Error(At(i, kv.Value.Column - kv.Key.Length - 1), $"'{e.KindName}' takes no properties, got '{kv.Key}'");
                        break;
                }
            }

            void ReadHazardProps(int i, LegendEntry e, Dictionary<string, Token> props)
            {
                RejectUnknownProps(i, e, props, "visual", "lethal");

                if (props.TryGetValue("visual", out var visual))
                {
                    if (Visuals.TryGetValue(visual.Text, out var v)) e.Visual = v;
                    else Error(At(i, visual.Column), $"unknown hazard visual '{visual.Text}'. Valid: red-floor, spikes, striped-floor");
                }
                else Error(e.Pos, $"hazard '{e.Symbol}' has no visual= (red-floor, spikes or striped-floor)");

                if (props.TryGetValue("lethal", out var lethal))
                {
                    if (lethal.Text == "true") e.Lethality = Lethality.Lethal;
                    else if (lethal.Text == "false") e.Lethality = Lethality.Safe;
                    else Error(At(i, lethal.Column), $"lethal must be 'true' or 'false', got '{lethal.Text}'");
                }
                else Error(e.Pos, $"hazard '{e.Symbol}' has no lethal=true/false. Lethality must be explicit; it is never inferred from the visual");
            }

            void ReadPlatformProps(int i, LegendEntry e, Dictionary<string, Token> props)
            {
                RejectUnknownProps(i, e, props, "move", "period");

                if (props.TryGetValue("move", out var move))
                {
                    var parts = move.Text.Split(',');
                    if (parts.Length == 2 && TryParseInt(parts[0], out int dx) && TryParseInt(parts[1], out int dy))
                        e.Offset = new Vector2Int(dx, dy);
                    else Error(At(i, move.Column), $"move must be 'dx,dy' in whole tiles (y up), e.g. move=6,0; got '{move.Text}'");
                }
                else Error(e.Pos, $"platform '{e.Symbol}' has no move=dx,dy (offset in tiles from its grid position to its other end point)");

                if (props.TryGetValue("period", out var period))
                {
                    if (TryParseFloat(period.Text, out float p)) e.Period = p;
                    else Error(At(i, period.Column), $"period must be a number of seconds, got '{period.Text}'");
                }
                else Error(e.Pos, $"platform '{e.Symbol}' has no period= (seconds for one full there-and-back cycle)");
            }

            void ReadDecorProps(int i, LegendEntry e, Dictionary<string, Token> props)
            {
                RejectUnknownProps(i, e, props, "look");

                if (props.TryGetValue("look", out var look))
                {
                    if (DecorLooks.TryGetValue(look.Text, out var k)) e.Look = k;
                    else Error(At(i, look.Column), $"unknown decor look '{look.Text}'. Valid: {DecorLookList}");
                }
                else Error(e.Pos, $"decor '{e.Symbol}' has no look= ({DecorLookList})");
            }

            void RejectUnknownProps(int i, LegendEntry e, Dictionary<string, Token> props, params string[] valid)
            {
                foreach (var kv in props)
                    if (Array.IndexOf(valid, kv.Key) < 0)
                        Error(At(i, kv.Value.Column - kv.Key.Length - 1),
                            $"unknown property '{kv.Key}' for {e.KindName}. Valid: {string.Join(", ", valid)}");
            }

            void ParseLinkLine(int i, string raw)
            {
                int eq = raw.IndexOf('=');
                if (eq < 0)
                {
                    Error(At(i, FirstNonSpace(raw) + 1), "expected 'D = a & b' (door = plates, joined by & for AND or | for OR)");
                    return;
                }
                string left = raw.Substring(0, eq).Trim();
                int leftCol = FirstNonSpace(raw) + 1;
                if (left.Length != 1)
                {
                    Error(At(i, leftCol), $"left side of a link must be one door symbol, got '{left}'");
                    return;
                }

                var link = new LinkEntry { Door = left[0], Pos = At(i, leftCol) };
                foreach (var other in links)
                    if (other.Door == link.Door)
                    {
                        Error(link.Pos, $"door '{link.Door}' is linked twice (first on line {other.Pos.Line})");
                        return;
                    }

                bool expectSymbol = true;
                char op = '\0';
                for (int j = eq + 1; j < raw.Length; j++)
                {
                    char ch = raw[j];
                    if (char.IsWhiteSpace(ch)) continue;
                    bool isOp = ch == '&' || ch == '|';
                    if (expectSymbol)
                    {
                        if (isOp)
                        {
                            Error(At(i, j + 1), $"expected a plate symbol, got '{ch}'");
                            return;
                        }
                        link.Plates.Add(ch);
                        link.PlatePositions.Add(At(i, j + 1));
                        expectSymbol = false;
                    }
                    else if (isOp)
                    {
                        if (op != '\0' && op != ch)
                        {
                            Error(At(i, j + 1), "can't mix & and | in one link: a door is either AND (all plates) or OR (any plate)");
                            return;
                        }
                        op = ch;
                        expectSymbol = true;
                    }
                    else
                    {
                        Error(At(i, j + 1), $"expected & or | between plate symbols, got '{ch}' (plate symbols are single characters)");
                        return;
                    }
                }

                if (link.Plates.Count == 0)
                {
                    Error(link.Pos, $"door '{link.Door}' links to no plates");
                    return;
                }
                if (expectSymbol)
                {
                    Error(At(i, raw.TrimEnd().Length), "link ends with an operator; expected a plate symbol after it");
                    return;
                }
                link.Logic = op == '|' ? DoorLogic.Or : DoorLogic.And;
                links.Add(link);
            }

            void ParseForgedLine(int i, string raw)
            {
                var entry = new ForgedEchoEntry { Pos = At(i, FirstNonSpace(raw) + 1) };
                bool ok = true;
                foreach (var tok in Tokenize(raw))
                {
                    int eq = tok.Text.IndexOf('=');
                    if (eq <= 0 || eq == tok.Text.Length - 1)
                    {
                        Error(At(i, tok.Column), $"expected 'key=value' in the forged: block, got '{tok.Text}'");
                        return;
                    }
                    string key = tok.Text.Substring(0, eq);
                    string value = tok.Text.Substring(eq + 1);
                    var pos = At(i, tok.Column);
                    var valuePos = At(i, tok.Column + eq + 1);
                    if (Array.IndexOf(ForgedKeys, key) < 0)
                    {
                        Error(pos, $"unknown forged: key '{key}'. Valid: {string.Join(", ", ForgedKeys)}");
                        ok = false;
                        continue;
                    }
                    if (entry.Values.ContainsKey(key))
                    {
                        Error(pos, $"property '{key}' is set twice");
                        ok = false;
                        continue;
                    }
                    entry.Values[key] = value;
                    switch (key)
                    {
                        case "echo":
                            if (TryParseInt(value, out int n)) entry.EchoNumber = n;
                            else { Error(valuePos, $"echo must be a whole number (1 = the first echo made in the room), got '{value}'"); ok = false; }
                            break;
                        case "at":
                            if (TryParseFloat(value, out float at)) entry.AtSeconds = at;
                            else { Error(valuePos, $"at must be a number of seconds into the loop, got '{value}'"); ok = false; }
                            break;
                        case "dx":
                            if (TryParseFloat(value, out float dx)) entry.Dx = dx;
                            else { Error(valuePos, $"dx must be a number of tiles (negative = left), got '{value}'"); ok = false; }
                            break;
                        case "action":
                            if (value == "step-off") entry.Action = ForgedAction.StepOff;
                            else { Error(valuePos, $"unknown forged action '{value}'. Valid: step-off"); ok = false; }
                            break;
                    }
                }
                foreach (var required in new[] { "echo", "at", "action" })
                    if (!entry.Values.ContainsKey(required))
                    {
                        Error(entry.Pos, $"forged: line needs {required}= (e.g. 'echo=2 action=step-off dx=-1 at=6')");
                        ok = false;
                    }
                if (entry.Action == ForgedAction.StepOff && !entry.Values.ContainsKey("dx"))
                {
                    Error(entry.Pos, "action=step-off needs dx= (tiles sideways, negative = left)");
                    ok = false;
                }
                if (ok) def.ForgedEchoes.Add(entry);
            }

            // ---------- build ----------

            void Build()
            {
                int h = rows.Count, w = rows[0].Length;
                def.Width = w;
                def.Height = h;
                def.Tiles = new TileType[w * h];

                var cells = new Dictionary<char, List<Vector2Int>>();
                var reported = new HashSet<char>();
                for (int r = 0; r < h; r++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        char ch = rows[r][x];
                        if (ch == '.') continue;
                        var e = FindLegend(ch);
                        if (e == null)
                        {
                            if (reported.Add(ch))
                                Error(At(rowLines[r], x + 1), $"symbol '{ch}' is not in the legend");
                            continue;
                        }
                        e.Used = true;
                        int y = h - 1 - r;
                        if (e.Kind == Kind.Wall) def.Tiles[y * w + x] = TileType.Wall;
                        else
                        {
                            if (!cells.TryGetValue(ch, out var list)) cells[ch] = list = new List<Vector2Int>();
                            list.Add(new Vector2Int(x, y));
                        }
                    }
                }
                if (errorCount > 0) return;

                foreach (var e in legend)
                {
                    if (!e.Used)
                    {
                        Warn(e.Pos, $"legend symbol '{e.Symbol}' is not used in the grid");
                        continue;
                    }
                    if (e.Kind == Kind.Wall) continue;
                    var list = cells[e.Symbol];

                    if (e.Kind == Kind.Dialog)
                    {
                        var dlg = new DialogDefinition { Symbol = e.Symbol, LegendPos = e.Pos };
                        dlg.Cells.AddRange(list);
                        def.Dialogs.Add(dlg);
                        continue;
                    }

                    if (e.Kind == Kind.Hazard)
                    {
                        var hz = new HazardDefinition { Symbol = e.Symbol, Visual = e.Visual, Lethality = e.Lethality, LegendPos = e.Pos };
                        hz.Cells.AddRange(list);
                        def.Hazards.Add(hz);
                        continue;
                    }

                    var parts = Components(list);
                    // A real exit is saved by its symbol (ExitsFound) and has its own narrator lines (on exit-<symbol>):
                    // two separate exits under one symbol would count and speak as one.
                    bool single = e.Kind == Kind.Plate || e.Kind == Kind.Door || e.Kind == Kind.Platform
                        || e.Kind == Kind.CloseButton || e.Kind == Kind.ReportButton || e.Kind == Kind.Exit;
                    if (single && parts.Count > 1)
                    {
                        Error(CellPos(parts[1][0]),
                            $"{e.KindName} '{e.Symbol}' appears in {parts.Count} separate places (first at {CellPos(parts[0][0])}); " +
                            $"each {e.KindName} symbol must be one rectangle. Use another symbol for another {e.KindName}");
                        continue;
                    }

                    foreach (var part in parts)
                    {
                        if (!TryRect(e, part, out var rect, out var pos)) continue;
                        switch (e.Kind)
                        {
                            case Kind.Spawn: def.Spawns.Add(new SpawnDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.Exit: def.Exits.Add(new ExitDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.FakeExit: def.Exits.Add(new ExitDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos, IsFake = true }); break;
                            case Kind.Plate: def.Plates.Add(new PlateDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.Door: def.Doors.Add(new DoorDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.CloseButton: def.DialogButtons.Add(new DialogButtonDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos, IsClose = true }); break;
                            case Kind.ReportButton: def.DialogButtons.Add(new DialogButtonDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.CrackedWall: def.CrackedWalls.Add(new CrackedWallDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.Decor: def.Decors.Add(new DecorDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos, Look = e.Look, LegendPos = e.Pos }); break;
                            case Kind.Zone: def.Zones.Add(new ZoneDefinition { Symbol = e.Symbol, Rect = rect, Pos = pos }); break;
                            case Kind.Platform:
                                def.MovingPlatforms.Add(new MovingPlatformDefinition
                                {
                                    Symbol = e.Symbol, Rect = rect, Pos = pos, Offset = e.Offset, PeriodSeconds = e.Period, LegendPos = e.Pos,
                                });
                                break;
                        }
                    }
                }

                foreach (var link in links)
                {
                    var e = FindLegend(link.Door);
                    if (e == null)
                    {
                        Error(link.Pos, $"links: '{link.Door}' is not in the legend");
                        continue;
                    }
                    if (e.Kind != Kind.Door)
                    {
                        Error(link.Pos, $"links: '{link.Door}' is declared as '{e.KindName}', not 'door'");
                        continue;
                    }
                    foreach (var door in def.Doors)
                    {
                        if (door.Symbol != link.Door) continue;
                        door.Logic = link.Logic;
                        door.Plates.AddRange(link.Plates);
                        door.PlatePositions.AddRange(link.PlatePositions);
                    }
                }
            }

            bool TryRect(LegendEntry e, List<Vector2Int> part, out RectInt rect, out SourcePos pos)
            {
                int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
                foreach (var c in part)
                {
                    minX = Math.Min(minX, c.x); maxX = Math.Max(maxX, c.x);
                    minY = Math.Min(minY, c.y); maxY = Math.Max(maxY, c.y);
                }
                rect = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                pos = CellPos(new Vector2Int(minX, maxY));
                if (part.Count == rect.width * rect.height) return true;
                Error(CellPos(part[0]), $"{e.KindName} '{e.Symbol}' must be a filled rectangle of tiles");
                return false;
            }

            SourcePos CellPos(Vector2Int c) => At(rowLines[rows.Count - 1 - c.y], c.x + 1);

            // 4-connected groups, in file order (cells arrive top-to-bottom, left-to-right).
            static List<List<Vector2Int>> Components(List<Vector2Int> cells)
            {
                var remaining = new HashSet<Vector2Int>(cells);
                var result = new List<List<Vector2Int>>();
                var stack = new Stack<Vector2Int>();
                foreach (var seed in cells)
                {
                    if (!remaining.Remove(seed)) continue;
                    var part = new List<Vector2Int>();
                    stack.Push(seed);
                    while (stack.Count > 0)
                    {
                        var c = stack.Pop();
                        part.Add(c);
                        TryVisit(c + Vector2Int.left);
                        TryVisit(c + Vector2Int.right);
                        TryVisit(c + Vector2Int.up);
                        TryVisit(c + Vector2Int.down);
                    }
                    result.Add(part);
                }
                return result;

                void TryVisit(Vector2Int n)
                {
                    if (remaining.Remove(n)) stack.Push(n);
                }
            }

            LegendEntry FindLegend(char s)
            {
                foreach (var e in legend)
                    if (e.Symbol == s) return e;
                return null;
            }
        }

        // ---------- helpers ----------

        static List<Token> Tokenize(string raw)
        {
            var list = new List<Token>();
            int j = 0;
            while (j < raw.Length)
            {
                while (j < raw.Length && char.IsWhiteSpace(raw[j])) j++;
                int start = j;
                while (j < raw.Length && !char.IsWhiteSpace(raw[j])) j++;
                if (j > start) list.Add(new Token { Text = raw.Substring(start, j - start), Column = start + 1 });
            }
            return list;
        }

        static int FirstNonSpace(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (!char.IsWhiteSpace(s[i])) return i;
            return 0;
        }

        static int IndexOfWhiteSpace(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (char.IsWhiteSpace(s[i])) return i;
            return -1;
        }

        static bool TryParseFloat(string s, out float value) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);

        static bool TryParseInt(string s, out int value) =>
            int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
}
