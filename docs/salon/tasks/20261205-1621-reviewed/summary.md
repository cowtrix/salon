---
task: 20261205-1621-reviewed
address: SAL-TK-237
workflow: reviewed
steps: SAL-PL-19j
stopped: reviewed
started: 2026-12-05T05:21:43Z
ended: 2026-12-05T06:20:03Z
branch: sal/tk-237
base: b6059b5c087cedc4e08264617eaf5639ee40f681
tokens: 734731
by-model: claude-opus-5-5=140929, claude-sonnet-5-5=452873
budget: 0
---

# Task 20261205-1621-reviewed

## Task

> The person asked of the plan view: "Show proxies for dependent tasks/steps".
>
> Core
> - `src/Salon.Core/PlanView.cs`: `PlanStepView.After` is made in `Of` from only the waits on the plan's own letters. Keep the waits on steps of other plans too (an `After` whose `Thing` is another plan and has a `Letter`). `After` itself is read elsewhere as own-plan letters, and `PlanStepView.Same` must compare what you add. Waits on whole plans or tasks are not asked for.
> - `src/Salon.Core/WorldView.cs`: make a `ComesBefore` link from the other plan's step node to the waiting step's, with a wait on a part standing for its step as `StepOf` does. The other plan may come later in the list, so link once all plan nodes exist; make no link where the other step has no node.
>
> Layout (`src/Salon.UI/Plane`: `PlaneLayout.cs`, drawn by `Plane.razor`)
> - Step's scene: a proxy above the bound for each step this one comes after, and below for each step that comes after it, from this plan or another. Such links join the scope itself, which has no mark in its own scene, so the generic loop in `PlaceProxies` places nothing for them; neither does it in a task's scene, where they join the task's parent step.
> - Scene of a step's task: the same for the step that holds it (its parent). The task's `FlowIn` stays at the left.
> - Plan's scene: a proxy for each step of another plan that a step here waits on. `Outside` today answers the other *plan* for such a step; the proxy must be the step. No proxy is asked for a step of another plan that merely waits on one of this plan's, and the new link must not bring one in there by the generic loop.
> - Proxies should be joined to what they relate to so that before and after read plainly, can be selected like other proxies (`ProxyLabel` already names a plan step), stay clear of each other, of other proxies and of marks, including with several on one side, and where possible their lines run through no mark.
> - `NameLine`, the scene's name over the bound, only clears `FlowIn`; it has to clear proxies above too. `Picture`/`Bounds` must hold them.
>
> Things the new cross-plan links touch
> - `Plane.razor` `Flow()` builds `after` from every `ComesBefore` link: a plan step that waits only on another plan's step should keep the flow line from the holder, as the top of its tree.
> - The gate `along` check in `PlaceProxies` likewise looks at any link from the gate; only links drawn within the plan can lie under the line down.
> - At the top scene the link will resolve to the two plans' marks; check that this draws sensibly. `PlanScene`/`PlaneTree`/`PlaneRouter` already take only links within the plan; keep the tree as it is.
>
> Mock: `plan-tree` (`PlanTree` in `src/Salon.Mock/Scenes.cs`) gains a second plan, with waits across the two such that a plan scene shows a proxy of another plan's step, and step and task scenes show proxies both above and below. `tests/Salon.UI.Tests/MockTests.cs` takes `Assert.Single(...Plans)` of this scene, and `PlaneRouterTests.cs` and `PlaneSceneTests.cs` load it too; keep what scene f put in it (see that MockTests test).
>
> Tests: Core tests for the kept waits and the links (either document order, a missing other plan, a part). Layout tests for each of the three kinds of scene. `PlaneSceneTests.cs` (around line 85) asserts where proxies may stand relative to the bound and will need to allow the new ones. Done when the build and the whole test suite pass; look at the scenes of `plan-tree` in the browser.
>
> Left to later steps: the owner mark atop the plan's square, and skipping the step scene for a step with one task.
>
> The step's line, as the user approved it: **Dependencies show as proxies.** `PlanStepView` in `src/Salon.Core/PlanView.cs` keeps waits on steps of other plans, and `WorldView` links them; `PlaneLayout.PlaceProxies` in `src/Salon.UI/Plane` stands, in a step's scene and in the scene of a step's task, a proxy for each step that the step comes after (above) and each step that comes after the step (below), and in a plan's scene a proxy for each step of another plan that is waited on. Core and layout tests check each. `plan-tree` in `src/Salon.Mock` gains the second plan.
>
> This is step SAL-PL-19j of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step `SAL-PL-19j`, so dependencies now show as proxies, and ticked it in the plan.  ## What changed - **Core:** plan steps now keep their waits on steps of other plans (`PlanStepView.AfterElsewhere`). `WorldView` links them whichever plan is listed first, a wait on a part counts as a wait on its step, and a missing step gets no link. - **Step and task scenes:** what the step comes after stands in a row above the bound, and what comes after it in a row below. Each proxy has a line to the bound. - **Plan scene:** each step of another plan that is waited on gets a proxy beside or above the square, with a line to each step that waits. A step elsewhere that only waits gets none. - **Other behaviour:**   - A step that waits only on another plan still has the flow line from the holder.   - Selecting a wait across plans keeps you in the waiting step's plan.   - The top scene draws one line per pair of plans in each direction. - **Mock:** `plan-tree` has a second plan, with waits in both directions.  ## Choices you might want to change - The lines joining proxies to the bound in step and task scenes can't be selected, because selecting that link would take you out of the scene. The proxies can be selected. - I changed some existing page and scene tests to fit. These lines are allowed to end at the bound, because a step has no mark in its own scene. Some proxies are now allowed above the bound, with the scene's name over them.  ## Verification - The build passed before I added the tests, and every later targeted run compiled once I fixed an error in one new test. - These runs passed:   - `PlanViewTests` and `WorldViewTests`: 108 tests.   - The plane scene, router, page, dependency and mock test classes: 377 UI tests.   - The other plane, session, outline, column and scope classes I selected: 492 UI and 5 Core tests. - One broader run, selecting `Salon.UI.Tests` and `Salon.Core.Tests` by name, was stopped at the 10-minute limit without a result. I don't know why. It may have pulled in slow tests, but I haven't shown that, so watch the `check` step. - I did not run the whole suite. - In the browser I looked at the top scene, both plan scenes and the scene of step `DEM-PL-1d`. **I did not see a task's scene in the browser**; my click did not get into it. A layout test covers it. - At the top, the two curves between the plan marks pass above and below the Desk mark and graze it. I judged that acceptable.  The owner mark on the plan's square and skipping the step scene for a one-task step are left to later steps, as asked. | 284761 | 9e06b778 |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.UI.Tests.PlaneSpokeTests.In_a_scene_nothing_has_a_lin…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The step is built, and both tests that failed the last check now pass. The build succeeds. I ran the `Salon.UI.Tests.Plane*`, `MockTests`, `PlanView`, `WorldView` and `WorldSession` tests (1,024 UI and 108 Core), and all passed. I did not run the whole suite; salon's check will.  **What the step does** - Plan steps now keep their waits on steps of other plans, and the world links them. - A step's scene, and the scene of its task, show what the step comes after above the bound and what comes after it below. - A plan's scene shows a proxy for each step of another plan that one of its steps waits on. - The `plan-tree` mock has a second plan.  **Fixes in this attempt** - **Lines in step and task scenes:** the lines from the bound to these proxies were marked up as `spoke`, the class for lines to a holder. They now have their own `join` class with its own styles, including under reduced motion. The scene tests were updated to match. - **Link-count test helper:** `LinksDrawn` in `PlaneTests.cs` expected a plan's scene to draw a line when another plan's step merely waits on one of its steps. The task says no proxy is shown for that, so the helper now leaves that link out.  **In the browser (`plan-tree`)** - **Step `d`:** `a` and `b` stand above, and `1f` and `2b` below. - **Both plan scenes:** each shows one proxy of the other plan's step, to the left. - **Top:** the two plans are joined by two faint curves that pass behind the Desk, one for each direction. It reads acceptably, but the Desk covers part of each. - **Task scene:** the proxies sit above and below with the flow at the left. My picture was zoomed far out, probably taken mid-transition, so I couldn't read its labels there. - **Labels:** in the step scene, the lines from the upper proxies cross the names under them slightly.  `SAL-PL-19j` was already ticked in the plan, so I made no further change there. I added no package or project references. | 95259 | e2fc8a7c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Join lines run through the names of the proxies above the bound, in both the step's scene and the step's task's scene. The task asks that before and after read plainly. `PlaceBeforeAndAfter` in `src/Salon.UI/Plane/PlaneLayout.cs` (`_joins.Add(... Straight(mark, middle ...))`) draws each line from the edge of the proxy towards the bound's middle. A proxy above the bound has its name drawn beneath it, so the line leaves the proxy and crosses that name. The plan-tree pictures show it: at `/plane?at=demo%2F%40plan%2FDEM-PL-1%2Fd`, and after choosing the task Upload progress, the solid lines from the proxies a and b strike through "DEM-PL-1a Exports record pr…" and "DEM-PL-1b A totals row". The proxies below are fine, because their names sit under the mark and away from the line. The line from a proxy above should start below its name, or the name should stand where the line does not cross it. A test should check that no join crosses a proxy's name. - Everything else checks out. `PlanStepView.AfterElsewhere` keeps waits on steps and parts of other plans, and `Same` compares it. `WorldView` links the waits once every plan has its nodes, in either order. A part stands for its step, and a step with no node gives no link. Plan scenes show a proxy only for another plan's step that is waited on, with its line through no mark. Step and task scenes show rows above and below; in the task's scene, `FlowIn` stays at the left. `NameLine` and `Bounds` hold the new proxies. Clicking a proxy selects its step. `Flow()` and the gate's `along` check consider only links within the plan. At the top scene, the waits between the two plans come to one curved line each way, which looks sensible. The plan-tree mock, the Core tests and the layout tests are there. The build passed; I did not run the tests again, because the check step had passed them (7,409). | 130880 |  |
| implement | 3 | claude-sonnet-5-5 | passed: I fixed the review finding: in the step's scene and the step's task's scene, the lines from the proxies above the bound no longer run through their names. The build passes, and the 377 tests in the five UI test classes I ran pass. I didn't run the whole suite; the check step does that.  - **The fix:** in `src/Salon.UI/Plane/PlaneLayout.cs`, each line from a proxy above now starts under its name and heads for the middle of the bound. A new `NameOf` method gives the room the name is written in. Lines to the proxies below are unchanged. - **Tests:** `PlaneDependencyTests` now checks that no join crosses any proxy's name, including with 1, 3 and 8 proxies a side. I changed one assertion in `PlaneScenePageTests` to expect a line above the bound to start under the name rather than at the mark's edge. - **In the browser:** in `plan-tree`, the step scene for `DEM-PL-1d` and the scene of its task Upload progress now show the names of proxies a and b clear of the lines. The lines above the bound are now short, and in the task scene their arrowheads were hard to make out in the picture. - **Not changed:** in the `DEM-PL-1` plan scene, the lines from the holding Desk proxy down to steps a and b still cross the word "Desk". These are the flow lines from the holder, not the new dependency joins, so I left them. They may be worth a later step.  The plan already showed step j as ticked, so I made no further change to it. | 72853 | f01fe426 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Core: `PlanStepView.AfterElsewhere` keeps waits on steps and parts of other plans. `After` still holds only the plan's own letters, and `Same` compares the new list. `WorldView` makes these `ComesBefore` links only after every plan has its nodes. A wait on a part links from its step, the same step is linked once, and no link is made where the other step has no node. Tests cover both document orders, a part, a missing step and a missing plan. - Layout: `PlaceBeforeAndAfter` puts proxies above the bound for the steps this one comes after and below for the steps that come after it. It does this in a step's scene and in the scene of a step's task, where the task's `FlowIn` stays at the left. `PlaceWaitedOn` puts a proxy of the other plan's step itself in a plan's scene, and none for a step of another plan that only waits on this one. The generic loop now skips links between steps, so it adds no extra proxy. `NameLine` and `Picture` now take in the proxies above the bound. The `along` check and `Flow()` now look only at links within the plan. At the top, the waits between two plans are drawn as one line. - I looked at plan-tree in the browser. In step d's scene and in its task's scene, a and b stand above and DEM-PL-1f and DEM-PL-2b below, joined to the bound, and nothing overlaps. The scene of plan 1 shows DEM-PL-2a beside step e. The scene of plan 2 shows DEM-PL-1d beside step b, and no line runs through a mark. The top scene shows the two plans joined by two curved lines that bend opposite ways. In a 1440-wide window, the label of plan 1's side proxy is too small to read at that zoom, as the step labels are; at 2400 wide it reads fully. - Nit, not a failure: `Plane.razor` `Links` adds `(a is null && b is null && PlaneLayout.BetweenSteps(...))`, but `a == b` is already true when both ends are null. The extra condition does nothing; its comment is the only reason to keep it. - Nit: the dependency proxies keep their 340-wide name room clear of each other, but proxies placed by the generic loop are only checked by distance between centres (`ProxyPitch`). In the uncommon case where a generic proxy stands near a dependency proxy below the bound, its label could overlap the dependency proxy's name. No current scene shows this. - The checks passed: the build, and 7,409 tests in the first tier. The plan's tick of step j matches what was built. I did not run the process tier. | 150978 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.UI.Tests.PlaneSpokeTests.In_a_scene_nothing_has_a_lin…` and 1 more. It was run twice: Salon.UI.Tests.PlaneSpokeTests.In_a_scene_nothing_has_a_line_to_what_holds_it_and_the_only_lines_are_the_flow_in_and_out, Salon.UI.Tests.PlaneLinkCurveTests.No_two_links_drawn_at_the_top_or_in_any_one_scene_have_the_same_path alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,409 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,409 tests passed

## Tool calls

- implement attempt 1: `build` 1, `look` 5, `test` 7, `report` 2, `plan_step` 1, 1 refused
- implement attempt 2: `build` 1, `test` 1, `look` 4, 1 refused
- review attempt 1: `build` 1, `look` 6
- implement attempt 3: `build` 1, `test` 2, `look` 2
- review attempt 2: `build` 1, `look` 7

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 23 were given."
- waited: 15 min in all to start or for the machine's resources
- refused: implement attempt 2: `plan_step` refused once: "Step j is ticked already."
- nothing new: implement attempt 3: changed no file that its earlier attempts had not; 72853 weighted tokens
- review finding: review attempt 2: passed with findings: "- Core: `PlanStepView.AfterElsewhere` keeps waits on steps and parts of other plans. `After` still holds only the plan's own letters, and `Same` compares the new list. `WorldView` makes these `ComesBefore` links only after every plan has its nodes. A wait on a part links from its step, the same step is linked once, and no link is made where the other step has no node. Tests cover both document orders, a part, a missing step and a missing plan. - Layout: `PlaceBeforeAndAfter` puts proxies above the bound for the steps this one comes after and below for the steps that come after it. It does this in a step's scene and in the scene of a step's task, where the task's `FlowIn` stays at the left. `PlaceWaitedOn` puts a proxy of the other plan's step itself in a plan's scene, and none for a step of another plan that only waits on this one. The generic loop now skips links between steps, so it adds no extra proxy. `NameLine` and `Picture` now take in the proxies above the bound. The `along` check and `Flow()` now look only at links within the plan. At the top, the waits between two plans are drawn as one line. - I looked at plan-tree in the browser. In step d's scene and in its task's scene, a and b stand above and DEM-PL-1f and DEM-PL-2b below, joined to the bound, and nothing overlaps. The scene of plan 1 shows DEM-PL-2a beside step e. The scene of plan 2 shows DEM-PL-1d beside step b, and no line runs through a mark. The top scene shows the two plans joined by two curved lines that bend opposite ways. In a 1440-wide window, the label of plan 1's side proxy is too small to read at that zoom, as the step labels are; at 2400 wide it reads fully. - Nit, not a failure: `Plane.razor` `Links` adds `(a is null && b is null && PlaneLayout.BetweenSteps(...))`, but `a == b` is already true when both ends are null. The extra condition does nothing; its comment is the only reason to keep it. - Nit: the dependency proxies keep their 340-wide name room clear of each other, but proxies placed by the generic loop are only checked by distance between centres (`ProxyPitch`). In the uncommon case where a generic proxy stands near a dependency proxy below the bound, its label could overlap the dependency proxy's name. No current scene shows this. - The checks passed: the build, and 7,409 tests in the first tier. The plan's tick of step j matches what was built. I did not run the process tier."

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/PlaneDependencyTests.cs`
- `tests/Salon.UI.Tests/PlaneRouterTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
