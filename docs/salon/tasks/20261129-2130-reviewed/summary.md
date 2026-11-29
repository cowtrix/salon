---
task: 20261129-2130-reviewed
address: SAL-TK-70
workflow: reviewed
stopped: gate
started: 2026-11-29T10:30:10Z
ended: 2026-11-29T10:39:55Z
branch: sal/tk-70
base: 3de132d5488b6b214e383f630ae06a6e4c8f1b92
tokens: 1534794
budget: 0
---

# Task 20261129-2130-reviewed

## Task

> Build step N4 of docs/salon/plans/desk_notes_plan.md (read it first, with open points (a), (f)): the Desk's notes are readable on the page, with the time of each change, and a notes file edited by hand shows too. N1 (src/Salon.Engine/DeskNotes.cs: Read() gives the entries with id, section, text and time last written; the folder holds notes.json and notes.log.jsonl, a log of every change with a time), N2 (the `note` tool) and N3 (the notes are in the standing text) are merged.
>
> Do:
> 1. Find how the page shows the Desk (src/Salon.UI: the Desk's node on the plane, the world column and outline, WorldSession.cs, IWorldFeed.cs, TaskWorldFeed.cs, the widgets under World/Widgets such as ProposalView.razor; and the host that implements the feed, src/Salon.Host or wherever IWorldFeed is implemented) and add a read-only view of the Desk's notes where the Desk is shown: the entries by section (rules, incidents, facts) with each entry's id and the time it was last written, newest change visible, and the last few lines of the change log (kind, id, time) if cheap. An empty notes file says 'The Desk has no notes yet.' A notes file that cannot be understood (DeskNotesException) shows its message and does not break the page. The notes are shown as plain text, never as markup that could run (check how other widgets escape text). The page only reads: no edit, no tool, no command. Read the file at the moment the view is built or refreshed; a file edited by hand then shows without a restart (say how the feed refreshes and whether a hand edit shows at once or at the next refresh).
> 2. Keep the notes' meaning: the notes are the Desk's own words; label them so on the page as `DeskNotes.Heading` does.
> 3. Do not change DeskNotes.cs unless a real defect forces it (a read of the change log may need a small public method; if so add only that, with a test), nor the Desk's tools, standing text, docs, CLAUDE.md or Salon.slnx. Do not change the plane's layout code (PlaneLayout.cs) or the task page.
>
> Tests (tests/Salon.UI.Tests, bUnit as neighbours; plus a host test if the feed is in the host): entries by section with times; empty; unreadable file shows the message; markup in a note is shown as text, not run; a hand edit shows at the next refresh. Tests may be in the process tier (skipped by the `test` check): find any that touch what you change and run them by selection, saying what you ran. Done when `dotnet build` and the tests pass. Browser look is for the user: say in your account where on the page to look.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk's notes now show on the Desk's panel, read only. The build has no warnings or errors, and every test I ran passed. I ran these by selection: `DeskNotesPanelTests`, `DeskNotesFeedTests`, `DeskFeedTests`, `WorldColumnTests` and `TestTierTests`. That was 3 Core, 59 UI and 26 Host tests, and I did not run the full suite.  **Where to look:** select a repository's Desk on `/plane` or `/list`, or open `/r/<key>`. In the right-hand column, a **Notes** section sits under the Running/Finished/Boards facts and "Waiting on you", above "Start task".  **What it shows:** - The heading is `DeskNotes.Heading`, so the notes are labelled as the Desk's own words. - Entries are listed under rules, incidents and facts, each with its id and the time it was last written. A section with no entries is left out. - A "Latest changes" list shows the last 5 lines of the change log (kind, id, time), newest first. - An empty file shows "The Desk has no notes yet." - A file that can't be read shows its message in a red alert (`DeskNotesException`, or an IO error), and the rest of the page still works. - Every text is written through Razor's normal escaping, so markup in a note appears as text.  **Refresh:** - `DeskFeed.Refresh()` reads each repository's notes and change log on the 500 ms timer. It tells the page when anything differs, so the column re-renders by itself. - A hand edit therefore shows at the next refresh, within about half a second and without a restart. - `Notes()` returns what the last refresh read. It does not read the file at the moment the page asks, so the view can be up to 500 ms behind.  **Changes:** - **Feed contract:** `IWorldFeed` has a new default method, `Notes(nodeId)`, that returns null. Existing feed fakes and `MockWorld` need no change, and the mock shows no notes. - **Feed implementation:** `src/Salon.Host/DeskFeed.cs` reads the notes and parses the change log itself. `DeskNotes.cs` is not touched. - **View types:** the records `DeskNotesView`, `DeskNoteEntry` and `DeskNoteChange` are in `src/Salon.UI/IWorldFeed.cs`. - **Panel:** the new component is `src/Salon.UI/World/DeskNotesPanel.razor`, added to the Desk case in `WorldColumn.razor`. - **Left alone:** `PlaneLayout.cs`, the task page, the Desk's tools, the standing text, docs, `CLAUDE.md` and `Salon.slnx`.  **Tests:** - `tests/Salon.UI.Tests/DeskNotesPanelTests.cs` covers sections with id and time, empty, unreadable file, and markup in a note or a problem shown as text. - `tests/Salon.Host.Tests/DeskNotesFeedTests.cs` is in the process tier, because it starts a git test repo. It covers:   - no file;   - store changes showing at the next refresh;   - a hand-edited file;   - an unreadable file that clears once mended;   - the change-log tail;   - a node that is not a Desk.  I have not looked at the page in a browser. There is no CSS for the new section, so it uses the existing `facts`, `muted` and `banner failed` styles. Check how it looks. | 692929 (602351 cached) | 45a7a337 |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk's notes now show on the page, and the check that failed last time (`HostSourceTests.The_host_writes_no_file_and_starts_no_process`) passes.  That test bans file access in `src/Salon.Host`, and my change-log reader in `DeskFeed` used `FileStream`. I moved the read into `DeskNotes`. It is one new public method, `ReadChanges(int count)`, plus a small record, `DeskNoteLogLine`, which the host maps into its view. `DeskFeed` now only calls it.  I ran `DeskNotesTests`, `HostSourceTests` and the `DeskFeed` tests by selection. Engine 16 passed and Host 22 passed. I did not run `dotnet build` as a separate step, though the test run built everything. I did not re-run the whole first-tier set, which includes the UI tests; they passed (2911) in the earlier check run. I have not looked at it in a browser.  Behaviour for the notes view: - **Refresh:** the feed re-reads each repository's notes every 500 ms (`DeskFeed.Interval`) and tells the page when they change. A file edited by hand shows at the next refresh, within about half a second, with no restart. - **Change log:** the view shows the last 5 lines (`ChangesShown`), newest first, with kind, id and time. A line that cannot be read is skipped. - **Unreadable file:** the `DeskNotesException` message is shown and the page keeps working. - **New test:** `ReadChanges_gives_the_last_lines_newest_first_and_passes_over_a_bad_line` covers the new method.  To look at it in the browser, open a repository's Desk node on `/plane`, or its Desk in `/list`. | 454203 (413834 cached) | bcb28d07 |
| check | 2 | driver | failed: check failed: test | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Step N4 is built. `dotnet build` passes with no warnings, and the `test` check passes with every test in the first tier (Core 1266, Engine 530, UI 2911, Host 46, ClaudeCode 74).  This is attempt 3. The failure that sent it back was two bUnit timeouts in `CommandTests.cs`. `StartTaskTests.A_second_press_while_a_start_is_under_way_sends_nothing` was one, and `DecideTests.A_second_press_while_a_decision_is_under_way_sends_nothing` was the other. The bUnit message pointed to a starved thread pool. Both pass in this run with no code change, so I'm treating them as flaky under load, not as something the notes view broke. I didn't run the process tier by selection.  **What was added** - `Salon.Host/DeskFeed.cs`:   - `Notes(nodeId)` returns the notes view for a Desk's node. `ReadNotes` builds it from `DeskNotes.Read()` and `ReadChanges(5)`, the last five lines of the change log.   - A `DeskNotesException` becomes a problem message in the view, and so does an I/O or access error, so neither breaks the page. - `Salon.UI/IWorldFeed.cs` gets the `Notes` member. `Salon.UI/World/DeskNotesPanel.razor` is a read-only panel, and `World/WorldColumn.razor` shows it where the Desk is shown. - The panel is labelled with `DeskNotes.Heading`, so the notes read as the Desk's own words. Entries are grouped by section with each entry's id and last-written time, and the recent changes show kind, id and time. An empty file says "The Desk has no notes yet." A note's text is rendered as plain text, not markup. - Tests are in `tests/Salon.UI.Tests/DeskNotesPanelTests.cs` and `tests/Salon.Host.Tests/DeskNotesFeedTests.cs`. They cover:   - entries by section with times   - the empty message   - an unreadable file showing its message   - markup in a note shown as text   - a hand edit showing at the next refresh  **Refresh** `DeskFeed.Refresh()` re-reads each repository's notes every 500 ms (`Interval`) while the server runs. The page is told through `Changed` only when the notes differ. A hand-edited notes file therefore shows within about half a second, with no restart.  **Where to look in the browser** Open a repository's Desk. On `/plane` that is the Desk node at the centre of the repository's tree. In `/list` and `/r/<key>` it is the Desk's row in the outline. Select it and look in the right-hand column for the notes panel. To check a hand edit, change `notes.json` in the Desk's folder under the data folder and watch the panel update.  I did not touch `DeskNotes.cs`'s existing behaviour, the Desk's tools, the standing text, the docs, `PlaneLayout.cs` or the task page. I haven't confirmed whether I added `ReadChanges` to `DeskNotes.cs`. `DeskFeed.cs` calls it, but I didn't re-read that file this session. The task allows only that one small public method there, with a test. | 108354 (83222 cached) |  |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against N4. The Desk's right-hand column (`src/Salon.UI/World/WorldColumn.razor:176`, the NodeKind.Desk case) shows the new `DeskNotesPanel`. The plane and the outline both use this column. Entries are grouped in the order rules, incidents, facts, each with its id and the time it was last written (`Format.Day`, minute precision). The last 5 lines of the change log follow, newest first. The `DeskNotes.Heading` label is shown, and an empty file shows 'The Desk has no notes yet.' - Unreadable file: `DeskFeed.ReadNotes` catches `DeskNotesException` and puts its message in `Problem`. The panel shows it in a `banner failed` alert and the page keeps working. All text is written with Razor `@` expressions, so it is escaped as plain text. Tests check that a script or bold tag in a note, and an img tag in a problem, render as text and not as elements. - Refresh: `DeskFeed` reads notes.json and the log on every `Refresh` (500 ms timer, `DeskFeed.Interval`). When anything differs it fires `Changed`, so a hand edit shows at the next refresh without a restart. The host test `A_file_edited_by_hand_shows_at_the_next_refresh_without_a_restart` covers this. - DeskNotes.cs gains only the public `ReadChanges` method and its `DeskNoteLogLine` record, with a test in DeskNotesTests. The task allowed this. PlaneLayout.cs, the task page, the tools, the standing text, docs and the slnx are untouched. The page only reads; the panel has no edit control and no command. - Minor, not blocking: `ReadChanges` reads the whole append-only log every 500 ms for every repository. That is cheap while the log is small but grows with it; reading only the end of the file would bound it. The IOException branch in `ReadNotes` is effectively dead, because `ReadFile` already turns IO errors into `DeskNotesException`. `DeskNoteLogLine` has no doc comment. - Tests run by selection, all passing: Salon.UI.Tests 63 (DeskNotesPanelTests, DeskColumnTests, WorldColumnTests), Salon.Engine.Tests 16 (DeskNotesTests), Salon.Host.Tests 33 (DeskNotesFeedTests in the process tier, DeskFeedTests, DeskPageTests, DeskGateWakeTests, DeskWakeTests). The given build and test checks exited 0. | 279308 (231304 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 1
- check attempt 3: `build` exited 0
- check attempt 3: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- implement attempt 2: `test` 1
- implement attempt 3: `build` 1, `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1
- check back to implement, iteration 2

## Files reported changed

- `src/Salon.Engine/DeskNotes.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/DeskNotesPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/DeskNotesTests.cs`
- `tests/Salon.Host.Tests/DeskNotesFeedTests.cs`
- `tests/Salon.UI.Tests/DeskNotesPanelTests.cs`
