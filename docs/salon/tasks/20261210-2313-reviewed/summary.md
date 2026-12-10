---
task: 20261210-2313-reviewed
address: SAL-TK-280
workflow: reviewed
steps: SAL-PL-26c
stopped: reviewed
started: 2026-12-10T12:13:11Z
ended: 2026-12-10T12:28:31Z
branch: sal/tk-280
base: f12454e60654aaf10a3ee200a1cb9e55ecbd5501
tokens: 244046
by-model: claude-opus-5-5=39573, claude-sonnet-5-5=164900
budget: 0
---

# Task 20261210-2313-reviewed

## Task

> A task inside a plan can be stopped and waiting on the person (escalated, over budget, or at its provider's limit). The data for showing that on the plan is built: `WaitsInside` on `WorldNode` (`src/Salon.Core/WorldView.cs`) is set on a plan's node and on each step's node, and on `PlanStepView` for a split step's parts, which are not nodes of their own and are held in the step node's `Parts`. This step shows it.
>
> What is wanted:
> - The rows of a plan and of a step show "waiting inside" beside their state ("running") where `WaitsInside` is set. The changes are in `World/Outline.razor`, `World/WorldColumn.razor` (which also lists a split step's parts), `WorldSession.cs` and `Plane/PlaneShape.cs` under `src/Salon.UI`.
> - The spoken name of a row says the same words (`WorldSession.SpokenName`).
> - The plane shows its existing waiting sign (`SignKind.Waits`) for the mark, with no new sign, and not two where a node also has `WaitsOnHuman`.
> - The sidebar's count (`Layout/Sidebar.razor`) and the Desk's "Waiting on you" list (`World/WorldColumn.razor`) count the stopped task once, and not also its step and its plan. They count `WaitsOnHuman`; leave what that flag means alone.
> - `src/Salon.Mock/Scenes.cs` gains a scene of a running plan with an escalated task.
> - `docs/salon/manual/page.md` names the scene in its list of scenes and says what the page shows.
>
> Tests in `tests/Salon.UI.Tests` cover the words on the rows and the two counts. The person will look at the new scene at the next gate, so look at it yourself on the plane and the list before you end.
>
> The step's line, as the user approved it: **Show the mark on the page.** The rows of a plan and of a step show "waiting inside" beside "running" where the new flag is set. The changes are in `World/Outline.razor`, `World/WorldColumn.razor`, `WorldSession.cs` and `Plane/PlaneShape.cs` under `src/Salon.UI`. The plane shows its waiting sign, and the spoken name of a row says the same words. The sidebar's count and the Desk's "Waiting on you" list count the task once. `src/Salon.Mock/Scenes.cs` gains a scene of a running plan with an escalated task. `docs/salon/manual/page.md` names the scene and says what the page shows. Tests in `tests/Salon.UI.Tests` cover the words on the rows and the two counts.
>
> This is step SAL-PL-26c of the plan in docs/salon/plans/SAL-PL-26-waiting-tasks-show-and-ticks-merge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The plan page now shows "waiting inside" beside the state of a plan, a step or a split step's part that holds a stopped task. Step `SAL-PL-26c` is ticked.  **What shows it** - The list's rows and the right-hand column, including the plan's step list, a step's parts and the header. Badges are capitalised like the others, so it reads "Running" and "Waiting inside". - Spoken names say "running, waiting inside". - On the plane, the plan and the step get the existing waiting sign, and never two. - The sidebar count and the Desk's "Waiting on you" list needed no change, since they only count `WaitsOnHuman`. Tests now cover that the stopped task counts once.  **New scene:** `waiting-inside` is a running plan whose step b is split. The task of part b.2 is escalated and step c is under way. `docs/salon/manual/page.md` names it and describes the mark. I looked at it on the plane and the list.  **Beyond what was asked** - The hover tip of a marked plan or step says "running, waiting inside" (`NodeTips.cs`). Without it, the plane's sign had no words except in the spoken name. - I changed one existing test, `A_scenes_tasks_are_folded_from_events_and_mapped_as_real_ones_are` in `MockTests.cs`. It compared a step's part list by reference, which fails for any scene with a marked part. It now compares the parts by value.  **For the gate:** on `/list`, the two badges squeeze a step's title on rows with the mark (step b reads "Broke…" at 1440 wide). The full title is in the right-hand column.  **Checks:** the build passes. The last full run of `Salon.UI.Tests` had one failure, because the new scene didn't move as time passed. I fixed that and re-ran the affected test classes (468 passed), but not the whole project again. | 164900 | e0753bad |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Everything SAL-PL-26c asks for is built. Outline.razor, WorldColumn.razor (the column head, the step-above section, the plan's step list, the Desk list and the split step's parts) and WorldSession.SpokenName now say "waiting inside" where WaitsInside is set. That text is a single constant, WorldSession.WaitingInside. NodeTips adds the same words to a node's State tip. That file is outside the four files the brief names, but the change is small and consistent with the rest. - PlaneShape.Signs shows the existing SignKind.Waits sign when either WaitsOnHuman or WaitsInside is set, so a node never gets two, and it keeps the AwaitingHuman exclusion. I checked the plane: the plan's mark and step b each carry one waiting sign. - The counts needed no code change. Sidebar.razor, Plane.razor and the Desk's "Waiting on you" list count WaitsOnHuman, and SAL-PL-26b does not set that flag on a plan or step for a stopped task. The new tests confirm both counts show 1, and so did the scene: the sidebar shows 1, and the Desk lists only the escalated task. - The new waiting-inside scene, the docs/salon/manual/page.md list of scenes and its description of what the page shows, and the MockTests list of scene names all agree. The MockTests change compares Parts separately because the view rebuilds a marked step's parts. That is accurate, since WorldView.cs:311 makes new part records. - WaitsInsideTests covers the words on the rows and in the spoken names, the plan's step list, the split step's parts, both counts, and the single waiting sign. It passes, and so does MockTests: 174 tests in Salon.UI.Tests. - I looked at the scene myself on /plane, /plane?at=plan, /list?at=plan, /list?at=step b and /list?at=desk. It reads as intended. - Minor style nit, not a reason to fail: in src/Salon.Mock/Scenes.cs, `Step("b","**Broken exports resume.**…` has no space after the comma. - Ticking step c in the plan is right: the whole step is built. | 79146 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,828 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 4, `look` 2, `plan_step` 1
- review attempt 1: `build` 1, `look` 2, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- Everything SAL-PL-26c asks for is built. Outline.razor, WorldColumn.razor (the column head, the step-above section, the plan's step list, the Desk list and the split step's parts) and WorldSession.SpokenName now say "waiting inside" where WaitsInside is set. That text is a single constant, WorldSession.WaitingInside. NodeTips adds the same words to a node's State tip. That file is outside the four files the brief names, but the change is small and consistent with the rest. - PlaneShape.Signs shows the existing SignKind.Waits sign when either WaitsOnHuman or WaitsInside is set, so a node never gets two, and it keeps the AwaitingHuman exclusion. I checked the plane: the plan's mark and step b each carry one waiting sign. - The counts needed no code change. Sidebar.razor, Plane.razor and the Desk's "Waiting on you" list count WaitsOnHuman, and SAL-PL-26b does not set that flag on a plan or step for a stopped task. The new tests confirm both counts show 1, and so did the scene: the sidebar shows 1, and the Desk lists only the escalated task. - The new waiting-inside scene, the docs/salon/manual/page.md list of scenes and its description of what the page shows, and the MockTests list of scene names all agree. The MockTests change compares Parts separately because the view rebuilds a marked step's parts. That is accurate, since WorldView.cs:311 makes new part records. - WaitsInsideTests covers the words on the rows and in the spoken names, the plan's step list, the split step's parts, both counts, and the single waiting sign. It passes, and so does MockTests: 174 tests in Salon.UI.Tests. - I looked at the scene myself on /plane, /plane?at=plan, /list?at=plan, /list?at=step b and /list?at=desk. It reads as intended. - Minor style nit, not a reason to fail: in src/Salon.Mock/Scenes.cs, `Step("b","**Broken exports resume.**…` has no space after the comma. - Ticking step c in the plan is right: the whole step is built."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/NodeTips.cs`
- `src/Salon.UI/Plane/PlaneShape.cs`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/WaitsInsideTests.cs`
