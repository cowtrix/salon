---
task: 20261225-1050-reviewed
address: SAL-TK-858
workflow: reviewed
stopped: gate
started: 2026-12-24T23:50:38Z
ended: 2026-12-25T00:55:03Z
branch: sal/tk-858
base: 05ce0345b27be2a0ddb53747c15f4e7c81002482
tokens: 548707
by-model: claude-opus-5-6=103412, claude-sonnet-5-6=341883
budget: 0
---

# Task 20261225-1050-reviewed

## Task

> When a dialog or a form of the page closes, give the keyboard focus back to the control that opened it. Today it falls to the page's body in most of them, so a person using the keyboard starts again from the top of the page. Two reviews reported this for the Specialist's Archive dialog and its listener form; the other places were found by reading the code. See each one on the page first.
>
> The pattern to follow is `src/Salon.UI/Components/LongText.razor`: `_opener` is the button's reference, `CloseAsync` sets `_leave`, and `OnAfterRenderAsync` then focuses the opener, tolerating a lost page.
>
> Where to change it, and why:
> - `src/Salon.UI/Components/SpecialistToolbar.razor`: `CloseArchive` (Escape, Cancel, the backdrop, or done) and Cancel of the Abort question return focus to nothing. The act buttons are drawn in a loop and are not drawn while the Abort question stands, so the reference must be taken once they are drawn again. After an archive or abort that was done, the act may be gone: then use the first act still drawn, and if there is none, a sensible place in the column.
> - `src/Salon.UI/World/SpecialistListeners.razor`: `Close()` and a `SetAsync` that was done remove the focused field. Return to the button that opened the form: "Add listener", "Preview rescan" or that row's "Edit". `Open` calls `Close` first, and must still end with the focus in the new form's first field. If the row is gone, use "Add listener".
> - The same file: after Enter in a field, a refused Set draws its refusal (`RefusedInForm`) below the edge of the column, where it is not seen at 1280 x 900. Bring it into view when it appears.
> - `src/Salon.UI/Components/StartTask.razor`: `Close()` returns to "New task". A start that succeeds goes to the task's page and is left alone.
> - `src/Salon.UI/Components/FolderPicker.razor`, opened by `src/Salon.UI/Components/AddRepository.razor`: the opener is in the parent, so the parent gives the focus back.
>
> Share the code between these only where that makes it smaller. Do not move the focus where the person has already put it elsewhere, such as in the command bar's box, while an act was under way.
>
> Leave `src/Salon.UI/Components/Toolbar.razor` and `src/Salon.UI/World/ConversationView.razor` alone: SAL-PL-79 and SAL-PL-81 are changing them. If you see the same fault in them, say so in your account.
>
> Tests go in `tests/Salon.UI.Tests`. Copy the way `LongTextTests.cs` checks which element was focused (`Blazor._internal.domWrapper.focus`). They catch: a closed Archive dialog, listener form, New task dialog and folder picker that focus nothing or the wrong control, and a form opened from another form that loses its first field's focus.
>
> It is done when the build and the first tier pass, and you have opened and closed each of these with the keyboard on the made-up pages (scene `specialist-operations` for the Specialist ones) at 1280 and 390 wide and seen where the focus lands. Say in your account which of them you could not reach that way. If `docs/salon/manual/page.md` or `docs/salon/styles/layout.md` should now state the rule, give the sentence in your account, as this task cannot write there.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Closing these dialogs and forms now gives the keyboard focus back to the control that opened it. The one exception is the folder picker on a narrow window, described below.  **What changed** - **Specialist toolbar:** closing the Archive dialog returns to "Archive", and cancelling or confirming Abort returns to "Abort". If that act is gone, the focus goes to the first act still drawn, or else to the selected tab. - **Listener form:** Cancel or a successful Set returns to "Add listener", "Preview rescan" or that row's "Edit". A form opened from another form still focuses its first field. - **Refused Set:** the refusal is now scrolled into view. - **New task and Add repository:** both return to their button. A started task still goes to its page. - **Focus moved elsewhere:** if you have put the focus somewhere else, it stays there.  The shared code is in two new small files, `focus.js` and `FocusBack.cs`, with no new packages or project references.  **Checks** - **Build:** passes. - **Tests:** all 4,081 tests in `Salon.UI.Tests` pass, including the new focus tests. I didn't run the whole first tier across all projects, so that is left to the `check` step. - **By keyboard, before the change:** at 1280 wide, Archive, Abort, New task and the folder picker all left the focus on the page's body. - **By keyboard, after the change:** at 1280 and 390 wide, each one landed on the right control, apart from the folder picker at 390.  **Not fully verified** - **Folder picker at 390:** the focus can still end on the page's body. It should land on the Menu button, but a later redraw of the header can replace that button. This also happened with my change to Add repository switched off, so I didn't fix it here. - **Focus moved during an act:** the made-up pages finish acts instantly, so I couldn't try this by keyboard. A test covers it with the browser's answer faked, and `focus.js` has no browser test of its own.  **The same fault elsewhere (not fixed)** - `Toolbar.razor` also drops the focus when one of its questions or fields closes. I found this by reading the code, and left the file alone for SAL-PL-79 and SAL-PL-81. I didn't check `ConversationView.razor` for it. - Listener Remove and Promote, acts such as Pause that turn into another button, and the "Add repository" button on an empty Tasks page remove their own button and drop the focus. These are also from reading the code.  **Suggested sentence for `docs/salon/manual/page.md`:** "When a dialog or form closes, the keyboard focus goes back to the control that opened it, or, where that is gone, to the nearest that stands in its place; it is not moved if the person has put it elsewhere." | 341883 | 18c3019c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Menu button loses the focus by itself at 390 wide   In `specialist-operations` at `/list`, 390 wide, I opened the drawer with Menu and pressed Escape, with no dialog opened. The focus was on Menu at once and on the page's body 3 seconds later. After the folder picker is closed the same thing happens: in scene `quiet-task` the focus was on Menu 100 ms after Cancel and on the body 1.5 seconds later; in `specialist-operations` it was already on the body at 100 to 300 ms. So `AddRepository.razor` and the watcher in `drawer.js` are not the cause. Something redraws or replaces the button that `Sidebar.razor` puts in the header through `SectionContent`/`SectionOutlet`; I did not find what triggers it. Until it is mended, a keyboard user on a narrow window still loses their place after closing the picker or the drawer. - follow-up: focus.js has no test in the browser   AGENTS.md says the page's scripts are tested in `tests/Salon.Engine.Tests/Scripts/`. `held` and `reveal` in `focus.js` are only faked in `Salon.UI.Tests`, which is where the task told the author to put the tests. A small script test would hold two things: `held` is true with the focus in another box and false once the focused element is removed, and `reveal` scrolls a refusal below the edge into view. - follow-up: Fallback to Add listener for a lost row is untested   `Opener` in `SpecialistListeners.razor` returns `_addButton` when the edited listener is no longer among the rules. The task asks for this. The code reads correctly, but no test removes the row while its Edit form is open and then closes the form. - unverified: Focus moved to the command bar while an act runs   The made-up pages finish an act at once, so I could not move the focus during one in the browser. `SpecialistFocusElsewhereTests` covers only the listener form's Cancel, with the answer of `held` faked. From reading, the Archive, Abort, Set, New task and folder picker paths all go through the same `GiveBackAsync` check. - unverified: Not tried in the browser: backdrop, abort done, row gone   `look` clicks the middle of an element, so a press on the backdrop itself could not be made; bUnit tests cover it for Archive, New task and the picker. I did not confirm a finished Abort separately from a cancelled one, nor an Edit whose row had gone. Preview rescan was opened and closed at 1280 only, and a refused Set was looked at only at 1280 x 900. | 206824 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,470 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 38, `list_files` 2, `build` 7, `look` 18, `test` 8, `report` 6, 1 refused
- review attempt 1: `read_file` 15, `build` 1, `search_files` 8, `look` 13, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 32 min in all to start or for the machine's resources
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Menu button loses the focus by itself at 390 wide   In `specialist-operations` at `/list`, 390 wide, I opened the drawer with Menu and pressed Escape, with no dialog opened. The focus was on Menu at once and on the page's body 3 seconds later. After the folder picker is closed the same thing happens: in scene `quiet-task` the focus was on Menu 100 ms after Cancel and on the body 1.5 seconds later; in `specialist-operations` it was already on the body at 100 to 300 ms. So `AddRepository.razor` and the watcher in `drawer.js` are not the cause. Something redraws or replaces the button that `Sidebar.razor` puts in the header through `SectionContent`/`SectionOutlet`; I did not find what triggers it. Until it is mended, a keyboard user on a narrow window still loses their place after closing the picker or the drawer. - follow-up: focus.js has no test in the browser   AGENTS.md says the page's scripts are tested in `tests/Salon.Engine.Tests/Scripts/`. `held` and `reveal` in `focus.js` are only faked in `Salon.UI.Tests`, which is where the task told the author to put the tests. A small script test would hold two things: `held` is true with the focus in another box and false once the focused element is removed, and `reveal` scrolls a refusal below the edge into view. - follow-up: Fallback to Add listener for a lost row is untested   `Opener` in `SpecialistListeners.razor` returns `_addButton` when the edited listener is no longer among the rules. The task asks for this. The code reads correctly, but no test removes the row while its Edit form is open and then closes the form. - unverified: Focus moved to the command bar while an act runs   The made-up pages finish an act at once, so I could not move the focus during one in the browser. `SpecialistFocusElsewhereTests` covers only the listener form's Cancel, with the answer of `held` faked. From reading, the Archive, Abort, Set, New task and folder picker paths all go through the same `GiveBackAsync` check. - unverified: Not tried in the browser: backdrop, abort done, row gone   `look` clicks the middle of an element, so a press on the backdrop itself could not be made; bUnit tests cover it for Archive, New task and the picker. I did not confirm a finished Abort separately from a cancelled one, nor an Edit whose row had gone. Preview rescan was opened and closed at 1280 only, and a refused Set was looked at only at 1280 x 900."

## Files reported changed

- `src/Salon.UI/Components/AddRepository.razor`
- `src/Salon.UI/Components/FocusBack.cs`
- `src/Salon.UI/Components/SpecialistToolbar.razor`
- `src/Salon.UI/Components/StartTask.razor`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `src/Salon.UI/wwwroot/drawer.js`
- `src/Salon.UI/wwwroot/focus.js`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/FolderTests.cs`
- `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`
- `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`
