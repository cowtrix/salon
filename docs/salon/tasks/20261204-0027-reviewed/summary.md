---
task: 20261204-0027-reviewed
address: SAL-TK-136
workflow: reviewed
steps: SAL-PL-9e
stopped: reviewed
started: 2026-12-03T13:27:22Z
ended: 2026-12-03T13:39:00Z
branch: sal/tk-136
base: 3207c6bc4612518ebc25e4056029c4b66065fb76
tokens: 226143
budget: 0
---

# Task 20261204-0027-reviewed

## Task

> Wanted: Add budget sits beside what a plan has used. The plan is docs/salon/plans/SAL-PL-9-page-observations.md. The person said: "the Add Budget widget should be coupled with the current budget usage display, else we don't have the information needed to add budget - and while inputting a number is a useful flow, it would be better to have +%10, +%25, etc. buttons to add on from the current value."
>
> What is there now (steps b and d are merged): src/Salon.UI/Components/PlanCommands.razor draws a plan's moves; for a plan that runs, the `plan-budget` block is a number box and an "Add budget" button calling `IPlanMoves.AddPlanBudgetAsync(repository, address, tokens)`. It is drawn only for the plan's node (`whole`, that is `Step is null`); keep it so, not on a gate step. The page is not told what a running plan has used: `PlanView.Budget` (src/Salon.Core/PlanView.cs) is the document's, for a plan not approved; leave its meaning. `SpendingLimit.Plan(address, state)` (src/Salon.Engine/SpendingLimit.cs) gives `PlanSpent` (Tasks, Owner, Budget; Used, Left, Out; src/Salon.Core/Spending.cs), which `salon plan show` prints.
>
> What to build:
> 1. `PlanView` carries, for a plan that runs, what it has used and its budget, from `SpendingLimit.Plan`; nothing for a plan that does not run. In src/Salon.Host/FolderTaskFeed.cs, `RepositoryPlans` already calls `_spending.Plan(plan, state)` in `ReadEscalations`, and reads that again when the size or time of a log of the plan's tasks or owner changes (`Refresh`). Use that reading rather than counting the logs twice. Take care that: the early `continue` path that only re-reads escalations also updates the figures; the private `Same(PlanView, PlanView)` there compares them, or a change in spending alone never reaches the page; a failed reading keeps the last figures and does not show nought as if true; a budget raised (recorded in the plan's log) shows.
> 2. The plan's node shows a bar of used against budget, the figures as a tip (`data-tip`, readable to a screen reader too), amber at three quarters of the budget or more and red when used up (`PlanSpent.Out`). A bar over the budget is full, not overflowing. Step a, which comes after this, draws bars for the machine with the same kind of colouring, so a small reusable bar component in src/Salon.UI/Components is welcome; do not build the machine's display.
> 3. Beside the bar: buttons +10%, +25% and +50% of the plan's current budget, each adding that many tokens (a whole number) through `AddPlanBudgetAsync`, each with the tip "Adds N tokens" with N worked out (these are the person's approved words), and "Other…", which gives the number box and a button to add a number, replacing the always-shown box. All are disabled while a move is under way (`State.Busy`). A number typed for one plan is not sent for another (see how `OnParametersSet` resets `_budget` and `_note`). Where the figures are not known, Other… must still let the person add budget; percentages of an unknown or zero budget are not offered.
> 4. The mock (src/Salon.Mock, Scenes.cs and MockWorld.cs) should give its running plans figures so that `serve --mock` shows the bar, including an amber or red one.
>
> Done when: tests in tests/Salon.UI.Tests (existing tests that use the "Add budget" box need updating, see PlanColumnTests.cs) cover the bar and its tip, the colour under three quarters, at three quarters and used up, each percentage button's tip and the tokens it sends, Other… with a number, and none of this on a gate step or a plan that does not run; tests in tests/Salon.Host.Tests cover that a running plan's view carries used and budget as `SpendingLimit.Plan` counts them, and that they move when a task's or the owner's log is written to and when budget is added. Build and tests pass. If the `look` tool is available to you, look at a mock scene with the bar. Write only within src/** and tests/**, apart from ticking your step with the tool given for that.
>
> The step's line, as the user approved it: **Add budget beside what is used.** `PlanView` carries, for a plan that runs, what it has used and its budget, from `SpendingLimit.Plan`. The plan's node shows a bar of used against budget, the figures as a tip, amber at three quarters and red when used up, and beside it +10%, +25% and +50% of the budget, each with its tip, and Other… for a number. Tests in `Salon.UI.Tests` and `Salon.Host.Tests`.
>
> This is step SAL-PL-9e of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A running plan's node now shows a budget bar, with **+10% / +25% / +50% / Other…** beside it. The build passes, the tests I selected by name all pass (including the new UI and host ones), and I ticked `SAL-PL-9e`. I did not run the whole suite.  ## What changed - **View:** `PlanView.Spent` (a `PlanSpent`) carries used and budget for a running plan, and is null otherwise. - **Feed:** `FolderTaskFeed` takes the figures from the same `SpendingLimit.Plan` reading it already made for escalations. Both update paths carry them, `Same` compares them, and a failed reading keeps the last ones. - **Bar:** a new `UsageMeter.razor` reuses the existing `.meter` style. It is amber from three quarters, red when used up, and never fills past full. The figures are its tip and screen-reader label. Step a can reuse it. - **Buttons:** `PlanCommands.razor` shows these only on the plan's node. A short "Budget" label stands before the bar. Other… opens the number box and an **Add** button. With no figures, or a budget of nought, only Other… is offered. - **Mock:** the running plan in the `plans` scene has used 1,640,000 of 2,000,000 tokens, so its bar is amber. I checked it with `look` in light mode at the default width.  ## Choices to check - **Rounding:** percentages round up, so a share is never nought. For a very small budget the tip reads "Adds 1 tokens", keeping your approved wording. - **Change in `SpendingLimit`:** where it remembers readings (only the page's feed does), a log that can't be opened now counts as it did last time, not as nought. - **Limits of that change:**   - A log that has never been read still counts as nothing.   - A damaged line still counts only what comes before it, as `salon plan show` does.   - After a failed open, the figure is only re-read once a log changes again.  ## Not verified - I did not see the tip on hover, the red bar, dark mode or a narrow column in a browser. The tests cover the tip text and the red class. - In the mock, pressing the budget buttons is refused, because the made-up world doesn't implement adding budget. It didn't before either.  I added no package or project references. | 173213 | 3ab8042c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - None blocking. The change does every part of SAL-PL-9e, and ticking the step whole is right. PlanView.Spent is set only for a plan that runs (With in src/Salon.Host/FolderTaskFeed.cs:490). The figures come from the one _spending.Plan reading in ReadEscalations. Both the early re-read path (line 373) and the full read set them. Same() compares Spent. A failed reading keeps last?.Spent. A raised budget shows, because a write to the plan's log brings a full re-read. UsageMeter.razor colours the bar amber at ceil(3/4 of the budget) or more and red when used up, matching PlanSpent.Out, and caps its width at full. The +10/25/50% buttons, their 'Adds N tokens' tips (rounded up) and Other… behave as the task asks. All are disabled while State.Busy, and _tokens and _other reset when the plan changes. The mock's running plan is at 82%, so it shows amber. - I looked at the 'plans' mock scene at /plane?at=demo%2F%40plan%2FDEM-PL-2. The plan's node shows 'Budget', an amber bar, +10%, +25%, +50% and Other…, laid out well. The build passed and the check's 6,455 tests passed. - The change goes beyond its brief in one place: src/Salon.Engine/SpendingLimit.cs:146. In remembering mode, a log that cannot be read now counts as it last did, where before it counted as 0. Only FolderTaskFeed uses ForPlans, so nothing else is affected, and the change is what makes 'a failed reading does not show nought' true at the level of each log. It is sound. - Minor, not blocking. When ReadEscalations fails as a whole, it keeps last?.Spent, whose Budget may be out of date if budget was raised meanwhile (FolderTaskFeed.cs:517). Taking `last?.Spent with { Budget = state.Budget }` would fix this. - Minor, not blocking. With a budget under 10 tokens, the +10% tip reads 'Adds 1 tokens' (PlanCommands.razor, tip text). This is an edge case only, and the wording is the person's approved one. | 52930 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,455 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `look` 1, `plan_step` 1
- review attempt 1: `look` 5, `build` 1, 1 refused

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/UsageMeter.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
