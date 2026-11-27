# Where a task's work is

## Why

SAL-TK-5 was approved on 2026-11-27. Its record is right: the gate was decided, the task
finished as approved, and `outcome.md` was committed to its branch. `main` did not change,
and nothing on the page said so. The human had to ask whether "that process worked".

The human, 2026-11-27: "we don't really communicate two important facts - if a task is
running in a worktree, and if a mergeback has occured."

## What the code shows

- A step runs in a worktree of its own under the temp folder
  (`salon/worktrees/<repository>/<task>/<step>-<attempt>-<id>`), and its commit goes to the
  task's branch, `salon/<task-id>`. The repository's own working tree is not touched.
- The page shows the branch's name on a task's detail and nothing else of this: not that the
  work is apart from the working tree, not where.
- `outcome.md` records `ran: worktree, branch ...` and the commit of the change.
- Approval ends the task. Merging is the human's (design.md: "Humans merge"; the record is
  of "the decision, not the merge"). Nothing records or reads whether the branch has been
  merged.
- After approval the page says "Approved". It reads as though the change is in.

## Proposed shape

- **While it runs:** the task says its work is on its own branch, apart from the working
  tree, in few words. The folder is behind a disclosure.
- **After approval:** the task says which of three holds, read from git and not recorded:
  the branch is merged into the branch the repository is on; it is not, and would merge
  cleanly; it is not, and would not. When not merged, the page gives the command.
- **Reading, not recording.** Whether a branch is merged is a fact of the repository that
  changes without salon. The server asks git when it refreshes a task that has finished as
  approved, and the page is given the answer.

## Open

- Whether salon should offer the merge as a move on the page, or go on only saying where
  things stand. "Humans merge" is a decision of the design; a button the human presses is
  still the human merging.
- What "merged" is measured against: the branch the repository is on, or the branch the
  task began from.
- Whether an approved, unmerged task counts as waiting on the person in the lists and
  counts.

## Status

Noted. No steps yet.
