---
task: 20261216-2247-reviewed
address: SAL-TK-492
workflow: reviewed
steps: SAL-PL-41b
stopped: reviewed
started: 2026-12-16T11:47:21Z
ended: 2026-12-16T12:49:44Z
branch: sal/tk-492
base: 4504dc1bd532b552db3e7be5090e6cc40d683141
tokens: 562721
by-model: claude-opus-5-5=42641, claude-sonnet-5-5=477439
budget: 0
---

# Task 20261216-2247-reviewed

## Task

> Goal of the plan: make current work recognisable at the opening scale. This step is about labels on the plane. Observed at 1280 × 720: the only active plan had no visible title.
>
> Wanted:
> - Label space goes to waiting, selected and running or checking marks before finished work.
> - With twenty finished tasks around it, the sole active plan shows its short title at fit scale, legibly. (A plan is called by its short title where its document gives one, and by its heading otherwise.)
> - Labels do not collide with marks, other labels or controls (the view switch, the plane key, and so on).
> - A mark's full name stays available by keyboard focus and by hover.
> - Selection stays the way to enter a scene: do not add another way in or change what a press does.
>
> Where to look, under src/Salon.UI:
> - Plane/Plane.razor: `Label(node, layout)` and `ProxyLabel` choose and cut a mark's words. A plan or task gets a label only where its mark's radius is at least `PlaneLayout.TaskRadius`.
> - Plane/PlaneMark.razor draws the label under the mark, or along an arc inside a step's mark.
> - Plane/PlaneLayout.cs: `LabelRoom`, `NamedPitch`, the placing of finished tasks and the bounds that fit uses.
> - wwwroot/salon.css: `.mark .label` rules. `.plane.far` hides most labels below zoom 0.3 (`FAR` in wwwroot/plane.js). Label sizes are in plane units, so they shrink with the zoom; check what is actually readable at fit scale, not only what is in the markup.
> - wwwroot/plane.js also refits the view on a size change while the view is the one the page chose (changed by the previous step, design.md section 3). Keep that behaviour.
>
> Keep all geometry inside Plane/.
>
> Check: add or extend a Salon.Mock scene (src/Salon.Mock/Scenes.cs) with one active plan among twenty finished tasks, if none exists. Test crowded placement in tests/Salon.UI.Tests (see PlaneLayoutTests.cs, PlaneMarkTests.cs). Inspect a plan with external links at two zoom levels.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed marks with pointer and keyboard. Run the relevant first-tier tests. If a browser script changes, test it through the existing browser suite (tests/Salon.Engine.Tests/Scripts).
>
> Documents: update docs/salon/manual/page.md where behaviour changes, and record the design decision in section 3 of docs/salon/design.md. Words on the page are plain and short; the person wants no unnatural, overcomplicated phrasing.
>
> Your account gives, for each check, the scene, steps and result, and names any view you did not look at.
>
> The step's line, as the user approved it: **Label active marks first.** In Salon.UI/Plane/ reserve label space for waiting, selected and running or checking marks before finished work. Show the sole active plan’s short title at fit scale among twenty finished tasks. Avoid collisions with marks, labels and controls. Keep full names available by focus and hover. Test crowded placement and inspect a plan with external links at two zoom levels. Preserve selection as the way to enter a scene.
>
> This is step SAL-PL-41b of the plan in docs/salon/plans/SAL-PL-41-plane-and-list.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-41b` is built and ticked. At 1280 × 720, the only active plan among twenty finished tasks now reads "DEM-PL-1 Resumable exports" at about 12 px, up from about 8.5 px.  **What changed** - Names are never smaller than 12 px on screen. They go first to the selected mark, then waiting, then running or checking, then the Desk and other unfinished work, and last finished work. - A name goes under its mark, else above it, else is cut shorter, else is left out. It doesn't overlap marks, other names, the view switch or the plane key. - A mark's hover and keyboard tip now has a "Name" row. Before, it was titled with the address only. - A plan's address no longer counts against its title's length. - What a press does is unchanged, and `plane.js` is untouched. - I added the `plan-among-finished` mock scene, placement tests, and updates to `page.md` and section 3 of `design.md`.  **Checks**  \| Scene \| Steps \| Result \| \|---\|---\|---\| \| `plan-among-finished`, 1280 × 720, light and dark \| opened at fit \| title readable, no overlaps \| \| `plan-among-finished`, 1280 × 720, light \| hovered the plan \| tip shows the name \| \| `plan-among-finished`, 1280 × 720 \| Tab to the plane, arrows and Enter \| focus reached the plane and the Desk; **I didn't see the plan mark's tip by keyboard** \| \| `plan-among-finished`, 390 × 844, light and dark \| opened \| **names can't be judged**: the plane is only about 60 px wide, as it was before this change \| \| `external-links`, 1280 × 720, light \| the plan's inside, then zoomed out and in \| plan names are clear of each other and of the Desk; zoomed in, only the Desk was in view \| \| `thirty-live`, 1280 × 720, light \| opened \| no overlaps, but several waiting marks have no room for a name \|  I didn't look at `external-links` or `thirty-live` in dark or at 390 px. The last three rows and the hover check were seen before I stopped the tip repeating the address.  **Tests** - The build passes. - A wider UI run had 846 passes and one failure, a mistake in one of my new tests, which I fixed. - After the last edit to the tip, I reran only the 17 tip and label tests, which pass. The full test command wasn't run; the check step will run it. - No browser script changed, so I didn't run the browser suite. | 293173 | 27e8b65b |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.UI.Tests.PlaneByStateNotZoomTests.What_is_drawn_is_th…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-41b` is built and was already ticked. The failed check is fixed, and all 3324 UI tests now pass. At 1280 × 720, the only active plan among twenty finished tasks reads "DEM-PL-1 Resumable exports" at about 12 px.  **What the work does** - Names are never smaller than 12 px on screen. They go first to the selected mark, then waiting, running or checking, the Desk and other unfinished work, and last finished work. - A name goes under its mark, else above it, else is cut shorter, else is left out. It doesn't cover marks, other names, the view switch or the plane key. - A mark's hover and keyboard tip has a "Name" row with the full name. A plan's address no longer counts against its title's length. - What a press does is unchanged, and no browser script changed. - It also adds the `plan-among-finished` mock scene and placement tests, and updates `page.md` and section 3 of `design.md`.  **Changed in this attempt** - **The failed test:** it required the plane to draw exactly the same thing at every zoom, which can't hold once names are sized for the zoom. It now compares everything except the names, and is renamed to say so. `design.md` now says only names follow the zoom. - **Keyboard tip:** on the first keyboard visit to the plane, no mark showed a tip until you tabbed away and back. `Plane.razor` now always writes `aria-activedescendant`, empty while nothing has focus. I updated the one test that expected it to be missing.  **Checks**  \| Scene \| Steps \| Result \| \|---\|---\|---\| \| `plan-among-finished`, 1280 × 720, light and dark \| opened at fit \| plan name readable, no overlaps \| \| `plan-among-finished`, 1280 × 720, light and dark \| keyboard into the plane, arrows and Enter to the plan \| tip shows "Resumable exports" \| \| `plan-among-finished`, 1280 × 720, light \| keyboard to a finished task with no drawn name \| tip shows "Start page greeting" \| \| `plan-among-finished`, 1280 × 720, light \| hovered the plan (last attempt) \| tip shows the name \| \| `plan-among-finished`, 390 × 844, light; dark last attempt \| opened \| **names can't be judged**: the plane is about 60 px wide, as before this change \| \| `external-links`, 1280 × 720, light \| the plan's inside at fit, then zoomed in \| names clear of marks and each other; zoomed in, the outside step's name is partly off the left edge \| \| `external-links`, 1280 × 720, dark \| zoomed out, which leaves the scene, then zoomed in \| both plan names clear at the top; zoomed in, they are partly out of view \| \| `thirty-live`, 1280 × 720, light (last attempt) \| opened \| no overlaps, but several waiting marks have no room for a name \|  I didn't look at `external-links` or `thirty-live` at 390 px, or `thirty-live` in dark.  **Left alone** - Connector lines and their chevrons still cross some names, such as "Progress is shown". - The List view leaves the same attribute off while nothing has focus (`World/Outline.razor`), so it may have the same tip problem. I didn't try it; `SAL-PL-41c` changes that file.  The build passes. I ran only the UI test project in this attempt; the check step runs the full set. I didn't run the browser suite, since no script changed. | 184266 | 9f4984f8 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Checked plan-among-finished and external-links   Built. plan-among-finished at 1280×720, light, at fit: 'DEM-PL-1 Resumable exports' is drawn about 12 px under the plan mark, clear of the Desk, the finished tasks, the Plane switch and Key. When hovered, the plan's tip has a Name row with 'Resumable exports'. external-links, DEM-PL-2 selected, dark, 1280×720: at fit and after one wheel zoom-in, step names, the proxy 'DEM-PL-1d Upload progress' and the owner are clear of each other and of the controls. tooltip.js (lines 203–221) only follows an element that has aria-activedescendant, which confirms that writing it empty is needed for the keyboard tip. PlaneLabelRoomTests, PlaneByStateNotZoomTests, MarkTipTests, PlaneNavigationTests and PlaneLabelTests pass (29). The new rank test exercises the real order through PlaneLabels.Of, so it would fail with any other order. - follow-up: Control boxes are fixed pixel estimates   PlaneLabels.Controls takes the view switch as 100×48 px and the Key as 80×48 px. These are fixed numbers, not measured. An opened Key panel, or a wider switch label, would not be avoided. Connector lines and chevrons can also still cross names, as the author said. - unverified: Not looked at by me: 390 px, keyboard walk, thirty-live   I did not repeat the author's looks at 390×844, the keyboard walk, or thirty-live and sixty-finished. Labels() runs on every render and on every zoom change, and its collision search grows with the square of the number of marks. I did not measure it in the busiest scenes (fifty-live). | 85282 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.UI.Tests.PlaneByStateNotZoomTests.What_is_drawn_is_th…`. It was run twice: Salon.UI.Tests.PlaneByStateNotZoomTests.What_is_drawn_is_the_same_at_every_zoom_the_module_reports alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,011 tests passed

## Tool calls

- implement attempt 1: `list_files` 1, `read_file` 55, `search_files` 41, `build` 6, `look` 19, `test` 3, `plan_step` 1, 1 refused
- implement attempt 2: `read_file` 39, `search_files` 24, `list_files` 1, `test` 3, `build` 2, `look` 13, 1 refused
- review attempt 1: `read_file` 7, `build` 1, `look` 3, `search_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 1 part(s)."
- waited: 21 min in all to start or for the machine's resources
- refused: implement attempt 2: `plan_step` refused once: "Step b is ticked already."
- review finding: review attempt 1: passed with findings: "- note: Checked plan-among-finished and external-links   Built. plan-among-finished at 1280×720, light, at fit: 'DEM-PL-1 Resumable exports' is drawn about 12 px under the plan mark, clear of the Desk, the finished tasks, the Plane switch and Key. When hovered, the plan's tip has a Name row with 'Resumable exports'. external-links, DEM-PL-2 selected, dark, 1280×720: at fit and after one wheel zoom-in, step names, the proxy 'DEM-PL-1d Upload progress' and the owner are clear of each other and of the controls. tooltip.js (lines 203–221) only follows an element that has aria-activedescendant, which confirms that writing it empty is needed for the keyboard tip. PlaneLabelRoomTests, PlaneByStateNotZoomTests, MarkTipTests, PlaneNavigationTests and PlaneLabelTests pass (29). The new rank test exercises the real order through PlaneLabels.Of, so it would fail with any other order. - follow-up: Control boxes are fixed pixel estimates   PlaneLabels.Controls takes the view switch as 100×48 px and the Key as 80×48 px. These are fixed numbers, not measured. An opened Key panel, or a wider switch label, would not be avoided. Connector lines and chevrons can also still cross names, as the author said. - unverified: Not looked at by me: 390 px, keyboard walk, thirty-live   I did not repeat the author's looks at 390×844, the keyboard walk, or thirty-live and sixty-finished. Labels() runs on every render and on every zoom change, and its collision search grows with the square of the number of marks. I did not measure it in the busiest scenes (fifty-live)."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/NodeTips.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLabels.cs`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs`
- `tests/Salon.UI.Tests/PlaneMarkTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
- `tests/Salon.UI.Tests/StructuredTipTests.cs`
