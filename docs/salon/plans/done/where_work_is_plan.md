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

- 2026-11-27, the human: "Go, build merge-back first".
- 2026-11-27, the human: "let's explicitly merge back Tk-5", and "we should also merge back
  the CN-1 branch". Both were approved by builds from before this and are merged by hand:
  SAL-TK-5 is `salon/20261127-1726-reviewed`; SAL-CN-1 was written by SAL-TK-3, on
  `salon/20261127-1520-docs`.
- 2026-11-27, the human: "we should name branches `proj/task shortcode` instead of our
  current format". So a task's branch is named from its address, not from its id. The
  author reads this as `sal/tk-5` for SAL-TK-5.
- 2026-11-27, the human, on the form of the name and the author's other proposals for it:
  "Lower case is good, go with your defaults." So: `sal/tk-5`; a repository with no prefix
  keeps `salon/<task-id>`; worktree folders and the task's folder stay named by the id.
  (A repository always has a prefix, its own or one made from its folder's name, so the
  second of these never arises.)
- 2026-11-27, the human: "Let's also set a standard of tagging for outcomes - i.e. a branch
  who's task result is rejected should be tagged something like `do-not-merge` so that we
  can see it shouldn't come back into the working branch."
- 2026-11-27, the human, on how: "Maybe just `salon/rejected` as a tag is clearer". So the
  mark is a tag, and the branch keeps its name. A tag names one commit, so each rejected
  branch has its own under that name: `salon/rejected/sal/tk-5`, at the branch's head.
- 2026-11-27, the human, on a task that was given up: "I think distinguishing between the
  task failing, and the task being explicitly given up on by the user, is reasonable.
  Perhaps `rejected` vs. `declined`?" The author reads this as: work a person turned down
  at a gate is `salon/rejected/...`; a task a person gave up on, after it escalated or
  stopped or while it ran, is `salon/declined/...`. A task that has escalated and still
  waits has not ended and has no tag.
- 2026-11-27, the human: "We do however also need to distinguish between declined and
  archived". They are different things and are kept apart:
  - Declined is how a task ended. It is an event in the task's log, in the repository, and
    it puts a tag on the branch.
  - Archived is where a task is shown. It is this machine's choice, kept in its data
    folder; it writes nothing in the repository, tags nothing, and may be undone. A task of
    any ending may be archived, an approved and merged one as much as a declined one.
  So archiving never tags a branch, and a tag never hides a task.
- 2026-11-27, the human, on the page's word and on archiving what still waits: "Yes to
  both: rename to Declined, and ask before archiving - in that case, the flow would
  probably be mark declined and *then* archive, with that made explicit to the user". So:
  - The page says "Declined" where it said "Given up".
  - Archiving a task that waits on the person asks first, and says what it will do: decline
    the task, then archive it. Agreed to, it does both, in that order; the archive is not
    made if the declining fails.
  - This holds for an approved task whose merge was held as for one that escalated or
    stopped: declining it leaves it approved in its record and marks its branch declined,
    so it is not merged later.
- 2026-11-27, the human, on a task that waits at a gate: "Yes, decline it the same way at a
  gate". So archiving a task at a gate declines it and then archives it, asked first like
  the rest. It is declined, not rejected: the work was not judged.
- 2026-11-27, the human: "Keep merged branches, don't delete them". A task's branch stays
  after it is merged.
- 2026-11-27, the human: "No approve-without-merge option; approving always merges".

This changes rule 6 of the design, "Humans merge". Every workflow must end at a human gate
(SAL007), so the merge still follows a person's approval: approving becomes the decision to
merge, and salon carries it out.

## What the code showed before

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
  on the person: `salon merge <task>` and a move on the page try again.
- **Recorded:** the merge is an event of the task with the commit it made, and so is a
  merge that could not be done, with the reason. A branch the person merged by hand is
  found merged when `salon merge` or the page's move is used, not before.
- **Rejected and abandoned tasks** are not merged.

**Marking what must not come back.** These are the author's proposals for how.

- When a task ends rejected at a gate, salon tags its branch's head
  `salon/rejected/<branch>`; when a person gives a task up, `salon/declined/<branch>`.
  `salon merge` refuses both. The tag is local, as the branch is, until pushed.
- An approved branch needs no mark: it is merged, or the task says it waits.

**Saying where the work is.**

- **While it runs:** the task says its work is on its own branch, apart from the working
  tree, in few words. The folder is behind a disclosure.
- **After approval:** the task says "Merged into <branch>" with the commit, or "Not merged"
  with the reason and the move.

## Open

- Salon's own tasks: the merge puts the change in the source tree, and the machine still
  runs the build installed before. Whether the page should then say that the installed
  build is behind is not settled.

## Known limits

- `salon merge` is run by the build in use, not handed to the build that began the task as
  `decide` and `resume` are: a build from before this has no such command. A task approved
  by an older build is merged by `salon merge` or by hand.
- Two tasks of one repository approved in the same moment may meet at git's lock on the
  index; the second is then held and merges when tried again.
- A task is merged only as its outcome is committed. If salon is ended between that commit
  and the merge, the task shows "Approved" and nothing asks for the merge; `salon merge`
  makes it.
- A build from before this cannot read a log that holds the new events. A task begun by an
  older build and then merged or declined by this one can no longer be opened by its own
  build. It has ended, so nothing needs to.
- A file git ignores, at a path the task adds, is replaced by the merge: git does not count
  ignored files as changes to keep.
- The Desk may be told twice of one approval, once as approved and once as merged, if it
  takes a turn in the moment between the two.
- `salon merge` loads the repository's configuration and a provider as every move on a task
  does, though it needs neither.
- A branch named as the prefix is, `sal`, stands in the way of every `sal/tk-N`: the start
  is refused and says so, and the number it was given is not given again.
- Another clone or linked working tree shares the branches and not the catalogue, and may
  have made the branch a start here is given. The start is refused the same way.
- A stalled task, running with nothing driving it, is archived without the question: it
  does not count as waiting on the person.
- The mock keeps `salon/<task-id>` branches and tags nothing.
- With `merge.ff` or the branch's merge options set to fast-forward only, a merge that needs
  a commit is held each time it is tried, with git's own words.
- A branch left untagged because the tag's name clashes with another ref is tried again
  each time the task is settled, and says nothing.
- If git cannot undo a merge salon began, the next try finds a merge under way and says so
  as though it were the person's.
- Two of the tests added for the mends would have passed before them: fast-forward under
  `--no-commit`, and the refusals that never call the driver's signal.
- `Starts_from_separate_drivers_at_once_never_share_an_address` failed once in a whole run
  after branches were named from addresses, and passed in seven runs after. Four starts at
  once now make their branches in one new folder of refs, which may be where they met; it
  was not found out.
- `salon abandon` on a task at a gate exits with the code for an escalated task, as
  declining an escalated one does; on a task whose merge was held it exits 0.
- A summary committed at the final gate stays on the branch when the task is declined
  there; the summary that lists the decline is in the task's folder.

## Status

Built, tested and checked three times by a reader on another model, each check reading the
mends of the one before: merge-back (A1 to B3), branch names (E1), tags (E3), declining (F1,
F2, F4), the archive's question (F3) and the documents (C1). Mended after the third check
and not read again: the merge names its strategy, so a person's setting cannot make it an
empty one; the archive's question keeps hold of the task it was asked about; a start that
fails for another reason is no longer said to be a branch in the way. The merge as a mark on
the plane (B4) was built by SAL-TK-17 and is merged; it was read against the code on
2026-11-28 and is ticked. Only the human's step (D1) remains.

## Steps

- [x] **A1** The engine merges an approved task's branch into the branch the repository is
      on, after the outcome is committed: fast-forward or a merge commit. It records the
      merge with its commit.
- [x] **A2** A merge that would conflict, would overwrite the working tree's own changes,
      or has no branch to go to is not begun; nothing in the repository changes, the reason
      is recorded, and the task waits as approved and not merged.
- [x] **A3** `salon merge <task>` tries again on a task that waits so, and finds a branch
      already merged by hand to be merged.
- [x] **B1** The world's state carries where an approved task stands (merged with its
      commit, or not merged with the reason) and that a running task's work is on its
      branch, apart from the working tree.
- [x] **B2** The page says so on the task, offers the move where the merge waits, and
      counts such a task as waiting on the person.
- [x] **B3** What `salon decide` and `salon merge` print, and the Desk's line, say whether
      it was merged. The summary and `outcome.md` are committed before the merge and do not.
- [x] **B4** The merge is drawn as the last mark of every task, after the gate.
      `WorldView.cs`: a `NodeKind.Merge` node (`AddMerge`) is added to each task after its
      last step, with a `HandsOverTo` link from that step (the gate, since a workflow ends at
      one); its state is read from the task's `Merge` standing (`MergeState`: passed when
      merged, waiting on the user when held, failed when rejected, declined or tagged, and
      for a task begun before merges were recorded, read from its outcome). Drawn by
      `PlaneIcons.cs`, `PlaneKey.razor`, `Outline.razor` ("Not merged" with the reason) and
      `WorldColumn.razor` (into, commit, the held reason); spoken as "Merge into main, ..."
      in `WorldSession.SpokenName`; the mock scene `merge-held` shows a merged and a held
      merge. Tests: `WorldViewTests.cs` (node, link and each state),
      `tests/Salon.UI.Tests/MergeNodeTests.cs` (plane mark, outline row, key, spoken name,
      the scene), `MockTests.cs` (lists `merge-held`). Note: a task whose log could not be
      read has no merge node.
- [x] **E1** A task's branch is named from its address where it has one. Tasks begun before
      keep the branch they have, which their start event names.
- [x] **E3** A rejected task's branch head is tagged `salon/rejected/<branch>` and a
      given-up task's `salon/declined/<branch>`, and the tag is recorded as an event of the
      task.
- [x] **F1** The page, the CLI's words and the Desk's say "Declined" for a task a person
      gave up.
- [x] **F2** An approved task whose merge was held may be declined; it is then not merged
      and no longer waits.
- [x] **F4** A task that waits at a gate may be declined, which ends it without a decision
      at the gate.
- [x] **F3** Archiving a task that waits on the person asks first, saying it will decline
      and then archive, and does both in that order or neither.
- [x] **E2** (by hand) SAL-TK-5 and SAL-TK-3, which holds SAL-CN-1, are merged into `main`.
- [x] **C1** `design.md` (rule 6 and what the outcome records) and `CLAUDE.md` describe it.
- [ ] **D1** (the human) A task on salon is approved and its change is on the branch the
      repository is on.
