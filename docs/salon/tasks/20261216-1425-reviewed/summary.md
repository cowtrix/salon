---
task: 20261216-1425-reviewed
address: SAL-TK-474
workflow: reviewed
steps: SAL-PL-39g
stopped: reviewed
started: 2026-12-16T03:25:51Z
ended: 2026-12-16T03:44:01Z
branch: sal/tk-474
base: 7f997546f9926b50817177a0db65e86a6df56a70
tokens: 305877
by-model: claude-opus-5-5=47364, claude-sonnet-5-5=211149
budget: 0
---

# Task 20261216-1425-reviewed

## Task

> Replace "Latest changes" in the Desk's panel with the repository's commit history.
>
> What is there: `IWorldFeed.CommitHistory(nodeId)` (`src/Salon.UI/IWorldFeed.cs`) gives `CommitHistoryEntry(Subject, Author, Time, Address)` for a Desk node, newest first, up to 100, or null. `src/Salon.Host/DeskFeed.cs` implements it and raises `Changed` when the head moves. `src/Salon.Mock/MockWorld.cs` does not implement it yet.
>
> To do:
> - New `src/Salon.UI/World/CommitHistory.razor`: a vertical history, a line with a mark for each commit, showing subject, author, time and, where the commit names one, the task, plan or plan-step address as a link to that node. An address that names nothing on this page is shown as text, not as a dead link. Every text from a commit is written as text, never markup.
> - `src/Salon.UI/World/WorldColumn.razor` draws it under the Desk node beside the notes (about line 229, where `DeskNotesPanel` is drawn). It must follow the feed when a new commit arrives. With no history (null or empty) it must not break the column.
> - `src/Salon.UI/World/DeskNotesPanel.razor` no longer draws `Notes.Changes`.
> - Remove `DeskNotes.ReadChanges` and its `DeskNoteLogLine` (`src/Salon.Engine/DeskNotes.cs`), `DeskNoteChange`, `DeskNotesView.Changes` and `DeskFeed.ChangesShown`, with their tests (`DeskNotesTests`, `DeskNotesFeedTests`, `DeskNotesPanelTests`), after a search shows nothing else reads them. `DeskFeed`'s `Signature` of the notes uses `Changes`. The change log file itself is still written.
> - `src/Salon.UI/wwwroot/salon.css` styles it. A long history and long subjects must not break the column or the narrow layout.
> - `MockWorld` gives a history whose commits name a task, a plan and nothing, so that a scene shows it.
>
> Docs: update `docs/salon/manual/page.md` and `docs/salon/design.md` where they describe the Desk's panel or "Latest changes".
>
> Tests (first tier) catch: a commit that names a task drawn without a link to it; a commit with no address drawn with a link; the Desk's change log still shown; a history that does not follow the feed after a new commit.
>
> Then build, and use `look` on a scene that shows the Desk node with that history, in light, dark and below 640px. Say in your account what you saw.
>
> The step's line, as the user approved it: **Repository commit history panel.** `src/Salon.UI/World/DeskNotesPanel.razor` no longer draws `Notes.Changes`; a new `World/CommitHistory.razor` draws the repository's commits as a vertical history (a line with a mark for each commit): subject, author, time, and the task or plan address as a link to that node where it names one. `World/WorldColumn.razor` draws it under the Desk node beside the notes. `DeskNotes.ReadChanges`, `DeskNoteChange`, `DeskNotesView.Changes` and `ChangesShown` are removed where a search shows nothing else reads them, with their tests. `salon.css` styles it. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where they describe the Desk's panel or "Latest changes". Looked at with `look` in a scene whose repository has commits that name a task, a plan and nothing, in light, dark and below 640px. Tests catch a commit that names a task drawn without a link to it, a commit with no address drawn with a link, the Desk's change log still shown, and a history that does not follow the feed after a new commit.
>
> This is step SAL-PL-39g of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk's column now shows the repository's commit history in place of "Latest changes". The build passed, the selected first-tier tests passed, and `SAL-PL-39g` is ticked.  **What changed** - **New history component:** `src/Salon.UI/World/CommitHistory.razor` draws a line with a mark for each commit, with subject, author and time. An address that names a task, plan or step on the page is a link to it, and any other address is plain text. Commit text is never treated as markup. - **Desk column:** `WorldColumn.razor` shows the history below the notes and above "New task". With no history, nothing is drawn. It updates when the feed reports a new commit. - **Removed:** `ReadChanges`, `DeskNoteLogLine`, `DeskNoteChange`, `DeskNotesView.Changes`, `ChangesShown` and their tests. A search showed nothing else read them. The change log file is still written. - **Mock:** the `plans` scene now has commits that name tasks, a plan, a task no longer listed, and nothing. - **Docs:** I updated `docs/salon/manual/page.md` and `docs/salon/design.md`. - **Tests:** the new `CommitHistoryTests` covers links to a task, plan and step, commits with nothing to link, a new commit appearing first, and markup shown as text. The existing notes panel test now fails if a "Latest changes" heading comes back.  **Two choices I made** - The list is capped at 24rem and scrolls in itself, so a long history does not push "New task" far down. - A commit naming only a part of a step, such as `…c.2`, links to step `c`, because parts have no node of their own.  **What I saw with `look`** (scene `plans`, Desk selected) - **Light (list view) and dark (plane view):** the line and marks, long subjects wrapping, addresses as links, and `DEM-TK-999` as a plain grey chip. - **420px wide:** the column sits to the right of the list and is reached by scrolling sideways, as before. Long subjects and the long file path wrap inside it, and the history scrolls within its own box.  **Not verified:** the mock serves no Desk notes, so I did not see the notes and history together. I also did not start a server against a real repository. I did not run the whole test suite, which salon's check does next. | 179154 | afd589f5 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk's column now shows the repository's commit history in place of "Latest changes". The build passes, the selected first-tier tests pass, and `SAL-PL-39g` is ticked in the plan.  **Fix for the failed check:** the mock's made-up commit subjects in `src/Salon.Mock/Scenes.cs` started with `salon: `. Only the source control projects may write that mark, so I removed it from the four subjects. The test that failed, `DriverSourceControlSourceTests`, now passes. The pictures therefore show subjects without the mark, though real commits made by salon carry it.  **What changed** - **New history component:** `src/Salon.UI/World/CommitHistory.razor` draws a line with a mark for each commit, with subject, author and time. An address that names a task, plan or step on the page is a link to it, and any other address is plain text. Commit text is never treated as markup. - **Desk column:** `WorldColumn.razor` shows the history below the notes and above "New task". With no history, nothing is drawn. It updates when the feed reports a new commit. - **Removed:** `ReadChanges`, `DeskNoteLogLine`, `DeskNoteChange`, `DeskNotesView.Changes`, `ChangesShown` and their tests. A search showed nothing else read them. The change log file is still written. - **Mock:** the `plans` scene has commits that name tasks, a plan, a task no longer listed, and nothing. - **Docs:** `docs/salon/manual/page.md` and `docs/salon/design.md` are updated. - **Tests:** the new `CommitHistoryTests` covers links to a task, plan and step, commits with nothing to link, a new commit appearing first, and markup shown as text. The existing notes panel test fails if a "Latest changes" heading comes back.  **Two choices I made** - The list is at most 24rem high and scrolls in itself, so a long history does not push "New task" far down. - A commit naming only a part of a step, such as `…c.2`, links to step `c`, because parts have no node of their own.  **What I saw with `look`** (scene `plans`, Desk selected) - **Light (list view) and dark (plane view):** the line and marks, long subjects wrapping, addresses as links, and `DEM-TK-999` as a plain grey chip. - **420px wide:** the column sits to the right of the list and is reached by scrolling sideways. Long subjects and the long file path wrap inside it. The bottom of the history was below the picture, so these pictures do not show its own scrolling at this width.  **Not verified:** the mock serves no Desk notes, so I did not see the notes and history together. I did not start a server against a real repository. I did not run the whole test suite, which salon's check does next. | 31995 | f101fe66 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Addresses on the page match what Core reads   `Addresses.InSubject` gives `After.ToString()` (`SAL-TK-n`, `SAL-PL-n`, `SAL-PL-nx` or a part like `x.2`). `WorldView` gives task nodes `task.Reference`, plan nodes `plan.Address` and step nodes `{plan}{letter}`, so `CommitHistory.NodeOf` finds them. Its fallback from a part to its step is right because parts have no node. A real salon commit such as `[SAL-TK-474 SAL-PL-39g …]` links to the task, since `InSubject` takes the first task or plan. - note: Removal is complete   A search of src and tests finds no remaining `ReadChanges`, `DeskNoteLogLine`, `DeskNoteChange`, `DeskNotesView.Changes`, `ChangesShown` or `notes-changes`. `AppendLog` still writes the change log. `DeskFeed.Signature` no longer uses `Changes`. - note: Tests cover each case asked for   In `CommitHistoryTests`, the theory clicks the link for a task, a plan and a step, and checks what gets selected. If the link were missing, `QuerySelector("button")!` would fail. A commit with no address, and one whose address names no node, both have no button. A commit added to the feed after the Desk is selected shows first, and its markup is shown as text. `DeskNotesPanelTests` now checks that the only headings are the three sections. Because the `Changes` member no longer exists, that check is mostly structural, but it would catch a 'Latest changes' heading coming back. - note: Looked: plans scene, Desk, dark   I built and looked at `/list?at=demo%2F%40desk` in dark. 'Commits' sits under the Desk's figures and above 'New task'. There is a line with a ring for each commit. The long subject with a file path wraps inside the column. DEM-TK-4, DEM-TK-6 and DEM-PL-2 are links. DEM-TK-999 is a plain chip. The commit that names nothing has no address. I did not look again at light or below 640px myself; the author's account covers them. - note: Mock subjects lack the `salon: ` prefix   `Scenes.cs` cannot write `salon: ` because `DriverSourceControlSourceTests` forbids it outside the source control projects. So the mock's subjects show as `[DEM-TK-4 …] …`, while real commits begin with `salon: [`. This affects only how the scene looks. | 94728 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_…`. It was run twice: Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_source_control_implementations_write_salons_mark_on_a_commit alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,878 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 1, `look` 5, `plan_step` 1, 2 refused
- implement attempt 2: `build` 1, `test` 1, `look` 3
- review attempt 1: `build` 1, `look` 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused 2 times: "Step 2: `wheel` takes no `target`."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 31995 weighted tokens
- review finding: review attempt 1: passed with findings: "- note: Addresses on the page match what Core reads   `Addresses.InSubject` gives `After.ToString()` (`SAL-TK-n`, `SAL-PL-n`, `SAL-PL-nx` or a part like `x.2`). `WorldView` gives task nodes `task.Reference`, plan nodes `plan.Address` and step nodes `{plan}{letter}`, so `CommitHistory.NodeOf` finds them. Its fallback from a part to its step is right because parts have no node. A real salon commit such as `[SAL-TK-474 SAL-PL-39g …]` links to the task, since `InSubject` takes the first task or plan. - note: Removal is complete   A search of src and tests finds no remaining `ReadChanges`, `DeskNoteLogLine`, `DeskNoteChange`, `DeskNotesView.Changes`, `ChangesShown` or `notes-changes`. `AppendLog` still writes the change log. `DeskFeed.Signature` no longer uses `Changes`. - note: Tests cover each case asked for   In `CommitHistoryTests`, the theory clicks the link for a task, a plan and a step, and checks what gets selected. If the link were missing, `QuerySelector("button")!` would fail. A commit with no address, and one whose address names no node, both have no button. A commit added to the feed after the Desk is selected shows first, and its markup is shown as text. `DeskNotesPanelTests` now checks that the only headings are the three sections. Because the `Changes` member no longer exists, that check is mostly structural, but it would catch a 'Latest changes' heading coming back. - note: Looked: plans scene, Desk, dark   I built and looked at `/list?at=demo%2F%40desk` in dark. 'Commits' sits under the Desk's figures and above 'New task'. There is a line with a ring for each commit. The long subject with a file path wraps inside the column. DEM-TK-4, DEM-TK-6 and DEM-PL-2 are links. DEM-TK-999 is a plain chip. The commit that names nothing has no address. I did not look again at light or below 640px myself; the author's account covers them. - note: Mock subjects lack the `salon: ` prefix   `Scenes.cs` cannot write `salon: ` because `DriverSourceControlSourceTests` forbids it outside the source control projects. So the mock's subjects show as `[DEM-TK-4 …] …`, while real commits begin with `salon: [`. This affects only how the scene looks."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Engine/DeskNotes.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/CommitHistory.razor`
- `src/Salon.UI/World/DeskNotesPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/DeskNotesTests.cs`
- `tests/Salon.Host.Tests/DeskNotesFeedTests.cs`
- `tests/Salon.UI.Tests/CommitHistoryTests.cs`
- `tests/Salon.UI.Tests/DeskNotesPanelTests.cs`
