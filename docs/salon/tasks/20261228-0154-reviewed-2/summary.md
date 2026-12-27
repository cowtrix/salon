---
task: 20261228-0154-reviewed-2
address: SAL-TK-1062
workflow: reviewed
steps: SAL-PL-96b
stopped: reviewed
started: 2026-12-27T14:54:37Z
ended: 2026-12-27T16:00:06Z
branch: sal/tk-1062
base: 1a69e5b5ccc5a5c75643ab0cd39f939c3bca83ae
tokens: 1264089
by-model: claude-opus-5-6=269609, claude-sonnet-5-6=724871
budget: 0
---

# Task 20261228-0154-reviewed-2

## Task

> Take finished work off the top of the plane, and put one Archive control in each repository's region in its place.
>
> ## Settled
> - By the person: a task that lands or is declined, and a plan with nothing left live, leaves the plane at once. No recent ones stay. What waits on the person stays.
> - The control stands in every region, also where nothing is finished. It shows the `archive` icon of `wwwroot/icons/lucide.svg` and the word "Archive", and no count.
> - For now a press opens the repository's list, as "+N" does (`OpenList` in `Plane.razor`). A later step, SAL-PL-96d, opens a dialog there. Build no dialog.
> - SAL-PL-96j, which comes after this step, gives names to the waiting tasks that have no room in `crowded-repository`, and makes the repository's own name readable. Do not change the spacing of the fans or the rank of unfinished work for that.
>
> ## Where to start
> - `src/Salon.UI/Plane/PlaneLayout.cs`: `Place` holds the fans and the wedge. `running` there already keeps an ended plan with a live task, also a mend, which sits in the plan itself and not in a step. The `Wedge*` helpers, `FinishedShown`, `EndedPlansShown`, `Region.Earlier` and `EarlierCount` go or change with the wedge.
> - `src/Salon.Core/WorldView.cs`: `Unread(TaskView)` and `Add` build a task's node. An unread task has `Live = false` and the state Failed, and `Problem` alone does not mark it, because a task that could be read may have a `Problem` too. Give `WorldNode` its own mark for it.
> - `src/Salon.UI/Plane/Plane.razor`: the `rest earlier` group draws "+N"; `Standing` gives the element that stands for the focus; `Labels` keeps names off "+N"; `Label` gives a small mark no name.
> - `src/Salon.UI/wwwroot/salon.css`: the `.rest` rules style "+N".
> - `src/Salon.UI/Plane/PlaneLabels.cs`: `Of` keeps names at 12 screen pixels or more.
> - `src/Salon.UI/Plane/PlaneKey.razor`: has the line "Small task: finished".
>
> ## Points to get right
> - **One function.** It takes the world and a task's or plan's node, and `Place` asks it. SAL-PL-96d will ask it for every finished task of the repository, also one inside a plan, so it must answer for those too. Put it where both can call it.
> - **A plan.** A landed plan with a human step left is not `Finished`, so its node is `Live`. `WaitsInside` says that something in it waits on the person. `WaitsOnHuman` can be set on an ended plan whose owner asks something. No code sets `Problem` on a plan's node where `WorldView` builds it. Count a task in the plan that cannot be read as a problem of the plan: otherwise an ended plan would take such a task off the plane with it.
> - **A task.** `Live` already covers one that escalated, ran over its budget or waits at a gate. A task that was declined or given up and is finished leaves the plane.
> - **The control's place.** It is the lowest thing in the region, clear of the tasks' fan and the names under it. It may step outward when the fan opens a new arc; nothing else may move for that. Region size is worked out from the marks' extent, so the control must lie inside the circle. Keep the region no larger than it needs to be: `crowded-repository` was about 2,960 units wide with the wedge, and a Specialist's press target is under 24 pixels on a phone above 2,990.
> - **The control on a phone.** Give it an unseen press target, as `SpecialistTarget` does for a Specialist in `PlaneMark.razor`, that covers no neighbour. Draw its word through `PlaneLabels`, so that it is not under 12 pixels.
> - **Keyboard.** Finished tasks are still siblings in the world, so the arrows still reach them, and the focus then stands on the Archive control. Show the focus on the control, and make Enter and Space do what the control announces while the focus stands there. Say in the account how many presses of an arrow it takes to get past the finished work in `sixty-finished`.
> - **Selection.** A finished task or ended plan opened from the list, by `?at=` or by `/find` keeps its column and its scene. Coming out of the scene must leave a sensible view, though there is no mark to come back to (`Passage`, `SceneView` and `BringIntoViewAsync` in `Plane.razor`).
> - **Links.** At the top, `Stand` in `Plane.razor` draws a link to what holds a thing with no mark. Check that no line now runs to the Desk because a plan has left.
> - **Inside a scene nothing changes.** Finished tasks in a plan's or step's scene are drawn as before. Check whether `FinishedRadius`, `LabelRank.Finished` and the rule on finished work far out are still used there before you remove any of them, and word the key and `layout.md` by what is still true.
>
> ## Tests
> - `PlaneLayoutTests.cs`: rewrite `Every_live_task_the_twenty_newest_finished_and_an_earlier_mark_have_a_place_and_the_rest_have_none` and `The_earlier_mark_is_there_only_when_finished_tasks_are_behind_it`. Its overlap and sector checks measure `Region.Earlier`; have them measure the control. Build worlds with `Made.World`, as the tests there do.
> - `PlaneFollowTests.cs`: the three tests named `..._behind_earlier_...` hold the focus, the selection and `?at=` for a task with no mark. Rewrite them to the control.
> - `PlaneTests.cs`: `A_plan_that_has_ended_is_small_and_what_is_beneath_it_stands_only_in_its_scene_and_its_steps` and `The_ended_plans_drawn_are_the_newest_by_number_whatever_order_they_come_in` state the old rule. Keep what `A_plan_that_has_ended_with_a_task_still_live_and_that_task_in_its_steps_scene_are_as_large_as_ones_that_run` guards.
> - `PlaneMarkTests.cs`, `PlaneSceneTests.cs`, `PlaneScenePageTests.cs` and `PlaneStableLayoutTests.cs` also use the small marks or `Region.Earlier`.
> - `tests/Salon.Core.Tests/WorldViewTests.cs`: the new mark for a task that cannot be read, beside one given up and one with a `Problem` that could be read.
>
> ## Documents
> - `docs/salon/styles/layout.md`, "The plane": the bullets that begin "A side fills columns", "A name is never smaller" and "A name goes under its mark".
> - `docs/salon/manual/page.md`: the bullet "Names on the plane can be read at any zoom", and whatever else it says of finished tasks or ended plans on the plane. The bullet "Archived tasks" speaks of tasks put away with `/archive`, which are another thing: leave it to SAL-PL-96d.
>
> The step's line, as the user approved it: **Finished work leaves the plane.** `PlaneLayout.Place` no longer draws a finished task or an ended plan. One function says whether a task or plan stays on the plane, so that SAL-PL-96d can list exactly what the plane leaves out. A task stays while it is live, waits on the person or cannot be read. A plan stays while it is live, waits on the person, holds something that waits on the person or a live task, or has a problem. `WorldView` marks a task that cannot be read, by its `Unread` rule, because the state Failed alone does not tell such a task from one given up. An Archive control, with the `archive` icon, takes the place of the wedge and of `Region.Earlier`: it stands at the very bottom of every region and opens the repository's list. A selected task or plan with no mark keeps its column and its scene, and focus that would fall on such a mark falls on the Archive control (`Standing` in `Plane.razor`). Change what `docs/salon/styles/layout.md` says of the order of names and of finished work far out, the plane's key, and what `docs/salon/manual/page.md` says of the plane's finished tasks and ended plans. Tests are to catch a landed plan with a step left to the person, a failed or escalated task, a task that cannot be read, or an ended plan with a live task that has no mark. Tests are to catch a finished task or ended plan that is still drawn. Look in light and dark at 1280 x 720 and 390 x 844 at `sixty-finished`, `plan-among-finished`, `plan-waits-on-you` and `three-repositories`, and say in the account what was seen.
>
> This is step SAL-PL-96b of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Finished tasks and ended plans now leave the plane, and each repository's region has one Archive control at its foot. It opens the repository's list. The build passes, and the test classes I ran pass (91 in Core, 1,035 in UI); only documents changed after that run. I did not run the whole suite myself. I ticked step SAL-PL-96b.  **What changed** - **One function:** `PlaneLayout.Stays` decides whether a task or plan keeps its mark. - **Unreadable tasks:** `WorldView` now marks a task that cannot be read, so it stays on the plane, and so does a plan that holds one. - **The control:** it replaces both the "+N" wedge and the earlier mark, with the `archive` icon and the word "Archive". Focus on finished work stands on it, and Enter or Space opens the list. - **Documents:** I updated the plane's key, `layout.md` and `page.md`.  **Arrow presses in `sixty-finished`:** 60 presses from "Report totals" reach the last finished task, with focus on the Archive control throughout. The arrows don't wrap and finished tasks come last, so nothing lies beyond them. I counted this from the code, not by pressing in a browser.  **What the pictures showed** (all four scenes, light and dark, at 1280 x 720 and 390 x 844): - **All scenes:** no finished task or ended plan was drawn, and the Archive control sat at the bottom of each region, clear of marks and names. - **`sixty-finished` and `plan-among-finished`:** only the Desk, the one running item and the control are left, so the region is mostly empty. - **`plan-waits-on-you`:** the landed plan with steps left to you stays, beside the running plan and the one loose running task. - **`three-repositories`:** "Faster nightly index" has no name at either size, and on a phone only the `demo` region is in view.  **Not checked** - I did not see the control's keyboard focus ring in a browser. - I did not press the control on a phone-sized screen. - I did not look at `crowded-repository`.  **For later** - I changed `src/Salon.UI/wwwroot/salon.css`, which the plan does not list for this step, because it held the styles for "+N". - If SAL-PL-96d builds its dialog outside `src/Salon.UI/Plane/`, `Stays` should move so that nothing outside the plane depends on `PlaneLayout`.  No package or project references were added. | 456315 | 772ab186 |
| check | 1 | driver | failed: check failed: test: 5 tests failed: `Salon.UI.Tests.PlaneWaitingTests.A_task_that_waits_after_es…` and 4 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Finished work now leaves the plane, and each repository's region has one Archive control at its foot that opens the repository's list. The check failed last time because five UI tests still expected finished tasks to be drawn. I updated them, and all 4,485 UI tests in the check's tier now pass. The build passes. I changed no product code this attempt.  **What the step changed** - **One function:** `PlaneLayout.Stays` decides whether a task or plan keeps its mark. - **Unreadable tasks:** `WorldView` now marks a task that cannot be read, so it stays on the plane, and so does a plan that holds one. - **The control:** it replaces both the "+N" and the earlier mark, with the `archive` icon and the word "Archive". Focus on finished work stands on it, and Enter or Space opens the list. - **Documents:** I updated the plane's key, `layout.md` and `page.md`. SAL-PL-96b is ticked in the plan. - **A file the plan doesn't list:** `src/Salon.UI/wwwroot/salon.css`, because it held the styles for "+N".  **The five tests** - Tests that expected a mark for a given-up or finished task now expect none. - When a task finishes, the tests check that the marks which move up keep their elements and take their new places. - In the shared keyboard test, focus on a finished task is now expected to show on the Archive control.  **Arrow presses in `sixty-finished`:** from "Report totals", one press moves to the first finished task and focus shows on the Archive control. The 60th reaches the last finished task. Finished tasks come last and the arrows don't wrap, so nothing lies beyond them; you go back with Up or Left. In the browser, focus was still on the control after 70 more presses. The figure of 60 comes from the number of finished tasks.  **What the pictures showed**  This attempt: - **`sixty-finished`:** the focus ring on the control is visible at 1280 x 720, and Enter opened the list. At 390 x 844, clicking the control also opened the list. - **`crowded-repository`** (1280 x 720 light, 390 x 844 dark): the control sits below the tasks' fan, clear of marks and names. Many tasks have no name, which SAL-PL-96j is to fix.  The last attempt, with the same product code, looked at `sixty-finished`, `plan-among-finished`, `plan-waits-on-you` and `three-repositories` in light and dark at both sizes: - **All four:** no finished task or ended plan was drawn, and the control was at the bottom of each region. - **`sixty-finished` and `plan-among-finished`:** only the Desk, the one running item and the control are left, so the region is mostly empty. - **`plan-waits-on-you`:** the landed plan with steps left to you stays. - **`three-repositories`:** "Faster nightly index" has no name at either size, and on a phone only the `demo` region is in view.  **Not checked** - I did not try the control by touch on a real phone. - I did not run the process tier; nothing here changes what starts git, salon or a server.  **For later:** if SAL-PL-96d builds its dialog outside `src/Salon.UI/Plane/`, `Stays` should move somewhere both can call.  No package or project references were added. | 134932 | 0fbfafe6 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Leaving a finished task's scene can show another repository   `SceneView` in `src/Salon.UI/Plane/Plane.razor` was not changed, though the task names it with `Passage` and `BringIntoViewAsync`. It returns `_topView` when `_layout.Find(focus)` is null, and that is now so for every finished task and ended plan. So the old top view comes back even where it does not hold the Archive control the focus stands on. The refit branch of `OnAfterRenderAsync` sets `_focus` without a move, so nothing corrects it.      Seen in `look`: scene `three-repositories`, `/plane`, 1280 x 720, view on `demo`. Type `/find Billing rename` (a finished task of `atlas`), press Enter, click `.bound-box`, press Escape. The view ends on `demo` and the column and the bar turn to demo's Desk. By the code the focus is still on the atlas task, so it stands on atlas's Archive control, out of sight, and Enter would open atlas's list. No control in view shows the focus. Before this change a recently finished task had a mark, so the check on `top.Holds` sent the view to its repository.      Have `SceneView` use the Archive control where the focus has no mark, as `BringIntoViewAsync` does: `_layout.Find(focus) ?? ArchiveFor(_layout, focus)?.Archive`. Check that the fallback then shows the focus's repository and not the one last looked at. Add a test: the top view on one repository, a finished task of another selected and left, and the passage ends on a box that holds that other repository's Archive control. `A_view_reported_with_the_number_of_an_earlier_passage_...` in `PlaneScenePageTests.cs` shows how to report a view and read the passage. - to fix: A finished task in a live plan passes through Archive   Found by reading. In both loops of `Passage` (`Plane.razor`), `before.Find(id) ?? ArchiveFor(before, id)?.Archive` is tried on the scope itself before its parents. `ArchiveFor` answers for any task that does not `Stays`, also one inside a plan that is still on the plane. So opening a finished task of a running plan from the top, by `/find` for example, grows the scene out of the Archive control and not out of the plan's square, and going from its scene straight to the top shrinks into the control. Before the change the loop walked up to the plan's mark. `PlaneScenePageTests.cs` states that rule at about line 1140, 'the thing with a mark that holds the scene stands for it', but tries it only with a task for which it still holds.      Look for a mark on the thing and all that holds it first, and take the Archive control only where none has one. Add a row or test for a finished task in a live plan. `Archived()` and `Standing()` use the same `ArchiveFor`, so decide there too whether focus on such a task at the top belongs on the control while its plan has a mark, and say which in the account. - to fix: A comment in Links is cut off from its code   In `Links` in `Plane.razor` the new check on `Left` was put between the comment 'An end that is not drawn is stood for by what is drawn and holds it; in a scene, one outside it by its proxy.' and the `Stand` line it explains. The two comments now read as one above the `Left` check, and they contradict each other: one says an undrawn end is stood for, the next that its link is dropped. Put the `Left` check with its own comment first, and the older comment back above `var (a, b) = ...`. - follow-up: Only files under Plane/ may call PlaneLayout.Stays   The task asks for the function where both this step and SAL-PL-96d can call it. `SkinSeamTests` (in `SkinContractTests.cs`) fails for any file of `src/Salon.UI` outside `Plane/` that contains the name `PlaneLayout`. SAL-PL-96d can use `Stays` as it stands only if its dialog, or what gathers its rows, is under `Plane/`. The function reads only the world and knows nothing of drawing, so it could stand beside `WorldNode` in `WorldView.cs`. As the change goes back anyway, moving it now is cheap; otherwise SAL-PL-96d must do it. - unverified: The Archive control under a finger on a real phone   By the numbers the control's press target has a radius of 92 units, the same as a Specialist's, and it stands clear of the tasks' marks in `crowded-repository` at 390 x 844. No tool here gives a touch. The person can open `serve --mock` with `crowded-repository` on a phone and tap the Archive control: it should open the list of `demo`, and a tap on a task of the lowest arc should still open that task. | 293842 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: Finished tasks and ended plans now leave the plane, and each repository's region has one Archive control at its foot that opens the repository's list. All three review findings are fixed. The build passes, and the first-tier tests of the UI (4,487), Core (2,905) and Host (694) projects passed. After that run I edited only `page.md`.  **What the step does** - **One function:** `WorldView.Stays` decides whether a task or plan keeps its mark. SAL-PL-96d can call it as `world.Stays(node)` from anywhere in the UI. - **Unreadable tasks:** `WorldView` marks a task that can't be read, so it stays on the plane, and so does a plan that holds one. - **The control:** it replaces the "+N" and the earlier mark, with the `archive` icon and the word "Archive". Enter or Space opens the list while focus stands on it. - **Documents:** the plane's key, `layout.md` and `page.md` say the new rule. SAL-PL-96b is ticked in the plan.  **The review's findings** - **Leaving a finished task's scene:** the view now ends where the task's Archive control is. I repeated the reviewer's walkthrough in `three-repositories`, and it ended on `atlas` with its control in view. No focus ring showed because the walk used a mouse click; marks behave the same way. - **A finished task in a live plan:** its scene now opens from and closes into the plan's mark. - **The comment in `Links`:** it sits with its code again. - **Stays' location:** I moved it into `Salon.Core`, as the reviewer suggested.  **A choice to check:** focus on a finished task in a live plan does not go to the Archive control, because the task hasn't left the plane while its plan is there. It shows on the repository's region, as for a live task in a plan, and Enter goes back into the task's scene.  **Arrow presses in `sixty-finished`:** from "Report totals", one press moves to the first finished task, and focus shows on the Archive control. The 60th press reaches the last of the 60. The arrows don't wrap, so you go back with Up or Left.  **What the pictures showed**  These are from earlier attempts; the drawing code hasn't changed since. I looked at `sixty-finished`, `plan-among-finished`, `plan-waits-on-you` and `three-repositories` in light and dark at 1280 x 720 and 390 x 844. - **All four:** no finished task or ended plan was drawn, and the control was at the bottom of each region. - **`sixty-finished` and `plan-among-finished`:** only the Desk, the one running item and the control are left, so the region is mostly empty. - **`plan-waits-on-you`:** the landed plan with steps left to you stays. - **`three-repositories`:** "Faster nightly index" has no name at either size, and on a phone only the `demo` region is in view. - **`crowded-repository`:** the control sits below the tasks' fan, clear of marks and names. Many tasks have no name, which SAL-PL-96j is to fix.  **Not checked** - I haven't tried the control by touch on a real phone. - I didn't run the process tier; nothing here changes what starts git, salon or a server.  `src/Salon.UI/wwwroot/salon.css` isn't in the plan's file list; I changed it because it held the styles for "+N". No package or project references were added. | 133624 | 670cd353 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The Archive control under a finger on a real phone   No tool here gives a touch. By the code the control's unseen press target has the radius of a Specialist's (`PlaneLayout.SpecialistTarget`), and the layout tests hold it clear of the tasks' marks. In `crowded-repository` at 390 x 844 it is drawn below the lowest arc, with its word readable. The person can open `serve --mock` with `crowded-repository` on a phone and tap the Archive control: the list of `demo` should open. A tap on a task of the lowest arc should still open that task. | 245376 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 5 tests failed: `Salon.UI.Tests.PlaneWaitingTests.A_task_that_waits_after_es…` and 4 more. It was run twice: Salon.UI.Tests.PlaneWaitingTests.A_task_that_waits_after_escalating_or_stopping_for_budget_has_the_waits_sign_and_one_that_was_given_up_does_not, Salon.UI.Tests.PlaneNavigationTests.A_change_that_moves_nothing_draws_nothing_and_a_task_that_finishes_draws_again_only_what_moved_or_changed, Salon.UI.Tests.PlaneWithAPlanTests.A_task_of_no_plan_stands_at_the_top_and_a_task_of_a_plan_in_its_steps_scene, Salon.UI.Tests.PlaneSkinContractTests.Arrows_move_between_siblings_enter_goes_in_and_escape_comes_out, Salon.UI.Tests.PlaneNavigationTests.A_task_that_finishes_keeps_its_element_and_is_given_its_new_place_by_a_style alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,222 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 12,224 tests passed

## Tool calls

- implement attempt 1: `read_file` 65, `search_files` 45, `build` 3, `test` 2, `look` 16, `plan_step` 1, 1 refused
- implement attempt 2: `search_files` 21, `read_file` 13, `test` 1, `build` 1, `look` 7
- review attempt 1: `read_file` 20, `build` 1, `search_files` 14, `look` 9, 4 refused
- implement attempt 3: `search_files` 17, `read_file` 7, `test` 3, `build` 1, `look` 1, `plan_step` 1
- review attempt 2: `read_file` 20, `build` 1, `search_files` 11, `test` 1, `look` 9

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166763, 171338
- waited: 16 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 4 times: "This file has 5 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: The Archive control under a finger on a real phone   No tool here gives a touch. By the code the control's unseen press target has the radius of a Specialist's (`PlaneLayout.SpecialistTarget`), and the layout tests hold it clear of the tasks' marks. In `crowded-repository` at 390 x 844 it is drawn below the lowest arc, with its word readable. The person can open `serve --mock` with `crowded-repository` on a phone and tap the Archive control: the list of `demo` should open. A tap on a task of the lowest arc should still open that task."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneKey.razor`
- `src/Salon.UI/Plane/PlaneLabels.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.UI.Tests/OutlineTests.cs`
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs`
- `tests/Salon.UI.Tests/PlaneFollowTests.cs`
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneMarkTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
- `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
- `tests/Salon.UI.Tests/PlaneWaitingTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
