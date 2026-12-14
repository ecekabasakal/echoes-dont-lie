# Plan — Echoes Don't Lie

Status: **approved 2026-12-14 (compressed plan, finish as early as possible).** M0 done; M1 started 2026-12-14. The spec is `docs/EchoesDontLie.md`.
Start 2026-12-11 · presentation **2027-01-01 — TENTATIVE** (working target only; Ece gives the real date as soon as the instructor announces it, and it may be earlier) · Unity 6000.6.9f1 · URP 2D · new Input System · Windows + macOS.

Every milestone ends the same way: compile in batchmode → all tests pass in batchmode → commit(s) with no Claude attribution (spec 2.1) → PR into `main` (squash) → summary for Ece (what changed, how to test it in the editor, open questions) → docs updated. I ask before every first push of a branch.

### Rule: a presentable build at the end of every milestone

Because the presentation date is tentative and could move earlier, **M1, M2 and M3 each end with a presentable build**:
- a playable sequence of every room finished so far, in game order;
- it starts at the title screen (before M3: a simple start screen) and ends on a short **"end of demo"** screen;
- no errors: the build compiles in batchmode, the build log and a scripted run through every room show no errors or exceptions, and Ece confirms by playing it (I can't judge how it plays myself).

**If the date moves earlier:** I propose what to cut so we can present the latest presentable build (or finish one sooner). I ask Ece before cutting anything; nothing is dropped without Ece's OK.

**Strategy (2026-12-14):** finish as early as possible, not just by the tentative date. No scope cuts; tests, "ask, don't guess" and the Definition of Done stay the same. Speed comes from (1) parallel subagents on non-overlapping files (each in its own git worktree, merged by me; qa-tester queues every Unity run), (2) starting docs-only and style work early (Q-A, Q-B), (3) Ece's inputs on fixed dates.

| Milestone | Dates (tentative) | Goal | Presentable build |
|---|---|---|---|
| M0 Setup | Dec 11–14 | Project, repo, docs, test pipeline | — |
| M1 Core loop graybox | **Dec 15–17** | Rooms 1-1…1-4 with white boxes; **playtest gate** | Dec 17 |
| M2 Lies and content | **Dec 18–21** | Narrator, fake UI, forged/decaying echoes, rooms 2-1…3-3 | Dec 21 |
| M3 Style, ending, polish | **Dec 22–24** | 1-bit style, title/pause/settings, room 3-4 + both endings, builds | Dec 24 (release candidate) |
| M4 Presentation | **Dec 25–26** | Final GDD, demo path, debug room jump, final check | — |

Earliest finish **Dec 26**; realistic **Dec 26–28**. Known risks: a second M1 feel-tuning round (+1 day), the URP 2D dither shader (+1 day), Christmas availability (open: if Ece and the teammate are away Dec 24–26, the final playtest and M4 move to Dec 27–28).

**Early starts (approved, Q-A/Q-B):** narrator script draft and GDD draft run during M1 (docs only; game code still waits for the playtest gate). visual-engineer starts M3 style work (shader, background, sprites, fonts) during M2, once the concept art is in `docs/concept/`.

### Ece's inputs on the critical path

| Input | Latest date | Blocks |
|---|---|---|
| M1 playtest | Dec 17 evening (feedback by Dec 18 morning) | All of M2 |
| Narrator script approval | Dec 19 (draft ready ~Dec 16) | Final narrator lines, M2 build |
| Concept art (Q12) | **Dec 17** | All visual work (early start in M2) |
| Font license check together | Dec 19 | Fonts in M3 |
| Windows Build Support installed (Q18) | Dec 21 | Windows build in M3 |
| M2 build check | Dec 21–22 | M3 |
| Final playtest | Dec 24 | M4 |
| Christmas availability | as soon as possible | M3/M4 dates |
| Real presentation date (Q10b) | when announced | If earlier: cut proposal |

---

## M0 — Setup (Dec 11–14)

- [x] Ask the setup questions; log the answers in `DECISIONS.md`
- [x] Move the project to `~/Projects/echoes-dont-lie`; install git-lfs
- [x] **Ece:** quit Claude Code and restart it from `~/Projects/echoes-dont-lie` (needed before we can use the subagents)
- [x] Create the Unity project in batchmode (`-createProject`, 6000.6.9f1). Packages added through `Packages/manifest.json`: URP 17.6.0, Input System 1.20.1, Test Framework 1.8.0, 2D Sprite, 2D Tilemap, uGUI 2.6.0 (official Unity packages bundled with the editor)
- [x] Editor setup script `Tools/Echoes/Setup Project`: URP asset + 2D Renderer on every quality level, Visible Meta Files + Force Text, 2D editor mode, fixed timestep 0.02 s (50 Hz). New Input System set as active input handling. (Pixel Perfect Camera and 60 fps are per-scene/runtime, so they move to M1 with the first scene.)
- [x] Folder layout from Section 6.2 under `Assets/_Project/` + assembly definitions (`Echoes.Runtime`, `Echoes.Editor`, `Echoes.Tests.EditMode`, `Echoes.Tests.PlayMode`)
- [x] Smoke tests run in batchmode with `tools/unity-test.sh`: EditMode 4/4 and PlayMode 1/1 passed on 2026-12-14
- [x] `.gitignore` (Unity), `.gitattributes` (LFS for png, psd, jpg, wav, ogg, mp3, ttf, otf; LF for text assets)
- [x] `README.md` skeleton; stubs for `docs/GDD.md`, `docs/LEVEL_FORMAT.md`, `docs/NARRATOR_SCRIPT.md`; short `CLAUDE.md`
- [x] Agent files from Appendix A in `.claude/agents/` (Section 12.2), copied verbatim
- [x] `git init -b main`, set local `user.name` / `user.email` (Q8), first commit; show `git log -1 --format=%B`
- [x] `gh repo create ecekabasakal/echoes-dont-lie --public` + description; repo settings: squash merge only, squash message = commit details
- [x] **Ask Ece**, then push `main` for the first time
- [x] Summary for Ece

## M1 — Core loop graybox (Dec 15–17)

Branches: `feat/player`, `feat/loop-echo`, `feat/world-objects`, `feat/levels` (one PR each, merged in this order).

Parallel waves (each agent in its own worktree, files never overlap):
- **Wave 1 (Dec 14–15):** gameplay-engineer ×3: player (`Scripts/Player`) · loop + echo core (`Scripts/Loop`, `Scripts/Echo`, `IResettable` in `Scripts/Core`) · level format + parser (`Scripts/Levels`, `docs/LEVEL_FORMAT.md`). narrative-writer: narrator script draft (`docs/NARRATOR_SCRIPT.md`).
- **Wave 2 (Dec 15–16):** gameplay-engineer: world objects (`Scripts/World`) · level-designer: rooms 1-1…1-4 + `docs/LEVELS.md`. I draft `docs/GDD.md`.
- **Wave 3 (Dec 16–17):** loader, scenes, start/end screens, HUD, build script; qa-tester: full test run + presentable build.

1. **Player** — `PlayerInputReader` (Input System actions from the Section 4.7 table, including hold-C 1 s), `PlayerController` (move, jump, coyote time 0.1 s, jump buffer 0.12 s, variable jump height; no double jump or wall jump). Placeholder block sprite generated in code.
2. **Loop** — `LoopManager` (states, timer, end by timeout / R / death, reset of all `IResettable`, echo limit, C clear with confirm), `RoomState`.
3. **Echoes** — `EchoFrame` struct, `Recorder` (preallocated ring buffer, records every FixedUpdate, no per-frame allocations), `Echo` (kinematic replay, freezes at the end, one-way head collider, no sideways collision with the player, dies on lethal hazards → placeholder dissolve + X marker), `EchoSpawner`.
4. **World** — `PressurePlate`, `Door` (AND/OR), `Exit` (real/fake flag), `Hazard` (visual type and `isLethal` kept separate), `MovingPlatform` (cycle restarts every loop), `CrackedWall` (stub until M3).
5. **Levels** — finalize the text format → `docs/LEVEL_FORMAT.md`; `LevelParser` (pure C#, testable), `LevelDefinition`, `LevelLoader` (builds a room at runtime into the `Game` scene); Editor menu `Tools/Echoes/Rebuild All Levels` + a level validator (spawn/exit present, links valid, every hazard has an explicit lethality).
6. **Scenes** — Boot and Game scenes generated by an editor script; `SceneFlow` with room order from data; `SaveData` (current room) in PlayerPrefs.
7. **Rooms 1-1…1-4** as `.txt` files, graybox.
8. **Minimal HUD** — loop timer, echoes used/total.
8a. **Presentable build pieces** — simple start screen ("press any key"), short "end of demo" screen after the last finished room (room order from data, so it moves as rooms are added), editor build script `Tools/Echoes/Build` that runs in batchmode.
9. **Tests (EditMode)** — parser (valid file + errors), loop limits, record/replay determinism, door AND/OR, hazard lethality independent of visuals. **PlayMode** — load each room, run one loop with no input, no exceptions.
10. **Presentable build** (rule above): start screen → rooms 1-1…1-4 → end of demo, macOS player build, no errors.
11. **Ece playtests M1** using that build (I'll send exact steps). Nothing in M2 starts until you say the core loop feels right.

## M2 — Lies and content (Dec 18–21)

1. **Narrator** — `NarratorLine` ScriptableObject (`text`, `isClaim`, `isTrue`), `NarratorScript` per room, `NarratorSystem` (queue, typewriter at 45 chars/s, reactive events: first death, first echo, echo died on a "safe" tile, echo survived a "deadly" tile, loop limit, room complete).
2. **Draft `docs/NARRATOR_SCRIPT.md`** for all 12 rooms + the ending → **Ece approves** before the final lines go in.
3. **Fake UI** — `FakeTimer` (displayed vs. real), fake exit (echo vanishes without completing), `FakeCompleteScreen`.
4. **Rooms 2-1…2-4.**
5. **Forged echo** — `ForgedEchoModifier` (scripted deviation from level data + 1-frame glitch every ~2 s; misaligned dither comes in M3) and **decay** (echoes older than 2 loops fade, then disappear).
6. **Fake crash** — `CrashDialog` as a level: the title bar and buttons are platforms, "CLOSE GAME" resets the room (never calls `Application.Quit`).
7. **Rooms 3-1…3-3.**
8. Tests: lie bookkeeping (claims/isTrue), fake timer, forged echo is deterministic, decay timing; PlayMode smoke test extended to all rooms.
9. **Audio decision (Q16)** by mid-M2 so M3 can include it.
10. **Presentable build:** start screen → rooms 1-1…3-3 (including the fake crash) → end of demo, no errors.

## M3 — Style, ending, polish (Dec 22–24)

1. Concept art in `docs/concept/` (Q12) — I match it closely.
2. Bayer dither shader (URP 2D) with levels for player / echo by age / walls / sparse dots; forged echo dither offset; animated background (indigo → teal → plum, 18 s) + palette lock option; text box overlays.
3. Ambient details: pipe band, dithered pillars, flickering lamp cone (~4 s pattern), drifting dust.
4. Block character sprites generated by code/editor script (idle, 2–4 walk frames, jump).
5. Fonts: Silkscreen + VT323 from Google Fonts, **license checked together with you before adding**, OFL files in the repo, credited in README.
6. Title screen, pause menu, settings (palette lock, volume if there's audio).
7. **Room 3-4 + both endings** (obey/disobey), credits, lie summary (Q17).
8. Audio, if approved.
9. Juice: screen shake on death, small particles.
10. Full playthrough test (me in batchmode + you in the editor), fix soft-locks.
11. **Presentable build / release candidate:** title screen → all rooms → both endings (the ending replaces the "end of demo" screen); macOS + Windows (I send the Windows Build Support steps, Q18); README run instructions.

## M4 — Presentation (Dec 25–26)

1. Final `docs/GDD.md` with the Fullerton formal/dramatic elements table, design decisions, known issues.
2. A 1-minute demo path + a dev-build-only debug key to jump to any room.
3. Definition-of-done check (Section 10), final builds, final README.

---

## Delegation (Section 12)

I (the lead) plan, review, integrate, run git and talk to Ece. Default owners:

| Work | Agent |
|---|---|
| Player, loop, echoes, world objects, parser/loader, EditMode tests (M1, M2 systems) | `gameplay-engineer` |
| Room `.txt` files + `docs/LEVELS.md` solutions (M1 rooms 1-x, M2 rooms 2-x/3-x, M3 room 3-4) | `level-designer` |
| `docs/NARRATOR_SCRIPT.md` draft (M2) | `narrative-writer` |
| Dither, background, ambient, sprites, UI screens (M3; fake UI in M2 together with gameplay-engineer, one after the other) | `visual-engineer` |
| Every Unity batchmode run, test reports, spec review before each milestone commit | `qa-tester` |

Parallel only when files don't overlap: e.g. `level-designer` ∥ `narrative-writer`; `gameplay-engineer` → then `qa-tester`.

## Needs from Ece

See "Ece's inputs on the critical path" at the top. Also: the teammate's name, commit email and GitHub username before they start (Q15).
