---
task: 20261226-0154-reviewed
address: SAL-TK-909
workflow: reviewed
steps: SAL-PL-87a
stopped: reviewed
started: 2026-12-25T14:54:42Z
ended: 2026-12-25T16:43:34Z
branch: sal/tk-909
base: 32d2373c56b54355e34dc7dcfef6f8f32063f714
tokens: 426986
by-model: claude-opus-5-6=112093, claude-sonnet-5-6=202800
budget: 0
---

# Task 20261226-0154-reviewed

## Task

> The step's line says what to build. This adds where to start, what is settled, and the traps known from reading `WorldSession.cs` and `detail.js`. Nothing was run.
>
> **Start here**
> - `src/Salon.UI/WorldSession.cs`: `Select`, `Clear`, `ClearTo`, `Leave`, `Show`, `HoldsScene`, `Scope`. The new members belong beside `Select`.
> - `src/Salon.UI/World/WorldFrame.razor`: the class `detail`, `?at=`, the history entries marked `salon-detail`, `OnParametersSet`, the column's Back and the `NavigationLock`.
> - `src/Salon.UI/wwwroot/detail.js`: `selected`, `holder`, `settle`, `moved`, `listen`.
> - Copy the narrow-window tests of `tests/Salon.UI.Tests/WorldFrameTests.cs`, among them the two that the line names, and the fixture of `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`.
>
> **Traps**
> - `ClearTo` ends in `Select(null)`, and `Leave` calls `Clear` or `ClearTo`. Once `Select` opens the column, both would open it too, unless they are kept from it. The line says that they keep `ColumnOpen` as it was.
> - `Select` maps a step that holds exactly one task to that task (`OnlyTask`), sets the focus and the repository, and calls `Reveal`. `SelectInPlace` does the same, and applies its `WaitsOnHuman` and `HoldsScene` rule to the node that ends up selected.
> - `Show` moves the selection to a surviving node when the selected one has gone. That is a change in the world, not the person's, so it adds no history entry and does not open a closed column.
> - `Select` on the thing already selected must open a closed column, although the selection does not change.
> - In `detail.js`, `moved` returns early where `data-at` is unchanged, and the `MutationObserver` watches only `data-at`. Closing or opening the column over one selection changes only the class, so both must take account of it.
> - `holder(at)` decides where the focus is noted and where it is put back, and the `narrow` change listener moves the focus out of the skin while something is selected. Both must go by whether the column is shown.
> - The server learns that the window is narrow only after the first render, when `detail.js` calls `Narrowed`. An address with `column=closed` must still open with the column closed on a phone, and that first render must not drop `column` from the address.
>
> **Settled**
> - The desktop's address, history and behaviour do not change.
> - No page calls `SelectInPlace` yet. Its tests call it on the session directly. The plane's presses and the strip under the plane are `SAL-PL-87b`'s. Where a chat opened on a phone points is `SAL-PL-87d`'s.
> - A link with `?at=` and no `column`, a row of the list, and the buttons and links of the column and the bar open the column at once.
> - A link followed inside the open column adds a history entry, as today.
>
> **Done when** the three failures that the line names each have a test that would catch them, the changed claims hold, and `docs/salon/manual/page.md` says what the line asks.
>
> The step's line, as the user approved it: **Column state apart from selection.** `WorldSession` (`src/Salon.UI/WorldSession.cs`) gains, and this step defines, `ColumnOpen`, `SelectInPlace(id)` and `CloseColumn()`. `Select` opens the column, also for the thing already selected. `SelectInPlace` selects and leaves the column closed, except where the selected node has `WaitsOnHuman` and `HoldsScene` is false for the node, where `SelectInPlace` opens the column. `CloseColumn` keeps the selection. No page calls `SelectInPlace` until `SAL-PL-87b`. In `src/Salon.UI/World/WorldFrame.razor` the class `detail` of `.world` means that something is selected and the column is open. On a narrow window the address carries `column=closed` beside `at` while the column is closed over a selection, the View switch's links included, and an address with `column=closed` opens with the column closed. A wide window writes no `column` in the address. `Leave` and `ClearTo` keep `ColumnOpen` as it was. Two history entries of one selection can differ only in `column`, so `OnParametersSet` must compare `column` as well as `At`. A change the person makes on a narrow window adds a history entry in three cases only: the column is shown and the selection changed or the column was closed before; the column is not shown and `Scope` changed; the column is not shown and the selection went from nothing to something or back. Every other change replaces the entry, so that presses within one graph add nothing. The column's Back, where the entry has nothing of the page beneath, calls `CloseColumn` in place of clearing the selection. `src/Salon.UI/wwwroot/detail.js` takes the column to be shown from the class `detail`, not from `data-at`, so a closed column leaves the focus on the skin. In `docs/salon/manual/page.md`, the step adds `column=closed`, a narrow window's only, to the list of the page's addresses at the top, and under the line on 640 pixels changes the sentence on a link opened straight on a selection. In `tests/Salon.UI.Tests/WorldFrameTests.cs`, two claims change: `Back_from_a_selection_that_was_linked_straight_to_shows_the_skin_without_leaving_the_page` now keeps the selection, and `On_a_narrow_window_each_selection_adds_an_entry_and_a_change_in_the_world_does_not` holds only for selections made with `Select`. In `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`, the claim that the skin is covered while something is selected becomes a claim about an open column. A test is to catch a person who needs one Back for each mark pressed in a graph, a reload that brings the column back over a graph, and a desktop address or history that changed.
>
> This is step SAL-PL-87a of the plan in docs/salon/plans/SAL-PL-87-phone-graph-and-chat.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The column's open state is now kept apart from the selection, and `SAL-PL-87a` is built whole and ticked.  **What changed** - **Session:** `WorldSession` has `ColumnOpen`, `SelectInPlace` and `CloseColumn`. `Select` opens the column, also for the thing already selected. `Leave`, `ClearTo`, `Clear` and world changes leave it as it was. - **Narrow window:** the address carries `column=closed`, including on the View switch links and across a reload. History entries follow the plan's three cases. - **Back:** on a selection that was linked straight to, the column's Back now closes the column and keeps the selection. - **Script and docs:** `detail.js` now decides what is shown from the `detail` class, and `docs/salon/manual/page.md` says what the step asked. - **Wide window:** the address and history are as before, apart from dropping a `column=closed` it was opened with.  **Beyond the plan's wording** - I added an overload, `Select(id, open)`, so the frame can apply an address's selection and column together. Doing it in two calls would have rewritten the address in between. - `Clear` also keeps the column state, because `Leave` calls it.  **Files the plan does not list** - `tests/Salon.UI.Tests/SpecialistTests.cs`: one test held the old claim that Back on a linked page clears the selection. - `src/Salon.UI/wwwroot/salon.css`: one comment that would now be wrong; no styles changed.  **Checks** - The build passes. - A run of the UI tests had 4117 passing and 1 failing, the Specialist test above. After fixing it, and after a later rename in `WorldFrame.razor`, I reran the frame, session and Specialist tests, which pass. - `DetailScriptTests` pass (6 of 6). They are in the process tier, so the task's checks will not run them. - At 390 pixels, Back on a linked plan showed its graph, and an address with `column=closed` opened on the graph.  **Not verified:** the history rules are tested only against bUnit's stand-in history, not a phone browser. No page calls `SelectInPlace` until `SAL-PL-87b`, so I could not press within a graph on the served page.  I left `docs/salon/styles/layout.md` alone, as the plan gives its changes to `SAL-PL-87b`. | 202800 | 41c2c152 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Narrowing over a closed column can hide the focus   In src/Salon.UI/wwwroot/detail.js the `narrow` change listener only moves the focus out of the skin when the column is open. The opposite case is now reachable with something selected: a phone with the column closed is turned to a width over 640 pixels, where the column shows beside the skin; the person focuses something in it, then turns the phone back. The column is hidden again and the focus with it, and nothing moves it to the skin. The same gap existed before with nothing selected. SAL-PL-87b makes the closed state common, so it is a fitting place to send the focus to the skin there. Found by reading; not run. - unverified: In-graph presses not seen in a real browser's history   No page calls `SelectInPlace` until SAL-PL-87b, so the rule that presses within one graph add no history entry is held only by the bUnit test `On_a_narrow_window_presses_with_the_column_closed_add_an_entry_only_into_or_out_of_a_scene`. At 390 pixels in the served page I did see this work: Back on a linked plan showed its graph with the focus on the plane, Space on step a opened its task, and Back returned to the same graph with the column still closed. SAL-PL-87b should press several marks and go back once with `look`. | 224186 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,047 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 14, `list_files` 1, `build` 2, `test` 5, `report` 1, `look` 1, `plan_step` 1
- review attempt 1: `read_file` 11, `build` 1, `search_files` 7, `test` 1, `look` 2

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Narrowing over a closed column can hide the focus   In src/Salon.UI/wwwroot/detail.js the `narrow` change listener only moves the focus out of the skin when the column is open. The opposite case is now reachable with something selected: a phone with the column closed is turned to a width over 640 pixels, where the column shows beside the skin; the person focuses something in it, then turns the phone back. The column is hidden again and the focus with it, and nothing moves it to the skin. The same gap existed before with nothing selected. SAL-PL-87b makes the closed state common, so it is a fitting place to send the focus to the skin there. Found by reading; not run. - unverified: In-graph presses not seen in a real browser's history   No page calls `SelectInPlace` until SAL-PL-87b, so the rule that presses within one graph add no history entry is held only by the bUnit test `On_a_narrow_window_presses_with_the_column_closed_add_an_entry_only_into_or_out_of_a_scene`. At 390 pixels in the served page I did see this work: Back on a linked plan showed its graph with the focus on the plane, Space on step a opened its task, and Back returned to the same graph with the column still closed. SAL-PL-87b should press several marks and go back once with `look`."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/World/WorldFrame.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/detail.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
- `tests/Salon.UI.Tests/WorldFrameTests.cs`
- `tests/Salon.UI.Tests/WorldSessionTests.cs`
