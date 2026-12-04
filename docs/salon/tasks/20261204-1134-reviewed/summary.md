---
task: 20261204-1134-reviewed
address: SAL-TK-168
workflow: reviewed
steps: SAL-PL-16c
stopped: reviewed
started: 2026-12-04T00:34:43Z
ended: 2026-12-04T01:21:29Z
branch: sal/tk-168
base: 6539352bf84b68ee37372bb9c6c5c4513ae2a57d
tokens: 240877
budget: 0
---

# Task 20261204-1134-reviewed

## Task

> Test the motion and the stopping of `src/Salon.UI/wwwroot/plane.js` by running it in a real browser, and remove the last tests that read plane.js as text. This is step SAL-PL-16c of docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md; read the whole document, above all "The author's choices". The step's line is added to this brief: it lists every behaviour to hold and sets the scope. Only src/** and tests/** may be written. No new package, no new project.
>
> What is there, in tests/Salon.Engine.Tests/Scripts/:
> - ScriptFixture.cs: collection `ScriptCollection.Name`; `RunAsync(page, test, width, height, dark, reducedMotion)`; a test fails on a page error. Every class that uses it has [Trait("Tier", "process")] and [Collection(ScriptCollection.Name)].
> - PlaneFixturePage.cs (from step b): a page with a plane started on it; `With(options, before)` and `At(x, y, zoom, options)`; `StartedAsync`, `NextToldAsync`, `AssertNothingMoreToldAsync`, `PauseAsync`, `TransformAsync`, `AssertView`. Its `before` slot runs ahead of `plane.start`, which is where a page could record what `start` adds. Use and extend it rather than make another.
> - PlanePointerTests.cs and PlaneViewTests.cs hold what step b already claims of the view; read them, so as not to claim it again.
> - The tab is `BrowserTab` in src/Salon.Engine/HeadlessBrowser.cs.
>
> How to test: a test waits for a condition, not for a time, save where the claim is that nothing happens. Exact figures are asserted with reduced motion emulated (`reducedMotion: true`); motion is asserted by what the view passes through, which the page can record as the group's transform changes. Don't claim figures that depend on how fast frames come. A passage is made by writing `data-passage` on `.plane-view`: `number|bounds|to|was|now`, each box as `x,y,width,height`. "Every listener and observer that `start` added gone" should be held by what the browser is asked to add and remove, or disconnect, and by behaviour after `stop`, not by names read from the source.
>
> Text tests to remove, in tests/Salon.UI.Tests: what is left of `PlaneScriptSecondPassTests` (PlaneSecondPassTests.cs); what is left of `PlaneScriptFixTests` (BarAndArchiveFixTests.cs); and `PlaneScriptTests` (PlaneFollowTests.cs). The other classes in those files stay. Before removing a test, check that each claim it makes is held by a running test, here or from step b. A claim about a word that no browser shows (such as that the script has no `transition`, `gliding` or `export function show`) is restated as behaviour, or dropped and listed in your last message. Remove helpers left unused. When you are done, no test claims anything of the text of plane.js, save `PublishedBuildTests`, which asks that the published file is served; search the tests to confirm it. `SkinContractTests` scans files for words and only names plane.js to leave it out.
>
> Defects: where the script does not do what the step's line or docs/salon/design.md says, mend it with its test and say so in your last message. Where it is unclear which behaviour is meant, leave the script, claim neither, and say so.
>
> Another task of this plan may be changing HeadlessBrowser.cs and adding tests beside yours for `look`, so change the shared fixture and the browser only if you must.
>
> The task's `test` check runs only the first tier, so run your new and changed `process` classes by name with `test`, more than once to see they aren't flaky, and the UI test classes in the files you edited and TestTierTests. Say in your last message what you ran and how it went.
>
> The step's line, as the user approved it: **The plane's motion and stopping.** Both are tested by running it. Tests of `plane.js` hold: `moveTo` passing through views between and ending on the box; a later move or wheel turn replacing one under way; a wheel turn closing on its zoom over several frames, and ending where the zoom can go no further; with reduced motion, each arriving at once; a press stopping a glide, holding the view to its limits and reporting at once; a new `data-passage` number putting the new box where the old one was and gliding free to its end, the same number ignored, and a cut where there are no boxes or motion is reduced; the passage's number reported; a glide clearing a wheel turn waiting to be reported; an element with no size working out no view, and a fit asked then made once it has one; and after `stop`, no report, no movement, and every listener and observer that `start` added gone. It removes the rest of the text tests of `plane.js`: what is left of `PlaneScriptSecondPassTests` and `PlaneScriptFixTests`, and `PlaneScriptTests`. A claim of theirs about a word that no browser shows is restated as behaviour, or dropped and listed in the last message. No test then claims anything of the text of `plane.js`, save `PublishedBuildTests`, which asks that the published file is served.
>
> This is step SAL-PL-16c of the plan in docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `SAL-PL-16c` is built and ticked in the plan. `plane.js`'s motion and stopping are now tested by running it in the browser, and the last tests that read it as text are gone. I found no defect against the step's line or `docs/salon/design.md`, so `plane.js` is unchanged.  ## What changed (all under `tests/`) - **New tests in `tests/Salon.Engine.Tests/Scripts/`:**   - `PlaneMotionTests.cs`: glides, wheel turns, replacing a motion under way, reduced motion, a press stopping a glide, and dropped wheel reports.   - `PlanePassageTests.cs`: passages between scenes.   - `PlaneSizeTests.cs`: an element with no size.   - `PlaneStopTests.cs`: after `stop`. It records what the browser is asked to add, remove, observe and disconnect, and also checks behaviour afterwards. - **`PlaneFixturePage.cs`:**   - Added `HeldFrames`, which holds the animation frames and their clock so a test steps them itself. Mid-glide figures, including the 450 ms length and the easing, therefore don't depend on frame speed.   - Added `Recorded`, which gathers each view the picture passes through.   - Moved `Kept` and `AssertZoomedAboutTheSpot` here from `PlanePointerTests.cs`. - **Removed:** `PlaneScriptSecondPassTests`, `PlaneScriptFixTests`, `PlaneScriptTests`, and the then-unused `Sources.Block` and one `using`.  The shared `ScriptFixture` and `HeadlessBrowser.cs` are untouched, and no package or reference was added.  ## Claims about words no browser shows - **No `transition` or `gliding`:** restated as behaviour. Part way through a glide, the group has no CSS transition and the plane's classes are unchanged. - **No `export function show`:** the existing `PlaneStartTests` already holds the exact list of exports. - **No `state.told`:** dropped, as it is an internal name. - **Other names and expressions in the script** (such as `window.matchMedia`, `state.wanted` and `halt()`): dropped as text, with their effects tested by running it.  ## Left unclaimed (script unchanged) - **A kept view is lost when the plane starts on an element with no size.** With nothing to `show`, the view kept in the tab can't be applied. Once the element has a size, the view goes to 0, 0 at zoom 1 and overwrites what was kept. The step's line only speaks of a fit being made later, so I couldn't say this is a defect against it. It may be worth a follow-up. I found this by reading the code, not by running it. - **A resize during a glide** looks, from reading, as if it could report a view part way through if the glide outlasts the 150 ms wait. No test claims either behaviour.  ## Verification - `build` passes. - All the plane script classes (the four new ones, `PlanePointerTests`, `PlaneViewTests` and `PlaneStartTests`) passed three runs in a row, 96 of 96 each time. - All of `Salon.UI.Tests` (3309) and `TestTierTests` (4) passed. - A search of `tests/` finds no remaining claim about the text of `plane.js` apart from `PublishedBuildTests`. `SkinContractTests` only names the file to leave it out. - `A_move_passes_through_views_between_and_ends_on_the_box` uses real frames, so it needs at least one frame to arrive within the 450 ms glide. A badly stalled machine could fail it. | 191568 | 1ad74de1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: in tests/Salon.Engine.Tests/Scripts/PlaneFixturePage.cs:1, `using System.Globalization;` is now unused. `At` moved from `string.Create(CultureInfo.InvariantCulture, …)` to `FormattableString.Invariant` in `Kept`. The build still passes. Remove the line when the file is next touched. - Every behaviour in the step's line is held by a test that runs plane.js in a browser. PlaneMotionTests: a move passes through views between and ends on the box; a later move or turn of the wheel replaces one under way, both ways round; a turn closes about 0.7 of the gap each frame, about the pointer; it ends at the most zoom, past the most, when the bounds shrink and when nothing is left to measure; with reduced motion a move or a turn arrives at once; a press stops a glide and reports at once; a glide drops the report a turn was waiting to make. PlanePassageTests: the new box goes where the old one was; the glide may start beyond the limits and is held to them where it ends; a press holds a passage to the limits; the same number or no box to end on is ignored; no boxes or reduced motion gives a cut; the number is reported. PlaneSizeTests: an element with no size works out no view, and a fit asked then is made once it has one. PlaneStopTests: after `stop`, every listener added is removed and every observer disconnected (held by wrapping `addEventListener`, `removeEventListener`, `observe` and `disconnect`), nothing moves or reports, a waiting report is dropped, and a motion under way ends. - Figures are exact only where they cannot depend on frame speed: either motion is reduced, or the test controls the frames and the clock (`HeldFrames` replaces `requestAnimationFrame` and `performance.now`). Tests that run on real frames claim only the order of the zooms, their count and the end view. - The text tests are removed as asked: what was left of `PlaneScriptSecondPassTests` and `PlaneScriptFixTests`, all of `PlaneScriptTests`, and the helpers left unused (`Sources.Block`, and `Regex` in PlaneFollowTests.cs). A search of tests/ for plane.js finds no other test that reads the text: `PublishedBuildTests` asks that the published file is served, `SkinContractTests` names it only to leave it out, `PlaneTests.ModulePath` is a module path, and the rest are the fixture pages that import it. - The claim that the script has no `transition` is restated as a computed transition-duration of 0s during a glide. `gliding`, `export function show` and `state.told` are dropped, which is acceptable. I could not see whether the author's last message lists them. - plane.js is unchanged. I found no part of the script that breaks the step's line. - The plan's tick of SAL-PL-16c is right: the step is built whole. - What I ran: PlaneMotionTests, PlanePassageTests, PlaneSizeTests, PlaneStopTests, PlanePointerTests and PlaneViewTests, 95 passed. Then PlaneMotionTests, PlanePassageTests, PlaneSizeTests and PlaneStopTests again, with TestTierTests and the UI classes in the edited files, 89 passed. No test failed, so no sign of flakiness across the two runs. | 49309 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,577 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 6, `plan_step` 1
- review attempt 1: `test` 2

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/PlaneFixturePage.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneMotionTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlanePassageTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlanePointerTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneSizeTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneStopTests.cs`
- `tests/Salon.UI.Tests/BarAndArchiveFixTests.cs`
- `tests/Salon.UI.Tests/PlaneFollowTests.cs`
- `tests/Salon.UI.Tests/PlaneSecondPassTests.cs`
