---
task: 20261216-1309-reviewed
address: SAL-TK-469
workflow: reviewed
stopped: gate
started: 2026-12-16T02:09:58Z
ended: 2026-12-16T02:28:38Z
branch: sal/tk-469
base: 393479ccf21998f5bc3d140b99d70174f452b2ec
tokens: 296870
by-model: claude-opus-5-5=41837, claude-sonnet-5-5=213196
budget: 0
---

# Task 20261216-1309-reviewed

## Task

> A task that mends a plan's branch (for example one that mends a merge of main into sal/pl-39, such as SAL-TK-468) is shown outside the plan it mends. It should show as a child of that plan, wherever salon groups tasks by plan.
>
> WHAT EXISTS. The task already knows its plan: `TaskState.Plan` with `TaskState.Mend` set or `PlanSteps` empty (src/Salon.Core/StepStanding.cs, `Place`), and the plan's run records it (`PlanTask.Mend`, src/Salon.Core/PlanRun.cs). The grouping loses it. In src/Salon.Core/WorldView.cs (about line 270) a task sits beneath the first plan step that covers it, and a mend covers no step, so it has no place under the plan. The Desk's task list (src/Salon.Engine/DeskRoom.cs, about line 549) names a plan only through `PlanSteps` ('for SAL-PL-...'). `StepStanding.BuiltPlan` returns null for a mend on purpose; check its callers before changing what it means.
>
> WANTED. A mend of a plan's branch, both the conflict mend and an owner's `mend` of a failing check, sits beneath its plan's node in the plane and in any list that groups a plan's tasks, and the Desk's list says which plan it mends (for example 'mends SAL-PL-39'). It is not drawn under any step and counts toward no step's state. A plan that has a mend under way, stopped or waiting on the person shows that on the plan as it does for its other tasks. Finished plans and archived tasks behave as today. Find the other places that group by plan (the left bar, the column's plan view, `salon` commands) and give each the same rule or say why not.
>
> DONE WHEN. Tests catch a mend drawn outside its plan, a mend placed under a step, and a Desk list line that names no plan for a mend. Look at a mock scene with a plan that has a mend (add one in src/Salon.Mock/Scenes.cs if none) with `look`, light and dark.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've finished the work and filed the report, so here is the result.  A mend of a plan's branch now sits under its plan instead of outside it, for both conflict mends and owner's mends. It is under none of the plan's steps and doesn't change any step's state.  - **Plane:** mends stand in a row below the steps, on either side of the connecting line. A finished plan with a mend still under way now counts as live. - **List view:** mends appear under their plan. - **Plan column:** there is a new "Mends" section. - **Desk task list:** the line for a mend now ends with `mends DEM-PL-1` (or whichever plan it mends). - **Mock scene:** I added `plan-mend`, with one mend under way and one escalated.  The left bar groups only by repository, and `salon plan show` and the plan summary already listed mends, so I didn't change them.  The build passed, and so did the test classes I selected. I didn't run the whole suite, or the tests the project's filter leaves out (process, slow, live and flaky). I looked at the plan in the plane in light and dark, and at the list view in light only. The labels under the mend marks don't show at the zoom in those pictures, and neither do the step titles.  Still open: - **No test for one case:** a finished plan with a mend still under way is covered by neither a test nor the mock scene. - **Manual:** I couldn't edit `docs/salon/manual/page.md`. It should list the `plan-mend` scene and say that mends sit beneath their plan. | 213196 | 1171d02e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Mends sit under their plan in plane, list and column   WorldView.Of now parents a task with a plan and no plan steps (TaskView.Mends) on the plan's node when no step covers it. Step states and Holds/Stalls are untouched, so a mend counts toward no step. The Desk.Line suffix ' \| mends <plan>' reaches the Desk's list through DeskRoom.cs:549. TaskView.Mends follows the same rule as StepStanding.Place: a plan set with no steps means a mend, and the driver sets Plan only for plan tasks (Driver.cs:409). I looked at plan-mend in dark (/plane and /list on DEM-PL-1). The two mends stand under the plan, below the gate and on either side of the line. The plan shows 'Waiting inside' for the escalated mend, the column has a 'Mends 2' section, and the list groups both mends under the plan. - note: Tests catch the three cases the task named   A_mend_of_a_plans_branch_is_beneath_the_plan_and_under_none_of_its_steps fails if the mend's parent is the Desk or a step, and fails if a step's state changes. A_line_for_a_mend_names_the_plan_it_mends fails if the line has no 'mends' suffix, and also fails if a task that builds steps is called a mend. The WaitsInside assert already held before this change through stoppedPlans, so it adds nothing new. That is harmless. - follow-up: No test of an ended plan kept live by a mend   PlaneLayout (about line 906) now treats an ended plan with a live mend as running. No test and no mock scene covers this, as the author also said. A mock scene would be worth adding. - follow-up: page.md should list plan-mend and say where mends go   docs/salon/manual/page.md should list the plan-mend scene. It should also say that a mend of a plan's branch sits beneath its plan and under none of its steps. The author could not write that file. | 83674 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,821 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 2, `look` 2
- review attempt 1: `build` 1, `look` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Mends sit under their plan in plane, list and column   WorldView.Of now parents a task with a plan and no plan steps (TaskView.Mends) on the plan's node when no step covers it. Step states and Holds/Stalls are untouched, so a mend counts toward no step. The Desk.Line suffix ' | mends <plan>' reaches the Desk's list through DeskRoom.cs:549. TaskView.Mends follows the same rule as StepStanding.Place: a plan set with no steps means a mend, and the driver sets Plan only for plan tasks (Driver.cs:409). I looked at plan-mend in dark (/plane and /list on DEM-PL-1). The two mends stand under the plan, below the gate and on either side of the line. The plan shows 'Waiting inside' for the escalated mend, the column has a 'Mends 2' section, and the list groups both mends under the plan. - note: Tests catch the three cases the task named   A_mend_of_a_plans_branch_is_beneath_the_plan_and_under_none_of_its_steps fails if the mend's parent is the Desk or a step, and fails if a step's state changes. A_line_for_a_mend_names_the_plan_it_mends fails if the line has no 'mends' suffix, and also fails if a task that builds steps is called a mend. The WaitsInside assert already held before this change through stoppedPlans, so it adds nothing new. That is harmless. - follow-up: No test of an ended plan kept live by a mend   PlaneLayout (about line 906) now treats an ended plan with a live mend as running. No test and no mock scene covers this, as the author also said. A mock scene would be worth adding. - follow-up: page.md should list plan-mend and say where mends go   docs/salon/manual/page.md should list the plan-mend scene. It should also say that a mend of a plan's branch sits beneath its plan and under none of its steps. The author could not write that file."

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
