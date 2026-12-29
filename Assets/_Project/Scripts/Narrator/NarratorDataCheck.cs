using System.Collections.Generic;
using Echoes.Levels;

namespace Echoes.Narrator
{
    // Cross-checks the narrator data against the rooms (Validate All Levels and an EditMode data test): an
    // `on exit-<symbol>` must name a real exit (kind 'exit', not 'fake-exit') and an `on zone-<symbol>` a zone in
    // EVERY room that uses the script, or the line would never be spoken; a script with such lines must be used
    // by at least one room. Returns one message per problem (empty = fine).
    public static class NarratorDataCheck
    {
        public static List<string> Check(NarratorScriptSet scripts, IEnumerable<LevelDefinition> rooms)
        {
            var problems = new List<string>();
            if (scripts == null) return problems;
            foreach (var script in scripts.Rooms)
            {
                bool used = false;
                foreach (var room in rooms)
                {
                    if (room == null || room.NarratorId != script.Id) continue;
                    used = true;
                    foreach (char exit in script.ExitSymbols)
                        if (!HasRealExit(room, exit))
                            problems.Add($"[{script.Id}] has 'on exit-{exit}', but room '{room.Id}' has no real exit '{exit}'");
                    foreach (char zone in script.ZoneSymbols)
                        if (!HasZone(room, zone))
                            problems.Add($"[{script.Id}] has 'on zone-{zone}', but room '{room.Id}' has no zone '{zone}'");
                }
                if (!used && (Any(script.ExitSymbols) || Any(script.ZoneSymbols)))
                    problems.Add($"[{script.Id}] has exit or zone lines, but no room uses it (narrator: {script.Id})");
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
