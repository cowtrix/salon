# Landing as a single commit: squash merge of tasks and plan landings

Draft: the steps are not written. Two choices are with the person: which landings are
squashed, and the name of the setting.

Lets a repository have salon land work as one commit on the target branch in place of a
merge commit, for a shorter, linear history. Today's merge stays the default.

## What is there already

Where work lands:

- A task of no plan: `Driver.Work.MergeBack` calls `IRepository.Merge`, which fast-forwards or
  makes a merge commit.
- A task of a plan: `Driver.Work.MergeIntoPlan` calls `MergeCommits`, ticks, and advances the
  plan's branch. Conflicts and hand merges are on the task's branch (`MergeIn`, `MergeMarked`,
  `ConflictMergeAt`, `TakeUpTickMerge`, `MergeUnder`).
- The repository's branch into a plan's branch: `PlanBranches.TakeIn` (`MergeCommits`).
- A gate: `PlanLandings.Land` writes the tick and summary commits on the plan's branch, moves
  the repository's branch, then advances the plan's branch to the same commit.
- `PlanMarksDone` and `PlanFinishing` call `Merge` with a single-parent commit.

What relies on ancestry:

- `OutsideMet.Holds`: a wait on a task asks whether `Merge.Commit` is behind the tip. For a task
  of a plan that commit is on the plan's branch.
- `DeskRoom` (about line 610): "its work is in the last commit", by the same test.
- `SpecialistEvents.Changes`: leaves out what a Specialist's own task landed by asking whether
  commits lie between the task's base and head.
- `Driver.Work.MergeBack`: `IsAncestor(tip, head)` finds a merge already made.
- `PlanLandings.Land` and `Waiting`: a landing merged and cut off before it was recorded is
  found by `IsAncestor(at, from)` and `IsAncestor(landing.Commit, onto)`. A squash fails both,
  so a revert could then be accepted after the merge.
- `PlanCarry` and the `Overtaken` flags in `Driver`, `PlanBranches` and `PlanRechecks`: order
  commits of a plan's branch by ancestry.
- `PlanLandings.Unauthorised`: the tasks a landing carries are those behind the plan's branch and
  not behind the repository's.

Not reliant on it: `SpecialistSources` (first-parent log and paths changed), `PlanFinishing` (the
plan's branch is advanced to the landed commit), `Driver.Work.BringUpToDate` (task branches).
Commit messages are read back only whole, by `IRepository.Carries`, for commits on task
branches. Task branches are kept after a merge (SAL-CN-2).

The setting's file, `docs/salon/salon.json`, is read by `ConfigLoader` into
`SalonConfig` (`src/Salon.Core/SalonConfig.cs`). Agents never write it.
