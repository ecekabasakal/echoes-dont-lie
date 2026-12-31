# Lessons

- **2026-12-14 — Dates are tentative until Ece says otherwise.** A date Ece calls a "target" is a working assumption, not a confirmation: label it "tentative" everywhere and never treat it as fixed. Plan so the work can be presented early (a presentable build at every milestone).
- **2026-12-14 — Agent worktrees: create them yourself from the right branch.** Automatic `isolation: worktree` bases the copy on `main`, so an agent that depends on unmerged work finds nothing. Use `git worktree add -b <branch> .claude/worktrees/<name> <base>` and point the agent at that path.
- **2026-12-14 — Placeholders in a pasted answer are not answers.** If a reply still contains a template like "[a / b]", treat that question as unanswered and ask again; plan with the stated default meanwhile.

## 2026-12-27 — Tests must be silent
- A headless Chrome check ran the game with sound on the real speakers during Ece's meeting. Rule: every automated or browser test runs muted. Chrome: `--mute-audio` and the URL flag `?mute`; Safari: always `?mute`; Unity batchmode: `tools/unity-test.sh` (passes `-echoesMute`, test fixtures set volume 0). Never play sound out loud unless Ece asks; if a sound needs checking, ask Ece to listen.

## 2026-12-28 — Never wait idle on a helper
- A helper (ge-zone) ended without reporting its final test result and the lead waited all night. Rule: when a helper goes quiet or ends without a result, check its work in the worktree and run the tests yourself; keep other work moving meanwhile.

## 2026-12-28 — Don't hand-edit level grids
- The lead removed a decor pipe from 1-1 by string replacement and made two grid rows one tile too wide; the room failed to load until the level designer fixed it. Rule: level-grid edits go to the level-designer (or, if trivial, check every row's width and run the validator/tests before handing off). Never edit a file another agent may be working in.

## Helper says "waiting for a run" (2026-12-29)
- A helper's "waiting for run X to finish" is not a report. The lead checks the run's output files and timestamps itself (a full suite takes about 10 minutes) and takes over the fix if the helper has gone quiet. The 3-1 run finished at 17:41; nobody looked until Ece asked at 20:12.
