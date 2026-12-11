---
task: 20261211-1359-reviewed
address: SAL-TK-307
workflow: reviewed
steps: SAL-PL-26f
stopped: reviewed
started: 2026-12-11T02:59:51Z
ended: 2026-12-11T03:13:44Z
branch: sal/tk-307
base: bb5372d67f52978fdabb8ccf308953c65fef2176
tokens: 250663
by-model: claude-opus-5-5=58390, claude-sonnet-5-5=133883
budget: 0
---

# Task 20261211-1359-reviewed

## Task

> Tasks of a plan tick steps in the plan's document, so a task can conflict with its plan's branch in that document alone. Today this costs one of the task's two conflict tries and runs an author with nothing to do, or holds the merge. Make salon merge it itself.
>
> What is wanted:
> - Where a task conflicts with its plan's branch only in the plan's document, and salon can write the document with the ticks and splits of both sides (`DocumentAgain`, `src/Salon.Core/TaskPlanChanges.cs`), `src/Salon.Engine/Driver.cs` makes the merge itself. No author, check or review runs again, and the conflict does not count towards `ConflictsResolved`.
> - It does so also where both tries are used, and where the workflow has no loop to an author.
> - The rule holds both before the task ends (`TakeInConflict`) and as salon merges the ended task (`MergeIntoPlan`), there under the lock of the plan's log.
> - Where salon cannot write the document, the task escalates, or its merge is held, as before. A conflict in any other file, alone or beside the document, is handled as before.
>
> Points to watch:
> - After salon's own merge the task's head changes with no step having seen it. `MergeIntoPlan` holds a merge whose branch tip differs from the head the log records, so the new head has to be recorded. `FinishEscalated`, `Retry` and `BringUpToDate` read the same log.
> - A run cut off between moving the task's branch and logging it is today handled in `TakeInConflict` (`tip != head`) by sending it through an author. A merge salon makes alone needs its own handling of that.
> - `SimulatedTestRepo` merges by whole file, so any two ticks conflict there.
>
> Tests, on `SimulatedTestRepo` in the first tier: `tests/Salon.Engine.Tests/PlanTickConflictTests.cs` asserts today's behaviour for two cases (a second tick after a conflict in `src` escalates the task; a tick after the last step holds the merge), and `PlanConflictTests.cs` beside it has a case of a tick that runs an author. Change them to assert the new behaviour, and add one for a task that split its step. No test may still expect a step to run for a conflict in the plan's document alone.
>
> The section "Conflicts and mends" of `docs/salon/concepts/SAL-CN-9-plan-branch.md` is to say how a task's own conflict is resolved, and what salon does for the document alone.
>
> The step's line, as the user approved it: **Salon merges a tick conflict.** Where a task conflicts with its plan's branch only in the plan's document, and salon can write the document with the ticks of both sides, `src/Salon.Engine/Driver.cs` makes the merge itself. No author, check or review runs again, and the conflict does not count towards the limit of two. The merge is made where the task has used both tries, and where the task's workflow has no loop to an author. The rule holds both before the task ends and as salon merges the ended task, under the lock of the plan's log. Where salon cannot write the document, the task escalates, or its merge is held, as before. A conflict in any other file is handled as before. The tests in `PlanConflictTests.cs` and `PlanTickConflictTests.cs` under `tests/Salon.Engine.Tests` assert the new behaviour for both cases of SAL-PL-26a, and for a task that split its step. The section "Conflicts and mends" of `docs/salon/concepts/SAL-CN-9-plan-branch.md` says how a task's own conflict is resolved, and what salon does for the document alone.
>
> This is step SAL-PL-26f of the plan in docs/salon/plans/SAL-PL-26-waiting-tasks-show-and-ticks-merge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now merges a conflict in the plan's document by itself, and step `SAL-PL-26f` is ticked. The selected test classes passed (276 tests in the first tier). I did not run the process tier, since nothing here changes what starts git, salon or a server.  **What changed** - **When salon merges (`src/Salon.Engine/Driver.cs`):** if the plan's document is the only file in conflict and `DocumentAgain` can write it, salon makes the merge. It does this before the task ends, and again under the plan log's lock as the ended task is merged. It ignores the two-try limit and needs no loop back to an author. - **Recording the new head:** salon logs the merge as `BroughtUpToDate`, not `ConflictBegun`, so it does not count as a conflict try. The task's summary will list it under "Brought up to date". - **Cut-off runs:** if a run stops after moving the task's branch but before logging it, either path now records the merge instead of running an author or holding it as a moved branch. - **Otherwise:** if salon cannot write the document, or any other file conflicts, the task escalates or its merge is held as before. - **Docs:** "Conflicts and mends" in `SAL-CN-9-plan-branch.md` now has one part for a task's own conflict and one for the plan's branch against the repository's. I also updated the comments on the two events in `src/Salon.Core/Events.cs`.  **Tests** - `PlanTickConflictTests.cs` now covers:   - a tick after both tries are used;   - a tick between the last step and the merge;   - a task that split its step;   - the two held cases;   - a run cut off on each path. - In `PlanConflictTests.cs`, the adjacent-ticks case now expects no step to run again, with and without a loop to an author. | 133883 | 66fb8a91 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Driver.cs: `MergeTicks` runs before the limit check, the author lookup and the scope check in `TakeInConflict`. So a conflict in the plan's document alone is merged by salon without counting towards `ConflictsResolved`, and without needing a loop to an author. It is recorded as `BroughtUpToDate`, which moves `Head` and `BaseCommit`. In `MergeIntoPlan` the same merge is made inside the `log.Append` callback, under the lock of the plan's log, and the local `tip`/`head` are reset afterwards so the merge into the plan goes ahead. Where `DocumentAgain` fails, or another file conflicts too, `MergeTicks` does nothing and the old path runs: the task escalates or its merge is held. - Cut-off runs: `TakeUpTickMerge` records a tick merge that was left on the task's branch but never logged. It does so both in `TakeInConflict` (the `tip != head` branch) and in `MergeIntoPlan`, so such a merge is not sent to an author. Both cases are tested and fail under the old code (`A_driver_that_dies_after_salon_merged_a_tick_and_before_saying_so_leaves_a_task_that_is_merged`). - Retry and escalation: `BroughtUpToDate` sets `BroughtUpSinceEscalated`, but every later `Escalated` resets it. A tick merge made before a later escalation therefore does not by itself make a retry run steps again. - Tests: the PlanConflictTests case now asserts no `ConflictBegun` and attempts of (1,1,1), both with and without a loop to an author. In PlanTickConflictTests, the first case now resolves two conflicts in src and then has a tick merged by salon. The second now merges a tick that lands after the last step instead of holding the merge. A new case covers a task that split its step and checks the parts on the plan's branch. A new theory checks that the merge is held where salon cannot write the document, or where src conflicts too. Each test's expected values would fail under the old behaviour. No test still expects a step to run for a conflict in the plan's document alone. The existing test `A_document_that_cannot_be_written_with_the_tasks_ticks_escalates` still covers the escalation before the task ends. - Minor: where the document cannot be written, `TakeInConflict` now calls `DocumentAgain` twice, once in `MergeTicks` and once in the old path. This is harmless and not worth a change. - The new subsection "A task's own conflict" in SAL-CN-9 describes the code accurately. Plan step f is ticked, and is built in full. - I ran PlanTickConflictTests and PlanConflictTests: 24 passed. I did not run the process tier; nothing in the change starts a process. | 116780 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,843 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Driver.cs: `MergeTicks` runs before the limit check, the author lookup and the scope check in `TakeInConflict`. So a conflict in the plan's document alone is merged by salon without counting towards `ConflictsResolved`, and without needing a loop to an author. It is recorded as `BroughtUpToDate`, which moves `Head` and `BaseCommit`. In `MergeIntoPlan` the same merge is made inside the `log.Append` callback, under the lock of the plan's log, and the local `tip`/`head` are reset afterwards so the merge into the plan goes ahead. Where `DocumentAgain` fails, or another file conflicts too, `MergeTicks` does nothing and the old path runs: the task escalates or its merge is held. - Cut-off runs: `TakeUpTickMerge` records a tick merge that was left on the task's branch but never logged. It does so both in `TakeInConflict` (the `tip != head` branch) and in `MergeIntoPlan`, so such a merge is not sent to an author. Both cases are tested and fail under the old code (`A_driver_that_dies_after_salon_merged_a_tick_and_before_saying_so_leaves_a_task_that_is_merged`). - Retry and escalation: `BroughtUpToDate` sets `BroughtUpSinceEscalated`, but every later `Escalated` resets it. A tick merge made before a later escalation therefore does not by itself make a retry run steps again. - Tests: the PlanConflictTests case now asserts no `ConflictBegun` and attempts of (1,1,1), both with and without a loop to an author. In PlanTickConflictTests, the first case now resolves two conflicts in src and then has a tick merged by salon. The second now merges a tick that lands after the last step instead of holding the merge. A new case covers a task that split its step and checks the parts on the plan's branch. A new theory checks that the merge is held where salon cannot write the document, or where src conflicts too. Each test's expected values would fail under the old behaviour. No test still expects a step to run for a conflict in the plan's document alone. The existing test `A_document_that_cannot_be_written_with_the_tasks_ticks_escalates` still covers the escalation before the task ends. - Minor: where the document cannot be written, `TakeInConflict` now calls `DocumentAgain` twice, once in `MergeTicks` and once in the old path. This is harmless and not worth a change. - The new subsection "A task's own conflict" in SAL-CN-9 describes the code accurately. Plan step f is ticked, and is built in full. - I ran PlanTickConflictTests and PlanConflictTests: 24 passed. I did not run the process tier; nothing in the change starts a process."

## Files reported changed

- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/PlanTickConflictTests.cs`
