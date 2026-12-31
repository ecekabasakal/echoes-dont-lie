using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Echoes.Levels;
using Echoes.Player;
using Echoes.Recording;
using Echoes.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echoes.Tests
{
    // Every flat floor in every room can be walked end to end, both ways, without jumping, and every plate on it
    // is pressed on the way (report 2026-12-28: "can't walk left onto plate a in 3-2"). Uses the real game rig and
    // real input (SolutionTestBase). A floor run is a maximal row of cells the player can stand in at one height:
    // empty, wall right below, and none of a closed obstacle (door, cracked wall, crash dialog), a room exit (or
    // the cell next to one), a lethal hazard or a moving platform's path. Decor, zones, safe hazards and plates are part of the run, so a
    // snag on any of them (or on a seam between wall boxes) fails the walk. The final room is left out (moving
    // there is the final choice; FinalRoomRunTests walks it).
    public sealed class WalkFloorsAndPlatesTests : SolutionTestBase
    {
        const float FeetTolerance = 0.05f;
        const int StuckSteps = 10;

        static IEnumerable<string> RoomIds()
        {
            var ids = RoomOrder.ParseIds(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/RoomOrder.txt")));
            foreach (var id in ids)
            {
                string text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Levels", id + ".txt"));
                var parsed = LevelParser.Parse(text, id);
                if (parsed.Success && !parsed.Definition.IsFinalRoom) yield return id;
            }
        }

        [UnityTest]
        public IEnumerator EveryFloorRun_WalksBothWays_AndPressesItsPlates([ValueSource(nameof(RoomIds))] string id)
        {
            yield return StartRoom(id);
            expectedLoop = 0; // the walks restart the room themselves
            var blocked = BlockedCells(def);
            var runs = FloorRuns(def, blocked);
            var failures = new List<string>();
            var plateWalks = new int[def.Plates.Count];

            foreach (var run in runs)
            {
                var plates = new List<int>();
                for (int i = 0; i < def.Plates.Count; i++)
                {
                    var r = def.Plates[i].Rect;
                    if (r.y == run.y && r.xMin >= run.xMin && r.xMax <= run.xMax) plates.Add(i);
                }
                yield return Walk(run, 1, plates, plateWalks, failures);
                yield return Walk(run, -1, plates, plateWalks, failures);
            }

            for (int i = 0; i < def.Plates.Count; i++)
            {
                var r = def.Plates[i].Rect;
                if (plateWalks[i] > 0) continue;
                bool floorLeft = Standable(def, blocked, r.xMin - 1, r.y), floorRight = Standable(def, blocked, r.xMax, r.y);
                if (floorLeft || floorRight)
                    failures.Add($"plate {def.Plates[i].Symbol} at x {r.x} y {r.y} has floor beside it but was never walked onto");
            }

            Debug.Log($"[WalkFloors] {id}: {runs.Count} floor runs walked both ways; plates walked onto: " +
                      string.Join(", ", PlateSummary(plateWalks)));
            Assert.IsEmpty(failures, $"room {id}:\n" + string.Join("\n", failures));
        }

        // Regression guard for the one-way rule (spec 4.3, developer decision 2026-12-28: an echo must never wall off
        // a path): echoes do not collide with the player sideways, and a standing echo's head (a full tile above the
        // player's feet) is never solid from the side, so an echo standing on any floor run is walked through, both
        // ways, without jumping and without being lifted onto its head. The mid-air head case is covered below.
        [UnityTest]
        public IEnumerator EveryFloorRun_WalksThroughAnEchoStandingOnIt([ValueSource(nameof(RoomIds))] string id)
        {
            yield return StartRoom(id);
            expectedLoop = 0;
            var runs = FloorRuns(def, BlockedCells(def));
            var failures = new List<string>();
            var none = new List<int>();
            foreach (var run in runs)
            {
                var echo = StandingEcho(new Vector2(run.xMin + run.width * 0.5f, run.y + PlayerController.BodySize.y * 0.5f));
                yield return Walk(run, 1, none, null, failures);
                yield return Walk(run, -1, none, null, failures);
                Object.Destroy(echo.gameObject);
            }
            Debug.Log($"[WalkFloors] {id}: walked through an echo on {runs.Count} floor runs, both ways");
            Assert.IsEmpty(failures, $"room {id}, echo standing mid-run:\n" + string.Join("\n", failures));
        }

        // An echo frozen mid-jump with its head top a hair above the floor (within PlayerController.EchoHeadTopEpsilon
        // of the feet) is solid, and its side used to stop a walking player (3-2 probe, 2026-12-28). The player
        // steps up onto it and walks on, both ways, without jumping.
        [UnityTest]
        public IEnumerator MidAirEchoHead_JustAboveTheFloor_IsSteppedOver([Values(0.02f, 0.04f, 0.06f)] float headAboveFloor)
        {
            yield return StartRoom("3-2");
            expectedLoop = 0;
            var run = new RectInt(1, 1, 9, 1); // lower corridor, x 1-9 (plate a to the block)
            var failures = new List<string>();
            var echo = StandingEcho(new Vector2(5.5f, 1f + headAboveFloor - PlayerController.BodySize.y * 0.5f));
            // Up onto the head and down off it again: a drop of up to 0.08, a step or two in the air.
            yield return Walk(run, 1, new List<int>(), null, failures, 0.1f, false);
            yield return Walk(run, -1, new List<int>(), null, failures, 0.1f, false);
            Object.Destroy(echo.gameObject);
            Assert.IsEmpty(failures, $"head top floor + {headAboveFloor}:\n" + string.Join("\n", failures));
        }

        // Real geometry (3-2's corridor bump, x 18-19, top 2, floor 1): an echo on the lower floor right beside the
        // bump, frozen slightly up (mid-jump) so its head top is just above the bump's top. Walking off the bump
        // across it, either way, the player steps up onto the head and walks on (then drops to the floor).
        [UnityTest]
        public IEnumerator EchoBesideAStep_HeadJustAboveTheStepTop_PlayerWalksAcrossIt(
            [Values(0.02f, 0.04f)] float headAboveStep, [Values(-1, 1)] int dir)
        {
            yield return StartRoom("3-2");
            expectedLoop = 0;
            float echoX = dir < 0 ? 17.5f : 20.5f, startX = dir < 0 ? 19.5f : 18.5f, passX = dir < 0 ? 16f : 22f;
            var echo = StandingEcho(new Vector2(echoX, 2f + headAboveStep - PlayerController.BodySize.y * 0.5f));
            P.ResetTo(new Vector2(startX, 2.51f));
            yield return Steps(3);
            Assert.AreEqual(2f, Feet, 0.05f, "standing on the bump");
            yield return WalkUntilPast(dir, passX, $"off the bump across the head (floor + {headAboveStep})");
            Object.Destroy(echo.gameObject);
        }

        // No headroom: a ceiling right over the player (0.015 clear) and a mid-air head 0.03 above the floor. The
        // lift would push the player into the ceiling, so there is none: the head blocks (as before the step-up),
        // and the player never clips into the ceiling. (No room has a one-tile-high passage.)
        [UnityTest]
        public IEnumerator MidAirEchoHead_UnderALowCeiling_NoLift_NoClipping([Values(-1, 1)] int dir)
        {
            yield return StartRoom("3-2");
            expectedLoop = 0;
            const float ceilingBottom = 2.03f;
            var ceiling = new GameObject("TestCeiling") { layer = Echoes.Core.Layers.World };
            ceiling.transform.position = new Vector3(6f, ceilingBottom + 0.5f, 0f);
            ceiling.AddComponent<BoxCollider2D>().size = new Vector2(6f, 1f);
            var echo = StandingEcho(new Vector2(6f, 1.03f - PlayerController.BodySize.y * 0.5f));
            P.ResetTo(new Vector2(dir > 0 ? 3.5f : 8.5f, 1.51f));
            yield return Steps(3);
            Hold(dir);
            float maxFeet = Feet;
            for (int i = 0; i < Mathf.RoundToInt(1.5f * Hz); i++)
            {
                yield return new WaitForFixedUpdate();
                maxFeet = Mathf.Max(maxFeet, Feet);
                Assert.LessOrEqual(Feet + PlayerController.BodySize.y, ceilingBottom + 0.005f, $"clipped into the ceiling at x {X:F3}");
                Assert.IsFalse(P.IsDead);
            }
            Hold(0);
            Assert.Less(maxFeet, 1.03f, "not lifted");
            Assert.AreEqual(dir > 0 ? 6f - 0.4f - 0.4f : 6f + 0.4f + 0.4f, X, 0.05f, "blocked at the head's side");
            Object.Destroy(echo.gameObject);
            Object.Destroy(ceiling);
        }

        // Holds `dir` until the player is past `passX`; fails if it stops for StuckSteps steps or dies.
        IEnumerator WalkUntilPast(int dir, float passX, string what)
        {
            Hold(dir);
            float lastX = X;
            int still = 0;
            for (int i = 0; i < Mathf.RoundToInt(2f * Hz) && dir * (X - passX) < 0f; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(P.IsDead, what + ": died");
                still = Mathf.Abs(X - lastX) < 0.001f ? still + 1 : 0;
                lastX = X;
                Assert.Less(still, StuckSteps, $"{what}: stopped at x {X:F3}, feet {Feet:F3}{ContactsText()}");
            }
            Hold(0);
            Assert.GreaterOrEqual(dir * (X - passX), 0f, $"{what}: did not get past x {passX} (x {X:F3})");
        }

        // A frozen echo (not under the room root: the walks may restart the room) (one recorded frame, never replayed) standing with its body centre at `center`.
        Echo StandingEcho(Vector2 center)
        {
            var echo = new GameObject("TestEcho").AddComponent<Echo>();
            echo.Build(PlayerController.BodySize, Vector2.zero, 0.1f);
            var recording = new EchoRecording(1);
            recording.TryAdd(new EchoFrame(center, true, EchoAnimState.Idle, EchoEvents.None));
            recording.RecordedInLoop = 1;
            echo.Bind(recording, 0);
            echo.ResetToLoopStart();
            return echo;
        }

        IEnumerable<string> PlateSummary(int[] walks)
        {
            for (int i = 0; i < walks.Length; i++)
                yield return $"{def.Plates[i].Symbol}@{def.Plates[i].Rect.x},{def.Plates[i].Rect.y} x{walks[i]}";
        }

        // Walks the run from one end cell's centre to the other's in `dir`, holding the key, never jumping.
        IEnumerator Walk(RectInt run, int dir, List<int> plates, int[] plateWalks, List<string> failures,
            float feetTolerance = FeetTolerance, bool alwaysGrounded = true)
        {
            int fromX = dir > 0 ? run.xMin : run.xMax - 1, toX = dir > 0 ? run.xMax - 1 : run.xMin;
            float target = toX + 0.5f, floor = run.y;
            string what = $"walk {(dir > 0 ? "right" : "left")} on y {run.y} from x {fromX} to x {toX}";

            float walkSeconds = Mathf.Abs(toX - fromX) / P.Tuning.moveSpeed + 1f;
            if (Ctrl.SecondsLeft < walkSeconds + 0.5f || P.IsDead) yield return Restart();

            ReleaseAll();
            P.ResetTo(new Vector2(fromX + 0.5f, floor + 0.5f + 0.01f));
            yield return Steps(3);

            var pressed = new bool[plates.Count];
            Hold(dir);
            float lastX = X;
            int still = 0, steps = 0, maxSteps = Mathf.CeilToInt(walkSeconds * Hz) + 20;
            string fail = null;
            while (true)
            {
                yield return new WaitForFixedUpdate();
                steps++;
                Mark(plates, pressed);
                if (P.IsDead) { fail = "died"; break; }
                if (completed || !game.Loop.IsRunning) { fail = "the loop stopped (room completed?)"; break; }
                if (Mathf.Abs(Feet - floor) > feetTolerance || (alwaysGrounded && !P.IsGrounded)) { fail = $"left the floor (feet {Feet:F3}, grounded {P.IsGrounded})"; break; }
                if (dir * (X - target) >= 0f) break;
                still = Mathf.Abs(X - lastX) < 0.001f ? still + 1 : 0;
                lastX = X;
                if (still >= StuckSteps) { fail = "stopped"; break; }
                if (steps > maxSteps) { fail = "too slow"; break; }
            }
            Hold(0);
            for (int i = 0; i < 3 && fail == null; i++)
            {
                yield return new WaitForFixedUpdate();
                Mark(plates, pressed);
            }

            if (fail != null) failures.Add($"{what}: {fail} at x {X:F3}{ContactsText()}");
            for (int i = 0; i < plates.Count; i++)
            {
                if (pressed[i]) { if (plateWalks != null) plateWalks[plates[i]]++; }
                else if (fail == null) failures.Add($"{what}: plate {def.Plates[plates[i]].Symbol} at x {def.Plates[plates[i]].Rect.x} was not pressed");
            }
        }

        void Mark(List<int> plates, bool[] pressed)
        {
            for (int i = 0; i < plates.Count; i++)
                pressed[i] |= game.CurrentRoom.Plates[plates[i]].State.Contains(P.GetComponent<Rigidbody2D>());
        }

        IEnumerator Restart()
        {
            ReleaseAll();
            game.RestartRoom();
            yield return null;
            for (int frames = 0; game.Bridge.InputBlocked && frames < 30; frames++) yield return null;
            Assert.IsFalse(game.Bridge.InputBlocked, "input is enabled after restarting the room");
            yield return Until(() => Ctrl.Step >= LoopStartStep, "loop start after a restart", 1f);
        }

        readonly List<ContactPoint2D> contacts = new List<ContactPoint2D>(8);

        string ContactsText()
        {
            contacts.Clear();
            P.GetComponent<Rigidbody2D>().GetContacts(contacts);
            var sb = new StringBuilder();
            foreach (var c in contacts)
                sb.Append($"; touching {c.collider.name} normal ({c.normal.x:F2}, {c.normal.y:F2}) at ({c.point.x:F2}, {c.point.y:F2})");
            return sb.ToString();
        }

        // ---------- room geometry (pure) ----------

        static bool[,] BlockedCells(LevelDefinition d)
        {
            var b = new bool[d.Width, d.Height];
            void Rect(RectInt r)
            {
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; x++)
                        if (d.InBounds(x, y)) b[x, y] = true;
            }
            foreach (var o in d.Doors) Rect(o.Rect);
            // An exit and the cell on each side of it: a player in the next cell already touches the exit.
            foreach (var o in d.Exits) Rect(new RectInt(o.Rect.x - 1, o.Rect.y, o.Rect.width + 2, o.Rect.height));
            foreach (var o in d.CrackedWalls) Rect(o.Rect);
            foreach (var o in d.DialogButtons) Rect(o.Rect);
            foreach (var o in d.Dialogs)
                foreach (var c in o.Cells) Rect(new RectInt(c, Vector2Int.one));
            foreach (var o in d.Hazards)
                if (o.IsLethal)
                    foreach (var c in o.Cells) Rect(new RectInt(c, Vector2Int.one));
            foreach (var o in d.MovingPlatforms)
            {
                var a = o.Rect;
                var e = new RectInt(o.End, a.size);
                int x0 = Mathf.Min(a.xMin, e.xMin), y0 = Mathf.Min(a.yMin, e.yMin);
                Rect(new RectInt(x0, y0, Mathf.Max(a.xMax, e.xMax) - x0, Mathf.Max(a.yMax, e.yMax) - y0));
            }
            return b;
        }

        static bool Standable(LevelDefinition d, bool[,] blocked, int x, int y) =>
            d.InBounds(x, y) && d.InBounds(x, y - 1) && !blocked[x, y]
            && d.GetTile(x, y) == TileType.Empty && d.GetTile(x, y - 1) == TileType.Wall && !blocked[x, y - 1];

        // Maximal rows of standable cells, at least 2 cells long (x, y, width, 1).
        static List<RectInt> FloorRuns(LevelDefinition d, bool[,] blocked)
        {
            var runs = new List<RectInt>();
            for (int y = 1; y < d.Height; y++)
                for (int x = 0; x < d.Width; x++)
                {
                    if (!Standable(d, blocked, x, y)) continue;
                    int x0 = x;
                    while (x < d.Width && Standable(d, blocked, x, y)) x++;
                    if (x - x0 >= 2) runs.Add(new RectInt(x0, y, x - x0, 1));
                }
            return runs;
        }
    }
}
