---
task: 20261204-1026-reviewed
address: SAL-TK-163
workflow: reviewed
steps: SAL-PL-12a
stopped: reviewed
started: 2026-12-03T23:26:42Z
ended: 2026-12-04T00:13:09Z
branch: sal/tk-163
base: 0947940de6070cbbbe89f24ce3d3fd475baf23cc
tokens: 440245
budget: 0
---

# Task 20261204-1026-reviewed

## Task

> Build step SAL-PL-12a of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md: a plan's budget is counted in weighted tokens. The step's line, added to this brief, is the full requirement. Read the plan's "Decided" and "The author's choices" too. Line numbers and names below are as the plan's branch stood when this was written.
>
> Where things are:
> - src/Salon.Core/Spending.cs: `Spent`, `PlanSpent`, `Spending.Of`. Define the weighted count of a list of `Spent` under a `SalonConfig` here: sum tokens times `SalonConfig.WeightOf(model)`, then round up once. SAL-PL-12b will use the same function, so make it usable for task budgets.
> - src/Salon.Engine/SpendingLimit.cs: `Plan` (tasks' logs and the owner's log), `EachTask` and the private `Used` sum unweighted `Spent.Tokens`. With `Remembers`, `_remembered` keeps one total per log keyed on size and last write: keep unweighted tokens by model instead (a report with no model included) and weigh on each read. Round `PlanSpent`'s figures from unrounded sums, not by adding figures already rounded per log. `PlanSpent` has `Tasks` and `Owner` parts and `Used` is their sum; make sure rounding is as the plan says.
> - Weights are those the main checkout's salon.json gives at the time of counting, never a task worktree's or the models in a log. Check each way a `SpendingLimit` is built (`Of`, `Listed`, `ForPlans`, `new SpendingLimit(...)` in Driver, PlanScheduler, PlanCheck, PlanSummaries, PlanLandings): `Of` and Driver pass a `RootFolder`.
> - Unreadable salon.json (`ConfigLoader.Load` throwing `SalonSetupException`): never fall back to weight 1. Each caller needs the behaviour the step's line gives it, and several catch lists today do not include `SalonSetupException`.
>
> Callers to go through:
> - PlanScheduler.cs around line 172: `spent.Out` gates which steps start and is passed into `Read`, whose result is cached in `_read` by log seq and branch tips. What a plan has used can now change with salon.json alone.
> - Driver.cs: `PlanSpent()` (about line 906), the `BudgetExceeded` it appends in `LoopAsync`, and `ResumeAsync` (about line 365), which today refuses a plan-stopped task when `PlanSpent()` is null, with a message about the plan's log. See that this fits "stop nothing" and says nothing untrue when the cause is salon.json. `LimitNow` shows how the limit already treats an unreadable file.
> - OwnerNews.cs: `Spending.Plan` in `Due`, `Stopped`, `Begun` and `Pass`. `Owner.Events` and `PlanEscalations.Current` take a nullable `PlanSpent`. Only the budget's escalation goes away; the rest of what an owner and the Desk are told goes on.
> - OwnerRoom.cs: `add_budget` compares with the plan's `Left` and must fail with the file's error. Its other uses of `_spending.Plan` (retry/update, mend, pass_up) are not named to fail.
> - DeskRoom.cs: `add_plan_budget` (`AddPlanBudget`, about line 356) fails with the file's error, and compares weighted tokens with the weighted remainder of the repository's limit. Pass-up (about line 332) also counts the plan.
> - PlanCheck.cs: `Show` (`salon plan show`) fails with the file's error. `Budget` (`salon plan budget`) records the tokens first, then says they were added and gives the error; they must not be added twice.
> - PlanMoves.cs `AddPlanBudgetAsync`: the same, and its catch already has that shape.
> - PlanSummaries.cs and src/Salon.Core/PlanSummary.cs: `PlanSummary.Write` takes `PlanSpent` and the per-task figures. With salon.json unreadable the `tokens:` line is empty and the text says what the plan and each task used is unknown; no landing or decline fails (see PlanLandings.cs and PlanDeclines.cs, which call into this).
> - src/Salon.Host/FolderTaskFeed.cs: `ReadEscalations` and the check about line 369 re-read a plan's escalations only when its logs' stamps move. They must also be read again when the main checkout's salon.json changes, including when it breaks or reads again. While it cannot be read the page raises no budget escalation, so do not keep showing the last one as the existing failed-read path would.
>
> Not part of this step: task budgets and `TaskView`/`TaskState.TokensUsed` (SAL-PL-12b), task summaries and `PlanPricing` (c), changing sentences to say "weighted tokens" (d), and the page's components (e).
>
> Done when: the build passes, all tests pass (existing ones that hold unweighted plan figures updated), and new tests in Salon.Core.Tests, Salon.Engine.Tests (SpendingLimitTests, SpendingLimitSimulatedTests, PlanBudgetTests) and Salon.Host.Tests cover each thing the step's line lists. Tick the step with `plan_step`, or split it if only part was built.
>
> The step's line, as the user approved it: **A plan's budget is weighted.** `Salon.Core` defines, in `Spending.cs`, the weighted count of a list of `Spent` under a `SalonConfig`. The weighted count is the sum of each report's tokens times its model's weight, rounded up once to a whole token, and cached tokens count for nothing. `SpendingLimit.Plan` and `SpendingLimit.EachTask` give the weighted count, with the weights the main checkout's `salon.json` gives at the time of counting, for past spends as for new ones, and nothing new is recorded in a log. A plan's budget keeps its number, which is read as weighted tokens, as is what the plan has already used, and a plan that is thereby used up stops until budget is added. `PlanSpent` is therefore weighted wherever a plan is held to its budget, stopped, topped up or reported, and `DeskRoom.AddPlanBudget` compares weighted tokens with the weighted remainder of the repository's limit. A `SpendingLimit` that remembers logs keeps unweighted tokens by model and weighs them on each read. The page reads a plan's escalations again when `salon.json` changes. While the main checkout's `salon.json` cannot be read, `PlanScheduler`, `Driver`, `OwnerNews` and the page stop nothing and raise no escalation for a plan's budget. In that state `add_budget`, `add_plan_budget` and `salon plan show` fail with the file's error, and `salon plan budget` and `PlanMoves.AddPlanBudgetAsync` say that the tokens were added and give the file's error. A plan's summary written in that state leaves its `tokens:` line empty and says that what the plan and each task used is unknown, so a broken file stops no landing or decline. SAL-PL-12a changes `src/Salon.Core/Spending.cs`, `PlanSummary.cs`, `src/Salon.Engine/SpendingLimit.cs`, `Driver.cs`, `PlanScheduler.cs`, `DeskRoom.cs`, `OwnerRoom.cs`, `OwnerNews.cs`, `PlanSummaries.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/FolderTaskFeed.cs` and `PlanMoves.cs`. Tests in `Salon.Core.Tests`, `Salon.Engine.Tests` (`SpendingLimitTests`, `SpendingLimitSimulatedTests`, `PlanBudgetTests`) and `Salon.Host.Tests` cover that a verifier's tokens count double and a cheap model's a twentieth, that a changed weight changes a remembered plan's count, that a plan stops at its budget in weighted tokens, and each behaviour above while `salon.json` cannot be read.
>
> This is step SAL-PL-12a of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All the selected tests pass, including the new scheduler one, and step `a` is ticked. I'm writing the final report now.  **SAL-PL-12a is built and ticked: a plan's budget is now counted in weighted tokens.**  ## What changed - **Counting:** `Spending.Weighted` in `Spending.cs` multiplies each report's tokens by its model's weight and rounds up once. SAL-PL-12b can use it for task budgets. - **`SpendingLimit`:** it takes weights from the main checkout's `salon.json` each time it counts. A remembering limit keeps unweighted tokens by model. The tasks and owner figures are rounded so their sum is the once-rounded total. - **Unreadable `salon.json`:** each caller behaves as the step's line says. `PlanMoves.cs` needed no change, because its existing error handling already did this. - **The page:** it reads a plan's escalations again when `salon.json` changes, breaks or is mended.  ## Choices I made that the plan didn't spell out - If only the weights can't be read, `Driver` lets a task stopped at its plan's budget resume. - In the same state, `OwnerNews` doesn't treat any plan as out of budget. - `salon plan budget` exits successfully after saying the tokens were added and giving the file's error.  ## Verification - The build passed. - I added tests in Core, Engine and Host, and made one existing `SpendingLimitTests` test write a `salon.json`. - Two selected test runs passed with no failures, covering the spending, plan budget, owner, Desk and feed tests among others. The scheduler test I added after those runs passed on its own. I didn't rebuild separately after adding it or run the whole suite; the check step runs the suite. - The scheduler and `Driver` tests point only the spending limit at a missing or broken configuration. With the real file broken, the scheduler offers no steps anyway, because it can't load its configuration. - The unknown-usage summary is tested through a decline, not through a landing.  Nothing in the step is left undone. Task budgets, task summaries, pricing, the "weighted tokens" wording and the page components belong to SAL-PL-12b to 12e. | 370621 | a12f06f4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. Spending.Weighted (src/Salon.Core/Spending.cs) adds up tokens times WeightOf in decimal and rounds up once. SpendingLimit.Plan rounds Used once from all the plan's spends together, so Owner is Used minus Tasks. The remembered cache now keeps unweighted tokens by model and weighs them on each read. The weights always come from MainRoot: Of and Driver set it, and the other ways of building a SpendingLimit are already given the main checkout. - When salon.json cannot be read, each caller does what the step's line says. PlanScheduler, Driver (LoopAsync and ResumeAsync, through the `unweighed` flag), OwnerNews and FolderTaskFeed use TryPlan, so nothing is stopped and no budget escalation is raised. add_budget, add_plan_budget and `plan show` fail with the file's error. `plan budget` and PlanMoves say the tokens were added and give the error; PlanMoves's existing catch-all already handled this, so that file needed no change. PlanSummaries writes an empty `tokens:` line and says what was used is unknown, so a landing or decline is not blocked. - PlanScheduler's `_read` cache is not a problem when only salon.json changes: Read returns settled=false while the plan's budget is used up, so that result is never cached. The final filter uses spentOut freshly on every pass. - FolderTaskFeed now includes salon.json among the files whose stamps it watches, so a plan's escalations are read again when the file changes, breaks or reads again. While the file cannot be read, Spent is null and no budget escalation is shown; the last one is not kept. - Tests I ran: the new FeedTests test and its neighbour, then all of FolderTaskFeedTests and PlanCheckTests. All passed. FolderTaskFeedTests is in the process tier, so the check did not run it. I did not run the rest of the process tier. - Small wording issue: the doc comment for the `unweighed` parameter of `Work.PlanSpent(out bool)` in Driver.cs reads awkwardly ('It is null for the weights'). It is not a defect. | 69624 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,610 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 3, `plan_step` 1
- review attempt 1: `test` 2

## Session compressions

- implement attempt 1: 2

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/Spending.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanSummaries.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Core.Tests/SpendingTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/SpendingLimitSimulatedTests.cs`
- `tests/Salon.Engine.Tests/SpendingLimitTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
