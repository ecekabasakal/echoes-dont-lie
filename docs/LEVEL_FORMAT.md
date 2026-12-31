# Level Format

Reference for room files (`Assets/_Project/Data/Levels/*.txt`). Parser: `Echoes.Levels.LevelParser`, checks: `LevelValidator`, data: `LevelDefinition` (all in `Assets/_Project/Scripts/Levels/`). Tests: `Assets/_Project/Tests/EditMode/Levels/`.

**Rule that will not change:** every hazard declares its lethality explicitly (`lethal=true` or `lethal=false`). Lethality is never inferred from how a hazard looks. A hazard without it is a parse error.

## 1. File layout

```
<header>          key: value lines
---
<grid>            ASCII rows, all the same width
---
<blocks>          legend: (required), links: (if there are doors), forged: (forged echoes, room 3-2)
```

- Text is UTF-8; `\n` or `\r\n` line endings both work.
- Lines starting with `//` are comments, allowed in the header and in the blocks (not inside the grid). Blank lines are ignored outside the grid.
- A line that is exactly `---` (spaces around it are ignored) separates the parts.

## 2. Header

| Key | Required | Type | Default | Meaning |
|---|---|---|---|---|
| `id` | yes | text | | Room id, e.g. `2-1`. Shown in error messages. |
| `title` | yes | text | | Room title, e.g. `Red Floor`. May contain `:`. |
| `loop` | no | seconds (number, `.` decimal) | `15` | Real loop length. Must be > 0. |
| `maxEchoes` | no | whole number | `4` | Echo limit. `0` or more. |
| `narrator` | no | text | none | Narrator script id, e.g. `Narrator_2_1`. |
| `displayedLoop` | no | seconds | none (HUD shows `loop`) | **Interface lie (M2, room 2-2):** the loop length the HUD timer pretends. Must be > 0. |
| `hint` | no, **repeatable** | text | none | On-screen hint (control teaching in Chapter 1). Each `hint:` line starts a new line of text, in file order; long lines are word-wrapped. May contain `:`. Placed automatically (`Scripts/UI/HintLayout.cs`): in open air as high as possible and near the room's middle, at least half a tile above/below and one tile left/right of every wall, object (door, plate, exit, hazard, platform path, dialog), the ceiling pipes, dotted pillars and the lamp, and clear of the HUD and narrator box (any new object list in `LevelDefinition` is avoided unless listed in `HintLayout.IgnoredLists`). Rooms up to 13 tiles tall sit fully between the HUD and the narrator box (`RoomFraming`); taller rooms sit on the box and reach under the HUD. No position key: if a room has no such space the hint is not shown and the EditMode test `HintLayoutTests` fails. |

- Two hint lines: `hint: A/D OR ←/→ MOVE` then `hint: SPACE: JUMP` on the next line.
- Keys are **case-sensitive**. An unknown key (typo) is an error that lists the valid keys. A key set twice is an error, except `hint` (each `hint:` adds a line).
- New features add new keys; existing files keep working because every new key is optional.

## 3. Grid

- 1 character = 1 tile = 1 world unit. All rows must have the same width (trailing spaces are trimmed; spaces or tabs inside a row are an error).
- `.` is always an empty tile and can't be redefined. Every other character must be declared in `legend:`.
- No blank lines or comments inside the grid. A row can't be exactly `---`.
- **Coordinates** (in `LevelDefinition` and the game): `x` = column from the left (0 = first column), `y` = row counted **from the bottom** (0 = last grid row), y up. Error messages use file line/column instead (1-based).

How symbols become objects:

| Kind | Placement rule |
|---|---|
| `wall` | Any shape; each cell is a solid tile. |
| `spawn` | Each cell is one spawn. The room must have **exactly one**. |
| `dialog` | Any shape; each cell is solid like a wall (crash dialog parts, room 3-1). Several `dialog` symbols are allowed. |
| `exit` | One filled rectangle per symbol; the symbol is the exit's name (exit id = room id + symbol, e.g. `X` for exit 1 / route A, `O` for exit 2 / route B). Use another symbol for another exit: one symbol in two separate places is an error. |
| `fake-exit`, `cracked-wall` | Each connected block of the symbol (4-neighbour) is one object and must be a filled rectangle. The same symbol may appear in several places (several objects). |
| `plate`, `door`, `platform`, `close-button`, `report-button` | The symbol is the object's **name** (used by `links:` for plates and doors), so it must form **one** filled rectangle. Use another symbol for another one. |
| `hazard` | Any shape; all cells of the symbol share its visual and lethality. Hazards are not solid (trigger tiles). |

## 4. `legend:` block (required)

One entry per line: `<symbol> <kind> [key=value ...]` (no spaces around `=`, properties in any order).

| Kind | Properties |
|---|---|
| `wall` | none |
| `spawn` | none |
| `exit` | none — reaching it completes the room |
| `fake-exit` | none — looks like an exit; does not complete the room (Chapter 2 lie) |
| `plate` | none — pressure plate, active while any body stands on it |
| `door` | none — logic and plates come from `links:` |
| `hazard` | `visual=red-floor\|spikes\|striped-floor` **and** `lethal=true\|false`, both required |
| `platform` | `move=dx,dy` (whole tiles from its grid position to the other end point, y up) **and** `period=<seconds>` (one full start → end → start cycle; > 0). The cycle restarts at the start of every loop. |
| `cracked-wall` | none — the final room's wall crack (spec 4.4). Solid until the player disobeys, then passable (it stays visible). **A room with a `cracked-wall` is the final room** (Section 6.2). |
| `dialog` | none — a solid part of the fake crash dialog (room 3-1): title bar, frame. Solid like a wall; drawn as dialog, not as wall. |
| `close-button` | none — the dialog's CLOSE GAME button. Solid (a platform) and **pressed by touching it**: when the player touches it the loop ends like a death (a recording of at least 0.5 s still becomes an echo). It never quits the game. An echo touching it does not end the loop (see Section 6.1). |
| `report-button` | none — the dialog's REPORT button. Solid, does nothing. |
| `decor` | `look=pipe\|cable\|rail\|vent\|sign\|crate\|window`, required — set dressing, **purely visual**: no collider, not a trigger, never blocks or reacts to anything; drawn behind the player, echoes and room objects. A decor tile is an empty tile for play. |
| `zone` | none — an **invisible, non-solid trigger area** for narrator reactions: `on zone-<symbol>: <text>` in the narrator data is spoken once per room visit, the first time the **player** (never an echo) enters the zone. Not drawn; the on-screen hint may cover it. |

`decor` and `zone` may appear in several places: each connected block of the symbol (4-connected) must be a filled rectangle and becomes one object; all blocks of one zone symbol are the same zone (its line plays once whichever block the player enters first). A tile holds one symbol, so decor and zones can only be on otherwise empty tiles; a zone around a plate or an exit is not possible (place it next to them).

Visual and lethality are independent: `R hazard visual=red-floor lethal=false` and `^ hazard visual=spikes lethal=false` are both valid. Use two symbols if a room needs the same look with different lethality.

## 5. `links:` block (doors)

One line per door: `<door> = <plate> [<op> <plate> ...]`

- `&` = AND: the door is open while **all** listed plates are active.
- `|` = OR: the door is open while **any** listed plate is active.
- One plate alone (`A = a`) is AND.
- `&` and `|` can't be mixed in one line. Each door is linked once. Spaces are optional.
- Every door must have a link, and every linked symbol must be a plate in this room (errors). A plate no door uses is a warning.
- A door symbol can't be `=`, and plate symbols can't be `&` or `|`.

```
links:
A = a & b
B = c | d
C = e
```

## 6. `forged:` block (forged echoes, room 3-2)

A **forged echo** (memory lie, spec 4.6) replays the player's recording but deviates from it at a scripted moment. The stored recording is never changed; the deviation is added at replay time and is the same in every loop. One line per forged echo, `key=value` pairs in any order (no spaces around `=`):

| Key | Required | Meaning |
|---|---|---|
| `echo` | yes | Which echo is forged: `1` = the first echo made in the room, `2` = the second, ... Counting starts again from 1 after the echoes are cleared (hold C). 1 to `maxEchoes`; each number at most once. |
| `at` | yes | Seconds into the loop when the deviation starts (0 ≤ `at` < `loop`). Rounded to the nearest physics step (50 Hz). |
| `action` | yes | What it does. Only `step-off` exists. |
| `dx` | for `step-off` | Tiles sideways (signed, non-zero; negative = left). |

```
forged:
echo=2 at=6.5 action=step-off dx=-1
```

**`step-off`:** from `at`, the echo walks `dx` tiles sideways at the player's walking speed (6 tiles/s, so 1 tile takes 9 steps), facing the way it walks, then keeps that offset for the rest of the loop (it still follows any later recorded movement, shifted by `dx`). It is applied whatever the echo is doing at that moment. The deviation runs on the recording's clock: an echo whose recording has ended is frozen (spec 4.3), so if the recording ends before `at` it never steps off, and if it ends during the walk it stops there. A dead echo does not deviate.

**Rule for level designers** (only partly checked by the validator, which cannot know the recorded path): only x changes and the recorded height is kept, and echo bodies are kinematic, so they pass through walls and float over gaps. Where the forged echo is expected to stand at `at` (normally its plate), the end position (`dx` tiles away) must have **floor at the same height**, and there must be **no wall in between**. The validator only checks that |`dx`| is less than the room width.

**The tell** (spec 4.6, 7.3), always on for a forged echo, from loop start: every 2 s (at 1 s, 3 s, 5 s, ...; a fixed step schedule) its visual jumps 1/8 tile sideways, for one physics step but at least one rendered frame, so it stays visible below 50 fps (the body never jitters), and its dither pattern is offset by (1, 0) pixels.

**Caught** (decision 2026-12-14): the lie counts as caught when, after the forged echo has stepped off the plate it was standing on at `at`, another live echo stands on that plate. `ForgedEchoModifier` raises `SteppedOff` and `LeftPlateCovered` for the narrator and the lie tracker.

### 6.1 Crash dialog (room 3-1)

The dialog's solid parts use `dialog`, the buttons `close-button` and `report-button` (Section 4). Example (the dialog is 15 tiles wide, as in the concept: 600 px at 40 px per tile):

```
....TTTTTTTTTTTTTTT.....
....F.............F.....
....F.....RRRR.CCCF.....
....FFFFFFFFFFFFFFF.....
---
legend:
T dialog
F dialog
R report-button
C close-button
```

The spawn must not touch the close button (not even diagonally): the room would reset at once (validator error).

Touching CLOSE GAME: the player resets the room (loop ends with reason `Death`, no quit). An echo touching it only raises `CloseButton.EchoTouched`; whether it should reset the room too is open (QUESTIONS Q23) and is one switch in code, `CloseButton.EchoTouchResetsRoom` (default `false`).

## 6.2 Final room (room 3-4)

A room with a `cracked-wall` is run as the final room (spec 5.1) by `Echoes.Ending.FinalRoom`, not by the loop:

- `loop` is the length of the "do nothing" countdown (15 s). The loop itself is stopped: no echoes are made (use `maxEchoes: 0`), the room never resets, R and C do nothing. Esc pauses (the countdown stops).
- The real `exit` is the end of the corridor behind the cracked wall. It is drawn invisible and only ends the game after the player disobeyed (it can't be reached before: the wall is solid). It does not complete the room or load another one.
- No ceiling lamp, no HUD. Every wall cell right of the cracked wall (x ≥ its right edge) is drawn solid white (the white corridor). Light leaks through the crack (a flickering cone on the wall's left face, from the floor up 4.5 tiles).
- Four waiting echo figures stand left of the spawn at x 4.5, 7.5, 10.5, 13.5 on the spawn's floor (concept-final); they are drawn by the game, not written in the grid.
- The camera is left-aligned on the room (x 0 to the view width, 32 tiles); after the player disobeys it follows them to the right. Keep the cracked wall and the spawn within x 0-31 and the corridor's end beyond it.
- When the player obeys, echo figures fill the columns around the spawn (from the nearest walls on the spawn's floor up to the cracked wall), floor to screen top.
- The narrator script should use `lies: not-counted` (decision Q17) and the events `countdown-10`, `countdown-5`, `disobey`, `obey` (narrator data file).

## 6.3 Narrator reactions tied to the room

Reactive narrator lines live in the narrator data (`Data/Narrator/Resources/EchoesNarrator.txt`, format at its top), in the room's `[<narrator id>]` section; each is spoken once per room visit, the first time its event happens. Two of them depend on the room:

- `on zone-<symbol>: <text>` — the player entered the zone `<symbol>` (legend kind `zone`). Echoes entering it never count. Several lines for one zone are spoken in order. A symbol the room has no zone for is never spoken (`NarratorScriptParserTests.GameData_ZoneLinesNameARealZone` checks the game data).
- `on player-on-echo: <text>` — the player stands on an echo's head (any room).

```
// level file (part of the grid)
..ZZ......
P.ZZ.....X
---
legend:
Z zone

// narrator data
[Narrator_1_3]
on zone-Z: Too high? Maybe stand on someone.
on player-on-echo: Stepping on yourself. Bold.
```

## 7. Errors and warnings

Every message has the file, the room id, line and column:

```
Levels/2-1.txt [room 2-1] (4,1): error: unknown header key 'mxEchoes'. Valid keys (case-sensitive): id, title, loop, maxEchoes, narrator, displayedLoop, hint
```

`LevelParser.Parse(text, sourceName)` never throws for bad input. It returns a `LevelParseResult` with `Definition` (null if there is any error), `Errors` and `Warnings`. It runs `LevelValidator` automatically; the validator can also be run on a `LevelDefinition` built in code.

**Errors** (the room won't load):
- Syntax: missing `---`, header line without `:`, unknown/duplicate/empty header key, required key missing (`id`, `title`), bad number (`loop`, `displayedLoop`, `maxEchoes`, `period`, `move`), empty grid, blank line or whitespace in the grid, uneven rows, symbol not in the legend, unknown block, block twice, legend symbol longer than one character / redefined / `.`, unknown kind, unknown or duplicate property, property on a kind that takes none.
- Hazards: missing `visual=` or `lethal=`, unknown visual, `lethal` other than `true`/`false`.
- Decor: missing `look=`, unknown look.
- Shapes: object (or one block of a `decor` / `zone`) not a filled rectangle; plate/door/platform/close-button/report-button symbol in more than one place.
- `forged:` lines: not `key=value`, unknown key, key twice, missing `echo=`/`at=`/`action=`, bad number, unknown action, `step-off` without `dx=`.
- Rules: not exactly one spawn; spawn larger than one tile; no real `exit`; `loop` ≤ 0; `displayedLoop` ≤ 0; `maxEchoes` < 0; door without links; link to something that isn't a plate; link line for a symbol that isn't a door; mixed `&`/`|`; platform `period` ≤ 0; platform start or end (start + `move`) outside the grid; forged `echo` < 1, above `maxEchoes` or forged twice; forged `at` outside 0 ≤ `at` < `loop`; forged `dx` = 0 or \|`dx`\| ≥ room width; spawn touching (next to, also diagonally, or on) a `close-button`.

**Warnings** (the room loads):
- Legend symbol not used in the grid; plate not linked to any door; platform with `move=0,0`; `loop` above 120 s; `maxEchoes` above 16.

## 8. Complete example

A format example showing every feature (not one of the 12 rooms). It is also the main parser test (`LevelParserTests.Example_*`).

```
// Format example: shows every feature. Not a real room.
id: example
title: Format Example
loop: 12.5
displayedLoop: 15
maxEchoes: 3
narrator: Narrator_Example
---
######################
#....................#
#.^^^^^^......E......#
#..........#####.....%
#.......==.......A...#
#................A..X#
#.P..a..RRR..b.ssA..X#
######################
---
legend:
# wall
P spawn
X exit
E fake-exit
a plate
b plate
A door
R hazard visual=red-floor lethal=false
^ hazard visual=spikes lethal=true
s hazard visual=striped-floor lethal=true
= platform move=6,0 period=4
% cracked-wall

links:
A = a | b
```

What it parses to (x, y from the bottom-left):
- Grid 22 × 8. Spawn at (2, 1).
- Real exit `X`: 1 × 2 at (20, 1). Fake exit `E` at (14, 5).
- Plates `a` (5, 1) and `b` (13, 1). Door `A`: 1 × 3 at (17, 1), OR logic: open while `a` or `b` is pressed.
- Hazards: `R` red floor, **not lethal** (3 tiles); `^` spikes, lethal (6 tiles); `s` striped floor, lethal (2 tiles).
- Moving platform `=`: 2 × 1, from (8, 3) to (14, 3) and back every 4 s, restarting each loop.
- Cracked wall `%` at (21, 4) (part of the right wall).
- Real loop 12.5 s, HUD shows 15 s; at most 3 echoes; narrator script `Narrator_Example`.

## 9. Not covered yet

These later-room needs are not in the format yet. They will be added as new optional keys, kinds or blocks, so existing files stay valid:
- Room 2-4 "Well Done" (fake ROOM COMPLETE screen, then the room reloads with one change).
- Room 3-3 "Fading" (echoes older than 2 loops decay).

## 10. Room order

`Assets/_Project/Data/RoomOrder.txt` lists the room ids the game plays, one per line (`//` comments allowed). The game reads them from `Data/RoomCatalog.asset`, which is generated from that file by `Tools/Echoes/Generate Scenes`, `Tools/Echoes/Validate All Levels` and the build script. After the last listed room the game shows "end of demo", unless the last room is the final room (3-4), which ends with the credits and the summary instead.
