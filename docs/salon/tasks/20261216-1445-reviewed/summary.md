---
task: 20261216-1445-reviewed
address: SAL-TK-475
workflow: reviewed
steps: SAL-PL-39h
stopped: reviewed
started: 2026-12-16T03:45:15Z
ended: 2026-12-16T03:52:55Z
branch: sal/tk-475
base: d6c407ef66fb8f2877711069028e654cd9fe75b5
tokens: 144204
by-model: claude-opus-5-5=35018, claude-sonnet-5-5=74168
budget: 0
---

# Task 20261216-1445-reviewed

## Task

> Show the note left for a plan's owner in the long-text modal, as a step's role is shown.
>
> - `src/Salon.UI/World/WorldColumn.razor` (about line 287) draws the note with `Components/LongText.razor` with `Title="Notes for the owner"`, in place of `<details class="about owner-note-fold">` and its summary. Without the summary the closed note still has to say what it is, and it should open in the modal however short it is: `LongText`'s `ClosedLabel` does both (see how `Components/StepDetail.razor` uses it for a role). Key it by the node, so that an open note does not carry over to another plan's column.
> - `src/Salon.UI/World/OwnerNotePanel.razor` draws only the problem banner, where the note could not be read; then there is nothing to open.
> - `LongText` renders its text as markdown through `MarkdownText`; the note was plain pre-wrapped text. Check that its line breaks stay readable.
> - Remove the styles in `src/Salon.UI/wwwroot/salon.css` that nothing uses afterwards (`.owner-note-text`).
> - Docs: update `docs/salon/manual/page.md` where the note is described (about line 146).
>
> Tests (first tier) catch: a note that cannot be opened; a note with a problem that shows no banner.
>
> Then build, and use `look` on the `plans` scene at a plan with a note, closed and open, in light, dark and below 640px (give a plan a note in `src/Salon.Mock` if none has one). Say in your account what you saw.
>
> The step's line, as the user approved it: **Owner's note in the long-text modal.** `src/Salon.UI/World/WorldColumn.razor` draws the plan owner's note with `Components/LongText.razor` (`Title="Notes for the owner"`) in place of the `<details class="owner-note-fold">`, and `World/OwnerNotePanel.razor` draws only the problem banner where the note could not be read. The step updates `docs/salon/manual/page.md` where the note is described. Looked at with `look` in the `plans` scene, with the note closed and open, in light, dark and below 640px. Tests catch a note that cannot be opened, and a note with a problem that shows no banner.
>
> This is step SAL-PL-39h of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The plan owner's note now opens in the long-text dialog from a **Notes for the owner** button, and I ticked SAL-PL-39h. The build passed, and the selected tests passed (716 UI and 2 Host, first tier only).  **What changed** - `src/Salon.UI/World/WorldColumn.razor` draws the note with `LongText`, keyed by the plan's node, so an open note doesn't carry over to another plan. - `src/Salon.UI/World/OwnerNotePanel.razor` now draws only the banner for a note that can't be read. - I removed the unused `.owner-note-text` style and updated `docs/salon/manual/page.md`. - In `src/Salon.Mock`, DEM-PL-2 in the `plans` scene now has a note. - In `PlanOwnerTests`, one test now opens the note and reads it. The existing test for the error banner is unchanged.  **What I saw with `look`** - **Closed:** a small **Notes for the owner** button sits under the step marks, in light, dark and at 600px. - **Open:** a dialog with that heading shows the note and a **Close** button. Single line breaks stay, and the list and inline code are readable.  **Limits** - The note is now read as Markdown, so indentation and repeated spaces outside code blocks no longer show as typed. - At 600px the list view showed no detail column, so I checked the narrow layout on the plane only, in light. I checked dark at desktop width only. - I didn't look at the error banner in the browser; only the test covers it. | 74168 | 5dba981c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Looked at in dark at 600px, closed and open   Built, then looked at /plane?at=demo%2F%40plan%2FDEM-PL-2 in the plans scene, dark, 600px wide. Closed: a small 'Notes for the owner' button sits under the step marks. Open: a dialog headed 'Notes for the owner' shows the mock note. The single line break holds, and the list and inline code read clearly. Close is there. The author had already looked at light and desktop widths. - note: Tests hold the two asked-for failures   The_plans_node_opens_the_note_left_for_the_owner_as_text clicks the button and reads the dialog's markdown. It fails where the note cannot be opened, or where '<scheduler>' is not escaped. A_note_that_cannot_be_read_says_why_and_no_note_shows_nothing is unchanged and still drives the problem branch, which now goes through the new `if` in WorldColumn.razor. - note: Note is now read as Markdown   As the author says, indentation and repeated spaces outside code blocks no longer show as typed, because the note is now rendered as Markdown. That is how the plan wanted it (it renders like a role). The note never showed both the text and the problem at once, so neither is lost. | 70036 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,878 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `look` 5, `plan_step` 1
- review attempt 1: `build` 1, `look` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Looked at in dark at 600px, closed and open   Built, then looked at /plane?at=demo%2F%40plan%2FDEM-PL-2 in the plans scene, dark, 600px wide. Closed: a small 'Notes for the owner' button sits under the step marks. Open: a dialog headed 'Notes for the owner' shows the mock note. The single line break holds, and the list and inline code read clearly. Close is there. The author had already looked at light and desktop widths. - note: Tests hold the two asked-for failures   The_plans_node_opens_the_note_left_for_the_owner_as_text clicks the button and reads the dialog's markdown. It fails where the note cannot be opened, or where '<scheduler>' is not escaped. A_note_that_cannot_be_read_says_why_and_no_note_shows_nothing is unchanged and still drives the problem branch, which now goes through the new `if` in WorldColumn.razor. - note: Note is now read as Markdown   As the author says, indentation and repeated spaces outside code blocks no longer show as typed, because the note is now rendered as Markdown. That is how the plan wanted it (it renders like a role). The note never showed both the text and the problem at once, so neither is lost."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/OwnerNotePanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
