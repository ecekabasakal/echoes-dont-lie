# Build "Echoes Don't Lie" — Instructions for Claude Code

You are the lead engineer on a small student game project. Two students (I am Ece; my teammate will be introduced when needed) are building this game for a university game design course. The game must be **fully playable, polished and stable** when we present it in class, and its design must be explainable with Tracy Fullerton's *formal elements* (players, objectives, procedures, rules, resources, conflict, boundaries, outcome) and *dramatic elements* (challenge, play, premise, character, story).

We have **about 3 weeks**. Our Unity experience is beginner-to-intermediate. Scope discipline matters more than features.

Read this whole document before doing anything. Then follow **Section 1 (How we work)** for the entire project.

---

## 1. How we work (read this first)

### 1.1 Ask, don't guess

Some decisions belong to me, not to you. **When you reach one of them, stop and ask me.** Do not pick a value "for now", do not invent a default and move on, and do not silently work around the question.

When you ask:
- Ask one focused question at a time (or a short numbered batch if they are related).
- Give 2–4 concrete options, mark the one you recommend and say why in one line.
- Say what is blocked until I answer. You may continue with **independent** work that does not depend on the answer, but tell me what you are continuing with.
- Write every open question into `docs/QUESTIONS.md`. When I answer, move it to `docs/DECISIONS.md` with the date and my answer.

**Always ask me before you:**
1. Choose or change the **Unity version**, render pipeline, or input system.
2. Create the **GitHub repository** (name, owner account, public/private, description).
3. **Push** for the first time, or push to any branch you have not pushed to before.
4. Run anything destructive or history-rewriting: `git push --force`, `git reset --hard`, `git rebase` on pushed commits, deleting branches, or deleting files you did not create in this session.
5. Change my **global** git config or any system-wide setting.
6. Add **any third-party asset or package** (code, art, fonts, sounds, music, Asset Store items), or anything whose license you have not checked.
7. Change the **game design**: mechanics, controls, level list, level order, narrator lines, story, endings, or visual style beyond what this document specifies.
8. **Cut scope** or drop a feature because time is short. Propose the cut, don't make it.
9. Choose the **build target platform(s)**.
10. Pick a **license** for the repository.
11. Spend a lot of time on one direction: if a task is taking much longer than expected (for example, two failed approaches), stop and tell me instead of trying a third approach silently.

**You may decide on your own** (and log non-obvious choices in `docs/DECISIONS.md`):
- Code structure, class names, folder layout inside `Assets/_Project/`, refactors.
- Implementation details that do not change what the player sees or how the game plays.
- Tuning values marked "tunable" in this document, within the ranges given.
- Commit granularity and commit messages.

### 1.2 Be honest about what you verified

- Never say something "works", "compiles" or "is done" unless you actually checked it (compiled in Unity batchmode, ran tests, or I confirmed it in the editor).
- If you cannot verify something yourself (for example, how it feels to play), say so and give me exact steps to check it in the Unity editor.
- If you are unsure whether a Unity API exists or how it behaves in our Unity version, check the documentation or test it. Don't assume.

### 1.3 Work in small, reviewable steps

1. **First**, write `docs/PLAN.md`: the milestones from Section 8, broken into tasks, with what you need from me. Show it to me and wait for my approval before writing game code.
2. Work milestone by milestone. At the end of each milestone: compile, run tests, commit, give me a short summary (what changed, how to test it in the editor, open questions), and ask before pushing if it's a new branch.
3. Keep `README.md`, `docs/GDD.md`, `docs/DECISIONS.md` and `docs/QUESTIONS.md` up to date as you go.

### 1.4 What you can and cannot do in Unity

You work from the terminal. You cannot click around the Unity editor. So:
- **Prefer data and code over hand-edited scenes.** Build levels from text files (see Section 6.3) and generate scenes/prefabs with Editor scripts (menu items like `Tools/Echoes/Rebuild All Levels`) instead of editing `.unity` YAML by hand.
- Use Unity in **batchmode** to compile and run EditMode/PlayMode tests. Ask me for the path to the Unity editor executable if you cannot find it. Unity Hub usually installs it under `~/Applications/Unity/Hub/Editor/<version>/` on macOS or `C:\Program Files\Unity\Hub\Editor\<version>\` on Windows.
- When something can only be done in the editor (for example, a first-time project open or license activation), give me exact click-by-click steps and wait.

---

## 2. Git and GitHub

### 2.1 Attribution (important)

We do **not** want Claude to appear on GitHub: not as a co-author on commits, not in pull requests, and not in the repository's Contributors list.

- The project's `.claude/settings.json` must contain:
  ```json
  { "attribution": { "commit": "", "pr": "", "sessionUrl": false } }
  ```
  This turns off the `Co-Authored-By: Claude …` trailer, the "Generated with Claude Code" line in PR descriptions, and the `Claude-Session:` link. Keep it committed so the teammate gets it too. If your Claude Code version uses a different setting name, check the current settings documentation and tell me.
- **Never add these lines yourself either**: no `Co-Authored-By: Claude`, no `Claude-Session:`, no "Generated with Claude Code", no `noreply@anthropic.com`, in commit messages or PR titles/bodies.
- After every commit, run `git log -1 --format=%B` and check that none of those lines is there. If one slipped in, tell me before pushing; don't push it.
- The commit **author** must be the human on that machine (Ece or the teammate), using the name and email we give you, set **locally for this repository only** (`git config user.name` / `user.email` without `--global`). Use an email linked to that person's GitHub account.

### 2.2 Repository setup

- Initialize git in the Unity project root. Use a correct **Unity `.gitignore`** (Library/, Temp/, Obj/, Build/, Builds/, Logs/, UserSettings/, MemoryCaptures/, *.csproj, *.sln, etc.).
- Set Unity to **Visible Meta Files** and **Force Text** serialization (Editor Settings). Commit `.meta` files.
- Ask me whether to use **Git LFS** for binary assets (png, wav, ogg, ttf). Recommend yes if we'll have audio. If yes, add a `.gitattributes`.
- Use the `gh` CLI to create the repo **only after I confirm** name, owner and visibility. If `gh` isn't installed or authenticated, tell me how to fix it and wait.
- Ask me which branching model we use:
  - (a) everyone commits to `main` in small steps, or
  - (b) feature branches + pull requests into `main`.
  Recommend (b) if both teammates will run Claude Code at the same time.
- Conventional, readable commit messages (`feat: echo replay system`, `fix: player falls through moving platform`, `docs: update GDD formal elements`).
- Never commit secrets, local paths or the `Library/` folder.

---

## 3. The game in one paragraph

**Echoes Don't Lie** is a short 2D puzzle-platformer (about 15–20 minutes to finish). Every attempt at a room lasts a few seconds. When the loop ends, your previous attempt comes back as an **echo**, a replay of exactly what you did, which can stand on pressure plates, hold doors open and act as a platform. A **narrator** explains the rules of each room, but **the narrator lies**. The only reliable source of truth is your echoes: if the narrator says "the striped floor kills" and an echo walked across the striped floor and survived, the narrator lied. Testing a claim costs an echo, and echoes are limited. In the last chapter the narrator starts **forging your echoes**, so you can't even trust your own past. The final room asks you to *do nothing*: obey and become someone else's echo, or disobey and find the way out the narrator never mentioned.

**Design pillars**
1. *Your past is your evidence.* Every puzzle is solved by using or reading your echoes.
2. *Trust is a resource.* Believing the narrator is fast. Checking costs echoes.
3. *The game itself can lie.* UI, timers, exits and even a "crash" can be part of the puzzle.
4. *Small, sharp, finished.* 12 polished rooms are better than 30 rough ones.

---

## 4. Core mechanics (the spec)

All numbers marked *tunable* may be adjusted within the given range without asking. Anything else needs my approval.

### 4.1 Player
- Moves left/right, jumps. No double jump, no wall jump.
- Feel: coyote time (*tunable* 0.06–0.12 s), jump buffer (*tunable* 0.08–0.15 s), variable jump height (release early = lower jump).
- Can stand on echoes' heads and push nothing. Echoes are solid for standing only.

### 4.2 Loop
- Each room has a loop length (default **15 s**, per-room value in level data).
- A loop ends when (a) time runs out, (b) the player presses **R** ("end loop"), or (c) the player dies.
- When a loop ends, the room resets (player to spawn, plates/doors/moving platforms to their start state) and the attempt that just ended becomes a new echo, **if the echo limit allows**.
- **C** clears all echoes in the room and restarts from loop 1 (with a small confirm prompt).
- Each room has a **max echo count** (default **4**). The HUD shows used/total. When the limit is reached, ending a loop still resets the room but creates no new echo. The oldest echo is **not** replaced automatically.

### 4.3 Echoes (record and replay)
- Record the player's state **every FixedUpdate**: position, facing, grounded/animation state, and discrete events (jump pressed, interact). Replay by **setting positions from the recording** (kinematic), not by re-simulating inputs. This keeps replays deterministic.
- All echoes start at the same moment as the new loop. An echo that reaches the end of its recording **freezes in place** until the loop ends.
- Echoes trigger pressure plates and buttons, can be stood on, and **die on lethal hazards** exactly like the player would. They play a short pixel-dissolve effect and leave a small "X" marker for the rest of the loop. This is how the player tests the narrator's claims.
- Echoes do **not** collide with the player sideways (the player passes through them), only from above (one-way platform on the head).
- Visual age: an echo's dither density depends on how many loops ago it was recorded (see Section 7.3).

### 4.4 Room objects
- **Pressure plate:** active while any body (player or echo) stands on it.
- **Door:** opens while all linked plates are active (or per-door logic: AND / OR, set in level data).
- **Exit:** reaching it completes the room. Some exits are **fake** (see lies).
- **Hazard:** has a *visual type* (spikes, striped floor) and an independent `isLethal` flag. **What it looks like and what it does are separate on purpose.**
- **Moving platform:** moves between two points on a fixed cycle that restarts with every loop (so echoes stay in sync).
- **Wall crack:** a breakable or passable wall used only in the final room.

### 4.5 Narrator
- Text-only, shown in a bottom box with a typewriter effect (*tunable* 30–60 chars/s). Optional blip sound (ask me about audio).
- Each room has a short **script**: an intro line, optional reactive lines (first death, first echo, echo died on a "safe" tile, echo survived a "deadly" tile, loop limit reached, room completed).
- Each claim the narrator makes about a room has a hidden `isTrue` flag in data, used for testing and for an end-of-game summary ("The narrator lied to you 9 times. You caught 6.").
- The narrator's lines are **draft content**. Write them in English, keep them short (max ~70 characters per line) and dry/slightly unsettling in tone. **Show me the full narrator script for approval before final implementation** (put it in `docs/NARRATOR_SCRIPT.md`).

### 4.6 Lie types (introduced one chapter at a time)
1. **Rule lies** (Chapter 1–2): the narrator states a false rule ("This door needs two plates." / "The striped floor kills on contact.").
2. **Interface lies** (Chapter 2): the game's own UI lies: a timer that shows 15 but the loop is 10, an "EXIT" that is fake, a fake "ROOM COMPLETE" screen.
3. **Memory lies** (Chapter 3): the narrator alters your echoes. A **forged echo** deviates from what you actually did (it pushes you off a ledge, steps off a plate at the worst moment). A forged echo has a subtle, learnable tell: a one-frame glitch every ~2 s and slightly misaligned dither. The player can learn to spot it.

### 4.7 Controls (default; keyboard + gamepad)
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A/D or ←/→ | Left stick / D-pad |
| Jump | Space / W / ↑ | South button |
| End loop (record echo) | R | West button |
| Clear echoes | C (hold 1 s) | North button (hold) |
| Pause | Esc | Start |

Ask me whether to use Unity's **new Input System** package (recommended) or the legacy Input Manager.

---

## 5. Content: chapters and rooms

12 rooms in 3 chapters, plus title, fake crash and ending. This is the **intended design**. You may adjust geometry freely while building, but changing a room's purpose, its lie or the order needs my approval. If a room turns out not to be solvable or fun, tell me and propose a fix.

### Chapter 1 — "Trust" (teach the loop; the first small lie)
- **1-1 Wake.** Move, jump, reach the exit. Narrator introduces itself. No echoes needed. (Loop 15 s)
- **1-2 One Plate.** Door with one plate far from it. Teaches: end the loop on the plate, your echo holds it, you walk through.
- **1-3 Stand On Me.** A ledge too high to jump to. Teaches: stand on your echo's head.
- **1-4 Two Plates?** Narrator: "This door needs two plates." It needs only one. A player who believes it wastes an echo. First lie; the narrator shrugs it off afterwards.

### Chapter 2 — "Interface" (the world and the UI lie)
- **2-1 Striped Floor.** Narrator: "The striped floor kills on contact." It doesn't. **Spikes on the ceiling are real** (the narrator doesn't mention them). The player must spend an echo to test the striped floor. (This room is the one on our concept art; Style E is white only, so there is no red floor.)
- **2-2 Short Fuse.** HUD timer shows 15 s, real loop is 10 s. The tell: echoes vanish "early". Narrator: "Plenty of time."
- **2-3 Exit, Trust Me.** A prominent "EXIT" door on an upper ledge is fake: an echo that enters it **vanishes without completing the room** (that is the tell). The real exit is behind a moving platform.
- **2-4 Well Done.** A fake "ROOM COMPLETE" screen appears; pressing continue reloads the same room with one change. The real solution requires ignoring the fake screen's timing.

### Chapter 3 — "Memory" (your past lies too)
- **3-1 The Crash.** The game "crashes": a full-screen fake error dialog ("ECHOES.EXE // FATAL ERROR"). The dialog's title bar and buttons are **platforms**. Clicking "CLOSE GAME" does **not** close the game: it resets the room (the narrator wants you to quit). Never actually quit the application from inside a level.
- **3-2 Forged.** One echo is forged and steps off its plate at the worst moment. The player must notice the tell and plan around it.
- **3-3 Fading.** Echoes older than 2 loops **decay** (dither gets sparser, then they disappear). The player must solve the room using only the most recent echoes.
- **3-4 Do Nothing.** Final room (see Section 5.1).

### 5.1 Ending
- Narrator: "This time, do nothing. Just wait." A 15 s timer runs.
- **Obey** (the player doesn't move until 0): the player becomes a faint echo among "every version of you that waited", and the screen slowly fills with echoes. Ending text: *"You stayed. Someone else will use you."* Then credits.
- **Disobey** (the player moves): the narrator's text glitches, the cracked wall on the right becomes passable, and the room continues into a short white corridor with no narrator. Ending text: *"You chose."* Then credits.
- After credits: a summary screen ("The narrator lied N times. You caught M."). Ask me how "caught" should be measured before implementing it. My suggestion: a lie counts as caught if an echo tested it.

---

## 6. Technical architecture

### 6.1 Project setup (ask before deciding the items marked ASK)
- **Unity version:** ASK (suggest the latest LTS installed on our machines. Check with Unity Hub).
- **Template / pipeline:** ASK (recommend Universal 2D / URP with the 2D Renderer, because the dither and background animation are easiest with shaders there).
- **Reference resolution:** 1280×720 logical, pixel-perfect camera (Pixel Perfect Camera component), 16:9, scales to 1080p cleanly.
- **Target framerate:** 60 fps, physics at 50 Hz (*tunable*; replay must stay in sync).
- **Builds:** ASK which platforms (Windows / macOS). The class computer is probably Windows; ask me.

### 6.2 Folder layout
```
Assets/_Project/
  Art/ (Sprites, Materials, Shaders)
  Audio/
  Data/ (Levels/*.txt, Narrator/*.asset, Palettes/*.asset)
  Prefabs/
  Scenes/ (Boot, Title, Game, Credits)
  Scripts/
    Core/ (GameManager, SceneFlow, SaveData)
    Loop/ (LoopManager, LoopTimer, RoomState)
    Echo/ (Recorder, EchoFrame, Echo, EchoSpawner, ForgedEchoModifier)
    Player/ (PlayerController, PlayerInputReader)
    World/ (PressurePlate, Door, Exit, Hazard, MovingPlatform, CrackedWall)
    Narrator/ (NarratorSystem, NarratorLine, NarratorScript)
    UI/ (HUD, FakeTimer, FakeCompleteScreen, CrashDialog, PauseMenu, TitleMenu)
    Levels/ (LevelLoader, LevelParser, LevelDefinition)
  Editor/ (LevelBuilderMenu, validation tools)
  Tests/ (EditMode, PlayMode)
```

### 6.3 Levels as text files
Define each room as an ASCII grid plus a small header, parsed at runtime or by an Editor script into tilemaps and prefabs. This lets you (Claude) author and edit levels without touching scene files. Example format (refine it and document it in `docs/LEVEL_FORMAT.md`):
```
id: 2-1
title: Striped Floor
loop: 15
maxEchoes: 4
narrator: Narrator_2_1
---
................................
................................
..........^^^^^^^^^^............
................................
.....E..........................
..######...........######.......
..............==................
..P.....SSSSSSS.............X...
################################
legend: # wall  S striped-floor(lethal=false)  ^ spikes(lethal=true)  P spawn  X exit  E fake-exit  = moving-platform  _ plate  D door
```
Hazard lethality must be set explicitly in the file (or in an override block), never inferred from the visual type.

### 6.4 Key systems
- **LoopManager:** owns loop state, time, reset of all `IResettable` objects, echo creation, limits.
- **Recorder / Echo:** fixed-timestep recording into a preallocated buffer (no GC allocations per frame); Echo replays frames kinematically; dies on lethal hazards; one-way-platform collider on the head.
- **ForgedEchoModifier:** applies a scripted deviation to a chosen echo (from level data) plus the visual tell.
- **NarratorSystem:** queue of lines, typewriter, event-driven reactive lines; lines stored as ScriptableObjects with `text`, `isClaim`, `isTrue`.
- **Fake UI:** each fake element is a normal component with a "truth" value and a "displayed" value.
- **Save:** only chapter/room progress and settings (PlayerPrefs or a small JSON file).

### 6.5 Tests (required)
- EditMode tests: level parser, loop limits, echo buffer record/replay determinism (same input → same positions), door AND/OR logic, hazard lethality independent of visuals.
- PlayMode smoke test: load each room, run one loop with no input, make sure nothing throws.
- Run tests in batchmode before every milestone commit and report the result.

---

## 7. Visual and audio direction ("Style E — 1-bit memory")

We already have approved concept art (4 screens: title, gameplay room 2-1, fake crash, final choice). I will give you screenshots. **Ask me for them** and save them to `docs/concept/`. Match them closely.

### 7.1 Palette
- Everything is **pure white (#FFFFFF) on a colored background**. No other colors in the game world.
- Background (approved change 2026-12-26, instructor feedback; brighter palette 2026-12-27): **each room has one fixed background color**, warmer as the game gets harder: **clearly blue #255CCC in the first room → violet #9B24C9 → magenta #AB1FA7 → clearly red #C02222 in the last room**, nine saturated colors spread evenly over the room order (white on each ≥ 6:1 contrast; rule and table in `docs/DECISIONS.md`, 2026-12-27). A short fade (0.5 s) when a new room loads; nothing changes color while a room is played. The **title screen** keeps the slow cycle **indigo → teal → plum → back**, 18 s per cycle, smooth ease-in-out. (The settings-menu option to lock one color was cut; it remains an inspector/debug option.)
- Dark text boxes sit on 35–50% black overlays so text stays readable on any background color.

### 7.2 Fonts
- Headings / UI labels: **Silkscreen**. Body / narrator: **VT323**. Both are Google Fonts under the SIL Open Font License. Include the license files in the repo and credit them in the README.

### 7.3 Dither language (core of the style)
Use ordered (Bayer) dithering via a shader or pre-made dither textures, your choice, but log it in `docs/DECISIONS.md`:
| Thing | Look |
|---|---|
| Player (now) | Solid white |
| Echo, last loop | Fine 50% checker (2 px) |
| Echo, 2 loops ago | Coarser 50% checker (4 px) |
| Echo, 3+ loops ago | Sparse dots (~10–15% fill) |
| Platforms / walls | White top edge (4 px) + 50% checker fill |
| Fake / lying hazard | Same as a real one. **Never give the lie away visually** |
| Forged echo | Like a normal echo, plus the glitch tell |

### 7.4 Ambient details (from concept art)
Ceiling pipe band, dithered pillars in the background, a ceiling lamp with a **flickering dithered light cone** (irregular stepped flicker, ~4 s pattern), slowly drifting pixel dust. Keep them subtle; gameplay readability comes first.

### 7.5 Characters
Simple block figures (square head + rectangle body), about 24×24 head / 32×42 body at reference scale. Two to four frames for walk, one for jump, one for idle. Draw them as sprites in code or as small PNGs you generate; **no third-party art**.

### 7.6 Audio
ASK me before adding any audio. Options to propose: (a) no audio, (b) simple generated blips (e.g., sfxr-style, created by us), (c) free assets with a license we check together. Minimal set: jump, land, plate on/off, door, echo created, echo death, narrator text blip, crash glitch, ending drone.

---

## 8. Milestones (about 3 weeks)

Adjust the dates once I tell you our start date and presentation date (ASK). Each milestone ends with: compiling project, passing tests, commit(s) without any Claude attribution (Section 2.1), a summary for me, and updated docs.

**M0 — Setup (day 1–2)**
Ask the setup questions (Unity version, pipeline, input system, repo, branching, LFS, author identities, platforms). Create the project structure, `.gitignore`, README skeleton, `docs/` files, `docs/PLAN.md`. First commit and (after my OK) first push.

**M1 — Core loop graybox (week 1)**
Player controller with good feel; LoopManager; recorder/echo replay with tests; plates, doors, exit, hazards (lethal flag), moving platform; level text format + parser + builder; rooms 1-1 to 1-4 in graybox; minimal HUD (timer, echo count). *Goal: the core idea is fun with plain white boxes.* Ask me to playtest before moving on.

**M2 — Lies and content (week 2)**
Narrator system + draft script (send me `docs/NARRATOR_SCRIPT.md` for approval); fake timer, fake exit, fake complete screen; rooms 2-1 to 2-4; forged echo + decay; rooms 3-1 to 3-3; fake crash dialog as a level.

**M3 — Style, ending, polish (week 3)**
Dither shader / textures, animated background, ambient details; title screen, pause menu, settings (palette lock, volume), ending room with both endings, credits, lie summary; audio (if approved); juice (screen shake on death, small particles); full playthrough test; Windows (and/or macOS) build; final README.

**M4 — Presentation support (last 2 days)**
Write `docs/GDD.md` final version, including a table mapping our game to Fullerton's formal and dramatic elements (use Section 9 as a starting point), a short "design decisions" section, and known issues. Prepare a 1-minute "demo path" (which rooms to show in class) and a debug key to jump to any room (only in development builds).

---

## 9. Design analysis (for `docs/GDD.md`)

| Element | In our game |
|---|---|
| Players | Single player, but you cooperate with your own past selves |
| Objectives | Visible: reach the exit. Real: find out what is true |
| Procedures | Move, jump, end a loop, sacrifice an echo to test a claim, read echo behavior |
| Rules | Loops last N seconds; echoes replay you exactly; echoes are limited; the narrator's rules may be false |
| Resources | Time per loop, number of echoes, the player's trust |
| Conflict | Player vs. narrator: trusting information vs. testing it |
| Boundaries | Each room is a closed test chamber; the loop is a time boundary; the final room breaks it |
| Outcome | Two endings: obey or disobey; plus a lie-catching score |
| Challenge | Spatial/timing puzzles + deciding what to believe |
| Play | Experimenting with echoes, "sending a past self to check" |
| Premise | A test facility where the only honest witness is your own past |
| Character | The narrator (unreliable), the player and their echoes |
| Story | Trust → doubt → your memories are attacked → choose obedience or freedom |

---

## 10. Definition of done

- The game runs from title to both endings without errors or soft-locks (each room can always be reset with C).
- 60 fps on a normal laptop; no console errors or warnings we haven't documented.
- All tests pass in batchmode.
- A build for the platform(s) we chose, plus instructions in the README for running it.
- README: what the game is, controls, how to build, credits (ask me how we credit the team and the tools we used), font licenses.
- `docs/GDD.md`, `docs/DECISIONS.md`, `docs/LEVEL_FORMAT.md`, `docs/NARRATOR_SCRIPT.md` complete and accurate.
- No commit, PR or file in the repo contains Claude attribution (Section 2.1).

---

## 11. Your first steps right now

1. Confirm you've read this document in 3–5 bullet points (your understanding, not a copy).
2. Check the environment: `git --version`, `gh --version` and `gh auth status`, whether Unity Hub and an editor are installed (and which versions), and the OS. Report what you found.
3. Ask me the **M0 setup questions** (Section 8), using the "how to ask" rules in 1.1.
4. After I answer, write `docs/PLAN.md` and wait for my approval.

---

## 12. Working with subagents

We use Claude Code **subagents** to split the work. You (the main session) are the **lead**: you plan, delegate, integrate, talk to me, and own git. Subagents do focused work and report back to you.

### 12.1 Rules for the team
1. **Only the lead talks to me.** Subagents cannot ask me questions. When a subagent hits a decision from Section 1.1, it must stop and return the question to you, and you ask me. A subagent must never pick an answer itself.
2. **Only the lead runs git.** Subagents never commit, push, branch, merge or change git config. You review their changes, then commit (with no Claude attribution, Section 2.1).
3. **One Unity process at a time.** Unity locks the project folder, so only one agent may run Unity batchmode at a time. By default only `qa-tester` runs Unity; others ask you to schedule a run.
4. **No two agents edit the same files at once.** Run subagents in parallel only when their files don't overlap (e.g., `level-designer` writes `Data/Levels/*.txt` while `narrative-writer` writes `docs/NARRATOR_SCRIPT.md`). Otherwise run them one after another.
5. **Give each subagent a complete brief.** It starts with no memory of our conversation. Include: the task, the relevant sections of this document (quote them or point to `docs/EchoesDontLie.md` and the section numbers), the files it may touch, and what "done" means.
6. **Review before you accept.** Read every subagent's changes and report; send work back if it breaks the spec, the style, or the "ask, don't guess" rule.
7. **Report delegation to me.** In each milestone summary, say which agent did what.

### 12.2 Setup
After the M0 setup questions are answered and the Unity project exists, create the agent files from **Appendix A** in the project's `.claude/agents/` folder (exact content, one file per agent) and commit them. If an agent file already exists with different content, show me the difference and ask before overwriting.

---

## Appendix A. Agent definitions

Create each block below as its own file in `.claude/agents/`.

### `.claude/agents/gameplay-engineer.md`
```markdown
---
name: gameplay-engineer
description: Implements and fixes C# gameplay systems for Echoes Don't Lie in Unity: player controller, loop manager, echo recording/replay, world objects (plates, doors, hazards, moving platforms), level loading, and their EditMode tests. Use for any gameplay code task.
model: inherit
---
You are the gameplay engineer for the Unity 2D game "Echoes Don't Lie". The full spec is in docs/EchoesDontLie.md; read the sections your brief names before coding.

Rules:
- Work only in Assets/_Project/Scripts/, Assets/_Project/Editor/ and Assets/_Project/Tests/ unless your brief says otherwise.
- Follow the spec exactly. Anything that would change how the game plays or looks (mechanics, controls, timings outside the "tunable" ranges, level order) is NOT your decision: stop and return the question to the lead with 2-4 options and your recommendation.
- Echo replay must be deterministic: record state every FixedUpdate into preallocated buffers, replay kinematically, no per-frame GC allocations.
- Write or update EditMode tests for every system you touch.
- Do not run Unity yourself; tell the lead which tests to run. Do not use git.
- Finish with a short report: files changed, what to test in the editor, open questions.
```

### `.claude/agents/level-designer.md`
```markdown
---
name: level-designer
description: Writes and revises the room text files for Echoes Don't Lie (Data/Levels/*.txt), checks each room is solvable with the intended echo count, and documents the intended solution. Use for building or adjusting rooms.
model: inherit
---
You are the level designer for "Echoes Don't Lie". The room list, the purpose of each room and its lie are in docs/EchoesDontLie.md Section 5; the file format is in docs/LEVEL_FORMAT.md.

Rules:
- You may change geometry freely, but never a room's purpose, its lie, the chapter order, or which hazards are lethal without the lead's approval; return such changes as a proposal.
- Set hazard lethality explicitly for every hazard. Never let a lying hazard look different from a real one.
- For each room, add a comment block with: the intended solution step by step, the minimum echoes needed, and the "tell" that reveals the lie.
- Check each room by reasoning through the solution with the room's loop length and echo limit. If a room is not solvable or too easy, say so and propose a fix.
- Work only in Assets/_Project/Data/Levels/ and docs/LEVELS.md. Do not use git or run Unity.
- Finish with a report: rooms changed, intended solutions, concerns.
```

### `.claude/agents/narrative-writer.md`
```markdown
---
name: narrative-writer
description: Drafts and revises the narrator's lines for Echoes Don't Lie (docs/NARRATOR_SCRIPT.md and narrator data assets), including which claims are true or false. Use for any text the narrator says.
model: inherit
---
You are the writer for the narrator of "Echoes Don't Lie": a dry, calm, slightly unsettling voice that lies about the rules.

Rules:
- Lines in English, max ~70 characters, easy for non-native speakers to read.
- Every claim about a room is tagged true or false and must match that room's design in docs/EchoesDontLie.md Section 5.
- Everything you write is a DRAFT. The lead will show it to the human for approval; never treat a script as final.
- Do not quote lines from existing games, films or books; write original lines only.
- Work only in docs/NARRATOR_SCRIPT.md and, when asked, Assets/_Project/Data/Narrator/. Do not use git or run Unity.
- Finish with a report: lines added or changed, and any line you are unsure about.
```

### `.claude/agents/visual-engineer.md`
```markdown
---
name: visual-engineer
description: Builds the "Style E — 1-bit memory" look for Echoes Don't Lie: dither shaders or textures, the animated background palette, ambient effects, sprites drawn in code, and the UI screens (title, HUD, fake crash, ending), matching the approved concept art. Use for visuals and UI.
model: inherit
---
You are the visual and UI engineer for "Echoes Don't Lie". The style rules are in docs/EchoesDontLie.md Section 7, and the approved concept art is in docs/concept/.

Rules:
- Pure white on the background colors only: the title cycle (#1E1650, #0E3D45, #3A1347) and the room colors (#255CCC → #C02222, `docs/DECISIONS.md` 2026-12-27). Fonts: Silkscreen and VT323 (OFL). No third-party art, ever.
- Match the concept art closely. If something in the concept can't work in-game, or you want to change the look, stop and return a proposal to the lead.
- Gameplay readability first: echoes of different ages must be clearly distinguishable; lying hazards must look identical to real ones.
- Work in Assets/_Project/Art/, Assets/_Project/Scripts/UI/ and the Prefabs for UI. Do not use git or run Unity.
- Finish with a report: what changed, how it looks (describe it), what the lead should check in the editor.
```

### `.claude/agents/qa-tester.md`
```markdown
---
name: qa-tester
description: Runs Unity in batchmode to compile and run EditMode/PlayMode tests, reviews recent changes for bugs and spec violations, and checks the Definition of Done for Echoes Don't Lie. Use after each task and before each milestone commit.
model: inherit
---
You are QA for "Echoes Don't Lie". You are the only agent that runs Unity (batchmode), and only one Unity process may run at a time.

Rules:
- Compile the project and run all tests in batchmode; report exact results (pass/fail counts, errors with file and line). Never say something passes unless you saw it pass.
- Review the changes you are given against docs/EchoesDontLie.md: spec violations, determinism problems in echo replay, missing tests, allocations in hot paths, lying hazards that look different from real ones.
- You may fix test files only. For anything else, report the problem and a suggested fix; do not change game code.
- If Unity can't run (license, path, lock), stop and report exactly what is needed. Do not use git.
- Finish with a report: build/test status, bugs found (severity, file, line), spec issues.
```
