---
task: 20261205-1429-reviewed
address: SAL-TK-226
workflow: reviewed
steps: SAL-PL-19g
stopped: reviewed
started: 2026-12-05T03:29:07Z
ended: 2026-12-05T03:51:00Z
branch: sal/tk-226
base: 196105cfc440c12ea27281ce6dc504b0461c78bc
tokens: 310891
by-model: claude-opus-5-5=44683, claude-sonnet-5-5=221525
budget: 0
---

# Task 20261205-1429-reviewed

## Task

> Why: the person asked: "We should rearrange the plan view to be a vertical tree, and focus more on the layout so that: Arrows do not overlap whenever possible; when a group of tasks depends on another group of tasks (e.g. C depends on A and B, D depends on A and B) the arrows should join together before splitting back off to their target, to show the gated nature (like a tree bracket graph)". This step makes the tree and places the marks. The next step of the plan adds the router that draws the links at right angles with shared bars: do not build that here, but place steps so that it has room to work.
>
> Where the code is:
> - src/Salon.UI/Plane/PlaneLayout.cs: PlanScene places steps today in columns, left to right, by depth over LinkKind.ComesBefore, wrapping into bands when too wide, with other things a plan holds in a row beneath. It is to place steps in rows from the top down by depth, order each row to lessen crossings, set a step under the middle of what the step comes after, and keep the gate last. A later step must always be lower, so reconsider the band wrapping in that light.
> - PlaceProxies in the same file stands the flow proxy for what holds a plan at the left (FlowIn) and for its gates at the right, or beneath a gate that has a step to its right (_flowOut). These move to the top and bottom. Task scenes share this method and stay as they are. The other proxies must still stay clear of one another, of the steps and of the scene's name over the square.
> - src/Salon.UI/Plane/Plane.razor: Flow draws the lines between the holder's proxy and the steps, and the links between steps are drawn there as bends; check they still read well with the new placing.
>
> Keep layout code inside Plane/ (SkinSeamTests holds that).
>
> Done when: layout tests check that a later step is lower, that no two marks overlap, and that links which can be drawn without crossing do not cross; the whole test suite passes. Existing tests under tests/Salon.UI.Tests that assume columns (look among PlaneLayoutTests, PlaneSceneTests, PlaneScenePageTests, PlaneTests, PlaneFollowTests, PlaneThirdPassTests) are brought in line without weakening what else they check. The result is shown by the mock scenes plan-tree and plans (src/Salon.Mock/Scenes.cs; plan-tree has c and d each after a and b, and a gate after both d and e, which skips a row); look at both if you can, with a plan opened as the scene.
>
> The step's line, as the user approved it: **Plan steps stand in a tree.** `PlanScene` in `src/Salon.UI/Plane` places steps in rows from the top down by depth, orders each row to lessen crossings, sets a step under the middle of what the step comes after, keeps the gate last, and moves the flow proxies to the top and bottom. Layout tests check that a later step is lower, that no two marks overlap, and that links which can be drawn without crossing do not cross. Shown by the scenes `plan-tree` and `plans`.
>
> This is step SAL-PL-19g of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Plan steps now stand in a tree from the top down, and I've ticked step `g`. The last build passed and all 3515 tests in `Salon.UI.Tests` passed. I didn't run the rest of the solution's tests, so salon's check will be the first full run.  **What changed** - **Layout:** the new `src/Salon.UI/Plane/PlaneTree.cs` places steps in rows by depth and orders each row to lessen crossings, with gates last. It sets each step, or a group sharing the same parents, under the middle of what it comes after, as far as the row allows. Links that skip a row get a clear lane through it. - **No more band wrapping:** a later step must always be lower, so I removed it. - **Desk marks (flow proxies):** they now stand above and below the plan. A gate with a step beneath it has its mark beside it instead. The plan's name moved above the top mark. Task scenes keep their old placing. - **Links:** a link between steps is drawn straight when it runs through no other mark; otherwise it keeps the old bend. - **Tests:** I replaced the tests that assumed columns, and added ones for links that can avoid crossing and for steps standing under their parents. Tests also cover later steps being lower and marks not overlapping.  I looked at the mock scenes `plan-tree` and `plans` with a plan opened as the scene, and both read as trees. In `plan-tree`, the links from `a` and `b` to `c` and `d` still cross once, which straight lines can't avoid.  **Limits** - A link that keeps the old bend may still touch a mark. Routing links at right angles with shared bars is the plan's next step. - With several gates in one row, the lines to the Desk marks beside them could pass close to other marks. Neither mock scene has that case. - Without wrapping, a long chain of steps makes a tall plan with much empty space at the sides, and a row with many steps makes a wide one. | 221525 | bc68a985 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking, readability: in a plan's scene, the lines from the Desk proxy above the square to the first steps start at the mark's edge and run down through its 'Desk' label. You can see it in plan-tree DEM-PL-1 and plans DEM-PL-2. When the proxy stood at the left, the lines left sideways and missed the label. The brief asked that Flow be checked to still read well, so moving the label or starting the lines below it is worth a small follow-up, perhaps in step h. - Not blocking: band wrapping is gone, not reworked. A 40-step chain now stands as one 40-row column inside a square bound, which is very large. This keeps the rule that a later step stands lower, and the test `A_plan_of_many_steps_in_a_chain_stands_in_one_line_from_the_top_down` states it plainly, but a long chain can no longer fit in a small space. - Not blocking: Plane.razor now draws a ComesBefore link as a straight line when `layout.Clear` finds nothing in its way, and as a curve otherwise. That is within the brief's 'check they still read well' and does not build step h's router, which draws links at right angles with shared bars. | 89366 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,344 tests passed

## Tool calls

- implement attempt 1: `build` 2, `look` 4, `test` 2, `plan_step` 1
- review attempt 1: `build` 1, `look` 2

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Not blocking, readability: in a plan's scene, the lines from the Desk proxy above the square to the first steps start at the mark's edge and run down through its 'Desk' label. You can see it in plan-tree DEM-PL-1 and plans DEM-PL-2. When the proxy stood at the left, the lines left sideways and missed the label. The brief asked that Flow be checked to still read well, so moving the label or starting the lines below it is worth a small follow-up, perhaps in step h. - Not blocking: band wrapping is gone, not reworked. A 40-step chain now stands as one 40-row column inside a square bound, which is very large. This keeps the rule that a later step stands lower, and the test `A_plan_of_many_steps_in_a_chain_stands_in_one_line_from_the_top_down` states it plainly, but a long chain can no longer fit in a small space. - Not blocking: Plane.razor now draws a ComesBefore link as a straight line when `layout.Clear` finds nothing in its way, and as a curve otherwise. That is within the brief's 'check they still read well' and does not build step h's router, which draws links at right angles with shared bars."

## Files reported changed

- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneTree.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
