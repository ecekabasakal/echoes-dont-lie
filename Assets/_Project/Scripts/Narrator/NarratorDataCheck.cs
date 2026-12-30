using System.Collections.Generic;
using Echoes.Levels;

namespace Echoes.Narrator
{
    // Cross-checks the narrator data against the rooms (Validate All Levels and an EditMode data test): an
    // `on exit-<symbol>` must name a real exit (kind 'exit', not 'fake-exit') and an `on zone-<symbol>` a zone in
    // EVERY room that uses the script, or the line would never be spoken; a script with such lines must be used
    // by at least one room. Challenge lines (decision 2026-12-30): `on challenge-start` replaces the script's first
    // line, so that line must be a `say` (a claim or lie would go unspoken) and a room must use the script;
    // `on new-record` is spoken after the ending, so a final room (cracked wall) must use the script.
    // Returns one message per problem (empty = fine).
    public static class NarratorDataCheck
    {
        public static List<string> Check(NarratorScriptSet scripts, IEnumerable<LevelDefinition> rooms)
        {
            var problems = new List<string>();
            if (scripts == null) return problems;
            foreach (var script in scripts.Rooms)
            {
                bool used = false, usedByFinal = false;
                foreach (var room in rooms)
                {
                    if (room == null || room.NarratorId != script.Id) continue;
                    used = true;
                    if (room.IsFinalRoom) usedByFinal = true;
                    foreach (char exit in script.ExitSymbols)
                        if (!HasRealExit(room, exit))
                            problems.Add($"[{script.Id}] has 'on exit-{exit}', but room '{room.Id}' has no real exit '{exit}'");
                    foreach (char zone in script.ZoneSymbols)
                        if (!HasZone(room, zone))
                            problems.Add($"[{script.Id}] has 'on zone-{zone}', but room '{room.Id}' has no zone '{zone}'");
                }
                if (!used && (Any(script.ExitSymbols) || Any(script.ZoneSymbols)))
                    problems.Add($"[{script.Id}] has exit or zone lines, but no room uses it (narrator: {script.Id})");
                if (script.Reactive(NarratorEvent.ChallengeStart).Count > 0)
                {
                    if (!used)
                        problems.Add($"[{script.Id}] has 'on challenge-start', but no room uses it (narrator: {script.Id})");
                    if (script.Lines.Count == 0 || script.Lines[0].IsClaim)
                        problems.Add($"[{script.Id}] has 'on challenge-start', which replaces the first line, so its first line must be a 'say' line");
                }
                if (script.Reactive(NarratorEvent.NewRecord).Count > 0 && !usedByFinal)
                    problems.Add($"[{script.Id}] has 'on new-record', but no final room (cracked wall) uses it");
            }
            return problems;
        }

        static bool HasRealExit(LevelDefinition room, char symbol)
        {
            foreach (var e in room.Exits)
                if (!e.IsFake && e.Symbol == symbol) return true;
            return false;
        }

        static bool HasZone(LevelDefinition room, char symbol)
        {
            foreach (var z in room.Zones)
                if (z.Symbol == symbol) return true;
            return false;
        }

        static bool Any(IEnumerable<char> symbols)
        {
            foreach (var _ in symbols) return true;
            return false;
        }
    }
}
