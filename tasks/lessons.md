# Lessons

- **2026-12-14 — Dates are tentative until Ece says otherwise.** A date Ece calls a "target" is a working assumption, not a confirmation: label it "tentative" everywhere and never treat it as fixed. Plan so the work can be presented early (a presentable build at every milestone).
- **2026-12-14 — Agent worktrees: create them yourself from the right branch.** Automatic `isolation: worktree` bases the copy on `main`, so an agent that depends on unmerged work finds nothing. Use `git worktree add -b <branch> .claude/worktrees/<name> <base>` and point the agent at that path.
- **2026-12-14 — Placeholders in a pasted answer are not answers.** If a reply still contains a template like "[a / b]", treat that question as unanswered and ask again; plan with the stated default meanwhile.
