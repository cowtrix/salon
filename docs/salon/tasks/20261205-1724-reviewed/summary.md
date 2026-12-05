---
task: 20261205-1724-reviewed
address: SAL-TK-241
workflow: reviewed
steps: SAL-PL-19k
stopped: reviewed
started: 2026-12-05T06:24:46Z
ended: 2026-12-05T06:49:35Z
branch: sal/tk-241
base: 335b4963a16f4f743d61a5e0270532f6c3d71156
tokens: 580553
by-model: claude-opus-5-5=100903, claude-sonnet-5-5=378747
budget: 0
---

# Task 20261205-1724-reviewed

## Task

> The person asked: "Show the plan owner agent in the plane view (shown at top of square, as opposed to center of desk circle)". The square is the bound of a plan's scene.
>
> Which plans have an owner: one that is approved, not declined and not landed, which is `PlanView.Runs` and a plan node in `NodeState.Running` (`WorldView.Of`). Do not go by `MayBeTalkedTo`: `DeskFeed.Shown` in `src/Salon.Host/DeskFeed.cs` also sets it on a landed plan with human steps left, for which `DeskFeed.Conversation` answers null. Finished, declined, landed and unapproved plans get no mark.
>
> What it shows:
> - Taking a turn: the owner's conversation, `Conversation(planNodeId).Answering` of the world feed. A turn beginning or ending may leave the `WorldView` unchanged, so make sure the mark is redrawn then (`Plane.razor` takes the world as a parameter, and `PlaneMark` skips renders by its `Snapshot`).
> - Waiting on the person: something of the owner's or the plan's stands with them. The plan node's `WaitsOnHuman` does not cover it all: `WorldView.Place` puts a plan's escalation on the task or step it is about, and a proposed change (`PlanView.Change`) is not carried into the world at all. Count a waiting change, any escalation of the plan with `WaitsOnYou`, and an open widget in the owner's conversation. A gate that waits is the gate step's own mark.
> Use the page's existing signs for running and waiting on you, and say both in the mark's spoken name.
>
> Layout (`src/Salon.UI/Plane/PlaneLayout.cs`, drawn by `Plane.razor`):
> - The mark is labelled "Owner", at the top middle of the square, clear of the plan's name (`NameLine`), of every step and of every proxy, with its own label counted. `PlanScene` may need to leave room for it.
> - The Desk's proxy (`FlowIn`) stands above the middle of the square and `Flow()` draws lines from it down to the top steps, and `PlaceWaitedOn` (added by the dependency step) puts proxies and lines of other plans' steps around the same edge. Place the mark so these lines do not run through it or its label where that can be avoided, and have proxy placement take it into account. Do not move the tree or its right-angle links to the side for it.
> - It is no step and no flow: no link ends on it.
> - `Picture`/`Bounds` must hold it.
>
> Selecting it (pointer, and the keyboard as other marks allow) selects the plan, which is how the owner is already talked to; clicks must not fall through to anything else.
>
> Mock: `plan-tree` (`PlanTree` in `src/Salon.Mock/Scenes.cs`) now has two running plans; let it show an owner taking a turn and one waiting on the person. `MockWorld.MayTalkTo`/`Say` and the turns in `MockWorld.Conversation` are what exist; the mock does no I/O and reads no clock.
>
> Tests: layout tests (position, clear of name, steps and proxies; none for plans without an owner) and component tests (label, the two states and their redraw, selection). Done when the build and the whole test suite pass; look at both plans of `plan-tree` in the browser.
>
> Left to a later step: skipping the step scene for a step with one task.
>
> The step's line, as the user approved it: **The owner stands atop the plan.** `src/Salon.UI/Plane` draws a mark labelled "Owner" at the top middle of an approved plan's square, clear of the plan's name and of every step and proxy, showing whether the owner is taking a turn or waits on the person; selecting the mark selects the plan. A plan with no owner has no mark. Layout and component tests check this. Shown by `plan-tree`.
>
> This is step SAL-PL-19k of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The plan's owner now shows as a mark labelled "Owner" at the top of an approved, running plan's square, and I ticked step k.  **What it does** - **Where it appears:** only in the scene of a plan that is running. Finished, declined, landed and unapproved plans have none. - **Running:** the mark carries the running sign while the owner is taking a turn, and is redrawn even when the world itself hasn't changed. - **Waiting on you:** it carries that sign for a proposed change, for any escalation of the plan that is with you (including one shown on a step or task), or for an open widget in the owner's conversation. This needed a new `AsksYou` property on the plan's node in `src/Salon.Core/WorldView.cs`. - **Spoken name:** for example "Owner of DEM-PL-1, running, waiting on you". - **Selecting it:** clicking it selects the plan. It has no keyboard focus stop of its own; from the keyboard, Space with focus on the square selects the plan, as before.  **Layout** - The mark sits in the middle unless a line from the Desk's proxy would run through it or its label. It then moves just far enough aside, as in `DEM-PL-2`. It searches up to 240 units each way; if no spot there is clear, it takes the one crossed by the fewest lines. - Proxy placement now avoids running lines through the owner where it can. The tree and its right-angle links haven't moved sideways. - A running plan's square gets 60 units of extra room above and below its tree, where height is what sets the square's size.  **Choices you might want to change** - The owner shows as selected whenever its plan is selected, which includes when you first enter the scene. I narrowed one assertion in `PlaneScenePageTests` ("no mark is selected") to leave the owner out. I also changed the shared test helper `Marks` so it doesn't count the owner among node marks. - The "Owner" label stays visible when zoomed far out, like the Desk's, because without it the mark was hard to identify.  **Mock:** in `plan-tree`, the owner of `DEM-PL-1` is taking a turn and the owner of `DEM-PL-2` has asked a question. The mock now also marks a plan you can talk to as such, and reports when its owner is answering.  **Checks** - The build passes. - The last run of the tests matching `Plane`, `Scene` and `SkinSeamTests` passed (1,234 tests across three projects). The `WorldView` and `MockWorld` tests passed in an earlier run, before the final size and styling tweaks. - I didn't run the whole suite; the check step does that. - I looked at both plans of `plan-tree` in the browser at 1900×1100. I didn't check dark mode or the pulsing animation.  No packages or project references were added. Skipping the step scene for a step with one task is left to the later step. | 330383 | 6bfb9038 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - In `src/Salon.UI/Plane/PlaneLayout.cs`, `PlaceOwner` moves the owner only as far as it must for no flow line to cross `OwnerBox`. That box is only 6 units wider than the mark on each side (`OwnerHalfWidth` = 44, `OwnerRadius` = `PartRadius` = 38). It leaves no room for the selected ring or the bold 26px label. In `plan-tree`'s DEM-PL-2 the Desk's line runs straight down the middle to step a. In the browser, zoomed in, that line touches the owner's ring and runs into the first letter of 'Owner'. So the line still runs along the mark and its label, though the box test says it is clear. The brief asks for these lines to stay off the mark and its label where that can be avoided, and here it can: the code may move the owner up to 240 units aside. Fix: give `OwnerBox`, or the crossing test in `PlaceOwner`, a margin that covers the ring and the label's real width. Then make `An_owner_stands_just_aside_of_a_line_that_comes_down_the_middle` check for a visible gap, not just a box that is not crossed. Its limit of 60 units allows the grazing seen here. - Minor: `MockWorld.Talk` at `src/Salon.Mock/MockWorld.cs:427` still writes `_turns[nodeId] = (…Context, Now)` itself. The new `BeginTurn` does the same thing and could be used there. - Checked and found right: an owner is placed only for a plan node in `NodeState.Running`, which comes from `PlanView.Runs`, so finished, declined, landed and unapproved plans get no mark. `AsksYou` counts a waiting change and any escalation with `WaitsOnYou`; the mark also counts an open widget in the owner's conversation. `Plane.razor` reads `Feed.Conversation` each time it draws, so a turn starting or ending redraws the mark even when the world is unchanged; a component test covers this. A click selects the plan and stops there (`stopPropagation`). The mark is not among `Marks` and no link ends on it. Proxy placement in `PlaceProxies` and `PlaceWaitedOn` passes over places whose lines would cross the owner. Build passed. In `plan-tree`, DEM-PL-1 shows a running owner between the Desk's two lines and DEM-PL-2 shows one waiting on you; clicking the owner keeps the plan selected. - Keyboard: the owner, like the proxies, cannot be reached with the plane's arrow keys. The keyboard can already select the plan, so I accept this as what 'as other marks allow' permits. | 105930 |  |
| implement | 2 | claude-sonnet-5-5 | passed: In an approved, running plan's scene, an "Owner" mark now sits at the top of the square. This attempt fixes the two points the review raised.  **Fixes in this attempt** - **Lines grazing the owner:** the room kept for the owner is now wider (half-width 64, up from 44), so it covers the selected ring and the bold "Owner" label and leaves a gap beside them. The same box is used to place the owner and the proxies. - **Test for the gap:** `An_owner_stands_just_aside_of_a_line_that_comes_down_the_middle` now checks that the line misses a box wider than the ring and label, with its own width rather than `OwnerBox`. The owner may stand up to 80 units from the middle, up from 60. - **Mock:** `MockWorld`'s send path now uses `BeginTurn` instead of writing `_turns` itself.  **Checks** - The build passed. - The tests selected by `PlaneOwner`, `Plane`, `MockWorld` and `Scenes` passed: 1,048 across the UI, Host and Engine test projects, none failed. I did not run the whole suite; salon's check step does that. - I looked at both `plan-tree` plans at 1440×900. In DEM-PL-2 the Desk's line now passes a few pixels to the left of the owner's ring and label. In DEM-PL-1 the owner stands to the right of the line to step b, with a visible gap. I did not zoom in further or repeat the click check in the browser; the component test covers selection.  `plan_step` refused the tick because step k is already ticked. As the review accepted, the owner mark cannot be reached with the plane's arrow keys, though the keyboard can still select the plan. Skipping the step scene for a one-task step is left to a later step. | 48364 | a10c79f6 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Ownership is decided by the plan node's `NodeState.Running`, which `WorldView.Of` sets only when `PlanView.Runs` is true (approved, not declined, not landed). `MayBeTalkedTo` plays no part. Finished, declined, unapproved and landed plans get no mark, and `A_plan_that_does_not_run_has_no_owner` tests this. - Waiting on the person: the new `WorldNode.AsksYou` is true for a waiting `PlanView.Change` or any escalation of the plan that `WaitsOnYou`. `Plane.razor` also counts an open widget in the owner's conversation. Taking a turn comes from `Conversation(plan).Answering`. `PlaneOwner` is a separate component that does not skip renders, so it is redrawn when the world stays the same. A page-level test raises the feed's change with the world unchanged and checks the redraw. - Layout: `PlaneScene` adds `OwnerRoom` to a running plan's square. `PlaceOwner` puts the mark at the top middle, moving it sideways only as far as it must to keep the flow lines off the mark and its label. Proxy placement takes the owner's box into account, both for waited-on steps and for the general proxies, which skip places whose line would cross it for one full turn. The mark is not among `Marks`, so no link ends on it. The layout tests check that the mark is clear of the name, the steps, the proxies and the flow lines, and that `Picture` and `Bounds` hold it. - Pointer selection was checked in the browser: with step e selected, clicking the owner selected plan DEM-PL-1 and the plan's scene stayed shown. The click stops propagation. The mark has `role=button` and a spoken name ("Owner of DEM-PL-1, running" or "…, waiting on you"). The mark cannot be reached from the keyboard, but proxies cannot either; the plan itself can still be selected from the keyboard as before. - Mock: in `plan-tree`, the owner of DEM-PL-1 is taking a turn and the owner of DEM-PL-2 has an open question. I looked at both in the browser: the owner marks stand at the top of the squares and no line runs through them. On DEM-PL-2 the mark sits close beside the line from the Desk down to step a, but clear of it. - Ticking step k in the plan's document matches what was built. The new tests and `PlaneScenePageTests` pass (96 tests); the checks' build and full first-tier run also passed. - Not verified: keyboard focus behaviour, and the process-tier tests. This change touches nothing that starts a process. | 95876 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,425 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,425 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 3, `look` 2, `plan_step` 1
- review attempt 1: `build` 1, `look` 2
- implement attempt 2: `build` 1, `test` 1, `look` 1, 1 refused
- review attempt 2: `build` 1, `look` 2, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `plan_step` refused once: "Step k is ticked already."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 48364 weighted tokens
- review finding: review attempt 2: passed with findings: "- Ownership is decided by the plan node's `NodeState.Running`, which `WorldView.Of` sets only when `PlanView.Runs` is true (approved, not declined, not landed). `MayBeTalkedTo` plays no part. Finished, declined, unapproved and landed plans get no mark, and `A_plan_that_does_not_run_has_no_owner` tests this. - Waiting on the person: the new `WorldNode.AsksYou` is true for a waiting `PlanView.Change` or any escalation of the plan that `WaitsOnYou`. `Plane.razor` also counts an open widget in the owner's conversation. Taking a turn comes from `Conversation(plan).Answering`. `PlaneOwner` is a separate component that does not skip renders, so it is redrawn when the world stays the same. A page-level test raises the feed's change with the world unchanged and checks the redraw. - Layout: `PlaneScene` adds `OwnerRoom` to a running plan's square. `PlaceOwner` puts the mark at the top middle, moving it sideways only as far as it must to keep the flow lines off the mark and its label. Proxy placement takes the owner's box into account, both for waited-on steps and for the general proxies, which skip places whose line would cross it for one full turn. The mark is not among `Marks`, so no link ends on it. The layout tests check that the mark is clear of the name, the steps, the proxies and the flow lines, and that `Picture` and `Bounds` hold it. - Pointer selection was checked in the browser: with step e selected, clicking the owner selected plan DEM-PL-1 and the plan's scene stayed shown. The click stops propagation. The mark has `role=button` and a spoken name ("Owner of DEM-PL-1, running" or "…, waiting on you"). The mark cannot be reached from the keyboard, but proxies cannot either; the plan itself can still be selected from the keyboard as before. - Mock: in `plan-tree`, the owner of DEM-PL-1 is taking a turn and the owner of DEM-PL-2 has an open question. I looked at both in the browser: the owner marks stand at the top of the squares and no line runs through them. On DEM-PL-2 the mark sits close beside the line from the Desk down to step a, but clear of it. - Ticking step k in the plan's document matches what was built. The new tests and `PlaneScenePageTests` pass (96 tests); the checks' build and full first-tier run also passed. - Not verified: keyboard focus behaviour, and the process-tier tests. This change touches nothing that starts a process."

## Files reported changed

- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneIcons.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneOwner.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneOwnerTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
