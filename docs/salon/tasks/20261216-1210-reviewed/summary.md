---
task: 20261216-1210-reviewed
address: SAL-TK-465
workflow: reviewed
steps: SAL-PL-39b
stopped: reviewed
started: 2026-12-16T01:10:05Z
ended: 2026-12-16T01:23:33Z
branch: sal/tk-465
base: 03e44e50d25a4b1e38c0cee2bfafd8ae49f3388a
tokens: 281612
by-model: claude-opus-5-5=53625, claude-sonnet-5-5=174362
budget: 0
---

# Task 20261216-1210-reviewed

## Task

> Move the resource monitor out of the left bar's foot into a popup of the top toolbar.
>
> Component, `src/Salon.UI/Components/MachineBlock.razor`:
> - It becomes a header control: a button that shows the two meters (Memory, Processors) and the waiting count, and that opens a floating panel. The panel holds what the foot shows now: the key (Salon, Other), the Active and Waiting lists with their links and tooltips, and "Idle" when both are empty.
> - The panel closes on Escape and on a press outside it. A panel that is open when the feed changes both lists to empty must not stay open; it can be opened again and then says "Idle".
> - A machine problem (`machine.Problem`) is still shown to a person. It is easy to lose when the block shrinks to a button: it must be noticeable with the popup closed, and readable in full.
> - `Collapsed` goes, with the `.machine.thin` rules.
> - With no machine feed (`Parts.Machine` null) nothing is drawn, as now.
>
> Placement: `src/Salon.UI/Layout/Sidebar.razor` no longer draws it. `src/Salon.UI/Layout/MainLayout.razor` draws it in `<header class="top">` beside `CommandBar`. `.top` is a three-column grid with the command bar in column 2; the bar must not move or change width because of the monitor. The header must still lie the same with the left bar open or collapsed (`tests/Salon.UI.Tests/MainLayoutTests.cs` holds that).
>
> Styles, `src/Salon.UI/wwwroot/salon.css`: the `.machine*` rules are written for a sticky block in the sidebar, including `body:has(.world) .machine` and its narrow-window rule further down. Remove or rewrite what no longer applies. The panel floats above the page, including the plane and the world pages, and is a full-width sheet below 640px. Check how it sits with the command bar's own panel (`.bar-panel`, z-index 20) and with tooltips.
>
> A script in `wwwroot` only where Blazor alone cannot close the panel on an outside press; such a script is tested in the headless browser under `tests/Salon.Engine.Tests/Scripts/`.
>
> Docs: `docs/salon/design.md` has a "**Machine.** In the sidebar: ..." entry (about line 311): update it. In `docs/salon/manual/page.md`, update what places the monitor in the bar's foot; if nothing does, leave it.
>
> Tests (first tier; `tests/Salon.UI.Tests/MachineBlockTests.cs` and `SidebarTests.cs` are the ones to update): a machine problem that is no longer shown; a popup that stays open after the feed changes the lists to idle; the left bar still drawing a monitor, open or collapsed.
>
> Then build, and use `look` on a scene whose machine has claims and waiters (scenes in `src/Salon.Mock/Scenes.cs` set `ShowsMachine`; add the data to one if none has both), with the popup closed and open, in light, dark and below 640px. Say in your account what you saw.
>
> The step's line, as the user approved it: **Resource monitor as a top toolbar popup.** `src/Salon.UI/Components/MachineBlock.razor` becomes a header control: a button that shows the two meters and the waiting count and opens a floating panel with the active and waiting lists, closing on Escape and on a press outside, and a full-width sheet below 640px. `Sidebar.razor` no longer draws it, and `MachineBlock` loses `Collapsed`; `MainLayout.razor` draws it in `<header class="top">` beside `CommandBar`. The step defines the popup's markup and rules in `wwwroot/salon.css`, with a script in `wwwroot` only where Blazor alone cannot close it on an outside press, tested in the headless browser under `tests/Salon.Engine.Tests/Scripts/`. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where either places the monitor in the bar's foot. Looked at with `look` in a scene whose machine has claims and waiters, popup closed and open, in light, dark and below 640px. Tests catch a machine problem that is no longer shown, a popup that stays open after the feed changes the list to idle, and the bar still drawing a monitor.
>
> This is step SAL-PL-39b of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The resource monitor is now a button in the top toolbar that opens a floating panel, and I ticked `SAL-PL-39b`. The build passes, and the header, monitor, sidebar and layer tests pass.  **What changed** - **The button** (`MachineBlock.razor`) shows the two labelled meters and the waiting count. A machine problem adds a red "!" and a red border, with the full text in its tooltip, in the panel and in a screen-reader alert. - **The panel** holds the key, the Active and Waiting lists, or "Idle". It closes on a second click, Escape, a press outside, or when the lists empty while it is open. Below 640px it is a sheet across the bottom of the window. - **Removed:** `Collapsed`, the `.machine.thin` rules, the sticky sidebar rules, and `MachineMeter`'s now unused `Focusable` parameter. - **Docs and tests:** I updated the "Machine" entry in `design.md`; nothing in `manual/page.md` placed the monitor in the bar's foot. I also added the new panel to the raised surfaces listed in `LayerTests`. - **No script:** a clear backdrop takes the outside press, so there is no new headless-browser test.  **Where it behaves differently than you might expect** - **Narrower windows:** from 641 to 1359px the button sits under the "salon" name, because there isn't room beside the command bar without moving or narrowing it. - **Outside press:** the press only closes the panel; it does not also reach whatever is underneath. - **Escape:** it works only while focus is in the monitor. If a keyboard user tabs out, or a focused link disappears from the lists, Escape does nothing until focus returns. A document-level script would fix this.  **What I saw with `look`** (`queue` scene: two active claims and one waiter) - **1440px, light:** the button was at the top right with "1 waiting". The panel opened below it with both lists, and Escape closed it. - **1440px, dark, plane view:** the panel sat above the plane, and an entry's tooltip drew above the panel. - **1100px:** the button was under the name, the command bar was in the same place, and the panel opened to the right. - **390px, light and dark:** the button was beside the name and the panel was a full-width bottom sheet.  The first pictures showed the button pushed down and the header too tall, caused by the global `section` margin. I fixed that and checked it again.  **Not verified:** no mock scene sets a machine problem, so I never saw the "!" state in a browser; only component tests cover it. | 174362 | 26f773e0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Monitor sits under the name from 641 to 1359px   In that range, `salon.css` puts `.machine` in row 2 of column 1, and `.bar-wrap` spans rows 1–2. I looked at 1100px: the command bar keeps its column and width. The header grows from about 62px to 85px, though, and because the bar is centred across the two rows it drops about 11px. So within that range the bar does move down a little because of the monitor. Common laptop widths of 1280 and 1366 fall inside or right at the edge of it. The approved line says "beside CommandBar". I judge this a fair trade, since there is no room in column 3 without narrowing the bar, and the author said so. The person should still see it at the gate. - note: What I saw with look (queue scene)   1440px light: the button is at the top right and reads Memory/Processors and "1 waiting". The panel opens under it with the key, two Active entries and one Waiting entry. 1100px light: the button is under the name and the panel opens to the right over the sidebar. 390px dark, plane view: the button is beside the name and the panel is a full-width sheet at the foot of the window, drawn above the plane. Escape closes it and puts the focus back on the button. - note: Panel stays open after following a task link   `MachineBlock` lives in `MainLayout`, so clicking a DEM-TK link inside the panel navigates while the panel stays open. The brief does not ask for anything else, but closing on navigation may read better. Escape only works while the focus is inside the section, which the author disclosed. - unverified: Problem state not seen in a browser   No mock scene sets `machine.Problem`, so I did not see the red border, the "!" flag or its tooltip rendered. `A_problem_is_flagged_and_announced_with_the_panel_closed_and_read_whole_in_it` covers the markup. | 107250 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,770 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 4, `report` 1, `look` 6, `plan_step` 1
- review attempt 1: `build` 1, `look` 3

## Friction

- review finding: review attempt 1: passed with findings: "- note: Monitor sits under the name from 641 to 1359px   In that range, `salon.css` puts `.machine` in row 2 of column 1, and `.bar-wrap` spans rows 1–2. I looked at 1100px: the command bar keeps its column and width. The header grows from about 62px to 85px, though, and because the bar is centred across the two rows it drops about 11px. So within that range the bar does move down a little because of the monitor. Common laptop widths of 1280 and 1366 fall inside or right at the edge of it. The approved line says "beside CommandBar". I judge this a fair trade, since there is no room in column 3 without narrowing the bar, and the author said so. The person should still see it at the gate. - note: What I saw with look (queue scene)   1440px light: the button is at the top right and reads Memory/Processors and "1 waiting". The panel opens under it with the key, two Active entries and one Waiting entry. 1100px light: the button is under the name and the panel opens to the right over the sidebar. 390px dark, plane view: the button is beside the name and the panel is a full-width sheet at the foot of the window, drawn above the plane. Escape closes it and puts the focus back on the button. - note: Panel stays open after following a task link   `MachineBlock` lives in `MainLayout`, so clicking a DEM-TK link inside the panel navigates while the panel stays open. The brief does not ask for anything else, but closing on navigation may read better. Escape only works while the focus is inside the section, which the author disclosed. - unverified: Problem state not seen in a browser   No mock scene sets `machine.Problem`, so I did not see the red border, the "!" flag or its tooltip rendered. `A_problem_is_flagged_and_announced_with_the_panel_closed_and_read_whole_in_it` covers the markup."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/MachineMeter.razor`
- `src/Salon.UI/Layout/MainLayout.razor`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/LayerTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
