---
task: 20261205-1509-reviewed
address: SAL-TK-231
workflow: reviewed
steps: SAL-PL-19h
stopped: reviewed
started: 2026-12-05T04:09:22Z
ended: 2026-12-05T04:27:14Z
branch: sal/tk-231
base: fea2fb316b4b95dbc299e484cbb749420e549df6
tokens: 301619
by-model: claude-opus-5-5=41154, claude-sonnet-5-5=219311
budget: 0
---

# Task 20261205-1509-reviewed

## Task

> Why: the person asked: "We should rearrange the plan view to be a vertical tree, and focus more on the layout so that: Arrows do not overlap whenever possible; when a group of tasks depends on another group of tasks (e.g. C depends on A and B, D depends on A and B) the arrows should join together before splitting back off to their target, to show the gated nature (like a tree bracket graph)". The tree is built; this step adds the router.
>
> Where the code is:
> - src/Salon.UI/Plane/PlaneTree.cs places a plan's steps in rows from the top down, orders each row, and keeps a lane clear through each row a link passes. A lane is shared today by the links from one step past the same row, and RowPitch leaves room under a step's name for links to run across. Change the placing where routing needs it, keeping what its layout tests check.
> - src/Salon.UI/Plane/PlaneLayout.cs: PlanScene calls PlaneTree; PlaceProxies stands the flow proxies above and beneath and other proxies about the square; Clear says whether a straight line runs through a mark. A task's scene already carries routes (RouteOf, PlaneLanes.cs); task scenes are not to change.
> - src/Salon.UI/Plane/Plane.razor draws each link as its own path (a straight line or a bend for a plan's steps) with an arrow head, a role of button and a click that selects it; Flow draws the lines from the holder's proxy into the first steps and out from the gates.
>
> What is wanted: a router in src/Salon.UI/Plane that draws links between steps at right angles. Targets that come after the same set of steps share one bar and one trunk, which then splits to each target. No line runs through a mark. Lines of different groups do not lie on one another; note that one step may feed several groups, and one gap between rows may hold several groups' bars. Each link can still be selected: where links of a group share a trunk or bar, it must still be possible to pick each one, and a selected link should be seen along its whole way, not hidden under the others. The links' states (their classes) are still shown. Flow lines and links to or from proxies should still read clearly beside the routed ones; links in other scenes and at the top stay as they are. Another later step of this plan adds more proxies and an owner's mark to this scene; those are not yours.
>
> Keep the code inside Plane/ (SkinSeamTests holds that).
>
> Done when: layout tests check the four links of c and d after a and b (one shared bar and trunk, splitting to c and to d) and the row-skipping link, in the mock scene plan-tree (src/Salon.Mock/Scenes.cs, where the gate f comes after d directly and after e), as well as that no line runs through a mark and lines of different groups do not lie on one another; the whole test suite passes. The result is shown by plan-tree; look at it with the plan opened as the scene if you can, and at the scene plans too.
>
> The step's line, as the user approved it: **Arrows join at a shared gate.** A router in `src/Salon.UI/Plane` draws links between steps at right angles: targets that come after the same set of steps share one bar and one trunk, which then splits to each target; no line runs through a mark; lines of different groups do not lie on one another; each link can still be selected. Layout tests check the four links of c and d after a and b, and the row-skipping link. Shown by `plan-tree`.
>
> This is step SAL-PL-19h of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the router in `src/Salon.UI/Plane/PlaneRouter.cs` and ticked step `SAL-PL-19h`. The build passes, and so do the 245 UI tests in the classes I selected; I didn't run the rest of the suite.  **What the plan view does now** - Links between steps are drawn at right angles. Targets that come after the same set of steps share a join bar, one trunk and a split bar. - Different groups get their own lanes past rows and their own positions for vertical lines and bars. The gap between two rows grows if its bars need more room. - Pressing a stretch shared by several links selects them one after another. The selected link is painted over the others, and otherwise the more active state is on top. - If a gate leads on to other steps and its outgoing proxy would sit straight beneath it, the proxy now goes beside it. This stops that line lying on the step links. - `PlaneTree` now gives each source one lane per group. Task scenes and the top view are drawn as before.  **Tests added** - **Layout:** in `plan-tree`, the four links from a and b to c and d share one trunk, and the d→f link passes e's row without touching a mark. - **No overlaps:** every mock plan scene and one denser made-up plan are checked for lines through marks and for different groups lying on each other. - **Page:** pressing a shared stretch cycles through its links, and the selected one is painted last.  I looked at the `plan-tree` plan and the running plan in `plans`, and the brackets read clearly in both.  **Limits and unverified** - I didn't look at a selected link, the dark theme or the ended plan in the browser. Picking and paint order are only covered by the page test. - In a full bracket like c and d after a and b, no stretch belongs to only one link. You pick a particular link by pressing a shared stretch until it comes up, or by its accessible name. - Avoiding overlaps and keeping crossings low is best-effort. A very dense plan could run out of room and put two groups' vertical lines closer than intended, and some crossings can't be avoided. - Lines leaving the bottom of a step pass behind its name label. | 219311 | 408a0dd6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The new router in src/Salon.UI/Plane/PlaneRouter.cs draws every link between a plan's steps at right angles. PlaneTree now groups links into bundles: targets that come after the same set of steps. Each bundle has one join bar, one trunk and one split bar. Lines going down are kept at least 18 apart between bundles, and the bars in each gap between rows are put at different levels. All the new code is inside Plane/. - Selection still works. Every link is still its own path with role button and its classes. Where links share a stretch, a clear overlay (path.shared) picks each in turn on repeated presses. The selected link is painted last, so it shows along its whole way. Plane.razor also paints more active links over waiting ones, and sets a dash offset (Phase) so the dashes of a group's links line up where they overlap. - The tests cover what the plan step asks for. PlaneRouterTests checks the four links of c and d after a and b in plan-tree: they share one trunk, with exact join and split points to c and to d. It checks that the link from d to f skipping a row goes down a lane clear of e. It also checks, for every mock scene and a larger made-up plan, that no line runs through a mark and that lines of different bundles do not lie on one another. A page test checks that repeated presses on a shared stretch pick links in turn. The build passes, and PlaneRouter, PlaneScenePage, PlaneTree and PlaneLayout tests all passed (288). - I looked at plan-tree and plans. In plan-tree, a and b join on one bar and trunk and split to c and d, and the lane from d to f clears e. In plans, the arrow out from the first gate to its proxy now runs to the right, since PlaceProxies no longer puts that proxy straight under a gate that leads on. That reads clearly beside the routed links. Links in task scenes are unchanged: they still use RouteOf. - I could not check selection in the browser: `look` could not target a single path.shared, as the selector matched 10, nor a single link. Selection rests on the page test instead. - Ticking step h in the plan is right: everything in the step's line is built. | 82308 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,380 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `look` 2, `plan_step` 1
- review attempt 1: `build` 1, `look` 4, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- The new router in src/Salon.UI/Plane/PlaneRouter.cs draws every link between a plan's steps at right angles. PlaneTree now groups links into bundles: targets that come after the same set of steps. Each bundle has one join bar, one trunk and one split bar. Lines going down are kept at least 18 apart between bundles, and the bars in each gap between rows are put at different levels. All the new code is inside Plane/. - Selection still works. Every link is still its own path with role button and its classes. Where links share a stretch, a clear overlay (path.shared) picks each in turn on repeated presses. The selected link is painted last, so it shows along its whole way. Plane.razor also paints more active links over waiting ones, and sets a dash offset (Phase) so the dashes of a group's links line up where they overlap. - The tests cover what the plan step asks for. PlaneRouterTests checks the four links of c and d after a and b in plan-tree: they share one trunk, with exact join and split points to c and to d. It checks that the link from d to f skipping a row goes down a lane clear of e. It also checks, for every mock scene and a larger made-up plan, that no line runs through a mark and that lines of different bundles do not lie on one another. A page test checks that repeated presses on a shared stretch pick links in turn. The build passes, and PlaneRouter, PlaneScenePage, PlaneTree and PlaneLayout tests all passed (288). - I looked at plan-tree and plans. In plan-tree, a and b join on one bar and trunk and split to c and d, and the lane from d to f clears e. In plans, the arrow out from the first gate to its proxy now runs to the right, since PlaceProxies no longer puts that proxy straight under a gate that leads on. That reads clearly beside the routed links. Links in task scenes are unchanged: they still use RouteOf. - I could not check selection in the browser: `look` could not target a single path.shared, as the selector matched 10, nor a single link. Selection rests on the page test instead. - Ticking step h in the plan is right: everything in the step's line is built."

## Files reported changed

- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneRouter.cs`
- `src/Salon.UI/Plane/PlaneTree.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneRouterTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
