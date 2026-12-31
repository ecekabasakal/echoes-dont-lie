# Overnight log — 2026-12-27 → 12-28 (polish night)

## 2026-12-31 night — challenge summary design, final checks (NOT merged, NOT published)
**Morning summary for Ece:** look at `docs/preview/challenge-summary.png` (top: a first best; bottom: NEW RECORD with the narrator line) and `docs/preview/challenge-hud.png` (run timer in 2-3). If they're OK, say so and I'll merge and publish.
- Your answers applied: challenge lines approved, draft marks removed (`d8aea47`); losing focus now pauses normal mode too, and a focus loss between rooms pauses as soon as the next room is up (`922fae1`); skipped lies still count; END OF DEMO keeps PLAY AGAIN/TITLE; the Unity `JS_FileSystem_Sync` deprecation warning is gone (`6aba5fb`, `autoSyncPersistentDataPath`; saves, CONTINUE and the best time survive a reload in Chrome and Safari).
- Challenge summary design (`bd0e503`, ve-summary): TOTAL TIME large at the top, BEST under it with a white NEW RECORD box (only when beaten), then ROOM TIMES as a grid with one row per chapter, a rule, the lie count with EXITS FOUND, and the PLAY AGAIN / TITLE menu. The narrator box sits clear below. The normal summary is unchanged. Layout tests check no overlaps and that all text fits at all 9 tested screen sizes.
- Demo-only autoplay (`b94e6ae`, `7668dad`, ge-autoplay): `?autoplay` / `?autoplay=fast` plays a full challenge run with simulated keys, for the screenshots. It is only in demo builds and the editor; QA confirmed it does nothing in the release build. CHALLENGE must be unlocked first.
- Reviews: rev-summary (no bugs; the between-rooms focus case and stale docs fixed), rev-autoplay (no bugs; URL match, summary timeout, key release fixed).
- Final checks on the committed code, all muted: EditMode 1151/1151, PlayMode 277/277 (lead run). Release and demo WebGL rebuilt with 0 errors. qa-final: Chrome (demo screenshots, release: load with no errors, 1-1 played to the exit, pause, tab-switch pause, reload keeps CONTINUE, layout at 3 sizes) and Safari 26 (release: the same checks; demo: a full autoplay challenge run) all pass, with audio muted or kept suspended throughout. Port 8000 untouched.
- Open: nothing blocking. The merge, Pages publish and README/DEMO/LEVELS/design doc updates wait for your OK.

## 2026-12-30/31 — Ece's answers, PLAY AGAIN, challenge mode
- Ece's answers applied (`1b7adc6`, `214ad8d`): 12 exit lines final (2-3 X = the alternative), 3-2 corridor pipe removed, echo limits and shortcuts kept, dust fade and dither kept. `backup/wip-exits` deleted on GitHub.
- PLAY AGAIN / TITLE after both endings and on the end-of-demo screen (`066d5f8`): keyboard, real mouse clicks, gamepad; exits record kept; first choice in a frame wins. Built by ge-again, reviewed by rev-again (no blockers; minors fixed).
- Challenge mode (`3a963db`): unlock by finishing the game; separate from the normal save; run clock (real time minus pauses, double precision, exact to the centisecond) in the HUD (ve-timer); skip key Enter / East in both modes; no waiting for lines in challenge; pause menu RESUME / RESTART ROOM / RESTART RUN / QUIT TO TITLE; focus loss pauses a challenge run; summary with total, room times, BEST, NEW RECORD; two narrator lines (approved by Ece on 2026-12-31). Decisions Q41-Q45 and the follow-ups in DECISIONS.md. Reviewed by rev-challenge (no blockers; clock drift, rounding and dead code fixed).
- Suites (muted): EditMode 1109/1109, PlayMode 273/273 (incl. a full challenge playthrough). Demo and release WebGL rebuilt: 0 errors, 0 warnings.
- Muted browser QA (qa-challenge, headless Chrome --mute-audio + ?mute, ports 8765/8766): all 10 items pass (unlock, PLAY AGAIN by mouse, TITLE by Enter, title order, HUD run time, F, skip in both modes, challenge pause menu, focus pause incl. a real tab switch, PgDn ignored, RESET locks it, release build). The full challenge summary was not reached in the browser (covered by PlayMode tests and layout tests).

## 2026-12-30 — Fast-forward
- 3-2 report ("my echo steps off the plate"): not a bug, it is the room's forged echo (the lie). Explained to Ece.
- Fast-forward (`8354b9c`): hold F / right shoulder = 3x while standing still; move/jump ends it the same frame; re-press after loop restart, pause or room load; narrator lines keep normal speed; off in the final room. Look: blinking `>>`, tape tracking lines, 1-2 px sideways jitter (through CameraShake, returns to rest). Built by ge-ff (mechanics) and ve-ff (look) in parallel; reviewed by rev-ff (no blockers, minors fixed incl. a no-flicker test on the 2-1 platform and the 2-3 lift).
- Suites (muted): EditMode 1043/1043, PlayMode 218/218 (one earlier failure was a 9.5-minute stall when the display slept; Unity runs now use caffeinate). Demo and release WebGL rebuilt: 0 errors, 0 warnings.
- Muted browser QA (qa-ff, headless Chrome --mute-audio + ?mute): the look renders and the timer runs about 3x in 1-1 and 3-2, nothing lingers on release. The helper hit its usage limit before finishing the R / pause / narrator / final-room checks in the browser; those rules are covered by PlayMode tests. Its leftover Chrome and servers (8765/8766) were stopped by the lead.

## 2026-12-29 (afternoon/evening) — Ece's playtest feedback: two visible exits, dust, decor, RESET PROGRESS
- Next room and its timer wait until the room-completed (or exit) line has been read, on every transition (`fb4a5f5`). Numpad Enter submits in menus; DEV label hidden in the final room, ending and credits.
- Dither (cosmetic a): left as is. No low-risk fix: point filtering is crisp but bands the gradients; snapping the canvas to an integer scale halves the picture at 1366x768.
- Dust bigger, more, a bit longer, 1-bit, behind every figure (`745670d`). Decor bolder (3 px strokes) but never a ledge/step/ladder (`ceaf6e7`).
- Exit system (`a44a2cf`, `483097a`): exits per legend symbol (X, O); lit lamp over real exits, dark over the fake; `on exit-<symbol>` narrator lines; EXITS FOUND x/14 across all runs, own save; one symbol in two places is a parser error.
- RESET PROGRESS on the title screen, confirmation with NO as default, Esc cancels (`318ac31`).
- Two real exits in 1-3, 1-4, 2-1, 2-3, 3-1, 3-2 (one commit per room, each reviewed by rev-rooms against the FULL echo budget incl. echoes frozen mid-air). Echo limits changed to close mid-air bridges to the other exit: 2-1 3 -> 1, 3-2 3 -> 2. Accepted same-exit variants: 1-4 one mid-air echo to O; 2-1 one mid-air echo to O; 3-1 a 3-echo mid-air tower to X (skips the error); 2-1 O also reachable after an echo stood on the stripes.
- Reviewer's correction: a full jump peaks at about 2.64 tiles (no gravity on the jump step), not 2.5; all room notes and margins rechecked.
- Per-exit narrator lines in the game as drafts (`c6b2f9a`), awaiting Ece's approval (`docs/drafts/exit-lines.md`).
- Strict test on: exactly X and O in every two-exit room, 14 real exits (`bc429e7`).
- Mac lost power during the exit work (second time today): nothing committed was lost; stale Unity lock removed; the half-done rooms were finished and committed one by one.
- Lead lapse: ld-rooms' 3-1 run finished at 17:41 without a report and the lead waited until Ece asked at 20:12. Rule added (`tasks/lessons.md`): check a helper's run output yourself.
- Suites (muted): EditMode 1017/1017, PlayMode 197/197. Release and demo WebGL rebuilt: 0 errors, only the accepted warnings.
- Muted browser QA (qa-exits, headless Chrome --mute-audio + ?mute, port 8765/8766, not 8000): pass on all items. Both exits visible and lit in every two-exit room, fake EXIT in 2-3 dark; dust visible; RESET PROGRESS with real mouse clicks (NO default, Esc cancels, survives reload); 1-3 route B played for real to exit O with its line; both endings with "EXITS FOUND 1/14", DEV label hidden; Numpad Enter; 0 console errors. Contact sheets `docs/preview/rooms-after.png` and `rooms-before-after.png` (before = Dec 28 sheet).

## 2026-12-29 — Ece's answers, HUD fix, muted Safari check
- Answers Q33, Q35, Q37, Q38, Q39, Q40 recorded in `docs/DECISIONS.md`. Q34 (new narrator lines) still open: table sent to Ece.
- Q39: 1-4 end line is now "Past the door. Let us not count the plates. I never do."
- Q40: ending melodies raised (obey 0.28 -> 0.34, disobey 0.26 -> 0.28); the whole sounds (with drone / hiss) peak at about 0.44, above a jump (0.35), below MaxPeak. A literal 0.40 melody would have peaked at 0.50-0.56. Test `Library_EndingsAreLouderThanAJump`. Ece to listen.
- Q35: narrator box 76 -> 62 px (top 616 -> 630, bottom unchanged), so the band between HUD and box is 14 tiles and 3-1 fits exactly. Test `RoomTiles_ClearOfHudAndNarratorBox_OnScreen` (every room, 7 screen sizes; failed on 3-1 before). Built by ve-hud, reviewed by rev-hud (no blockers).
- Power loss during the rebuild: no commits lost (all pushed); stale `Temp/UnityLockfile` removed; scratch tools (Safari harness) rebuilt. Suites after recovery: EditMode 925/925, PlayMode 129/129 (muted).
- Release and demo WebGL rebuilt: 0 errors, only the accepted toolchain warnings.
- Muted Safari check (Safari 26.0, safaridriver; `?mute` plus a test-only copy whose AudioContext is kept suspended, both checked 48 times): release and demo pass. Loads, 1-1 played to the exit, pause / resume / restart, all 9 rooms, HUD and box clear of walls at 1280x720, 1366x768, 1440x900, both endings, the new 1-4 line, no stuck key after focus loss. Console: only Unity's persistentDataPath deprecation warning and the plain test server's gzip hint. Cosmetic: at non-integer scales the 1-px dither resamples a little unevenly; the demo-only "DEV: PgUp/PgDn" label stays on the ending screens; numpad Enter does not start the game (Unity's default UI submit binding).

## Morning report
**All 4 tasks done.** Everything is on `preview/all` (pushed). Nothing merged into main, Pages not republished.

**Tasks**
1. Text layout: done (hints sit in free space, wrap, never cut off).
2. Typing sound: done (softer, lower, one blip per word).
3. Rooms more exciting: done. All 9 rooms, one commit each, same lies and solutions (A and B), no new controls. Per room in `docs/LEVELS.md` ("Tonight: what changed and why it is more fun").
4. Final pass: done, except Safari (see below).

**Rooms**
- 1-1: beam and a dead lamp cord over the spike pit; a line at the pit's edge.
- 1-2: a small hop on the way to the plate; plate against the wall (holding Left lands on it); a line at the door.
- 1-3: ceiling beams, matching hoods over both exits; a line for standing on your own echo.
- 1-4: plate b in a roofed alcove, against its wall (more tempting to believe); a line at plate b.
- 2-1: exit hood, vent, cables; lines on the stripes and on the platform ride under the spikes.
- 2-3: the big one. The climb to the fake EXIT now has steps, a real spike pit and a sliding platform; a rail marks where to leave the echo for route A.
- 3-1: ghost window; the crash dialog flickers and jolts when CLOSE GAME is touched; lines on the title bar and for players who avoid the error.
- 3-2: small hops in the corridor and upstairs; a line at door A.
- 3-4: countdown digits pop in the last 5 s; the crack opens with specks and a small shake; footstep specks in the white corridor.

**Review and QA findings (all fixed unless listed in the open questions)**
- Screen shake never showed (camera bug): fixed.
- EXIT labels overflowed 1-tile doors; short cables looked like squiggles: fixed.
- 2-3 route A was too hard to hit: lift and rail moved, 5 stop points tested.
- 1-2 and 1-4 (old bug): a first-timer running into the wall stopped OFF the plate and wasted an echo: plates moved against the wall, tested.
- Countdown pop was blurry: now a crisp font-size step.
- New narrator lines reworded so they stay true even when they play late (they wait behind the intro: Q38).
- A flaky 3-1 test: fixed at the root (tests now start every loop on the same physics step).

**Tests and build**
- EditMode 920/920, PlayMode 104/104 (run by the lead at the end).
- Release WebGL build: 0 errors, 14 MB; only the 2 accepted emscripten warnings (Q36). Demo build: 0 errors, 0 warnings.
- Chrome, muted: the whole game twice from the title (all A + obey, all B + disobey), pause/resume/restart, both endings, back to title. 0 console errors.
- Safari: **not checked.** It needs Safari > Settings > Advanced > "Show features for web developers", then Developer > "Allow remote automation", so we can confirm it is muted before pressing any key. Your setting, so I left it.
- Contact sheets: `docs/preview/rooms-after.png` and `docs/preview/rooms-before-after.png`.

**Play the newest build with sound**
```
cd ~/Projects/echoes-dont-lie/.claude/worktrees/preview && tools/demo-local.sh "Google Chrome"
```
(PgUp/PgDn jump between rooms; Ctrl+C stops the server.) Things to try:
1. 2-3: climb to the fake EXIT over the spike pit and the sliding platform.
2. 3-1: jump into CLOSE GAME from below and watch the dialog jolt.
3. 3-4: wait out the countdown (the last 5 digits pop), then replay and walk away (the crack, the corridor footsteps).
4. 1-2 and 1-4: run into the left wall and see that you land on the plate.
5. Listen to the two ending sounds: are they loud enough? (Q40)

**Open questions** (in `docs/QUESTIONS.md`): new tonight: Q33 (2-3 EXIT sign), Q34 (approve tonight's narrator lines), Q35 (3-1 HUD overlap), Q37 (2-3 third route), Q38 (late zone lines), Q39 (1-4 end line), Q40 (ending volume). Older: Q10c, Q20, Q22-Q30, font license check.

**Not fixed, small:** in 1-3 the loop-2 line "Now wait under the ledge" points to route A even when you play route B; the 1-4 believer can overshoot plate b on the jump (stops at the wall, fine now); the 3-2 closed trapdoor looks exactly like the floor (by design, it shows when it opens).

## Log (newest first)
- 21:50 **Ece's 3-2 bug report (player can't walk left to the plate).** Not reproducible: gameplay-engineer (ge-plate) with the real controller in PlayMode, the lead in the web build (muted Chrome: walking, crossing the forged echo, A key, a lost key-up). Plates have no solid part, the floor has no seams, echoes never collide sideways. The figure in the screenshot is echo 1 drawn in the "3+ loops old" dot pattern, standing where 3-2's forged echo rests (x 3-3.8). Fixed: the player is now drawn in front of echoes (before, an echo's dither could cover the player and make it look like an echo); EXIT signs stay in front of the player; an echo head a hair above the floor (mid-jump) no longer stops the player (step-up, Ece's rule "an echo never blocks"); a cold-start test flake. New tests walk every floor and onto every plate from both sides, and through a standing echo, in every room. Reviewed by rev-step (no blockers, minors fixed). Lead ran EditMode 924/924, PlayMode 129/129.
- 19:50 **Task 4 done.** Lead ran EditMode 920/920 + PlayMode 104/104 and the release build (0 errors). qa-text played the whole game twice in Chrome, muted (0 console errors); Safari skipped (mute cannot be verified without remote automation). Contact sheets committed. All helpers and processes stopped.
- 19:25 **Task 3 done:** all 9 rooms committed, per-room notes in `docs/LEVELS.md` ("Tonight: what changed and why it is more fun"). Task 4 started: lead runs full EditMode + PlayMode; qa-text plays the whole game twice (all A + obey, all B + disobey) in Chrome, then Safari, muted.
- 19:20 **1-2 committed; 1-4 plate fix committed.** 1-2 built by ld-plan (1-high bump on the way to the plate, zone at door A), reviewed by rev-text (OK; zone line plays late = Q38), line by nw-lines ("This door has no opinion of you. Only of the plate.", true with the door open or closed). QA round 6 found (old bug) that a first-timer holding Left stopped OFF the plate in 1-2 and 1-4 and wasted an echo: ld-plan moved both plates against the wall + a test per room; review rev-text OK; QA round 7 OK in the browser (plates still read as plates).
- 19:15 **Final independent review** (rev-juice, read-only): Style E OK; colours OK (blue 220° → red 360°, one per room, white text contrast ≥ 6:1); narrator tone OK (lies stay lies, truths stay true); text minor (1-4 end line = Q39); sound minor (endings quieter than a jump = Q40; all 23 sounds listed in CREDITS).
- 19:10 **1-1 committed.** Built by ld-plan (beam + dead lamp cord over the pit, pipe over the run, zone at the pit edge); review rev-juice (a pipe stump by the spawn read like a post → removed by the lead; the lead's hand edit broke two grid rows, ld-plan fixed it, lesson in `tasks/lessons.md`); line by nw-lines, rewritten twice so it stays true whenever it plays ("The spikes are not going anywhere. Neither am I."); QA round 6 OK (late line = Q38).
- 19:05 **2-3, juice (3-1 + 3-4) and 3-1 committed.** 2-3 (ld-plan): rail moved to x 8 so "stand under the rail" is the middle of the working range for route A (5 stop points tested); a truthful zone under the lift was tried and dropped (riders fired it too); zone Z only past plate a (tested). Juice (ve-juice): 3-1 crash dialog flickers 1 frame every 3.5 s and jolts when CLOSE GAME is touched; 3-4 countdown pops crisp (font 56 → 64 px, no scaling, after review), specks + 2 px shake as the crack opens, footstep specks in the corridor, waiting figures left still on purpose. Reviewed by rev-juice/rev-text (OK); QA round 5 OK (obey and disobey both still work). 3-1 (ld-plan): ghost window + zones Z (title bar) and Y (B players beside the ledge, permanent test). One juice commit for both rooms: they share the same lines of GameJuice.cs.
- 18:40 **2-1 and 3-2 committed.** 2-1 (ld-plan; review rev-juice: hood raised, vent moved, permanent zone test, zone Y added; QA round 4: both routes, cable stub fixed by ve-text, end line reworded to fit both routes). 3-2 (ld-plan; review rev-text OK; QA round 5: A and B, door A has about 1.2 s slack, fair). Also committed: EXIT labels fit every door (ve-text), short cables hang from a clamp (ve-text).
- 14:25-18:30 Usage limit pause (all helpers stopped). The lead stopped a QA helper's leftover headless Chrome and http server after the reset.
- 13:55 **Rooms 1-3 and 1-4 committed.** Built by level-designer (ld-plan); lines by narrative-writer (nw-lines, drafts Q34). 1-3 reviewed by visual-engineer (ve-juice: the window would push the hint into the play space → window removed, low vent added; header claim corrected). 1-4 reviewed by gameplay-engineer (rev-text: OK, plays as before, fine for the first-lie room). QA (qa-tester, muted demo build, round 4): both routes work in both rooms; bumping the new beams/hoods/alcove roof is harmless; 1-3 hint in free space; lines show (the 1-4 zone line waits ~3 s behind an intro line). Tests: EditMode 911/911, PlayMode 96/96.
- 13:40 **Test fix committed:** every solution-test loop starts at the same physics step (ge-zone; the 3-1 flake). Found while QA'ing: the EXIT label overflowed 1-tile doors in every room (old) → being fixed (visual-engineer ve-text, reviewed by ve-juice: labels now fit; follow-ups on pixel snapping).
- 13:30 Usage limit pause 10:22-13:30 (QA helper stopped mid-run; its leftover headless Chrome and http server stopped by the lead).
- 10:15 **Decor + zones committed.** Built by gameplay-engineer (ge-zone: `decor` and `zone` legend kinds, narrator `on zone-<sym>` + `player-on-echo`), looks drawn by visual-engineer (ve-text: 7 quiet 1-bit line looks). Reviews: ve-text on the code (6 minor: narrator lines could queue after "room completed" → guarded + test; ambience/hint checks include decor), ve-juice on the looks (1 blocker: a tall rail drew a ledge-like top bar → vertical track; crate X removed (looked like the echo-death X); vertical pipe flanges looked like ladder rungs → nubs). QA: decor seen in 2-3 in the browser: quiet, never mistaken for a platform, no shimmer. Tests: EditMode 892/892, PlayMode 90/90.
- 10:15 **Juice committed.** Built by visual-engineer (ve-juice): door slides up 0.15 s, plate presses 0.08 s + 2 specks, lie-caught moment (outline pulse 0.3 s + 2 px shake + specks), player death 8 specks + 4 px shake. Review: gameplay-engineer (rev-juice), 3 minor, fixed. QA (qa-tester, muted demo build, frame-aligned screenshots): everything worked except **no screen shake ever rendered** — root cause: the pixel-perfect camera sets the view before our shake moved the camera, so the death shake has probably been invisible since 12-17. Fixed (shake applied before rendering starts) + a test that fails on the old code. Also fixed: clearing echoes during the pulse left it on screen 1-2 frames; a lie caught on a loop's last step lost its pulse. QA round 2: death shake 4 px, lie-caught 2 px, camera back at exactly 0 after pause/R, nothing lingers.
- 10:10 Disk nearly full (0.5 GB; a QA browser crashed). Freed 10 GB by deleting Unity's regenerable `Library` caches in worktrees not used tonight (colours, m2, mem, multisol, sfx, vivid; git-ignored, rebuilt on next open) and my old scratch screenshots. No code or branch touched.
- 10:05 Flaky 3-1 solution test (failed once, passed on rerun). Root cause (gameplay-engineer ge-zone): the game is deterministic; in tests loop 1 starts its route 0-2+ steps late (input is enabled 2 rendered frames after a room loads), so in loop 2 the player can lead echo 1 and land on its head. Fix in progress: tests wait for a fixed step before each loop's route.
- 09:20 Morning: Ece's message. Q36 accepted (README known issues). Never wait idle on a helper (lessons.md). Decor/zone tests run by the lead: EditMode 812/812, PlayMode 87/87.
- 00:20 **Task 1 done** (3 commits: hint layout `d45807a`, WebGL page template `2a3dda9`, 3-4 corridor `337c7b4`). Built by visual-engineer; reviewed by gameplay-engineer (6 points, all fixed: new object kinds avoided automatically + reflection test, pillars avoided, scale checked through the real camera, title floor/DEV label inside the frame); QA by qa-tester in 2 rounds (round 2: real Chrome windows 1280×720, 1920×1080, 1024×768, 1440×900: no overlap, no scrollbars, keys don't scroll, balanced wrap, hint hidden in pause; Safari log check: loaded once, no reload in 190 s). Fixed after QA: fullscreen refusal popped Unity's error alert (now ignored), missing favicon. Lead check: screenshots OK (docs/preview/text-check.png), EditMode 770/770, PlayMode 84/84. Open: Q35 (3-1 HUD over its top wall), Q36 (2 Unity toolchain warnings in WebGL builds; release build 0 errors). Fullscreen itself could not be screenshotted in headless Chrome (it refuses fullscreen).
- 23:55 Task 1 round 1: built by visual-engineer (HintLayout: hints placed automatically in free room space, word-wrapped, 16:9 UI frame for other aspect ratios; EditMode 756/756, PlayMode 83/83). Review (gameplay-engineer): new object kinds would be missed silently, pillars not avoided, test shares the scale math, title floor and DEV label reach into the letterbox bars. QA (qa-tester, muted Chrome at 4 sizes + Safari log check, no reload): hints clear of tiles/HUD/narrator box; found PAUSED over the hint, an orphan word in 3-4's wrap, the narrator box covering 20 px of 3-1's floor wall (old), page overflow/scrolling in a 1280×720 browser window, a white block in 3-4's corner. Typing sound confirmed by QA: 4 blips for a 43-character line (9 words), smallest gap 0.17 s. All sent back to visual-engineer.
- 23:35 Room design plan (level-designer, read-only). Lead decisions: 2-3 gets a spike pit + slow shuttle (approved "secondary hazards"); "EXIT ->" sign at the fake exit and a 2-1 upper fake exit NOT done (questions); Chapter 1 stays hazard-free outside 1-1. Shared features first: `decor` legend kind (non-solid dither detail), `zone` trigger + narrator `on zone-<sym>` event, `player-on-echo` event, door/plate animation, lie-caught pulse, player death specks.
- 23:10 Task 2 (typing sound) checked in code: triangle wave 300 Hz, peak **0.12** (quietest sound; was 0.22), one blip per word with at least 0.15 s between blips, 3 pitches within ±1 semitone; master volume (AudioManager) 1, narrator AudioSource volume 1. Not on every character, not removed. QA to confirm in logs.
- 23:05 Task 1 (text layout) started: visual-engineer.
- 23:05 Start. Branch `preview/all` (= origin, `f8d78b5`). Pipeline per change: build (specialist) → independent review (another agent) → QA (qa-tester, muted) → lead check (screenshots + full EditMode/PlayMode) → commit. "Before" screenshots of all 9 rooms saved (Builds/before-shots, from the preview build).

---

# Overnight log — 2026-12-15 → 12-16

**Published game: https://ecekabasakal.github.io/echoes-dont-lie/**

## Morning summary (2026-12-17, usage limit reached ~04:55)
- **Ready:** the published build (figure, fonts, release fixes, ambient details, juice); `main` = PR #4; `docs/DEMO.md`; local demo with room jumps: `cd ~/Projects/echoes-dont-lie && tools/demo-local.sh` (PgDn/PgUp = fn+↓/↑); macOS backup `Builds/EchoesDontLie-macOS.zip`; figure preview `docs/preview/figure.png`.
- **Safari:** no reloads in 15-, 50- and 10-minute self-playing runs. Known issue: during play the Safari tab's memory grows ~7 MB/min (not sound, not room loads; Chrome levels off). "Allow Remote Automation" still refused by safaridriver; it may need `sudo safaridriver --enable` once.
- **Extra (b) juice** (death shake, echo dissolve specks, landing dust): EditMode 583/583, PlayMode 49/49; Chrome 4-min soak flat, Safari 10-min soak without reload → **republished** (gh-pages `f9d6306`), live site checked in Chrome; merged into `main` (PR #4). Known low issue (demo builds only): juice isn't blocked behind the end-of-demo screen.
- **Extra (c):** the narrator draft has only one extra lie ("Do not touch the error.", 3-1), and it's already in the game and tested. There are no other extra lies to add. **Question for Ece:** did you mean other lines?

## Night 2026-12-16/17 (progress demo today; hand-in date open)
- Figure + fonts merged (`078193d`). EditMode 563/563, PlayMode 49/49, 0 warnings. Release WebGL 14 MB, dev WebGL, macOS release: 0 warnings. Preview: `docs/preview/figure.png`.
- Chrome: release build checked (title lineup, figure, fonts); 4-min soak flat at 256 MB, no errors.
- Safari: "Allow Remote Automation" is still refused by safaridriver (it probably needs a Safari restart or `sudo safaridriver --enable`), and macOS blocks simulated keystrokes. Workaround: the demo build has a self-playing soak mode (`?soak` in the URL; demo builds only). Idle Safari check of the release build: loaded once, no reload in 4 min.
- Safari soak (demo build playing itself, `?soak`): 15 min, **no reload**. But the Safari tab's memory grows ~7.5 MB/min while playing (1.07 GB → 1.35 GB over 40 min; idle tab flat at 600 MB). Same soak in Chrome: renderer plateaus at ~490 MB after 10 min, WASM heap fixed at 256 MB, JS heap flat → the game itself doesn't leak; something Safari-side does. Bisect (one tab at a time; Safari pauses background tabs): without sound still ~7 MB/min, without room changes still ~7 MB/min → it is Safari's handling of the running game (likely WebGL buffer uploads), not our code. A Safari tab played itself for 50+ min (to 1.35 GB) **without a reload**. Judged stable enough → **published 04:05** (gh-pages `e67e885`): the site loads and plays in Chrome; in Safari the page opened (title "Echoes Don't Lie"), but a screenshot of the game wasn't possible. Known issue: in very long Safari sessions the tab's memory keeps growing.
- 04:10 **PR #3 squash-merged into main** (`ddd2ab0`): figure, fonts, demo build option, docs. The main project folder is now on `main`, with `Builds/WebGL-demo` (room jumps), `Builds/WebGL-release` and `Builds/EchoesDontLie-macOS.zip` (old build #1 copies moved to the scratchpad). `tools/demo-local.sh` checked.
- 04:12 Extra (a) ambient details started on `feat/ambient`.
- 04:45 Extra (a) ambient details: EditMode 575/575, PlayMode 49/49; Chrome 4-min soak flat, Safari 10-min soak without reload → **republished** (gh-pages `9d02255`), live site checked in Chrome.
- Extra (b) juice (shake, dissolve specks, landing dust) merged into m2 for testing.
- `docs/DEMO.md` + `tools/demo-local.sh` (local release build with PgUp/PgDn room jumps: `BuildScript -echoesDemo`).

## Release day 2026-12-16 (hand-in 2026-12-17) — short status
- 07:40 Feature freeze. Safari crash investigation: a 4-minute soak test of the dev build in Chrome (loops, clears, 36 room jumps) shows **no memory leak** (WASM heap flat at 192 MB, no errors). Main suspect: the 115 MB development build plus WebAssembly memory growth in Safari. Release build settings changed: fixed 256 MB heap, 1 GB cap, default GPU, no IndexedDB caching (`0673714`). Release build being made. Safari automation needs Ece to switch on "Allow remote automation".
- 09:25 Release build with the new settings: 14 MB, 0 warnings; the heap is fixed at 256 MB, capped at 1 GB (`5a5e839`). 4-minute Chrome soak: heap flat at 256 MB, no errors. Safari still untested (automation off).
- Figure preview ready (human 16×20 px figure at 2×, exactly the hitbox; walk/idle/jump). Echoes 3+ loops old use the dots6 look (spec 7.3 has three ages); the near-invisible 4+ level is dropped.
- 10:00 Release fixes merged (`baa5400`): EditMode 544/544, PlayMode 49/49; release WebGL 14 MB, 0 warnings. Chrome: "[Sfx] echo created" and jump traced in the dev build. **PR #2 squash-merged into main** (`8efcc4c`). Release build served for Ece's Safari playtest at http://localhost:8000. Figure + fonts committed on `feat/figure-fonts` (merges cleanly), waiting for Ece's OK on the preview.
- Done earlier: release fixes (echo sound, 1-4 line, 3-4 wait, CLOSE GAME top) on `fix/release`; human figure + OFL fonts on `feat/figure-fonts`.

## Summary for the morning (written 05:15, work stopped: everything left needs Ece)

**Play build #1 (rooms 1-1…1-4)**, the playtest build:
1. In Terminal: `cd ~/Projects/echoes-dont-lie && python3 -m http.server 8000 --directory Builds/WebGL`
2. Open http://localhost:8000 in Chrome or Safari, wait for loading (114 MB dev build, about 10–30 s), **click the game once** so it gets the keyboard.
3. Stop the server with Ctrl+C when done.

**Optional, build #2 preview (all 9 rooms + both endings, style, narrator, sounds):** same steps with `--directory .claude/worktrees/m2/Builds/WebGL`. It's a development build: **PgDn / PgUp jump to the next / previous room**. Narrator lines are the unapproved draft; fonts are the built-in placeholder. The 4 sounds can also be heard as WAVs in `Builds/audio-preview/`.

**Done tonight** (all on local branches, nothing pushed or published):
- Answers recorded (DECISIONS 2026-12-15); spec aligned to "no red floor".
- Build #1 checked in a browser, one bug fixed (hint arrows), rebuilt: EditMode 283/283, PlayMode 13/13.
- `m2/integration` now has the whole game: narrator system + lie count, rooms 2-1, 2-3, 3-1, 3-2, 3-4, forged echo, crash dialog, fake exit, both endings + credits + summary, 4 generated sounds, Style E (background cycle, dither, lamp, concept title/HUD), dev room-jump, README build/play instructions, GDD draft.
- At `f7ff5d7`: **EditMode 529/529, PlayMode 46/46**, including tests that **play every room's intended solution with real input** (they found and we fixed a plate bug that made 3-2 solvable with 1 echo). WebGL dev + release builds and a macOS release build all succeed; release WebGL loads in Chrome.
- Branches: `m1/integration` = build #1 + docs (this log, QUESTIONS, DECISIONS). `m2/integration` = everything (merged from `feat/memory-lies`, `feat/rooms-ch2`, `feat/narrator`, `feat/rooms-ch3`, `feat/audio`, `feat/style-hookup`, `feat/ending`, `feat/dev-tools`, `test/room-solutions`).

**Waiting for Ece** (details and recommendations in `docs/QUESTIONS.md`):
- Q10c exact hand-in date · Q20 may I push branches for PRs · **Q25 approve the narrator script** (+ 1-4 catch-rule mismatch) · font license check (Silkscreen, VT323).
- Q22 hint wording · Q23 CLOSE GAME rules · Q24 2-1 upper EXIT · Q26 QUIT in the browser · Q27 narrator details · Q28 style details · Q29 final room/endings · Q30 skeptic vs. caught lies.
- Next once answered: apply answers → PR(s) into `main` (after your OK to push) → build #3 with fonts → GitHub Pages (after your OK).

Rules: no push, no publishing, no branch deletion, no destructive git; commits on local branches only; questions go to `docs/QUESTIONS.md` and the task is marked blocked.

## Log

### 21:30 — session start
- Read CLAUDE.md, the spec, PLAN, DECISIONS, QUESTIONS and the status note; checked git (branch `m1/integration` clean; WIP on `feat/memory-lies`; `feat/narrator` and `feat/rooms-ch2` empty).
- Ece's answers 2–5 and the teaching rule were already in DECISIONS (2026-12-14). Re-confirmed them in a 2026-12-15 table. The deadline answer still held the template "[2026-12-21 / exact date]", so Q10c stays open (planning for 12-21).
- Q21 closed: "Style E has no red", so the remaining red-floor mentions in the spec (Sections 3, 4.4, 4.6, 6.3 example) now say striped floor. Section 5 and the narrator draft already did.
- Moved the open items that were only in the status note into QUESTIONS (Q23–Q25).
- Commit `30e355a` on `m1/integration`.

### 21:45 — build #1 checked in a browser
- Served `Builds/WebGL` locally, loaded it in headless Chrome (software WebGL 2), pressed Enter, →, Space, R.
- Result: loads with **no console errors**; title screen OK; room 1-1 renders; the timer runs; R ends the loop (LOOP 02); the bottom HUD line "R END LOOP · HOLD C CLEAR ECHOES · ESC PAUSE" shows.
- Bug found: the 1-1 hint showed "A/D OR / MOVE" because the built-in UI font has no ← → glyphs. Fixed the text to "A/D OR ARROW KEYS MOVE · SPACE JUMP" (commit `6cc8b91`); build #1 needs a rebuild (queued).
- Noted: QUIT is hidden on the title screen in WebGL by design (`Application.Quit` does nothing in a browser) → Q26.

### 21:50 — agents started (max two at once)
- `gameplay-engineer` on `feat/memory-lies`: finish forged echo (3-2) + crash dialog kinds (3-1). The echo rule for CLOSE GAME stays a switch (Q23).
- `level-designer` on `feat/rooms-ch2`: rooms 2-1 and 2-3. 2-1 is built without the concept's upper EXIT (blocked part: Q24).

### 21:55 — forged echo + crash dialog written (not yet run in Unity)
- `gameplay-engineer` finished `feat/memory-lies` (commit `94a5b2f`). It compiled the runtime and EditMode tests outside Unity against the Unity DLLs: 75 parser/validator tests and 4 forged-echo logic tests pass there. Unity run pending.
- `forged:` syntax: `echo=2 at=6.5 action=step-off dx=-1`. Dialog kinds: `dialog`, `report-button`, `close-button` (player touch ends the loop like a death; echo touch only raises an event until Q23 is answered).
- `qa-tester` started: rebuild build #1 (dev + release) with the hint fix, then compile and test `feat/memory-lies`.

### 22:00 — rooms 2-1 and 2-3 written (not yet run in Unity)
- `level-designer` finished `feat/rooms-ch2` (commit `33ea6c6`). Both rooms parse with 0 errors (parser compiled with dotnet outside Unity); solvability checked by hand with timings. Minimum 1 echo each, max 3.
- 2-1: the only place an echo can stand to climb the block before the exit is on the striped floor, so the player must test it. 2-1's left ledge is empty (Q24).
- Concerns to playtest: 2-3's lift can only be boarded within about ±0.5 s of 4 s; both rooms rely on the full jump staying between about 2.05 and 3 tiles.
- `feat/narrator` brought up to date by merges (m1/integration fast-forward + `feat/memory-lies`), then `gameplay-engineer` started on the narrator system, lie count and fake exit.
- To check at the next Unity run / build #2: in 2-3, a player standing on an echo directly under the lift (x 5–7) touches the lift's underside at its low point. The intended solution avoids it (echo at x 8), but the game must not crush or push the body there.

### 22:15 — build #1 rebuilt and re-checked
- `qa-tester` on `m1/integration`: **EditMode 283/283, PlayMode 13/13**; WebGL dev build (`Builds/WebGL`, 114 MB) and release build (`Builds/WebGL-release`, 14 MB, gzip) both 0 errors / 0 warnings. The old builds were moved to the scratchpad, not deleted.
- Re-checked in headless Chrome: the hint now reads "A/D OR ARROW KEYS MOVE · SPACE JUMP"; Esc opens PAUSED (RESUME / RESTART ROOM / QUIT); no console errors (one Unity deprecation warning about `JS_FileSystem_Sync`, harmless).
- `feat/memory-lies` in Unity: compiles with 0 warnings, **EditMode 324/324, PlayMode 13/13**. Meta files committed (`0006230`). Unity's re-import also rewrote `Assets/UniversalRenderPipelineGlobalSettings.asset` in that worktree: left uncommitted on purpose.
- QA review of `feat/memory-lies`, no blockers. Sent back for fixes: the forged glitch must be visible below 50 fps; a forged echo must stay frozen after its recording ends; validator checks for the step-off and for a spawn next to CLOSE GAME; the loader must not throw on bad `forged:` lines. One finding is a design question: standing on CLOSE GAME currently resets the room. Added it to Q23.

### 22:25 — memory fixes, m2 integration branch
- QA fixes on `feat/memory-lies` committed (`65350b5`), compiled outside Unity against the Unity DLLs (0 errors, 0 warnings). The CLOSE GAME top touch margin is now one named constant, so Q23's "standing on it" answer is a one-line change.
- New local branch `m2/integration` (worktree `.claude/worktrees/m2`) = `m1/integration` + `feat/memory-lies` + `feat/rooms-ch2`. `qa-tester` is compiling, validating levels, regenerating the room catalog and running all tests there. `m1/integration` stays as build #1.

### 22:40 — m2 integration tested; narrator merged
- `qa-tester` on `m2/integration` (memory + rooms 2-x): compile 0 warnings; levels 6/6 valid (only the expected 1-4 warning); **EditMode 339/339; PlayMode 16/16**. The room smoke test had a hardcoded room list and skipped 2-1/2-3; QA added them, and both rooms run a loop with no errors.
- 2-3 lift over an echo-standing player: no crush, no teleport, no death; a 0.03-tile overlap for one physics step (fine now; would become a squeeze if the lift went lower).
- Unity's first import in each worktree rewrites `Assets/UniversalRenderPipelineGlobalSettings.asset` (empties the runtime settings list). Never committed; the main folder is unaffected.
- `gameplay-engineer` finished the narrator system on `feat/narrator` (`ccac7a9`): one data file `Data/Narrator/Resources/EchoesNarrator.txt` (header "DRAFT — lines not approved"), typewriter 45 chars/s, reactive events, lie ledger, "You caught X of Y lies." on the end screen (saved), fake exit. Compiled outside Unity only.
- Merged into `m2/integration` (`2e77c49`, clean). `qa-tester` now runs the tests there and makes a WebGL preview of build #2.
- Narrator details: fake exit uses the echo death effect (no separate vanish effect yet); the player entering a fake exit ends the loop as "manual", so the loop still becomes an echo. HUD controls line moved below the narrator box (font 20 → 16). New questions Q27 (box when silent, completed-line timing, loop-limit timing, intro on restart) and a Q25 addendum (1-4 catch rule mismatch).

### 22:50 — rooms 3-1 and 3-2 started
- `level-designer` on new branch `feat/rooms-ch3` (from `m2/integration`). 3-1 is designed so its solution works under every answer to Q23 (it never needs standing on CLOSE GAME or an echo touching it).

### 23:05 — m2 + narrator green; build #2 preview
- `qa-tester` on `m2/integration` with the narrator: compile 0 warnings, levels valid, **EditMode 422/422, PlayMode 21/21** (the room smoke test now reads `Data/RoomOrder.txt`, so new rooms are never skipped). Review: no allocations while typing, no double events or double-counted lies, the caught count is saved, the narrator box and controls line don't overlap, the fake exit matches the decision, no file IO in WebGL.
- WebGL dev **preview of build #2** (rooms 1-1…2-3 with narrator): `.claude/worktrees/m2/Builds/WebGL`. Checked in headless Chrome: the narrator box types its lines as in the concept, no console errors. Not for the playtest yet (build #1 is).
- Started `visual-engineer` on `feat/style-hookup` (from `m2/integration`): hook the existing dither/background/lamp into the game, concept layout for title/HUD, labels for the crash dialog and the EXIT signs. Built-in font until the font license check.

### 23:20 — usage limit hit, resumed
- Both running agents (rooms 3-1/3-2, style hookup) stopped at the 5-hour usage limit at about 22:20 before writing any files. Resumed after the reset at 23:20.

### 00:25 — rooms 3-1 and 3-2 written (not yet run in Unity)
- `level-designer` on `feat/rooms-ch3` (`c774518`). Both rooms parse and validate with 0 errors (real parser/validator compiled with dotnet). Solvability worked out on paper.
- 3-1 (min 1 echo): the dialog floats above the floor; the route goes up to the title bar; CLOSE GAME hangs over the obvious path, so a full jump under it resets the room. The solution never touches it, so it works under every Q23 answer. Under Q23 (b), a player who touches it would get an echo that resets the room every loop until they hold C.
- 3-2 (min 2 echoes): plate `a` opens door `A` and a sideways 6-tile trapdoor in the upper floor, so the holder must leave the plate in time. The forgery makes echo 1 step off at 2.5 s; an honest echo 2 covers the plate (and catches the lie). Why the trapdoor: an echo that ends its recording on the plate freezes and never steps off, so a one-plate room would let the 1-2 habit dodge the forgery. To playtest: the sideways door has never been used before.
- Narrator draft lines that never fire: 3-2 "first death" (no hazards in 3-2). Goes into the script review (Q25).
- 3-1 is 14 tiles tall (not 18), so the dialog sits a bit higher on screen than in the concept; CLOSE GAME can only be touched from below.
- Started `gameplay-engineer` on `feat/audio` (from `m2/integration`): the 4 approved generated sounds (jump, echo created, death, narrator blip).

### 00:35 — sounds done; everything except style merged into m2
- `gameplay-engineer` finished `feat/audio` (`36f2e0d`): jump, echo created, death, narrator blip, generated in code (no assets; quiet, peaks at or below 0.2 of full scale). Compiled outside Unity; 45 new test cases pass in a standalone runner. Preview WAVs: `Builds/audio-preview/` (not in git).
- Merged `feat/rooms-ch3` and `feat/audio` into `m2/integration`. Small fix: the summary says "of 1 lie." when there is one lie (`1c73294`).
- `qa-tester` now running the full Unity check of `m2/integration` (8 rooms) plus the 3-2 trapdoor/forgery and 3-1 CLOSE GAME checks, then a WebGL build.

### 00:40 — style hookup written (not yet run in Unity)
- `visual-engineer` finished `feat/style-hookup` (`2a1e02f`): background cycle in title and game; dither looks on walls, doors, platforms, hazards and echoes (by age); one flickering lamp per room; title and HUD laid out as in the concept (including "MEMORIES n/m" with echo slots); "EXIT" signs (real and fake identical, tested); crash dialog title bar and button labels. Fonts are set in one place for the later swap. Compiled outside Unity only. It will be merged into `m2/integration` after the running QA pass.
- Style questions → Q28 (character figure, dialog frame thickness, open-door look, echo-vs-wall readability). Dither technique logged in DECISIONS.

### 00:50 — all 8 rooms green; style merged
- `qa-tester` on `m2/integration` (narrator + rooms 1-1…3-2 + memory lies + audio): compile 0 warnings; 8 rooms valid; **EditMode 467/467, PlayMode 26/26** (all 8 rooms run a loop). New room checks pass: 3-2's sideways trapdoor opens and closes with the plate and bodies fall through or stand correctly; 3-2's forged echo steps off at exactly 2.5 s and the lie is caught when echo 2 covers the plate; 3-1's CLOSE GAME from below ends the loop as a death and never quits. No audio warnings. WebGL dev build OK (115 MB). A copy of it (no style yet) is kept at `.claude/worktrees/m2/Builds/WebGL-prestyle`.
- Merged `feat/style-hookup` into `m2/integration` (`3400175`, clean). `qa-tester` now tests it and builds the styled WebGL preview.
- Started `gameplay-engineer` on `feat/ending` (from the styled `m2/integration`): room 3-4, obey and disobey endings (spec 5.1), credits (placeholder content; credits wording is Ece's), summary, back to title. Open design points (R/C during 3-4 etc.) come back as questions.

### 01:00 — styled build #2 preview
- `qa-tester` on styled `m2/integration`: compile 0 warnings; 8 rooms valid; **EditMode 483/483, PlayMode 26/26**; WebGL dev build OK. Review: no gameplay change from the style work; real and lying hazards and exits use identical visuals; no per-frame allocations; colour space is Gamma, so the background hex colours show exactly.
- Checked in headless Chrome: the title screen matches the concept layout (tagline, title, subtitle, menu, echo-age figures, dithered floor); room 1-1 shows dithered walls, the lamp cone, the EXIT sign, the HUD and the narrator box; no console errors.
- Small fix: the lamp head covered the 1-1 hint text, so the hint now sits just below it (`fix(ui)` on `m2/integration`). Will be checked in the next build.

### 01:10 — final room and endings written; merged
- `gameplay-engineer` finished `feat/ending` (`0dec19b`): 3-4 with the 15 s countdown and a conservative "moving" detector; obey (player becomes a faint echo, about 390 echoes fill the screen over 8 s, "You stayed. Someone else will use you.", credits, summary); disobey (glitched narrator, the wall opens, the camera follows into a white corridor off-camera to the right, "You chose.", credits, summary). The save is cleared at the summary. 3-4 adds nothing to the lie totals. The flow now goes 3-2 → 3-4 (no end-of-demo screen). Compiled outside Unity; 51 pure EditMode tests pass there.
- Questions → Q29 (R/C in 3-4, pacing, concept labels, corridor look, 3-2's cut line, countdown start, "moving" definition, credits wording).
- Merged into `m2/integration` (`f1cdc04`). `qa-tester` running the full Unity check and WebGL build.

### 01:25 — all 9 rooms + endings green
- `qa-tester` on `m2/integration` (all 9 rooms + endings): compile 0 warnings; 9 rooms valid; **EditMode 524/524; PlayMode 32/32** (one new test compared typed text too early; test-only fix). WebGL dev build OK (115 MB; dither shader compiled for GLES3, 0 warnings).
- Ending review vs spec 5.1: both flows match; no soft-locks (pause/restart work until the ending starts, the ending screens advance by themselves and the summary has BACK TO TITLE); 3-4 adds no lies; the save is cleared at the summary. Risk: the obey screen's ~392 echo figures use 4 materials in random order, so up to several hundred draw calls in WebGL → being fixed.
- Re-checked in Chrome: the 1-1 hint now sits clear of the lamp; no console errors.
- Started `gameplay-engineer` on `feat/dev-tools`: the planned debug room-jump keys (PgUp/PgDn, development builds only; F-keys avoided because browsers use them), grouped obey-fill materials for batching, narrator header comment.

### 01:45 — dev tools merged
- `feat/dev-tools` (`5efd8e7`) merged into `m2/integration`: **PgUp/PgDn = previous/next room in development builds only** (compile-time guard; a small "DEV: PgUp/PgDn room" label shows in the corner); the obey-ending figures are grouped by material (about 4 batches instead of hundreds); narrator header updated. Side effect, dev only: jumping sets the CONTINUE point.
- README on `m2/integration`: build instructions, how to play a local WebGL build, status line.
- `qa-tester` running tests + a release build (checking the dev label is absent) + a dev build.

### 02:00 — release build check
- `qa-tester`: **EditMode 529/529, PlayMode 34/34** (one more test-timing fix). Release WebGL build 14 MB (gzip), dev build 115 MB. In the release build the room-jump code is compiled to "never attach", so it can't run. Both player builds had one new warning: `DEVELOPMENT_BUILD` is deprecated in Unity 6.6 → replaced with `DEBUG` (`6f4ed7b`). Rebuilding both to confirm 0 warnings.
- GDD draft written to `docs/GDD.md` on `m2/integration` (`e00b1ef`): Fullerton table, room table, design decisions, open items. Marked "DRAFT — not reviewed"; TODOs: playtime, playthrough results, credits wording, and one assumed reason (Q17) for Ece to confirm.

### 04:20 — usage limit again (00:25–04:20), resumed
- `qa-tester` stopped at the limit after the release rebuild and before the dev build. Resumed at 04:20 to finish (dev build + warning check).

### 04:35 — all rooms seen in the browser; solution tests started
- `qa-tester` (finished after the pause): HEAD `f189104`, **EditMode 529/529, PlayMode 34/34**. Release WebGL build `.claude/worktrees/m2/Builds/WebGL-release` (14 MB): room jump compiled out (false). Dev build `.claude/worktrees/m2/Builds/WebGL` (115 MB): 0 warnings from our code.
- Stepped through all 9 rooms in headless Chrome with PgDn: every room loads and renders as intended (2-1 spikes/stripes/platform; 2-3 real and fake EXIT identical; 3-1 crash dialog with labels; 3-2 trapdoor floor; 3-4 final screen with countdown, four waiting figures and crack light). No console errors. Dev-only nit: PgDn also scrolls the browser page a little.
- Started `gameplay-engineer` on `test/room-solutions`: PlayMode tests that play each room's documented solution with real input and physics (rooms 2-1…3-2 were only solved on paper).
- Solution-test author's doubts (to check against the Unity run): 2-3's documented "walk from the lift onto the wall" lines up for a single physics step (the test uses the documented jump instead); 3-2 with the holder pressed against the wall: the forged echo may end exactly on the plate's edge; tight margins in 3-1 (pillar to ledge) and 2-3 (lift landing). New design question Q30 (a skeptic who never tests a lie never "catches" it).

### 05:00 — solution tests: one real bug found and fixed
- `qa-tester` ran the 12 solution tests (after a test-only input fix): **10 of the 11 room tests pass**, and the 3-4 disobey ending plays through. Every documented solution works with real input and physics: 1-1, 1-2, 1-3, 1-4 (lie caught), 2-1 (lie caught; the believer's spike jump kills), 2-3 (intended and believer paths), 3-1 (CLOSE GAME never touched), 3-2 (intended). EditMode 529/529; all existing PlayMode tests still pass alongside.
- **Real bug:** a pressure plate counted a body standing 0.015 tiles beside it (Unity's physics contact margin). In 3-2 a holder pressed against the wall left the forged echo "on" the plate after its 1-tile step-off, so 3-2 was solvable with 1 echo instead of 2.
- **Fixed** on `m2/integration`: plates now need real overlap (trigger narrowed by the contact margin); 3-2's forged step-off is 2 tiles (floor and no wall at the end, as the rule requires). Re-running tests and both builds.

### 05:10 — everything green
- `qa-tester` at `f7ff5d7`: compile 0 warnings; **EditMode 529/529; PlayMode 46/46** (all 12 solution tests incl. the 3-2 wall case: the forged echo now ends at x 3.415, clear of the plate; no plate regression in any room).
- Builds from `f7ff5d7`: dev `.claude/worktrees/m2/Builds/WebGL` (115 MB, 0 warnings); release `.claude/worktrees/m2/Builds/WebGL-release` (14 MB gzip; only Unity's own 2 toolchain warnings).
- Release build loaded in headless Chrome: works with the gzip fallback, no errors, PgDn does nothing (dev jump absent).
- `qa-tester` making a trial macOS release build (backup platform).
