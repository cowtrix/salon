---
task: 20261227-0128-reviewed
address: SAL-TK-965
workflow: reviewed
steps: SAL-PL-91b
stopped: reviewed
started: 2026-12-26T14:28:20Z
ended: 2026-12-26T15:44:52Z
branch: sal/tk-965
base: e317200116a92155ab5d0d4fcc2a7479062614df
tokens: 756542
by-model: claude-opus-5-6=216870, claude-sonnet-5-6=322802
budget: 0
---

# Task 20261227-0128-reviewed

## Task

> Build the first way for the person to give feedback from the page: the seam, the modal, the icon and the key. The store is already merged. Later steps add the rest of the recorded place, a draft that survives a close, a list page, marked areas and pictures. Build none of those here.
>
> **Start from**
> - `src/Salon.Engine/FeedbackStore.cs` and `src/Salon.Core/Feedback.cs`: the store that the seam is implemented over. `Add` already stamps the time with the machine's offset (`GetLocalNow`), and `FeedbackException` carries a sentence for the person.
> - `src/Salon.UI/Components/StartTask.razor`: the modal to copy. It shows the `modal-backdrop` and `modal` markup with `role="dialog"` and `aria-modal="true"`, Escape, focus into the box, focus back to the opener (`Script.GiveBackAsync`), and a send that waits and shows a refusal (`SendingComponent`, `Sent`).
> - `src/Salon.UI/wwwroot/bar.js`, `key`: how a key is left alone while a dialog is open (`document.querySelector('[aria-modal="true"]')`) and how listeners are removed in `stop`. `CommandBar.razor` shows how a component imports its script.
> - `src/Salon.UI/OptionalParts.cs`, and `PairedPage.Limit` in `src/Salon.Host/PairedPage.cs`: `Limit` passes each part by position, and every part is optional. A part left out there compiles, and a phone then silently has no icon.
> - `src/Salon.Host/HostApp.cs`, `AddServer`: register the seam where the server has a data folder, as `ISpendingCommands` is. `MockApp` in `src/Salon.Cli/Program.cs` lists what `MockWorld` is registered as.
> - `src/Salon.UI/WorldSession.cs`, `Repository`: the open repository, or null.
>
> **Tests to copy**
> - `tests/Salon.Host.Tests/PairedPageTests.cs`, `A_paired_page_is_given_Tavily_s_figures_to_show`: the short form for a part that a paired page is given. The test here should also send a piece through the paired page and find it in the store.
> - `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`, with `ScriptFixture`: a script test over a small page of its own. Copy its `Trait` and `Collection` attributes. That tier runs at no task's check, so run your new script tests yourself. `RealUseTests` lists only classes that its scan finds starting the real `salon`; `BarScriptTests` is not listed. Change that list only if the scan finds your class.
>
> **Settled**
> - The key is `Alt+Shift+F`, matched by `KeyboardEvent.code` (`KeyF`), since a layout or Alt can change `key`. Ctrl and Meta must be up. It works while the person writes in the bar or another box.
> - The kinds are friction and design idea. The page's word is "feedback".
> - A paired device may give feedback. It passes through to the same seam and is not refused.
> - Time and version are stamped on the server and are not taken from the browser. The version is the label of `PageBuild`.
>
> **Easy to get wrong**
> - `FeedbackPlace` is an empty record, and `FeedbackDraft` and `FeedbackStore.Add` carry no place. The page's address needs all three, though the step's file list does not name the two files. Make the address an optional property, never `required`: pieces are already defined without it, and later steps add more to the same record. A build that later meets a piece without it must still read it.
> - `FeedbackStore` is synchronous and may wait up to 30 seconds for its lock. Do not hold the page's circuit while it does.
> - A refused or failed send keeps the modal open with the kind and words as written, and says why. Only a stored piece clears them.
> - `.machine-panel` has `z-index: 22` and `.modal-backdrop` has 20. The key can open the modal while the machine's panel, the bar's panel or the View switch is open, and at 640 pixels and below the modal must then be the one thing over the page. The open drawer sets `aria-modal`, so the key does nothing there, as in `bar.js`.
> - The icon needs an accessible name and a tip that names the key, and must fit the header at 640 pixels and below without the page scrolling sideways. Look at the mock page at desktop and phone width, in light and dark.
>
> **Documents**
> - `layout.md`: "The page" for the icon and modal, and the list under "At 640 pixels and below" of what may lie over the page.
> - `page.md`: how to give feedback. `server.md`, "Reach from away": the paragraph that lists what a paired device may do. Say only that it may give feedback; editing, deleting and pictures come later.
> - `docs/salon/concepts/SAL-CN-19-feedback.md` says "Nothing in salon gives or reads feedback yet" and that nothing is recorded of the place. Both become untrue with this step, so correct them. The comment on `FeedbackPlace` says the same.
>
> The step's line, as the user approved it: **Feedback modal, icon and key.** An icon in the header (`MainLayout.razor`) and `Alt+Shift+F` open a modal, `FeedbackModal.razor`, with the kind, a box for the words and Send. The key works while the person writes and does nothing while another dialog is open. A page seam `IFeedback` in `src/Salon.UI`, carried by `OptionalParts`, is implemented in `Salon.Host` over `FeedbackStore` and by `MockWorld`; where the page is given none, there is no icon and no key. Send stamps the server's time with offset, the build's version and the page's address, and records the open repository. A paired device is given the same seam (`PairedPage`). The modal follows `layout.md`: at 640 pixels and below it is the one thing over the page. The step updates `layout.md` (where feedback is given), `page.md` and "Reach from away" in `server.md`, which then says that a paired device may give feedback. Tests catch: feedback stored with no version or offset; a paired device refused; the key taken while a dialog is open.
>
> This is step SAL-PL-91b of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-91b` is built and ticked. A header button and `Alt+Shift+F` open the feedback dialog, and Send stores the piece. A paired device may give feedback too.  **What is stored:** the server's time with offset, the build's version, the open repository and the page's address (path and query, without the host).  **Choices you might want to change:** - Cancel keeps your words until the page is reloaded. - A server that names no build shows no button and takes no feedback, because a piece has to say which build it came from.  **Files outside the plan's list:** - `src/Salon.Core/Feedback.cs` and `src/Salon.Engine/FeedbackStore.cs`: the recorded place had no field for an address, and `Add` did not copy it. - `docs/salon/concepts/SAL-CN-19-feedback.md`: the task asked me to correct it.  **Checks:** - The build passed. - The selected tests passed, including the new script tests, the command bar's script tests and the mock page tests. I did not run the whole suite; the check step does. - I looked at the mock page at desktop, 1000 px and phone widths, though not every width in both light and dark. The button sat off-centre at mid widths, and I fixed that.  **Not verified:** - Nothing was tried on a real server or paired device, and no test covers the registration in `HostApp`. - The key was tried only in a headless browser. - No test shows that a refused send keeps words you had written.  On a 390 px phone the header is now one line taller, because the build label wraps under "salon". Nothing scrolls sideways. | 235102 | c60029bc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test renders FeedbackModal   Nothing in tests/ renders src/Salon.UI/Components/FeedbackModal.razor. FeedbackPageTests calls the seam directly, and FeedbackScriptTests replaces the component with a JavaScript stand-in. So these things the task asks for have no proof:   - A refused or failed send keeps the dialog open with the kind and words as written and shows why, and only a stored piece clears them. The task lists this as easy to get wrong, and the implement step's result says no test shows it.   - Send passes the page's path and query and WorldSession.Repository to IFeedback. MockWorld.GiveAsync ignores both, so `look` cannot show it either. If SendAsync passed null or the wrong address, every test would still pass.   - With no IFeedback registered, the header has no button.      By reading, the code does all three. The proof is cheap: tests/Salon.UI.Tests already renders the same kind of dialog with bUnit in the first tier (StartTaskTests in CommandTests.cs, for example A_start_that_is_refused_shows_why_as_text_and_stays_on_the_page_with_the_dialog_open) and the header (HeaderLayoutTests in MainLayoutTests.cs).      Add a small class there with a recording IFeedback whose answer the test sets:   1. Choose Design idea, write words, send and be refused: the reason is shown, and the kind and words are still there. Then answer Done: the dialog closes, and opened again it is empty.   2. Send from an address with a query and with a repository open: the seam receives that path and query, without the host, and that repository.   3. MainLayout without IFeedback has no feedback button. - unverified: Feedback through a real server and a paired phone   No test covers the registration in HostApp.AddServer (made only where DataFolder and PageBuild are both registered), and `look` serves MockWorld, which stores nothing. To check: run the installed `salon` server, press Alt+Shift+F on the page and send a piece. Expect feedback/<n>/piece.json in the data folder with `at` carrying the machine's offset, `version` equal to the label beside the name, `repository`, and `place.address`. Then send one from a paired phone. Expect the button in its header and a second piece in the same folder. - follow-up: Second catch in PageFeedback cannot be reached   In src/Salon.Host/Feedback.cs, the catch of IOException and UnauthorizedAccessException never runs. FeedbackStore.Add does all its file work inside Locked, which turns both into FeedbackException, and SentMoves.SendAsync already answers any other throw as a refusal. The catch and its own sentence can go. | 240138 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-91b` is built and ticked. A header button and `Alt+Shift+F` open the feedback dialog, and Send stores the piece. A paired device may give feedback too.  **What is stored:** the server's time with offset, the build's version, the open repository and the page's address (path and query, without the host).  **Changed in this attempt, after the review:** - **Dialog tests:** `tests/Salon.UI.Tests/FeedbackModalTests.cs` renders the dialog and header. It shows that:   - a refused piece keeps the kind and words and shows why;   - only a stored piece clears them;   - Send passes the page's path, query and open repository;   - there is no button where the page has nowhere to keep feedback. - **Unused code:** I removed the catch in `src/Salon.Host/Feedback.cs` that could never run.  **Choices you might want to change:** - Cancel keeps your words until the page is reloaded. - A server that names no build shows no button and takes no feedback, because a piece has to say which build it came from.  **Files outside the plan's list:** - `src/Salon.Core/Feedback.cs` and `src/Salon.Engine/FeedbackStore.cs`: the recorded place had no field for an address, and `Add` did not copy it. - `docs/salon/concepts/SAL-CN-19-feedback.md`: the task asked me to correct it. - `tests/Salon.UI.Tests/FeedbackModalTests.cs`: the review asked for these tests.  **Checks:** - The build passed. - The selected tests passed, including the new dialog tests and the script tests for feedback and the command bar. I did not run the whole suite; the check step does. - In the first attempt I looked at the mock page at desktop, 1000 px and phone widths, though not at every width in both light and dark. I fixed a button that sat off-centre at mid widths. Nothing on screen changed since, so I did not look again. - On a 390 px phone the header is one line taller, because the build label wraps under "salon". Nothing scrolls sideways.  **Not verified:** - Nothing was tried on a real server or paired device, and no test covers the registration in `HostApp`. The report says how to check both. - The key was tried only in a headless browser. | 87700 | 13f3255f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Feedback through a real server and a paired phone   No test covers the registration in HostApp.AddServer (made only where DataFolder and PageBuild are both registered), and `look` serves MockWorld, which stores nothing. To check: run the installed `salon` server, press Alt+Shift+F on the page and send a piece. Expect feedback/<n>/piece.json in the data folder with `at` carrying the machine's offset, `version` equal to the label beside the name, `repository`, and `place.address`. Then send one from a paired phone. Expect the button in its header and a second piece in the same folder. - follow-up: Focus is lost when the dialog closes in a burst of typing   In `look` (view plans), open Feedback, type `Hello, a longer sentence` and press Escape at once: focus ends on the page's body, not on the button or the bar. With one letter typed, or a 100 ms wait before Escape, focus goes back as it should. Typing at the tool's speed was needed to show it, so a person on the same machine is unlikely to meet it; a slow connection makes it likelier.      The likely cause, from reading and not proven: each key gives two renders, and Blazor holds back a render once ten are unacknowledged. OnAfterRenderAsync of an earlier render then sees `_leave && !_open` and calls `back` in feedback.js while the dialog is still on the page. `back` finds the focus in the dialog's box, drops `held.came` and returns, and nothing calls it again. StartTask.razor and AddRepository.razor use the same `_leave` pattern with GiveBackAsync, so a mend belongs to all three: for example, treat focus inside the closing dialog as not held elsewhere. | 193602 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,488 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,492 tests passed

## Tool calls

- implement attempt 1: `read_file` 46, `search_files` 28, `list_files` 2, `build` 2, `test` 3, `look` 5, `plan_step` 1
- review attempt 1: `read_file` 27, `build` 1, `search_files` 11, `test` 1, `look` 7, 1 refused
- implement attempt 2: `list_files` 1, `read_file` 9, `search_files` 9, `build` 1, `test` 2, 1 refused
- review attempt 2: `read_file` 19, `build` 1, `search_files` 7, `test` 1, `look` 12

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 45 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `read_file` refused once: "No match for after in this file."
- review finding: review attempt 2: passed with findings: "- unverified: Feedback through a real server and a paired phone   No test covers the registration in HostApp.AddServer (made only where DataFolder and PageBuild are both registered), and `look` serves MockWorld, which stores nothing. To check: run the installed `salon` server, press Alt+Shift+F on the page and send a piece. Expect feedback/<n>/piece.json in the data folder with `at` carrying the machine's offset, `version` equal to the label beside the name, `repository`, and `place.address`. Then send one from a paired phone. Expect the button in its header and a second piece in the same folder. - follow-up: Focus is lost when the dialog closes in a burst of typing   In `look` (view plans), open Feedback, type `Hello, a longer sentence` and press Escape at once: focus ends on the page's body, not on the button or the bar. With one letter typed, or a 100 ms wait before Escape, focus goes back as it should. Typing at the tool's speed was needed to show it, so a person on the same machine is unlikely to meet it; a slow connection makes it likelier.      The likely cause, from reading and not proven: each key gives two renders, and Blazor holds back a render once ten are unacknowledged. OnAfterRenderAsync of an earlier render then sees `_leave && !_open` and calls `back` in feedback.js while the dialog is still on the page. `back` finds the focus in the dialog's box, drops `held.came` and returns, and nothing calls it again. StartTask.razor and AddRepository.razor use the same `_leave` pattern with GiveBackAsync, so a mend belongs to all three: for example, treat focus inside the closing dialog as not held elsewhere."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Host/Feedback.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Mock/MockWorld.Feedback.cs`
- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/Feedback.cs`
- `src/Salon.UI/Layout/MainLayout.razor`
- `src/Salon.UI/OptionalParts.cs`
- `src/Salon.UI/wwwroot/feedback.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
