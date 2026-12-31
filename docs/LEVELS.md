# Levels

Intended solutions for every room. Room files: `Assets/_Project/Data/Levels/<id>.txt` (format: `docs/LEVEL_FORMAT.md`). Each file has the same notes in its top comment block.

Coordinates: `x` = column from the left, `y` = row from the bottom (as in the format). Times assume run 6 tiles/s.

**Movement assumptions** (starting values, tuned later): full jump apex 2.5 tiles (measured in the game: about 2.64, see the room notes), gaps of at most 3 tiles, echo body 1 tile tall (standing on an echo's head = +1 tile). Chapter 1 needs the full jump to stay **above 2 and below 3 tiles**: 1-1 and 1-4 need a 2-tile step, and 1-3 is only a puzzle if a 3-tile wall can't be jumped alone but can be from an echo's head. Recommended tuning band: 2.3-2.7.

**Two visible exits** (DECISIONS 2026-12-29, Ece's playtest): every room except the tutorials 1-1 and 1-2 has two REAL exits, clearly apart and both on screen from the start. Route A leads to exit 1, route B to exit 2; each exit is reachable only by its own route and both need the room's echoes. 2-3's fake EXIT is a third, false exit. Exit 1 is `X`, exit 2 is `O` (one legend symbol each; exit id = room id + symbol). Tests check the symbol the player left through (`ExitHit` in `RoomSolutionTests.cs`).

**Two solutions per room** (DECISIONS 2026-12-27, Q31): every room except the tutorials 1-1 and 1-2 has at least two genuinely different solutions (different echo plans or routes). Every solution is played by an automated PlayMode test with real input and physics: A in `Tests/PlayMode/Solutions/RoomSolutionTests.cs`, B in `RoomSecondSolutionTests.cs`; `RoomNotTooEasyTests.cs` checks that no room got easier than its minimum.

**Mid-air echo** (spec 4.3): ending a loop during a jump freezes the echo in the air. Its head can be a step up to about 3.4 above the floor (one tile higher or more than a standing echo, 2). It can replace a stack of two echoes (1-3 B, 1-4 B), but it never lowers a room's minimum (solo is never possible; 3-2 still needs 2, see there).

| Room | Solution A | Solution B | Echoes A / B (max) |
|---|---|---|---|
| 1-1 | Run, hop, jump the spike pit, exit | single (tutorial) | 0 / – (0) |
| 1-2 | Echo holds plate `a`, walk through `A` | single (tutorial) | 1 / – (3) |
| 1-3 | Echo at the wall foot as a step onto the ledge, exit 1 | Stack two echoes against the left tower, jump onto it, exit 2 | 1 / 2 (3) |
| 1-4 | Echo on plate `a` (skeptic), through the tunnel to exit 1 | Stack two echoes at door `A` (or one frozen mid-air), climb onto the gallery and the shelf, exit 2 | 1 / 2 (2) |
| 2-1 | Echo walks onto the stripes as a step to the pillar (tests the lie), exit 1 | Echo step on the left floor, onto the platform's left end, jump up to the upper-left ledge, exit 2 | 1 / 1 (1) |
| 2-3 | Echo step, ride the lift onto the block over the pocket, exit 1 | Echo climbs (shuttle over the spike pit) and holds plate `a` next to the fake EXIT, walk left through door `D` into the pocket, exit 2 (also route C: the believer's echo opens `D`) | 1 / 1 (3) |
| 3-1 | Echo on the error's title bar, jump to the upper-left exit | Echo on the right ledge, jump to the high shelf's exit | 1 / 1 (3) |
| 3-2 | Forged echo 1 + an honest holder that leaves `a` (catches the forgery), exit 1 | Frozen holder on `a` + step echo at the upper floor's right end, onto the shelf, exit 2 | 2 / 2 (2) |
| 3-4 | Obey: wait 15 s | Disobey: move, walk out through the crack | 0 / 0 (0) |

## Chapter 1 — "Trust"

| Room | Title | Size | Loop | Max echoes | Min echoes | Lie |
|---|---|---|---|---|---|---|
| 1-1 | Wake | 28 × 11 | 15 s | 0 | 0 | none (one true warning about the spikes) |
| 1-2 | One Plate | 30 × 9 | 15 s | 3 | 1 | none |
| 1-3 | Stand On Me | 26 × 13 | 15 s | 3 | 1 | none |
| 1-4 | Two Plates? | 30 × 11 | 15 s | 2 | 1 | "This door needs two plates." (false) |

Hazards: 1-1 pit spikes `^` `lethal=true` (real, and the narrator says so). No other hazards in Chapter 1. Every room is a closed box: nothing to fall out of.

### 1-1 Wake
**Tonight (2026-12-28), what changed and why it is more fun:** this is dressing plus one narrator zone; the route, heights and spikes are unchanged. A beam now hangs over the pit with a short dead-lamp cable, and a pipe hangs over the run to the exit. Together they frame the pit as "the place where something happens" instead of a gap in a flat floor. A new zone at the pit's edge lets the narrator speak right where the player decides to jump (`[Narrator_1_1]`). The tutorial stays as gentle as before.

Teaches moving and jumping, and "this kills" before the first lie (Ece's playtest, DECISIONS 2026-12-27). The narrator introduces itself and, as its second line, truthfully warns: "See the spikes in that pit? Those are real." (`claim true spikes deadly`, never counted as a lie). Real spikes fill the pit bottom (x 16-18, y 2), pointing up.
1. Run right from the spawn.
2. Hop the 1-tile step (x 8).
3. Full-jump the 2-tile step (x 13).
4. Jump the 3-wide pit (x 16-18). It is on the only path. Falling in touches the spikes: you die, the loop restarts at the spawn (no echo, `maxEchoes: 0`), and the first time the narrator says "Told you. I do not lie about everything."
5. Reach the exit (x 25). About 5 s of the 15 s loop.

- Minimum echoes: 0. Single solution on purpose (tutorial).
- Tell: none (no lie). The spikes are real, exactly as said: the player learns what a death looks and sounds like, and that the narrator is sometimes right.
- Shape (2026-12-28): the route, heights, spikes and the fall-in death are unchanged. A ceiling beam hangs over the pit (x 16-19, bottom 9; the highest head on the route is 7.5) with a short cable from it over the pit's middle (x 17, y 8), like a dead lamp cord; the room's real lamp stays where the code puts it (x 14). A pipe hangs from the ceiling over the run to the exit (x 22, y 6-9). The top-left strip stays open for the hint. Zone `Z` (x 15, y 4-6), the pit's edge on the 2-tile step: every route crosses it (jumping over the pit, and walking in). For the line "The spikes are not going anywhere. Neither am I." (true whenever it plays: it queues behind the intro).
- Tests: `RoomSolutionTests.Room_1_1_IntendedSolution_Completes` (jumps over the spikes; zone `Z` fires), `RoomSecondSolutionTests.Room_1_1_FallingIntoTheSpikePit_Kills_AndRestartsTheLoop` (zone `Z` fires on the way in).

### 1-2 One Plate
**Tonight (2026-12-28), what changed and why it is more fun:** a small 1-high bump now sits on the way to plate `a`, so the walk to the plate has one hop instead of a flat run. Watching your echo repeat that hop in the next loop is the first moment the echo visibly copies you. A zone in front of door `A` lets the narrator answer the player who runs to the door first with a true line (`[Narrator_1_2]`). Plate `a` now sits against the left wall, so holding Left lands on it. The solution and its difficulty are unchanged.

Teaches: end the loop on the plate, your echo holds it, you walk through. Single solution on purpose (tutorial: the hint walks the player through exactly one idea).
1. Loop 1: run left 13 tiles onto plate `a` against the left wall (about 2.3 s), hopping the 1-high bump (x 8-9) on the way. Press R while standing on it (or wait for the timer).
2. Loop 2: echo 1 walks back onto `a` and freezes there (from about 2.3 s). Door `A` opens. Run right through `A` to the exit (13 tiles; you may wait about 1 s at the door).

- Minimum echoes: 1. Solo is impossible: `A` (`A = a`) is open only while `a` is held, and `a` is 20 tiles from `A`.
- Door `A` is floor-to-ceiling with wall above it, so an echo's head can't be used to get over it.
- Shape (2026-12-28): a 1-high, 2-wide bump on the floor between the spawn and `a` (x 8-9, top 2): the same hop as 1-1's first step; echo 1 replays it and still reaches `a` at about 2.3 s. It is never on the way to the door and can't help over it (A is floor-to-ceiling). Zone `Z` (x 20, y 1-3), right in front of door `A`: fires the first time the player walks up to the closed door (a first-timer's loop 1, or loop 2 at about 1 s, before echo 1 holds `a`). For the zone-`Z` line in `[Narrator_1_2]` (worded to be true with the door open or closed: it queues behind the intro).
- Plate `a` is against the left wall (x 1; QA round 6, 2026-12-28): holding Left until the wall stops you puts you on it. At x 2 (before) the wall stop was off the plate and R wasted an echo.
- Tests: `RoomSolutionTests.Room_1_2_IntendedSolution_Completes`, `RoomSolutionTests.Room_1_2_HoldingLeftIntoTheWall_StandsOnThePlate`.
- Tell: none.

### 1-3 Stand On Me
**2026-12-29 (two visible exits, livelier rooms):** the room already had two real exits; now each belongs to one route: exit 1 on the right ledge (x 23, y 4-5) is route A's, exit 2 on top of the left tower (x 2, y 5-6) route B's. They are 21 tiles apart, one right and low, one far left and high. The ceiling is 2 rows higher, so the beams and both exit hoods hang 4-5 tiles from it as deep ceiling bays, dressed with high windows, a pipe run and a sign by each exit. Routes, heights and minimum echoes are unchanged.

Teaches: stand on your echo's head. Both solutions use exactly that skill (2-1, 2-3 and 3-1 need it), so it can't be skipped; B also previews 1-4's stack. Layout: spawn x 6; 3-tile wall/ledge x 16-25 (top 4) with exit 1 at x 23; a 4-tile tower x 1-3 (top 5) against the left wall with exit 2 at x 2 on top. Shape: ceiling bottom 12; two beams (x 7-8 and x 12-13, bottom 8), the tower hood (x 0-3, bottom 8) and the ledge hood (x 22-25, bottom 7) hang from it. All hang from the ceiling, so there is nothing new to stand on; the jumps of A and B stay below them (highest head 6.5, B onto the tower). A full jump on the ledge at x ≥ 21.6 bumps the ledge hood (head 7.5 > 7): harmless. Decor (more and larger, 2026-12-29; reviews: at least 4 tiles above a standable top under it, never at a ledge's height, or beside it): a vent on the back wall (x 10-11, y 6-7, out of every jump's reach); a pipe hanging over the ledge (x 19, y 8-10) into a pipe run along the top of the right bay (x 14-21, y 11); two high windows in the left and middle bays (x 4-6, x 9-11, y 10-11); a sign before exit 1 (x 20-21, y 8-9) and one high beside the tower hood (x 4-5, y 8-9). No crates (in the room that teaches "stand on it" a crate reads as a step). No floor bumps (a 2-high spot near the wall foot or the tower would make A or B easier), no hazards. Optional narrator line: `on player-on-echo`.

Exclusive: A's echo stands at the wall foot (x 15); from it only the ledge is in reach, and the tower (11 tiles away) needs a stack (one standing echo: 4.5 < 5). B's stack stands at the tower (x 4); the ledge face is 12 tiles away and a floor jump reaches 3.5 < 4.

**A (the wall, 1 echo):**
1. Loop 1: run right 9 tiles to the foot of the 3-tile wall (x 15, about 1.6 s). Stand against it and press R.
2. Loop 2: follow echo 1. It stops at the wall and freezes. Jump onto its head, then full-jump onto the ledge (1 + 2.5 = 3.5 > 3). Run to exit 1 (x 23).

**B (the tower, a stack of 2 echoes):**
1. Loop 1: run left against the tower (x 4, under 1 s). Press R (after 0.5 s).
2. Loop 2: run to the tower; echo 1 freezes there. Jump onto its head (feet 2), press R. Echo 2 is recorded standing on echo 1.
3. Loop 3: get onto echo 2's head (feet 3) once it stands on echo 1 (about 1.5 s). Either jump works: run left with the echoes into the stack and jump straight up from the floor inside it, or wait a little to the right and take a running jump left at the stack (the tower stops you right above it). Full-jump left onto the tower (3 + 2.5 = 5.5 > 5) into exit 2.

- Minimum echoes: 1 (A); B needs 2 (one standing echo: 2 + 2.5 = 4.5 < 5). Solo is impossible: wall 3, tower 4 above the floor, jump 2.5.
- Tell: none.

### 1-4 Two Plates?
**2026-12-29 (two visible exits, livelier rooms; revised after review the same day):** door `A` now opens onto a roofed tunnel with exit 1 (`X`, x 26, y 1-2) at its end; the tunnel's roof continues the wall above the door as a gallery (x 22-28, top 5). Exit 2 (`O`, x 17, y 7-8) stands on a shelf (x 17-19, top 7) that hangs from the ceiling on a stalk (x 15-16) over the door approach, so the two exits are 9 columns and 6 rows apart (two places, not one corner). Route A (echo on `a`) walks through the tunnel to exit 1; route B (stack of 2 at the door, or one echo frozen mid-air there) climbs onto the gallery and jumps up-left onto the shelf to exit 2. The ceiling is 2 rows higher (11 rows), with a big block over `b`'s alcove, the shelf and a tall bay over the gallery. The lie, the tell, the plates, the believer path and the minimum echoes are unchanged.

First lie. The narrator says the door needs two plates; door `A` is linked to plate `a` only (`A = a`). Plate `b` (on the 2-tile ledge, far left, x 1 against the alcove's back wall) looks the same and is linked to nothing. The parser warns `plate 'b' is not linked to any door`: expected. Layout: spawn x 8, `a` x 13, door `A` x 22 (y 1-3); the wall above it (y 4, top 5) runs right as the tunnel roof / gallery to the right wall. Shape: ceiling bottom 10; `b`'s ledge (x 1-4, top 3) is an alcove under a block hanging from the ceiling (x 0-5, bottom 6), so `b` reads as "the other station"; the shelf and its stalk replace the old beam. Nothing new to stand on besides the shelf; a full jump on `b`'s ledge bumps the alcove block (head 6.5 > 6), harmless; B's run-up under the shelf is on the floor, its running jump at the stack heads 4.5 < 6, the stack jump (x 21-24) is clear of the shelf (right edge x 20), and the gallery-to-shelf jump is in the open bay. No floor bumps (one within 4 tiles of `A` would let one echo do B). Decor (at least 4 tiles above a standable top under it where possible, or beside it): a pipe run along the ceiling from the alcove block to the stalk (x 6-14, y 9); a vent (x 10-11, y 6); a window strip high in the bay over the gallery (x 23-25, y 9). No sign (under the shelf it sat on B's run-up; over it there is no room). Nothing in the tunnel (its roof is only 3 above the floor) or on the gallery. Nothing runs between a plate and a door, nothing marks `a` or `b`; no crates (a crate by the door would read as B's step). Zone `Z` (x 3-4, y 3-4) on `b`'s ledge: a narrator line the first time the player climbs up to `b`. No hint in this room.

Exclusive: the tunnel (x 23-26, y 1-3) is closed by its roof and the right wall, so its only way in is door `A`, open only while `a` is held. B spends its echoes as steps at the door, so nothing holds `a`: from the gallery there is no way down into the tunnel. A's echo holds `a`, 9 tiles from the door; its head is A's best step (2 + 2.5 = 4.5 < 5), so the gallery (5) and the shelf (7) are out of reach, and inside the tunnel the roof keeps every jump low.

**A (skeptic, 1 echo) -> exit 1:**
1. Loop 1: run right 5 tiles onto `a` (under 1 s). `A` opens while you stand on it. Press R.
2. Loop 2: echo 1 holds `a`; run right 13 tiles through `A` along the tunnel to exit 1 (x 26).

**B (climb over the door, a stack of 2 echoes, no plate) -> exit 2:**
1. Loop 1: run right against door `A` (x 21, about 2 s). Press R.
2. Loop 2: run to the door; echo 1 freezes there. Jump onto its head (feet 2), press R. Echo 2 stands on echo 1.
3. Loop 3: get onto echo 2's head (feet 3) once it stands on echo 1 (about 3 s). Either jump works: run right with the echoes into the stack and jump straight up from the floor inside it, or wait a little left of the door and take a running jump right at the stack (the door stops you right above it). Full-jump right onto the gallery (3 + 2.5 = 5.5 > 5), run back to its left end (x 22) and full-jump left up onto the shelf (5 + 2.5 = 7.5 > 7), walk left into exit 2.

**B with one echo (accepted, lead 2026-12-29):** loop 1, a short hop at the door (x 21) and R near its top: the echo freezes in the air, head about 2.8-3.4. Loop 2: jump onto its head from the floor (reach 3.5), full-jump onto the gallery (5.7-5.9 > 5), then the shelf as above. Still B's route (steps at the door, nothing on `a`), so exit 1 stays out of reach.

On the way to the door everyone runs over plate `a`: the door blinks open for a moment (the tell), and echo 1 crossing `a` in loop 2 catches the lie. B never relies on a plate.

Believer (2 echoes, the wasted one shows as 2/2 on the HUD) -> exit 1:
1. Loop 1: echo on `a` (or `b`).
2. Loop 2: echo on the other plate. `b` is against the alcove's back wall (x 1): climbing up and holding Left until the wall stops you puts you on it (QA round 6: at x 2 the wall stop was off the plate and R wasted an echo).
3. Loop 3: walk through to exit 1.

- Minimum echoes: 1 (A, exit 1); exit 2 needs 2 as a stack, or 1 frozen mid-air. Solo is impossible: `a` is 9 tiles from `A`; the wall over `A` is 4 tiles above the floor. B with one standing echo reaches 4.5 < 5.
- Tell: `A` opens the moment **one** body (you in loop 1, or echo 1 in loop 2) stands on `a` while `b` is empty. An echo alone on `b` never opens `A`.
- Layout: `a` is on the natural path (just right of the spawn, toward the door). `b` is off to the side, so most players test `a` first and see the tell before they spend a second echo. A player who goes to `b` first sees no change, which seems to confirm the lie; they still finish with 2 echoes.
- Tests: `RoomSolutionTests.Room_1_4_IntendedSolution_CatchesTheLie_AndCompletes` (A, exit `X`), `RoomSecondSolutionTests.Room_1_4_B_StackTwoEchoesAtTheDoor_ClimbOverIt` (B, exit `O`), `RoomSecondSolutionTests.Room_1_4_B_OneMidAirEcho_ReachesO`, `StackStraightJumpTests.Room_1_4_B_StraightJumpFromInsideTheStack_LandsOnTheTopHead`, `RoomSolutionTests.Room_1_4_Believer_HoldingLeftIntoTheAlcoveWall_StandsOnB_AndStillCompletes` (the believer path end to end, exit `X`); exclusivity: `RoomSolutionTests.Room_1_4_A_Plan_CannotReachExit2OnTheShelf`, `RoomSecondSolutionTests.Room_1_4_B_Plan_CannotReachExit1InTheTunnel`; not too easy: `RoomNotTooEasyTests.Room_1_4_Solo_CannotGetOverTheDoor`, `Room_1_4_OneStandingEcho_CannotGetOverTheDoor`.

## Chapter 2 — "Interface"

| Room | Title | Size | Loop | Max echoes | Min echoes | Lie |
|---|---|---|---|---|---|---|
| 2-1 | Striped Floor | 32 × 11 | 15 s | 1 | 1 | "The striped floor kills on contact." (false) |
| 2-3 | Exit, Trust Me | 32 × 13 | 15 s | 3 | 1 | the prominent EXIT is fake (interface lie) |

Hazards: 2-1 striped floor `s` `lethal=false`, ceiling spikes `^` (x 8-17) `lethal=true`. 2-3 spike pit under the shuttle `^` `lethal=true` (real, never mentioned).

### 2-1 Striped Floor
**2026-12-29 (two visible exits, livelier rooms):** the upper-left ledge now carries exit 2 (`O`, x 1-2, y 6-8) in a tall niche; exit 1 (`X`, x 28-29, y 1-3) stays bottom right behind the pillar. They sit in opposite corners. Route A (echo on the stripes) still climbs the pillar to exit 1. Route B (step echo, platform) now jumps from the platform's left end up to the ledge and exit 2. The platform is shortened (x 7-9 <-> x 11-13, 1 tile/s) so a rider can no longer reach the pillar, and the spikes moved 1 right (x 8-17) so the jump from the platform's left end clears them. This real upper exit supersedes open question Q24. The ceiling is 2 rows higher, so the room has three different ceilings: the tall niche, the low spiked block and the tall bay over the pillar. The lie, the tell, the hazards' lethality and the loop are unchanged; the echo limit went from 3 to 1 (see below).

The narrator says the striped floor kills on contact; it doesn't. The ceiling spikes, which the narrator never mentions, are real. Layout after the concept (`docs/concept/concept-gameplay-2-1.html`): upper-left ledge (x 1-4, top 6) with exit 2 under a tall niche (open to y 9); spike strip (x 8-17, y 7) under a low ceiling block (x 5-17, bottom 8); moving platform `=` (3 wide, top 4) that starts at x 11-13, moves left 4 tiles to x 7-9 (reached at 4 s) and back at 8 s (period 8 s, linear); striped floor in the bottom row (x 11-18) between the left floor and a 3-tile pillar/right ledge (x 19-25, top 4); exit 1 bottom right (x 28-29) under a hood (x 27-31, bottom 7).

**Echo limit 1 (was 3; review 2026-12-29):** with 2 echoes, a second echo frozen mid-air over the 5-tile gap between the platform and the pillar (x 14-18) bridged it, so each route reached the other exit (B -> exit 1 without ever touching the stripes, A -> exit 2). Each route needs exactly 1 echo and any cross-route needs 2 (its own step plus a bridge), so the limit is now 1. A wasted echo is cleared with C; the narrator's loop-limit line now plays after the first echo, which fits the room.

Exclusive (checked against the full echo budget, including an echo frozen mid-air): the pillar's only climbable face is at x 18 on the stripes; the ledge is reachable from the platform's left end, or from B's own echo at x 5 frozen mid-air (head about 3.6 + 2.64 = 6.2 > 6); both are on B's side, so both lead only to exit 2. The platform's right edge (x 14) is 5 tiles from the pillar; a full jump from it hits the spikes and a low hop falls short, so B (its one echo is the step at x 5) can't reach exit 1. A's echo stands at the pillar foot; from the pillar top (feet 4) the platform's right end is 5 tiles away under the spikes, so A can't reach exit 2. Bridging the gap needs a second echo, which the limit forbids. (A full jump peaks at about 2.64. A standing echo at x 5 gives 4.64 < 6, so the intended B uses the platform; one echo frozen mid-air at x 5 reaches the ledge without it: same exit, same one echo, accepted.)

**A (skeptic: test the stripes, 1 echo) -> exit 1:**
1. Loop 1: run right 16 tiles across the stripes to the foot of the pillar (x 18, about 2.7 s). Stand against it and press R. Echo 1 ends on the stripes.
2. Loop 2: follow echo 1; it crosses the stripes, does not die and freezes at the pillar. Jump onto its head, full-jump onto the pillar (1 + 1 + 2.64 = 4.64 > 4). Run right, drop, enter exit 1. About 5 s.

**B (believer: never touch the stripes, 1 echo) -> exit 2:**
1. Loop 1: run right to x 5 (left floor, just right of the upper-left ledge). Press R (after 0.5 s).
2. Loop 2: run to x 5, jump onto echo 1's head (feet 2) and wait. At about 3.5-4 s the platform reaches its left end (x 7-9): full-jump right onto it (4.64 > 4). Run to its left edge (x 7) and full-jump left into the niche onto the ledge (4 + 2.64 = 6.64 > 6; head 7.64 under the block, moving away from the spikes). Walk left into exit 2. About 5 s. A full jump from the platform further right than about x 8.5 hits the spikes.

- Minimum echoes: 1 (A or B; each exit needs 1). Solo is impossible: the pillar and the platform are 3 tiles above the floor, the ledge 5; jumping over 8 striped tiles is impossible (reach about 4.7).
- Tell: echo 1 walks over the stripes and does not dissolve (no X marker). B never touches the stripes, so it catches nothing (a test it skips gives no credit, Q30).
- The real danger: the ceiling spikes. B boards the platform right under them, so a believer who jumps there dies (and hears the narrator's "The ceiling? I did not mention the ceiling.").
- One chance per loop on B: the platform is at its left end only at 4 s (and 12 s).
- maxEchoes 1: exactly what each route needs (see above).
- Movement needed: full jump above 2.05 (so a full jump from the platform hits the spikes) and below 3 (pillar).
- Shape (2026-12-29): ceiling bottom 10; tall niche over the ledge (x 1-4), low spiked block (x 5-17, bottom 8), tall bay over the pillar (x 18-26), hood over exit 1 (x 27-31, bottom 7). All hang from the ceiling. No raised floor on the left (2 high within about 4 tiles of the platform's path makes the room solo). The spike strip stays one unbroken run (x 8-17). Decor (at least 4 tiles above a standable top under it where possible, never at a ledge's height, or beside it): a pipe run along the top of the right bay (x 22-26, y 9); a window in the right bay (x 19-21, y 8-9) and a cable hanging from the pipe (x 24, y 8), both 4 above the pillar; a sign under the hood over exit 1 (x 29-30, y 6). No vent under the upper-left ledge (it read as a thicker ledge), no sign in the niche (only 3 above the ledge). Nothing over the stripes or the spikes; no crate. The ceiling lamp is placed by the game. No hint.
- Zone `Z` (x 11-18, y 2), the row above the stripes (a zone can't share a tile with them): fires the first time the player steps onto the stripes (walking flat touches it) or hops over them; B never does.
- Zone `Y` (x 7-13, y 5), the row a platform rider's head touches, along the platform's whole path: fires the first time the player boards the platform (B); never reachable without the platform or an echo (a floor jump's head reaches about 4.64). For a narrator line that misdirects to the stripes. Both zones are checked with real physics in `Tests/PlayMode/Rooms/Room2_1ZoneTests.cs`.
- Tests: `RoomSolutionTests.Room_2_1_IntendedSolution_CatchesTheLie_AndCompletes` (A, exit `X`), `RoomSecondSolutionTests.Room_2_1_B_FromThePlatformsLeftEnd_ToTheUpperLeftLedge` (B, exit `O`); exclusivity: `RoomNotTooEasyTests.Room_2_1_A_Plan_CannotReachExit2OnTheLedge` (from the pillar top toward the platform's right end, every hop length), `RoomNotTooEasyTests.Room_2_1_B_Plan_CannotReachExit1BehindThePillar` (from the platform's right edge toward the pillar, every hop length), `RoomNotTooEasyTests.Room_2_1_B_Plan_MidAirBridgeEcho_IsNotMade_CannotReachExit1`, `Room_2_1_A_Plan_MidAirBridgeEcho_IsNotMade_CannotReachExit2`; not too easy: `RoomNotTooEasyTests.Room_2_1_Solo_CannotBoardThePlatform_OrClimbThePillar`, `Room_2_1_StepEchoWithoutThePlatform_DoesNotReachTheLedge`; spikes: `RoomSolutionTests.Room_2_1_Believer_StandingOnThePlatformIsSafe_AFullJumpIntoTheSpikesKills`.

### 2-3 Exit, Trust Me
**2026-12-29 (two visible exits, livelier rooms):** the pocket behind door `D` now has a roof: a solid block (x 1-3, y 4-7, top 8, level with wall x 4). Exit 1 (`X`, x 1-2, y 8-10) stands on top of it and is reached only by route A (the lift); exit 2 (`O`, x 1-2, y 1-3) is in the pocket and is reached only through `D` (route B, and route C, kept per Ece Q37). The fake EXIT stays the third, false exit (its light is dark). One row is added at the top (13 rows) for headroom over exit 1, plus a pipe run along the ceiling with the cables hanging from it and the same sign beside each top exit (real and fake alike). The lie, the tell, the hazards, the climb, echo limits and the loop are unchanged.

Exclusive (checked against the full budget, 3 echoes, including echoes frozen mid-air): each exit is tied to one mechanism. Exit 2 is enclosed (block, wall x 4, door `D`); the only way in is `D`, open only while a body is on `a` (or in the doorway after it opened). Exit 1 is on the block (top 8); the only way up is the lift (lowest top 4: 3 above the floor; from step 1 a jump falls about 1.3 short), so it needs an echo as a step to the lift (standing, or frozen mid-air low enough to climb), or a tower of echoes against the wall. Neither mechanism helps with the other exit: the lift never opens `D`, and plate `a`, the climb and the upper ledge are 18+ tiles from the lift. A spare echo can only add the other route's own mechanism, never a shortcut, so the limit stays 3 (the believer's wasted echo plus a spare).

**Earlier (2026-12-28), what changed and why it is more fun:** this room was rebuilt and is the biggest change of the night. The flat right half became a climb: a step, a pit of real spikes with a small sliding platform you must time, a second step, then the ledge with plate `a` and the fake exit. Reaching the lie now takes a little skill and nerve, and the danger there is honest. The lift is 2 wide, and a rail on the back wall marks a comfortable spot to leave the step echo. A zone just past the plate lets the narrator speak as the player heads for the fake exit. The room's purpose, its lie and its solutions are all kept.

A prominent EXIT `E` on the upper ledge (x 27-28, y 7-9) is a `fake-exit`: whoever enters it vanishes; for the player the loop ends without completing the room. Exit 2 `O` is in a roofed pocket at the far left (x 1-2), exit 1 `X` on the block above it; both are behind a vertical lift `=` (x 5-6, 2 wide so the step echo has room): top 8 at the start, top 4 at t = 4 s and 12 s (period 8 s). Wall x 4 (top 8) and the block x 1-3 (top 8) close the pocket; the wall's bottom 3 tiles are door `D`. Plate `a` lies on the ledge's first tile (x 24), 3 tiles before the fake EXIT; `D = a`.

The climb to the fake EXIT (rebuilt 2026-12-28, "rooms feel flat"; revised after review): step 1 (x 13-15, top 3), a 3-wide pit of real spikes `^` (x 16-18, `lethal=true`, never mentioned) with the shuttle `~` in it (2 wide, top 3, `move=-1,0 period=4`: x 17-18 touching step 2 at 0, 4, 8, 12 s; x 16-17 touching step 1 at 2, 6, 10, 14 s; 0.5 tile/s), step 2 (x 19-23, top 5), the ledge (x 24-30, top 7). The shuttle always covers x 17, so the gap to either step is never more than 1 tile: a small hop always works, and a walk works whenever the gap is under 0.8 (the body is 0.8 wide). Every jump of the climb is 2 up. Decor (at least 3, where possible 4, tiles above a standable top under it, or beside it): a short marker high above the step echo's spot by the lift (x 8, y 11; a tall rail beside the lift read as a ladder), a vent high on the back wall (x 10-11, y 9), a pipe run along the ceiling (x 12-23, y 11) with two cables hanging from it over step 1 (x 14, y 7-10) and step 2 (x 21, y 9-10, 4 above step 2), never over a gap, and the same sign high beside each top exit: exit 1 (x 3, y 11) and the fake EXIT (x 29, y 10), each one tile right of its exit and one row above its top. Decor is neutral about the lie: the real top exit and the fake one get the same sign; none in the pocket (its roof is 3 above its floor). No crates (near the lift or the steps one would read as a step). Zone `Z` (x 26, y 7-8) between `a` and the EXIT, for a narrator line when the player walks on toward the EXIT; it starts 1 tile right of `a`, so standing anywhere on `a` never fires it. No zone under the lift: at an on-echo head height (y 3) a rider landing on the lift at its low point touches it too, one row lower anyone on the floor does; the marker over x 8 marks the stop instead.

**A (the lift, 1 echo) -> exit 1:**
1. Loop 1: run left under the marker by the lift (x 8, about 0.7 s). Wait until at least 0.5 s (minimum loop), press R. Echo 1 ends there. Working range: echo centre x 7.6-9.8; standing under the marker (x 8-9) is in the middle. Left of about 7.5 the player on its head touches the lift's underside at the low point; right of 9.8 the standing full jump (2.54 tiles to top 4) falls short. Press Left with the jump: Left pressed 0.3 s later reaches only about 0.7 tiles. Tested at 7.6, 8.1, 8.5, 9.5, 9.8.
2. Loop 2: jump onto echo 1's head (feet at 2). At about 3.7-4.3 s the lift is at its low point (top 4): full-jump left onto it (4.64 > 4). Ride it up (top 8 at 8 s; from top ≥ 6 a full jump also works), walk left onto wall x 4 and the block, enter exit 1 (`X`). About 9-10 s.

**B (the plate by the fake EXIT, 1 echo) -> exit 2:**
1. Loop 1: hop onto step 1 (about 0.5 s), onto the shuttle (it touches step 1 at 2 s), hop onto step 2 (the shuttle touches it at 4 s), onto the ledge, onto plate `a` (about 5 s). Press R.
2. Loop 2: echo 1 repeats the climb onto `a` (about 5 s): `D` opens. Run left along the floor to `D` (about 1.5 s), wait, go through into the pocket, enter exit 2 (`O`). About 6 s.

**Route C (the believer's echo opens the door, 1 echo) -> exit 2:** possible before the rebuild too; kept (Ece, Q37).
1. Loop 1: climb and walk on over plate `a` into the fake EXIT (about 5.5 s): the loop ends, echo 1 is made.
2. Loop 2: run left to `D` and keep pressing left. Echo 1 crosses `a` on its way to the EXIT (about 5 s): `D` opens for about 0.3 s, you step into the doorway, and an open door stays open while a body is in it. Go through, enter exit 2 (`O`, about 5.5 s). The room completes before echo 1 reaches the EXIT, so the lie is not caught on this route.

- Minimum echoes: 1. Solo is impossible: the lift's lowest top is 3 tiles above the floor; the wall is 7; step 1's left end (x 13, top 3) is 6 tiles from the lift's right edge (x 7), and a full jump left from it (even coyote-timed, at either low point) falls about 1.3 tiles short (guarded by `RoomNotTooEasyTests.Room_2_3_Solo_Step1ToLift_FallsShort`); `D` is open only while `a` is held (it shuts the moment the player steps off), 20 tiles, a 6-tile drop and the spike pit away.
- Tell: the player entering `E` vanishes and the room does not complete. In the next loop that echo climbs and dissolves in the doorway (X marker), still no completion. B leads the player right next to `E`: a natural moment to test it.
- Believer path: loop 1 to the fake EXIT uses 1 echo. That echo crosses plate `a`, so `D` opens for a moment in every later loop: a player waiting at `D` gets through (route C); otherwise A or B (2 of 3).
- The way down is safe (jump about 2.64, run 6 tiles/s): running off the ledge lands on step 2 about 1.5 tiles out; a full jump left from anywhere on the ledge comes down to top 5 4.1-4.5 tiles further left, at x ≥ 19.1, on step 2 (5 wide for this). Running off step 2 lands on the shuttle (it always covers x 17); a full jump left from the left end of step 2 lands on step 1 (x 14.1-15.4), from further right it can land in the gap beside the shuttle (fair: the spikes are in view). Only a jump that lands at top 3 exactly in a gap next to the shuttle (at most 0.2 tiles wide) falls in.
- Timing (A): the second low point (12 s) reaches the top at 16 s, after the loop ends; a missed 4 s window costs a loop.
- Don't stand the step echo under the lift (x 5-6, echo centre < 7.6): at the low point the lift's bottom is at 3, exactly the head height of a player standing on the echo. The lift is 2 wide (2026-12-28, QA) so that a stop right under its old right edge (x 8.1) now works.
- Tests: `RoomSolutionTests.Room_2_3_*` (A and the believer, exit `X`), `RoomSecondSolutionTests.Room_2_3_B_*` and `Room_2_3_C_*` (route C; both exit `O`), `RoomNotTooEasyTests.Room_2_3_Solo_*` (plate a, step 1 to the lift); exclusivity: `RoomNotTooEasyTests.Room_2_3_A_Plan_CannotReachExit2InThePocket` (from the lift's top and wall x 4; door `D` shut), `Room_2_3_B_Plan_CannotReachExit1OnTheBlock` (best floor jump at the lift's low point; jump inside the open pocket); the climb is `SolutionTestBase.ClimbRoom2_3`.

## Chapter 3 — "Memory"

| Room | Title | Size | Loop | Max echoes | Min echoes | Lie |
|---|---|---|---|---|---|---|
| 3-1 | The Crash | 32 × 14 | 15 s | 3 | 1 | "Touch CLOSE GAME. It is the only way out now." / "Do not touch the error." (both false) |
| 3-2 | Forged | 32 × 12 | 15 s | 2 | 2 | "Every echo does exactly what you did." (false: echo 1 is forged) |
| 3-4 | Do Nothing | 48 × 18 | 15 s countdown (no loop) | 0 | 0 | none counted (Q17); story lie "There is no other way out." |

No hazards in 3-1, 3-2 or 3-4, so there is no lethality to set.

### 3-1 The Crash
**Tonight (2026-12-28), what changed and why it is more fun:** this is dressing plus two narrator zones; geometry and routes are unchanged, because every height in this room is load-bearing. One faint ghost window sits low on the back wall, far from the dialog, so nothing near the jumps could pass for a platform. Zone `Z` lets the narrator react the moment someone stands on the error (`[Narrator_3_1]`). Zone `Y` rewards the player who goes around the error (`[Narrator_3_1]`). The dialog's glitch flicker and jolt are handled by code, not by the level.

The fake dialog (15 × 5, x 9-23, y 3-7, after `docs/concept/concept-crash.html`) floats 2 tiles above the floor. Its bottom edge holds REPORT (x 15-17) and CLOSE GAME (x 19-22); the interior is closed, so the buttons can only be touched from below. Right side: step x 26-27 (top 3), pillar x 28-30 (top 5), ledge x 24-26 (top 7) next to the title bar, and a high shelf x 29-30 (top 10) against the right wall with exit 2 (`O`, x 30). Upper-left exit ledge x 1-7 (top 11) with exit 1 (`X`). Each exit belongs to one route (DECISIONS 2026-12-29): A -> `X`, B -> `O`.

Shared route: run right under the dialog without jumping (about 3.8 s to x 25). Step (2 up), pillar (2 up), jump left to the ledge (2 up, 1-tile gap).

**A (stand on the error, 1 echo):**
1. Loop 1: route, step onto the title bar (1 up), run left to its left end (x 9, about 8 s). Press R: echo 1 stands on the error message.
2. Loop 2: same route; echo 1 freezes at the title bar's left end at about 8 s. Jump on its head (feet 9), full-jump left onto the exit ledge (11.5 > 11), enter exit 1 (`X`). About 10 s.

**B (around the error, 1 echo):**
1. Loop 1: route, walk to the ledge's right end (x 26, about 6 s). Press R.
2. Loop 2: same route; echo 1 freezes there. Jump on its head (feet 8), full-jump right onto the high shelf (10.5 > 10, 2-tile gap), walk right into exit 2 (`O`, x 30, at the shelf's right end so a head poking up beside the shelf can't touch it). About 7 s.

- Minimum echoes: 1. Solo is impossible: the exit ledge is 3 above the title bar; the shelf is 3 above the ledge and 5 tiles from the title bar's right end (a running jump reaches about 3.5 tiles at that height).
- Exclusive with the full budget (3 echoes, mid-air echoes included): exit 1 needs a step at the title bar's left end (an echo on the error); exit 2 needs a step near the ledge's right end. From the left floor a tower of 3 echoes (two frozen mid-air) reaches about 9.3 < 11. A spare echo only repeats one route's own step. Tested: route A's plan, then a running jump off the title bar's right end at the shelf; route B's plan, then a running jump off the title bar's left end at the exit-1 ledge (apex about 10.5 < 11); three jump lengths each.
- **CLOSE GAME rules: pending Q23.** Both solutions work under every answer: CLOSE GAME's top can never be stood on (closed interior), no solution jumps under it, and no solution echo touches it.
- Temptation: CLOSE GAME hangs over the obvious path to the right, and a full jump under it touches it (headroom 2). Walking under it is safe (head at 2, touch area from 2.95); a tap jump (0.8) also stays clear.
- Tells: touching CLOSE GAME only resets the room; echo 1 stands on the title bar unharmed (the error is solid and part of the room). B touches neither, so it catches nothing.
- Believer: touches CLOSE GAME; each touch of at least 0.5 s costs an echo (2 spare). Under Q23 (b) that echo resets the room again on replay: hold C.
- The shelf hangs over the pillar: from the pillar a full jump's head reaches 8.5, under the shelf (bottom 9), so A's jump to the ledge is unchanged.
- Dressing (2026-12-28): geometry and routes unchanged. Decor (livelier pass 2026-12-29): one big ghost window on the back wall (x 2-6, y 5-8, 4 above the floor), under the exit ledge and below A's jump to it; a pipe run along the ceiling (x 11-27, y 12: 4 above the title bar, 3 above an echo's head on it), starting right of A's jump to the exit ledge and ending left of the shelf. No signs (neither exit has 3 tiles of room above it, and beside an exit a sign would read as a ledge) and nothing near the dialog's sides or the title bar: in this room a frame near the jump paths could read as another platform. Zone `Z` (x 9-22, y 8), the row above the title bar: fires the first time the player walks onto the title bar (A, loop 1); B and the route under the dialog never touch it (checked with real physics). Zone `Y` (x 27-28, y 9), the air just right of the ledge's right end at the head height of a player on an echo there: fires for B, loop 2, standing on echo 1's head at the ledge's right end, and for every B player during the jump to the shelf; also for a full jump at the ledge's right end (a solo try at the shelf). Route A never fires it (lands at about x 25.9, jumps left; the pillar jump's head reaches 8.5); walking to the ledge's end without jumping does not fire it (probed with real physics). The dialog's glitch flicker and a 1 px jolt on touching CLOSE GAME are visual code, not level data. No hint.
- Height (Q35): 14 rows; 13 only by changing a route height (headroom 2 under the dialog, dialog 5 tall, title bar to exit ledge 3, 2-tall exits under the ceiling), e.g. a 4-tall dialog. Ece's call.

### 3-2 Forged
**2026-12-29 (two visible exits, livelier rooms):** two real exits that each belong to one route (DECISIONS 2026-12-29): exit 1 (`X`) on a raised upper-left floor, reached only by A (outwait the forgery); exit 2 (`O`) on a high shelf in a new shaft at the right, reached only by B (a frozen holder and a step). The block under the trapdoor is gone and the trapdoor is wider (10 tiles), so the old B (up through the open trapdoor) no longer works; B now goes around the forgery to the shelf. Two rows are added at the top. **maxEchoes 3 -> 2** (lead-approved): with 3, A's two loops plus a step echo by the shelf in loop 3 reached both exits with one plan. The lie, the tell, the forgery and the loop are unchanged.

**Earlier (2026-12-28), what changed and why it is more fun:** two 1-high bumps broke the flat corridor and the upper floor (the upper one is now the raised floor's step), a cable runs down over plate `a`, and a zone in front of door `A` lets the narrator speak when the player meets the closed door.

Lower corridor (floor top 1, ceiling 5): plate `a` at x 1 (against the left wall), spawn x 4, a 1-high bump x 18-19 (top 2), door `A` at x 26. Behind `A`: step x 28 (top 3), pillar x 29-30 (top 5), then 1 up over a 1-tile gap onto the upper floor's right end (x 27, top 6). The upper floor runs left over the trapdoor `T` (x 8-17, 10 wide; a door: `A = a` and `T = a`) to the raised floor (x 1-7, top 7) with exit 1 (`X`, x 2-3). Ceiling over the upper floor at 9 (headroom 3; 2 over the raised floor). Right of it the shaft (x 26-30) is open up to 11, with the shelf (x 29-30, top 9) and exit 2 (`O`) at x 30 only, so a head poking up beside the shelf can't touch it. The shelf hangs over the pillar (headroom 3); the climb from the pillar leaves it at once.

Jumps: a full jump peaks at about 2.64 (PlayerMotorTests 2.50-2.78); the highest echo frozen mid-air that a player can still climb onto is about 2.6 above the feet it was jumped from.

Forgery: `echo=1 at=2.5 action=step-off dx=2`. Echo 1 walks from `a` (x 1) to x 3 at 2.5 s (2 tiles, so it clears the plate even when the holder stood pressed against the wall): same floor height, no wall between. The player can't reach `A` before about 3.5 s, so `A` shuts in front of them (about 1 s early). An echo whose recording ended before 2.5 s is frozen and never steps off.

**A (outwait the forgery, 2 echoes) -> exit 1 (`X`):**
1. Loop 1: echo 1 (forged), e.g. the naive holder: on `a` from about 0.5 s to about 5 s, then a step right, R. Or any throwaway loop of at least 0.5 s: then echo 1 is never on `a`, the forgery is never shown, and A reaches exit 1 with the lie not caught (as on B).
2. Loop 2: stand on `a` from about 0.5 s to about 5 s, step right 1-2 tiles, R. Echo 2 is honest. Nothing is caught yet: in loop 2 only the player is on `a` when echo 1 steps off.
3. Loop 3: echo 1 leaves `a` at 2.5 s while echo 2 replays on it: **lie caught** (in loop 3). Run right, hop the corridor bump, reach `A` (about 3.5 s, open), climb onto the upper floor (about 4.5 s), run left. Echo 2 left `a` at about 5 s, so `T` is closed when you reach it (about 6 s). Cross it, hop up onto the raised floor (1 up), into exit 1. About 8 s.

**B (around the forgery, 2 echoes) -> exit 2 (`O`):**
1. Loop 1: run left onto `a` and press R at once (after 0.5 s). Echo 1's recording ends before 2.5 s: it is frozen on `a` and never steps off, so `A` and `T` stay open all loop.
2. Loop 2: run right through `A`, climb onto the upper floor, stand at its right end (x 27), press R. Echo 2 is the step.
3. Loop 3: the same; on echo 2's head (feet 7), full-jump right onto the shelf (7 + 2.64 = 9.64 > 9), walk right into exit 2. About 6 s.
The order is fixed (in loop 1 nobody holds `a`, so the step can't be recorded first). B dodges the forgery instead of exposing it: the lie is not caught.

- Holder release window (A): leave `a` at 5 s or later (at the earliest about 4.2 s; through `A`, an occupied door stays open) and before about 5.8 s (the player reaches `T`).
- Minimum echoes: 2 (A or B). Solo: `A` and `T` open only while `a` is held. One echo: a frozen holder leaves `T` open but 10 wide (a running jump covers about 4.5, less under the ceiling) and the shelf out of reach (6 + 2.64 = 8.64 < 9); a leaving holder is echo 1, whose forgery shuts `A`; any other single echo (a step, or a mid-air echo) leaves `A` and `T` shut and the corridor is a closed box.
- Exclusive with the full budget (2, mid-air echoes included): getting past `A` needs a body on `a` at about 3.5 s: echo 1 frozen there (then `T` is open all loop), or the forged echo 1 outwaited by an honest echo 2. Exit 1 needs `T` closed: across the open `T` a jump falls about 6 tiles short, and from below the best climb (a frozen holder plus a mid-air echo on the corridor floor under `T`'s left end, head about 3.6) reaches about 6.2 < 7, the raised floor's top. So exit 1 takes A's honest holder and both echoes. Exit 2 needs a step by the shelf, which takes the second echo, so the holder must be the frozen echo 1: B. A climb up through the open `T` from the corridor bump can reach the upper floor right of `T`: harmless, since an open `T` means `A` is open too. Tested: A's plan, then a running jump at the shelf; B's plan, then a running jump over the open `T`; the frozen holder plus the highest climbable mid-air echo under `T`; three jump lengths where it matters.
- Different order (A): `echo=1` always hits the first echo made (also after C), so it hits whatever the player records first. The naive holder is usually first (the plate is next to the spawn). A throwaway first echo dodges the forgery without catching it; the room is still solvable (2 echoes).
- Believer: re-records the holder thinking they mistimed. Without C the retry is echo 2 and works (caught by the rule). With C it is echo 1 again and fails the same way, until they notice the tell.
- maxEchoes 2: 2 needed, no spare (a wasted echo is cleared with C).
- Shape: the corridor bump (x 18-19, top 2; a jump from it hits the corridor ceiling, head 5.64 > 5), the raised upper-left floor (a 1-up hop before exit 1), the tall shaft with the shelf at the right.
- Decor (at least 3 tiles above a standable top under it, or beside it): a short cable from the corridor ceiling right over plate `a` (x 1, y 4), so the forged step-off happens where the eye already is. (The short pipe before `A` was removed on 2026-12-30: it read like a ledge.) Nothing on the upper floor (only 3 under its ceiling) or in the shaft (B's jump to the shelf). No hint.
- Zone `Z` (x 24-25, y 1-2), the corridor floor in front of `A`: fires the first time the player reaches `A`. Almost always `A` is closed then (no holder yet, or the forged holder's loop); only a first visit with a holder already on `a` passes through it open.

### 3-4 Do Nothing
**Tonight (2026-12-28), what changed and why it is more fun:** there is no level change; the geometry is untouched on purpose. The change is juice, all visual and with no effect on timing. Each of the last five countdown digits pops briefly. When the cracked wall opens, specks shake loose and the screen gives a 2 px shake. Past the wall, faint footprints appear behind the player every tile walked. The waiting figures stay perfectly still, because any idle motion could read as them disobeying. The room keeps its quiet weight, but obeying and breaking out each now get a moment you can feel.

The final room (spec 5.1, LEVEL_FORMAT 6.2). The screen shows x 0-31: floor top 4, left wall x 0 (top 10), the cracked wall `%` at x 29-30 (y 4-9, top 10) on the right, as in `docs/concept/concept-final.html`. Spawn x 16 (the concept's "YOU"); four waiting echo figures (drawn by the game) at x 4.5-13.5. Off-camera beyond the wall: column 31 open, then the corridor x 32-46 (3 tall, ceiling y 7, end wall x 47) with the invisible end `X` at x 46.

The narrator says "THIS TIME, DO NOTHING. JUST WAIT." (top of the screen, the 15 s countdown under it). Two ways to finish, already (the two endings):
- **Obey:** do nothing for 15 s. The player turns into a faint echo, echoes fill the screen (about 390 figures over 8 s), "You stayed. Someone else will use you.", credits, summary.
- **Disobey:** move (`Scripts/Ending/FinalChoice.cs`: move or jump input, or the player more than 0.05 tiles from where it stood). The narrator's text glitches and then it is gone, the wall becomes passable, the camera follows. Walk right through the wall and the white corridor (about 5 s) to its end: "You chose.", credits, summary.

- Minimum echoes: 0 (`maxEchoes: 0`; no loop runs here, R and C do nothing).
- Cheese checks: walls 6 tall (jump 2.5); from column 31 the corridor ceiling top (8) is out of reach (feet at most 6.5).
- Tell: the crack and the light leaking through it; the narrator's "There is no other way out." is the (uncounted) lie.

## Requirements on the game (from these rooms)
- Plates must look the same whether linked or not, and show the pressed state the same way. No wires, colours or icons that show which plate drives which door; otherwise 1-4's lie is visible without testing.
- 1-1 uses `maxEchoes: 0`. The HUD should handle 0 (e.g. hide the echo counter or show 0/0).
- Striped floor and spikes must look the same whatever their `lethal` flag (1-1, 2-1). All exits share one frame so the fake still fools a first-time player (2-3), with one small honest tell (DECISIONS 2026-12-29): a light above real exits, off on the fake. Every room except 1-1 and 1-2 has two real exits.
- 2-1: a player or echo standing on a moving platform must ride it (carried horizontally). 2-3: the lift carries the rider up; a body under it at the low point must not be crushed or pushed into the floor.
- 3-1: the dialog is drawn from its `dialog`/button cells; the closed interior shows the error text. CLOSE GAME is only reachable from below here.
- 3-2: a door used horizontally (trapdoor `T`, 6 × 1 in a floor) must work: solid floor while closed, open (gone) while `a` is held, and look the same as door `A`.
