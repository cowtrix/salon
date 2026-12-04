---
task: 20261204-1124-reviewed
address: SAL-TK-167
workflow: reviewed
steps: SAL-PL-12b
stopped: reviewed
started: 2026-12-04T00:24:46Z
ended: 2026-12-04T01:12:11Z
branch: sal/tk-167
base: b88c331a2c906310e64c7552e8fee5acde40ac22
tokens: 505661
budget: 0
---

# Task 20261204-1124-reviewed

## Task

> Build step SAL-PL-12b of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md: a task's budget is counted in weighted tokens. The step's line, added to this brief, is the full requirement. Read the plan's "Decided" and "The author's choices" too. Line numbers below are as the plan's branch stood when this was written.
>
> SAL-PL-12a is merged and gives you:
> - `Spending.Weighted` (from a list of `Spent`, or from tokens summed by model; sums in decimal and rounds up once) and `Spending.ByModel`, in src/Salon.Core/Spending.cs. Use these. Sum unrounded and round once for each figure you give (task, model, step).
> - src/Salon.Engine/SpendingLimit.cs: how plans do it. It reads the main checkout's salon.json (`MainRoot`, `WeightsFile`), turns IO errors into `SalonSetupException`, has `TryPlan` returning null when the file cannot be read, and never falls back to weight 1. src/Salon.Host/FolderTaskFeed.cs already stamps `WeightsFile` to re-read plan escalations.
>
> Where things are:
> - TaskState.cs: `TokensUsed` (about lines 150 and 222). Keep unweighted tokens by model instead, a report with no model included.
> - Planner.cs: `OverBudget` and `StopForBudget` (about lines 58, 98, 109) use `TokensUsed`. Its only production caller is Driver.cs `LoopAsync` (about line 939). The weights must be read at the time of counting, from the main checkout, not a task's worktree; check what root the Driver's repository gives. `LimitNow` there shows how an unreadable file is met for the limit.
> - Driver.cs `RaiseBudgetAsync` (about line 642): compares `Budget + tokens` with `TokensUsed`.
> - OwnerRoom.cs `add_budget` (about line 212): compares with `BudgetStop.Used` and `stop.Budget`, which are what the log recorded. It must instead hold the addition against the task's weighted use when asked, and still refuse an addition that is not more than none. Its view is built about line 465 without a configuration. The ask is carried out later through `RaiseBudgetAsync`, which may by then refuse.
> - TaskView.cs: `TokensUsed`, `TokensByModel` (about lines 180, 243, 378-385, 512, 538) and each step's token figure. `Build`'s optional `config` today only names check readers, and callers that omit it get no reports; passing it from a new caller changes that too.
> - Builders of views: PlanEscalations.cs `Waiting` (no configuration today; it feeds OwnerNews, OwnerRoom, PlanCheck's `salon plan show` and the page's plan escalations), OwnerRoom.cs, DeskRoom.cs `Tasks()` (its `_config` was loaded when the room was made, which is not the time of counting), FolderTaskFeed.cs and src/Salon.Mock/MockTask.cs (about line 286). Search for every `TaskView.Build`.
> - Desk.cs: "It used N tokens" (about line 513) and "Used N tokens of B" in `Status` (about line 544). With no weighted use, give no used figure.
> - FolderTaskFeed.cs: `Followed.Config` is loaded once (`task.Config ??= LoadConfig()`, about line 681) and a view is rebuilt only when its log or driver changes (about line 699). Views must be built again when the main checkout's salon.json changes, including when it breaks or reads again.
> - src/Salon.UI (BudgetPanel.razor, TaskDetail.razor, InterveneCommands.razor, Format.cs) and src/Salon.Mock: change the uses of `TokensUsed` only as far as the build needs, showing no used figure where there is none. The page's weighted display, tips and tests of the panel are SAL-PL-12e.
>
> SummaryWriter.cs (about line 35) uses `TokensUsed`. Making summaries weighted is SAL-PL-12c: keep what a summary writes unchanged here, changing only what the build needs.
>
> Not part of this step: summaries and `PlanPricing` (c), changing sentences to say "weighted tokens" (d), the page's components beyond the build (e). A `BudgetExceeded` already in a log keeps the figures it recorded.
>
> Done when: the build passes, all tests pass (existing ones that hold unweighted task figures updated), and new tests in Salon.Core.Tests, Salon.Engine.Tests and Salon.Host.Tests cover each thing the step's line lists. Tick the step with `plan_step`, or split it if only part was built.
>
> The step's line, as the user approved it: **A task's budget is weighted.** `TaskState` keeps a task's unweighted tokens by model and gives the task's weighted use in place of `TokensUsed`, using the weighted count that SAL-PL-12a defines. `Planner` and `Driver` hold a task's budget against the weighted use under the weights the main checkout's `salon.json` gives at the time of counting. A task's budget keeps its number, which is read as weighted tokens, as is what the task has already used, and a task that is thereby used up stops until budget is added. `Driver.RaiseBudgetAsync` and the owner's `add_budget` refuse an addition that does not cover what the task has used when the addition is asked for, whatever the log's `BudgetExceeded` recorded. `TaskView` gives the weighted use of the task, of each model and of each step, beside the unweighted in and out of each attempt. Every builder of a view that reports use passes the configuration, among them `OwnerRoom`, `PlanEscalations`, `DeskRoom` and the Desk's task status. `FolderTaskFeed` builds the page's views again when the main checkout's `salon.json` changes. While that file cannot be read, a view gives no weighted use, `Planner` stops no task for its budget, `salon budget` and `add_budget` fail with the file's error, and the Desk's task status and the page give no used figure. SAL-PL-12b changes `src/Salon.Core/TaskState.cs`, `Planner.cs`, `TaskView.cs`, `Desk.cs`, `src/Salon.Engine/Driver.cs`, `OwnerRoom.cs`, `PlanEscalations.cs`, `DeskRoom.cs`, `src/Salon.Host/FolderTaskFeed.cs`, and the uses of `TokensUsed` in `src/Salon.UI/` and `src/Salon.Mock/` as far as the build needs. Tests in `Salon.Core.Tests`, `Salon.Engine.Tests` and `Salon.Host.Tests` cover that a task stops at its budget in weighted tokens, that a task whose steps run on two models counts each at its weight, that a log already written counts weighted, that a changed weight changes a task's view, each refusal of too small an addition, and each behaviour above while `salon.json` cannot be read.
>
> This is step SAL-PL-12b of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Everything I ran passes, so I'm writing the step's result now.  **SAL-PL-12b is built and ticked: a task's budget is now counted in weighted tokens.** The last build passed and every test run after the four Core fixes passed. That includes all of `Salon.Core.Tests` (2069), the UI tests (3332 in their full run) and selected Engine and Host classes. I didn't run the whole suite, so some Engine and Host classes are left to the check step.  ## What changed - **Counting:** `TaskState` keeps unweighted tokens by model and calculates the weighted use from them. `Planner` and `Driver` hold the budget against it, using the main checkout's `salon.json` as it reads at that moment. Logs already written count weighted. - **Too-small additions:** `RaiseBudgetAsync` and `add_budget` refuse an addition that doesn't cover the current weighted use, whatever the old `BudgetExceeded` recorded. - **Views:** `TaskView` gives weighted use for the task, each model and each step. `OwnerRoom`, `PlanEscalations`, `DeskRoom` and the page's feed all pass the weights. The feed rebuilds its views when `salon.json` changes. - **While `salon.json` can't be read:** no task is stopped for its budget, raising a budget fails with the file's error, and no used figure is shown.  ## Choices worth checking in review - `TaskView.Build` takes the weights as a new `weights` parameter, separate from `config`. Passing `config` also turns on check reports, which some of these callers didn't have before. - While `salon.json` is unreadable, the page's feed keeps the last good configuration for reading check reports, but shows no weighted figures. - `Spending.Weighted` now caps at the largest whole number instead of overflowing.  ## Tests added - **Core:** stopping at a weighted budget with two models, logs already written, and views or reports with no weighted use. - **Engine:** a new `TaskBudgetTests.cs`, plus one `add_budget` refusal test in `PlanBudgetTests`. The two-model case is covered only in Core. - **Host:** two feed tests, for a changed weight and for a broken then mended `salon.json`.  ## Left for later steps - Summaries still write unweighted figures (SAL-PL-12c). - Wording that says "weighted tokens" is SAL-PL-12d. - The page's components changed only as far as the build needed. The budget panel's step and model shares are still unweighted, and I didn't look at the page in a browser (SAL-PL-12e). | 444294 | 7894b146 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 61367 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,627 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 4, `plan_step` 1

## Session compressions

- implement attempt 1: 2

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/Spending.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanEscalations.cs`
- `src/Salon.Engine/Setup.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.UI/Components/BudgetPanel.razor`
- `src/Salon.UI/Components/InterveneCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Core.Tests/StateTests.cs`
- `tests/Salon.Core.Tests/TaskViewTests.cs`
- `tests/Salon.Core.Tests/ToolCommandTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/TaskBudgetTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/MockInterveneTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
