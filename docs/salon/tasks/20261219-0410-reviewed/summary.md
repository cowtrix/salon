---
task: 20261219-0410-reviewed
address: SAL-TK-596
workflow: reviewed
steps: SAL-PL-53d
stopped: reviewed
started: 2026-12-18T17:10:44Z
ended: 2026-12-18T17:56:03Z
branch: sal/tk-596
base: fe9e6a19a606ebdb03ae694a7df6376d9c2d86c7
tokens: 238476
by-model: claude-opus-5-5=46373, claude-sonnet-5-5=145730
budget: 0
---

# Task 20261219-0410-reviewed

## Task

> Show a task's step estimate on the page. Steps SAL-PL-53a to 53c are already on the plan's branch:
> - `TaskView.ExpectedCost`, and `TaskView.PastExpectedCost` (how much the weighted tokens are past it, or null), in `src/Salon.Core/TaskView.cs`.
> - The stop at twice the estimate. `BudgetExceeded`/`BudgetStop` carry a flag that the stop is the step's (see Events.cs and TaskView.cs). `TaskView.Budget`/`BudgetStop` give the bound that stopped the task, so `salon budget`, the toolbar's "Add budget"/"Other amount"/"Decline" and the suggested amount already work for it. `Stands.OverBudget` (`src/Salon.UI/Acts.cs:269`) must still match it.
>
> What to build, in `src/Salon.UI/` and using only what `TaskView` carries:
> 1. **Head of a task's detail** (`src/Salon.UI/Components/TaskDetail.razor`, the part above the tabs):
>    - Where `PastExpectedCost` is set, show "Over estimate" with the amount over, in weighted tokens and formatted as the page formats tokens elsewhere (`Format.cs`).
>    - It stands in the head, above the tabs, and is never folded or collapsed.
>    - It shows both in the right-hand column and on the task page. Both use the same component; check both.
> 2. **Budget tab:** show the estimate (`ExpectedCost`) beside the task's budget, where the task has one. A task with no expected cost shows the tab as today.
> 3. **Stop at twice the estimate:** it reads and acts exactly as a budget stop does today. That means "Over budget", "Add {amount}", "Other amount" and "Decline", and a command block that shows `salon budget <task> <tokens>`. Check `Format.cs:85`, `Toolbar.razor` (around 600-620 and 800-820) and `TaskDetail.razor:61/87` for any branch that would misread it.
>    - Use no word "Paused" and no pause/abort mark. Those belong to another plan, which may be editing `Acts.cs`, the toolbar and the task view at the same time, so keep edits to those files small and local.
> 4. **Mock scene** in `src/Salon.Mock/Scenes.cs`: a plan with one task over its estimate that is still running, and one task stopped at twice its estimate.
>    - `MockTask` (`src/Salon.Mock/MockTask.cs`) needs a way to give a task an `ExpectedCost` in its `TaskStarted`, and to record the step's stop: a `BudgetExceeded` with the step flag, `Used`/`Budget` being the step's bound of 2 × estimate.
>    - Model it on the existing over-budget scenes (around Scenes.cs:1308 and 1403).
>    - The next step, SAL-PL-53e, will add the plan's "Over estimate" list to this same scene, so make the plan's view reachable in it.
> 5. **`docs/salon/styles/layout.md`, "A task's body"** (lines 105-126):
>    - Keep the rule that only the head, the toolbar, the facts and what needs the person stand above the tabs. Change line 110 to say that a task's overrun of its estimate is part of the head.
>    - Change the Budget line (123) to say that the tab also shows the step's estimate.
> 6. **`docs/salon/manual/page.md`:** describe "Over estimate" in the head, the estimate in the Budget tab, and the stop at twice the estimate as a budget stop. Name the new scene where the manual lists scenes.
>
> Check with `look` (see `AGENTS.md`, around line 113): open the new scene at full width and at 640 pixels wide. Open both tasks, in the column and on the task page, and the Budget tab. Confirm that "Over estimate" is unfolded above the tabs, and that the stopped task shows "Over budget" with "Add …", "Other amount" and "Decline".
>
> Tests: add a first-tier/component test in the style of the existing UI tests under `tests/` covering:
> - the head shows "Over estimate" and the amount for a task past its estimate;
> - the head shows nothing of it for a task within its estimate or with none;
> - the step's stop resolves to `Stands.OverBudget`.
>
> Done when: the build passes, all tests pass, the `look` checks at both widths show the above, and both docs are updated.
>
> The step's line, as the user approved it: **Task view shows the estimate.** A task past its expected cost says in the head of its detail, above the tabs and never folded, "Over estimate" with the amount over, in the column and on the task page. The task's Budget tab shows the estimate beside the budget. A stop at twice the estimate reads and is moved as a budget stop does today ("Over budget", "Add {amount}", "Other amount", "Decline"), and its command block shows `salon budget`. The stop does not use the word "Paused" or a mark of the plan for pausing and aborting work, which is left to that plan. The change is in `src/Salon.UI/`, from what `TaskView` carries; `src/Salon.Mock/Scenes.cs` gains a scene of a plan with a task over its estimate and a task stopped at twice it. Under "A task's body" in `docs/salon/styles/layout.md`, only the head, the toolbar, the facts and what needs the person stand above the tabs, and "**Budget** is the spend against the task's limit": the step keeps the first rule, with the overrun as part of the head, and changes both lines to say so and to say that the Budget tab also shows the estimate. Update `docs/salon/manual/page.md`, with the new scene. Check the scene with `look`, at full width and at 640 pixels.
>
> This is step SAL-PL-53d of the plan in docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-53d` is built and ticked in the plan. The build passes and the selected first-tier tests pass: all of `Salon.UI.Tests` and `Salon.Core.Tests`. I changed one line of the mock scene after the full UI run, then rebuilt and re-ran the new tests and the Core tests.  **What changed** - **Head of a task's detail:** a task past its estimate shows "Over estimate · 16,400 tokens" above the tabs, never folded. The column turns off the detail's own head, so the line is drawn outside that condition and appears in both places. - **Budget tab:** it shows "· Estimate 50,000" beside the budget. A task with no estimate looks as before. - **Stop at twice the estimate:** no code change was needed. It already shows "Over budget", "Add 60,000", "Other amount" and "Decline". I did not touch `Acts.cs` or the toolbar. - **Mock scene `over-estimate`:** a plan `DEM-PL-1` with a running task past its estimate and a task stopped at twice it. `SAL-PL-53e` can add its list to this scene. - **Docs and tests:** `layout.md` and `page.md` are updated, and there are new tests in `WeightedBudgetUiTests.cs`.  **Checked with `look`:** both tasks, in the column and on the task page, at full width and 640 pixels, including the Budget tab. After moving the line I re-checked the column; the task page's order did not change. I also checked the stopped task in dark mode.  **Not verified:** I didn't see the `salon budget <task> <tokens>` command block in a browser, because the mock page always shows buttons instead. It depends on the stop counting as `Stands.OverBudget`, which is tested, and on existing toolbar code that I did not change.  **Worth knowing:** while a task is running, the budget shown is the lower of its own budget and twice the estimate. In the mock that is 100,000, although the task was given 200,000. That comes from `TaskView.Budget`, built in an earlier step. | 145730 | ae4a00df |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Over estimate sits in different places in the two views   On the task page, "Over estimate" is drawn between the title and the toolbar. In the column, `WorldColumn` turns the detail's own head off (`Head="false"`), so the line comes after the toolbar and the facts, just above the budget banner. Both places show it above the tabs and unfolded, as asked. Still, layout.md now calls it "part of the head", and the column does not put it there. To make the column match, the column's own head could draw the line, or the detail could take a slot for it. - unverified: The `salon budget` command block was not seen on a page   The mock page shows buttons, so the command block never appears. `Toolbar.razor:818-820` shows `salon budget <id> <tokens to add>` whenever `stands == Stands.OverBudget`. The new test `A_stop_at_twice_the_estimate_stands_as_over_budget` checks that the step's stop resolves to `Stands.OverBudget` through the real `Acts.StandsOf`. | 92746 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,665 tests passed

## Tool calls

- implement attempt 1: `read_file` 32, `search_files` 18, `list_files` 1, `build` 3, `test` 4, `look` 7, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 3, `build` 1, `look` 2, 1 refused

## Brought up to date

- fe9e6a19 on sal/pl-53 merged into its work as dc0f822b, and its base from there

## Friction

- waited: 26 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Over estimate sits in different places in the two views   On the task page, "Over estimate" is drawn between the title and the toolbar. In the column, `WorldColumn` turns the detail's own head off (`Head="false"`), so the line comes after the toolbar and the facts, just above the budget banner. Both places show it above the tabs and unfolded, as asked. Still, layout.md now calls it "part of the head", and the column does not put it there. To make the column match, the column's own head could draw the line, or the detail could take a slot for it. - unverified: The `salon budget` command block was not seen on a page   The mock page shows buttons, so the command block never appears. `Toolbar.razor:818-820` shows `salon budget <id> <tokens to add>` whenever `stands == Stands.OverBudget`. The new test `A_stop_at_twice_the_estimate_stands_as_over_budget` checks that the step's stop resolves to `Stands.OverBudget` through the real `Acts.StandsOf`."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/BudgetPanel.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/WeightedBudgetUiTests.cs`
