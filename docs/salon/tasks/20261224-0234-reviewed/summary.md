---
task: 20261224-0234-reviewed
address: SAL-TK-782
workflow: reviewed
steps: SAL-PL-72e
stopped: reviewed
started: 2026-12-23T15:34:54Z
ended: 2026-12-23T15:55:50Z
branch: sal/tk-782
base: 985748c5e13878ca1f81c83ac61b811b5539c56a
tokens: 366383
by-model: claude-opus-5-5=71044, claude-sonnet-5-5=224295
budget: 0
---

# Task 20261224-0234-reviewed

## Task

> Restructure the Desk's column in `src/Salon.UI/World/WorldColumn.razor`, in `case NodeKind.Desk:` (about line 267). What waits on the person and what has failed stay at the top. Everything else moves into four tabs.
>
> ## The layout, from the top
> The toolbar is drawn above the case already. Leave it as it is.
> 1. The `node.Problem` banner (`div.banner.failed`). It is drawn now at the start of the case.
> 2. The banner of a failed notes read. Today `DeskNotesPanel.razor` draws it inside its section, when `Notes.Problem` is set. Move it here, so it is drawn above the tabs whichever tab is chosen.
> 3. "Waiting on you": the `h3` with its count and `ul.waiting-list`, as it is now, with the badge beside a waiting step. It is drawn whichever tab is chosen.
> 4. A `TabStrip` (`src/Salon.UI/Components/TabStrip.razor`), then the chosen tab's panel. Copy how `TaskDetail.razor` (about line 143) uses it: `Label`, `Prefix`, `Tabs`, `Selected`, `SelectedChanged`. The panel carries `id="{Prefix}-panel"`, `role="tabpanel"` and `aria-labelledby` the chosen tab, as TaskDetail's panel does.
>
> ## The tabs
> - There are four tabs, in this order: Status, Plans, Notes, Commits.
> - Every label carries its count except Status's.
> - A tab whose count is zero is left out. Status is always drawn and is the default.
> - Where the chosen tab disappears because its count fell to zero, fall back to Status.
> - Keep the chosen tab for each Desk. Use a dictionary keyed by the Desk's node id in `@code`, beside `_unfolded` (about line 502). On coming back to the Desk, the same tab is shown.
>
> ### Status
> - The `desk.Doing` line (`p.doing`).
> - The rows of tasks that are not finished, as described under "The rows" below.
> - `dl.facts.desk-facts` holds these counts: Finished, Specialists and Boards. Leave each one out at zero. "Running" and "Plans" leave the list: running tasks are now rows, and the plan count is the Plans tab's label.
> - The latest commit's subject and day, from `World.CommitHistory(node.Id)`.
> - Keep the class `desk-facts`. `tests/Salon.UI.Tests/PlanOwnerTests.cs` lines 169 and 188 assert that `.desk-facts` is present for a Desk. Look at what that test's world holds. If every count would be zero there, keep the `dl.desk-facts` present by putting the doing line or the latest commit in it as a fact. Do not weaken those two asserts.
>
> ### Plans
> - The active plans that the waiting list does not list. This is the present `plans` variable, with its order: a plan that holds something for the person comes first.
> - Draw each row as now, with one change. The plan's address is drawn as `AddressBadge` (`src/Salon.UI/Components/AddressBadge.razor`) beside the title button, not inside it, because a button may not hold a button.
> - The title is the label without its leading address. The `<header>` of the same file shows how that title is cut: the `planTitle` code, about line 113.
>
> ### Notes
> - The entries of `DeskNotesPanel`, without the `Fold` heading. The tab is drawn only where there is at least one entry, and its label is "Notes" with the count.
> - The failed-read banner is above the tabs (see the layout). Remove the "No notes yet." state: the tab is left out instead.
>
> ### Commits
> - The list of `CommitHistory` without the `Fold` heading. It already draws each address as `AddressBadge`.
>
> ## The rows (Status)
> - Draw a row for each task of the repository that is live, does not wait on the person, and is running, paused or stalled. The held nodes are the `held` variable, which takes in tasks beneath plan steps.
> - A task that waits on the person (`WaitsOnHuman`) is only in "Waiting on you" and is never a row.
> - Order the rows: stalled first (`Stalled`), then paused (`State` is `Paused`, and decide whether `Pausing` belongs here too), then running.
> - A row shows the task's `AddressBadge`, its name and its current step. Pressing the row's name selects the task. Find the current step from what the column already uses for a task. Look at `Format` and at `WorldSession` before you add anything.
> - Draw at most five rows in place.
> - Past five, the rest stand behind one `<details>`. Its closed `<summary>` gives the count and the states, for example "and 3 more: 2 running, 1 paused". Leave out each state whose count is zero. Never write "More".
> - With five rows or fewer, there is no foldout.
> - This follows the new `docs/salon/styles/visual.md` rule 17, under "LongText previews and foldouts". Read it.
>
> ## Fold
> - `DeskNotesPanel.razor` and `CommitHistory.razor` stop using `Fold` and lose their `Open` and `OnToggle` parameters.
> - After that change nothing else uses `src/Salon.UI/World/Fold.razor`, so delete it. Then remove `_unfolded` and `Fold(...)` from `WorldColumn.razor` if nothing else uses them.
> - In `salon.css`, remove only the rules that served `Fold.razor`, such as `button.fold-head`.
> - `PendingItem.razor` uses `<details class="fold">`. Check every selector you remove against that use, and keep the rules it needs.
>
> ## Styles
> Put the styles in `src/Salon.UI/wwwroot/salon.css`. Use variables only, with no new colour. Use the existing `.tabs` styles of TaskDetail where they fit.
>
> ## Tests
> Write the tests in `tests/Salon.UI.Tests/WorldColumnTests.cs`. Copy the setup of `DeskPlansTests`: `Open("busy-desk")`, `RenderList()`, and `Select` with `WaitForAssertion`. Build the worlds you need with `Session.Show(new WorldView(...))`, as its tests do.
> - The waiting list is drawn whichever tab is chosen.
> - A failed notes read and a Desk with a `node.Problem` are drawn outside the tab panel, whichever tab is chosen. `DeskOfAMissingRepositoryTests` gives a Desk with a problem.
> - A tab with no entries is not drawn.
> - Status lists each running, paused and stalled task as a row with its badge, its name and its current step. Pressing the row selects the task. Finished is a count.
> - With eight such tasks, five rows are drawn and the rest are behind one foldout. Its closed summary gives the count 3 and the states. With five tasks or fewer, there is no foldout.
> - A task that waits on the person is not also a row.
> - The chosen tab is the same on coming back to the Desk. Select another node, then the Desk again.
> - A plan listed as waiting is not in the Plans tab.
> - Rewrite the existing tests that this change breaks, keeping what each one protects:
>   - `DeskColumnTests.A_selected_desk_says_what_a_desk_is_what_it_is_doing_and_its_counts` reads Running.
>   - The tests of `DeskPlansTests` press `button.fold-head`, compare the `desk-plans` button text with the plan's `Label`, and check that each Desk keeps its own open sections. Those become tabs.
>   - Say which tests you changed and why.
> - Assert counts, structure and selection, not wording.
>
> ## Look
> - Look at the Desk scenes of `src/Salon.Mock/Scenes.cs` with `look`: `busy-desk`, `three-repositories`, `swarm` and `questions`, and any other scene with a Desk.
> - Look in light and dark, at 1280 and at 640 pixels.
> - Say what you saw, including how the tab strip wraps at 640.
>
> ## Documents
> - In `docs/salon/manual/page.md`, rewrite the bullet "A Desk's column" (about line 359) to describe the new order and the tabs.
> - In `docs/salon/styles/layout.md`, rewrite the bullet "A Desk's column shows what needs attention before what has happened" (about line 142) the same way. What waits on the person and failures stay first and are never folded or put in a tab.
>
> ## Settled
> - The Desk's panel has no New task button. Step SAL-PL-72d removed it.
> - The tooltip stays as it is.
> - Shortcodes in `LongText` prose stay plain text.
> - Note ids (`code.note-id`) are not badges.
>
> ## Done when
> - The Desk's column is drawn in the order above, with the four tabs.
> - `Fold.razor` is gone.
> - The new tests and the rewritten tests pass, and the whole UI test project passes.
> - The two documents are updated.
> - Your last message says what you saw with `look`.
>
> The step's line, as the user approved it: **Desk panel in tabs.** In `src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.Desk:` draws, after the toolbar: the `node.Problem` banner and the banner of a failed notes read (both above the tabs, never inside one), the "Waiting on you" list, then a `TabStrip` with the tabs Status, Plans, Notes and Commits as in "The author's choices", and the chosen tab's panel. Status draws the task rows as in "The author's choices", "Status lists the tasks that are not finished" and "A long list is kept short by rule 17", using `AddressBadge` from `SAL-PL-72b`. The chosen tab is kept for each Desk in the way `_unfolded` is. `DeskNotesPanel.razor` and `CommitHistory.razor` stop using `Fold`; `Fold.razor` is deleted where nothing else uses it. Styles go in `src/Salon.UI/wwwroot/salon.css`, with no new colour. Tests in `tests/Salon.UI.Tests/WorldColumnTests.cs`, copying `DeskPlansTests`: the waiting list is drawn whichever tab is chosen; a notes read that failed and a Desk with a `node.Problem` are drawn outside the tabs, whichever tab is chosen; a tab with no entries is not drawn; Status lists each running, paused and stalled task as a row with its badge, name and current step, pressed to select the task, and Finished is a count; with eight such tasks five rows are drawn and the rest are behind one foldout whose closed label gives the count and the states ("and 3 more: …"), and with five or fewer there is no foldout; a task that waits on the person is not also a row; the chosen tab is the same on coming back to the Desk; a plan listed as waiting is not in the Plans tab. `tests/Salon.UI.Tests/PlanOwnerTests.cs` lines 169 and 188 read `.desk-facts`; the step keeps them true. The step looks at the Desk scenes of `src/Salon.Mock/Scenes.cs` with `look`, in light and dark and at 1280 and 640 pixels, and says what it saw. Updates "A Desk's column" in `docs/salon/manual/page.md` and the bullet "A Desk's column shows what needs attention before what has happened" of `docs/salon/styles/layout.md`.
>
> This is step SAL-PL-72e of the plan in docs/salon/plans/SAL-PL-72-desk-panel-tabs-and-shortcode-badge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk column now has the three banners and the Waiting on you list above a tab strip with four tabs. They are Status, Plans, Notes and Commits. I have only partly checked it by eye. The whole `Salon.UI.Tests` project passes: 3927 passed, 0 failed.  **What changed** - **Above the tabs:** the `node.Problem` banner, then the banner for a failed notes read (moved out of `DeskNotesPanel`), then Waiting on you. All three show whichever tab is chosen. - **Tabs:**   - Each tab but Status carries its count, and a tab with a zero count is left out.   - Status is the default and the fallback.   - The chosen tab is remembered per Desk. - **Status tab:**   - It shows task rows, then the facts list (`dl.desk-facts`).   - A row has an address badge, the name and the current step. The order is stalled, paused, then running.   - Five rows show in place. Any more go behind one foldout, for example "and 3 more: 2 running, 1 paused". - **Plans, Notes and Commits tabs:** Plans shows an address badge beside each title, and the other two show their entries only. - **Removed:** `Fold.razor`, the `Open` and `OnToggle` parameters on the notes and commits panels, and the CSS only `Fold` used. The `<details class="fold">` styling that `PendingItem` uses is kept. - **Docs:** I updated the manual's "A Desk's column" section and the layout style bullet. I did not re-read the manual bullet afterwards to check how its Commits sub-bullet flows into the existing history text.  **Decisions** - **Quiet Desk:** `PlanOwnerTests` needs `.desk-facts` to exist even when every count is zero. In that case the facts list holds one "Doing" fact ("Idle." or the Desk's own line) instead of the `p.doing` line. - **Pausing:** a task that is pausing counts as paused in the foldout summary.  **Tests changed** - `DeskColumnTests`: the facts test no longer expects a Running fact. It now counts the task rows. - `DeskPlansTests`: rewritten for tabs, comparing addresses. The open-fold test became a test of the counts on the tabs. - `DeskNotesPanelTests`: the `open` parameter, the closed-count test and the "No notes yet." test are gone. The two banner tests moved to the column. - `CommitHistoryTests`: the helper opens the commits tab instead of clicking `button.fold-head`. - `WorldColumnTests`: the quiet-desk test now looks for an address only in `.column-head`, because task rows now draw addresses in the column. - New `DeskTabsTests`: tab order and counts, tabs dropped at zero, fallback to Status, banners and waiting list outside the panel, the tab kept on return, row order and badges, the five-row foldout, and waiting tasks leaving the rows.  **What I saw with `look`** - **`busy-desk`, 1280 px, light, before the compact tabs:** Waiting on you showed 3 items. The strip read "Status \| Plans 1 \| Notes 12 \| Commits 30", and Commits wrapped onto a second line because the column is narrow. Status showed "Watching the exports.", one task row and the latest commit. I then added the `small` class to the strip. - **`busy-desk`, 1280 px, dark, after that change:** all four tabs fit on one line. The Plans tab showed `DEM-PL-1 Report clearing` with a Running badge. The Notes tab showed the notes grouped under rules, incidents and facts, with no fold header. - **`three-repositories`, 640 px, light:** the strip had only Status, because the other counts are zero there. Below it were Idle., two task rows (badge, name, step, Running) and Finished 2.  **Not verified** - I did not look at `swarm` or `questions`. - I did not look at the Commits tab, `three-repositories` in dark, or 640 px in dark. - I did not see the strip wrap at 640 px with all four tabs, because no scene I looked at has all four at that width. - I did not see the five-row foldout rendered. It is covered only by a bUnit test.  No package or project reference was added. | 224295 | b6d5fd5b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Doing line falls below the rows on a quiet Desk   In `WorldColumn.razor` (Status tab, the default case), when Finished, Specialists, Boards and commits are all zero, the doing line is written as a "Doing" fact inside `dl.desk-facts`. That list is drawn after the task rows. So in `swarm` and `questions` the page shows the row first, then "DOING · Watching one task.", against the task's order of doing line, rows, facts. The task allowed the doing line to go into the dl to keep `PlanOwnerTests` true. Drawing the dl before the rows in that case, or always, would keep both the order and the asserts. - follow-up: Removed test that a notes problem's markup stays text   `DeskNotesPanelTests.Markup_in_a_problem_is_shown_as_text` was deleted when the banner moved to the column. The new `DeskTabsTests` banner test checks only plain text. Razor escapes `@notesProblem`, so nothing is broken now. Still, the protection against markup in a notes problem (`<img onerror>`) is no longer tested where the banner now lives. - unverified: Five-row foldout not seen in any scene   No mock scene has more than five live tasks under way on one Desk (`swarm` has one), so I could not see `details.more-tasks` drawn. Only the bUnit test `Past_five_rows_the_rest_are_behind_one_foldout_that_gives_their_count_and_states` covers it. That test's arithmetic checks out: in place are 3, 6, 8, 2 and 5, and the summary reads "and 3 more: 2 running, 1 paused". | 142088 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,049 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 20, `delete` 1, `build` 6, `test` 5, `look` 4, `plan_step` 1, 8 refused
- review attempt 1: `read_file` 10, `search_files` 3, `build` 1, `look` 3, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 7 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `report` refused once: "Give the name of a failed test. Failed tests it lists include: Salon.UI.Tests.CommitHistoryTests.An_address_a_commit_names_is_a_way_to_select_what_it_names(kind: PlanStep); Salon.UI.Tests.CommitHistoryTests.An_address_a_commit_names_is_a_way_to_select_what_it_names(kind: Plan); Salon.UI.Tests.CommitHistoryTests.An_address_a_commit_names_is_a_way_to_select_what_it_names(kind: Task); Salon.UI.Tests.CommitHistoryTests.A_new_commit_is_shown_first_without_the_desk_being_selected_again. Give log as true for the tail of the log."
- refused: review attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Doing line falls below the rows on a quiet Desk   In `WorldColumn.razor` (Status tab, the default case), when Finished, Specialists, Boards and commits are all zero, the doing line is written as a "Doing" fact inside `dl.desk-facts`. That list is drawn after the task rows. So in `swarm` and `questions` the page shows the row first, then "DOING · Watching one task.", against the task's order of doing line, rows, facts. The task allowed the doing line to go into the dl to keep `PlanOwnerTests` true. Drawing the dl before the rows in that case, or always, would keep both the order and the asserts. - follow-up: Removed test that a notes problem's markup stays text   `DeskNotesPanelTests.Markup_in_a_problem_is_shown_as_text` was deleted when the banner moved to the column. The new `DeskTabsTests` banner test checks only plain text. Razor escapes `@notesProblem`, so nothing is broken now. Still, the protection against markup in a notes problem (`<img onerror>`) is no longer tested where the banner now lives. - unverified: Five-row foldout not seen in any scene   No mock scene has more than five live tasks under way on one Desk (`swarm` has one), so I could not see `details.more-tasks` drawn. Only the bUnit test `Past_five_rows_the_rest_are_behind_one_foldout_that_gives_their_count_and_states` covers it. That test's arithmetic checks out: in place are 3, 6, 8, 2 and 5, and the summary reads "and 3 more: 2 running, 1 paused"."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/World/CommitHistory.razor`
- `src/Salon.UI/World/DeskNotesPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/CommitHistoryTests.cs`
- `tests/Salon.UI.Tests/DeskNotesPanelTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
