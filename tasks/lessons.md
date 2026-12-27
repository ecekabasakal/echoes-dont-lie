# Lessons

- **2026-12-14 — Dates are tentative until Ece says otherwise.** A date Ece calls a "target" is a working assumption, not a confirmation: label it "tentative" everywhere and never treat it as fixed. Plan so the work can be presented early (a presentable build at every milestone).
- **2026-12-14 — Agent worktrees: create them yourself from the right branch.** Automatic `isolation: worktree` bases the copy on `main`, so an agent that depends on unmerged work finds nothing. Use `git worktree add -b <branch> .claude/worktrees/<name> <base>` and point the agent at that path.
- **2026-12-14 — Placeholders in a pasted answer are not answers.** If a reply still contains a template like "[a / b]", treat that question as unanswered and ask again; plan with the stated default meanwhile.

## 2026-12-27 — Tests must be silent
- A headless Chrome check ran the game with sound on the real speakers during Ece's meeting. Rule: every automated or browser test runs muted. Chrome: `--mute-audio` and the URL flag `?mute`; Safari: always `?mute`; Unity batchmode: `tools/unity-test.sh` (passes `-echoesMute`, test fixtures set volume 0). Never play sound out loud unless Ece asks; if a sound needs checking, ask Ece to listen.
