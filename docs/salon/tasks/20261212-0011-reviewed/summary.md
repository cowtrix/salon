---
task: 20261212-0011-reviewed
address: SAL-TK-328
workflow: reviewed
steps: SAL-PL-27a
stopped: reviewed
started: 2026-12-11T13:11:17Z
ended: 2026-12-11T13:32:50Z
branch: sal/tk-328
base: 0bbdc27ca2ce32f97132ce8ef9007cc73d0628b7
tokens: 274928
by-model: claude-opus-5-5=48418, claude-sonnet-5-5=178092
budget: 0
---

# Task 20261212-0011-reviewed

## Task

> The bug: two tasks of one plan that split parts of one step from the same commit each pick the same new part number, because each sees only its own copy of the plan's document. The second to merge escalates with "Part r.12 was written on both sides." (`TaskPlanChanges.Redo`, src/Salon.Core/TaskPlanChanges.cs, the loop over `partsNow`), though only the number conflicts. Do what your step's line says.
>
> What to watch, from reading the code (nothing was built or run):
> - `Redo` writes each new part's lines straight from the task's document (`Written`). An `after` that names a renumbered part must be rewritten only in the lines the task writes, both its new parts and the existing parts it changed (written by the earlier loop over `partsWere`). An `after` in the other side's parts that names the old number means their part and stays.
> - A new number must be free in the branch's document and must not collide with another part the task is adding: a task may add r.12 and r.13 when the branch already has an r.12. So settle the whole old-to-new mapping before writing any line.
> - A part with the same number that says the same is still taken as already there, not renumbered. The existing "changed on both sides" refusals stay.
> - `Redo` is reached from src/Salon.Engine/Driver.cs (`DocumentAgain`, from `MergeTicks` and the conflict path), only when git reports a conflict in the document. If the two splits are far enough apart in the file, git may merge them cleanly and leave one number on two parts, with `Redo` never called (`MergeIntoPlan`). The line's condition holds there too: check it and cover it. The simulated repository merges by whole file, so a test on it always conflicts and will not show this case.
> - `MergeIntoPlan` reports the split to the plan's owner with `TaskPlanChanges.Split` read from the task's own head, so it would name the old numbers. The parts it names should be those written on the plan's branch, also when a merge cut off before it was recorded is found already made.
>
> How to tell it is done: the first-tier test your line describes (tests/Salon.Engine.Tests/PlanTickConflictTests.cs has the pattern: `Approved()`, a `FakeAttempt` calling `PlanStepTool` with `split`, and `Meanwhile` to move the plan's branch) shows both tasks merged, no escalation, no number twice on the branch, and each task's parts present. Unit tests of `Redo` can go in tests/Salon.Core.Tests/ConflictResolutionTests.cs, including the `after` renaming and the cases that still refuse. The project builds and its tests pass. The concept document is another step's work; leave it.
>
> The step's line, as the user approved it: **A new part that is taken is renumbered.** Where a part that the task added is not in the branch's document as written, and its number is taken there by a different part, `TaskPlanChanges` in `src/Salon.Core/TaskPlanChanges.cs` writes the task's part under the next number free in the branch's document. An `after` of the task's document that names the old number names the new one. A part that is ticked on both sides, or that is changed on both sides, still escalates. A test on `SimulatedTestRepo` in the first tier gives two tasks that each split a part of one step, from one commit, into new parts of one number, and both merge without escalating.
>
> This is step SAL-PL-27a of the plan in docs/salon/plans/SAL-PL-27-split-parts-share-a-number.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A new part whose number another task has taken is now written under the next free number, and both tasks merge without escalating. I've ticked `SAL-PL-27a`. The build passes and the tests I ran by name pass, including the new git tests. I didn't run the whole suite.  **What changed** - **Renumbering** (`src/Salon.Core/TaskPlanChanges.cs`): `Redo` works out every old-to-new number before writing any line. It then rewrites `after` only in the lines the task writes. A part that is already there as written isn't added again, and a part ticked or changed on both sides still escalates. - **Clean git merges** (`src/Salon.Engine/Driver.cs`): where two splits are far apart in the file, git merges them with no conflict and leaves one number on two parts. Salon now catches this in three places:   - the merge into the plan's branch;   - a merge that conflicts in other files;   - bringing an escalated task up to date. - **What the owner is told:** the part numbers reported are the ones on the plan's branch. - **If it can't be written:** where a clean merge would number a part twice and the document can't be rewritten, the merge is held with the reason rather than landing the duplicate.  **Tests** - Unit tests for `Redo` are in `ConflictResolutionTests`. - The first-tier test your step describes is in `PlanTickConflictTests`. - `PlanSplitMergeTests` is new and in the process tier, so no workflow check runs it. It needs real git because the simulated repository merges whole files and so always reports a conflict.  **Not covered by a test** - A merge that conflicts in other files while the document merges cleanly with a duplicate number. - Being cut off partway through any of the new clean-merge paths. I extended the existing recovery code for this, but haven't exercised it.  The concept document, `SAL-CN-8-plan-step.md`, is left for step `SAL-PL-27b`. It should say that a part's number may change when it is merged, where another task has taken that number. | 178092 | c6bfe9f1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against SAL-PL-27a. `TaskPlanChanges.Redo` (src/Salon.Core/TaskPlanChanges.cs) now works out the whole renumbering in `Renumbered` before it writes any line. A new number is past every number in both the branch's document and the task's own parts, so it collides with neither. A part that says the same as the one already there is still treated as present. An `after` is renamed only in lines the task writes, both its new parts and the existing parts it changed. The branch's own `after c.3` is left as it is. The 'changed on both sides' refusals are unchanged. - The clean-merge case the brief warned about is handled. `TaskPlanChanges.NumberedTwice` sends a conflict-free merge through `MergeTicks`/`DocumentAlone` in `MergeIntoPlan`, and through a rewrite after the merge in `BringUpToDate`. `MergeIn` falls back to `MergeCommits` when `MergeMarked` returns null. That fallback is right: the `ISourceControl` contract says `MergeMarked` returns null when nothing conflicts. `MergeUnder` recognises an up-to-date merge that has the rewrite commit on top of it. - The owner's report of parts uses the branch's numbers. After `MergeTicks`, `State.BaseCommit` and `State.Head` belong to the rewritten merge, so `Split` reads the new numbers. The first-tier test checks this: `merged.Parts` holds c.4. - Tests ask what was required. The first-tier `PlanTickConflictTests.Two_tasks_that_split_parts_of_one_step_from_one_commit_are_both_merged_with_a_number_each` runs on SimulatedTestRepo, and its expected values come from the task. The `ConflictResolutionTests` unit tests cover the `after` renaming, a part already present, and the cases that still refuse. The new process-tier `PlanSplitMergeTests` says why it needs git: the simulated repository merges whole files. I ran the three classes by name, including the process tests, and all 17 passed. - Minor, not blocking: `NumberedTwice` does not check whether the two parts say the same, so it is also true when the branch already holds the task's identical parts. The `!within` guards added at Driver.cs:1944 and :1965 keep this harmless, and `Redo` treats such a part as already present. - Minor, not blocking: at Driver.cs:1967, if `MergeTicks` failed because `MergeIn` returned null rather than because `Redo` refused, the held message ends 'salon cannot write it again: ' with no reason. This is unlikely, since `MergeCommits` rarely fails there. - Minor, outside this change: catching `IOException`, `UnauthorizedAccessException` and `JsonException` in `BringUpToDate` (Driver.cs:2236) follows from the new read of `Plan?.State()`. It matches the catch in `MergeIntoPlan`. - Plan: step a is ticked whole. It is built whole. The concept document was left to another step, as the brief said. | 96836 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,848 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 5, `report` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- Correct and complete against SAL-PL-27a. `TaskPlanChanges.Redo` (src/Salon.Core/TaskPlanChanges.cs) now works out the whole renumbering in `Renumbered` before it writes any line. A new number is past every number in both the branch's document and the task's own parts, so it collides with neither. A part that says the same as the one already there is still treated as present. An `after` is renamed only in lines the task writes, both its new parts and the existing parts it changed. The branch's own `after c.3` is left as it is. The 'changed on both sides' refusals are unchanged. - The clean-merge case the brief warned about is handled. `TaskPlanChanges.NumberedTwice` sends a conflict-free merge through `MergeTicks`/`DocumentAlone` in `MergeIntoPlan`, and through a rewrite after the merge in `BringUpToDate`. `MergeIn` falls back to `MergeCommits` when `MergeMarked` returns null. That fallback is right: the `ISourceControl` contract says `MergeMarked` returns null when nothing conflicts. `MergeUnder` recognises an up-to-date merge that has the rewrite commit on top of it. - The owner's report of parts uses the branch's numbers. After `MergeTicks`, `State.BaseCommit` and `State.Head` belong to the rewritten merge, so `Split` reads the new numbers. The first-tier test checks this: `merged.Parts` holds c.4. - Tests ask what was required. The first-tier `PlanTickConflictTests.Two_tasks_that_split_parts_of_one_step_from_one_commit_are_both_merged_with_a_number_each` runs on SimulatedTestRepo, and its expected values come from the task. The `ConflictResolutionTests` unit tests cover the `after` renaming, a part already present, and the cases that still refuse. The new process-tier `PlanSplitMergeTests` says why it needs git: the simulated repository merges whole files. I ran the three classes by name, including the process tests, and all 17 passed. - Minor, not blocking: `NumberedTwice` does not check whether the two parts say the same, so it is also true when the branch already holds the task's identical parts. The `!within` guards added at Driver.cs:1944 and :1965 keep this harmless, and `Redo` treats such a part as already present. - Minor, not blocking: at Driver.cs:1967, if `MergeTicks` failed because `MergeIn` returned null rather than because `Redo` refused, the held message ends 'salon cannot write it again: ' with no reason. This is unlikely, since `MergeCommits` rarely fails there. - Minor, outside this change: catching `IOException`, `UnauthorizedAccessException` and `JsonException` in `BringUpToDate` (Driver.cs:2236) follows from the new read of `Plan?.State()`. It matches the catch in `MergeIntoPlan`. - Plan: step a is ticked whole. It is built whole. The concept document was left to another step, as the brief said."

## Files reported changed

- `src/Salon.Core/TaskPlanChanges.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/ConflictResolutionTests.cs`
- `tests/Salon.Engine.Tests/PlanSplitMergeTests.cs`
- `tests/Salon.Engine.Tests/PlanTickConflictTests.cs`
