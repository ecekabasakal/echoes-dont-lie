using System.Collections.Generic;
using Echoes.Levels;
using Echoes.Narrator;
using Echoes.Recording;
using NUnit.Framework;
using UnityEngine;

namespace Echoes.Tests.Narrator
{
    // A small room with one of each lie subject the probe and the director handle, built headless.
    static class NarratorRoomFixture
    {
        public const string Level = @"id: t
title: Narrator Test
maxEchoes: 2
narrator: Narrator_T
---
##########
#.....E..#
#P.a.s^.X#
##########
---
legend:
# wall
P spawn
X exit
E fake-exit
a plate
s hazard visual=striped-floor lethal=false
^ hazard visual=spikes lethal=true
";

        public const string Script = @"
[Narrator_T]
say: Hello.
claim false plate: Two plates.
claim false striped-floor deadly: Stripes kill.
claim false spikes safe: Spikes are fine.
claim false fake-exit: That is the exit.
on first-echo: Echo.
on echo-survived-deadly: Survived.
on echo-died-on-safe: Died on safe.
on fake-exit-echo: Your echo left.
on fake-exit-player: You left.
on lie-caught: Caught.
on room-completed: Done.
";

        public static readonly Vector2 PlateCenter = new Vector2(3.5f, 1.5f);

        public static LevelDefinition Definition()
        {
            var r = LevelParser.Parse(Level, "narrator-test");
            Assert.IsTrue(r.Success, r.ToString());
            return r.Definition;
        }

        public static NarratorScriptSet Scripts()
        {
            var r = NarratorScriptParser.Parse(Script, "narrator-test");
            Assert.IsTrue(r.Success, r.ToString());
            return r.Scripts;
        }

        // Spawner with `count` active echoes, echo i standing still at positions[i].
        public static EchoSpawner Spawner(Transform parent, params Vector2[] positions)
        {
            var spawner = new GameObject("Echoes").AddComponent<EchoSpawner>();
            spawner.transform.SetParent(parent);
            var recordings = new List<EchoRecording>();
            foreach (var p in positions)
            {
                var rec = new EchoRecording(2);
                rec.TryAdd(new EchoFrame(p, true, EchoAnimState.Idle, EchoEvents.None));
                rec.TryAdd(new EchoFrame(p, true, EchoAnimState.Idle, EchoEvents.None));
                rec.RecordedInLoop = 1;
                recordings.Add(rec);
            }
            spawner.Sync(recordings, 2);
            return spawner;
        }

        public static int AreaIndex(LieProbe probe, string subject)
        {
            for (int i = 0; i < probe.AreaCount; i++)
                if (probe.AreaSubject(i) == subject) return i;
            Assert.Fail("no area for " + subject);
            return -1;
        }
    }
}
