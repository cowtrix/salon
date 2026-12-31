---
task: 20261231-1450-assembled
address: SAL-TK-1211
workflow: assembled
stopped: gate
started: 2026-12-31T03:50:49Z
ended: 2026-12-31T04:14:47Z
branch: sal/tk-1211
base: fbef21972c9f882f8a672bb58bd6f2bb53cd6917
tokens: 578901
by-model: claude-opus-5-6=134928, claude-sonnet-5-6=309045
budget: 0
---

# Task 20261231-1450-assembled

## Task

> This task comes from feedback 28. The person wrote, looking at the scene of a running plan on the plane whose branch was being mended: "Show mend tasks as gate dependencies".
>
> ## What is wanted
>
> In a plan's scene on the plane, each open mend of the plan's branch stands directly before the gate it holds up, with a line into that gate drawn as a step's wait is drawn. The gate's tip then names the mend among what is not done before it. Today a mend stands in a row beneath the steps with no line to anything, so the picture does not say why the gate waits.
>
> ## Settled
>
> - **A mend** here is a task of a plan that builds none of its steps (`TaskView.Mends` in `src/Salon.Core/TaskView.cs`): a conflict mend and an owner's mend of a failing check alike. A Desk's proposal that mends a failed human step is something else and is left alone.
> - **Open** means not yet merged into the plan's branch and not declined or given up. An escalated, paused, stalled or queued mend is open.
> - **Which gate:** the gate whose landing is shown or under way (`PlanStepState.AtGate` or `Running` on a step with `Gate`), else the first gate in document order that is neither done nor dropped. One mend leads to one gate. Several open mends may lead to the same gate.
> - **No such gate**, as when only the person's steps are left: the mend stays in the row beneath the steps, with no line, as now.
> - **A mend that has ended** keeps the row beneath the steps and has no line.
> - A mend stays a child of its plan and of no step. It counts toward no step's state, and the list, the column's Mends section and the Desk's list stay as they are.
> - The link's state follows the rule of the other links into a step (`WaitOf` in `WorldView.cs`).
>
> ## Where to start
>
> - `src/Salon.Core/WorldView.cs`: `Of` adds each task last and puts a mend in its plan (the comment "A mend covers no step"). The links into steps are made earlier in the same method, as `LinkKind.ComesBefore`. `NotDoneBefore` reads those links, and `src/Salon.UI/NodeTips.cs` shows its result in the tip.
> - `src/Salon.UI/Plane/PlaneLayout.cs`, `PlanScene`: `waits` takes only links whose two ends are steps, and `rest` places everything else in the row beneath.
> - `src/Salon.UI/Plane/PlaneTree.cs`, `Spots`: a node's row is the longest way to it from a node that comes after nothing. A mend comes after nothing, so without more it would stand in the top row, far from its gate in a long plan. It must stand in the row just above its gate. Its place there must not draw a line that is not a real wait, and must not add a line from the Desk into the mend.
> - `PlaneLayout.BetweenSteps` is also used at the top of the plane, to join plans that wait on one another, and for the proxies of other plans' steps (`PlaceWaitedOn`, `PlaceBeforeAndAfter`, and `src/Salon.UI/Plane/Plane.razor`). A mend's link must change none of these, so do not widen that method without checking each use.
>
> ## Tests
>
> - `tests/Salon.Core.Tests/WorldViewTests.cs`, `A_mend_of_a_plans_branch_is_beneath_the_plan_and_under_none_of_its_steps`, holds what stays true of the parent and the states. Add beside it, with the same helpers (`WithPlan`, `APlan`, `PStep`, `StoppedTask`), tests that catch: an open mend with no link to its gate; a link to a later gate while an earlier one is not done; a link to the first open gate while another gate's landing is shown; a link from a mend that merged or was declined; and a link where no gate is left.
> - `tests/Salon.UI.Tests/PlaneSceneTests.cs` has `MadePlan` for made-up plans and `InScene.AssertSound`. Add tests that catch: a mend that is not in the row just above its gate in a plan of many steps in a chain; two mends of one gate that overlap; and a mend with no gate that leaves the row beneath the steps.
> - The theories over all mock scenes in `PlaneSceneTests`, `PlaneRouterTests` and `PlaneScenePageTests` must hold.
>
> ## Documents and the look
>
> - `docs/salon/manual/page.md`: the entry "A mend of a plan's branch sits beneath its plan" says that the plane draws mends in a row below the steps. Correct it.
> - `docs/salon/styles/layout.md`, section "The plane": add one rule for where a mend stands in a plan's scene, beside the rules for a plan's scene.
> - The mock scene `plan-mend` (`PlanMend` in `src/Salon.Mock/Scenes.cs`) already has a plan with a step under way, a gate and two open mends, one of them escalated. Use it, and add no new scene. Look at it at the normal and the narrow width, in light and dark, and check that both lines reach the gate, that no line or name lies on a mark, and that the step's own line into the gate can still be told apart.
>
> ## Done when
>
> In `plan-mend` both mends stand before gate c with a line into it, the gate's tip names them, and a plan with no open mend is drawn as it was. In the account, name anything else on the page that reads `WorldView.Links` and now shows the new link.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: In `plan-mend`, both open mends now stand just above gate c, each with a line into it, and the gate's tip lists them after step b (`DEM-PL-1b, DEM-TK-2, DEM-TK-3`). The build passes, and all Core and UI tests pass under the check's filter (3032 and 4800).  **What changed** - **Which mends get a line:** every open mend, meaning not merged, declined or given up. It goes to the gate whose landing is shown or under way, else the first gate neither done nor dropped. - **Approved but not yet merged:** such a mend still counts as open, so I adjusted `NotDoneBefore` to keep naming it in the tip. - **Everything else:** ended mends, and mends with no gate left, stay in the row beneath the steps with no line. A plan with no open mend is laid out as before. - **Docs and tests:** I updated `page.md` and `layout.md`, and added tests for the links and the placement.  **The look** I checked `plan-mend` at normal and narrow width, in light and dark. Both lines reach the gate and nothing lies on a mark. The lines pass behind the names "TK-2" and "TK-3", as step b's line does behind its name. Step b's line has its own drop, then shares the last stretch into the gate with the mends, as joined step lines do.  **Elsewhere the new link shows** - **List view:** an opened mend task now has a link row, as a step's wait does. - **Column:** selecting the line shows the link there, with its From and To. - **Line's spoken name:** it reads, for example, "Mend the branch of plan DEM-PL-1 comes before c The landing, not started".  The top of the plane, the joining of plans, the proxies and the step states are unchanged.  **One side effect** A gate that comes after no step loses its line from the Desk while a mend holds it up, and moves down a row so the mend can sit above it. This should be rare; a layout test covers the placement, but I haven't looked at it.  **Not checked by eye** I haven't seen a mend in a long chain (only tests cover it), or a mend line drawn as live into a gate whose landing is shown or under way. | 309045 | 9465a1d4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: An opened mend has a new link row in the list   In /list, opening an open mend (seen on plan-mend, DEM-TK-3) now shows a row "Link: Mend the branch of plan DEM-PL-1 comes before c The landing, not started". src/Salon.UI/World/Outline.razor lists every link that leaves a node. The task says the list stays as it is, and also asks the account to name whatever else now shows the link. The author named it and page.md describes it. The grouping, the closed rows, the column's Mends section and the Desk's list are as before, so I did not count it as a fault. If the list is to be wholly unchanged, leave a mend's link out of `links` in Outline.razor and take the clause out of page.md. - follow-up: Summary of NotDoneBefore no longer quite true   src/Salon.Core/WorldView.cs: the summary of `NotDoneBefore` still says it gives nodes "that have not passed". It now also gives an open mend whose node reads as Passed because it is approved but not yet merged. The behaviour is right and is tested ("approved, not yet merged"), and a comment at the filter says why. Only the summary lags. - unverified: A mend's line into a gate at its landing was not seen   No mock scene has an open mend while a gate's landing is shown or under way, and the task forbids a new scene. A Core test holds that the link goes to that gate and is Live, and the drawing takes the same path as a step's link, but nobody has seen the picture. To check: open a real plan on the plane whose gate is shown while a mend of its branch is open. Expect the mend in the row just above that gate, with a line in the under-way style, and the gate's tip naming the mend under "Waits on". | 269856 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,123 tests passed

## Tool calls

- implement attempt 1: `search_files` 22, `read_file` 36, `build` 1, `look` 6, `test` 2, 1 refused
- review attempt 1: `read_file` 26, `build` 1, `search_files` 9, `look` 9, `test` 1, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: An opened mend has a new link row in the list   In /list, opening an open mend (seen on plan-mend, DEM-TK-3) now shows a row "Link: Mend the branch of plan DEM-PL-1 comes before c The landing, not started". src/Salon.UI/World/Outline.razor lists every link that leaves a node. The task says the list stays as it is, and also asks the account to name whatever else now shows the link. The author named it and page.md describes it. The grouping, the closed rows, the column's Mends section and the Desk's list are as before, so I did not count it as a fault. If the list is to be wholly unchanged, leave a mend's link out of `links` in Outline.razor and take the clause out of page.md. - follow-up: Summary of NotDoneBefore no longer quite true   src/Salon.Core/WorldView.cs: the summary of `NotDoneBefore` still says it gives nodes "that have not passed". It now also gives an open mend whose node reads as Passed because it is approved but not yet merged. The behaviour is right and is tested ("approved, not yet merged"), and a comment at the filter says why. Only the summary lags. - unverified: A mend's line into a gate at its landing was not seen   No mock scene has an open mend while a gate's landing is shown or under way, and the task forbids a new scene. A Core test holds that the link goes to that gate and is Live, and the drawing takes the same path as a step's link, but nobody has seen the picture. To check: open a real plan on the plane whose gate is shown while a mend of its branch is open. Expect the mend in the row just above that gate, with a line in the under-way style, and the gate's tip naming the mend under "Waits on"."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneTree.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
