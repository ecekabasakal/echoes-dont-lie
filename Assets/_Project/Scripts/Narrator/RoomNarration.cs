using System;
using System.Collections.Generic;

namespace Echoes.Narrator
{
    // One visit to one room (pure C#): queues the room's lines, speaks each reactive event at most once, and
    // catches the room's lies when an echo touches their subject. Created on room load, dropped on unload
    // (restarting the room is a new visit). The Unity side (NarratorDirector, LieProbe) feeds it events.
    // How a room's spoken lines start (RoomNarration.Begin).
    public enum RoomIntro { Normal, ChallengeStart, ChallengeRepeat }

    public sealed class RoomNarration
    {
        readonly NarratorQueue queue;
        readonly LieLedger ledger;
        readonly bool[] fired = new bool[NarratorEvents.Count];
        readonly HashSet<char> firedZones = new HashSet<char>();

        public RoomNarration(RoomScript script, NarratorQueue queue, LieLedger ledger)
        {
            Script = script ?? throw new ArgumentNullException(nameof(script));
            this.queue = queue ?? throw new ArgumentNullException(nameof(queue));
            this.ledger = ledger ?? new LieLedger();
        }

        public RoomScript Script { get; }
        public LieLedger Ledger => ledger;

        // (lie, index among the room's lies) when a lie of this room is caught for the first time.
        public event Action<NarratorLine, int> LieCaught;

        public bool HasFired(NarratorEvent e) => fired[(int)e];

        public bool HasFiredZone(char symbol) => firedZones.Contains(symbol);

        // Queues the room's lines (after whatever is still on screen) and marks its lies as told. In a challenge
        // run, a room with `on challenge-start` lines speaks them instead of its first line when the run starts
        // there (RoomIntro.ChallengeStart), and leaves out its first line on later visits (ChallengeRepeat).
        public void Begin(RoomIntro intro = RoomIntro.Normal)
        {
            var lines = Script.Lines;
            int first = 0;
            if (intro != RoomIntro.Normal && Script.Reactive(NarratorEvent.ChallengeStart).Count > 0)
            {
                first = 1;
                if (intro == RoomIntro.ChallengeStart) Trigger(NarratorEvent.ChallengeStart);
            }
            for (int i = first; i < lines.Count; i++) queue.Enqueue(lines[i]);
            if (!Script.CountsLies) return;
            for (int i = 0; i < Script.Lies.Count; i++) ledger.MarkTold(Script.LieKey(i));
        }

        // The first time `e` happens in this visit its lines are queued (or, with interrupt, replace whatever
        // is on screen). Returns true if this call was the first time.
        public bool Trigger(NarratorEvent e, bool interrupt = false)
        {
            if (fired[(int)e]) return false;
            fired[(int)e] = true;
            var lines = Script.Reactive(e);
            for (int i = 0; i < lines.Count; i++)
            {
                if (i == 0 && interrupt) queue.Interrupt(lines[i]);
                else queue.Enqueue(lines[i]);
            }
            if (interrupt && lines.Count == 0) queue.ClearAll();
            return true;
        }

        // The player entered zone `symbol`: its lines are queued the first time in this visit. Returns true if
        // this call was the first time.
        public bool TriggerZone(char symbol)
        {
            if (!firedZones.Add(symbol)) return false;
            var lines = Script.ZoneReactive(symbol);
            for (int i = 0; i < lines.Count; i++) queue.Enqueue(lines[i]);
            return true;
        }

        // The player left through real exit `symbol`: the room's `on exit-<symbol>` lines replace whatever is on
        // screen INSTEAD of room-completed; a room without lines for that exit speaks room-completed. Either way
        // the room counts as completed (HasFired(RoomCompleted)) and nothing more is spoken for it. Returns true
        // if this call was the first time.
        public bool TriggerExit(char symbol)
        {
            var lines = Script.ExitReactive(symbol);
            if (lines.Count == 0) return Trigger(NarratorEvent.RoomCompleted, true);
            if (fired[(int)NarratorEvent.RoomCompleted]) return false;
            fired[(int)NarratorEvent.RoomCompleted] = true;
            queue.Interrupt(lines[0]);
            for (int i = 1; i < lines.Count; i++) queue.Enqueue(lines[i]);
            return true;
        }

        // True while the room has a counted lie about `subject` that is not caught yet (so callers can skip
        // physics queries once everything is caught).
        public bool HasUncaughtLie(string subject)
        {
            if (!Script.CountsLies) return false;
            var lies = Script.Lies;
            for (int i = 0; i < lies.Count; i++)
                if (lies[i].Subject == subject && !ledger.IsCaught(Script.LieKey(i))) return true;
            return false;
        }

        // A live echo touched `subject`: catches every uncaught counted lie about it. Returns how many.
        public int EchoTouched(string subject)
        {
            if (!Script.CountsLies) return 0;
            int count = 0;
            var lies = Script.Lies;
            for (int i = 0; i < lies.Count; i++)
            {
                if (lies[i].Subject != subject || !ledger.MarkCaught(Script.LieKey(i))) continue;
                count++;
                LieCaught?.Invoke(lies[i], i);
            }
            if (count > 0) Trigger(NarratorEvent.LieCaught);
            return count;
        }

        public ClaimSays SaysAbout(string subject) => Script.SaysAbout(subject);
    }
}
