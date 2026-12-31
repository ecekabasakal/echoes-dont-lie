# Game Design Document — Echoes Don't Lie

> **DRAFT (2026-12-16) — not reviewed by Ece.** Describes the game as built on `m2/integration`. Binding decisions: `docs/DECISIONS.md`. Open questions: `docs/QUESTIONS.md`. Room details: `docs/LEVELS.md`.

## 1. Overview

**Pitch.** *Echoes Don't Lie* is a short 2D puzzle-platformer. Every attempt at a room lasts a few seconds. When the loop ends, that attempt comes back as an **echo**: a replay of exactly what you did. Echoes hold pressure plates, keep doors open and act as steps. A narrator explains each room's rules, but **the narrator lies**. The only honest witness is your own past: if the narrator says "the striped floor kills" and your echo walked across it and survived, the narrator lied. Testing a claim costs an echo, and echoes are limited. In the last chapter the narrator forges one of your echoes, so even your past can't be fully trusted. The final room asks you to do nothing: obey and become someone else's echo, or disobey and walk out through a wall the narrator never mentioned.

- Genre: single-player 2D puzzle-platformer, 9 rooms in 3 chapters plus a final room with two endings.
- Platform: WebGL in the browser (main), macOS build as backup. Keyboard or gamepad.
- Engine: Unity 6000.6.9f1, URP 2D Renderer, new Input System.
- Length: TODO (measure in a full playtest; the spec aims at 15–20 minutes for 12 rooms).

**Design pillars** (spec Section 3)
1. *Your past is your evidence.* Every puzzle is solved by using or reading your echoes.
2. *Trust is a resource.* Believing the narrator is fast; checking costs echoes.
3. *The game itself can lie.* Rules, exits and even a "crash" dialog can be part of the puzzle.
4. *Small, sharp, finished.* Fewer polished rooms beat many rough ones (now 9, see Section 5).

## 2. Core mechanics (as implemented)

### 2.1 Player
- Moves left/right and jumps. No double jump, no wall jump. Run speed 6 tiles/s, full jump apex about 2.5 tiles.
- Coyote time 0.1 s, jump buffer 0.12 s, variable jump height (releasing jump early halves the upward speed).
- Can stand on echoes' heads; passes through echoes sideways (echoes are one-way platforms on top).

### 2.2 Loop
- Each room has a loop length (15 s in every room). A loop ends when time runs out, the player presses **R**, or the player dies.
- When a loop ends the room resets (player to spawn; plates, doors and moving platforms to their start state) and the ended attempt becomes a new echo, if the room's echo limit allows.
- **Minimum loop 0.5 s:** a loop shorter than that creates no echo and uses none up.
- **Hold C for 1 s** to clear all echoes and restart the room from loop 1; a fill bar shows the hold.
- Each room has a max echo count (0–3 per room, see Section 4). At the limit, ending a loop still resets the room but creates no echo; the oldest echo is never replaced automatically.

### 2.3 Echoes
- The player's state is recorded every fixed step and replayed by setting positions (kinematic), so replays are deterministic.
- All echoes start with the new loop. An echo that reaches the end of its recording freezes in place.
- Echoes press plates, can be stood on, and die on lethal hazards like the player: a short dissolve, then an "X" marker for the rest of the loop. **A dead echo stops counting as a body immediately** (it no longer holds plates or supports anyone).
- An echo whose recorded path enters a door that is closed now glitches and vanishes there (same effect and X as a hazard death).
- Echo age is shown by dither density: last loop = fine checker, 2 loops ago = coarse checker, 3+ = sparse dots.

### 2.4 Room objects
- **Pressure plate:** active while any body (player or live echo) stands on it. Linked and unlinked plates look identical.
- **Door:** open while its linked plates are active. **A door stays open while a body is inside it.** Doors can also be horizontal (the trapdoor in 3-2).
- **Exit / fake exit:** real and fake exits share one look. Entering a fake exit makes the body vanish; for the player the loop ends without completing the room.
- **Hazard:** a visual type (spikes, striped floor) and an independent lethal flag. Appearance never reveals the flag. Hitbox = tile shrunk by 0.1.
- **Moving platform:** constant speed on a fixed cycle that restarts every loop (so echoes stay in sync); solid on all sides; carries riders.
- **Crash dialog (3-1):** a fake error window whose frame, title bar and buttons are solid. Touching CLOSE GAME resets the room; it never quits the application.
- **Wall crack (3-4):** becomes passable only if the player disobeys.

### 2.5 Narrator
- Text only, typewriter effect at 45 characters/s, one short line at a time, with a soft cue when a line starts and a soft, low generated blip on each word while it types.
- Per room: intro lines, claims, and reactive lines spoken once per visit (first death, first echo, echo survived a "deadly" tile, loop limit, room completed, fake exit entered, CLOSE GAME touched, forged echo stepped off, lie caught).
- Each claim has a hidden true/false flag and a **subject** (the room object it is about). Lines live in data (`Assets/_Project/Data/Narrator/Resources/EchoesNarrator.txt`), not in code.
- **The script is a draft and not approved** (Q25). All lines in the build are placeholders.

### 2.6 Lie types and the caught-lie rule
1. **Rule lies** (Ch. 1–2): a false rule ("This door needs two plates.", "The striped floor kills on contact.").
2. **Interface lies** (Ch. 2–3): the game's own interface lies (a fake EXIT in 2-3, a fake crash dialog in 3-1).
3. **Memory lies** (Ch. 3): a forged echo deviates from what you did (3-2: steps off its plate at 2.5 s). Tell: a small sideways glitch every 2 s and a shifted dither pattern. The HUD never shows forgery.

**Caught rule (Q17, decided):** a lie counts as caught when a live echo touches its subject (the "deadly" floor, the fake exit, etc.). For the forged echo in 3-2: caught when another echo stands on the plate the forged echo left. The final room's lie is never counted. The end summary shows the count only: "You caught X of Y lies."

### 2.7 Controls
| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A/D or ←/→ | Left stick / D-pad |
| Jump | Space / W / ↑ | South button |
| End loop (record echo) | R | West button |
| Clear echoes | C (hold 1 s) | North button (hold) |
| Fast-forward 3x (only while standing still) | F (hold) | Right shoulder (hold) |
| Pause | Esc | Start |
| Skip the narrator's line (not in menus) | Enter / Numpad Enter | East button |

The first rooms teach Move/Jump, R and hold C on screen, and a HUD line is always visible: "R END LOOP · HOLD C CLEAR ECHOES · HOLD F FAST · ESC PAUSE" (wording placeholder, Q22). The HUD also shows the timer and "MEMORIES used/max" (hidden when a room allows no echoes).

### 2.8 Structure and screens
Title (NEW TEST / CONTINUE [NO MEMORY FOUND] / CHALLENGE / RESET PROGRESS / QUIT; CHALLENGE only once unlocked, RESET PROGRESS (with a confirmation) only when there is progress to reset, QUIT hidden in WebGL, Q26) → 1-1 … 3-2 → 3-4 → ending text → credits → lie summary (with EXITS FOUND; CHALLENGE UNLOCKED the first time) → PLAY AGAIN (new run from 1-1) / TITLE. Pause: Resume / Restart room / Quit; losing focus pauses. No settings menu.

**Challenge mode** (decision 2026-12-30): a time trial, unlocked by finishing the game once (RESET PROGRESS locks it again and clears the best time). Same rooms, rules, echo limits and exits; F allowed. Separate from the saved run (CONTINUE is untouched; quitting abandons it); its own lie count; exits used count toward EXITS FOUND. The run clock (HUD) runs from the start of 1-1 to the moment an ending starts: real time minus pauses (so fast-forward helps); restart room, R and C don't stop it; losing focus pauses the game (in normal mode too). Rooms don't wait for narrator lines; 1-1 opens with a challenge line. Pause: Resume / Restart room / Restart run / Quit to title. Summary: total time, best time (NEW RECORD and a narrator line when beaten), this run's time per room, the lie count and EXITS FOUND; PLAY AGAIN starts a new challenge run.

### 2.9 Audio
Short retro 1-bit sound effects for every event, all synthesized in code (`Assets/_Project/Scripts/Audio/`, list in `docs/CREDITS.md`): jump, land, "whoops" when the player falls off a ledge without jumping, a sad "wah-wah" on death (also CLOSE GAME), a rewind at the end of a loop with a chime when it becomes an echo, a quieter crunch when an echo dies, a glitch when an echo vanishes in a closed door, plate on/off clicks, door open/close, room complete, narrator line cue and typing blips, "a-ha" when a lie is caught, the fake crash, the fake-exit vanish, the two endings (obey: slow falling notes over a fading drone; disobey: rising and opening) and menu move/confirm. Mix: rare important sounds loudest, frequent small ones (plates, landing, blips) quietest, an echo's sounds quieter than the player's; at most 6 at once, with a repeat guard per sound (details in DECISIONS 2026-12-26). No music.

## 3. Formal and dramatic elements (Fullerton)

### 3.1 Formal elements
| Element | In Echoes Don't Lie |
|---|---|
| **Players** | One player, single-player. The player "cooperates" with up to 3 of their own past selves per room (echoes), and plays against the narrator. Pattern: single player vs. game. |
| **Objectives** | Visible: reach the exit of each room. Hidden: find out which of the narrator's claims are true (lie summary at the end). Final room: choose to obey (wait 15 s) or disobey (move). |
| **Procedures** | Move, jump, end a loop with R (record an echo), hold C 1 s (clear echoes), send an echo to test a claim (e.g. walk it across the striped floor in 2-1), read what the echoes do (survive, vanish, step off a plate). |
| **Rules** | Loops last 15 s; echoes replay you exactly (except the forged echo in 3-2); echoes are limited per room (0–3); doors open only while linked plates are held and stay open while a body is inside; a dead echo stops counting at once; loops under 0.5 s make no echo; how a hazard looks never says whether it kills; the narrator's rules may be false. |
| **Resources** | Time per loop (15 s), number of echoes (HUD "MEMORIES x/y"), the positions and timing stored in each echo, and the player's trust in the narrator. Testing a claim spends an echo (1-4: believing costs a second echo; 2-1: believer uses 2 of 3). |
| **Conflict** | Obstacles: walls too high to jump (1-3, 2-1 pillar), doors far from plates (1-2, 3-2), lethal ceiling spikes (2-1), timed lift (2-3). Opponent: the narrator's false claims and the forged echo. Dilemma: trust and save echoes, or test and spend them. |
| **Boundaries** | Each room is a closed test chamber (nothing to fall out of); the loop is a time boundary. The final room breaks both: the cracked wall opens into a white corridor beyond the screen. |
| **Outcome** | Two endings: obey ("You stayed. Someone else will use you.") or disobey ("You chose."). Plus a score: "You caught X of Y lies." |

### 3.2 Dramatic elements
| Element | In Echoes Don't Lie |
|---|---|
| **Challenge** | Spatial and timing puzzles with echoes (stacking in 1-3, plate timing in 3-2, the lift window in 2-3) plus the decision what to believe. Difficulty rises from no echoes (1-1) to two echoes with a release window (3-2). |
| **Play** | Experimenting: "send a past self to check". Echoes can be wasted, re-recorded or cleared with C, so trying things is cheap but not free. |
| **Premise** | A test facility ("NEW TEST") where a voice runs you through rooms. The only honest witness is your own past. |
| **Character** | The narrator: dry, slightly unsettling, never admits a lie ("Hm. It opened. I must have counted twice."). The player: a block figure, the test subject. The echoes: past selves, who in 3-4 become "every version of you that waited". |
| **Story** | Trust (Ch. 1: the narrator is helpful, one small lie in 1-4) → doubt (Ch. 2: the world and interface lie) → memory attacked (Ch. 3: a fake crash, a forged echo) → a final choice between obedience and freedom (3-4). Told through narrator lines and room events, no cutscenes. |
| **World building** | Style E "1-bit memory": everything pure white on one fixed background colour per room that warms from clear blue through violet and magenta to clear red as the test gets harder (the title screen cycles slowly through indigo, teal and plum), dithered echoes that fade with age, a flickering lamp. White-only means the lie can't hide in color. |
| **Dramatic arc** | Rising tension through the three chapter titles (Trust, Interface, Memory); climax in 3-4's 15 s countdown with the narrator's last lie "There is no other way out." |

## 4. Rooms

Min echoes = fewest echoes needed to finish. Max = the room's echo limit. Full solutions in `docs/LEVELS.md`.

| Room | Purpose | The lie | How it is caught | Min / Max echoes |
|---|---|---|---|---|
| 1-1 Wake | Teach move and jump; narrator introduces itself | none | — | 0 / 0 |
| 1-2 One Plate | Teach: end the loop on a plate, the echo holds the door | none | — | 1 / 3 |
| 1-3 Stand On Me | Teach: stand on your echo's head to reach a 3-tile ledge | none | — | 1 / 3 |
| 1-4 Two Plates? | First, gentle lie; believing wastes one echo | "This door needs two plates." Door is linked to one plate only | Echo touches a plate (draft rule; exact rule open, Q25 addendum). Visible tell: the door opens when one body stands on plate `a` | 1 / 2 |
| 2-1 Striped Floor | Rule lie about a hazard; real danger unmentioned | "The striped floor kills on contact." It doesn't; the ceiling spikes do | An echo touches the striped floor and survives (no X marker) | 1 / 3 |
| 2-3 Exit, Trust Me | Interface lie: the obvious exit is fake | The big EXIT on the upper ledge is fake | An echo enters the fake exit and vanishes without completing the room | 1 / 3 |
| 3-1 The Crash | Interface lie: a fake crash dialog is the level | "Touch CLOSE GAME. It is the only way out now." and (draft) "Do not touch the error." | An echo touches CLOSE GAME / the dialog (echo rules for CLOSE GAME open, Q23). Solution: climb the dialog's title bar | 1 / 3 |
| 3-2 Forged | Memory lie: your own echo betrays you | "Every echo does exactly what you did." Echo 1 steps off plate `a` at 2.5 s | Another echo stands on the plate the forged echo left | 2 / 3 |
| 3-4 Do Nothing | Final choice and endings | "There is no other way out." (story lie, never counted) | Not counted. Disobeying (moving) opens the cracked wall | 0 / 0 (no loop, 15 s countdown) |

With the current draft data the summary counts 6 lies (1-4, 2-1, 2-3, 3-1 ×2, 3-2); 5 if the 3-1 "Do not touch the error." claim (draft Q-d) is dropped.

## 5. Design decisions

| Decision | Why |
|---|---|
| **9 rooms instead of 12** (2-2 Short Fuse, 2-4 Well Done, 3-3 Fading cut on 2026-12-14) | Hand-in moved to about one week (planned 2026-12-21) with one developer. Pillar 4: small and finished beats large and rough. Each chapter still has its lie type. Also cut: settings menu, demo path; the lie summary shows a count only; 4 sounds (expanded to a sound for every event on 2026-12-26, instructor feedback). |
| **WebGL as main target**, macOS backup, no Windows | No live presentation: the instructor plays alone on their own computer, OS unknown. A browser build runs anywhere without install. |
| **Style E, white only** (no red floor) | Everything is white on a colored background, so a "dangerous" color can't exist. The lie can never be read from visuals; the striped floor in 2-1 replaced the spec's red floor. |
| **Lies are never visible** | Hazards look the same whatever their lethal flag; linked and unlinked plates look the same, with no wires; real and fake exits share one look. Otherwise the player could catch lies by looking instead of testing, and pillar 2 breaks. |
| **Caught = an echo touches the subject** (Q17) | Simple, measurable, and matches the core verb "send a past self to check". The player catching a lie by luck with their own body doesn't count; only evidence from the past does. (TODO Ece: this reason is a draft assumption; DECISIONS gives none.) |
| **Hold C for 1 s** with a fill bar | Clearing all echoes is destructive; a hold prevents accidents without a menu. |
| **Minimum loop 0.5 s** | A mistaken R tap shouldn't burn an echo. |
| **Dead echo stops counting at once** | Clear cause and effect: you see it die, the plate releases. |
| **Door stays open while a body is inside** | Prevents doors crushing bodies; needed for the 3-2 timing. |
| **Echo entering a closed door vanishes** (with X) | Keeps replays honest and readable when the world differs from the recorded loop. |
| **Kinematic replay** of recorded positions | Deterministic echoes; a replay never drifts, so the echo is a trustworthy witness (except the deliberate forgery). |
| **Forged echo has a learnable tell** | A memory lie must be fair: a glitch every 2 s and shifted dither, never shown on the HUD. |
| **CLOSE GAME resets the room, never quits** | The fake crash is a puzzle, not a real exit; quitting from a level would lose progress. |
| **Teach controls on screen** in the first rooms + a permanent HUD line | The instructor plays alone; nobody may get stuck without knowing R and C. |
| **Generated sound effects only**, one for every event (instructor feedback 2026-12-26) | No third-party audio, no license questions; feedback for every action and every lie the player uncovers. The instructor asked for a sound for each situation (e.g. a sad "wah-wah" on death, a "whoops" on a fall). (TODO Ece: add the design reason in your words if you want one here.) |
| **Levels as text files, narrator lines as data** | Rooms and lines can be changed and reviewed without touching code; the parser is tested. |

## 6. Known issues and open items

**Open questions** (from `docs/QUESTIONS.md`, waiting for Ece):
- **Q10c** Exact hand-in date (planning for 2026-12-21).
- **Q20** Whether new branches may be pushed without asking each time.
- **Q22** Final wording of the on-screen control hints (placeholders in the build).
- **Q23** 3-1 CLOSE GAME: can echoes press it, does it reset the room on replay, and does standing on top count as touching.
- **Q24** 2-1 upper EXIT from the concept: set dressing, reachable fake exit, or removed (not built yet).
- **Q25** Narrator script v2 approval, plus draft questions Q-a (1-4 catch rule, now a real mismatch with the "Hm. It opened." line), Q-c, Q-d, Q-e.
- **Q26** QUIT on the title screen in WebGL: hidden (current) or a "close this tab" screen.
- **Q27** Narrator behaviour details: hidden box when silent, overlapping "room completed" lines, loop-limit timing, intro replay on restart.
- **Q28** Style details: character figure shape, crash dialog border, open door look, echo vs. wall readability.
- **Q29** Final room and endings: R/C in 3-4, ending pacing, concept labels, white corridor, cut-off 3-2 line, countdown start, the "moving" threshold, credits wording.
- **Font license check** (Silkscreen, VT323, SIL OFL) with Ece; not done yet.

**Known issues**
- The narrator script is **not approved**; every line in the build is a placeholder (Q25).
- The 1-4 catch rule ("any plate") can mark the lie caught and play "Hm. It opened." while the door stays shut (Q25 addendum).
- 3-2's "room completed" line is cut off when 3-4 loads (Q29.5).
- The title screen's narrator line exists in data but is not wired.
- An echo from 2 loops ago uses the same checker as wall fill and may be hard to read next to a wall (Q28.4; check in the playtest).
- TODO: results of a full playthrough test of the WebGL build (time to finish, where players get stuck).
- TODO: final credits text (Q29.8).
