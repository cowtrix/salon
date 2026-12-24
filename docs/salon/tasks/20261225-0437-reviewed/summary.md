---
task: 20261225-0437-reviewed
address: SAL-TK-845
workflow: reviewed
steps: SAL-PL-82b
stopped: reviewed
started: 2026-12-24T17:37:54Z
ended: 2026-12-24T18:18:26Z
branch: sal/tk-845
base: ab254805f99f629d1e2a2af97645bb30a93edb19
tokens: 840338
by-model: claude-opus-5-6=233530, claude-sonnet-5-6=373278
budget: 0
---

# Task 20261225-0437-reviewed

## Task

> **What is wanted.** The body of a Specialist's column, below what needs the person, is in four tabs: Status, Work, Notes and Listeners. The step's line is the measure. This brief adds where to start, what is settled and what is easy to get wrong. The code was read for it; nothing was built, run or looked at on the page.
>
> **Read first**
> - `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`, heading "The author's choices": the paragraphs "Above the tabs" and "Tabs", the second table, and "Scenes". These are settled.
> - `docs/salon/styles/layout.md`, "The right-hand column": what it says of a Desk's tabs is the pattern.
> - `docs/salon/styles/visual.md`, rules 16, 17 and 18.
>
> **Where to start** (a start, not a limit on where to look)
> - `src/Salon.UI/World/WorldColumn.razor`: `case NodeKind.Specialist` draws `SpecialistColumn`, keyed by the node. The Desk's case just above it is the pattern: its list of tabs, the fall back to `status`, `TabStrip`, and the `tab-panel` with its `id` and `aria-labelledby`. `_tabs` keeps the chosen tab by node id. `CountedTab` is private there. `TaskRows` with `RowsInPlace` is the pattern for "and N more".
> - `src/Salon.UI/World/SpecialistColumn.razor`: everything above `<SpecialistPanel` stays above the tabs, in its order.
> - `src/Salon.UI/World/SpecialistPanel.razor`: the facts, spending, plans, tasks, reasons and notes, now one after the other, to be divided among Status, Work and Notes.
> - `src/Salon.UI/World/SpecialistListeners.razor`: reads the listeners itself (`LoadAsync`), when first drawn and when `Moved` changes.
> - `src/Salon.UI/Components/TabStrip.razor`, and `src/Salon.UI/Components/LongText.razor`: `IsShort` decides what is shown where it stands; the rest opens in a dialog.
> - `src/Salon.Mock/Scenes.cs`, `Specialists`: Exports has two short notes and two reasons. The scene needs a long note and eight reasons.
> - `src/Salon.Mock/MockWorld.Specialists.cs`, `Draw`: after an act it rewrites the picture's phase and Why, but not the Specialist's node, from which the pill is drawn. `AddSpecialist` in `src/Salon.Mock/MockWorld.cs` shows how the node is made, with `WorldView.SpecialistNode`, and that whether it may be talked to is kept beside it in `_talkable`.
>
> **Easy to get wrong**
> - `SpecialistColumn` is made anew for each node, so a choice kept inside it is lost when another node is selected. `WorldColumn` keeps it.
> - The count of the Listeners tab must be known while another tab is open, but today the listeners are read only by the part that would then not be drawn. They must still be read again after an act in the toolbar and after a move on a listener.
> - The listeners are read after the first drawing. A Specialist whose kept tab is Listeners must come back to it once they are read: falling back to Status meanwhile must not overwrite the kept choice.
> - The Listeners tab is left out only where the listeners cannot be read. Why they cannot be read must still be said, above the tabs, and only once where the column says the same already. Where they can be read but not changed (`ListenerView.Unable`), the tab stays and says why, as now.
> - Work has one count, plans and tasks together. Inside it, a kind that has none is left out. "No plan holds it.", "None delegated." and "No notes yet." go.
> - Notes that cannot be read are told of above the tabs already (`NotesProblem`); there is then no Notes tab.
> - The control for more reasons says how many more there are, and never stands under a title alone.
>
> **Not in this step.** The listener forms stay drawn as they are, with their fields and buttons. Opening them on request, and a local listener in the scene, are step c. The toolbar and its acts are done.
>
> **Tests.** Copy `tests/Salon.UI.Tests/SpecialistTests.cs`: its `Scene()` helper, and `World` registered as `ISpecialistCommands` where listeners are needed. `tests/Salon.UI.Tests/WorldColumnTests.cs` has the Desk's tests to follow: `The_tabs_are_in_order_and_each_but_the_first_has_its_count`, `A_tab_with_no_entries_is_not_drawn_and_a_chosen_one_that_goes_falls_back_to_status`, `The_chosen_tab_is_the_same_on_coming_back_to_the_desk` and `Past_five_rows_the_rest_are_behind_one_foldout_that_gives_their_count_and_states`. Two tests in `SpecialistTests.cs` read the whole column's text. `The_column_shows_a_specialists_goal_spending_...` must look in the right tab for each item. `One_specialists_column_and_conversation_never_hold_what_belongs_to_another` must look in every tab, or it stops catching a leak behind a closed one.
>
> **Documents.** `layout.md`, "The right-hand column": the sentence that lists what is below in a Specialist's column. `docs/salon/manual/page.md`: the item "A Specialist is a child of its repository's Desk", which lists what the body shows and what the scene `specialists` has, and any line under "A Specialist is operated from its column" that the tabs change. Other plans change these two files and `salon.css` too: where a merge meets, keep both sides.
>
> **How to tell it is done**
> - Each item of the second table is in its place, and nothing that the column showed is lost except what the table drops.
> - A test fails for each fault that the step's line names.
> - In `specialist-operations`, pausing and resuming Quiet changes the pill beside its name together with the banner.
> - The build and the tests pass.
> - The scenes `specialists`, `specialist-states`, `specialist-operations`, `specialist-asks` and `specialist-failed` were looked at, at 390 and 1280 pixels wide, and the account says what was seen or that it could not be looked at.
>
> The step's line, as the user approved it: **Specialist body in tabs.** `SpecialistColumn.razor` draws the tabs Status, Work, Notes and Listeners with `Components/TabStrip.razor`, as `WorldColumn.razor` draws the Desk's, with the items the second table of "The author's choices" gives each. `WorldColumn.razor` keeps the chosen tab for each Specialist, as it keeps the Desk's, so that the choice is still there after another node was selected. A goal, a progress or a note longer than a few lines is shown with `Components/LongText.razor`. Why it will take a turn keeps up to five reasons in place; where there are more, a control that says how many more there are shows the rest, as the Desk's tasks under way do under "The right-hand column" of `docs/salon/styles/layout.md`. Spending shows what the Specialist spent of its cap, and the repository's line under it. The listeners are drawn in their tab as `SAL-PL-82a` left them, except that `SpecialistListeners.razor` changes as far as the tab's count and leaving the tab out need. The step keeps rules 16, 17 and 18 of `docs/salon/styles/visual.md`: no part is folded under a title alone. The scene `specialists` gains a long note and eight reasons for a turn. In the mock, the pill beside a Specialist's name follows an act such as Pause, as the banner does. "The right-hand column" of `layout.md` and the lines of `page.md` on what the column shows name the tabs. Tests copy `tests/Salon.UI.Tests/SpecialistTests.cs` and catch an item lost or in the wrong tab, a reason past the fifth that cannot be reached, an empty tab drawn, a chosen tab carried to another Specialist or left on a tab that is gone, and a chosen tab lost when another node is selected and the Specialist is selected again.
>
> This is step SAL-PL-82b of the plan in docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Specialist column body is now in four tabs: Status, Work, Notes and Listeners. `SAL-PL-82b` is ticked. All 4,020 UI tests passed on the final code; the check step runs the rest of the tests.  **What changed** - A tab with nothing in it is left out, and each Specialist keeps its chosen tab. - Long goals, progress and notes open whole, and reasons past the fifth sit behind "and N more". - If listeners can't be read, the column says so above the tabs. - The `specialists` scene has a long note and eight reasons. - In the mock, the pill beside the name now follows Pause and Resume. - Tests, `layout.md` and `page.md` are updated, and all changed files are ones the plan lists.  **Choices to check** - The listeners component stays loaded under every tab, so its count is known and text typed in its forms survives switching tabs. - The tabs now carry the counts, so the "Listeners" and "Notes" headings are gone, along with the "none yet" lines. - The two spending lines sat side by side when the numbers were short, so I stacked them. - A Specialist with no goal, progress or spending, such as `Broken` in `specialist-states`, shows an empty Status tab, because Status is always drawn. - In the mock, a paused Specialist with running work reads "Paused" rather than "Pausing".  **What I saw on screen** I looked at all five scenes at 390 and 1280 px, though not every Specialist or tab at both widths: - At 390 px I did not view the Work tab, the long note or the opened reasons. - I did not open the long note's dialog in the browser; a test covers it. - I took pictures of `Dormant` and `Retired` but did not open them. - I did not check dark mode. | 295599 | 9e78007f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Listeners-unread banner is not where the documents say   `docs/salon/styles/layout.md` ("The right-hand column") and `docs/salon/manual/page.md` ("Above the body, in order") were both changed here to say that listeners that cannot be read are told of after why it cannot run and after a failed turn, just before the difference. `src/Salon.UI/World/SpecialistColumn.razor` draws that banner (`_heard.Problem`) directly after `_problem`, so it stands before the `Picture.Why` banner, the definition's problems, `NotesProblem` and the failed turn. With a failed turn or a Specialist that cannot run, the column shows the opposite order to both documents. It also puts a lesser fault above the two that "The author's choices" ranks first. Move the `_heard.Problem` block below the `Picture.Problem` (failed turn) block and above the `_drawn` comparison, keeping the `unheard != _problem` condition. The documents then need no change. - follow-up: An older listener read can overwrite a newer count   `LoadAsync` in `src/Salon.UI/World/SpecialistListeners.razor` has no guard for overlapping reads, unlike `ReadAsync` in `SpecialistColumn.razor`, which drops a read that a later one has overtaken (`_reads`). A toolbar act made while a read is still going starts a second one. If the first finishes last, the old listeners stay. This was so before the change, but the tab's count and whether the tab is drawn now depend on it. Step SAL-PL-82c changes this file and could add the same guard. - follow-up: Broken in specialist-states opens on an empty Status tab   Seen at 390 pixels: under the banner, `Broken` shows the tabs Status and Listeners 3, and nothing at all under Status, because its picture has no goal, progress, last turn or spending. The plan says Status is always drawn, so this follows the plan. The person will meet it at the gate SAL-PL-82d. Giving the scene's `Broken` a goal and progress would show the usual case. - unverified: Not seen: dark mode, a real server, unread listeners   The pages were looked at only in the mock and in light mode. No scene has listeners that cannot be read, so that banner's place was read from the code and not seen. How the Listeners tab appears when a real server is slow to read the listeners was not seen either; `A_kept_listeners_tab_is_returned_to_once_the_listeners_are_read` covers it with a held read. | 283356 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The change description and report are in, so I'm writing the final account now.  The Specialist column body is now in four tabs: Status, Work, Notes and Listeners. `SAL-PL-82b` is ticked. The build passes and all 4,022 UI tests pass; the check step runs the other projects' tests.  **What changed** - A tab with nothing in it is left out, and each Specialist keeps its chosen tab, including while you look at other nodes. - Long goals, progress and notes open whole, and reasons past the fifth sit behind "and N more". - The `specialists` scene has a long note and eight reasons for a turn. - In the mock, the pill beside the name now follows Pause and Resume. - Tests, `layout.md` and `page.md` are updated, and all changed files are ones the plan lists.  **Fixed after review** - **Unread listeners:** the banner now comes after a failed turn and just before the difference, as `layout.md` and `page.md` say. - **Stale count:** I also fixed the review's follow-up, since the tab's count depends on it. A slow, older read of the listeners can no longer overwrite a newer one. The new test for it fails without the fix.  **Choices to check** - The listeners component stays loaded under every tab, so its count is known and text typed in its forms survives switching tabs. - The tabs now carry the counts, so the "Listeners" and "Notes" headings are gone, along with the "none yet" lines. - The two spending lines are stacked, because they sat side by side when the numbers were short. - Status is always drawn, so `Broken` in `specialist-states`, which has no goal, progress or spending, shows an empty Status tab. - In the mock, a paused Specialist with running work reads "Paused" rather than "Pausing".  **What was seen on screen** - **Earlier attempt:** all five scenes at 390 and 1280 px, though not every Specialist or tab at both widths. - **This attempt, `Exports` at 390 px:** the opened reasons, the Work and Notes tabs, and the long note's dialog. - **This attempt, others:** `Migration` (failed turn) at 1280 px, and `Dormant` and `Retired` at both widths.  **Not verified** - Dark mode and a real server were not looked at. - No scene has listeners that can't be read, so that banner's position is checked by a test only. | 77679 | be74e06d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Broken in specialist-states still has an empty Status tab   Seen at 1280 pixels: under the banner that says why it cannot run, `Broken` shows the tabs Status and Listeners 3, and nothing under Status. Its picture in the scene has no goal, progress, last turn or spending. The plan says Status is always drawn, so the code follows the plan. The person will meet it at the gate SAL-PL-82d. Giving `Broken` a goal and progress in `src/Salon.Mock/Scenes.cs` would show the usual case. - unverified: Unread listeners and a real server were not seen on a page   No scene has listeners that cannot be read. The place of that banner, now after a failed turn and before the difference as `layout.md` and `page.md` say, was checked in `SpecialistColumn.razor` and by the test `Listeners_that_cannot_be_read_have_no_tab_and_are_told_of_after_a_failed_turn`, not in a picture. How the Listeners tab comes in when a real server reads the listeners slowly was not seen either; two tests with a held read cover it. Dark mode was looked at only for `Migration` in `specialist-failed` at 390 pixels, where the Status tab reads well. | 183704 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,408 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,410 tests passed

## Tool calls

- implement attempt 1: `read_file` 48, `search_files` 28, `build` 1, `test` 5, `report` 1, `look` 12, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 25, `build` 1, `search_files` 11, `look` 7, `test` 1, 2 refused
- implement attempt 2: `read_file` 14, `search_files` 5, `build` 2, `test` 3, `look` 4
- review attempt 2: `read_file` 20, `search_files` 4, `build` 1, `test` 1, `look` 5, 4 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at twice its step's estimate: 578955 of 523294 weighted tokens

## What the human did

- raised the budget by 250000 weighted tokens

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 5 min until it was acted on
- waited: 5 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused 3 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: Broken in specialist-states still has an empty Status tab   Seen at 1280 pixels: under the banner that says why it cannot run, `Broken` shows the tabs Status and Listeners 3, and nothing under Status. Its picture in the scene has no goal, progress, last turn or spending. The plan says Status is always drawn, so the code follows the plan. The person will meet it at the gate SAL-PL-82d. Giving `Broken` a goal and progress in `src/Salon.Mock/Scenes.cs` would show the usual case. - unverified: Unread listeners and a real server were not seen on a page   No scene has listeners that cannot be read. The place of that banner, now after a failed turn and before the difference as `layout.md` and `page.md` say, was checked in `SpecialistColumn.razor` and by the test `Listeners_that_cannot_be_read_have_no_tab_and_are_told_of_after_a_failed_turn`, not in a picture. How the Listeners tab comes in when a real server reads the listeners slowly was not seen either; two tests with a held read cover it. Dark mode was looked at only for `Migration` in `specialist-failed` at 390 pixels, where the Status tab reads well."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
