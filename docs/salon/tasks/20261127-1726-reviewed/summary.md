---
task: 20261127-1726-reviewed
address: SAL-TK-5
workflow: reviewed
stopped: gate
started: 2026-11-27T06:26:59Z
ended: 2026-11-27T06:41:21Z
branch: salon/20261127-1726-reviewed
base: 040fbd273a2417be7e4076f8aadffe7f61018a23
tokens: 2248145
budget: 0
---

# Task 20261127-1726-reviewed

## Task

> Build a tooltip service for the Blazor interface (src/Salon.UI) and move the interface's native `title="..."` hints onto it.
>
> Today the UI uses the browser's `title` attribute for hints, about 40 places in 16 files under src/Salon.UI (Components, Layout, Pages, World). Native titles show after a long delay, cannot be styled, do not appear on keyboard focus or touch, and many of the same strings are also the control's accessible name. Find them all with a search for `title="` in `*.razor`.
>
> Wanted:
> 1. A scoped service, `TooltipService`, registered where the UI's other scoped services are (src/Salon.Host/HostApp.cs, beside WorldSession), plus a small Razor component, `Tooltip`, placed once in Layout/MainLayout.razor. A hint is data on the element, `data-tip="..."`, which one script reads, so showing a tip never waits on the server. The service is for a tip that code gives to an element by its id; it holds one tip at a time.
> 2. Behaviour: shows on hover after a short delay and at once on keyboard focus; hides on leave, blur, Escape, scroll and click; positions itself beside the element and stays inside the viewport, flipping above or below as needed; one tip at a time; never takes focus or blocks clicks; works for touch by long-press or by focus. Wire the element to the tip with `aria-describedby` while it shows, so assistive technology reads the hint. Do not have the hint read twice where the element's `aria-label` already says the same.
> 3. Use the project's existing pattern for DOM work: a module in src/Salon.UI/wwwroot (see chat.js, bar.js, plane.js, loaded with `import("./_content/Salon.UI/...")` as in Layout/CommandBar.razor) with styles in wwwroot/salon.css, using the colour variables already there so it reads in both colour schemes. No third-party library.
> 4. Migrate every existing `title="..."` hint to `data-tip`, keeping the wording. Leave `<title>` elements inside SVG (Plane/PlaneMark.razor, Components/TaskGraph.razor): they are the SVG's accessible name. The `aria-label` values and WorldSession.SpokenName output must not change.
> 5. Tests: tests/Salon.UI.Tests and tests/Salon.Host.Tests assert on `title` in places (search for `title` and `GetAttribute("title")`); move them to the new attribute. Add tests for the service (text set and cleared, one at a time), the component (one hidden `role="tooltip"` element, present once in the layout, the script started), a call site rendering its tip, and a scan that no `.razor` file under src/Salon.UI keeps a `title="` hint.
>
> Constraints of this codebase that a test enforces: pages and components in Salon.UI touch no file, process, network or clock, and use no timers, `Task.Delay`, `System.Random` or `Guid.NewGuid`; the delays belong in the script. Nothing outside src/Salon.UI/Plane may know where anything is drawn.
>
> About the `test` tool: with nothing selected it runs every project and takes seven minutes or more, and your client may stop waiting for it after five. Do not rely on it. Run the test projects by name instead, one call each: `Salon.UI.Tests`, then `Salon.Host.Tests` (about four minutes), then `Salon.Core.Tests`. The check after your step runs the whole suite. If that check fails on a test your change cannot have caused, say so plainly in your result, with the test's name.
>
> Done when the build has no warnings, those test projects pass, and no `title="` hint remains in src/Salon.UI/**/*.razor apart from the SVG `<title>` elements.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The tooltip service is built and every `title="..."` hint in `src/Salon.UI` now uses `data-tip`. The build has 0 warnings. `Salon.UI.Tests` (2694), `Salon.Host.Tests` (374) and `Salon.Core.Tests` (804) all pass.  On the first `Salon.UI.Tests` run, `PlaneModuleTests.A_change_of_the_worlds_size_tells_the_module_the_new_bounds_and_nothing_else_does` timed out waiting on a render. It passed on the next run with no change to the plane code, so I take it to be a flake. The check that runs the whole suite may hit it too.  I did not run the script in a browser. Hover, focus, touch and positioning are untested, and the tests only check markup and the calls into the script.  ## What was added - **Service:** `TooltipService` in `src/Salon.UI/TooltipService.cs` holds one tip at a time (`Show(id, text)`, `Hide()`, a `Changed` event). It is registered scoped in `HostApp.cs`, beside `WorldSession`. - **Component:** `Layout/Tooltip.razor` renders one hidden `role="tooltip"` element with the id `salon-tooltip`. It is placed once in `MainLayout`, after the frame and outside the header. It imports `tooltip.js` and starts it, and it passes any tip the service holds to the script. - **Script:** `wwwroot/tooltip.js` owns all the delays, with no timers in C#.   - A tip shows after 450 ms on hover and at once on keyboard focus.   - On touch it shows after a 500 ms long-press.   - It hides on leave, blur, Escape, scroll, click, resize and any other press.   - It sits below the element, flips above if there is no room, and is clamped to the viewport.   - It never takes focus or blocks clicks. - **Screen readers:** while a tip shows, the element gets `aria-describedby` pointing at it. If the element's `aria-label` already says the same words, the `aria-describedby` is left off so the hint is not read twice. - **Styles:** `.tooltip` in `salon.css`, using `--text` and `--bg` so it reads in both colour schemes.  ## Migration and tests - **Migration:** all the `title="..."` hints in 16 `.razor` files now use `data-tip`, wording unchanged. The SVG `<title>` elements, the `aria-label` values and `SpokenName` output are untouched. - **`<option>` hints:** the repository `<option>` hints in `StartTask.razor` are migrated like the rest. Browsers mostly don't send hover events for the items of an open dropdown, so those tips may not show. - **Existing tests:** assertions on `title` in `Salon.UI.Tests` and `Salon.Host.Tests` now check `data-tip`. Tests that render `MainLayout` register `TooltipService`, as does `Samples.cs` (the shared setup). - **New tests:** `tests/Salon.UI.Tests/TooltipTests.cs` covers the service, the component, a call site and the scan for leftover `title="`. | 1967152 (1827425 cached) | f58e146e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Complete: 41 hints in 16 files were moved from `title` to `data-tip` with the same wording. A grep of src/Salon.UI finds `title` only in the SVG `<title>` elements (TaskGraph.razor:32 and :46, PlaneMark.razor:16) and in one code comment. `aria-label` values and the `SpokenNameOf` output are unchanged. - `TooltipService` (src/Salon.UI/TooltipService.cs) holds one tip by element id, and setting the same tip again or clearing an empty one raises nothing. It is registered as scoped in HostApp.cs beside WorldSession. HostApp is the only place the UI's services are registered, so the mock server gets it as well. - `Tooltip.razor` renders one hidden `role="tooltip"` element, starts tooltip.js after the first render and stops it on dispose. It passes tips from the service to the script with show/hide. It sits once in MainLayout, outside the header. Every route uses MainLayout as its default layout, so the tooltip is on every page. - tooltip.js covers the behaviour asked for: a 450 ms delay on hover; showing at once on `:focus-visible` focus; hiding on leave, blur, Escape, scroll (capture), resize and click; placement beside the element, kept inside the viewport and flipped above or below; one tip at a time; touch long-press with the following click suppressed. It adds the tip to `aria-describedby` and restores the earlier value, and skips this when the `aria-label` already says the same. The styles in salon.css use `--text`/`--bg`, so they invert in both colour schemes, and set `pointer-events: none` with z-index 100, above the modal (20). - Tests: the existing `title` assertions in UI.Tests and Host.Tests were moved to `data-tip`. New tests cover the service, the component, the layout, a call site (Sidebar) and a scan for `title="` in .razor files. I ran the three new test classes: 13 passed. The build and the full test check both exited 0. - Minor, not blocking: StartTask.razor's `<option data-tip="@repository.Path">` will in practice never show. Options in a native `<select>` dropdown get no pointer or focus events the script can see, while the native `title` on an option used to show in Chrome and Firefox. So the repository-path hint there is effectively lost. The task did ask for every hint to be migrated, so this is noted rather than failed. - Minor: the scan test's regex (`\stitle="`) would not catch `title='...'` or `title=@expr`. Neither form appears in the source today. | 280993 (225011 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 2, `test` 5
- review attempt 1: `test` 1
