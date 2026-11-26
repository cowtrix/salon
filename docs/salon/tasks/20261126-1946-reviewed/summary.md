---
task: 20261126-1946-reviewed
workflow: reviewed
stopped: gate
started: 2026-11-26T08:46:53Z
ended: 2026-11-26T08:57:48Z
branch: salon/20261126-1946-reviewed
base: 64a074d1db8376d3005311b9fb5b378a8af34864
tokens: 353840
budget: 0
---

# Task 20261126-1946-reviewed

## Task

> Problem: WorldSession.SpokenName(WorldNode) in src/Salon.UI/WorldSession.cs (around line 271) builds "{KindName} {Label}". A Desk node has Label "Desk" (see src/Salon.Core/WorldView.cs ~line 180 and src/Salon.Mock/MockWorld.cs ~line 392), so it is read aloud as "Desk Desk, waiting".
>
> Wanted: a Desk is read as "Desk of <repository>" followed by its state, e.g. "Desk of salon, waiting". Keep the existing ", waiting on you", ", stalled" and ", has a problem" suffixes working for a Desk as they do for other nodes. Use the repository's name as people see it (the label of the Repository node that the Desk's Repository key points to), falling back to the Repository key if that node is not known. SpokenName is currently static and takes only the node, and it is called from Plane.razor, PlaneMark.razor, Outline.razor and WorldColumn.razor. Choose the least invasive way to give it the repository name (for example an overload or instance method that looks the repository up in the world), and update every call site so that the plane mark's aria-label and title, the outline row and the column breadcrumb all say "Desk of <repository>". Do not change other node kinds' wording, or the Desk's Label.
>
> Tests: add tests in tests/Salon.UI.Tests/WorldSessionTests.cs, next to A_node_is_spoken_as_its_kind_label_and_state (~line 450). Cover a Desk in the waiting state reading "Desk of <repo>, waiting", a Desk awaiting the human, and the fallback when the repository node is missing. Update any existing tests that assumed "Desk Desk" or the old signature (see PlaneBehaviourTests.cs ~562 and OutlineTests.cs ~176). Done when build and the whole test suite pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A Desk is now read aloud as "Desk of <repository>, <state>", for example "Desk of salon, waiting". The build succeeded with no warnings and the full test suite passed. That is 561 Core, 18 Mcp, 96 ClaudeCode, 1643 UI, 329 Host and 503 Engine tests, with none failing.  - **How it works:** `SpokenName` in `src/Salon.UI/WorldSession.cs` has a new overload, `SpokenName(WorldNode, WorldView?)`. For a Desk it looks up the Repository node its `Repository` key points to and uses that node's label. If the node isn't known it uses the key. The ", waiting on you", ", stalled" and ", has a problem" suffixes behave as for other nodes. A new instance helper, `SpokenNameOf(node)`, calls the overload with the session's own world. - **Call sites:**   - `Plane.razor` now calls `SpokenNameOf` for the region label and passes the result to each `PlaneMark` through a new optional `Spoken` parameter. The mark's aria-label and title use it. If it isn't given, the mark falls back to the old static name.   - `Outline.razor` and `WorldColumn.razor` call `Session.SpokenNameOf`. That covers the outline row and the column breadcrumb's `title`. - **Unchanged:** The old one-argument static `SpokenName` is still there, so other node kinds read as before and the Desk's `Label` is still "Desk". Called without a world, it reads a Desk as "Desk of <key>". - **Visible breadcrumb text:** The text of the breadcrumb button (`Crumb(above)`) is separate from the spoken name, and I didn't touch it. Only the breadcrumb's `title` reads "Desk of <repository>". If the visible text should change too, that needs a further edit. - **Tests:**   - In `WorldSessionTests.cs` I added three tests, covering a waiting Desk, a Desk awaiting the human, and a missing repository node. The awaiting Desk reads "Desk of The Salon, waiting on you". The missing-repository case falls back to the key.   - A Desk that is stalled, troubled or flagged as waiting on you keeps its suffixes. The awaiting-human test covers this.   - In `PlaneBehaviourTests.cs` the mark-label check now passes the world.   - `OutlineTests.cs` needed no change, since that assertion is about a task. | 262027 (217960 cached) | 0e426ec7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - WorldSession.SpokenName(WorldNode, WorldView?) reads a Desk as "Desk of <repository label>" and falls back to the Repository key when the world has no Repository node for it. The state, ", waiting on you", ", stalled" and ", has a problem" suffixes still go through the same code as before. Other node kinds and the Desk's Label are unchanged. See src/Salon.UI/WorldSession.cs:271-308. - Every call site now uses the world-aware name. Plane.razor passes Session.SpokenNameOf(node) into PlaneMark's new Spoken parameter, which feeds both its aria-label and its title. Spoken was also added to the mark's Snapshot, so a change to it is redrawn. Outline.razor's row aria-label and WorldColumn.razor's breadcrumb title also use SpokenNameOf. - The new tests in WorldSessionTests cover a waiting Desk, a Desk awaiting the human (plus the combined suffixes) and the fallback to the key. PlaneBehaviourTests:562 now passes the world. OutlineTests:176 checks a Task node, so it did not need to change. - The build and the full test suite passed in Salon's checks. When I re-ran the UI test classes (WorldSessionTests, PlaneNavigationTests, OutlineTests, WorldColumnTests), all 138 tests passed. | 91813 (64941 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs`
- `tests/Salon.UI.Tests/WorldSessionTests.cs`
