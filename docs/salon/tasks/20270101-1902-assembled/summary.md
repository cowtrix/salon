---
task: 20270101-1902-assembled
address: SAL-TK-1284
workflow: assembled
stopped: gate
started: 2027-01-01T08:02:21Z
ended: 2027-01-01T08:37:46Z
branch: sal/tk-1284
base: 0f2c3bb63d8ec87e29d3eed2eef1d5ca7560f8f5
tokens: 442472
by-model: claude-opus-5-6=109644, claude-sonnet-5-6=223184
budget: 0
---

# Task 20270101-1902-assembled

## Task

> The tabs of a Desk's column and of a Specialist's column must no longer appear and disappear. The person said of the Desk's column: "Merge queue is not visible as a tab for some reason, when empty? Poor design. A tab shouldn't just appear and disappear magically." Today a tab whose count is 0 is left out, by a rule in the style guide. That rule is what changes.
>
> **Settled for the Desk's column** (`src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.Desk`)
> - All six tabs are always drawn, in today's order: Waiting on you, Tasks, Merge queue, Plans, Notes, Commits. Each carries its count, 0 too. The `.Where(t => t.Count > 0)` on the `tabs` list is what drops them.
> - "Waiting on you" has the css `count waiting-on-you` only while its count is above 0. At 0 it is a plain `count`.
> - The panel of an empty tab holds one plain line (`<p class="muted">`) and nothing more: no empty list, no explanation. The house form is "No <things> yet." or "Nothing <done> yet.". Drop "yet" where the list comes and goes, as in "Nothing waits on you." and "Nothing waits to merge.". The line must be true: a task or plan that waits on the person is listed only under "Waiting on you", so Tasks and Plans may be empty while one is under way, and "No plans under way." would then be false.
> - Which tab is shown: the one on show while the Desk stays in view (`_shown`), else the one the person chose (`_tabs`), else the first tab with entries, else the first tab. A tab on show, chosen or not, stays when it empties.
> - What could not be read is not drawn as 0 or as empty. This covers notes with a `Problem`, queues with a `QueueProblem` and nothing read before, and notes or commits the feed gives as null. The tab stays, without a count, and its panel has one line that says the thing is not read or not available. The reason stays in the banner above the tabs, where it is today, and is not repeated in the panel. Queues that were read before a failure keep their last count and list, as now.
> - A merge queue of one is still not drawn and not counted.
>
> **Settled for a Specialist's column** (`src/Salon.UI/World/SpecialistColumn.razor`, with the bodies in `SpecialistPanel.razor` and `SpecialistListeners.razor` beside it)
> - Status, Work, Notes and Listeners are always drawn, in that order. Status has no count and stays the default. The others carry their count, 0 too, and an empty one has one plain line, as above.
> - Notes with a `NotesProblem`, and listeners that are not read yet or cannot be read (`_heard`), have the tab without a count and a line in the panel that says so. The reason stays above the tabs.
> - A chosen tab stays chosen when it empties, and a kept Listeners tab is shown at once while its listeners are being read.
> - Only where the host offers no Specialist commands at all (`Parts.Specialists` is null) is Listeners left out: that does not change while the page is up, so nothing comes or goes.
> - `SpecialistListeners.razor` has a comment and a condition at its top that count on unread listeners having no tab. What a move said must still be drawn once, and not twice, when the listeners can no longer be read.
> - Within Work, a heading for plans or tasks is still left out where there are none of that kind.
>
> `TabStrip.razor` needs no change: it draws the tabs it is given, and its arrow keys go round all of them, empty ones too.
>
> **Tests.** In `tests/Salon.UI.Tests/WorldColumnTests.cs`, class `DeskTabsTests` has the helpers (`Desk`, `Choose`, `Chosen`, `Tabs`, `Show`, `Held`, `NotesFeed`) and the scenes `busy-desk` and `merge-queue`. These hold the old behaviour; change each to the new one and rename it:
> - `A_plan_that_finishes_leaves_the_tab_and_the_tab_goes_with_the_last_and_the_first_tab_is_shown` (in the class above `DeskTabsTests`)
> - `A_tab_with_no_entries_is_not_drawn_and_when_the_chosen_one_goes_the_first_is_shown_and_stays`
> - the list of tabs in `A_problem_of_the_desk_and_a_failed_read_of_the_notes_or_the_queues_are_drawn_outside_the_panel_whichever_tab_is_chosen`
>
> In `tests/Salon.UI.Tests/SpecialistTests.cs` (helpers `Scene`, `Column`, `TabsOf`, `Chosen`, `Choose`, `Panel`):
> - `Each_tab_but_status_has_its_count_and_one_with_nothing_in_it_is_not_drawn`
> - `A_kept_listeners_tab_is_returned_to_once_the_listeners_are_read`
> - `Listeners_that_cannot_be_read_have_no_tab_and_are_told_of_after_a_failed_turn`
> - `A_chosen_tab_that_goes_gives_way_to_status`
>
> `Each_repositorys_desk_has_its_own_plans_and_its_own_chosen_tab` and `A_wait_that_arrives_leaves_the_shown_tab_open_and_is_the_default_on_coming_back` should still hold. Cover what is new: a Desk with nothing at all shows all six tabs and the first one's line; an unread thing never shows 0; the mark on "Waiting on you" goes at 0.
>
> **Documents.** Rewrite the rule where it stands, as the rule that holds now and not as a history of it:
> - `docs/salon/styles/layout.md`: the bullets on the tabs of a Desk's column ("a tab with none is left out. With none at all there are no tabs", "Where it goes, the first tab is shown", and that the first tab is shown where nothing has been chosen) and of a Specialist's column ("a tab with none is left out. Listeners is also left out where the listeners cannot be read"). Say the principle once: a tab never comes or goes by what it holds.
> - `docs/salon/manual/page.md`: "A Desk's column" and its bullets on the merge queue and Notes ("is drawn only where there is an entry", "has no tab"), and, in the paragraph "A Specialist is a child of its repository's Desk", "A tab with nothing in it is left out." Search the page for other sentences that say so.
>
> **Done when**
> - The tests pass and both documents agree with the page.
> - You have looked at a Desk with empty tabs and a Specialist with empty tabs, in light and dark, at a window 414 px and 390 px wide and at a desktop width. The strip may wrap onto a second line; the page must not scroll sideways, and no label may be cut.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The tabs in a Desk's column and a Specialist's column no longer come and go. The build passed, and the selected Desk and Specialist tests passed (117 UI tests and 1 engine test). I didn't run the process-tier tests, as nothing that starts git, salon or a server changed.  **What you'll see** - **Desk:** all six tabs are always drawn, each with its count, 0 included. The "Waiting on you" mark shows only above 0. - **Specialist:** Status, Work, Notes and Listeners are always drawn. Listeners is left out only where the host offers no Specialist commands. - **Empty tabs:** each shows one line, such as "Nothing waits on you.", "Nothing waits to merge." or "No listeners.". Listeners' action buttons stay under that last line. - **Unread content:** the tab has no count and the panel says it isn't read or available. - **Documents:** the style guide and the manual now state the new rule.  **Choices beyond the task** - A **missing repository's Desk** now shows its tabs with no counts and "not available" lines, rather than no tabs at all. I replaced `A_desk_with_no_list_draws_neither_tabs_nor_a_panel`, which the task didn't list, because it tested the old behaviour. - Where a task or plan is listed under "Waiting on you", an empty Tasks or Plans tab says **"No other … under way."**, so the line stays true.  **What I looked at** I looked at both columns in light and dark, at 390 px, 414 px and 1440 px. In the pictures I saw no sideways scroll and no cut labels. The Desk's six tabs wrap onto a second line even at desktop width, which the task allows.  **Not verified** The mock gives that Desk no notes or commits, so I didn't see "No notes yet." or "No commits yet." on a Desk. The test only checks that those panels hold a line, not its wording. "No listeners." is covered by a test but I didn't see it in a picture. | 223184 | c453676b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A Desk's empty Notes and Commits lines not seen drawn   In the two Desk scenes I opened (quiet-task, merge-queue) the feed gives notes and commits as null, so the pictures show those tabs without a count, and "Commits not available." The lines "No notes yet." and "No commits yet." in WorldColumn.razor are read in the code only. The new test checks that each panel holds one non-empty muted line, not which one. To see them, open the Desk of a repository that has no Desk notes: the Notes tab should read "Notes 0" and its panel "No notes yet.". - follow-up: IWorldFeed comments say null means none to show   src/Salon.UI/IWorldFeed.cs:603 and :612 describe a null from Notes and CommitHistory as "Null where there are none to show". The Desk's column now draws null as "not available" and an empty list as none, and DeskFeed already gives null only for a missing repository or something not yet read. The two comments should say that null is what is not read or not available, so that another feed does not return null for an empty list. | 219288 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,071 tests passed

## Tool calls

- implement attempt 1: `read_file` 36, `search_files` 26, `list_files` 1, `build` 1, `test` 2, `look` 13
- review attempt 1: `read_file` 17, `build` 1, `search_files` 13, `look` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 13 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: A Desk's empty Notes and Commits lines not seen drawn   In the two Desk scenes I opened (quiet-task, merge-queue) the feed gives notes and commits as null, so the pictures show those tabs without a count, and "Commits not available." The lines "No notes yet." and "No commits yet." in WorldColumn.razor are read in the code only. The new test checks that each panel holds one non-empty muted line, not which one. To see them, open the Desk of a repository that has no Desk notes: the Notes tab should read "Notes 0" and its panel "No notes yet.". - follow-up: IWorldFeed comments say null means none to show   src/Salon.UI/IWorldFeed.cs:603 and :612 describe a null from Notes and CommitHistory as "Null where there are none to show". The Desk's column now draws null as "not available" and an empty list as none, and DeskFeed already gives null only for a missing repository or something not yet read. The two comments should say that null is what is not read or not available, so that another feed does not return null for an empty list."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
