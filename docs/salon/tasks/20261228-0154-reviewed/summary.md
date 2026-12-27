---
task: 20261228-0154-reviewed
address: SAL-TK-1061
workflow: reviewed
stopped: gate
started: 2026-12-27T14:54:03Z
ended: 2026-12-27T15:27:37Z
branch: sal/tk-1061
base: 2f0692b4278c1d56fb96fd9b3054dcf2ae74ac7b
tokens: 244524
by-model: claude-opus-5-6=70914, claude-sonnet-5-6=102696
budget: 0
---

# Task 20261228-0154-reviewed

## Task

> The feedback dialog keeps one draft for the whole browser, so two tabs can have the same draft open. If one tab sends it, discards it or removes its picture, Send in the other tab stores the words without the picture that its dialog still shows. The picture is lost and the person is not told. This was found by reading the code; nobody has reproduced it.
>
> ## The cause, as read
>
> In `src/Salon.UI/wwwroot/feedback.js`:
> - The draft is in `localStorage`, which all tabs share, and names its picture by id. The bytes are in IndexedDB, one picture for the browser. Nothing listens for a change made by another tab.
> - `pictured()`, which the server asks at Send, goes by `load()`, and `load()` goes by the stored draft alone. Where the stored draft names no picture, `pictured()` returns false, and `AskPictureAsync` in `src/Salon.UI/Components/FeedbackModal.razor` then sends without one. It refuses the send only where `pictured()` throws.
> - `note()` sets the hidden box `[data-pictured]` from the stored draft too. If it runs after the other tab's change, for example after a file was refused, the box is emptied and the server does not ask the script at all.
> - If the other tab put a second picture in place of the first, Send takes the second while the dialog still shows the first.
>
> `draw()` puts the id of the picture on show in `dataset.id` of `[data-picture]`, which may be enough to tell that the dialog and the stored draft no longer agree.
>
> ## What must hold
>
> - Send never stores a piece without the picture that its dialog shows, nor with a different one.
> - Where that picture is no longer there, the send is refused, the dialog says so in `[data-picture-said]`, and the words, kind and place are kept, both in the dialog and in the stored draft. The branch of `pictured()` for bytes that were not kept already refuses in this way, but it writes `{ ...stored(), picture: undefined }`, which holds no words once the other tab has removed the draft.
> - After the refusal the dialog shows what the draft now holds. So the next Send goes through: without a picture where there is none, or with the second picture where the other tab chose one. The refusal does not remove that second picture.
> - A dialog that shows no picture sends its words as it does today. So do sending, discarding and removing a picture within one tab.
>
> Refusing at Send is enough. The tabs need not follow each other live.
>
> ## How to go about it
>
> Write the failing tests first, in `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, and run them on the script as it is. Start from `A_pasted_picture_is_there_after_Escape_and_a_reload_until_the_draft_is_dropped`, with its helpers `Paste`, `Shown`, `Attached` and `Holds`, and from `answer()` in `Hold`. Changing `localStorage` (key `salon feedback draft`) and IndexedDB from the page, without calling the script, stands in for the other tab. Cover:
> - the other tab removed the whole draft, as a send or a discard does;
> - it removed only the picture;
> - it put another picture in place of the first;
> - `note()` ran between the other tab's change and Send.
>
> If the tests show that the fault is not real, say so with what you ran, and change nothing.
>
> Keep the mend in `feedback.js`. `FeedbackModal.razor` already refuses when `pictured()` throws, and SAL-TK-1058 may be changing it.
>
> ## How to tell it is done
>
> The new tests fail before the mend and pass after it, and the other tests of `FeedbackScriptTests` and `LostLinkTests` still pass. Both classes are `Tier=process`, which the check step does not run. The author runs both and reports the results, including the failure before the mend. The reviewer runs both as well.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The fault was real, and Send no longer drops or swaps the picture the dialog shows. All 75 tests of `FeedbackScriptTests` and `LostLinkTests` pass on the final script.  **Before the mend**, I ran the five new cases on the unchanged script and all five failed:  \| Case \| Expected \| Got \| \|---\|---\|---\| \| Other tab removed the whole draft \| `refused` \| `false` (sent without the picture) \| \| Other tab removed only the picture \| `refused` \| `false` \| \| Other tab put a second picture in its place \| `refused` \| `true` (sent the second one) \| \| A file was refused after the other tab's change, so `note()` ran \| hidden box `1` \| empty, so the server would not ask \| \| Other tab replaced the picture between `pictured()` and `attached()` \| the first picture's 2000 bytes \| the second's 300 bytes \|  The last case is a second, narrower gap that the task did not list.  **The mend, all in `src/Salon.UI/wwwroot/feedback.js`:** - `draw()` now sets `dataset.id` as soon as the dialog shows a picture box, not only once the image is drawn. - `pictured()` refuses when that id no longer matches the stored draft. It writes the dialog's words, kind and place back, keeping any second picture, and redraws. It says "The picture was removed in another tab." or "…changed in another tab." - `note()` keeps the hidden box set while the dialog shows a picture, so the server still asks. - `attached()` returns the bytes of the picture that `pictured()` checked.  `FeedbackModal.razor` is unchanged, and no packages or references were added.  **Not verified:** I did not try it with two real tabs. The tests change `localStorage` and IndexedDB from the page to stand in for the other tab. I also did not run the full first-tier tests; the `check` step does that.  **Left for someone else:** `docs/salon/manual/page.md` is outside where I may write. After "The browser holds one draft." it should add: "Tabs share it. Where another tab has removed or changed the picture a dialog shows, Send there is refused and says so; the words, kind and place are kept, and the next Send takes the picture the draft then holds." | 102696 | 69071af9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A picture the dialog never showed can still be sent   The reverse of this task's fault, found by reading; the behaviour is the same before and after this change, and the task says a dialog that shows no picture is to send as it does today. Tab B's dialog is open with no picture. Tab A adds a picture to the shared draft. In tab B the person chooses a file that is refused (a GIF, say). choose() then runs note(), which sets [data-pictured] to 1 from stored()?.picture in src/Salon.UI/wwwroot/feedback.js. At the next Send the server asks pictured(); onShow() is undefined, so the new comparison is skipped, load() takes tab A's picture, and the piece is stored with a picture tab B never showed. Refusing where the stored draft names a picture and an open dialog shows none would close it. - follow-up: page.md does not say that tabs share the draft   docs/salon/manual/page.md, under Give feedback, says 'The browser holds one draft.' and nothing of a second tab. The author left it as outside the write scope and gave the wording in the implement result. I compared that wording with the code and it is accurate: Send is refused where another tab removed or changed the picture shown, the words, kind and place are kept, and the next Send takes the picture the draft then holds. - unverified: Not tried with two real tabs and the real server   The new tests stand in for the other tab by changing localStorage and IndexedDB, and call pictured() and attached() directly, as the task asked. To see it whole: open salon in two tabs, write feedback with a picture in the first, open the dialog in the second so that it shows the picture, and discard the draft in the first. Send in the second should store nothing, say 'The picture was removed in another tab.', keep the words and hide the picture. A second Send should store the words without a picture. | 141828 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,030 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `test` 3, `search_files` 1
- review attempt 1: `read_file` 4, `test` 1, `search_files` 3

## Friction

- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A picture the dialog never showed can still be sent   The reverse of this task's fault, found by reading; the behaviour is the same before and after this change, and the task says a dialog that shows no picture is to send as it does today. Tab B's dialog is open with no picture. Tab A adds a picture to the shared draft. In tab B the person chooses a file that is refused (a GIF, say). choose() then runs note(), which sets [data-pictured] to 1 from stored()?.picture in src/Salon.UI/wwwroot/feedback.js. At the next Send the server asks pictured(); onShow() is undefined, so the new comparison is skipped, load() takes tab A's picture, and the piece is stored with a picture tab B never showed. Refusing where the stored draft names a picture and an open dialog shows none would close it. - follow-up: page.md does not say that tabs share the draft   docs/salon/manual/page.md, under Give feedback, says 'The browser holds one draft.' and nothing of a second tab. The author left it as outside the write scope and gave the wording in the implement result. I compared that wording with the code and it is accurate: Send is refused where another tab removed or changed the picture shown, the words, kind and place are kept, and the next Send takes the picture the draft then holds. - unverified: Not tried with two real tabs and the real server   The new tests stand in for the other tab by changing localStorage and IndexedDB, and call pictured() and attached() directly, as the task asked. To see it whole: open salon in two tabs, write feedback with a picture in the first, open the dialog in the second so that it shows the picture, and discard the draft in the first. Send in the second should store nothing, say 'The picture was removed in another tab.', keep the words and hide the picture. A second Send should store the words without a picture."

## Files reported changed

- `src/Salon.UI/wwwroot/feedback.js`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
