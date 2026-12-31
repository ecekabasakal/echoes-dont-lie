using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Levels
{
    // Semantic checks on a LevelDefinition. LevelParser runs this automatically; it can also be run on
    // definitions built in code (editor tools, tests).
    public static class LevelValidator
    {
        // Above these a room still loads, with a warning (recording buffers grow with loop x echoes).
        public const float MaxRecommendedLoopSeconds = 120f;
        public const int MaxRecommendedEchoes = 16;

        public static List<LevelMessage> Validate(LevelDefinition def, string sourceName)
        {
            var messages = new List<LevelMessage>();
            string source = string.IsNullOrEmpty(sourceName) ? "<level>" : sourceName;

            void Error(SourcePos pos, string text) => messages.Add(new LevelMessage(MessageSeverity.Error, source, pos, text));
            void Warn(SourcePos pos, string text) => messages.Add(new LevelMessage(MessageSeverity.Warning, source, pos, text));

            // Header
            if (string.IsNullOrWhiteSpace(def.Id))
                Error(def.HeaderPos("id"), "room has no id");
            if (!(def.LoopSeconds > 0f))
                Error(def.HeaderPos("loop"), $"loop must be greater than 0 seconds, got {def.LoopSeconds}");
            if (def.DisplayedLoopSeconds.HasValue && !(def.DisplayedLoopSeconds.Value > 0f))
                Error(def.HeaderPos("displayedLoop"), $"displayedLoop must be greater than 0 seconds, got {def.DisplayedLoopSeconds.Value}");
            if (def.MaxEchoes < 0)
                Error(def.HeaderPos("maxEchoes"), $"maxEchoes must be 0 or more, got {def.MaxEchoes}");
            if (def.LoopSeconds > MaxRecommendedLoopSeconds)
                Warn(def.HeaderPos("loop"), $"loop is {def.LoopSeconds} s; more than {MaxRecommendedLoopSeconds} s is unusually long");
            if (def.MaxEchoes > MaxRecommendedEchoes)
                Warn(def.HeaderPos("maxEchoes"), $"maxEchoes is {def.MaxEchoes}; more than {MaxRecommendedEchoes} is unusually many");

            // Grid
            if (def.Width <= 0 || def.Height <= 0 || def.Tiles == null || def.Tiles.Length != def.Width * def.Height)
                Error(def.GridPos, $"grid is empty or its tile array does not match {def.Width}x{def.Height}");

            // Spawn
            if (def.Spawns.Count == 0)
                Error(def.GridPos, "room has no spawn: declare one (e.g. 'P spawn' in the legend) and place it once in the grid");
            else if (def.Spawns.Count > 1)
                Error(def.Spawns[1].Pos, $"room has {def.Spawns.Count} spawns (first at {def.Spawns[0].Pos}); exactly one is allowed");
            foreach (var s in def.Spawns)
                if (s.Rect.width != 1 || s.Rect.height != 1)
                    Error(s.Pos, $"spawn '{s.Symbol}' must be a single tile, got {s.Rect.width}x{s.Rect.height}");

            // Exits
            bool hasRealExit = false;
            foreach (var e in def.Exits)
                if (!e.IsFake) hasRealExit = true;
            if (!hasRealExit)
                Error(def.GridPos, "room has no real exit (kind 'exit'); a fake-exit alone can't complete the room");

            // Doors and plates
            var usedPlates = new HashSet<char>();
            foreach (var door in def.Doors)
            {
                if (door.Plates.Count == 0)
                {
                    Error(door.Pos, $"door '{door.Symbol}' has no links; add '{door.Symbol} = a' (or 'a & b', 'a | b') to the links: block");
                    continue;
                }
                for (int i = 0; i < door.Plates.Count; i++)
                {
                    char p = door.Plates[i];
                    var pos = i < door.PlatePositions.Count ? door.PlatePositions[i] : door.Pos;
                    if (def.FindPlate(p) == null)
                        Error(pos, $"door '{door.Symbol}' links to '{p}', which is not a plate in this room");
                    else
                        usedPlates.Add(p);
                }
            }
            foreach (var plate in def.Plates)
                if (!usedPlates.Contains(plate.Symbol))
                    Warn(plate.Pos, $"plate '{plate.Symbol}' is not linked to any door");

            // Hazards: visual and lethality are independent and both must be explicit.
            foreach (var hz in def.Hazards)
            {
                if (hz.Visual == HazardVisual.Unset)
                    Error(hz.LegendPos, $"hazard '{hz.Symbol}' has no visual type (red-floor, spikes or striped-floor)");
                if (hz.Lethality == Lethality.Unset)
                    Error(hz.LegendPos, $"hazard '{hz.Symbol}' has no explicit lethality (lethal=true or lethal=false)");
            }

            // Decor: purely visual, but its look must be explicit.
            foreach (var d in def.Decors)
                if (d.Look == DecorKind.Unset)
                    Error(d.LegendPos, $"decor '{d.Symbol}' has no look (pipe, cable, rail, vent, sign, crate or window)");

            // Moving platforms
            foreach (var mp in def.MovingPlatforms)
            {
                if (!(mp.PeriodSeconds > 0f))
                    Error(mp.LegendPos, $"platform '{mp.Symbol}' period must be greater than 0 seconds, got {mp.PeriodSeconds}");
                if (!def.InBounds(mp.Rect))
                    Error(mp.Pos, $"platform '{mp.Symbol}' start is outside the {def.Width}x{def.Height} grid");
                var end = new RectInt(mp.End, mp.Rect.size);
                if (!def.InBounds(end))
                    Error(mp.LegendPos, $"platform '{mp.Symbol}' end point (move={mp.Offset.x},{mp.Offset.y}) puts it outside the {def.Width}x{def.Height} grid");
                if (mp.Offset == Vector2Int.zero)
                    Warn(mp.LegendPos, $"platform '{mp.Symbol}' never moves (move=0,0)");
            }

            // Forged echoes (memory lie, ForgedEchoModifier)
            var forgedNumbers = new Dictionary<int, SourcePos>();
            foreach (var f in def.ForgedEchoes)
            {
                if (f.Action == ForgedAction.Unset)
                    Error(f.Pos, "forged echo has no action (action=step-off)");
                if (f.EchoNumber < 1)
                    Error(f.Pos, $"forged echo= must be 1 or more (1 = the first echo made in the room), got {f.EchoNumber}");
                else if (f.EchoNumber > def.MaxEchoes)
                    Error(f.Pos, $"forged echo={f.EchoNumber} can never exist: maxEchoes is {def.MaxEchoes}");
                else if (forgedNumbers.TryGetValue(f.EchoNumber, out var first))
                    Error(f.Pos, $"echo {f.EchoNumber} is forged twice (first on line {first.Line})");
                else forgedNumbers[f.EchoNumber] = f.Pos;
                if (!(f.AtSeconds >= 0f) || !(f.AtSeconds < def.LoopSeconds))
                    Error(f.Pos, $"forged at={f.AtSeconds} must be from 0 to less than the loop length ({def.LoopSeconds} s)");
                if (f.Action == ForgedAction.StepOff && (f.Dx == 0f || float.IsNaN(f.Dx) || float.IsInfinity(f.Dx)))
                    Error(f.Pos, "forged step-off needs a non-zero dx= (tiles sideways, negative = left)");
                // The echo's path is unknown here, so only the distance can be checked: a step-off of the room's
                // width or more always leaves the room. Floor and walls along the way are the designer's job.
                else if (f.Action == ForgedAction.StepOff && def.Width > 0 && Mathf.Abs(f.Dx) >= def.Width)
                    Error(f.Pos, $"forged step-off dx={f.Dx} is not inside the {def.Width}-tile-wide room (|dx| must be less than the width)");
            }

            // Crash dialog: starting next to CLOSE GAME would reset the room at once.
            foreach (var b in def.DialogButtons)
            {
                if (!b.IsClose) continue;
                var near = new RectInt(b.Rect.xMin - 1, b.Rect.yMin - 1, b.Rect.width + 2, b.Rect.height + 2);
                foreach (var s in def.Spawns)
                    if (near.Overlaps(s.Rect))
                        Error(s.Pos, $"spawn '{s.Symbol}' touches close-button '{b.Symbol}' (at {b.Pos}); the room would reset as soon as it starts");
            }

            foreach (var m in messages) m.RoomId = def.Id;
            return messages;
        }
    }
}
