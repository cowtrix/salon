---
task: 20261204-0333-reviewed
address: SAL-TK-158
workflow: reviewed
steps: SAL-PL-11d
stopped: reviewed
started: 2026-12-03T16:33:35Z
ended: 2026-12-03T16:48:33Z
branch: sal/tk-158
base: 87694bf4e5dcb00da27ef1719d0db8d7ac201682
tokens: 154008
budget: 0
---

# Task 20261204-0333-reviewed

## Task

> Wanted: a merge made by hand on a task's branch can be recorded with `salon update`.
>
> Why: when a task's work conflicts with the branch it merges into, a person can resolve it on the task's branch, but `salon update` only records a moved branch if salon seems to have made the merge itself. One task could be kept only by committing a hand merge under salon's own message; another was thrown away.
>
> Where: `src/Salon.Engine/Driver.cs`, `BringUpToDate()` in the inner task class (used by `BringUpToDateAsync` and `FollowWaitAsync`). "The branch it is brought up to" below (call it the target) is the plan's branch for a task of a plan, and the repository's commit (`Repo.Head()`) for a task of no plan, as the method already picks it.
>
> As it stands, where the task branch's tip differs from `State.Head`: a task with no work yet (`State.Head == State.BaseCommit`) whose tip is an ancestor of the target is recorded as `BroughtUpToDate`; so is a two-parent merge with first parent the head, salon's author and the `UpToDateMessage` subject (recovery from being cut off between moving the branch and saying so); anything else gets `UpToDateHeld` "Branch ... was moved outside salon: ...".
>
> To do:
> 1. A tip that is one merge commit with exactly two parents, the first the task's head and the second a commit that the target holds and the task did not (an ancestor of the target, not already in the head), is recorded as `BroughtUpToDate`, whatever its message and author. `Base` is the second parent from then on, `Head` is the tip, `By` as now. The target may have moved further since; that is fine. Salon's own cut-off merge must still be recorded.
> 2. It is held (`UpToDateHeld`) with the reason where a file in which the two parents conflicted still has a mark in the tip. `Repo.Conflicts(first, second)` gives those files; it returns null where git cannot say, which must not pass as "no conflicts": hold it and say so. `MarksLeft()` in the same class already has the test for a mark (a line starting "<<<<<<< " or ">>>>>>> ", read with `Repo.ReadFileAt`); share it rather than write a second one. A file the resolution removed has no mark.
> 3. Anything else the branch was moved to is held, and the reason says the form a hand merge takes: one merge commit whose first parent is the task's head and whose second is a commit the target branch holds and the task did not. Name the branch. Keep the words "moved outside salon" and the two short commit ids. Commits on top of such a merge are refused, so that what is recorded stays one merge.
> 4. A task with no work yet whose branch is at a commit the target holds is recorded as it is now.
> 5. The escalation of a task whose work conflicts says that it may be merged by hand on the task's branch and recorded with `salon update`, then retried. These are the escalations in `TakeInConflict()` that begin with `lead` ("Its work conflicts with {branch} in ..."). Name the branches so a person can act on it. The escalations there that only say git could not tell whether it conflicts are not of a task known to conflict.
>
> Nothing else about recording changes: the task goes on waiting, and a retry is a separate move. The retry's review sees the hand resolution as part of the task's change, because the base is the second parent. Update the doc comments the change makes stale.
>
> Limits: the only production file to change is `src/Salon.Engine/Driver.cs`. Documentation of `salon update` is left until the whole plan is carried out.
>
> Done when: tests in `Salon.Engine.Tests` (see `UpToDateTests.cs`; extend the test helpers there if a hand merge needs one) show that a hand merge with any message and author is recorded with the second parent as base, for a task of a plan and one of no plan, including one resolving a real conflict, and that a retry goes on from it; that one with a mark left is held and names the file; that a commit on top of a merge, a merge whose first parent is not the head, one whose second parent the target does not hold or the task already had, and a plain commit on a task with work are each held with the form stated, leaving branch, base and head alone; that the existing cut-off and no-work-yet cases still pass; and that the conflict escalations carry the new advice. The build and the tests pass.
>
> The step's line, as the user approved it: **A merge by hand is recorded.** `salon update` records as brought up to date a task whose branch is at one merge commit whose first parent is the task's head and whose second is a commit that the plan's branch, or for a task of no plan the repository's, holds and the task did not, whatever its message and author; the second parent is the base from then on. It is held, with the reason, where a file the two conflicted in still has a mark, and for anything else the branch was moved to, saying the form it takes; a task with no work yet whose branch is at a commit that branch holds is recorded as now. The escalation of a task whose work conflicts says that it may be merged by hand on the task's branch and recorded with `salon update`, then retried. Changes `src/Salon.Engine/Driver.cs`. Tests in `Salon.Engine.Tests`.
>
> This is step SAL-PL-11d of the plan in docs/salon/plans/SAL-PL-11-steps-that-collide.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon update` now records a merge made by hand on a task's branch. The build passes, and the selected test classes, including the new tests, pass (141 tests). I didn't run the whole suite, and I didn't try it against real git: the tests I added use the simulated repository. Step `d` of SAL-PL-11 is ticked.  **Changes in `src/Salon.Engine/Driver.cs`** - **Recorded:** a single two-parent merge whose first parent is the task's head, and whose second is a commit the target holds and the task didn't, with any message or author. The second parent becomes the base. - **Salon's own cut-off merge:** it is now recorded by that same rule, not by its message and author. The one difference: if the target no longer holds the second parent (for a task of no plan, say you switched branches in between), it is now held rather than recorded. - **Held:** a merge that still has marks in a conflicted file (named in the reason), or one where git can't say which files conflicted. Anything else the branch was moved to is also held, and the reason states the form a hand merge must take. - **Shared mark check:** the test for conflict marks is now one method, used both here and by `MarksLeft()`. - **Escalations:** all five "Its work conflicts with …" messages now say to merge the target into the task branch as one merge commit, run `salon update`, then retry.  **One change outside the stated limit:** I added `MakeMerge` to `src/Salon.SourceControl.Simulated/SimulatedSourceControl.Scenarios.cs`. It is a test-only helper, outside the source control contract. The existing helpers couldn't build a merge with a resolved conflict, which the required tests need. No production behaviour changes there, and I added no package or project references.  **Not covered** - No test covers the "git couldn't say which files conflicted" hold, or the new advice on the "git could not say how to merge them" escalation. - The doc comment on `BroughtUpToDate` in `src/Salon.Core/Events.cs` says the task "was brought up to the commit the repository was on". After a hand merge, the base can be older than that. I left it because of the one-production-file limit. - Documentation of `salon update` is left until the whole plan is done, as the task asked. | 125353 | 290b5ebe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor style point, `src/Salon.SourceControl.Simulated/SimulatedSourceControl.Scenarios.cs` (the new MakeMerge): it reads `store.MergeTrees(a, b).Tree ??throw new ...`, with no space after `??`. The rest of the code writes `?? throw`. It works as written. - Note: besides Driver.cs, the change touches `src/Salon.SourceControl.Simulated`. That project is the simulated source control used only by tests. MakeMerge is a helper for tests, which the brief allowed, and the shared `Laid` is only a tidy-up of MakeCommit. So the rule that Driver.cs is the only production file still holds. | 28655 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,585 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Engine/Driver.cs`
- `src/Salon.SourceControl.Simulated/SimulatedSourceControl.Scenarios.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.Scenarios.cs`
- `tests/Salon.Engine.Tests/UpToDateTests.cs`
