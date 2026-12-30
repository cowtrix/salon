---
task: 20261229-1026-reviewed
address: SAL-TK-1130
workflow: reviewed
steps: SAL-PL-102c
stopped: reviewed
started: 2026-12-28T23:26:28Z
ended: 2026-12-29T00:24:20Z
branch: sal/tk-1130
base: 538751645716aded4322433227f6510e3d21c847
tokens: 925415
by-model: claude-opus-5-6=146204, claude-sonnet-5-6=633007
budget: 0
---

# Task 20261229-1026-reviewed

## Task

> `look` calls already keep their pictures in `looks/` of the task's folder and record them, and a sweep removes them after acceptance. This step serves the kept pictures and draws them in the transcript. Do not let agents choose pictures, and do not draw any approval summary: later steps do both, and will reuse `PictureGrid`.
>
> Where to start
>
> Reading and serving
> - `src/Salon.Engine/LookStore.cs`: owns `looks/`. Add the reading of one picture here. `Salon.Host` sees the engine's internals.
> - `src/Salon.Engine/FeedbackStore.cs`, `Picture`: the pattern for checking size and type again on reading. `FeedbackRules.PictureType` also accepts JPEG and WebP; here only `image/png` passes.
> - `src/Salon.Core/Events.cs`, `LookPicture`: the recorded entry. `NotKept` is null for a kept one and otherwise says why not. `ToolCallView.Pictures` in `src/Salon.Core/TaskView.cs` carries the entries to the page; it is empty for older logs.
> - `src/Salon.UI/ITaskFeed.cs`: where `PictureAsync` goes. Many test feeds implement this interface, so give the method a default body that answers null, as `WholeAsync` has a default. `FeedbackPicture` in `src/Salon.Core/Feedback.cs` already holds a type and bytes.
> - `src/Salon.Host/FolderTaskFeed.cs`: `RecordAsync`, `Archive` and `Quietly` show how a page's request is answered from the last snapshot without throwing. `Find` may give a stripped view with no transcripts, so take the recorded names from `WholeAsync`.
> - `src/Salon.Engine/TaskArchive.cs`, `PlainFolder`: gives the task's folder, or null where it is a link. `LookSweep.cs` uses it with `LookStore`.
> - `src/Salon.Host/HostApp.cs`, `FeedbackPictureAsync` and its `MapGet`: the route and the headers to match. `FeedbackListPlace.PictureRoute` in `src/Salon.UI/Feedback.cs` shows the route kept as a constant beside what builds the address.
>
> Drawing
> - `src/Salon.UI/Components/StepDetail.razor`, `Transcript`: the `li` of a call has two branches, a `details` and a plain `call-line`. The grid belongs in the `li` after either, outside the `details`. `Reading` and `OnReading` hold the shown attempt and entries still while a text is open; the picture dialog needs the same, so that a feed update neither closes it nor moves what is beneath.
> - `src/Salon.UI/Components/LongText.razor`: how a dialog here takes the focus, gives it back to its opener and keeps clicks and keys from what holds it. It is a `div`; the plan asks for a `<dialog>`.
> - `src/Salon.UI/wwwroot/lost.js`: the page's one use of `showModal`, with `aria-modal` set. `bar.js` and `feedback.js` look for `[aria-modal="true"]` to leave their keys alone while a dialog is open, so set it on this dialog too. `transcript.js` is loaded by `StepDetail` as a module: the pattern for a small script of the grid's own.
> - `src/Salon.Mock/MockWorld.Feedback.cs` and `MadeUpPicture.cs`: how the mock holds and answers a picture. `LongTranscript` in `src/Salon.Mock/Scenes.cs`: a scene that records salon's calls in a transcript, to copy for the new scene.
>
> Settled
> - A name is looked up by exact match among the entries of that task's log whose `NotKept` is null. No path is built from the request before that match. Every refusal is the same 404, whatever the reason.
> - `looks/` itself, or the file, being a link is not followed out of the task's folder.
> - An entry with `NotKept` is not requested: its place in the grid shows the recorded reason.
> - A kept entry may be gone for one of two reasons: the sweep removed it, or the limit of 200 pictures a task dropped the oldest. The log records neither. State a reason only where the task's state makes it certain; otherwise say the picture is no longer kept. A task of a plan keeps its pictures after its own merge until the landing, so its being merged is not proof of the first reason.
> - A picture that fails to load is found out in the browser. It must be shown as gone in the thumbnail and in the dialog alike, and Previous and Next go on working past it.
> - Escape closes only the dialog: not the panel, drawer or selection beneath. The browser can close a `<dialog>` by itself on Escape, so the component must hear of that close, or it will not open again.
> - The width and height of an entry are those of the window looked through, not of the image file. An empty `View` is left out of the caption, and so is a commit the attempt does not have.
> - A thumbnail's spoken name says which picture it is. Load thumbnails lazily: a transcript may hold 200.
> - `PictureGrid` takes its pictures and their captions' facts as parameters and knows nothing of a transcript.
>
> Documents
> - `docs/salon/styles/layout.md`, "A task's body", and the list under "At 640 pixels and below" that begins "One thing lies over the page at a time".
> - `docs/salon/manual/page.md`, "A step's transcript", and the drawer's paragraph that lists what is over the page at a time, which must agree with `layout.md`.
>
> Tests
> - Serving: `tests/Salon.Host.Tests/HostTests.cs` runs the real server over a simulated repository and asks over HTTP. Its shared fixture may not be written to, so set up a repository of your own, or extend the fixture before the server starts. Besides the refusals in the step's line, cover a kept picture served with its three headers, an entry whose file is gone, a recorded file that is no longer a PNG or is over the limit, and a task whose view is stripped.
> - Drawing: `tests/Salon.UI.Tests/LongTextTests.cs`, with `LongTextInStepDetailTests` in the same file for a dialog inside `StepDetail`. Cover the thumbnails showing while the call is closed, the focus going in and back to the thumbnail, Previous and Next, a gone picture beside one that stays, an entry with `NotKept`, and the dialog staying open while the transcript grows.
> - Nothing yet tests `ToolCallView.Pictures`. Test it here through what the page shows: build the view from events with `TaskView.Build`, once with a list of pictures and once from a `ToolCallFinished` without one, as an old log has it. The second draws the call as before, with no grid.
> - bUnit runs no script. Check the real Escape, Tab and focus in a browser test: `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs` shows how a mock page is visited and evaluated.
>
> `long-conversation` is a Desk conversation with no `look` call. Look at it only to see that nothing there has changed.
>
> The step's line, as the user approved it: **Thumbnails and a large view.** `HostApp` maps a GET route beside the feedback picture route, by repository, task id and picture name, with the same headers. The route asks a new method, `PictureAsync`, of `ITaskFeed`. `FolderTaskFeed` answers from the engine's picture store, only for a listed repository and a name that the task's log records as kept, and checks type and size again. `MockWorld` answers under `serve --mock`, where `MockApp` already registers `ITaskFeed`, so `src/Salon.Cli` does not change. A new `PictureGrid.razor` in `src/Salon.UI/Components` draws thumbnails as buttons. Pressing a thumbnail opens a `<dialog>` with the large picture, Previous, Next and Close, closed by Escape as well; the caption gives path, view, size and light or dark where recorded, the attempt and the commit. A picture that does not load says so and why where known (removed once accepted, too large to keep), and the other pictures stay. `StepDetail.razor` keeps a `look` call's one collapsed line and draws the grid beneath that line, so the thumbnails show without opening the call. Two lines of `docs/salon/styles/layout.md` change. "A task's body" says that "each call is one collapsed line", and gains that a `look` call also shows its thumbnails beneath its collapsed line. The "Width" rule listing what lies over the page gains the picture dialog. `docs/salon/manual/page.md` says what a `look` call shows, and its rule "Each call is one line that opens on its own" gains the same exception. A mock scene holds `look` calls with `MadeUpPicture` pictures and one picture gone; look at the scene and at `long-conversation` in light and dark, at desktop and phone width. Tests: requests for `events.jsonl`, for a path with `..`, for an unrecorded PNG placed in `looks/` and for an unlisted repository are refused; bUnit covers a gone picture and the keyboard path into the dialog.
>
> This is step SAL-PL-102c of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `look` calls now show their kept pictures in the transcript, as `SAL-PL-102c` asks, and I ticked that step in the plan.  **What's done** - A new route serves a picture only where the task's log records that name as kept, and checks its type and size again. - Thumbnails sit beneath each `look` call's line, open or not. Pressing one opens a dialog with the large picture, its caption, Previous, Next and Close; Escape closes it. - A picture that is gone or wasn't kept says so, with the reason where it's certain. - There is a new `looks` mock scene, and `layout.md` and the manual are updated.  **Checks** - The last build passed. - All UI tests (4589), the real-use list, and the picture-related engine, host and core tests passed. - The two new browser tests passed. The real-server route test also passed, and it hasn't been affected by the later style and test changes. - I didn't run the whole solution's tests; the check step does that. - I looked at the new scene in light and dark, at desktop and phone widths. `long-conversation` was unchanged when I checked it earlier.  **Not verified** - On a phone, Back should close the picture dialog and nothing beneath it. I haven't tried this in a browser. - No test covers refusing a `looks/` folder or picture file that is a link.  **One file outside the step's list:** `src/Salon.Core/Events.cs` now holds the 200-picture limit, moved from `LookStore`. The page needs the same number to know when a missing picture was certainly removed after acceptance. | 633007 | 3e99e6cb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Phone Back over a picture's dialog   `detail.js` `over()` now closes an open `dialog.picture-dialog` first, but `look` cannot press the browser's Back and no browser test covers it. To check: serve the mock scene `looks` in a window of 640 pixels or less, select the task's `implement` step on `/plane`, open a thumbnail and press Back. Expect the dialog alone to close, the step to stay selected and the focus to return to the thumbnail. - follow-up: No test holds the refusal of links in looks/   `LookStore.Read` refuses where `looks/` or the file is a link, and `TaskArchive.PlainFolder` where the task's folder is one. By reading, both are right. No test would fail if the `IsLink` or `IsPlainFile` check in `Read` were removed. `tests/Salon.Host.Tests/ListingCountsTests.cs` already makes links and junctions and could be followed. One row for a linked `looks/` and one for a linked file, each recorded as kept, would hold the rule. - follow-up: Reason can be wrong after a decline and a late retry   `StepDetail.PicturesGone` says "Removed once the task was accepted." for any merged task of no plan with at most 200 kept pictures. `LookSweep` also removes `looks/` 7 days after a decline. A task declined, swept, then retried and merged would give acceptance as the reason for pictures that went with the decline. This is rare, and the picture is gone either way. The neutral words would be right where the log holds an earlier end. | 292408 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,703 tests passed

## Tool calls

- implement attempt 1: `read_file` 93, `search_files` 95, `list_files` 5, `build` 10, `look` 25, `test` 8, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 29, `build` 1, `search_files` 11, `test` 2, `look` 6, 2 refused

## Session compressions

- implement attempt 1: 3

## Friction

- refused: implement attempt 1: `look` refused once: "A call has at most 20 steps; 23 were given."
- compressed: implement attempt 1: session compressed 3 times; tokens before each: 166845, 167513, 169299
- waited: 14 min in all to start or for the machine's resources
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- refused: review attempt 1: `read_file` refused 2 times: "This file has 5 part(s). Give part from 1."
- review finding: review attempt 1: passed with findings: "- unverified: Phone Back over a picture's dialog   `detail.js` `over()` now closes an open `dialog.picture-dialog` first, but `look` cannot press the browser's Back and no browser test covers it. To check: serve the mock scene `looks` in a window of 640 pixels or less, select the task's `implement` step on `/plane`, open a thumbnail and press Back. Expect the dialog alone to close, the step to stay selected and the focus to return to the thumbnail. - follow-up: No test holds the refusal of links in looks/   `LookStore.Read` refuses where `looks/` or the file is a link, and `TaskArchive.PlainFolder` where the task's folder is one. By reading, both are right. No test would fail if the `IsLink` or `IsPlainFile` check in `Read` were removed. `tests/Salon.Host.Tests/ListingCountsTests.cs` already makes links and junctions and could be followed. One row for a linked `looks/` and one for a linked file, each recorded as kept, would hold the rule. - follow-up: Reason can be wrong after a decline and a late retry   `StepDetail.PicturesGone` says "Removed once the task was accepted." for any merged task of no plan with at most 200 kept pictures. `LookSweep` also removes `looks/` 7 days after a decline. A task declined, swept, then retried and merged would give acceptance as the reason for pictures that went with the decline. This is rare, and the picture is gone either way. The neutral words would be right where the log holds an earlier end."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/LookStore.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PictureGrid.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/Looks.cs`
- `src/Salon.UI/wwwroot/detail.js`
- `src/Salon.UI/wwwroot/pictures.js`
- `src/Salon.UI/wwwroot/salon.css`
- `src/Salon.UI/wwwroot/transcript.js`
- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PicturePageTests.cs`
- `tests/Salon.Host.Tests/LookPictureFeedTests.cs`
- `tests/Salon.UI.Tests/PictureGridTests.cs`
