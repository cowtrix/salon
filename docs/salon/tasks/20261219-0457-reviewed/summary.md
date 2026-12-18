---
task: 20261219-0457-reviewed
address: SAL-TK-600
workflow: reviewed
steps: SAL-PL-53e
stopped: reviewed
started: 2026-12-18T17:57:19Z
ended: 2026-12-18T18:26:58Z
branch: sal/tk-600
base: 37d97a549e05d027de51c5d87e9ea321dca60847
tokens: 180718
by-model: claude-opus-5-5=39126, claude-sonnet-5-5=102466
budget: 0
---

# Task 20261219-0457-reviewed

## Task

> Show on a plan's view which of its steps are over their estimate. Already merged on the plan's branch:
> - `TaskView.ExpectedCost` and `TaskView.PastExpectedCost` (how many weighted tokens a task is past its estimate, or null), in `src/Salon.Core/TaskView.cs`.
> - From SAL-PL-53d: "Over estimate" in the head of a task's detail; a mock scene in `src/Salon.Mock/Scenes.cs` with a plan that has a task over its estimate and a task stopped at twice it (find it by the `ExpectedCost` / step-stop helpers added to `MockTask.cs`); and the "A task's body" changes in `docs/salon/styles/layout.md`.
>
> What to build:
> 1. **Figures, in `src/Salon.Core/`.**
>    - A step's overrun is the most that any one of its listed tasks is over, the `PastExpectedCost` of the tasks in `PlanStepView.TaskIds`. The step is listed only where that is above zero.
>    - A part's task counts for the split step it is a part of.
>    - Carry it on `PlanStepView` (`src/Salon.Core/PlanView.cs:30`), for example `long? OverEstimate`. Fill it where `WorldView` reads tasks, as it already does for `WaitsInside` and `Stalled`. `PlanView.Of` reads no task and leaves it null.
>    - Put no words in Core.
> 2. **The plan's view in the column** (`src/Salon.UI/Components/PlanCommands.razor`; the Budget meter is around line 200).
>    - Add a list headed "Over estimate", with one line per step over: the step's letter, its title (`PlanStepView.Title`) and the amount over, formatted as the page formats tokens.
>    - It stands among the figures, directly above the plan's Budget meter. It is shown also where the plan has no meter, where `runs && plan.Spent` is false, in the same place.
>    - It is never folded.
>    - It comes after what waits on the person, as "The right-hand column" in layout.md requires.
>    - Leave the row of step marks and `PlanDoingLine` (the plan's state and next step) unchanged.
> 3. **A step's own view** (`src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.PlanStep`, around line 402). Where the step is over its estimate, show "Over estimate" with the amount, above its `<h3>Tasks …</h3>` heading. A step with one task has no view of its own; that step's overrun is read in the task's head from SAL-PL-53d. Change nothing there.
> 4. **The scene from SAL-PL-53d** shows the list. Its over-estimate task and its stopped task both count, since the stopped one is past its estimate too. If you need a step with several tasks to show the step-view line, add one to that scene.
> 5. **`docs/salon/styles/layout.md`, "The right-hand column"** (around line 67): add the plan's "Over estimate" list, as a figure that stands above the Budget meter after what waits on the person and is never folded, and the step view's line above "Tasks". Keep the existing ordering rule.
> 6. **`docs/salon/manual/page.md`:** describe the plan's list and the step's line.
>
> Tests: a first-tier test in the style of the existing `WorldView` / plan view tests under `tests/`. It must catch:
> - a plan whose view does not name a step that is over its estimate;
> - a plan whose view names a step that is within its estimate, or whose tasks have no estimate.
>
> Also cover that a step's amount is the largest over among several tasks, not their sum.
>
> Check with `look` (see `AGENTS.md`, around line 113): open the scene's plan at full width and at 640 pixels, and confirm the list sits directly above the Budget meter, unfolded. Open a step with several tasks and confirm "Over estimate" stands above "Tasks".
>
> Done when: the build passes, all tests pass, the `look` checks at both widths show the above, and both docs are updated.
>
> The step's line, as the user approved it: **Plan view lists steps over estimate.** The plan's view in the column says which steps are over their estimate and by how much: a list headed "Over estimate", one line for each such step with the step's letter, title and amount over, among the figures, directly above where the plan's Budget meter stands (`PlanCommands.razor`), and there also where the plan has no meter. The row of step marks and the plan's state and next step (`PlanDoingLine`) are unchanged. A step that has a view of its own, as a step with several tasks does, says "Over estimate" with the amount above its "Tasks" heading. A step with one task has no view of its own (`docs/salon/styles/layout.md`, "The right-hand column"), so the head of the task's detail, from `SAL-PL-53d`, is where that step's overrun is read. A step's amount is the most that any one of the step's listed tasks is over. The rule of "The right-hand column" that figures and findings come after what waits on the person is kept, the list is never folded, and the step adds the list and the step's line to that part of `layout.md`. `src/Salon.Core/` carries the figures to `PlanView` or `WorldView`; the words are in `src/Salon.UI/`; the scene of `SAL-PL-53d` in `src/Salon.Mock/Scenes.cs` shows the list. Update `docs/salon/manual/page.md`. A first-tier test catches a plan that does not name a step over its estimate, or names a step within it. Check the scene with `look`, at full width and at 640 pixels.
>
> This is step SAL-PL-53e of the plan in docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan's view in the column now has an "Over estimate" list, one line per step over with its letter, title and amount, directly above the Budget meter. A step with several tasks says "Over estimate" above its "Tasks" heading. A step's amount is the largest overrun among its tasks, not their sum. I ticked `SAL-PL-53e`.  **How it works** - `WorldView` fills `PlanStepView.OverEstimate`. It also puts the amount on each step's node, and the list of steps over on the plan's node (`StepsOver`). - `PlanCommands` takes that list as a parameter from the column. The plan the column gets from the feed has read no tasks, so it has no figures of its own.  **Other changes** - **Scene:** step a in the `over-estimate` scene now has a second task, within its estimate, so there is a step view to show the line. - **Existing test:** `MockTests` compares nodes, so I had it compare `StepsOver` by its contents, as it already does for `Parts`. - **Styles:** I added a few rules to `salon.css` for the list's heading and spacing. - **Docs:** `layout.md` and `page.md` are updated.  **Checks** - The build passed. The UI tests and the selected Core tests passed, including the new one in `WorldViewTests`. Salon runs the full first tier next. - With `look`, the list sits directly above the Budget meter and unfolded at full width and at 640 pixels. Step a's view shows "Over estimate" above "Tasks". I checked the step view at full width only. - No `look` or test covered a plan with no Budget meter. The list's condition does not depend on the meter, so it should appear in the same place. | 102466 | 18581dd6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: List on a plan with no Budget meter not looked at   No scene shows a plan where `runs && plan.Spent` is false. In `PlanCommands.razor` the list's condition is `whole && Over.Count > 0`, which does not depend on the meter, so it should stand in the same place. I did not see it on the page. - follow-up: Parts carry no OverEstimate of their own   `WorldView` fills `OverEstimate` on each step, and a part's tasks count for the split step through `TaskIds`, as the task asked. The parts in `Parts` keep it null. Nothing reads it there today. | 78252 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,670 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 15, `build` 1, `look` 3, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 3, `build` 1, `look` 2, `test` 1

## Friction

- waited: 19 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: List on a plan with no Budget meter not looked at   No scene shows a plan where `runs && plan.Spent` is false. In `PlanCommands.razor` the list's condition is `whole && Over.Count > 0`, which does not depend on the meter, so it should stand in the same place. I did not see it on the page. - follow-up: Parts carry no OverEstimate of their own   `WorldView` fills `OverEstimate` on each step, and a part's tasks count for the split step through `TaskIds`, as the task asked. The parts in `Parts` keep it null. Nothing reads it there today."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
