# Decisions

Format: date, decision, who decided, short reason. Newest at the bottom.

## 2026-12-11 — M0 setup (answers from Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| Q1 | Unity version | **6000.6.9f1 (Unity 6.6)**. Both teammates must use exactly this version. | Ece |
| Q2 | Render pipeline | **URP with the 2D Renderer** (Universal 2D). | Ece |
| Q3 | Input | **New Input System** package. | Ece |
| Q4 | Build platforms | **Windows + macOS**. Ece adds "Windows Build Support (Mono)" in Unity Hub; Claude gives the steps when they're needed. | Ece |
| Q5 | GitHub repo | `ecekabasakal/echoes-dont-lie`, **public**, description: "A 2D puzzle-platformer where the narrator lies and only your echoes tell the truth." | Ece |
| Q6 | Branching | **Feature branches + PRs into `main`.** | Ece |
| Q7 | Git LFS | **Yes.** `brew install git-lfs` + `git lfs install` approved; both ran on 2026-12-11 (git-lfs 3.8.1). | Ece |
| Q8 | Commit author (Ece's Mac) | `Ece Kabasakal <ecekabasakal@hotmail.com>`, set **locally for this repo only**. The email is linked to GitHub. | Ece |
| Q9 | License | **None (all rights reserved).** Font OFL license files are still included. | Ece |
| Q10 | Dates | Start **2026-12-11**. Presentation date not fixed; plan for **2027-01-01** (3 weeks). Ece will confirm. | Ece |
| Q11 | Project location | `~/Projects/echoes-dont-lie` (outside iCloud). `EchoesDontLie.md` moved to `docs/`. | Ece |
| Q12 | Concept art | Ece will send it later (needed by M3). Still open. | Ece |

## 2026-12-11 — Claude's own choices

- **Squash merges:** merge PRs with `gh pr merge --squash`; squash title = PR title, squash body = commit messages. Merge commits and rebase merges are disabled in the repo settings, so `main` only gets squashed commits.
- **Unity project created in batchmode** (2026-12-14), not from a Hub template. Configuration is code: `Assets/_Project/Editor/ProjectSetup.cs` (menu `Tools/Echoes/Setup Project`), so it can be re-run and reviewed.
- **Packages** (official Unity, bundled with 6000.6.9f1): URP 17.6.0, Input System 1.20.1, Test Framework 1.8.0, 2D Sprite 1.0.0, 2D Tilemap 1.0.0, uGUI 2.6.0 (HUD/menus). No third-party packages.
- **Active input handling = Input System only** (`activeInputHandler: 1`).
- **2D Renderer without post-process data:** URP's `postProcessData` is internal in 17.6. We don't need post-processing (the 1-bit look is shader-based; screen shake is a camera offset).
- **URP global settings** (`Assets/UniversalRenderPipelineGlobalSettings.asset`, `Assets/DefaultVolumeProfile.asset`) stay where URP auto-created them.
- **Assemblies:** `Echoes.Runtime` (Scripts), `Echoes.Editor`, `Echoes.Tests.EditMode`, `Echoes.Tests.PlayMode`.
- **Test runner script:** `tools/unity-test.sh EditMode|PlayMode` prints pass/fail counts from the NUnit XML.
- **Empty folders** from Section 6.2 hold a `.gitkeep` so the layout survives a clone.
- **Agent files** in `.claude/agents/` were copied verbatim from Appendix A with a script, so the text matches exactly.
- **GitHub repo created** 2026-12-14: `ecekabasakal/echoes-dont-lie`, public. Settings: squash merge only (merge commits and rebase merges off), squash title = PR title, squash body = commit messages. Auto-delete of merged branches was off at first (deleting branches needs Ece's OK).

## 2026-12-14 — Answers from Ece

| # | Topic | Decision | By |
|---|---|---|---|
| Q14 | First push | Approved. `main` pushed to `ecekabasakal/echoes-dont-lie` (commits db008e1, b5838bd). | Ece |
| — | uGUI package | Keep it. | Ece |
| — | Auto-delete merged branches | **On.** GitHub deletes a PR's head branch after merge. | Ece |
| Q10b | Presentation date | **2027-01-01 is tentative**: a working target only, not confirmed. Ece gives the real date when the instructor announces it; it may be earlier. | Ece |
| — | Presentable build rule | M1, M2 and M3 each end with a presentable build: every room finished so far, from the title screen (before M3: a simple start screen) to a short "end of demo" screen, with no errors. If the date moves earlier, Claude proposes what to cut so the latest presentable build can be presented, and asks Ece before cutting anything. | Ece |
| Q13 | Plan | **Approved** in its compressed form: finish as early as possible (M1 Dec 15–17, M2 Dec 18–21, M3 Dec 22–24, M4 Dec 25–26, all tentative). No scope cuts; quality bar unchanged; presentable-build rule kept. | Ece |
| Q-A | Early docs | Narrator script draft and GDD draft may start during M1, before the playtest gate (docs only). | Ece |
| Q-B | Early style work | visual-engineer may start M3 style work during M2, on separate files. | Ece |
| Q16 | Audio | **(b) simple sound effects we generate ourselves** (no third-party audio). | Ece |
| Q17 | Caught lie | **(A)** A lie counts as caught when any echo touches the thing the claim is about (e.g. a "deadly" tile, a "fake" exit). | Ece |
| — | First push of `chore/m0-wrapup` | Approved; push and open its PR. | Ece |

| — | Attribution (replaces the earlier co-author rule) | Claude must not appear on GitHub: no attribution in commits, PR titles/bodies or files; `.claude/settings.json` sets `attribution` (commit "", pr "", sessionUrl false). History rewritten and the GitHub repo recreated (approved 2026-12-14). README credits decided later. | Ece |

## 2026-12-14 — 7-day plan (answers from Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| Q15 | Teammate | **None.** Ece works alone; no collaborator. | Ece |
| Q19 | Christmas | No longer relevant. | Ece |
| Q10b | Deadline | **Hand-in in one week, planned for 2026-12-21** (exact date to be confirmed). No live presentation: the instructor plays alone on their own computer (OS unknown). | Ece |
| Q4 (new) | Builds | **Main target WebGL**, published on GitHub Pages from the public repo (only after Ece's OK). Backup: macOS build. **No Windows build.** Every build from #1 on is WebGL. | Ece |
| Q12 | Concept art | 4 HTML files in `docs/concept/` (title, gameplay 2-1, crash, final) are the exact visual reference (colors, positions, fonts, texts). Not part of the build. Labels like "SPIKES: TRUE", "MEMORY CORRUPTED", "3 LOOPS AGO" are annotations, not in-game text. | Ece |
| — | Room 2-1 | The narrator lies about the **striped floor** ("The striped floor kills on contact."), as in the concept. Style E is white only, so there is no red floor. Spec Section 5 updated. | Ece |
| — | Scope cuts | 9 rooms (drop 2-2, 2-4, 3-3); no settings menu; title NEW TEST / CONTINUE [NO MEMORY FOUND] / QUIT; pause Resume / Restart room / Quit; lie summary = count only; 4 sounds; style = color-cycling background + flickering lamp (pipes, pillars, dust only if time left); no demo path; debug room-jump key in development builds only. | Ece |
| — | Teaching | First rooms teach the controls on screen (Move, Jump, R, hold C); nobody may get stuck without knowing about R and C. "How to play" in README and on the Pages page. | Ece |
| — | Hold C | **(a)** Holding C for 1 s is the confirmation; a fill bar shows the hold. | Ece |
| — | Dead echo | **(a)** Stops counting as a body immediately (plates, standing). | Ece |
| — | Very short loop | **(b)** Minimum loop length 0.5 s; below it no echo is created and none is used up. | Ece |
| — | Room 1-4 | Keep the gentle first lie. | Ece |
| Q17 | Caught lies | A lie is caught when an echo touches its subject; proposals accepted for the others: forged echo (3-2) caught when another echo stands on the plate the forged echo leaves. 3-4 is not counted. | Ece |
| — | 3-1 CLOSE GAME | Pressed by touching it in the room (no mouse). | Ece |
| — | 2-3 fake exit | Player and echoes vanish on entering; for the player the loop ends without completing the room. | Ece |
| — | World objects | Platforms constant speed (keep); hazard hitbox = tile shrunk 0.1 (keep); **door stays open while a body is inside**; moving platforms solid on all sides (keep); **an echo whose recorded path enters a door that is closed now glitches and vanishes there** (same effect and X as dying on a hazard), with a test. | Ece |
| Q16 | Sound | Simple generated sounds: jump, echo created, death, narrator blip. | Ece |

## 2026-12-14 — Claude's own choices

- **Agent worktrees** are created by the lead from the current integration branch (`git worktree add`), not with automatic isolation, which bases them on `main`.
- **Echo age** = loops since it was recorded (Section 7.3). Placeholder echoes in graybox: white 50% checker.
- **Level format choices** for later rooms: new legend kinds for the crash dialog's solid parts and the CLOSE GAME button.
- **Placeholder looks** (until the style pass): open door = sparse dots; pressed plate = half height; plate pressed by any overlap with the bottom quarter of its tile; spikes = one triangle per tile (flipped on ceilings); striped floor = diagonal stripes; real and fake exits share one doorway frame.


## 2026-12-15 — Answers from Ece (re-confirmed, new session)

| # | Topic | Decision | By |
|---|---|---|---|
| Q10c | Deadline | Re-stated as "[2026-12-21 / exact date]", which is still a template, so the **exact date stays open**. Planning for **2026-12-21**. No live presentation: the instructor plays alone on their own computer (OS unknown). | Ece |
| Q4 | Builds | Confirmed: main target WebGL on GitHub Pages (publish only after Ece's OK); backup macOS; no Windows; build #1 is WebGL. | Ece |
| Q21 | Red floor | **Style E has no red.** 2-1's lie is about the striped floor. The other red-floor mentions in the spec (Sections 3, 4.4, 4.6, 6.3 example) now say striped floor. | Ece |
| — | Concept labels | Confirmed: "SPIKES: TRUE" and similar are annotations, not in-game text. | Ece |
| — | Title screen | Confirmed: no OPTIONS (NEW TEST / CONTINUE [NO MEMORY FOUND] / QUIT). | Ece |
| Q22 (part) | Teaching | The first rooms must teach on screen: **Move, Jump, R = end loop, hold C = clear echoes**. The README gets a short "How to play". (The exact hint wording is still open.) | Ece |

## 2026-12-15 — Claude's own choices

- **`red-floor` hazard visual** stays in the parser (harmless, covered by tests), but no room uses it and no room may (Style E).
- **Control teaching in build #1** (no change needed): room hints 1-1 Move/Jump, 1-2 plate + R, 1-3 echo's head; plus the always-visible HUD line "R END LOOP · HOLD C CLEAR ECHOES · ESC PAUSE". Wording is placeholder (Q22).
- **Dither technique (spec 7.3):** the world (walls, hazards, echoes) uses the screen-anchored ordered-dither shader (`Art/Shaders/Resources/EchoesDither.shader`); the HUD and title screen use small baked pattern images. Fonts are set in one place (`UIFactory.HeadingFont` / `BodyFont`) for the swap after the license check.
- **Left out of the concept on purpose:** the title's "v0.1" and narrator line (no approved text yet); pipes and dust (scope decision); "<< MOVING >>" (annotation).

## 2026-12-16 — Answers from Ece (release day)

| # | Topic | Decision | By |
|---|---|---|---|
| Q10c | Hand-in date | **2026-12-17 (tomorrow).** Feature freeze: only fixes and release work until a stable build is published. | Ece |
| — | Safari | The release WebGL build must run stably in **Safari and Chrome on a Mac** (Ece saw Safari reload the page while playing the m2 dev build). | Ece |
| — | Sound | Every sound must audibly play in the WebGL build (Ece heard no echo sound). | Ece |
| Q25 add. | 1-4 | The "It opened" line plays only when a door really opens; caught only when the door is open while only one plate is held (recommendation a). | Ece |
| Q26 | QUIT | Hidden in WebGL (a). | Ece |
| — | Fonts | **Approved:** Silkscreen from github.com/googlefonts/silkscreen (SIL OFL 1.1, not the old Kottke-licensed version) and VT323 (OFL); both OFL.txt files included. | Ece |
| Q30 | Untested lies | A lie that was never tested gives no credit (a). | Ece |
| Q22–Q29, Q25 | Rest | **Claude's recommendations accepted** (see QUESTIONS for each). Narrator script v2 accepted. The writer's extra lies stay only if already implemented and tested; otherwise dropped (may come back later as an extra, only if each is testable by an echo and the solution tests still pass). | Ece |
| Q20 | Push | **Approved for all branches and PRs.** Merge everything into `main`. | Ece |
| — | Pages | Publish the release WebGL build to GitHub Pages as soon as it runs stably in Safari and Chrome; give Ece the link. | Ece |
| — | Backup | Zipped macOS build; README with "How to play" and the Pages link. | Ece |
| — | Characters | Player and echoes become a small human 1-bit pixel figure (head, body, two arms, two legs, about the concept's size; 2–4 frame walk, idle, jump); echoes use the same figure with the age dither. Visual only: hitboxes and gameplay unchanged. Right after the Safari fix; show Ece a screenshot before building. | Ece |
| — | Extras after publishing | In order, one commit each, tested in both browsers and republished each time: (a) pipes, pillars, dust; (b) screen shake and small particles; (c) the writer's extra lies if testable. Drop any extra that breaks stability; the published game is always the last stable version. | Ece |

## 2026-12-16 — Figure and fonts (Claude's choices within Ece's request)

- Figure: 16×20 figure pixels drawn at 2× = exactly the 32×40 px collider (feet at the bottom, head at the top). Idle, 4 walk frames picked by position (one per 0.5 tile), one jump/fall frame, mirrored for facing. Echoes replay the recorded pose.
- Echo ages: three looks as in spec 7.3; every echo 3+ loops old uses the 6 px dots (the 9 px dots were near-invisible on the thin figure). The ending crowd keeps its own mix.
- Fonts: Silkscreen (headings, multiples of 8 px) and VT323 (body, 25 px; 30–34 px where the concept is larger). Credits screen adds "Fonts: Silkscreen, VT323 (SIL OFL 1.1)".

## 2026-12-17 — Change of plan (Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| Q10c | Dates | **2026-12-17 is a progress demo** for the instructor, not the final hand-in. The final hand-in date is unknown again (tentative). Supersedes the 2026-12-16 "hand-in tomorrow". | Ece |
| — | Figure, fonts | Approved: merge if all tests pass and the figure matches the concept's 1-bit style. Preview for Ece: `docs/preview/figure.png`. | Ece |
| — | Pages | Approved: publish the release build once it is clean in Chrome and Safari; link at the top of `docs/OVERNIGHT.md` and in the README. | Ece |
| — | Demo | `docs/DEMO.md`: how to open the game, a 3–5 minute path (striped-floor lie, fake exit, fake crash, final choice), room jumps (local dev build if the published one can't), done / next list. | Ece |

## 2026-12-26 — Instructor feedback (approved by Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| — | Background colour | **One fixed background colour per room**, warmer as the game gets harder (replaces the 18 s cycle during play). Anchors indigo `#1E1650` → teal `#0E3D45` → plum `#3A1347` → crimson `#4A1020`, placed evenly over the room order (room *i* of *N*: t = i/(N−1); anchors at t = 0, 1/3, 2/3, 1), linear interpolation per segment in sRGB (gamma) space. Computed from the room's position in `Data/RoomOrder.txt` (`Style.RoomPalette.ColorFor`), so it follows the order file. A **0.5 s linear fade** (unscaled time) from the previous colour when a new room loads; restarting the room, loop resets and clearing echoes change nothing. The **title screen keeps its 18 s cycle**; the end-of-demo, credits and summary screens keep the last room's colour (crimson). A `PaletteLock` other than Shifting (inspector/debug only) still overrides. | Ece (instructor feedback) |
| — | Sound effects | **A short sound for every event** (instructor: e.g. a sad "wah-wah" on death/fail, a "whoops" on a fall): jump, land, fall, death, loop end + echo created, echo death, echo glitch at a closed door, plate on/off, door open/close, room complete, narrator line, lie caught, fake crash, fake exit, both endings, menu move/confirm. Retro 1-bit, short, clear, mixed so nothing drowns anything else. **All synthesized in code by us** (`Assets/_Project/Scripts/Audio/`); no third-party sound files or packages; every sound and its source/license listed in `docs/CREDITS.md`. Replaces "4 sounds" (Q16 / scope cuts). | Ece (instructor feedback) |

**Replaced on 2026-12-27** (see "2026-12-27 — Brighter room colours (Ece)" below): the anchors and the table below are kept for the record only; the 0.5 s fade, the order-file rule and the title cycle still apply.

Room → colour (replaced; hex = the camera colour ×255, rounded like Unity's `Color` → `Color32`):

| Index | Room | Title | t | Colour |
|---|---|---|---|---|
| 0 | 1-1 | Wake | 0/8 = 0.000 | `#1E1650` (= indigo) |
| 1 | 1-2 | One Plate | 1/8 = 0.125 | `#18254C` |
| 2 | 1-3 | Stand On Me | 2/8 = 0.250 | `#123348` |
| 3 | 1-4 | Two Plates? | 3/8 = 0.375 | `#143845` |
| 4 | 2-1 | Striped Floor | 4/8 = 0.500 | `#242846` |
| 5 | 2-3 | Exit, Trust Me | 5/8 = 0.625 | `#341847` |
| 6 | 3-1 | The Crash | 6/8 = 0.750 | `#3E123D` |
| 7 | 3-2 | Forged | 7/8 = 0.875 | `#44112F` |
| 8 | 3-4 | Do Nothing | 8/8 = 1.000 | `#4A1020` (= crimson) |

Teal (t = 1/3) falls between 1-3 and 1-4, plum (t = 2/3) between 2-3 and 3-1; 2-3's red channel is exactly 52.5, which Unity rounds to even (0x34).

### Sound effects — Claude's implementation choices (2026-12-26)

- **Fall ("whoops")**: plays when the player leaves the ground **without jumping** (walks off a ledge, a door or trapdoor opens under them) and is at least **1 tile** below the height where they left the ground. Once per fall. A jump during coyote time counts as a jump, so no whoops. (`Audio.FallSoundRule.WhoopsDrop`)
- **Land**: plays when the player is back on the ground after an airborne stretch that **started with a jump**, or after **falling at least 1 tile** from that stretch's highest point. Small step-downs and the one-step gaps when walking over echo heads are silent. After a loop reset, a death or a room load, nothing plays until the player has stood on the ground once (the spawn drop is silent). (`FallSoundRule.LandMinFall`) Echo landings make no sound.
- **Loop end**: timer or R = a short "rewind" warble; when the attempt becomes an echo the rewind and the existing echo chime are **one clip** (`LoopEndEcho`, chime 0.13 s after the rewind), so they never clash; when no echo is made (limit reached, loop shorter than 0.5 s) only the rewind plays. A loop ended by a **death** (hazard or CLOSE GAME) plays the wah-wah and then only the chime; a loop ended by the player entering the **fake exit** plays the vanish and then only the chime.
- **Death**: the player's death is the wah-wah (three falling semitones, about 0.67 s); an **echo's** death keeps the old noise crunch, quieter; an echo removed by a **closed door** plays a short glitch instead; an echo entering the **fake exit** plays the vanish at echo volume (no death sound on top).
- **Narrator**: a soft two-note cue when each line starts; the typewriter blips wait 0.1 s after it, so the cue and the first blip never sound together. Blips: one per word (changed 2026-12-27, see below).
- **Fake crash**: plays when room 3-1 loads (the dialog appears; also on RESTART ROOM there). **Endings**: the obey sound (slow falling notes over a low fading drone, about 3.3 s; this is the spec 7.6 "ending drone") plays when the countdown reaches 0; the disobey sound (a quick rising run into a long climbing note, about 1.6 s) plays the moment the player moves and the wall opens. **Room complete** plays once when the player reaches the real exit. **Menus**: a tick when the player moves the selection (not when a menu opens), a two-note confirm on every menu entry.
- **Mix**: peak level of each clip, sound sources at volume 1 (the master level stays as before the change: the loudest clip is the echo chime at 0.45; no clip above 0.5, so two overlapping sounds stay below full scale):
  - 0.38–0.47 rare and important: echo chime 0.45, lie caught 0.46, fake crash 0.47, death 0.40, room complete 0.38, endings 0.38–0.42;
  - 0.28–0.37 medium: jump 0.35, fake exit 0.37, whoops 0.30, loop end 0.30, doors 0.30, menu confirm 0.28;
  - 0.16–0.28 small or frequent: echo death 0.28, echo glitch 0.28, plate on 0.22 / off 0.18, land 0.16, line cue 0.16, menu move 0.16;
  - quietest: narrator blips 0.12 (since 2026-12-27).
  - An **echo's** plate press/release and fake-exit vanish play at **0.6×** the player's.
- **Repeat guard** per sound (the same sound again sooner is skipped): 0.05 s default; plates 0.08 s, doors 0.15 s, land 0.1 s, echo death/glitch 0.08 s, longer cues 0.2–1 s. Many plates or doors switching in one step make one click/one door sound.
- **Voices**: at most **6** sounds at once. A sound restarts its own voice if it is still playing (copies never stack), else takes a free voice, else the voice of the least important playing sound (priority: endings > death > lie caught / room complete / crash > chime > ... > blips), else it is skipped.
- **One persistent sound player** (`GameSfx.Ensure`, kept across scene loads), so a menu confirm that loads another scene (NEW TEST, BACK TO TITLE, QUIT to title) is still heard. Clips are generated once at start-up (no per-play allocation); plain `AudioClip.Create` + `AudioSource.Play`, as before, so WebGL plays them after the first click.
- **Preview**: `Tools/Echoes/Export Sound Preview` writes every sound as a WAV to `Builds/audio-preview/` (git-ignored) with `index.txt` (length, peak, priority).

## 2026-12-27 — Narrator typing blips (Ece, after listening)

- **Ece: blips softer/lower/quieter, one per word.** The old blip (760 Hz square, 2 ms attack, peak 0.22, four pitches up to +3 semitones, every 2–3 letters) was too sharp and too frequent.
- New blip: NES-style **triangle** wave at **300 Hz**, 6 ms attack, 20 ms hold, 35 ms release (61 ms, no click), peak **0.12**, the quietest small sound. Three pitches in a fixed order: unison, +1, unison, −1 semitone. (`SfxLibrary.Blip`, `SfxWave.Triangle`)
- Cadence: **one blip per word**, on the word's first letter, never closer than **0.15 s** to the previous blip; a word that starts inside that window gets no blip (about 5–6 blips/s at 45 characters/s). The line cue is unchanged and the blips still wait 0.1 s after it, so a line's first word is usually covered by the cue. (`Audio.BlipCadence`)

## 2026-12-27 — Brighter room colours (Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| — | Room colours | The 2026-12-26 room colours were too dark and too alike to see the progression. **Replaced** by a bright, saturated palette of its own (`Style.RoomPalette.Anchors`; the title screen keeps its indigo → teal → plum 18 s cycle, unchanged): **room 1 clearly blue, the last room clearly red, violet and magenta in between**. Rule: nine anchors, saturation S = 0.82, hue climbing 220° → 360° (red), each as bright as white allows at a 6:1 contrast (value capped at 0.80), hues spaced so that neighbours differ by the same CIE76 ΔE (≈ 20.5). Anchors sit evenly over the room order (t = i/(N−1)); with 9 rooms each room is exactly one anchor, with another count the rooms in between interpolate in **HSV** (no grey midpoint). Tested (EditMode `RoomPaletteTests`): white on every room ≥ 4.5:1 (WCAG AA; actual 6.0–8.3), `#DCDCDC` ≥ 3:1, adjacent rooms ΔE76 ≥ 15, first → last ΔE ≥ 60, first hue 210–250°, last hue −15–10°, every saturation ≥ 0.55, hue climbs monotonically. The 0.5 s fade, the order-file rule and `PaletteLock` are unchanged; end screens keep the last room's colour (now red). | Ece |

Room → colour (current):

| Index | Room | Title | Colour | Name | Hue | Sat | White contrast | ΔE76 to previous |
|---|---|---|---|---|---|---|---|---|
| 0 | 1-1 | Wake | `#255CCC` | blue | 220° | 0.82 | 6.03:1 | — |
| 1 | 1-2 | One Plate | `#2542CC` | royal blue | 230° | 0.82 | 7.69:1 | 20.9 |
| 2 | 1-3 | Stand On Me | `#5725CC` | indigo violet | 258° | 0.82 | 8.26:1 | 20.2 |
| 3 | 1-4 | Two Plates? | `#9B24C9` | violet | 283° | 0.82 | 6.02:1 | 20.4 |
| 4 | 2-1 | Striped Floor | `#AB1FA7` | magenta | 302° | 0.82 | 6.02:1 | 20.2 |
| 5 | 2-3 | Exit, Trust Me | `#B42086` | fuchsia | 319° | 0.82 | 6.01:1 | 20.4 |
| 6 | 3-1 | The Crash | `#BA2165` | raspberry | 333° | 0.82 | 6.01:1 | 20.8 |
| 7 | 3-2 | Forged | `#BD2244` | crimson | 347° | 0.82 | 6.04:1 | 20.7 |
| 8 | 3-4 | Do Nothing | `#C02222` | red | 0° | 0.82 | 6.01:1 | 20.5 |

## 2026-12-27 — Two solutions per room (Ece approved Q31; tutorials 1-1/1-2 single)

| # | Topic | Decision | By |
|---|---|---|---|
| Q31 | Two solutions | **Approved** (instructor feedback item 4, `docs/PLAN.md` 2026-12-26). Every room except the tutorials 1-1 and 1-2 has at least two genuinely different solutions (different echo plans or routes, not timing). 1-3 gets one too, but only one that still teaches "stand on your echo's head". Same 9 rooms, same lies, tells and caught-lie rules; a solution that skips a test simply catches nothing. Every solution has an automated playthrough test, plus "not too easy" tests (solo, and one echo where the minimum is 2, including the mid-air echo). | Ece |
| Q31 (c) | Learn "this kills" | **Approved:** real lethal floor spikes fill the 1-1 pit bottom (x 16-18) on the only path; the narrator truthfully warns once at the start ("See the spikes in that pit? Those are real.", a true claim, never counted) and reacts to the first death ("Told you. I do not lie about everything."). 1-1 stays `maxEchoes: 0`; a death restarts the loop. | Ece |
| Q32 | ProjectSettings files | `PackageManagerSettings.asset` and `URPProjectSettings.asset` are Unity project settings: **committed** (on another branch, `ad286b8`). | Ece |

What was built (details in `docs/LEVELS.md` and each room file's header):
- 1-3 B: a 4-tile tower (x 1-3, top 5) against the left wall with a second exit on top, reached from a stack of two echoes (spawn moved to x 6).
- 1-4 B: the wall above door A ends at top 5; climb over it from a stack of two echoes (no plate).
- 2-1 B: the moving platform now travels 8 tiles (x 15-17 ↔ 7-9, period 8 s, starting at the right end); ride it over the stripes from an echo step, then hop onto the pillar past the spikes.
- 2-3 B: plate `a` on the upper ledge next to the fake EXIT opens a new door `D` in the bottom of wall x 4.
- 3-1 B: a high shelf (x 29-30, top 10) with a second exit, reached from an echo on the right ledge; never touches the dialog.
- 3-2 B: a 2-high block (x 10-11, top 3) under trapdoor `T`; a frozen holder keeps `A` and `T` open and a step echo on the block lets you jump up through `T`. Solution A now hops the block on the way to `A`.
- 3-4: obey / disobey (unchanged).

## 2026-12-28 — Q36 build warnings (Ece)
- The 2 Unity toolchain warnings in every WebGL build (lib_webgpu.js Firefox `#warning`, deprecated `$stackTrace`) are accepted. Not hidden with flags; documented in README "Known issues". Release status reads "0 errors, 2 Unity toolchain warnings".

## 2026-12-28 — Echoes never block the player (Ece)
- An echo must never block the only path in a way the player can't get past; a first-time player would not understand it. Already true by design (spec 4.3: echoes are solid only from above, the player walks through them sideways). The one exception found (an echo frozen mid-jump with its head a hair above the floor acted as a tiny invisible step) is fixed: the player steps up onto such a head. Tested in every room (`WalkFloorsAndPlatesTests`).

## 2026-12-29 — Polish-night questions (Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| Q33 | 2-3 "EXIT ->" sign | **No extra sign.** The room is about not trusting signs. | Ece |
| Q35 | HUD over the wall | **Fix it:** the HUD must not overlap a room's walls in 3-1 or in any other room. | Ece |
| Q37 | 2-3 third route | **Keep it** (believe the fake EXIT once, then wait at D). | Ece |
| Q38 | Zone lines wait behind the intro | **Keep the queue** (no code change; the intro is never cut off). | Ece |
| Q39 | 1-4 end line | **"Past the door. Let us not count the plates. I never do."** | Ece |
| Q40 | Ending sounds | **Raise both to about 0.40.** Measured with their drone / wall hiss, the whole sounds already peaked at 0.38 (obey) and 0.42 (disobey); a 0.40 melody would peak at 0.50-0.56 and break the no-clipping rule (`MaxPeak`). So the melodies went up (obey 0.28 → 0.34, disobey 0.26 → 0.28) and both whole sounds now peak at 0.44, above a jump (0.35). Ece listens to confirm. | Ece |

Q34 (approve the new narrator lines) is still open.

## 2026-12-29 — Playtest feedback (Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| Q34 | New narrator lines | **All approved.** | Ece |
| Q40 | Ending volume | **OK** as built (both peak at about 0.44). | Ece |
| — | Room transitions | The next room (and its timer) waits until the room-completed line has finished typing. Every transition. | Ece |
| — | Cosmetics | Hide the demo-only DEV label on the ending screens; Numpad Enter works like Enter; fix the non-integer-scale dither only if low-risk. | Ece |
| — | Dust | Jump / land dust clearly visible (bigger, more particles, a bit longer), still 1-bit, not distracting. | Ece |
| — | Two visible exits | Every room except the tutorials 1-1 and 1-2 has two REAL exits, clearly apart, both visible from the start. Route A → exit 1, route B → exit 2; each exit reachable only by its own route, and both need the room's echoes. The narrator reacts per exit (short lines, max 70 chars; Ece approves the table before merging). 3-4 keeps its two endings. One playthrough test and "not too easy" tests per exit. | Ece |
| — | Fake vs real exits | **Same frame, subtle tell:** all exits keep one shape so the fake still fools a first-time player; real exits get a small honest tell (e.g. a light above the door, on for real exits, off for the fake). Replaces "real and fake exits share one look" in LEVELS.md. | Ece |
| — | Exits found | The end summary shows "EXITS FOUND x/y" next to the lie count, counted **across all runs**: every different real exit ever used, in its own small save that survives finishing the game. | Ece |
| — | Livelier rooms | The difference must be visible at a glance: more shape and height in the rooms, stronger details, no clutter, readability first. | Ece |
| — | Reset progress | The title screen gets a **RESET PROGRESS** option with a confirmation, so the game can be shown fresh (e.g. to the instructor): it clears the saved run and the exits found. | Ece |

## 2026-12-30 — Fast-forward (Ece)

| # | Topic | Decision | By |
|---|---|---|---|
| — | 3-2 "echo steps off the plate" | Not a bug: it is the room's forged echo (the lie). Explained to Ece; open: make the tell easier to read if it still feels like a bug. | Lead |
| — | Fast-forward | **Hold F** speeds time up **3x**, only while the player stands still (any move or jump input ends it at once). Look: two blinking arrows `>>` at the top centre and a light VHS fast-forward look (tracking lines rolling down, small sideways jitter), 1-bit. Sounds play faster and higher. | Ece |
| — | Fast-forward resume | **Mix:** after a move/jump stop, standing still with F held brings 3x back; after a loop restart (R, C, timeout, death), pause/resume, room load or focus loss, F must be released and pressed again. | Ece |
| — | Fast-forward on gamepad | Hold the **right shoulder** (RB / R1). | Ece |
| — | Fast-forward and the narrator | Narrator lines always type and hold at normal speed, even while time runs 3x. | Ece |
| — | Exit lines | **Approved**, all 12; 2-3 X uses the alternative "Up and out on the left. The big letters will be disappointed." Draft marks removed. | Ece |
| — | Echo limits | 2-1 at 1 and 3-2 at 2 **approved**; the accepted same-exit shortcuts stay. | Ece |
| — | Look | 2-3 lamps OK. 3-2's short pipe before door A removed (read like a ledge). Dust keeps its fade. Dither stays. | Ece |
| — | Fast-forward | Tested by Ece: OK. | Ece |
| — | Backup branch | Delete `backup/wip-exits` on GitHub. | Ece |
| — | PLAY AGAIN | After either ending and the summary: PLAY AGAIN (new run from 1-1) or TITLE. Keyboard, mouse and gamepad. The exits-found record stays. | Ece |
| — | Challenge mode | Time trial, unlocked by finishing the game once ("CHALLENGE UNLOCKED" on the end screen, CHALLENGE on the title); RESET PROGRESS locks it again and clears best times. Same rooms, rules, limits and exits (either exit counts); F allowed. Run timer from the start of 1-1 to the moment an ending starts in 3-4; room restarts and C don't stop it. HUD shows the run time, never over walls. Narrator lines can be skipped with a key; in challenge mode rooms don't wait for lines. End summary: total, per-room times, best, NEW RECORD, lie count and exits; bests in the exits save. One or two narrator lines for challenge / new record (max 70 chars, to Ece before merging). Pause: Resume / Restart run / Quit to title. | Ece |
| Q41 | Challenge run clock | Real time minus pauses, so fast-forward makes a run faster. | Ece |
| Q42 | Skipping lines | Enter / gamepad East (B, Circle) skips the current narrator line in challenge AND normal mode; in normal mode a skipped room-completed line lets the next room start at once. | Ece |
| Q43 | Challenge pause menu | Resume / Restart room / Restart run / Quit to title (the run timer keeps going on Restart room). | Ece |
| Q44 | Best times | One best total time; the summary shows this run's per-room times next to it. | Ece |
| — | Skip key | One press removes the current line at once (even mid-typing); the next queued line starts. | Ece |
| — | First challenge run | Sets BEST only: no NEW RECORD and no record line (an equal time is not a record either). | Ece |
| — | Record line | "A new record..." plays once on the summary after either ending (the summary is outside the story). | Ece |
| — | Tab away in challenge | Losing focus pauses the game (pause menu), so the run clock stops. | Ece |
| — | Tab away in normal mode (2026-12-31) | Normal mode pauses on focus loss too (normal pause menu). Also: challenge lines approved; a skipped lie still counts as told; END OF DEMO keeps PLAY AGAIN/TITLE; remove the persistentDataPath deprecation warning if safe. | Ece |
| — | Challenge details | On a 1-1 replay in a challenge run the intro plays without its first line; title order NEW TEST / CONTINUE / CHALLENGE / RESET PROGRESS / QUIT; Q45 defaults (challenge never writes the normal save; challenge exits count toward EXITS FOUND; best time and unlock in the exits save). | Lead |
