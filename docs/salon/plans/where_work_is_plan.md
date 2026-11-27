# Where a task's work is

## Why

SAL-TK-5 was approved on 2026-11-27. Its record is right: the gate was decided, the task
finished as approved, and `outcome.md` was committed to its branch. `main` did not change,
and nothing on the page said so. The human had to ask whether "that process worked".

The human, 2026-11-27: "we don't really communicate two important facts - if a task is
running in a worktree, and if a mergeback has occured."

## Decided

- 2026-11-27, the human: "We should really make mergeback to the current repo branch a
  standard last step for flows where a worktree is used". So an approved task's branch is
  merged by salon into the branch the repository is on. Every task runs in worktrees, so
  this is every task.

This changes rule 6 of the design, "Humans merge". Every workflow must end at a human gate
(SAL007), so the merge still follows a person's approval: approving becomes the decision to
merge, and salon carries it out.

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

**Merging back.** These are the author's proposals for how.

- **When:** after the last gate is approved and the outcome is committed to the task's
  branch, as the task's last act. It is drawn as the last mark of every task, after the
  gate. It is not a step a workflow's author writes or may leave out.
- **Into:** the branch the repository's working tree is on at that moment.
- **How:** fast-forward where it can be, else a merge commit, "salon: merge <address>".
- **Never left half done.** If the merge would conflict, or the working tree has changes of
  its own in files the task changed, or the repository is on no branch, salon does not
  merge and touches nothing. The task is then approved and not merged, says why, and waits
  on the person: `salon merge <task>` and a move on the page try again; the person may
  also merge by hand, which the page then sees.
- **Recorded:** the merge is an event of the task with the commit it made, and so is a
  merge that could not be done, with the reason. Whether the branch is in fact merged is
  still read from git, since a person may merge or undo it without salon.
- **Rejected and abandoned tasks** are not merged.

**Saying where the work is.**

- **While it runs:** the task says its work is on its own branch, apart from the working
  tree, in few words. The folder is behind a disclosure.
- **After approval:** the task says "Merged into <branch>" with the commit, or "Not merged"
  with the reason and the move.

## Open

- Whether a task's branch is deleted once merged. The author would keep it: it is small,
  and the record names it.
- Whether a gate may be approved without merging ("approve, and I will merge"). The author
  would not add it until it is wanted.
- Salon's own tasks: the merge puts the change in the source tree, and the machine still
  runs the build installed before. Whether the page should then say that the installed
  build is behind is not settled.

## Status

Decided in outline. Nothing built.

## Steps

- [ ] **A1** The engine merges an approved task's branch into the branch the repository is
      on, after the outcome is committed: fast-forward or a merge commit. It records the
      merge with its commit.
- [ ] **A2** A merge that would conflict, would overwrite the working tree's own changes,
      or has no branch to go to is not begun; nothing in the repository changes, the reason
      is recorded, and the task waits as approved and not merged.
- [ ] **A3** `salon merge <task>` tries again on a task that waits so, and finds a branch
      already merged by hand to be merged.
- [ ] **B1** The world's state carries where an approved task stands (merged with its
      commit, or not merged with the reason) and that a running task's work is on its
      branch, apart from the working tree.
- [ ] **B2** The page says so on the task, draws the merge as its last mark, offers the
      move where the merge waits, and counts such a task as waiting on the person.
- [ ] **B3** The task's summary, its outcome and the Desk's line say whether it was merged.
- [ ] **C1** `design.md` (rule 6 and what the outcome records) and `CLAUDE.md` describe it.
- [ ] **D1** (the human) A task on salon is approved and its change is on the branch the
      repository is on.
