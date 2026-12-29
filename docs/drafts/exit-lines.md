# Per-exit narrator lines — DRAFT (not approved)

Each line is spoken INSTEAD of the room's `on room-completed` line when the PLAYER leaves through that exit
(`on exit-X:` / `on exit-O:` in EchoesNarrator.txt). X = exit 1 (route A), O = exit 2 (route B).
None of these lines is a `claim`: no new lie, nothing counted. "(current)" = the room's existing room-completed
line, kept for exit X.

| room | exit (where) | when it plays | line | chars | why it fits |
|---|---|---|---|---|---|
| 1-3 | X — right, on the 3-tile ledge | player leaves via route A (one echo as a step at the wall foot) | You stood on your own head. Not everyone can say that. (current) | 54 | Route A is exactly one echo as a step. No lie in the room. |
| 1-3 | O — far left, on top of the tower | player leaves via route B (stack of 2 echoes) | Two of you, stacked. I hope nobody looked down. | 47 | Names the stack (true). Dry joke, no rule claim. |
| 1-4 | X — low right, tunnel behind door A | route A (echo holds plate a); also the believer who used both plates | Past the door. Let us not count the plates. I never do. (current) | 55 | Works for skeptic and believer; smug wink, never says how many plates were needed, so it reveals nothing to a believer. |
| 1-4 | O — high right, tower from the gallery | route B (stack of 2 at the door, no plate) | Over the door, not through it. Doors have feelings too. | 55 | True (they went over). Says nothing about plates, so it neither repeats nor reveals the lie. |
| 2-1 | X — bottom right, behind the pillar | route A (echo walks the striped floor) | You got past the stripes. I am sure they were deadly once. (current) | 58 | Route A crosses the stripes (the player saw them survive); the line was already worded to stay in character. |
| 2-1 | O — top left, upper ledge | route B (step echo, platform under the ceiling spikes, jump left); also a player whose echo stood ON the stripes and was used as the step to the platform | You took the high road. Under the ceiling, of all places. | 57 | True on every way to O (all of them ride the platform under the spikes to the high ledge), whether or not the stripes were touched. Says nothing about the stripes, so it neither reveals nor repeats the lie. Nods to the unmentioned spikes (fits first-death "I did not mention the ceiling"). |
| 2-3 | X — top left, on the new block | route A (step echo + lift) | You took the long way up. The sign was right there. | 51 | Smug about the fake EXIT without saying it is real or fake ("right there" is true). |
| 2-3 | O — bottom left, pocket behind door D | route B (echo on plate a), also the believer after sending an echo into the fake EXIT | That was a door too. I never said it was the only one. (current) | 54 | O is behind door D; works whether or not the fake EXIT was caught. Its old room-completed line was written for this pocket. |
| 3-1 | X — upper-left ledge | route A (echo on the crash dialog's title bar) | You climbed out of a crash. I will note that. (current) | 45 | Route A climbs the dialog; slightly threatening "note". |
| 3-1 | O — high shelf, right | route B (never touches the error) | You stayed away from the error. Thank you. That was tidy. | 57 | B avoids the dialog, both lies uncaught: the line praises obeying and says nothing about the error or CLOSE GAME being a way out. Echoes zone-Y "Good. Stay away from it." |
| 3-2 | X — upper left | route A (outwaits the forged echo; lie caught) | So now you watch yourself. Good. Keep watching. (current) | 47 | Route A is the one where the player watches the forgery. |
| 3-2 | O — new high shelf behind door A | route B (frozen holder keeps A open + step echo) | You held the door and climbed out. You and you, together. | 57 | True description of B. B dodges the forgery, so nothing hints that an echo misbehaved. |

## Alternatives (one per line)

| room | exit | alternative | chars | note |
|---|---|---|---|---|
| 1-3 | X | You climbed up on yourself. Once was enough, it seems. | 54 | "Once" = one echo. |
| 1-3 | O | A tower of you. Very stable, for now. | 37 | |
| 1-4 | X | Through the door. I will not ask how many plates. | 49 | Same wink, shorter. |
| 1-4 | O | You went over the door. It will remember that. | 46 | |
| 2-1 | X | Down by the stripes. Still alive. Lucky you. | 44 | "Lucky" keeps the lie standing in character. |
| 2-1 | O | The high road. I never said a word about the ceiling. | 53 | True (the ceiling is never mentioned); no word about the stripes. |
| 2-3 | X | Up and out. The big sign will be disappointed. | 46 | |
| 2-3 | O | A quiet exit, behind a door. You do like corners. | 49 | |
| 3-1 | X | Out over the error. I asked you not to. I will note that. | 57 | True: he did ask. Admits the error is climbable only to someone who already climbed it. |
| 3-1 | O | Up and away from the error. Good. Forget you saw it. | 52 | |
| 3-2 | X | Out the top. You kept an eye on yourself. Keep doing that. | 58 | |
| 3-2 | O | Up behind the door. All of you stood right where I wanted. | 58 | Creepier; still true and reveals nothing. |

## Unsure

- 2-1 X: only safe if exit X really cannot be reached from the platform/pillar without touching the stripes (the old
  route B dropped off the pillar to this exit). If it still can, the current line is still fine (it was reworded
  for that), but the alternative "Still alive. Lucky you." would sound odd to a rider.
- 1-4 O and 3-2 O assume the door/forgery details from the lead's brief; the room files in this worktree do not
  have exit O yet, so they are checked against the brief, not the data.
- 2-3 X "The sign was right there": fine for a player who never touched the fake EXIT; for one who did, it reads
  as teasing, not as a claim. Check Ece is happy with that.
