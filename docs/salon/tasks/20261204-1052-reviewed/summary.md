---
task: 20261204-1052-reviewed
address: SAL-TK-164
workflow: reviewed
steps: SAL-PL-16b
stopped: reviewed
started: 2026-12-03T23:52:35Z
ended: 2026-12-04T00:23:24Z
branch: sal/tk-164
base: 41ef5d9d0325494c1d9edc4d2bfb4a7454f9f021
tokens: 221150
budget: 0
---

# Task 20261204-1052-reviewed

## Task

> Test the view of the plane by running `src/Salon.UI/wwwroot/plane.js` in a real browser, and remove the text tests these replace. This is step SAL-PL-16b of docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md; read the whole document, above all "The author's choices". The step's line is added to this brief: it lists every behaviour to hold and every text test to remove, and sets the scope. Only src/** and tests/** may be written. No new package, no new project.
>
> The fixture, built by step a and merged: tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs (collection `ScriptCollection.Name`; `RunAsync(page, test, width, height, dark, reducedMotion)` serves a page of the test's own with wwwroot at the root and fails the test on a page error). Every class that uses it has [Trait("Tier", "process")] and [Collection(ScriptCollection.Name)]. PlaneStartTests.cs there shows a fixture page that imports /plane.js, with a page object that records what `ViewSettled` is told. The tab (`BrowserTab` in src/Salon.Engine/HeadlessBrowser.cs) has EvaluateAsync, WaitUntilAsync, ClickAsync, HoverAsync, PressAsync, WheelAsync, DragAsync, FindAsync and others; read it before writing helpers.
>
> How to test (the plan's choices): a small page of the test's own, with markup like the plane component's (a `.plane` element holding a `.plane-view` group, and a `.plane-key` where wanted), which reaches states exactly. A test waits for a condition, not for a time, save where the claim is that nothing happens (the report is held back 150 ms after a change, so a claim of silence has to outlast that). Exact figures are asserted with reduced motion emulated. Use the browser's own input events where they can say what is meant. Where they cannot (a wheel that counts in lines, `deltaMode` 1, may be one such), an event made in the page is acceptable. Motion, `moveTo`, the passage between scenes and `stop` belong to step c: don't test them here.
>
> Text tests to remove, in tests/Salon.UI.Tests: the three tests of `PlaneModuleTests` that read plane.js (PlaneBehaviourTests.cs, around lines 198-240; the class's other tests stay); `PlaneScriptPressTests` (NamedTaskAndDeskFixTests.cs); `PlaneZoomOutScriptTests` (PlaneThirdPassTests.cs); in `PlaneScriptSecondPassTests` (PlaneSecondPassTests.cs) only `The_grid_is_drawn_from_the_view_...`; in `PlaneScriptFixTests` (BarAndArchiveFixTests.cs) `The_report_passes_whether_the_wheel_was_turned_and_forgets_it` and `The_wheel_and_a_press_that_land_on_the_key_return_before_they_do_anything`; and in PlanePageTests.cs, in `The_dashes_of_focus_on_a_mark_are_drawn_only_while_...`, the assertions on the script only. Its stylesheet assertions stay (rename it if its name then claims more than it holds). The rest of those classes stays for step c. Before removing a test, check that every claim it makes that falls in this step's list is held by a running test; where one of its claims is in neither this step's list nor step c's, say so in your last message. Remove helpers that are left unused.
>
> Defects: where the script does not do what the step's line or docs/salon/design.md says, mend it with its test and say so in your last message. Where it is unclear which behaviour is meant, leave the script, claim neither, and say so.
>
> Another task may be adding bar.js tests in the same Scripts folder, so keep your files and helpers to the plane's, and change the shared fixture only if you must.
>
> The task's `test` check runs only the first tier, so run your new classes by name with `test`, more than once to see they aren't flaky, and the UI test classes you edited and TestTierTests. Say in your last message what you ran and how it went.
>
> The step's line, as the user approved it: **The plane's view is tested by running it.** Using the fixture of SAL-PL-16a, tests of `plane.js` hold: the first view taken from `show`, else what the tab kept, else `first` or the bounds; the view kept in `sessionStorage` under the key and nothing in `localStorage`; what `ViewSettled` is told, and whether by the wheel; a wheel turn zooming about the pointer, by pixels and by lines; the zoom held between a third of the window for the whole picture and `maxZoom`; half a view past each edge and no more; `resize` moving those limits without moving the view; the grid's cells and the `far` class; a drag panning, a move under 4 points being a click, and the click that ends a drag reaching nothing; the wheel and a press on `.plane-key` doing nothing; the keys that must not scroll the page; the `pointed` class put by wheel and press and taken by keys; and a press reporting a wheel turn not yet reported. It removes the text tests these replace: the three of `PlaneModuleTests`, `PlaneScriptPressTests`, `PlaneZoomOutScriptTests`, the grid test of `PlaneScriptSecondPassTests`, the tests of the report and of the key in `PlaneScriptFixTests`, and the script assertions of the dashes-of-focus test in `PlanePageTests`, whose stylesheet assertions stay.
>
> This is step SAL-PL-16b of the plan in docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added tests that run `plane.js` in a real browser and cover every behaviour in step b's line. I removed the text tests they replace and ticked step b. I found no defect, so `plane.js` is unchanged.  ## What changed **New files in `tests/Salon.Engine.Tests/Scripts/`:** - `PlaneFixturePage.cs`: the test page and the plane's helpers. - `PlaneViewTests.cs`: the first view, what the tab keeps, the zoom and edge limits, `resize`, the grid and the `far` class. - `PlanePointerTests.cs`: the wheel, drag and click, `.plane-key`, the keys, the `pointed` class, and a press reporting a wheel turn.  The shared fixture is unchanged, and there is no new package or project reference.  **Removed from `tests/Salon.UI.Tests`:** - The three text tests of `PlaneModuleTests`, and the `Source` helper they left unused. - `PlaneScriptPressTests` and `PlaneZoomOutScriptTests`. - The grid test of `PlaneScriptSecondPassTests`. - The report test and the key test of `PlaneScriptFixTests`. - The script assertions in the dashes-of-focus test. I renamed it to `The_dashes_of_focus_on_a_mark_are_drawn_only_on_a_plane_with_visible_focus_that_is_not_marked_pointed`, since only the stylesheet claims remain.  ## Where the tests don't use plain browser input - **Wheel counting in lines:** the tab can only turn the wheel in pixels, so this event is made in the page. - **Press after a wheel turn:** the page stretches the 150 ms report delay to 3 s, so the press is sure to arrive first. The test then waits 3.5 s to show the turn isn't reported twice.  ## For step c One removed assertion, `clamp(aim * Math.exp(`, claimed that a second wheel turn during a zoom builds on where the first was heading. Step c's line only says a later turn "replaces" one under way, which doesn't clearly cover this. `PlaneScriptSecondPassTests` still holds the matching `const aim = …` text, so step c should test the compounding by running it before removing that.  The other claims I removed are either tested now or listed in step c, including listener removal on `stop` and the reported passage number.  ## Left unclaimed From reading the code, not from a test: if a drag ends with `pointercancel`, the script still treats it as dragged. A click made next without a new press on the plane, such as from the keyboard, would then be swallowed. Neither the step's line nor the design says what should happen, so I left it alone.  ## What I ran - **New plane classes and `PlaneStartTests`:** the first run had 54 passes and 3 failures. The failures were my mistake: the grid test's picture was too small, so the view was held at its limits. After fixing that, two further runs each passed all 57. - **Edited UI classes, their neighbours and `TestTierTests`:** 163 UI tests and 4 Core tests passed. - **Not run:** the whole first tier and the whole process tier. I didn't call `build` separately; the test runs built the code they ran. | 182762 | 45ff4422 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: `Kept` in tests/Salon.Engine.Tests/Scripts/PlanePointerTests.cs builds the same sessionStorage line that `PlaneFixturePage.At` builds inline. Exposing it once from PlaneFixturePage would leave one copy. | 38388 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,588 tests passed

## Tool calls

- implement attempt 1: `test` 5, `plan_step` 1
- review attempt 1: `test` 3

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/PlaneFixturePage.cs`
- `tests/Salon.Engine.Tests/Scripts/PlanePointerTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs`
- `tests/Salon.UI.Tests/BarAndArchiveFixTests.cs`
- `tests/Salon.UI.Tests/NamedTaskAndDeskFixTests.cs`
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs`
- `tests/Salon.UI.Tests/PlanePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSecondPassTests.cs`
- `tests/Salon.UI.Tests/PlaneThirdPassTests.cs`
