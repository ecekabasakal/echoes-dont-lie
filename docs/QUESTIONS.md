# Open Questions

Questions waiting for Ece's answer. Once answered, each one moves to `DECISIONS.md` with the date and the answer.

## Open now

- **Q10c Exact hand-in date.** Your answer on 2026-12-15 still held the template "[2026-12-21 / exact date]". Planning for 2026-12-21; please confirm or give the exact date.
- **Q20 Branch pushes.** May the lead push new branches for PRs without asking each time (still asking before GitHub Pages publishing and anything destructive)?
- **Q22 Hint wording.** The content is decided (Move, Jump, R, hold C). Build #1 uses placeholder text: 1-1 "A/D OR ARROW KEYS MOVE · SPACE JUMP" (the ← → glyphs do not render in the built-in font), 1-2 "STAND ON THE PLATE, THEN PRESS R. YOUR ECHO STAYS.", 1-3 "JUMP ON YOUR ECHO'S HEAD", and an always-visible HUD line "R END LOOP · HOLD C CLEAR ECHOES · ESC PAUSE". Change anything after the playtest?

- **Q23 3-1 CLOSE GAME and echoes** (blocks the crash-dialog lie bookkeeping in 3-1). If touching CLOSE GAME resets the room, does that loop become an echo, and does the echo reset the room again when it replays the touch? Options: (a) echoes cannot press it, and the lie counts as caught when an echo stands on it (recommended: simple, and it still gives a tell); (b) echoes press it too, so the room resets when the echo touches it; (c) touching it ends the loop with no echo. **Also:** CLOSE GAME is a platform (spec 5); today standing on top of it counts as touching it and resets the room. Should only touching its sides/bottom count (recommended: then it stays a usable platform, and the reset is a surprise you trigger by walking into it), or any contact?
- **Q24 2-1 upper EXIT** (blocks room 2-1's final layout). The concept's 2-1 shows an EXIT on an upper ledge. Proposal: an unreachable fake exit as set dressing, not a claim and not counted. Options: (a) unreachable set dressing (recommended); (b) reachable fake exit, like 2-3 (it would repeat 2-3's lie); (c) remove it.
- **Q25 Narrator script v2** (branch `docs/narrator-draft`) needs your approval, plus its questions Q-a (1-4 caught rule), Q-c (title-screen lie uncounted), Q-d (3-1 extra claim "Do not touch the error."), Q-e (3-2 subject timing). Lines go in as draft until approved.
- **Q26 QUIT on the title screen in the browser.** The title has QUIT in the desktop (macOS) build, but the WebGL build hides it, because a browser page cannot close itself (`Application.Quit` does nothing there). Options: (a) hide it in WebGL (current, recommended: no dead button); (b) show it in WebGL and have it go back to a "you can close this tab" screen.
- **Q27 Narrator behaviour details** (current behaviour first; none blocks build #2):
  1. Narrator box when silent: (a) hidden (current, recommended: less clutter); (b) always shown, empty, like the concept screen.
  2. "Room completed" line: (a) keeps typing over the start of the next room (current, recommended); (b) the next room waits until it finishes; (c) drop these lines.
  3. Loop-limit line: (a) when the last allowed echo is created (current, recommended: warns before the wasted loop); (b) when a loop ends and no echo can be made.
  4. Restart room replays the room's intro lines. OK? (recommended: yes)
- **Q25 addendum — 1-4 catch rule (draft Q-a) now has a real mismatch:** with "any plate" an echo alone on the decoy plate b catches the lie and the narrator says "Hm. It opened." while the door stays shut. Options: (a) caught only when the door is open while only one plate is held (recommended: matches the line and the lesson); (b) caught on the linked plate only; (c) keep "any plate" and change the line.
- **Q28 Style details** (from the style hookup, branch `feat/style-hookup`; current state first):
  1. Character figure: spec 7.5 wants a square head over a body (about 24×24 + 32×42 px), but the collider is 1 tile (32×40 px). (a) keep the plain block (current); (b) a small head + body drawn inside the collider (24×12 head, 4 px gap, 32×24 body; recommended: reads as a figure, no gameplay change); (c) a taller sprite than the collider (looks like the concept, but the visual no longer matches what collides).
  2. Crash dialog frame: the concept has a 4 px border, but the frame cells are a full tile thick. (a) solid white tiles, so you can see where to stand (current, recommended); (b) thin border like the concept.
  3. Open door: (a) a faint 25% copy of the closed door (current, recommended: you can still see where the door is); (b) the old sparse dots.
  4. Readability to check in the playtest: an echo from 2 loops ago uses the same 4 px checker as the wall fill (as in the concept), so next to a wall it may look like wall.
- **Q29 Final room and endings** (branch `feat/ending`, merged into `m2/integration`; current behaviour first):
  1. R / C in 3-4: (a) do nothing and don't count as moving (current, recommended); (b) count as disobeying; (c) R restarts the countdown.
  2. Ending pacing: (a) ending text 5 s and credits 6 s advance by themselves, the summary waits for BACK TO TITLE (current, recommended); (b) every screen waits for a key.
  3. The concept's "EVERY VERSION OF YOU THAT WAITED" / "YOU" labels: (a) annotations, only the 4 waiting figures are shown (current, recommended); (b) show them in-game.
  4. The "white corridor": (a) solid white floor and ceiling over the cycling background (current, recommended); (b) also fade the screen to white at its end.
  5. 3-2's "room completed" line gets cut off when 3-4 loads: (a) cut (current); (b) start 3-4's countdown only after it finishes (recommended); (c) drop the line.
  6. Countdown starts: (a) when the room loads, as in the concept (current, recommended); (b) after the instruction has finished typing.
  7. "Moving" = left/right input above 0.2, a jump press, or the player shifted more than 0.05 tiles. The detector arms once keys are released (or after 0.5 s), so a key still held from 3-2 doesn't count. OK?
  8. Credits wording (also README credits): now only "ECHOES DON'T LIE" / "A game by Ece Kabasakal" (+ font line once the fonts are in). What should the credits say?
- **Q30 Lies a skeptic never "catches".** With the rule "caught = an echo touches the subject", a player who correctly distrusts the narrator without testing gets no credit: in 2-3 the intended 1-echo solution never sends an echo into the fake EXIT, and in 3-1 nobody needs to touch CLOSE GAME. Options: (a) keep the rule; the summary rewards testing, not guessing (current, recommended: matches "trust is a resource, checking costs echoes"); (b) also count a lie as caught when the room is solved without acting on it (e.g. never entering the fake exit); (c) make 2-3 need the test (geometry change).

## Open, not blocking yet

- **Font license check** (Silkscreen, VT323, OFL) together with Ece, by Dec 16.

## 2026-12-28 overnight (polish night)
- **Q33 2-3 "EXIT ->" sign.** A small sign decor pointing at the fake EXIT would strengthen the interface lie (it says nothing about the real exit). Add it? (a) yes; (b) no (current).
- **Q34 Lines are drafts.** All new reactive narrator lines added tonight are drafts in the same voice (max 70 characters). Approve or change in the morning.
- **Q35 3-1 is 14 tiles tall.** Between the HUD (top) and the narrator box (bottom) there is room for 13 tiles at 1280×720, so in 3-1 the HUD timer/loop label overlap the room's top wall by about 14 px (it was like this before tonight; nothing else overlaps). Options: (a) make the narrator box about 14 px shorter in every room (recommended: small look change, no level change); (b) make 3-1 13 tiles tall (level change); (c) leave it.
- **Q37 2-3 third route (found in review, already true before tonight).** If loop 1 walks into the fake EXIT, that echo crosses plate a on the way and door D opens for a moment; a player waiting pressed against D slips into the doorway and D stays open. So "believe the EXIT once, then wait at D" clears the room with 1 echo. Options: (a) keep it as a third route: the lie's own echo opens the door (current, documented and tested; recommended: it rewards the believer with an "aha" and costs an echo); (b) move plate a off the path to the fake EXIT so only routes A and B work (changes how B plays).
- **Q38 Zone lines wait behind the intro.** Reactive lines (zone, standing on an echo) join the same queue as a room's opening lines, so in rooms with a long intro (1-1, 1-2: about 5 lines) a zone line reached in the first seconds plays 5-10 s late, often after the moment has passed. Tonight's lines are worded to stay true whenever they play. Options: (a) keep the queue (current, recommended: no code change; the intro is never cut off); (b) let a reactive line skip ahead of the remaining intro lines (code change, the intro may be read out of order); (c) drop reactive lines when they would wait more than a few seconds.
