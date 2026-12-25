---
task: 20261226-0350-reviewed
address: SAL-TK-910
workflow: reviewed
steps: SAL-PL-87b
stopped: reviewed
started: 2026-12-25T16:50:25Z
ended: 2026-12-25T17:10:36Z
branch: sal/tk-910
base: f3394b45d68e9e89ecbc1e2c1f08f93e7b399953
tokens: 642023
by-model: claude-opus-5-6=117724, claude-sonnet-5-6=406575
budget: 0
---

# Task 20261226-0350-reviewed

## Task

> The step's line says what to build. This adds where to start, what is settled, and the traps seen by reading the code on the plan's branch. Nothing was run.
>
> **Start here**
> - `src/Salon.UI/WorldSession.cs`: `Select`, `SelectInPlace`, `CloseColumn`, `ColumnOpen` (built by SAL-PL-87a), then `SelectToTalk`, `Press` and `PressListed`.
> - `src/Salon.UI/Plane/Plane.razor`: every call of `Session.Select` and `Session.SelectToTalk`. They are in the markup (the bound, the links, the proxies, `PlaneOwner`) and in `Pressed`, `StepOut`, `SelectNext` and `OnKey`.
> - `src/Salon.UI/World/WorldFrame.razor`: `BackAsync`, `Quietly`, `WriteAddress`, the class `detail`. The strip is drawn here.
> - `src/Salon.UI/World/WorldColumn.razor`, the `column-head` header: how a link, a plan, a step and a task are named today, and which state and wait badges stand beside the name. Read it for the strip's words.
> - `src/Salon.UI/wwwroot/salon.css`, "The frame every skin's page shares" and "The column that follows the selection": the layout the strip goes into, and the 640 pixel rules.
>
> **Tests to copy**
> - `tests/Salon.UI.Tests/WorldFrameTests.cs`: `On_a_narrow_window_presses_with_the_column_closed_add_an_entry_only_into_or_out_of_a_scene` (its helper `Does`, on the scene `plans`), and the two tests of Back, `Back_from_a_selection_that_was_linked_straight_to_shows_the_skin_without_leaving_the_page` and `Back_after_a_selection_made_on_a_narrow_window_goes_back_in_the_browsers_history`.
> - `tests/Salon.UI.Tests/PlanePageTests.cs`: `Page()` and `Marks(cut)[id].Click()` for a real press on a mark. Make the frame narrow with `Narrowed(true)`, as `WorldFrameTests.cs` does.
> - `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`: `The_skin_is_covered_only_by_an_open_column_at_640_pixels_and_below_and_stays_where_it_was`, which runs under the real stylesheet. It is the pattern for a strip shown at 640 pixels and hidden above.
>
> **Traps**
> - `Press` calls `Select` for Enter and Space, and the list reaches the same method through `PressListed`. The plane's keys must select in place, while the list's keys go on opening the column. `Plane.razor`'s `OnKey` also calls `Session.Select` itself, for Enter.
> - `SelectToTalk` ends in `Select` even where the agent may not be talked to. The line wants the plane's press to select in place there. This holds for `Pressed` and for the owner's mark, which calls `SelectToTalk` directly.
> - `SelectInPlace` leaves `ColumnOpen` false on a wide window too, so the strip may be in the markup there. Only `salon.css` hides it. The column of a wide window must go on showing as before.
> - "Details" can call `Session.Select` with the id already selected: `Select` opens the column in that case, and `WriteAddress` then adds the history entry that lets the column's Back close it.
> - The strip's Back is not the column's `BackAsync` unchanged. Both go back in history where the entry is marked `salon-detail`. Otherwise the column's Back calls `CloseColumn`, and the strip's clears the selection. Clear inside `Quietly`: a clear outside it adds an entry on a narrow window.
> - `detail.js` notes and restores the focus inside `.world-skin` while the column is closed. A strip outside `.world-skin` would lose the focus on "Details" when the column's Back closes the column. `.world-skin` also scrolls, and the list scrolls in it, so a strip inside it must stay in view while the list scrolls. `.world-body` is a row, so a strip put directly in it would stand beside the skin and not under it.
> - The strip takes height from the plane. The scene must still fit the view as the strip comes and goes, and the strip must not cover the plane's key or controls.
>
> **Settled**
> - The history rule, the address and `SelectInPlace`'s rule for a waiting node are SAL-PL-87a's. Use them as they are.
> - The strip's words come from what exists: `WorldSession.StateName`, `KindName`, `WaitingInside`, `WaitingFor` and "waiting on you". Say nothing twice where the state already says that it waits.
> - A row of the list, a link with `?at=` and no `column`, and every button or link of the column and the bar open the column at once, as today.
> - A press on an agent that may be talked to still selects it, opens its column and opens the chat. SAL-PL-87d changes that. With a chat open, a press on the strip's Back may close the chat and also go back: SAL-PL-87d mends that too. Leave both.
> - The review of SAL-PL-87a noted that narrowing the window over a closed column can leave the focus on a hidden element. It was weighed and let lapse.
> - `docs/salon/manual/page.md` was changed by SAL-PL-87a in the bullet "At 640 pixels and below the skin has the whole width, and a selection has the whole page". Keep what it says of the history and of a link opened straight on a selection, where it is still true.
>
> **How to tell it is done**
> - The failures that the line names are each caught by a test, and the tests that hold the desktop's behaviour pass unchanged.
> - No page called `SelectInPlace` before this step, so the history rule has not yet been seen with real presses. While looking at the scene `plans` at 390, in the served page if `look` cannot press: press a plan, press several marks in its graph that hold nothing and wait on no one, and press the strip's Back once. It should return to the screen from which the graph was entered. Say in the summary what was seen, or that it could not be tried.
>
> The step's line, as the user approved it: **Phone plane presses only select.** Every way the plane selects uses `WorldSession.SelectInPlace` of `SAL-PL-87a`: in `src/Salon.UI/Plane/Plane.razor` a press on a mark, on the scene's outline, on a link, on shared links and on a mark of another scene, Enter and Space on the plane, and the step out on zooming. `SelectToTalk` on a Desk, a Specialist, a board or an owner that may be talked to stays as it is until `SAL-PL-87d`; where the agent may not be talked to, the press selects in place. `WorldFrame.razor` draws a strip under whichever skin while something is selected and the column is closed, shown by `salon.css` at 640 pixels and below only. The strip holds Back, the name of what is selected, the state, what waits ("waiting on you", "waiting inside" or what is waited for) and "Details". A link is named by its kind with its state. "Details" opens the column with the selection kept. The strip's Back goes back in history where the entry has an entry of the page beneath, and otherwise clears the selection. The step changes the two bullets of `docs/salon/styles/layout.md`, "Width", that say that the skin has the whole width until something is selected and that a selection makes the column the whole page: the new rule says what a press does, when the column opens at once, what the strip holds and what Back does, as choices 60, 61 and 63 under "Decided" give. The step also changes the bullet under "Width" on a sent question, which takes the column to be shown, and adds the strip, a phone's only, to the places that the opening of `layout.md` lists. The step rewrites the matching bullet of `docs/salon/manual/page.md`. The step looks at the scene `plans` with `look` at the widths 390 and 1280, and says what was seen. A test is to catch a plan pressed on a phone whose graph is covered, a waiting gate that opens no column, a waiting plan whose column covers the graph, a strip with no way back, and a strip shown on a wide window.
>
> This is step SAL-PL-87b of the plan in docs/salon/plans/SAL-PL-87-phone-graph-and-chat.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-87b` is built and ticked. On a phone, a press on the plane now only selects, so a plan, step or task shows its graph.  **What changed** - **Presses:** every way the plane selects now uses `SelectInPlace`, including Enter, Space and zooming out. The list's keys and rows still open the column. - **Agents:** one that may be talked to still opens its column and chat, and `SAL-PL-87d` changes that. One that may not is only selected. - **Strip:** while the column is closed over a selection, a phone shows Back, the name, the state, what waits and "Details". - **Documents:** I updated `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`. - **Outside the plan's file list:** `src/Salon.UI/Format.cs` and `src/Salon.UI/World/WorldColumn.razor`, so the strip and the column colour a link's state the same way.  **What I saw on the `plans` scene** - **At 390 wide:** pressing the plan drew its graph above the strip, with the Key button uncovered. After pressing three steps in the graph, one press of the strip's Back returned to the screen I entered from. - **List at 390:** the strip stayed at the foot while the list was scrollable. - **At 1280:** there was no strip, and the column showed as before.  **Tests:** the last run of the affected test classes passed: 615 UI, 1 engine and 10 host tests, with no failures. The slower `DetailScriptTests` passed 7 of 7, including the new strip test. I changed only the documents after that.  **Not verified** - I did not try it on a real phone. - A waiting gate opening the column and zooming out were checked by tests only. - I did not run the full first-tier suite; the check step does.  **Left alone** - With a chat open, the strip's Back may close the chat and also go back. The task leaves that to `SAL-PL-87d`. - After going back at 390 wide, the label of `DEM-PL-2` ran past the left edge of the window. I did not check whether this happens without my change, and noted it as a follow-up. | 406575 | 35a5ac2b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The strip's Back leaves the focus on the page's body   Seen in the scene `plans` at 390: press DEM-PL-2, steps e, f and h, then the strip's Back. The top is shown again in one press, but nothing holds the focus. The strip, with the pressed button, is gone, and `moved` in `src/Salon.UI/wwwroot/detail.js` does nothing because the column was closed before and after. A keyboard or screen reader user at a narrow width starts again from the top of the page; the column's Back does restore the focus (seen on "Details"). `SAL-PL-87d` already teaches `detail.js` about the strip's Back and could put the focus on the plane there. - follow-up: DEM-PL-2's label is cut at the left edge at 390   The implement step asked whether this comes from its change. It does not come from the strip or from going back: the label of DEM-PL-2 already runs past the left edge of the window on the first load of `/plane` in the scene `plans` at 390, before any press. - unverified: Links, shared links and zooming out not tried in a browser   I read these in `Plane.razor` and all call `SelectInPlace`. Pressing a link and stepping out by zoom are held by `PhonePlaneTests` and `PlaneStepOutTests`. My one try at pressing a link with `look` matched eight links and did not run. A press on shared links and on a mark of another scene has no test of its own on a narrow window. | 235448 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,115 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 56, `list_files` 1, `build` 3, `test` 7, `report` 1, `look` 4, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 22, `build` 1, `search_files` 8, `look` 8, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166071, 168216
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: The strip's Back leaves the focus on the page's body   Seen in the scene `plans` at 390: press DEM-PL-2, steps e, f and h, then the strip's Back. The top is shown again in one press, but nothing holds the focus. The strip, with the pressed button, is gone, and `moved` in `src/Salon.UI/wwwroot/detail.js` does nothing because the column was closed before and after. A keyboard or screen reader user at a narrow width starts again from the top of the page; the column's Back does restore the focus (seen on "Details"). `SAL-PL-87d` already teaches `detail.js` about the strip's Back and could put the focus on the plane there. - follow-up: DEM-PL-2's label is cut at the left edge at 390   The implement step asked whether this comes from its change. It does not come from the strip or from going back: the label of DEM-PL-2 already runs past the left edge of the window on the first load of `/plane` in the scene `plans` at 390, before any press. - unverified: Links, shared links and zooming out not tried in a browser   I read these in `Plane.razor` and all call `SelectInPlace`. Pressing a link and stepping out by zoom are held by `PhonePlaneTests` and `PlaneStepOutTests`. My one try at pressing a link with `look` matched eight links and did not run. A press on shared links and on a mark of another scene has no test of its own on a narrow window."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/World/WorldFrame.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`
- `tests/Salon.UI.Tests/PhonePlaneTests.cs`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
- `tests/Salon.UI.Tests/PlaneStepOutTests.cs`
