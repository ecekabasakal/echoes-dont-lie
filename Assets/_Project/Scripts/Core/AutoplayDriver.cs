#if ECHOES_DEMO || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using Echoes.Ending;
using Echoes.Loop;
using Echoes.Player;
using Echoes.Recording;
using Echoes.UI;
using Echoes.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Echoes.Core
{
    // Demo builds only (BuildScript -echoesDemo) and the editor: when the page URL's query has an "autoplay" parameter (ParseUrl), this plays a
    // whole CHALLENGE run by itself, for recordings and screenshots. From the title it selects CHALLENGE (it must
    // already be unlocked; otherwise it logs and stops), then plays every room of the run with the intended solutions
    // of the PlayMode tests (SolutionTestBase: Solve1_1..Solve3_2, Route2_3) and ends 3-4 by disobeying (right
    // through the opened wall). "autoplay=fast" also holds F (fast-forward) wherever the routes stand still waiting
    // (for echoes, a plate, the lift, the minimum loop length), so that run is clearly faster. After the summary
    // shows it does nothing more. Progress goes to the console: "[Echoes] AUTOPLAY room <id>", "... done <time>".
    //
    // Keys go through the normal Input System path as simulated keyboard state events (like SoakDriver). In rooms
    // it steers closed-loop on the player's position, one check per fixed step: after each step it queues the keys
    // and runs an input update at once (InputSystem.Update), so the next step sees them, as in the solution tests,
    // whatever the browser's frame rate. A route that fails (death, timeout, wrong landing) is retried after
    // clearing the echoes (hold C), at most MaxAttempts times. Never in release builds. Tests: Launch.
    public sealed class AutoplayDriver : MonoBehaviour
    {
        public const string LogPrefix = "[Echoes] AUTOPLAY";
        public const int MaxAttempts = 3;
        public const float SummaryTimeout = 60f; // real seconds from the ending's start (text and credits: 11 s)
        const float Hz = BuildInfo.PhysicsHz;
        const int LoopStartStep = 5;     // SolutionTestBase.LoopStartStep
        const float StopLead = 0.2f;     // a released run slides 0.2 tiles
        const float FeetTolerance = 0.1f;

        sealed class RouteFailed : Exception { public RouteFailed(string message) : base(message) { } }

        public static bool IsOn { get; private set; } // a driver exists (DevRoomJump hides its label)

        public bool Fast { get; private set; }
        public bool Done { get; private set; }
        public string Stopped { get; private set; } // why it gave up (null while playing or done)
        public int Retries { get; private set; }

        GameManager game;
        readonly WaitForFixedUpdate fixedStep = new WaitForFixedUpdate();

        // Held keys.
        int held;
        bool jumpDown, fastDown, clearDown;

        bool completed;
        int expectedLoop;
        string failure;
        int loopStarts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (ParseUrl(Application.absoluteURL, out bool fast)) Launch(fast);
        }

        // On when the URL's query has an "autoplay" parameter ("autoplay" or "autoplay=<value>"); fast only for
        // exactly "autoplay=fast".
        public static bool ParseUrl(string url, out bool fast)
        {
            fast = false;
            if (string.IsNullOrEmpty(url)) return false;
            int query = url.IndexOf('?');
            if (query < 0) return false;
            int hash = url.IndexOf('#', query);
            string q = hash < 0 ? url.Substring(query + 1) : url.Substring(query + 1, hash - query - 1);
            bool on = false;
            foreach (var param in q.Split('&'))
            {
                if (param == "autoplay" || param.StartsWith("autoplay=", StringComparison.Ordinal)) on = true;
                if (param == "autoplay=fast") fast = true;
            }
            return on;
        }

        // Starts playing from the title (now or once it shows). Survives scene loads.
        public static AutoplayDriver Launch(bool fast)
        {
            var go = new GameObject("AutoplayDriver");
            DontDestroyOnLoad(go);
            var driver = go.AddComponent<AutoplayDriver>();
            driver.Fast = fast;
            IsOn = true;
            Debug.Log($"{LogPrefix} on{(fast ? " (fast)" : "")}");
            return driver;
        }

        void Start() => StartCoroutine(Play());

        // Whatever ends the run (done, stopped, an error), no simulated key stays held.
        IEnumerator Play()
        {
            try
            {
                yield return PlayRun();
            }
            finally
            {
                ReleaseAll();
            }
        }

        void OnDestroy()
        {
            IsOn = false;
            if (game != null) game.Loop.Controller.LoopStarted -= OnLoopStarted;
        }

        void Stop(string why)
        {
            Stopped = why;
            ReleaseAll();
            Debug.LogWarning($"{LogPrefix} stopped: {why}");
            Destroy(gameObject); // IsOn off: the DEV label comes back
        }

        IEnumerator PlayRun()
        {
            // ---- title: select CHALLENGE ----
            TitleMenu title;
            while ((title = FindAnyObjectByType<TitleMenu>()) == null) yield return null;
            yield return new WaitForSecondsRealtime(1f); // the menu is built and selects its first entry
            if (title.ChallengeEntry == null)
            {
                Stop("CHALLENGE is locked (finish an ending first)");
                yield break;
            }
            var target = title.ChallengeEntry.gameObject;
            for (int i = 0; i < 8 && SelectedObject != target; i++) yield return Tap(Key.DownArrow);
            if (SelectedObject != target)
            {
                Stop("could not select CHALLENGE on the title");
                yield break;
            }
            yield return Tap(Key.Enter);

            // ---- the run ----
            while ((game = FindAnyObjectByType<GameManager>()) == null || !game.IsChallenge || game.CurrentRoom == null)
                yield return null;
            game.Loop.Controller.LoopStarted += OnLoopStarted;

            int roomIndex = -1;
            while (true)
            {
                while (game.RoomIndex == roomIndex || game.CurrentRoom == null || game.Bridge.InputBlocked) yield return null;
                roomIndex = game.RoomIndex;
                var def = game.CurrentDefinition;
                Debug.Log($"{LogPrefix} room {def.Id}");

                if (def.IsFinalRoom)
                {
                    yield return Final();
                    yield break;
                }

                var exits = new List<Exit>();
                foreach (var exit in game.CurrentRoom.Exits)
                {
                    if (exit.IsFake) continue;
                    exit.RoomCompleted += OnRoomCompleted;
                    exits.Add(exit);
                }
                bool done = false;
                for (int attempt = 0; attempt < MaxAttempts && !done; attempt++)
                {
                    if (attempt > 0)
                    {
                        Retries++;
                        string routeFailure = failure;
                        yield return ClearEchoes();
                        if (failure != null)
                        {
                            failure = $"{routeFailure}; then {failure}";
                            break;
                        }
                    }
                    yield return Run(Room(def.Id));
                    done = failure == null && completed;
                    if (!done) failure ??= "not completed";
                    if (!done) Debug.LogWarning($"{LogPrefix} retry {def.Id}: {failure}");
                }
                foreach (var exit in exits)
                    if (exit != null) exit.RoomCompleted -= OnRoomCompleted;
                ReleaseAll();
                if (!done)
                {
                    Stop($"room {def.Id} failed: {failure}");
                    yield break;
                }
            }
        }

        // 3-4: hold right through the opened wall to the corridor's end (disobey), then wait for the summary.
        IEnumerator Final()
        {
            var final = game.Final;
            expectedLoop = 0;
            yield return Run(Disobey(final));
            ReleaseAll();
            if (failure != null)
            {
                Stop("3-4: " + failure);
                yield break;
            }
            float until = Time.realtimeSinceStartup + SummaryTimeout;
            while (final != null && final.Sequence.Phase != EndingPhase.Summary && Time.realtimeSinceStartup < until)
                yield return null;
            if (final == null || final.Sequence.Phase != EndingPhase.Summary)
            {
                Stop("3-4: no summary");
                yield break;
            }
            Done = true;
            Debug.Log($"{LogPrefix} done {RunClock.Format(game.Clock.TotalSeconds)}");
        }

        IEnumerator Disobey(FinalRoom final)
        {
            Hold(1);
            yield return Until(() => final.EndingStarted, "the corridor's end", 40f);
            Hold(0);
        }

        IEnumerator Room(string id)
        {
            completed = false;
            expectedLoop = game.Loop.LoopNumber;
            yield return AlignLoopStart("room start");
            switch (id)
            {
                case "1-1": yield return Solve1_1(); break;
                case "1-2": yield return Solve1_2(); break;
                case "1-3": yield return Solve1_3(); break;
                case "1-4": yield return Solve1_4(); break;
                case "2-1": yield return Solve2_1(); break;
                case "2-3": yield return Route2_3(); break;
                case "3-1": yield return Solve3_1(); break;
                case "3-2": yield return Solve3_2(); break;
                default: throw new RouteFailed($"no route for room {id}");
            }
        }

        void OnRoomCompleted() => completed = true;
        void OnLoopStarted() => loopStarts++;

        // Retry: hold C until the room restarts at loop 1 without echoes.
        IEnumerator ClearEchoes()
        {
            ReleaseAll();
            yield return Steps(2);
            int starts = loopStarts;
            clearDown = true;
            Send(true);
            float until = Time.realtimeSinceStartup + 4f;
            while (loopStarts == starts && Time.realtimeSinceStartup < until) yield return fixedStep;
            clearDown = false;
            Send(true);
            failure = loopStarts == starts ? "holding C did not restart the room" : null;
        }

        // ---------- the routes (SolutionTestBase, route A) ----------

        IEnumerator Solve1_1()
        {
            yield return JumpAt(1, 6.6f, 1f, 2f, "hop the 1-tile step");
            yield return JumpAt(1, 10.4f, 2f, 4f, "full-jump the 2-tile step");
            yield return JumpAt(1, 15.3f, 4f, 4f, "jump the pit");
            yield return UntilCompleted("the exit", 3f);
        }

        IEnumerator Solve1_2()
        {
            var door = VerticalDoor();
            yield return JumpAt(-1, 10.6f, 1f, float.NaN, "hop the bump");
            yield return RunTo(1.6f, "plate a");
            yield return EndLoopWithR("loop 1 on plate a");
            // Wait at the closed door A for echo 1 to reach plate a, then through A to the exit.
            yield return RunTo(20.4f, "the closed door A", 2f);
            yield return StandUntil(() => door.IsOpen, "door A to open (echo 1 on a)", 8f);
            Hold(1);
            yield return UntilCompleted("the exit", 4f);
        }

        IEnumerator Solve1_3()
        {
            yield return RunUntil(1, () => X >= 15.5f, "the foot of the wall");
            yield return EndLoopWithR("loop 1 at the wall");
            yield return RunUntil(1, () => X >= 15.5f, "follow echo 1 to the wall");
            yield return UntilEchoFrozen(0, "echo 1 at the wall");
            yield return Jump(0, "onto echo 1's head", 2f);
            yield return Jump(1, "onto the ledge", 4f);
            Hold(1);
            yield return UntilCompleted("the exit", 3f);
        }

        IEnumerator Solve1_4()
        {
            yield return RunTo(13.5f, "plate a");
            yield return EndLoopWithR("loop 1 on plate a");
            Hold(1);
            yield return UntilCompleted("through door A to exit 1", 6f);
        }

        IEnumerator Solve2_1()
        {
            yield return RunUntil(1, () => X >= 18.5f, "the foot of the pillar");
            yield return EndLoopWithR("loop 1 on the stripes");
            yield return RunUntil(1, () => X >= 18.5f, "follow echo 1 to the pillar");
            yield return UntilEchoFrozen(0, "echo 1 at the pillar");
            yield return Jump(0, "onto echo 1's head", 2f);
            yield return Jump(1, "onto the pillar", 4f);
            Hold(1);
            yield return UntilCompleted("the exit", 3f);
        }

        // 2-3: a step echo just right of the lift; next loop onto its head, the lift at its low point, ride, over
        // wall x 4.
        IEnumerator Route2_3()
        {
            const float stopX = 8.5f;
            var lift = PlatformMoving(true);
            int lowStep = Mathf.RoundToInt(4f * Hz);
            yield return RunTo(stopX, "just right of the lift");
            yield return EndLoopWithR("loop with the step echo");
            yield return RunTo(stopX, "the step echo");
            yield return UntilEchoFrozen(0, "the step echo");
            yield return Jump(0, "onto the step echo's head", 2f);
            yield return StandUntil(() => LiftTop(lift) <= 4.2f, "the lift's low point", 5f);
            Check(Ctrl.Step < lowStep, "missed the lift's low point");
            yield return Jump(-1, "onto the lift at its low point", float.NaN);
            Hold(0);
            Check(Mathf.Abs(LiftTop(lift) - Feet) < FeetTolerance, "did not land on the lift");
            yield return Until(() => Ctrl.Step > lowStep && LiftTop(lift) >= 6.5f, "the lift to rise", 4f);
            yield return Jump(-1, "from the lift over wall x 4", float.NaN);
            Hold(-1);
            yield return UntilCompleted("exit 1", 3f);
        }

        IEnumerator Solve3_1()
        {
            yield return Route3_1();
            yield return EndLoopWithR("loop 1 on the title bar");
            yield return Route3_1();
            yield return UntilEchoFrozen(0, "echo 1 at the title bar's left end");
            yield return Jump(0, "onto echo 1's head", 9f);
            yield return Jump(-1, "onto the exit ledge", 11f);
            Hold(-1);
            yield return UntilCompleted("the exit", 3f);
        }

        IEnumerator Route3_1()
        {
            yield return JumpAt(1, 24.6f, 1f, 3f, "onto the step");
            yield return JumpAt(1, 26.4f, 3f, 5f, "onto the pillar");
            yield return JumpAt(-1, 29.2f, 5f, 7f, "onto the ledge");
            yield return JumpAt(-1, 26f, 7f, 8f, "onto the title bar");
            yield return RunTo(9.6f, "the title bar's left end", 4f);
            Check(Mathf.Abs(Feet - 8f) < FeetTolerance, "not on the title bar");
        }

        IEnumerator Solve3_2()
        {
            var plate = PlateNear(1.5f);
            yield return Route3_2Holder(plate, "loop 1 holder");
            yield return Route3_2Holder(plate, "loop 2 holder");
            yield return JumpAt(1, 15.6f, 1f, float.NaN, "hop the corridor bump");
            yield return JumpAt(1, 26.4f, 1f, 3f, "through door A onto the step");
            yield return JumpAt(1, 28.45f, 3f, 5f, "onto the pillar");
            yield return JumpAt(-1, 29.6f, 5f, 6f, "onto the upper floor");
            yield return JumpAt(-1, 9f, 6f, 7f, "across the trapdoor onto the raised floor");
            Hold(-1);
            yield return UntilCompleted("the exit", 3f);
        }

        // Stand on plate a (x 1) until 5 s, step right off it, press R.
        IEnumerator Route3_2Holder(PressurePlate plate, string what)
        {
            yield return RunTo(1.5f, what + ": plate a");
            Check(plate.IsActive, what + ": not on plate a");
            yield return StandUntil(() => Ctrl.Step >= Mathf.RoundToInt(5f * Hz), what + ": hold a until 5 s", 5f);
            yield return RunTo(3f, what + ": step off a");
            yield return EndLoopWithR(what);
        }

        // ---------- moves (SolutionTestBase) ----------

        PlayerController P => game.Player;
        LoopController Ctrl => game.Loop.Controller;
        float X => P.Position.x;
        float Feet => P.Position.y - PlayerController.BodySize.y * 0.5f;

        IEnumerator RunTo(float targetX, string what, float maxSeconds = 6f)
        {
            int dir = targetX > X ? 1 : -1;
            Hold(dir);
            yield return Until(() => dir > 0 ? X >= targetX - StopLead : X <= targetX + StopLead, what, maxSeconds);
            Hold(0);
            yield return UntilStopped(what);
        }

        IEnumerator RunUntil(int dir, Func<bool> reached, string what, float maxSeconds = 6f)
        {
            Hold(dir);
            yield return Until(() => P.IsGrounded && reached(), what, maxSeconds);
            Hold(0);
            yield return UntilStopped(what);
        }

        IEnumerator UntilStopped(string what) =>
            Until(() => P.IsGrounded && Mathf.Abs(P.Velocity.x) < 0.01f, what + " (stopped)", 1f);

        IEnumerator Jump(int dir, string what, float expectFeet)
        {
            Hold(dir);
            JumpKey(true);
            yield return Until(() => !P.IsGrounded || completed, what + " (take-off)", 0.3f);
            yield return Until(() => P.IsGrounded || completed, what + " (landing)", 3f);
            JumpKey(false);
            if (!completed && !float.IsNaN(expectFeet))
                Check(Mathf.Abs(Feet - expectFeet) < FeetTolerance, $"{what}: landed at feet {Feet:F2}");
        }

        IEnumerator JumpAt(int dir, float x, float fromFeet, float toFeet, string what, float maxSeconds = 6f)
        {
            Hold(dir);
            yield return Until(() => P.IsGrounded && Mathf.Abs(Feet - fromFeet) < FeetTolerance
                && (dir > 0 ? X >= x : X <= x) && dir * P.Velocity.x >= 0f, what + " (take-off point)", maxSeconds);
            yield return Jump(dir, what, toFeet);
        }

        IEnumerator UntilEchoFrozen(int index, string what)
        {
            var echo = game.Loop.EchoSpawner.GetActive(index);
            Check(echo != null, what + ": no echo");
            yield return StandUntil(() => echo.FrameIndex >= echo.Recording.Count - 1, what, 15f);
            Check(!echo.IsDead, what + ": the echo died");
        }

        // Presses R after the minimum loop length and waits for the next loop.
        IEnumerator EndLoopWithR(string what)
        {
            yield return StandUntil(() => Ctrl.Step >= Ctrl.MinLoopSteps, what + ": the minimum loop length", 15f);
            int loop = game.Loop.LoopNumber;
            ReleaseAll();
            Tap(Key.R, true);
            expectedLoop = loop + 1;
            yield return Until(() => game.Loop.LoopNumber == loop + 1, what + " (R ends the loop)", 0.2f);
            yield return AlignLoopStart(what);
        }

        // Every loop's route starts at the same loop step, so the player follows its echoes as they recorded it.
        IEnumerator AlignLoopStart(string what) =>
            Until(() => Ctrl.Step >= LoopStartStep, what + " (loop start step)", 1f);

        IEnumerator UntilCompleted(string what, float maxSeconds) => Until(() => completed, what, maxSeconds);

        // Stands still until `condition`; "fast" holds F meanwhile (fast-forward).
        IEnumerator StandUntil(Func<bool> condition, string what, float maxSeconds)
        {
            Hold(0);
            if (Fast) { fastDown = true; Send(true); }
            yield return Until(condition, what, maxSeconds);
            if (fastDown) { fastDown = false; Send(true); }
        }

        // Waits fixed steps until `condition`, at most `maxSeconds` of game time; fails on a death or an unexpected
        // loop end (0 = no loop: the final room).
        IEnumerator Until(Func<bool> condition, string what, float maxSeconds)
        {
            int maxSteps = Mathf.CeilToInt(maxSeconds * Hz);
            for (int i = 0; !condition(); i++)
            {
                if (P.IsDead) throw new RouteFailed($"died while waiting for {what} ({Where()})");
                if (expectedLoop > 0 && !completed && game.Loop.LoopNumber > expectedLoop)
                    throw new RouteFailed($"the loop ended while waiting for {what} ({Where()})");
                if (i >= maxSteps) throw new RouteFailed($"timed out waiting for {what} ({Where()})");
                yield return fixedStep;
            }
        }

        IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++) yield return fixedStep;
        }

        string Where() => $"x {X:F2}, feet {Feet:F2}, loop {game.Loop.LoopNumber} step {Ctrl.Step}";

        static void Check(bool condition, string what)
        {
            if (!condition) throw new RouteFailed(what);
        }

        // Runs a route (nested IEnumerators) as one coroutine; a RouteFailed (or any error) ends it into `failure`.
        IEnumerator Run(IEnumerator route)
        {
            failure = null;
            var stack = new Stack<IEnumerator>();
            stack.Push(route);
            while (stack.Count > 0)
            {
                object current;
                try
                {
                    if (!stack.Peek().MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }
                    current = stack.Peek().Current;
                }
                catch (Exception e)
                {
                    failure = e is RouteFailed ? e.Message : e.ToString();
                    ReleaseAll();
                    yield break;
                }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
        }

        // ---------- room objects (SolutionTestBase) ----------

        float LiftTop(MovingPlatform lift) => lift.GetComponent<Rigidbody2D>().position.y + lift.Size.y * 0.5f;

        MovingPlatform PlatformMoving(bool vertical)
        {
            foreach (var p in game.CurrentRoom.Platforms)
                if (vertical ? p.Path.Offset.y != 0f : p.Path.Offset.x != 0f) return p;
            throw new RouteFailed("no moving platform");
        }

        PressurePlate PlateNear(float x)
        {
            foreach (var p in game.CurrentRoom.Plates)
                if (Mathf.Abs(p.transform.position.x - x) < 1f) return p;
            throw new RouteFailed($"no plate near x {x}");
        }

        Door VerticalDoor()
        {
            foreach (var d in game.CurrentRoom.Doors)
            {
                var size = d.GetComponent<BoxCollider2D>().size;
                if (size.y > size.x) return d;
            }
            throw new RouteFailed("no vertical door");
        }

        // ---------- keys ----------

        static GameObject SelectedObject => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        // -1 holds Left, 1 holds Right, 0 releases both.
        void Hold(int dir)
        {
            if (dir == held) return;
            held = dir;
            Send(true);
        }

        void JumpKey(bool down)
        {
            if (down == jumpDown) return;
            jumpDown = down;
            Send(true);
        }

        void ReleaseAll()
        {
            held = 0;
            jumpDown = fastDown = clearDown = false;
            Send(game != null);
        }

        // A key press and release on top of the held keys, both applied at once (R).
        void Tap(Key key, bool immediate)
        {
            Send(immediate, key);
            Send(immediate);
        }

        // Menu keys: queued for the next frame's input update, where the UI module reads them. Held for two frames
        // only: a longer hold can repeat the move.
        IEnumerator Tap(Key key)
        {
            Send(false, key);
            yield return null;
            yield return null;
            Send(false);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        // Queues the whole keyboard state: the held keys plus `extra`. immediate: runs an input update now, so the
        // next fixed step sees it (actions fire here, as with real keys at the frame's input update).
        void Send(bool immediate, Key extra = Key.None)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            var state = new KeyboardState();
            if (held < 0) state.Press(Key.LeftArrow);
            else if (held > 0) state.Press(Key.RightArrow);
            if (jumpDown) state.Press(Key.Space);
            if (fastDown) state.Press(Key.F);
            if (clearDown) state.Press(Key.C);
            if (extra != Key.None) state.Press(extra);
            InputSystem.QueueStateEvent(keyboard, state);
            if (immediate) InputSystem.Update();
        }
    }
}
#endif
