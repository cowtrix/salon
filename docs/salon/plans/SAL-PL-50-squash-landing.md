# Squash landing: a setting lands work on the repository's branch as one commit

A repository may set salon to land work as one commit on the repository's branch, in place of
today's merge commit. Today's merge stays the default. The person's purpose, 2026-12-18: "a
shorter, linear history".

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**

## What is there already

Where work lands on the repository's branch:

- A task of no plan: `Driver.Work.MergeBack` calls `IRepository.Merge`, which fast-forwards or
  makes a merge commit. `IsAncestor(tip, head)` finds a merge already made. A conflict is told
  as `MergeHeld`, "Conflicts with main in …".
- A plan's gate: `PlanLandings.Land` writes the tick and summary commits on top of the plan's
  branch, moves the repository's branch to them with `Merge` or `AdvanceBranch`, then advances
  the plan's branch to the same commit.
- `PlanMarksDone` and `PlanFinishing` call `Merge` with a single-parent commit.

Plan branches are merged into by `Driver.Work.MergeIntoPlan` (`MergeCommits`, `MergeMarked`) and
by `PlanBranches.TakeIn`. Neither writes to the repository's branch.

What relies on a landed commit being behind the branch it landed in:

- `OutsideMet.Holds` (`OutsideMet.cs`): a wait on a task asks whether the task's `Merged.Commit`
  is behind the tip. For a task of a plan, that commit is on the plan's branch.
- `DeskRoom.cs`: "its work is in the last commit", by the same test.
- `SpecialistEvents.Changes`: leaves out what a Specialist's own task landed by asking which
  commits lie between the task's base and head.
- `Driver.Work.MergeBack`: finds a merge made and cut off before it was recorded.
- `PlanLandings.Land` and `Waiting`: find a landing merged and cut off before it was recorded,
  and refuse a revert of one that is in.
- `PlanLandings.Unauthorised`: the tasks a landing carries are those behind the plan's branch
  and not behind the repository's.
- `PlanFinishing.Held`: refuses to finish a plan whose branch is not behind the head.
- On a plan's branch, ancestry also orders check runs (`PlanCarry.cs`, the `Overtaken` flags),
  holds a shown gate (`PlanScheduler.cs`) and lets a task still under way merge cleanly.

What does not rely on it: `SpecialistSources` reads the first-parent log and the paths changed.
Salon reads whole commit messages back only for commits on task branches (`IRepository.Carries`).
The page and the Desk show subjects of the head's history (`CommitHistoryReader`). Task branches
are kept after a merge (SAL-CN-2), and so are the attempt commits that accounts and frictions
name. `salon update` brings a task's branch up to date and lands nothing.

The settings file, `docs/salon/salon.json`, is read by `ConfigLoader` into `SalonConfig`. Agents
never write it. Its `landing` key already lists the checks run before a landing.

## Decided

- The request, 2026-12-18: "an option that lands a task's work, and a plan's landing, as a
  single commit on the target branch, in place of today's merge commit. It is set per
  repository, and today's merge stays the default unless the person decides otherwise."
- **Choice 126 of SAL-TK-563: Which landings become one commit.** cowtrix, 2026-12-18, took
  option a, "Only what reaches main". A task of no plan is one commit on `main`, and each plan
  gate's landing is one commit on `main`. Plan branches work as today inside.
- **Choice 127 of SAL-TK-563: The setting's name.** cowtrix, 2026-12-18, took option a,
  `"landAs": "merge" | "squash"`.

## The author's choices

- **Squash with the repository's branch as the parent, with no rebase.** The commit's files are
  those of the merge salon would make today. A conflict therefore arises where it does today and
  is shown in the same way. A rebase would replay each attempt commit and could conflict where
  the merge does not.
- **The plan's branch takes a join commit after a squashed landing.** The join's parents are the
  plan's branch with the gate ticked, then the squash commit; its files are the squash commit's.
  Advancing the plan's branch to the squash commit, as a merged landing does, would drop the
  history that tasks still under way began from, and their merges could then conflict with their
  own plan's work. The join is on the plan's branch alone, so the repository's branch stays
  linear.
- **One lookup says whether work has landed.** The plan's log and the task's log record what a
  squash carried, and the lookup reads those records, not commit messages or trailers. The
  records hold whatever the setting says later.
- **A squash is recorded before a branch moves.** After a squash, ancestry cannot show that a
  cut-off landing was made.
- **Nothing is deleted.** Task branches and attempt commits are kept with no time limit, as
  today. A tag `salon/landed/<plan branch>` keeps what each squashed landing carried after a
  person deletes the plan's branch.
- **The commit's line.** A task's commit takes the task's title, as its attempt commits do. A
  gate's commit takes the gate's title, and its body lists the tasks it carries by address.
- **Switching midway.** The setting is read when a landing is made. No earlier commit is
  rewritten.

## Risks left open

- Where a repository goes from `squash` back to `merge` while a plan runs, that plan's next
  merge brings the plan's branch history into `main`, the squashed stretches among it. The files
  are right; the history repeats that work.
- A squash made by hand is recorded by `salon merge` only while the repository's branch has not
  since changed the same lines. Otherwise the task shows a conflict.
- A build of salon from before this plan may be unable to read a plan's log or a task's log that
  records a squash. Nobody has checked how an old build reads an unknown record.
- `git revert` of a squash commit made by a person leaves salon reading the work as landed, as a
  revert of a merge commit does today.
- The tags `salon/landed/*` are local. A fresh clone does not have what they keep.

## Steps

- [x] [[a]] {by SAL-TK-567; small} **Commit and fast-forward at the git seam.** `IRepository` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs` gains a member that makes a commit with the files of a given commit and the parents given, moving no branch, and a member that moves the main checkout's branch forward to a commit and never makes a commit, whatever `merge.ff` says. The second member returns the reason in words where it cannot, and leaves the checkout as it was, as `Merge` does. `Salon.SourceControl.Git` and `Salon.SourceControl.Simulated` implement both members. The contract suite in `tests/Salon.Core.Tests/SourceControl/` holds both implementations to the parents and files of the made commit, to the refusal of a move that is no fast-forward, and to the refusal over an uncommitted change that the move would overwrite.
- [x] [[b]] {after a; by SAL-TK-569} **landAs, and a task of no plan squashed.** `SalonConfig` gains `landAs`, `merge` where left out or `squash`, and any other value makes the settings invalid. With `squash`, `Driver.Work.MergeBack` keeps today's refusals and conflict message, then makes one commit on the repository's branch whose only parent is that branch's tip and whose files are those of today's merge, with the task's title as its line, and fast-forwards to the commit, also where today's merge would only fast-forward. The task's log records the commit before the branch moves, so that a merge cut off is recorded as that commit when tried again, and `Merged` says that the task was squashed. Where the merge would change no file, as after a squash by hand, no commit is made and the task is recorded as merged. First-tier tests with the simulated repository catch: a second commit or a merge commit on the branch, a lost refusal on conflict, an empty commit after a hand squash, and a cut-off merge left held. A test holds that without `landAs` the merge is today's. The step updates SAL-CN-2, `docs/salon/manual/architecture.md` (the setting) and `docs/salon/manual/commands.md` (`salon merge`).
- [x] [[c]] {after b; by SAL-TK-572} **Landed-work lookup for squashed commits.** `Salon.Engine` gains one lookup that says whether a commit's work is in a tip: the commit is behind the tip, or a squash that is behind the tip carried it. A squashed task of no plan carries what is behind its head, as its log records. `LandingMerged` in `src/Salon.Core/PlanRun.cs` gains the stretch (the commit on the plan's branch whose files were squashed) and the join, both null for a merged landing; a squashed landing carries what is behind its stretch, and its join. The step defines the two fields and `SAL-PL-50d` writes them. `OutsideMet.Holds`, the last-commit answer in `DeskRoom.cs`, `PlanLandings.Unauthorised` and `PlanFinishing.Held` use the lookup. Tests with logs that record a squash catch: a step that waits on a landed task and never starts, the Desk saying landed work is not in the last commit, a gate refused over the authority of a task landed at an earlier gate, and a landed plan that cannot be finished.
<<<<<<< b3ef2a835ec553a44d19609db66ac92cd6c2fe9b
- [ ] [[d]] {after c; large} **Squashed plan landing and its recovery.** With `squash`, `PlanLandings.Land` writes the tick and summary commits as today (the stretch), makes one commit on the repository's branch with the stretch's files (with the branch's catalogue changes merged in, where it is ahead by those), and makes the join, whose parents are the stretch then that commit and whose files are that commit's. The plan's log records all three before a branch moves. The repository's branch then moves by fast-forward, refused over uncommitted changes as today, the plan's branch advances to the join, the stretch is tagged `salon/landed/<plan branch>`, and `LandingMerged` records the stretch and the join. The commit's line holds the gate's title and its body lists the addresses of the tasks carried. Where a recorded squash is behind the repository's branch and the landing is not recorded, salon finishes the landing before it withdraws an approval, takes the branch in, or merges a task into the plan's branch; a revert is refused, and `PlanScheduler` does not read the moved plan's branch as moved by hand. A recorded squash that never reached the repository's branch is tried anew. With `squash`, `PlanMarksDone` and `PlanFinishing` move the checked-out branch by fast-forward only. Tests catch: a merge commit on the repository's branch after two gates, a task started before a gate and merged after it conflicting with its plan's own work, a landing cut off after each branch move recorded as withdrawn or revertable, a second commit for one landing, and a later step or another plan's wait not met. The step updates SAL-CN-9, SAL-CN-10, `docs/salon/manual/commands.md` and `docs/salon/manual/page.md` where they say how a landing is merged.
- [x] [[e]] {after c; by SAL-TK-574; small} **Specialist events after a squash.** `SpecialistEvents.Changes` uses the lookup that `SAL-PL-50c` defines, so that what a Specialist's own tasks landed by a squashed commit is left out of the changes the Specialist hears of, while another's work in the same landing is still heard. Tests with a squashed task of no plan and a squashed plan landing catch a Specialist woken about its own work and one not told of another's. The step updates `docs/salon/manual/server.md`.
- [ ] [[f]] {after d, e; gate} **Squash landing lands.** The gate lands the `landAs` setting and both squashed landings with their records. A repository keeps today's merge until the person sets `"landAs": "squash"` in `docs/salon/salon.json`.
=======
- [x] [[d]] {after c; by SAL-TK-573; large} **Squashed plan landing and its recovery.** With `squash`, `PlanLandings.Land` writes the tick and summary commits as today (the stretch), makes one commit on the repository's branch with the stretch's files (with the branch's catalogue changes merged in, where it is ahead by those), and makes the join, whose parents are the stretch then that commit and whose files are that commit's. The plan's log records all three before a branch moves. The repository's branch then moves by fast-forward, refused over uncommitted changes as today, the plan's branch advances to the join, the stretch is tagged `salon/landed/<plan branch>`, and `LandingMerged` records the stretch and the join. The commit's line holds the gate's title and its body lists the addresses of the tasks carried. Where a recorded squash is behind the repository's branch and the landing is not recorded, salon finishes the landing before it withdraws an approval, takes the branch in, or merges a task into the plan's branch; a revert is refused, and `PlanScheduler` does not read the moved plan's branch as moved by hand. A recorded squash that never reached the repository's branch is tried anew. With `squash`, `PlanMarksDone` and `PlanFinishing` move the checked-out branch by fast-forward only. Tests catch: a merge commit on the repository's branch after two gates, a task started before a gate and merged after it conflicting with its plan's own work, a landing cut off after each branch move recorded as withdrawn or revertable, a second commit for one landing, and a later step or another plan's wait not met. The step updates SAL-CN-9, SAL-CN-10, `docs/salon/manual/commands.md` and `docs/salon/manual/page.md` where they say how a landing is merged.
- [ ] [[e]] {after c; small} **Specialist events after a squash.** `SpecialistEvents.Changes` uses the lookup that `SAL-PL-50c` defines, so that what a Specialist's own tasks landed by a squashed commit is left out of the changes the Specialist hears of, while another's work in the same landing is still heard. Tests with a squashed task of no plan and a squashed plan landing catch a Specialist woken about its own work and one not told of another's. The step updates `docs/salon/manual/server.md`.
- [ ] [[g]] {after d} **Squashed landing: one tag, more tests.** Recovery of a squashed plan landing cut off after its stretch was tagged and before `LandingMerged` was written tags the stretch no second time: where a tag `salon/landed/<plan branch>` or one of its numbered forms already points at the stretch, `PlanSquashes.Finish` reuses it. Declining a plan whose recorded squash is behind the repository's branch and whose landing is not recorded finishes that landing first, as `Land`, `TakeIn` and `Driver.Work.MergeIntoPlan` do. First-tier tests with the simulated repository catch: a second tag after a recovery, a declined plan's landing left unrecorded, `PlanMarksDone` or `PlanFinishing` making a merge commit with `squash`, the catalogue changes of a repository's branch ahead by those lost from the squash, a cut-off landing not finished by `TakeIn` or by a task merged into the plan's branch, a recorded squash not reused or not retried after a refused fast-forward, another plan's wait on a squashed gate not met, and a squash commit whose body does not list the tasks carried.
- [ ] [[f]] {after d, e, g; gate} **Squash landing lands.** The gate lands the `landAs` setting and both squashed landings with their records. A repository keeps today's merge until the person sets `"landAs": "squash"` in `docs/salon/salon.json`.
>>>>>>> e478c8dd246db6afcd38a262682e29040099f1bc
  - Read: account of SAL-PL-50b
  - Read: account of SAL-PL-50d
  - Read: added lines holding `landAs`
