---
task: 20261228-0945-reviewed
address: SAL-TK-1067
workflow: reviewed
steps: SAL-PL-96d
stopped: reviewed
started: 2026-12-27T22:45:17Z
ended: 2026-12-28T00:32:27Z
branch: sal/tk-1067
base: 006b0ad598b52b06dcae06e863c6f26ac345dd63
tokens: 1045866
by-model: claude-opus-5-6=230280, claude-sonnet-5-6=585306
budget: 0
---

# Task 20261228-0945-reviewed

## Task

> Build the Archive dialog: one repository's finished work and its put-away tasks, opened by the Archive control on the plane.
>
> ## Settled
> - By the person: the dialog opens on finished tasks and ended plans. A filter shows the tasks put away, which can be brought back there.
> - The dialog holds one repository, the one whose control was pressed. It lists every finished task that does not stay, also a task of a plan, even where that plan is still on the plane.
> - The control stays in every region and shows the word "Archive" and no count.
> - SAL-PL-96e runs at the same time and changes how the Desk's and a Specialist's marks are drawn (`PersistentMark`, `PlaneMark`, `PlaneKey`, headings and list rows). Leave those alone, and the documents' text on names and on "an agent that lasts".
>
> ## Where to start
> - `src/Salon.UI/Plane/Plane.razor`: the `<g class="archive">` control, `OpenList`, its use in `OnKey`, `Archived()`, `ArchiveFor` and `Standing`. The control's role and spoken name now say that it leads to the list.
> - `src/Salon.Core/WorldView.cs`: `Stays(node)` is the function of SAL-PL-96b. Ask it about each task and plan of the repository. Do not use `Left` in `Plane.razor` for the list: it answers by the plan that holds a task.
> - `src/Salon.UI/Bar.cs`: `Wanted` and `Holds` are the word matching. `Find` itself stops at 12 results and gives none for no words, so share the matching and do not call `Find`. `Archived` gives all for no words and keeps the order it is given.
> - `src/Salon.UI/Components/LongText.razor`: the dialog to follow.
> - `src/Salon.UI/Components/Toolbar.razor`: `ArchiveAsync` and `SendArchiveAsync` show how Unarchive is sent, through `Sent` with `ArchiveKey`. `Acts.For` in `src/Salon.UI/Acts.cs` says when it is offered.
> - `PickAsync` in `src/Salon.UI/Layout/CommandBar.razor`: how `/find` opens a put-away task.
> - `src/Salon.UI/wwwroot/detail.js`: `over`, `sync`, `stepBetween` and `guard`. `src/Salon.UI/World/WorldFrame.razor`: `LeavingAsync` and `WriteAddress`.
> - `src/Salon.Mock/Scenes.cs`: `SixtyFinished`. `MockWorld` keeps the put-away tasks in `_archived`.
>
> ## Points to get right
> - **Focus.** The control is an SVG group with no tab stop. The keyboard's focus is on the plane, which names the control by `aria-activedescendant`, and only while `Session.Focus` is a thing that has left the plane. So after a press by pointer, focusing the plane alone does not return the focus to the control. After the dialog closes, whether it was opened by pointer or by key, the control has the focus and Enter or Space opens the dialog again, and does not act on another `Session.Focus`.
> - **Keys and presses.** None made in the dialog may reach the plane, which has handlers of its own.
> - **Back.** `over()` already closes any `.modal-backdrop` by a click on it, but only a chat gets a history entry (`salonChat`), so with nothing selected a Back would leave the page. Give the dialog an entry by the same means. Check these cases:
>   - Forward onto a left entry opens the chat today (`[data-bar-open]`). It must not open the chat where the entry was the dialog's.
>   - Closing by Escape, Close or the backdrop takes the entry away.
>   - A row press that closes the dialog and moves the page leaves the new screen one Back from the screen before, both for a column and for a task's own page, which has no `.world`.
>   - The chat's behaviour stays as its tests say.
> - **The feed changes while the dialog is open.** A task that ends or is brought back shows at once, and the search text, the filter and the number of rows drawn stay.
> - **After Unarchive** the row goes, so the focus needs a place inside the dialog.
> - **An empty group, an empty filter and a search with no match** each say so.
>
> ## Documents
> - `docs/salon/styles/layout.md`: "The page" (the archived-task rule), "The plane" (the Archive control's bullet, which says it opens the list) and "Width" ("One thing lies over the page at a time", and the bullet on a chat's place in the history).
> - `docs/salon/manual/page.md`: "Finished work leaves the plane", "Archived tasks", and the sentence on what lies over the page in the drawer's paragraph. Say in the scene list that `sixty-finished` has put-away tasks.
>
> ## Tests to copy
> - `tests/Salon.UI.Tests/ArchiveTests.cs`: `ColumnArchiveTests` for a page over a mock scene with commands, and `An_archived_task_on_a_host_with_no_commands_says_so_and_offers_no_button`.
> - `tests/Salon.UI.Tests/PlaneFollowTests.cs`: `A_finished_task_that_has_focus_is_stood_for_by_the_Archive_control_and_a_key_opens_the_list` expects the list, so change it to the dialog.
> - `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`: the cases on a chat's entry, for the same cases with the dialog.
> - `tests/Salon.Engine.Tests/Scripts/ChatPageTests.cs` with its `MockPageServer`: a browser test against the served page. Use it for the focus and for Back, because `DetailScriptTests` stands in for the router.
>
> These browser tests carry the process tier, which no check of this task runs. The author and the reviewer each run `DetailScriptTests`, `ChatPageTests` and the new browser tests, and give the counts, or say plainly that they could not.
>
> The step's line, as the user approved it: **The Archive dialog.** The Archive control opens a dialog of one repository's finished work, in place of the list. The dialog shows the ended plans and the finished tasks that the plane leaves out, newest first, by the function of SAL-PL-96b. A search field narrows both by name, address and what was asked, with the word matching of `Bar.Find`. Each group draws 50 rows and a button for more, so that thousands of tasks stay usable. Pressing the row of an ended plan or a finished task closes the dialog and opens the thing's column, on a narrow window too. A filter "Put away" shows, in place of the ended plans and finished tasks, the tasks of `ITaskFeed.Archived` for the repository, newest first. The search field narrows the put-away tasks too, by `Bar.Archived`, and the 50 rows and the button for more hold for them too. A put-away task has no column: pressing its row closes the dialog and opens the task's page at full width (`Format.Address`), as `/find` does. Each put-away row also has Unarchive (`ITaskCommands.ArchiveAsync` with `false`), offered where the toolbar offers Unarchive, by `Stands.Archived` in `Acts.cs`, and not offered on a server with no commands. A refusal is said in the dialog. Give the mock scene `sixty-finished` a few put-away tasks. Follow `Components/LongText.razor` for `aria-modal`, the focus turns, Escape and the focus returned to the control. On a narrow window the dialog is one of the things of which one lies over the page at a time, and the browser's Back closes the dialog, keeps the screen beneath and leaves no press of Back that does nothing, by the means `wwwroot/detail.js` uses for a chat. In `docs/salon/styles/layout.md`, change "An archived task is in no list, count or skin" to say that an archived task is in no list but this dialog, and in no count or skin, and add the dialog to "Width". Say the same in `docs/salon/manual/page.md`. Tests are to catch a finished task or ended plan of the world that is neither on the plane nor in the dialog, a task of another repository in the dialog, more than 50 rows drawn at first, a put-away task that a press on its row does not open, and an Unarchive offered on a server with no commands. A headless browser test is to catch a Back that leaves the page while the dialog is open, and focus that does not return to the control. Look in light and dark at 1280 x 720 and 390 x 844 at `sixty-finished` and `plan-among-finished`, and say in the account what was seen.
>
> This is step SAL-PL-96d of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Archive control on the plane now opens the Archive dialog instead of the repository's list. `SAL-PL-96d` is ticked as built whole.  **What it does** - It shows that repository's ended plans and finished tasks, newest first, with search and 50 rows at a time. - "Put away" shows the archived tasks, with Unarchive where the server takes commands. - Focus returns to the control when the dialog closes, and Back closes the dialog without leaving the page. - `sixty-finished` now has four archived tasks, and `layout.md` and `page.md` are updated.  **A fault found and fixed:** on a narrow window, opening an archived task from the dialog needed an extra Back. The plane, while being left, wrote `?at=demo` onto the task page's address and added a history entry. The fix is in `World/WorldFrame.razor`. Opening an archived task with `/find` should have had the same fault, but I did not check that separately.  **Tests** - `Salon.UI.Tests`: 4585 passed. - `DetailScriptTests`: 22 passed, including the new dialog cases. - `ChatPageTests`: 1 passed. - `ArchivePageTests` (new browser tests for Back and focus): 4 passed. - `RealUseTests` passed. I did not run the rest of the other test projects.  Two tests that expected the control to open the list were changed. The one in `PlaneFollowTests` now expects the dialog. The one in `OutlineTests` was removed, and the new dialog tests replace it.  **Looks:** I looked at `sixty-finished` and `plan-among-finished`, light and dark, at 1280 × 720 and 390 × 844. - The dialog fits at both sizes, and its list scrolls with the search field and Close staying in view. - On the narrow window, archived rows put the task id under the name, with Unarchive beside it. - Neither scene has an ended plan, so that group only showed "No ended plans." - After closing by pointer, the control shows no focus ring, though Enter and Space still open the dialog.  **Outside the plan's file list:** `tests/Salon.Core.Tests/RealUseTests.cs` needed `ArchivePageTests` added to its list of classes that start the real `salon`. No package or project references were added. | 506269 | 48a34eb2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A row opened on a wide window leaves no keyboard focus   On a wide window, pressing the row of an ended plan or a finished task closes the dialog and leaves the focus on the page's body.      Seen with look at 1280 x 720:   - `sixty-finished`, by key: Archive control, Tab x4 to the first row, Enter. The column and the task's scene open, and `focus` says "nothing is focused: focus is on the page's body". ArrowRight and then Escape after it do nothing: the plane never hears them, so Escape does not leave the scene.   - `finished-plans`, by pointer on the first ended plan: the same.      Cause: `ArchiveDialog.OpenAsync` calls `CloseAsync(toControl: false)`, and `Plane.ArchiveClosed` sets `_takeFocus` only where `toControl` is true. The dialog held the focus, and nothing takes it when the dialog goes. At 390 x 844 it is right, because detail.js puts the focus on the column's Back.      The task says the control has the focus after the dialog closes, and docs/salon/manual/page.md ("When a dialog or form closes, the keyboard focus goes back to the control that opened it, or, where that is gone, to the nearest that stands in its place") says the same of every dialog. Here the view passes into the opened thing's scene, where the control is not drawn, so the plane itself is the nearest: focus `.plane` after a row that selects a node, without setting `_returned`, so that the arrows and Escape act on the scene.      Keep the narrow window as it is: the focus must still end on the column's Back there. `FocusBack.GiveBackAsync` focuses only where nothing else holds the focus. Add a test that fails today: after a row is opened on a wide window, `document.activeElement` is the plane. ArchivePageTests runs at 390 wide only, so it needs a wide visit. - follow-up: Unarchive may take the focus from the search field   Found by reading, not reproduced. In `ArchiveDialog.OnAfterRenderAsync`, once the task in `_leaving` has left `Tasks.Archived`, `_body` is focused whatever has the focus by then. Someone who presses Unarchive and goes on to type in the search field before the feed has changed would lose the field in mid-word. `FocusBack.GiveBackAsync` focuses only where the focus was lost.      The move of the focus to the list after Unarchive works (seen with look at 390 x 844: focus on the list's body), but no test holds it: `A_task_brought_back_leaves_the_put_away_list` checks the rows only. | 262802 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The Archive control on the plane now opens the Archive dialog instead of the repository's list, and `SAL-PL-96d` is ticked as built whole.  **What it does** - The dialog shows that repository's ended plans and finished tasks, newest first, with search and 50 rows at a time. - "Put away" shows the archived tasks, with Unarchive where the server takes commands. - On Close or Escape the focus returns to the control, and on a narrow window Back closes the dialog without leaving the page. - `sixty-finished` now has four archived tasks, and `layout.md` and `page.md` are updated.  **Fixed after review** - **Wide window:** opening a row left no keyboard focus. The plane now takes it, so arrows and Escape act on the opened scene. On a narrow window the focus still ends on the column's Back. - **After Unarchive:** the list now takes the focus only if nothing else holds it, so it can't pull you out of the search field.  **Also fixed earlier:** on a narrow window, opening an archived task from the dialog needed an extra Back. The fix is in `World/WorldFrame.razor`. Opening an archived task with `/find` should have had the same fault, but I did not check that separately.  **Tests** - `Salon.UI.Tests`: 4585 passed. - Browser tests: 29 passed (`DetailScriptTests` 22, `ChatPageTests` 1, `ArchivePageTests` 6). - `RealUseTests` and `TestTierTests` passed. I did not run the rest of the other test projects. - The new wide-window test fails without the fix. - No test covers keeping the focus in the search field after Unarchive, because the made-up server answers too fast to reproduce it.  Two older tests expected the control to open the list. The one in `PlaneFollowTests` now expects the dialog, and the one in `OutlineTests` was removed in favour of the new dialog tests.  **Looks** - In the first attempt I looked at `sixty-finished` and `plan-among-finished`, light and dark, at 1280 × 720 and 390 × 844. - The dialog fitted at both sizes, and its list scrolled with the search field and Close staying in view. - On the narrow window, archived rows put the task id under the name, with Unarchive beside it. - Neither scene has an ended plan, so that group only showed "No ended plans." - After closing by pointer, the control shows no focus ring, though Enter and Space still open the dialog. - This time I looked again at `sixty-finished`, light, at 1280 × 720. After opening a row the focus was on the plane, and Escape returned to the top view.  **Outside the plan's file list:** `tests/Salon.Core.Tests/RealUseTests.cs` needed `ArchivePageTests` added to its list of classes that start the real `salon`. No package or project references were added. | 79037 | ce22c498 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Fast Shift+Tab leaves the Archive dialog for the plane   Seen with look on `sixty-finished`, 1280 x 720: open the dialog, press Shift+Tab three times with no pause, and the focus is on the plane behind it. With 400 ms between the presses it turns to Close as it should. Cause: the `focus-turn` spans in `ArchiveDialog.razor` move the focus only after a round trip to the server, so a second Shift+Tab can pass the span first. `LongText.razor`, which the task said to follow, uses the same spans, so a mend belongs in a script that both dialogs share (or `inert` on what lies beneath). - follow-up: Show more by key sends the reader back to the first row   Seen with look on `sixty-finished`, 1280 x 720: Enter on "Show more finished tasks" draws the last 10 rows, the button goes, and the focus moves to the list's body. The next Tab lands on DEM-TK-1, so a person at the keyboard must pass 50 rows again to reach the new ones. The focus does stay in the dialog. Focusing the first new row in `More` would spare this. - unverified: Focus kept in the search field after Unarchive   The earlier follow-up is mended by reading: `ArchiveDialog.OnAfterRenderAsync` now uses `Script.GiveBackAsync(_body)`, which moves the focus only where nothing holds it. The mock feed changes at once, so neither look nor a test reached the moment between the press and the feed's change. To check on a real server: press Unarchive, click the search field at once and type. The words should all land in the field. | 197758 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,363 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,363 tests passed

## Tool calls

- implement attempt 1: `read_file` 74, `search_files` 66, `list_files` 1, `build` 12, `test` 8, `look` 8, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 22, `build` 1, `test` 1, `search_files` 8, `look` 6
- implement attempt 2: `search_files` 11, `read_file` 8, `list_files` 1, `build` 2, `test` 4, `look` 1
- review attempt 2: `read_file` 20, `build` 1, `test` 2, `search_files` 4, `look` 7

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 167562, 176341
- waited: 1 h 11 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Fast Shift+Tab leaves the Archive dialog for the plane   Seen with look on `sixty-finished`, 1280 x 720: open the dialog, press Shift+Tab three times with no pause, and the focus is on the plane behind it. With 400 ms between the presses it turns to Close as it should. Cause: the `focus-turn` spans in `ArchiveDialog.razor` move the focus only after a round trip to the server, so a second Shift+Tab can pass the span first. `LongText.razor`, which the task said to follow, uses the same spans, so a mend belongs in a script that both dialogs share (or `inert` on what lies beneath). - follow-up: Show more by key sends the reader back to the first row   Seen with look on `sixty-finished`, 1280 x 720: Enter on "Show more finished tasks" draws the last 10 rows, the button goes, and the focus moves to the list's body. The next Tab lands on DEM-TK-1, so a person at the keyboard must pass 50 rows again to reach the new ones. The focus does stay in the dialog. Focusing the first new row in `More` would spare this. - unverified: Focus kept in the search field after Unarchive   The earlier follow-up is mended by reading: `ArchiveDialog.OnAfterRenderAsync` now uses `Script.GiveBackAsync(_body)`, which moves the focus only where nothing holds it. The mock feed changes at once, so neither look nor a test reached the moment between the press and the feed's change. To check on a real server: press Unarchive, click the search field at once and type. The words should all land in the field."

Said by agents, in their own words:

- implement attempt 1:
  > Waiting for the machine's memory and processors: one build and one test call each waited 5 minutes without starting, and the build started only after about 15 minutes in line. It took a large part of a 30-minute attempt while a browser test failure was being traced. Not counting queue time against the limit would spare it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Bar.cs`
- `src/Salon.UI/Components/ArchiveDialog.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/WorldFrame.razor`
- `src/Salon.UI/wwwroot/detail.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Engine.Tests/Scripts/ArchivePageTests.cs`
- `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`
- `tests/Salon.UI.Tests/ArchiveDialogTests.cs`
- `tests/Salon.UI.Tests/OutlineTests.cs`
- `tests/Salon.UI.Tests/PlaneFollowTests.cs`
