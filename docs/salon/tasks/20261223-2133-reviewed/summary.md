---
task: 20261223-2133-reviewed
address: SAL-TK-744
workflow: reviewed
steps: SAL-PL-67j
stopped: reviewed
started: 2026-12-23T10:33:16Z
ended: 2026-12-23T10:55:38Z
branch: sal/tk-744
base: 848565ac99d2b221dd967b4e201de666e78c9b75
tokens: 249705
by-model: claude-opus-5-5=45056, claude-sonnet-5-5=159593
budget: 0
---

# Task 20261223-2133-reviewed

## Task

> Record what each wait in the machine's queue was for, and give branch checks a name and a wait of their own in the plan's log.
>
> Starting files and why:
> - `src/Salon.Core/ResourceBudget.cs`, both `Admitted` overloads (about lines 75-148). The machine-aware overload stops at the first waiter that does not fit. The test there is `claim.Any(c => c.Value > room...)`, which is the budget's memory or processors, or `machineDecides && wanted > free`, which is the machine's free memory. Have it also say which resource that first waiter lacks: memory within the budget, memory the machine has free, or processors. It may say this through a new method or result that wraps the admitted list. Keep the admitted list and the rule of who is admitted exactly as they are, since `QueueOrder` (from step SAL-PL-67a) and `QueueForecast` depend on them. Where several are lacking, choose a precedence and say it in a summary.
> - `src/Salon.Engine/ResourceQueue.cs`:
>   - `QueuePlace` (line 415, a record struct) gains the resource lacked.
>   - `ClaimAsync` (about lines 109-195) polls under the lock. On each poll, work out what the first in the order lacks, and add the time since the last poll to that resource's share.
>   - Return the shares with the claim, for example on `IResourceClaim`, or hand them to whoever is granted.
>   - The queue's file keeps its form.
> - `src/Salon.Core/Events.cs`, `ResourceGranted` (lines 499-510). Add how much of `WaitedMs` went by with the line held by each resource, as optional fields, so that a log written before the change still reads, with the fields null. You may give `ResourceQueued` the resource lacked at first as well.
> - `src/Salon.Engine/PlanBranches.cs`:
>   - `CheckRuns.RunAsync` (lines 19-112) takes `queued` and `granted` callbacks. `queued` fires once.
>   - The branch-check loop (about lines 498-540) passes step name `"plan"` (line 522), no callbacks, and `started` measured before the turn and the claim. `took.Add(new CheckTook(name, exit, elapsed))` (line 526) therefore counts the wait as the check's own time.
> - `src/Salon.Engine/Driver.cs`:
>   - `RunCheckAsync` (about lines 2979-3030) uses `of?.StepId ?? "plan"` and records `ResourceQueued` and `ResourceGranted` only when `of` is given.
>   - The after-merge branch check (about lines 2598-2665) calls it with `of: null` and records `CheckTook` the same way (line 2623) into `BranchChecked`.
>   - Also look at the call at about line 3192 and say what it is.
> - `src/Salon.Core/PlanChecksRun.cs` (`CheckTook`, line 5, whose `DurationMs` summary says the wait is included today, and `PlanCheckRow`) and `src/Salon.Core/PlanRun.cs` (`BranchChecked`, about line 392, `LandingChecked`, and the other `Took` lists at about lines 429, 505 and 654).
>
> Wanted:
> 1. `ResourceBudget` says what the first waiter in the order lacks, and `QueuePlace` carries it.
> 2. `ResourceGranted` records the share of the wait held by each resource.
> 3. A check of a plan's branch, whether for a landing, a taking in (both in `PlanBranches.cs`) or a task's merge (in `Driver.cs`), asks the queue under the step name `branch check`, a constant, and no longer as `plan`.
> 4. In the plan's log, beside each check's time, such a check records how long it waited and for what, with the shares by resource.
> 5. The time given as the check's own no longer includes the wait. Extend `CheckTook` with optional wait fields, or add a record beside it, and fix `CheckTook`'s summary.
> 6. A check that did not wait records no wait: the fields are null, or no record is written.
> 7. A plan log written before the change reads as before, with old `CheckTook` lacking the new fields.
> 8. Keep the task's own check-step events (`ResourceQueued` and `ResourceGranted` with `of`) working as now, plus the new shares.
>
> Tests, first tier:
> - In `tests/Salon.Engine.Tests/ResourceQueueTests.cs`: copy the tests around lines 183-193 and 355-361 that set `_readings.Now = new MemoryReading(...)` with the `Readings : IMachineReadings` fake (about line 321). Show that a wait held by the machine's free memory is told apart from a wait held by processors, both in `QueuePlace` and in the shares returned at the grant.
> - In `tests/Salon.Core.Tests/`: `ResourceBudget` names the lacking resource for each of the three cases.
> - On `SimulatedTestRepo`, beside `A_check_that_waits_records_its_place_and_then_the_grant_with_the_wait` and `A_check_that_does_not_wait_records_neither_event` in `tests/Salon.Engine.Tests/CheckQueueTests.cs`, with `FakeQueue` holding the claim:
>   - a branch check of a plan records in the plan's log how long it waited and for what, and its own time excludes the wait
>   - a branch check that did not wait records no wait
>   - the queue's request carries the step name `branch check`
>   - `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs` and `tests/Salon.Core.Tests/PlanChecksRunTests.cs` already build `CheckTook` and are places to extend.
> - A plan log line written before the change, with a `took` lacking the new fields, still folds.
>
> Settled: the queue's order and the reserve kept back are unchanged. Do not change the machine panel or `MachineFeed`, which belong to step SAL-PL-67k. `PlanCheckRow` may carry the wait for later display, but adds nothing to the page here.
>
> The step's line, as the user approved it: **Record what each wait was for.** `ResourceBudget.Admitted` says which resource the first waiter in the order lacks: memory within the budget, memory the machine has free, or processors. `QueuePlace` carries the answer, and `ResourceGranted` in `src/Salon.Core/Events.cs` records how much of the wait went by with the line held by each. A check of a plan's branch, for a landing, a taking in or a task's merge, records in the plan's log how long it waited and for what, beside the time the check took, and the time given as the check's own no longer includes the wait. Such a check asks the queue under the step name `branch check` and no longer as `plan`, in `PlanBranches.cs` and in `Driver.RunCheckAsync`. A log written before the change reads as before. Tests in the first tier, on `SimulatedTestRepo` where a repository is needed: a wait for the machine's free memory is told from a wait for processors; a plan's log says how long a branch check waited; a branch check that did not wait records no wait.
>
> This is step SAL-PL-67j of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-67j is built and ticked. The build passes, and the first-tier tests I selected pass: the check-queue, queue-estimate, budget, plan-checks-run, plan-checks-stopped, plan-checks-begun and check-turn tests. I did not run the process tier or the full first tier. The workflow's check step covers the full run.  **What changed** - **Which resource is lacking:** `ResourceBudget.Admit` is new and returns an `Admission` with the admitted list and a `Lack?`. `Admitted` now calls it, so the admitted list and the rule of who is admitted are unchanged. Precedence where several are lacking: the budget's memory, then processors, then the machine's free memory. - **Where the answer goes:** `QueuePlace` gains `Lacks`. - **Shares of the wait:** `ClaimAsync` adds the time since each poll to the resource the line was held by at the previous poll. It returns the totals as `WaitShares(BudgetMemoryMs, MachineMemoryMs, ProcessorsMs)` on `IResourceClaim.Waited`. The default is null, so existing fakes still compile. The queue's file keeps its form. - **Events:** `ResourceGranted` gains an optional `Shares`. I left `ResourceQueued` alone. - **Step name:** the three branch-check callers now ask the queue as `branch check`, from the constant `CheckRuns.BranchCheckStep`. They are the landing and taking-in loop in `PlanBranches.cs` and the task's merge through `Driver.RunCheckAsync` with `of: null`. - **Wait recorded in the plan's log:** a new `CheckWait` helper adds up the wait and shares over every run of a check, including its reruns. `CheckTook` gains `WaitedMs` and `WaitedFor`, both null for a check that did not wait. `DurationMs` now leaves the wait out, and its summary says so. `PlanCheckRow` carries both fields, with nothing added to the page. - **Old logs:** a `took` without the new fields reads as before. - **Docs:** I added a paragraph to `SAL-CN-6-claim.md`.  **Tests added** - `ResourceBudgetTests` covers each of the three lacks, the precedence, and nothing lacked. - `QueueEstimateTests` covers `QueuePlace.Lacks` for all three cases, and the shares at the grant for machine memory versus processors. - `CheckQueueTests` covers a task's merge check that waited and a landing check that did not. It checks the wait, the shares, the own time, no wait recorded when there was none, the `branch check` step name, and the task's own `ResourceGranted` carrying the shares. - `PlanChecksRunTests` covers an old `took` line and a new one.  **Line 3192 in `Driver.cs`:** it is `RunOnBaseAsync`. It runs the task's check on the base commit under the task's own step and attempt (`of` is given), and records nothing in the plan's log. It is not a branch check, so I left it as it was.  **Not verified** - The share tests for machine memory versus processors move a fake clock and wait 300 ms of real time for at least one poll, so they depend on a poll happening in that time. - The time-exclusion assertion compares `DurationMs` with `WaitedMs` on a real clock.  **Other notes** - The turn wait in `CheckTurn` is still counted in `DurationMs`. Only the queue wait is taken out. - I added no packages or project references. | 134727 | ef9689ba |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.ToolQueueTests.The_real_queue_tells_the_…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-67j is built and ticked. The one test that failed the check, `ToolQueueTests.The_real_queue_tells_the_first_time_a_caller_is_found_waiting_and_never_when_granted_at_once`, now passes. I ran all of `ToolQueueTests` (28 pass) and the tests I selected last attempt. I did not run the full first tier or the process tier; the workflow's check covers the full first-tier run.  **Fix this attempt:** the test expected `new QueuePlace(1, 1)`. The queue now sets `Lacks` to `Lack.BudgetMemory` there, because the second claim waits for the budget's memory. The test now expects `new QueuePlace(1, 1) { Lacks = Lack.BudgetMemory }`.  **What the work does** - **Which resource is lacking:** `ResourceBudget.Admit` is new. It returns an `Admission` with the admitted list and a `Lack?`. `Admitted` now calls it, so the admitted list and the rule of who is admitted are unchanged. Where several resources are lacking, the precedence is the budget's memory, then processors, then the machine's free memory. - **`QueuePlace`:** it gains `Lacks`. - **Shares of the wait:** on each poll, `ClaimAsync` adds the time since the previous poll to the resource that held the line then. It returns the totals as `WaitShares(BudgetMemoryMs, MachineMemoryMs, ProcessorsMs)` on `IResourceClaim.Waited`. The default is null, so existing fakes still compile. The queue's file keeps its form. - **Events:** `ResourceGranted` gains an optional `Shares`. I left `ResourceQueued` alone. The task's own check-step events work as before, plus the shares. - **Step name:** the three branch-check callers ask the queue as `branch check`, from the constant `CheckRuns.BranchCheckStep`. They are the landing and taking-in loop in `PlanBranches.cs`, and a task's merge through `Driver.RunCheckAsync` with `of: null`. - **Plan's log:**   - A new `CheckWait` helper adds up the wait and shares over every run of a check, reruns included.   - `CheckTook` gains `WaitedMs` and `WaitedFor`. Both are null for a check that did not wait.   - `DurationMs` now leaves the queue wait out, and its summary says so.   - `PlanCheckRow` carries both fields, and nothing is added to the page. - **Old logs:** a `took` without the new fields still reads, with those fields null. - **Line 3192 in `Driver.cs`:** it is `RunOnBaseAsync`. It runs the task's check on the base commit under the task's own step and attempt (`of` is given), and records nothing in the plan's log. It is not a branch check, so I left it as it was. - **Docs:** I added a paragraph to `SAL-CN-6-claim.md`. - **Tests added:**   - `ResourceBudgetTests`: each of the three lacks, the precedence, and nothing lacked.   - `QueueEstimateTests`: `QueuePlace.Lacks` for all three cases, and the shares at the grant for machine memory versus processors.   - `CheckQueueTests`:     - a task's merge check that waited, and a landing check that did not     - the wait and its shares     - the check's own time     - no wait recorded when there was none     - the `branch check` step name     - the task's own `ResourceGranted` carrying the shares   - `PlanChecksRunTests`: an old `took` line and a new one.  **Not verified** - The share tests for machine memory versus processors move a fake clock and wait 300 ms of real time for at least one poll. They depend on a poll happening in that time. - The time-exclusion assertion compares `DurationMs` with `WaitedMs` on a real clock. - The turn wait in `CheckTurn` is still counted in `DurationMs`. Only the queue wait is taken out.  I added no packages or project references. | 24866 | 47667b45 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Turn wait still counts as the check's own time   `CheckWait.Took` in `src/Salon.Engine/PlanBranches.cs` subtracts only the queue wait. The span from `started` still includes waiting in `CheckTurn.TakeAsync`, and the task text pointed out that `started` is measured before both the turn and the claim. The plan line speaks of waits for a resource, so leaving the turn wait in fits the step. Still, the time given as the check's own is not yet the check's alone. A later step could record the turn wait beside the queue wait. - follow-up: Merge-check test compares times on a real clock   `A_branch_check_of_a_tasks_merge_records_how_long_it_waited...` in `tests/Salon.Engine.Tests/CheckQueueTests.cs` asserts `DurationMs < WaitedMs`, with a hold of about 300 ms of real time. The simulated check is quick, so this should hold, but on a heavily loaded machine it could come close. A longer hold would leave more margin. Its `Assert.All` over `ResourceGranted` would also pass if there were no events. In practice the direct workflow's check step produces one. - unverified: Process tier not run   The change does not touch what starts git, salon or a server, so I ran only the first-tier selection. ResourceBudgetTests, QueueEstimateTests, CheckQueueTests, PlanChecksRunTests, PlanChecksBegunTests and ToolQueueTests all passed: 105 tests. | 90112 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.ToolQueueTests.The_real_queue_tells_the_…`. It was run twice: Salon.Engine.Tests.ToolQueueTests.The_real_queue_tells_the_first_time_a_caller_is_found_waiting_and_never_when_granted_at_once alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,983 tests passed

## Tool calls

- implement attempt 1: `read_file` 21, `search_files` 13, `build` 1, `list_files` 1, `test` 1, `plan_step` 1
- implement attempt 2: `read_file` 1, `search_files` 2, `test` 1
- review attempt 1: `read_file` 4, `search_files` 2, `test` 1

## Loops

- check back to implement, iteration 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Turn wait still counts as the check's own time   `CheckWait.Took` in `src/Salon.Engine/PlanBranches.cs` subtracts only the queue wait. The span from `started` still includes waiting in `CheckTurn.TakeAsync`, and the task text pointed out that `started` is measured before both the turn and the claim. The plan line speaks of waits for a resource, so leaving the turn wait in fits the step. Still, the time given as the check's own is not yet the check's alone. A later step could record the turn wait beside the queue wait. - follow-up: Merge-check test compares times on a real clock   `A_branch_check_of_a_tasks_merge_records_how_long_it_waited...` in `tests/Salon.Engine.Tests/CheckQueueTests.cs` asserts `DurationMs < WaitedMs`, with a hold of about 300 ms of real time. The simulated check is quick, so this should hold, but on a heavily loaded machine it could come close. A longer hold would leave more margin. Its `Assert.All` over `ResourceGranted` would also pass if there were no events. In practice the direct workflow's check step produces one. - unverified: Process tier not run   The change does not touch what starts git, salon or a server, so I ran only the first-tier selection. ResourceBudgetTests, QueueEstimateTests, CheckQueueTests, PlanChecksRunTests, PlanChecksBegunTests and ToolQueueTests all passed: 105 tests."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanChecksRun.cs`
- `src/Salon.Core/ResourceBudget.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `tests/Salon.Core.Tests/PlanChecksRunTests.cs`
- `tests/Salon.Core.Tests/ResourceBudgetTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
