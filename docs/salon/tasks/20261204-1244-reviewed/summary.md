---
task: 20261204-1244-reviewed
address: SAL-TK-173
workflow: reviewed
steps: SAL-PL-16f
stopped: reviewed
started: 2026-12-04T01:44:22Z
ended: 2026-12-04T02:29:08Z
branch: sal/tk-173
base: 1c877c0e108de37853059d918f8340c9d465d6af
tokens: 193712
budget: 0
---

# Task 20261204-1244-reviewed

## Task

> Add tests that drive salon's own mock page in a real browser, to hold the components' markup and the page's scripts together. This is step SAL-PL-16f of docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md; read the whole document, above all "The author's choices". The step's line is added to this brief: it lists what the tests hold and sets the scope. Only src/** and tests/** may be written. No new package, no new project, no change to salon.json.
>
> What is there, all merged:
> - src/Salon.Engine/HeadlessBrowser.cs: the browser and `BrowserTab` (LoadAsync, EvaluateAsync, WaitUntilAsync, FindAsync, ClickAsync, PressAsync, WheelAsync, DragAsync, Errors and others). A target is `PageTarget.Named(name, role)` or `PageTarget.Selected(css)`.
> - tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs: one browser shared by the collection `ScriptCollection.Name`, tests run one after another, a new tab each. Its `RunAsync` serves only pages a test supplies; if you open a tab on the mock page's address through it, keep what it does for the others: a test fails on a page error, and fails with the reason where there is no browser.
> - tests/Salon.Engine.Tests/PageLookerTests.cs, `The_made_up_page_of_salon_is_served_from_its_build_...`: how the built salon.dll is found and `serve --mock <scene> --port <port>` is run, with SALON_HOME naming a folder of the call's own. Give the server you start its own SALON_HOME likewise, wait for it to answer, and end it with everything it started, also when a test fails.
> - The page: src/Salon.UI/Plane/ (Plane.razor, PlaneMark.razor; marks have role="button", a spoken name in aria-label and aria-pressed) and src/Salon.UI/Layout/CommandBar.razor with wwwroot/bar.js and plane.js.
>
> Every class that does this has [Trait("Tier", "process")]. The page is served by a live server, so it is not ready when it has loaded: wait for conditions (the plane marked ready, marks drawn, the server's answer to a click shown), never for a fixed time, save where the claim is that nothing happens. Find marks by their spoken names, taken from the scene you serve. "The drag selects nothing" and "comes to rest with the task's parts in view" should be asserted by what the page shows.
>
> Defects: where the page does not do what the step's line or docs/salon/design.md says, mend it with its test and say so in your last message. Where it is unclear which behaviour is meant, leave it, claim neither, and say so.
>
> The task's `test` check runs only the first tier, so build, then run your new classes by name with `test`, more than once to see they aren't flaky, and ScriptFixtureTests, PageLookerTests and TestTierTests. Say in your last message what you ran and how it went.
>
> The step's line, as the user approved it: **Salon's own page is driven.** Tests in `Salon.Engine.Tests`, `Tier=process`, serve `serve --mock` from the built `salon.dll` as `PageLookerTests` does, and with the driver of SAL-PL-16a hold: the bar's panel opens on its stand-in, closes on Escape and opens on `/`; a click on a mark, found by its spoken name, selects it; a wheel turn and a drag change the plane's view, and the drag selects nothing; going into a task passes to its scene and comes to rest with the task's parts in view; and the page throws no error through any of them.
>
> This is step SAL-PL-16f of the plan in docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added five tests that drive salon's mock page in a real browser, and all of them pass. I ticked step f. I found no defects in the behaviour the step lists, and no product code changed.  ## What changed (all under `tests/Salon.Engine.Tests/Scripts/`)  - **`MockPageServer.cs`** (new) runs the built `salon.dll` as `serve --mock loops` on a free port, with its own temporary `SALON_HOME`. It waits for `/plane` to answer, then ends the whole process tree and deletes the folder, including when startup fails. - **`MockPageTests.cs`** (new, `Tier=process`, in the script collection) takes its spoken names from the same `loops` scene it serves. That scene was chosen because nothing on its plane moves. The five tests hold:   - **Bar:** the panel opens on the stand-in, closes on Escape and reopens on `/`. The command list then appears, so the typed stroke reached the component.   - **Click:** clicking the Desk's mark selects it, no other mark is selected, and the address names it.   - **Wheel:** a turn zooms the view in.   - **Drag:** a drag that starts on the Desk's mark moves the view by the pointer's distance. After one second, nothing is selected and the address is unchanged.   - **Going into the task:** the page shows the task's scene and the view passes through intermediate positions. It comes to rest and stays still, with every part's mark whole inside the plane and nothing over its middle. - **`ScriptFixture.cs`:** I added `VisitAsync(url, …)` for pages served elsewhere, and `RunAsync` now goes through it. A page error or a missing browser still fails the test.  ## Worth knowing  The bar shows nothing on the page to say `bar.js` has started. Rather than add a marker to the product, the tests send a synthetic Enter to the empty message box and wait until it is taken. Only the started script does that, and nothing is sent. If `bar.js` changes how it handles Enter, this readiness check has to change with it.  ## What I ran  - `build` passed. - `MockPageTests` passed 5 of 5 in four runs. The one earlier run failed two tests because they looked for a repository mark; this scene shows a Desk at the centre, so I changed the tests. - `MockPageTests`, `ScriptFixtureTests`, `PageLookerTests` and `TestTierTests` together: 32 passed. - `MockPageTests`, `BarScriptTests`, `ScriptFixtureTests` and `PlaneViewTests` together: 85 passed.  I did not run the full first tier or the full process tier, and everything ran only on this Windows machine. No package or project reference was added; the tests reach `Salon.Mock` and `Salon.UI` through the existing reference to `Salon.Cli`. | 163355 | abd36bf9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor style point, not a defect: `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs:186` reads `OnlyTask =>server`, with no space after `=>`. The build does not flag it. | 30357 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,613 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `look` 1, `plan_step` 1
- review attempt 1: `build` 2, `test` 3

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/MockPageServer.cs`
- `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs`
- `tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs`
