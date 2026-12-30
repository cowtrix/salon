---
task: 20261229-0123-reviewed
address: SAL-TK-1124
workflow: reviewed
steps: SAL-PL-102n
stopped: reviewed
started: 2026-12-28T14:23:21Z
ended: 2026-12-28T14:33:29Z
branch: sal/tk-1124
base: 44447dd086962555b3ef4d24e57257f67f3a0255
tokens: 217658
by-model: claude-opus-5-6=62876, claude-sonnet-5-6=91906
budget: 0
---

# Task 20261229-0123-reviewed

## Task

> A fault in how a plan's log is folded. No behaviour outside `PlanState` needs to change: everything that asks `PlanTask.Discarded` then answers rightly.
>
> Where to start
> - `src/Salon.Core/PlanRun.cs`, `PlanState.Apply`: the arm for `LandingMerged` (about line 1772) sets `LandedTasks = Tasks.Count`, and the arm for `LandingRejected` (about line 1787) uses that count twice, for `SentBack` and for `Tasks`. These two arms and the `LandedTasks` property (about line 1467) are the fault. Nothing else in `src` or `tests` reads `LandedTasks`, so it may be replaced by whatever holds the tasks that a rejection leaves alone.
> - `Startable` in the same file (about line 2075): why the step cannot start again. It refuses a step that any task holds, unless that task never began or is `Discarded`.
> - `IsDueOfPlan` in `src/Salon.Engine/LookSweep.cs`: read only. It counts 7 days from the event that made the task `Discarded`, so the pictures follow once the fold is right.
>
> Settled
> - What a landing holds is read from the order of the log. `TaskMerged` clears the landing that is shown or approved, so a task merged when `LandingMerged` is recorded is in that landing, and one not merged then is not. No commit is compared: `Salon.Core` does no I/O.
> - `PlanLandings.Reject` refuses while a task is neither merged nor dropped, so at a rejection each task is one or the other.
> - A task dropped before the last landing stays as it is. A task started after that landing is `Discarded` whether it was merged or dropped, as now.
> - A task that an earlier rejection discarded stays discarded, through later landings and rejections.
> - Where no landing has merged yet, a rejection discards every task, as now.
>
> Tests
> - The fold: beside the test that the step's line names, in `tests/Salon.Engine.Tests/PlanChangeTests.cs`. It applies events to `PlanState.Initial` in order. The new case has a second task dispatched before the first `LandingMerged` and merged after it. Check `Discarded`, `TaskOf` and the notes in `SentBack`, and that a task dropped before the landing is unchanged.
> - The step starting again: `After_a_rejected_landing_an_approved_proposal_of_the_same_steps_has_them_start_again` in the same file goes through the scheduler, the rejection and an approved change.
> - The pictures: `A_task_of_a_plan_set_back_or_declined_keeps_its_pictures_for_seven_days` in `tests/Salon.Engine.Tests/LookSweepTests.cs`, with its `Shown`, `Show`, `Approve`, `Picture` and `SweepAt`. In its plan, step `c` waits on nothing, so its task can start before gate `b` lands and merge after it. Check just before and at 7 days after the rejection, and that the landed task `t` is not set back.
>
> Done when each new test fails on the code as it stands and passes with the change, and the existing tests of rejected landings pass unchanged.
>
> The step's line, as the user approved it: **Set back work merged after a landing.** `PlanState` in `src/Salon.Core/PlanRun.cs` counts every task started before a landing as landed (`LandedTasks`), though the task may merge only after it. When the person then rejects a later gate, such a task is not marked `Discarded`: its step is unticked but cannot start again, and its `looks/` is never removed. A rejected landing now marks as `Discarded` each task that was started after the last landing, and each task that was neither merged nor dropped when that landing was recorded. The notes in `SentBack` follow the same rule. A task merged or dropped before the last landing stays as it is. No event changes, so existing logs are read by the new rule. Tests follow `A_gate_that_a_waiting_change_alters_is_not_shown_and_tasks_landed_are_not_discarded_by_a_later_rejection` in `tests/Salon.Engine.Tests/PlanChangeTests.cs`, and catch: a step that cannot start again after the rejection and an approved change, a landed task discarded, and pictures of such a task kept past 7 days.
>
> This is step SAL-PL-102n of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A rejected landing now marks work merged after the last landing as `Discarded`, so its step can start again and its `looks/` is removed after 7 days. I ticked SAL-PL-102n.  **The fix** (`src/Salon.Core/PlanRun.cs`) - The `LandedTasks` count is gone. Each `PlanTask` now has a `Landed` flag, set when a landing merges if the task is merged or dropped by then. - A rejection marks every task without that flag as `Discarded`, and keeps `SentBack` notes only for flagged tasks. - No event changes, so existing logs are read by the new rule.  **Tests** - **The fold** (`PlanChangeTests.cs`): covers the task merged late, a task merged before the landing, a task dropped before it, and the notes in `SentBack`. - **Starting again** (`PlanChangeTests.cs`): after the rejection and an approved change, step `c` is ready again. - **Pictures** (`LookSweepTests.cs`): they are kept just before 7 days, gone at 7 days, and the landed task `t` is not set back.  All three new tests fail with the old behaviour put back and pass with the fix. `PlanChangeTests`, `LookSweepTests`, `PlanLandingTests` and `PlanRunTests` pass (68 tests). I left the rest of the first tier to the `check` step.  I changed only files the plan lists for this step, apart from the tick in the plan document. I found no concept or manual text that needed changing. | 91906 | 587e7d07 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 125752 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,567 tests passed

## Tool calls

- implement attempt 1: `search_files` 19, `read_file` 10, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 7, `test` 1, 1 refused

## Friction

- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `tests/Salon.Engine.Tests/LookSweepTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
