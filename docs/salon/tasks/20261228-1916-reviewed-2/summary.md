---
task: 20261228-1916-reviewed-2
address: SAL-TK-1088
workflow: reviewed
stopped: gate
started: 2026-12-28T08:16:09Z
ended: 2026-12-28T08:25:48Z
branch: sal/tk-1088
base: abe4e12ca5c1419886ed92304ddd664e350e9ca8
tokens: 237325
by-model: claude-opus-5-6=74779, claude-sonnet-5-6=87767
budget: 0
---

# Task 20261228-1916-reviewed-2

## Task

> A task that the person declines can go on to run another step, if a budget raise reaches it at the wrong moment. This came from the review of SAL-TK-1069. It was found by reading the code and has not been reproduced, so write the failing test first.
>
> HOW IT HAPPENS
> - Another process may raise the budget of a task while a driver holds it. The raise is kept beside the task, and the holder records it later.
> - In `src/Salon.Engine/Driver.cs`, `ActAsync` (about 1206-1227) works out the act's event once, `var made = move(task)`, and then loops: `while (!task.AppendPastKept(made)) { task.TakeIn(); }`. `AppendPastKept` refuses while a kept raise is pending, and `TakeIn` records that raise.
> - `GiveUpAsync` (about 1118-1156) works out its `GivenUp` event from `task.State`. Say the task had stopped at its own budget, and a raise is kept between the opening of the task and the append. `TakeIn` then records `BudgetRaised`, which sets the task running again, and the `GivenUp` made for the stopped task is appended after it.
> - `src/Salon.Core/Planner.cs` (about 36-51) looks at `GivenUp` only for stopped outcomes. A running task with `GivenUp` set therefore goes on to start the next step, although the person declined it.
>
> WHAT IS WANTED
> A declined task runs no further step and finishes as given up, whatever raise arrives while it is being declined. Two ways to mend it, for you to judge: work the move out again from the task's new state after each `TakeIn`, or have the planner finish any task that has `GivenUp` set. If you take the first, see that the other callers of `ActAsync` stay right when their move is worked out twice.
>
> START WITH
> - `src/Salon.Engine/Driver.cs`: `GiveUpAsync`, `ActAsync`, and `TakeIn` and `AppendPastKept` in the nested `Work` (about 1459-1510).
> - `src/Salon.Core/Planner.cs`: where `GivenUp` is read.
> - `tests/Salon.Engine.Tests/RaisingTests.cs`: copy its helpers `Made`, `Start` and `LeftKept`, and the test `A_raise_left_unrecorded_on_a_task_that_stopped_at_its_budget_has_it_go_on`.
>
> SETTLED
> - A raise on a stopped task that is not declined still has it go on, as that test says.
> - A refused act may record a raise and leave the task stalled until it is resumed. That is by design, by the comments in `PauseMoves.LetGo` and `Work.DisposeAsync`. Leave it.
>
> DONE WHEN
> - A test keeps a raise on a task stopped at its budget after the decline has opened the task and before its event is appended. It expects no provider request after the decline, and the task finished as given up. It fails without the mend.
> - The raise is still recorded once, not lost.
> - The build and tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A declined task now runs no further step, even if a budget raise is kept while it is being declined.  **Reproduced first.** The new test in `tests/Salon.Engine.Tests/RaisingTests.cs` keeps a raise after the decline has opened the task and before its event is appended. Without the mend it failed with 2 provider requests instead of 1: the review step ran after the decline.  **Mend.** In `src/Salon.Core/Planner.cs`, any task with `GivenUp` set now finishes, whatever raise set it running again. It finishes as escalated, so a task declined at its budget ends that way in this race, not as budget exceeded.  I chose this over working the move out again in `ActAsync`. That would break `RaiseStoppedBudgetAsync`: after the person's raise was taken in, the Desk's or plan owner's raise would be refused and the task left stalled.  **Test seam.** I added `DriverPoint.BeforeMoveRecorded` in `src/Salon.Engine/Driver.cs` so the test can make the raise at that exact moment.  **Checked.** The build passes. A selection of tests, including `RaisingTests` with the new one, passed (319 tests). The test also checks that the task finishes as given up and the raise is recorded once, leaving a budget of 150.  I did not run the whole first tier, which the `check` step runs next. I did not run the process tier, because nothing that starts git, salon or a server changed. | 87767 | 62fd5cde |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: GiveUpAsync's comment omits the raise that crosses it   The summary comment of `GiveUpAsync` in `src/Salon.Engine/Driver.cs` says a task that stopped for budget ends "with the outcome it waited with". Where a kept raise is recorded during the decline, the task now ends as `Escalated`, not `BudgetExceeded`, through the new branch in `src/Salon.Core/Planner.cs`. That outcome is sound: `BudgetRaised` has cleared the stop, and a running task that is declined also ends as escalated. Only the comment does not say so. A clause there would do when the method is next changed. | 149558 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,483 tests passed

## Tool calls

- implement attempt 1: `search_files` 8, `read_file` 11, `test` 2, `build` 1
- review attempt 1: `read_file` 10, `search_files` 6, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: GiveUpAsync's comment omits the raise that crosses it   The summary comment of `GiveUpAsync` in `src/Salon.Engine/Driver.cs` says a task that stopped for budget ends "with the outcome it waited with". Where a kept raise is recorded during the decline, the task now ends as `Escalated`, not `BudgetExceeded`, through the new branch in `src/Salon.Core/Planner.cs`. That outcome is sound: `BudgetRaised` has cleared the stop, and a running task that is declined also ends as escalated. Only the comment does not say so. A clause there would do when the method is next changed."

## Files reported changed

- `src/Salon.Core/Planner.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Engine.Tests/RaisingTests.cs`
