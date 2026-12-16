---
task: 20261217-0101-reviewed
address: SAL-TK-499
workflow: reviewed
steps: SAL-PL-41d
stopped: reviewed
started: 2026-12-16T14:01:55Z
ended: 2026-12-16T14:33:03Z
branch: sal/tk-499
base: 2d034d778b87b2354d7bbf0437b287f981b082f5
tokens: 586720
by-model: claude-opus-5-5=79003, claude-sonnet-5-5=428714
budget: 0
---

# Task 20261217-0101-reviewed

## Task

> Goal of the plan: keep the selection in sight when switching views. This step: on entering the List (/list or /r/<key>) from the plane or a deep link (?at=<node id>), the selected row is shown.
>
> Wanted:
> - On entry, the selected row's ancestors and, where it is in one, its history group of finished plans are opened.
> - The selected row is scrolled into view once.
> - After that the reader's scrolling and folding are respected across feed changes. A refresh must never pull the reader back to the selection or reopen what they folded.
>
> Where things stand, under src/Salon.UI (SAL-PL-41c added grouping and the history fold):
> - World/Outline.razor draws the rows and the history fold. Row ids come from `RowId`.
> - WorldSession.cs: `_opened`, `IsOpened`, `_history`, `HistoryShown`, `ToggleHistory`, `OnHistory`, `Show` (feed changes), `Select`, and `Tell`, which unfolds history around the focus. Note that `IsOpened` counts every ancestor of the selection and of the focus as open, so folding such an ancestor may have no effect today. Make the reader's folding hold, without changing how the plane moves (Plane.razor uses the same session).
> - World/WorldFrame.razor: takes `?at=` into the session, carries the selection across the view switch, and writes the address with `replace`.
> - Pages/TasksPage.razor and Pages/RepositoryPage.razor host the Outline. `.world-skin` is the scrolling box on desktop; up to 640 px the layout differs, so check where scrolling happens there.
> - A deep link may be opened before the row exists in the feed; scroll when it first appears, and still only once.
> - Scrolling needs the browser. If you add or change a script, put it under wwwroot and test it through the existing browser suite (tests/Salon.Engine.Tests/Scripts).
>
> Check: walk a nested, finished selection from the plane into the list, switch views twice, and check Back, focus, the recipient shown in the command bar, and the URL. Test that a feed refresh after the reader has scrolled away or folded leaves both as they are (tests/Salon.UI.Tests: OutlineTests.cs, WorldSessionTests.cs; the browser suite for scrolling). Use Salon.Mock scenes and add missing states, including a list long enough to scroll.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed behaviour with pointer and keyboard. Run the relevant first-tier tests.
>
> Documents: update docs/salon/manual/page.md where behaviour changes, and record the design decision in section 3 of docs/salon/design.md. Any words on the page are plain and short.
>
> Your account gives, for each check, the scene, steps and result, and names any view you did not look at.
>
> The step's line, as the user approved it: **Reveal the selected list row.** In World/ and the existing list navigation code, open the selected row’s ancestors and history group on entry from Plane or a deep link. Scroll the selected row into view once. Respect later scrolling and folding across feed changes. Walk a nested finished selection, switch skins twice and check Back, focus, recipient and URL. Test that a refresh cannot pull the reader back to the selection.
>
> This is step SAL-PL-41d of the plan in docs/salon/plans/SAL-PL-41-plane-and-list.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-41d` is built and ticked: entering the List from the plane or a `?at=` link now opens the way to the selected row and scrolls it into view once. After that, what you fold stays folded and feed changes don't scroll you back.  **What changed** - **Folding:** the List now records what you close, so you can fold an ancestor of the selection and it stays closed until you select something anew. The plane behaves as before. - **Late rows:** a deep link opened before its row arrives scrolls when the row appears. - **Additions:** a new script, `wwwroot/outline.js`, a `long-history` mock scene (30 finished plans and one nested finished task), tests, and notes in `docs/salon/manual/page.md` and section 3 of `docs/salon/design.md`. No packages or project references were added.  **Checks in the browser** (all in `long-history`; pictures were taken as light or dark as stated)  \| Steps \| View \| Result \| \|---\|---\|---\| \| Deep link to the last finished plan \| 1280×720 light and dark; 390×844 dark \| Finished group open, row in view \| \| Plane to List on that plan, through the View menu \| 1280×720 and 390×844, light \| Row in view \| \| Plane to List on the nested finished task \| 1280×720 light \| Ancestors and group open, task row in view \| \| Select the nested task, then List → Plane → List twice \| 1280×1500 light \| Selection, details column and recipient ("Desk in demo") carried over \| \| Fold the selected plan with the pointer, then let the feed run \| 390×844 dark \| Stayed folded, with no scroll back \| \| Fold the finished group, then press Enter on its heading \| 1280×1500 dark \| Stayed folded until Enter reopened it \|  On narrow screens the sidebar takes the upper half of the window, and the list scrolls in the space below it.  **Tests:** the build passes, and the first-tier Core (2,138) and UI (3,366) tests pass. The new browser test for scrolling passed when run by name. UI tests cover a feed refresh after folding and the single reveal of a late row. The browser test covers not moving a row that is already visible.  **Not checked** - I did not walk Back or read the URL after switching views. The code that writes the address is unchanged. - I did not look at the narrow view after folding the finished group.  **Left as it is** - After entry, keyboard focus is still on the page heading, as before. The first Tab goes to "New task" and the page scrolls back up to it. - From the code, arrow keys in the List don't scroll to the focused row. That is outside this step. - A row that was open only because it held the selection still closes when you select something else. | 308109 | 5d1fd3f9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: List history fold now changes how the plane's keys move   `Tell()` in src/Salon.UI/WorldSession.cs now moves Focus to the holder and sets OnHistory whenever the focus is on a finished plan whose holder is in `_historyFolded`. `Tell()` runs after every `Move`, and the plane's keys go through `Session.Press` → `Move` → `Tell` (Plane.razor:795). The session is shared between skins. So after the reader folds the finished plans in the list, for example on entering with a finished selection (which opens the group) and then clicking its heading, and then switches to the plane, an arrow key that would land on a finished plan sends the focus back to the repository instead. Finished plans can then not be reached by keyboard on the plane. The task said: "Make the reader's folding hold, without changing how the plane moves." Only the list's own movement (`PressListed`/`MoveListed`, and `Show` while the list is drawn) should send focus to the folded heading. One fix: keep the redirect out of `Tell` and do it in the list's paths only, much as `IsListOpen` keeps `_folded` away from `IsOpened`. Add a WorldSessionTests row that folds history, then calls `Press("ArrowRight")` onto a finished plan and expects the focus to be on that plan. - unverified: Back and the URL after switching views were not walked   The task's check asks for Back, focus, the recipient and the URL to be checked after switching views twice. The author's account says Back and the URL were not walked. WorldFrame.razor is unchanged, and `Address()` carries `?at=` with `replace`, so the risk is low, but the check was asked for. I did not walk it either: `look` does not show the address bar. - note: The rest of the change reads correct   `Reveal()` in `Select` opens the ancestors and the history group again on every entry, because WorldFrame.OnInitialized re-selects `At`. Outline.OnAfterRenderAsync scrolls once, and for a late row it selects the row when it arrives and then scrolls. `IsListOpen` keeps `_folded` away from the plane's `IsOpened`, and `Open` is called only from the list's twist. In OutlineRevealTests, the checks that a refresh calls `reveal` no more times and that a fold survives a refresh test what was asked. The browser test is marked process. The plan's tick on SAL-PL-41d matches what was built, apart from the finding above. | 98894 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-41d` is built and ticked in the plan. Entering the List from the plane or a `?at=` link opens the way to the selected row and scrolls it into view once. After that, what you fold stays folded and feed changes don't scroll you back.  **The review's finding is fixed.** Folding the finished plans in the List no longer changes how the plane's keys move. Arrow keys on the plane reach finished plans again. If you then switch to the List, it shows the keyboard on the folded "Finished" heading. A new `WorldSessionTests` test covers this.  **What changed** - **Folding:** the List records what you close, so an ancestor of the selection stays closed until you select something anew. The plane is unaffected. - **Late rows:** a deep link opened before its row arrives scrolls when the row appears. - **Additions:** a new script, `wwwroot/outline.js`, a `long-history` mock scene (30 finished plans and one nested finished task), tests, and notes in `docs/salon/manual/page.md` and section 3 of `docs/salon/design.md`. No packages or project references were added.  **Tests:** the build and the first-tier tests passed. The browser test for scrolling passed when run by name.  **Checks in the browser** (all in `long-history`)  The first six rows were walked on the previous attempt. This attempt's fix only changes where the List draws the keyboard when it is under a folded heading.  \| Steps \| View \| Result \| \|---\|---\|---\| \| Deep link to the last finished plan \| 1280×720 light and dark; 390×844 dark \| Finished group open, row in view \| \| Plane → List on that plan, through the View menu \| 1280×720 and 390×844, light \| Row in view \| \| Plane → List on the nested finished task \| 1280×720 light \| Ancestors and group open, task row in view \| \| Select the nested task, then List → Plane → List twice \| 1280×1500 light \| Selection, details column and recipient ("Desk in demo") carried over \| \| Fold the selected plan with the pointer, then let the feed run \| 390×844 dark \| Stayed folded, no scroll back \| \| Fold the finished group, then press Enter on its heading \| 1280×1500 dark \| Stayed folded until Enter reopened it \| \| Plane → List → Plane → List on the last finished plan (this attempt) \| 1280×720 light \| Selection, recipient and row kept \| \| Scroll up, fold the finished group, then press Enter (this attempt) \| 390×844 light \| Folded with focus on its heading; Enter reopened it \|  On narrow screens the sidebar takes the upper half of the window, and the List scrolls in the space below it.  **Not checked** - **Back:** `look` has no Back step and ignored Alt+Left. From the code, Back should return to the previous view with its `?at=`. - **URL:** `look` doesn't show the address bar. Existing tests cover the View links carrying `?at=` and the selection replacing the address entry. - **Dark narrow view:** I didn't look at it after folding the finished group.  **Left as it is** - After entry, keyboard focus is still on the page heading. The first Tab goes to "New task" and the page scrolls back up to it. - From the code, arrow keys in the List don't scroll to the focused row. That is outside this step. - A row that was open only because it held the selection still closes when you select something else. | 120605 | 080f7436 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Mended: the plane's keys reach folded finished plans   `Tell()` in src/Salon.UI/WorldSession.cs no longer moves the focus to the holder. It now only skips opening history the reader folded. The list works out where to draw the keyboard from the new `ListRow`, which gives the folded heading over a hidden focus. `PressListed` moves the focus to that heading before it handles a key, so only the list's own keys redirect. `OnHistory` is now private. The new test `The_planes_keys_reach_a_finished_plan_the_list_has_folded_and_the_list_stands_on_its_heading` folds the history, presses ArrowLeft through `Press` onto the finished plan, and expects the focus to stay there. It would fail under the old `Tell`, so it tests what was asked. WorldSessionTests and the Outline tests pass: 126 tests in Salon.UI.Tests. - unverified: Back and the URL after two view switches not walked   The author could not walk these and neither could I, because `look` has no Back step and does not show the address bar. WorldFrame.razor is unchanged and writes `?at=` with `replace`, so the risk is low. I did not look at the page again this round, since the fix changes only which row the list marks as focused. - note: Docs match the fix   The new sentences in page.md and design.md §3 say what the code now does: only the list puts the keyboard on a folded heading, and the plane is unaffected. The tick on SAL-PL-41d matches what was built. | 59112 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,096 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,097 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 43, `list_files` 2, `build` 3, `test` 3, `look` 15, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 5, `search_files` 3
- implement attempt 2: `search_files` 16, `read_file` 17, `build` 1, `test` 3, `look` 3
- review attempt 2: `read_file` 2, `search_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 120605 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Mended: the plane's keys reach folded finished plans   `Tell()` in src/Salon.UI/WorldSession.cs no longer moves the focus to the holder. It now only skips opening history the reader folded. The list works out where to draw the keyboard from the new `ListRow`, which gives the folded heading over a hidden focus. `PressListed` moves the focus to that heading before it handles a key, so only the list's own keys redirect. `OnHistory` is now private. The new test `The_planes_keys_reach_a_finished_plan_the_list_has_folded_and_the_list_stands_on_its_heading` folds the history, presses ArrowLeft through `Press` onto the finished plan, and expects the focus to stay there. It would fail under the old `Tell`, so it tests what was asked. WorldSessionTests and the Outline tests pass: 126 tests in Salon.UI.Tests. - unverified: Back and the URL after two view switches not walked   The author could not walk these and neither could I, because `look` has no Back step and does not show the address bar. WorldFrame.razor is unchanged and writes `?at=` with `replace`, so the risk is low. I did not look at the page again this round, since the fix changes only which row the list marks as focused. - note: Docs match the fix   The new sentences in page.md and design.md §3 say what the code now does: only the list puts the keyboard on a folded heading, and the plane is unaffected. The tick on SAL-PL-41d matches what was built."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Pages/RepositoryPage.razor`
- `src/Salon.UI/Pages/TasksPage.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/outline.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/OutlineScriptTests.cs`
- `tests/Salon.UI.Tests/OutlineTests.cs`
- `tests/Salon.UI.Tests/WorldSessionTests.cs`
