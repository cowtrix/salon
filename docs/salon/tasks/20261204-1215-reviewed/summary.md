---
task: 20261204-1215-reviewed
address: SAL-TK-171
workflow: reviewed
steps: SAL-PL-12e
stopped: reviewed
started: 2026-12-04T01:15:41Z
ended: 2026-12-04T01:43:35Z
branch: sal/tk-171
base: aac6301c56bcb8072381ef060e46aa99a977a8b1
tokens: 179425
budget: 0
---

# Task 20261204-1215-reviewed

## Task

> Wanted: the Blazor page (`Salon.UI`) shows budgets and use beside budgets in weighted tokens, as the step's line says. The plan is `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md`. A weighted token is a report's uncached-in plus out tokens times `SalonConfig.WeightOf(model)`, rounded up; cached tokens count nothing.
>
> What the branch already has (steps a and b, merged): `TaskView.WeightedTokens`, `TaskView.WeightedByModel` (each model's figure rounded up by itself) and `StepView.WeightedTokens` in `src/Salon.Core/TaskView.cs`, all null where the view was given no weights; `Spending` in `Spending.cs`. Step b changed the page only as far as the build needed, so check each place below rather than assume it is done. Use these figures; do not work weights out again in the page.
>
> Where to look:
> - `Components/BudgetPanel.razor`: the head line and meter already use `WeightedTokens`. The per-step table's Total and Share still use `step.Tokens` and `Unweighted`, and the By model table uses `TokensByModel` and `Unweighted`: Total, and the shares and per-model rows, are to be weighted (shares against a weighted whole). In and Out stay `InputTokens` and `OutputTokens`. With no weighted use, draw no used figure and no meter, share meters included, and never fall back to the unweighted figure in a weighted place.
> - `Components/TaskDetail.razor`: the Tokens entry (about line 49) and the budget notes and banner (about lines 111-145). The figures of a recorded budget stop are shown as recorded.
> - `Components/InterveneCommands.razor`: the `salon allow`, `salon plan budget` and `salon budget` commands and the "Tokens to add to the budget" input; the default amount (about line 131) is worked from `WeightedTokens`, so see what it offers when that is null.
> - `Components/PlanCommands.razor`: the approval's Budget, Worked out and "Budget in tokens" input, and the running plan's `plan-budget` group with its `UsageMeter` over `plan.Spent`, which is null when the weights cannot be read: then no used figure and no meter.
> - `Components/StartTask.razor` ("Budget in tokens") and `World/Widgets/ProposalView.razor` (Budget).
>
> Labels and tip: the short labels stay as they are. Add a tip of a few words, "Weighted tokens", where a budget is shown or typed in those files. Follow the page's own way of giving tips (`data-tip`, and where the components do so, `aria-describedby` with a hidden span; see `PlanCommands.razor`). Longer sentences salon says about the unit are step d's, not this one's.
>
> Not to change: the usage page's Input, Output and Tokens columns stay unweighted. Keep to the files the step's line names, plus the tests.
>
> `serve --mock` (`src/Salon.Mock/`): its scenes are to build with weighted use. `MockTask` already passes `MockOutput.Config` to `TaskView.Build`; check that the task and plan scenes (e.g. `Scenes.cs`, `MockWorld.AddPlan`'s `PlanSpent`) show weighted figures that agree with each other. If the project's `look` tool is available to you, look at the changed pages.
>
> Done when: tests in `Salon.UI.Tests` cover the panel of a task that ran on two models (give them different weights so weighted and unweighted figures differ, and check that Total and the per-model rows are weighted while In and Out are not), the panel where there is no weighted use (no used figure, no meter), and the tip; the build and all tests pass.
>
> The step's line, as the user approved it: **The page shows weighted budgets.** In `BudgetPanel`, a task's tokens used and budget, the budget meter, the per-model table and the total column of the per-step table are weighted, and the per-step in and out columns are unweighted. A plan's used and budget are weighted on the page. The usage page's Input, Output and Tokens columns stay unweighted. The page's short labels stay as they are, and a tip of a few words says "Weighted tokens" where a budget is shown or typed. Where there is no weighted use to show, the page draws no used figure and no meter. The scenes of `serve --mock` build with weighted use. SAL-PL-12e changes `src/Salon.UI/Components/BudgetPanel.razor`, `TaskDetail.razor`, `InterveneCommands.razor`, `PlanCommands.razor`, `StartTask.razor`, `src/Salon.UI/World/Widgets/ProposalView.razor` and `src/Salon.Mock/`. Tests in `Salon.UI.Tests` cover the panel of a task that ran on two models, the panel where there is no weighted use, and the tip.
>
> This is step SAL-PL-12e of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The page now shows budgets, and use beside budgets, in weighted tokens, and I've ticked step e in the plan. The build passes and all 3338 tests in `Salon.UI.Tests` pass. I didn't run the other test projects; salon's checks will.  **Page changes** - **`BudgetPanel`:** both Total columns and all share meters are now weighted, measured against the task's weighted total. In and Out stay unweighted. With no weights, totals show "–" and there are no meters. - **"Weighted tokens" tip:** added wherever a budget is shown or typed in the files the step names. I also put it on the two Total headers, because Total no longer equals In plus Out. `PlanCommands` also gives it to screen readers through `aria-describedby`. - **Unknown use:** the "Tokens to add" box already offered the task's budget again in this case, so I only updated its comment and added a test.  **Mock (`serve --mock`)** - The made-up config now gives models different weights (verifier 0.5, cheap 0.2, strong 1), so weighted and unweighted figures differ. - The running plan's use was a fixed 1.52M, which didn't match its tasks' few thousand tokens. It is now added up from those tasks as they play. The owner's share is 1,200 against a budget of 20,000.  **Tests:** new ones are in `WeightedBudgetUiTests.cs`, covering a task on two models, the panel with no weighted use, the tip, and the add-tokens box. `PlanColumnTests.cs` has one for the plan's tip.  **Not checked by eye:** I looked at the running plan in the `plans` scene, on both the plane and the list view, and its meter draws correctly. `look` can't open tabs or hover, so I haven't seen the task's Budget tab or any tip on screen.  No packages or project references were added. | 142571 | faa83d49 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: in `BudgetPanel.razor`, each model's figure is rounded up separately, while each share is taken against `Task.WeightedTokens`. So the share bars can add up to slightly more than 100%. This is what `WeightedByModel` was designed to give in step b, and the panel uses those figures as asked. | 36854 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,633 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `look` 1, `plan_step` 1
- review attempt 1: `build` 1, `look` 1, `test` 1

## Files reported changed

- `src/Salon.Mock/MockOutput.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/BudgetPanel.razor`
- `src/Salon.UI/Components/InterveneCommands.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/StartTask.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/WeightedBudgetUiTests.cs`
