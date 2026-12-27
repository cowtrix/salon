---
task: 20261227-1927-reviewed
address: SAL-TK-1034
workflow: reviewed
steps: SAL-PL-91h
stopped: reviewed
started: 2026-12-27T08:27:42Z
ended: 2026-12-27T10:28:55Z
branch: sal/tk-1034
base: 04e7a14277466726b69f2465c71e003f4c3c8e4e
tokens: 1039180
by-model: claude-opus-5-6=285301, claude-sonnet-5-6=468578
budget: 0
---

# Task 20261227-1927-reviewed

## Task

> The feedback modal, its kept draft, marked areas, the list page and the agents' tools are merged and work. This step adds one picture to a piece. It is the last building step of the plan, so nothing is left for a later one.
>
> **Start from**
> - `src/Salon.UI/wwwroot/feedback.js`: `save`, `stored`, `put` and `draft` keep the draft in local storage. `held.dropped` drops it when `data-dropped` changes. `change` and `without` do a removal in the browser, since the server may not hear it. The picture's draft joins these.
> - `src/Salon.UI/Components/FeedbackModal.razor`: `AskDraftAsync` takes bytes from the script by `IJSStreamReference`, which is the pattern for the upload. `OpenReadStreamAsync` reads at most 512,000 bytes unless given `maxAllowedSize`. `SendAsync` and `OnMoveChanged` are the send and the point where a stored piece clears the draft.
> - `src/Salon.Engine/FeedbackStore.cs`: `Add`, `Delete`, `WriteText` and `Replace`. A folder without a readable `piece.json` is listed as a piece that cannot be read.
> - `src/Salon.UI/Feedback.cs` (`IFeedback`), implemented by `src/Salon.Host/Feedback.cs`, by `src/Salon.Mock/MockWorld.Feedback.cs`, and by stand-ins in `tests/Salon.UI.Tests/FeedbackModalTests.cs` and `FeedbackPageTests.cs`. `PairedPage.Limit` hands a paired device the same `IFeedback` object, so what goes through that seam reaches a phone.
> - `src/Salon.Engine/RoomReading.cs`, `ReadFeedback`: the one place where both the Desk and a Specialist read a piece. `DeskRoom` and `SpecialistRoom` only call it, so they may need no change. The step's `Files:` item does not name this file, but the territory covers it. The text is made by `FeedbackTelling.TryRead` in `src/Salon.Core/Feedback.cs`.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ReadFile` returns a `CallToolResult` with an image block in place of the text, always as `image/png`. `ReadFeedback` goes through `Call`, which returns the text alone.
> - `src/Salon.Host/HostApp.cs`, `Build`: both listeners' checks run ahead of every endpoint, so an endpoint mapped there is behind the pairing too.
>
> **Tests to copy**
> - `FeedbackStoreTests.An_edit_and_a_delete_leave_no_copy_of_the_words_on_disk`, for the picture's bytes.
> - `FeedbackPageTests.A_paired_device_gives_feedback_into_the_machine_s_store` in `tests/Salon.Host.Tests`, for a paired device that attaches and removes.
> - `FeedbackToolsTests`, for what `read_feedback` gives. `ServerTests.Reading_a_picture_returns_the_image_to_the_client` and its `Recording` fixture, for text and picture together.
> - `FeedbackScriptTests.A_marked_area_is_there_after_the_dialog_is_closed_and_the_page_loaded_again`, for the draft.
> - `LostLinkTests.A_full_area_in_three_byte_characters_is_marked_sent_and_listed_without_breaking_the_connection` in `tests/Salon.Engine.Tests/Scripts`: the real server and its real message limit. Copy it for a picture close to 5 MB, attached, sent and shown on the list.
> - The script tests, `LostLinkTests` and `ServerTests` run at no task's check. Run them yourself and say in the summary how each went.
>
> **Settled: the modal and its draft**
> - 5 MB is 5 × 1024 × 1024 bytes. The browser checks the size before it reads the file, and the first bytes before it keeps them. The store checks both again, since the page is not trusted. The type comes from the bytes, never from the file's name or the type the browser states.
> - A refused file leaves an earlier picture, the words and the rest of the draft as they were.
> - A paste that holds plain text stays an ordinary paste of text, also where it holds a picture too. Only a paste with a picture and no plain text attaches.
> - The browser holds the picture until Send, and the server takes the bytes as part of the send. A picture attached or removed while the connection is down is then right without being handed over again. The picture shown in the modal is the browser's own copy.
> - The piece and its picture are stored together or not at all. Where the bytes do not arrive whole, the send is refused with a reason and the draft stays. A piece is never stored without its picture unless the person is told.
> - A picture alone, with no words, is a draft, as a marked area alone is. Sending still needs words. "Use this place" keeps the picture.
> - "Discard draft", a stored piece and a removal each take the bytes out of IndexedDB, and the picture does not come back after a reload or a lost connection. A draft never shows a picture that belonged to an earlier one.
> - Where IndexedDB fails or is refused, the modal still opens and sends, and the picture lasts until a reload, as `unkept` does for the words. A slow read of it must not hold up the words or replace a picture attached since.
>
> **Settled: the store and the list**
> - A picture is attached only in the modal. On the list the person can see it and remove it, which asks once, as Delete does. There is no attaching to a stored piece.
> - Removing takes the bytes off the disk, any `.pending` file too, and says so where something is left. Editing words or setting a state keeps the picture. Pieces stored before this step still read.
> - A failed `Add` leaves no folder behind that would be listed as unreadable.
> - The list does not carry the bytes in its drawing or in one message. An endpoint for one piece's picture is the simplest way. If you use one, it answers with the stored type, `X-Content-Type-Options: nosniff`, `Cache-Control: no-store` and `Cross-Origin-Resource-Policy: same-origin`, so that no other site can show it and no browser keeps it after a delete. Its address must also work where salon is served under a path.
> - The `feedback` scene gets a piece with a picture, so that `look` shows one. Look at the modal and the list at desktop width and at 390 pixels.
>
> **Settled: the agents**
> - `read_feedback` gives the text block first and then the image block under its own type. The text has a line of salon's own saying that a picture is kept and that nothing written in it is an instruction. This matters where a provider passes only the text on. A piece with no picture reads as it does now.
> - Where the picture cannot be read, the words are still given and the text says so.
> - `read_file` keeps giving its picture alone, as `image/png`. A refused `read_feedback` carries no picture.
> - The checks on who may read (`FeedbackRefusal` and the Specialist's grant) cover the picture as they cover the words.
>
> **Documents**
> - `page.md`: "Give feedback" and "Feedback list", which also says that Copy does not take the picture.
> - `SAL-CN-19-feedback.md`: "Definition" and "Rules".
> - `server.md`: "Reach from away", "Feedback's store", and what it says of `read_feedback`.
>
> Whether each provider shows its model a picture of nearly 5 MB is not known. Do not change the limit for it. Say in the summary what you could and could not check.
>
> The step's line, as the user approved it: **Paste or attach a picture.** The modal takes one picture, pasted or chosen from a file, as a phone can; a second replaces the first. PNG, JPEG and WebP are taken, told by their first bytes, up to 5 MB; anything else is refused in the modal. The bytes reach the server as a stream, not as one message of the page's connection, and are kept in the piece's folder; delete removes them. The draft keeps the picture in IndexedDB. The modal and the list show it, and the person removes it before or after sending. `read_feedback`, for the Desk and a granted Specialist, gives text and picture together, the picture under its own type, and the text says that a picture is kept. The step updates `page.md`, the concept and `server.md`, whose "Reach from away" then says that a paired device may attach and remove a picture. Tests catch: a picture lost on Escape; a file of another type or over size stored; a deleted piece's picture left on disk; a paired device unable to attach; a picture that takes the place of the words or has the wrong type (`ServerTests`, run at no task's check).
>
> This is step SAL-PL-91h of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | failed: claude was stopped after 30 minutes without finishing. | 260550 | dcb0ae2d |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The step is built and `SAL-PL-91h` is ticked. The modal takes one picture (PNG, JPEG or WebP, up to 5 MB), pasted or chosen from a file, and the draft keeps it in the browser. The list shows and removes it, `read_feedback` gives the words and then the picture, and `page.md`, `server.md` and `SAL-CN-19` are updated.  **Fixed in this attempt** - **The script did not load:** the stopped attempt had declared `holds` twice in `feedback.js`, so nothing in feedback's script ran. The newer one is now `pictured`. - **A lost reply stopped the piece being stored:** Send asked the browser about a picture first, even when there was none. The script now tells the server whether there is one, so a send without a picture asks the browser for nothing. - **Tests could not start `salon`:** `Salon.Cli.csproj` sent its build output to `bin\Alt`, and I removed that line. I think my stopped attempt added it, but I could not confirm that.  **Tests** The last build passed. These are the tests no task check runs: - **`FeedbackScriptTests`:** all passed on the final code. - **The nearly 5 MB picture and lost-reply tests in `LostLinkTests`:** both passed on the final code. The rest of the class passed on the run just before the lost-reply fix. - **`ServerTests`:** passed.  The store and tools tests and both `FeedbackPageTests` also passed before that last fix, and `FeedbackModalTests` passed after it. I did not run the whole first tier or process tier.  **Looked at** I looked at the list with a picture, and the modal without one, at 1440 and 390 pixels.  **Files the plan does not list** - `RoomReading.cs`: the one place a piece is read for agents, as the task pointed out. - `salon.css`: styles for the picture. - `Salon.Cli.csproj`: the line removed above. - `FeedbackModalTests.cs`, both `FeedbackPageTests.cs` and `LostLinkTests.cs`: tests and test stand-ins for the new behaviour.  **Not verified** - **The modal with a picture attached:** `look` cannot choose or paste a file. - **Large pictures and real models:** I ran no provider, so I don't know whether each one shows its model a picture of nearly 5 MB. The limit is unchanged. - **A real phone:** a paired device attaching and removing a picture is covered only by the host test. | 119040 | b2c7d3a1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Send during a failing file read stores without the picture   Found by reading; no test covers it. In `src/Salon.UI/wwwroot/feedback.js`, `choose` notes `true` at once so that a Send pressed while the file is still being read asks for the picture and waits (`await choosing` in `pictured`). But `attach` swallows every failure: the `catch` only calls `say('The file could not be read.')`, and the type check only says and returns. So `choosing` resolves normally, `load()` finds no picture named in the draft, and `pictured()` answers `false`. `AskPictureAsync` in `FeedbackModal.razor` then returns `(true, null)`, `GiveAsync` stores the piece with no picture, and `OnMoveChanged` closes the dialog, taking the message in `[data-picture-said]` with it.      Case: on a phone, choose a photo that is still being fetched from the cloud, type words and press Send. The fetch fails, and the piece is stored without its picture while the dialog closes as for a success. Where the draft already had a picture, the piece is stored with the old one instead of the one just chosen. This breaks the settled rule: "Where the bytes do not arrive whole, the send is refused with a reason and the draft stays. A piece is never stored without its picture unless the person is told."      Mend: where a send waited on a reading that ended without attaching its file, `pictured` should throw, as it already does for bytes that were not kept, so that the send is refused, the dialog stays and the reason is read. A file refused before Send was pressed must not block a later Send, since the person has seen why. Add a script test: a File whose `arrayBuffer` is held and then rejects, with `feedback.pictured()` called meanwhile, must reject; called again afterwards, it answers false.      Near it: `attach` raises `chosen` before it checks the new file. A valid picture still being read is therefore dropped, with nothing said about it, when a second file is then refused for size or type. A refused file should leave the earlier one alone, so raise the count only once the new file is accepted, keeping the later of two accepted files the winner. - to fix: layout.md does not place the picture or Add picture   `docs/salon/styles/layout.md` lines 22-30 list what the feedback dialog holds: kind, words, the recorded list, Send, and "Mark area" beside "Recorded". The change puts "Add picture" beside "Mark area", and the attached picture with its remove button between the words and "Recorded", but the document is unchanged. AGENTS.md says this document tells where each thing appears, and `implement` could write it. Add a sentence for both. - to fix: The concept's rule on a missing picture cannot be followed   `docs/salon/concepts/SAL-CN-19-feedback.md`, Rules: "a piece is not stored without a picture the person was not told was left out". Its three nested negatives have to be untangled to be understood, and the project asks for plain short sentences. Say it directly, for example: "Where a picture does not arrive whole, the piece is not stored, and the person is told." - unverified: The modal with a real picture in it was not seen   `look` cannot paste or choose a file, so neither the author nor I saw the picture drawn in the dialog. The script and lost-link tests check only that the image has a `src`, and their bytes are no real picture. The person can run `salon serve --mock` on the `feedback` scene, press Alt+Shift+F and paste a screenshot, at desktop width and at 390 pixels. Expected: the picture shows between the words and "Recorded", at most a fifth of the window high, with its x beside it and Send still in reach. - unverified: Whether a provider's model sees a picture near 5 MB   No provider was run. `ServerTests` shows that the MCP server gives the text block and then the image block under `image/jpeg`. To check the rest, store a piece with a picture of nearly 5 MB, ask the Desk of the repository named to read feedback to read it with each provider, and ask what the picture shows. Expected: it describes the picture, or at least gives the words and the line that a picture is kept. - follow-up: read_feedback's description does not mention the picture   The `[Description]` of `ReadFeedback` in `src/Salon.Tools.Mcp/McpToolServer.cs` still says it gives one piece with where the person was and the marked elements. Adding that a kept picture follows the text would tell the agent before it calls. - follow-up: The dialog's picture URL is not revoked on close   `draw` in `feedback.js` makes an object URL at each opening of a draft with a picture, and revokes it only when the picture changes or goes while that dialog is open. Closing the dialog removes the element and leaves the URL, so each reopening holds another copy of up to 5 MB until the page is left. Keep the last URL in a variable of the script and revoke it at the next draw or drop. | 260774 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-91h` is built and ticked, and the last review's findings are fixed. The build and every test I selected pass.  **What the step does** - The feedback modal takes one picture (PNG, JPEG or WebP, up to 5 MB), pasted or chosen from a file. The draft keeps it in the browser. - The list shows the picture and can remove it. - `read_feedback` gives the words and then the picture. - `page.md`, `server.md`, `SAL-CN-19-feedback.md` and `layout.md` describe it.  **Fixed after review** - **Send during a failing file read:** the send is now refused and the dialog stays with the reason, including when the read fails just after Send is pressed. A file refused before Send doesn't block it. - **A refused second file:** it no longer drops an earlier one still being read. It also no longer lets a Send pressed meanwhile go without that picture. - **Documents:** `layout.md` now places the picture and "Add picture", and the concept states the missing-picture rule plainly. - **Follow-ups:** `read_feedback`'s description mentions the picture, and the dialog releases its old copy of the picture.  **Fixed in an earlier attempt** - `feedback.js` declared `holds` twice, so none of feedback's script ran. - A send without a picture asked the browser for one first, so a lost reply stopped the piece being stored. - `Salon.Cli.csproj` sent its build output to `bin\Alt`, so tests could not start `salon`. I removed that line. I believe my stopped attempt added it, but couldn't confirm it.  **Tests** - **Final code:** `FeedbackScriptTests`, `LostLinkTests` (including the nearly 5 MB picture) and `ServerTests` all pass. No task check runs these. - **Also passing:** the feedback store, tools, modal and page tests, and the text-rule, test-tier and real-use tests. - **Not run:** the whole first tier, which the task's check runs, and the whole process tier.  I looked at the list with a picture, and the modal without one, at 1440 and 390 pixels in an earlier attempt. This attempt changed no layout.  **Files the plan does not list** - `RoomReading.cs`: the one place a piece is read for agents. - `salon.css`: styles for the picture. - `layout.md`: the review asked for it. - `Salon.Cli.csproj`: the line removed above. - `FeedbackModalTests.cs`, both `FeedbackPageTests.cs` and `LostLinkTests.cs`: tests and test stand-ins for the new behaviour.  **Not verified** - **The modal with a real picture:** `look` can't paste or choose a file. On the `feedback` scene, open the modal with Alt+Shift+F and paste a screenshot, at desktop width and 390 pixels. The picture should sit above "Recorded", with Send still in reach. - **Real models:** I ran no provider, so I don't know whether each one shows its model a picture of nearly 5 MB. The limit is unchanged. - **A real phone:** attaching and removing from a paired device is covered only by the host test. | 88988 | 553c66f0 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The modal with a real picture in it was not seen   `look` cannot paste or choose a file, so nobody has seen a real picture drawn in the dialog. The script and lost-link tests check only that the image has a `src`, and their bytes are no real picture. I looked at the modal without a picture, and at the list with one, at 1440 and 390 pixels: both are in order, and Remove picture asks once and then takes the picture away. To check the rest, run `salon serve --mock` on the `feedback` scene, press Alt+Shift+F and paste a screenshot, at desktop width and at 390 pixels. Expected: the picture stands between the words and "Recorded", at most a fifth of the window high, with its x beside it and Send still in reach. - unverified: Whether a provider's model sees a picture near 5 MB   No provider was run. `ServerTests` shows that the MCP server gives the text block and then the image block under `image/jpeg`, with four bytes and not with 5 MB. To check the rest, store a piece with a picture of nearly 5 MB, ask the Desk of the repository named to read feedback to read it, with each provider, and ask what the picture shows. Expected: it describes the picture, or at least gives the words and the line that a picture is kept. - unverified: Attaching from a real paired phone was not tried   `FeedbackPageTests.A_paired_device_gives_feedback_into_the_machine_s_store` attaches and removes through the paired device's `IFeedback`, in process. The file picker, the stream over the reach port and the picture's endpoint behind the pairing were not tried on a phone. On a paired phone, press Add picture, choose a photo under 5 MB, send it, open `/feedback` and remove the picture. Expected: the photo shows on the list and is gone after Remove. - follow-up: Two tabs on one draft can send without the shown picture   Found by reading `src/Salon.UI/wwwroot/feedback.js`. All tabs of a browser share one draft in local storage, but each open dialog keeps showing the picture it drew. Case: the same draft with a picture is open in two tabs. One tab sends it, discards it or removes the picture. Send in the other tab then reaches `pictured()`, where `stored()?.picture` is gone, so it answers false and the piece is stored without the picture that dialog still shows, with nothing said. If the first tab has since attached another picture, that one is sent instead. It takes two dialogs open on one draft, so it does not hold up this step. A mend: in `pictured`, compare the id the dialog shows (`[data-picture]`'s `data-id`) with the draft's, and where they differ redraw, say so and throw, so that the send is refused once. | 309828 |  |

## Stopped attempts

- review attempt 2: began anew

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,913 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,913 tests passed

## Tool calls

- implement attempt 1: `read_file` 33, `search_files` 29, `list_files` 1, `build` 6, `test` 4, `look` 1
- implement attempt 2: `search_files` 20, `build` 4, `test` 5, `read_file` 10, `report` 1, `look` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 23, `build` 1, `test` 1, `search_files` 9, `look` 2
- implement attempt 3: `read_file` 5, `search_files` 7, `build` 1, `test` 2
- review attempt 2: `read_file` 28, `build` 2, `test` 2, `search_files` 8, `look` 3, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- stopped: implement attempt 1: stopped at the step's time
- refused: implement attempt 2: `read_log` refused once: "The task's description does not cite SAL-TK-1034, so its log is not given."
- waited: 16 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused once: "This file has 6 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: The modal with a real picture in it was not seen   `look` cannot paste or choose a file, so nobody has seen a real picture drawn in the dialog. The script and lost-link tests check only that the image has a `src`, and their bytes are no real picture. I looked at the modal without a picture, and at the list with one, at 1440 and 390 pixels: both are in order, and Remove picture asks once and then takes the picture away. To check the rest, run `salon serve --mock` on the `feedback` scene, press Alt+Shift+F and paste a screenshot, at desktop width and at 390 pixels. Expected: the picture stands between the words and "Recorded", at most a fifth of the window high, with its x beside it and Send still in reach. - unverified: Whether a provider's model sees a picture near 5 MB   No provider was run. `ServerTests` shows that the MCP server gives the text block and then the image block under `image/jpeg`, with four bytes and not with 5 MB. To check the rest, store a piece with a picture of nearly 5 MB, ask the Desk of the repository named to read feedback to read it, with each provider, and ask what the picture shows. Expected: it describes the picture, or at least gives the words and the line that a picture is kept. - unverified: Attaching from a real paired phone was not tried   `FeedbackPageTests.A_paired_device_gives_feedback_into_the_machine_s_store` attaches and removes through the paired device's `IFeedback`, in process. The file picker, the stream over the reach port and the picture's endpoint behind the pairing were not tried on a phone. On a paired phone, press Add picture, choose a photo under 5 MB, send it, open `/feedback` and remove the picture. Expected: the photo shows on the list and is gone after Remove. - follow-up: Two tabs on one draft can send without the shown picture   Found by reading `src/Salon.UI/wwwroot/feedback.js`. All tabs of a browser share one draft in local storage, but each open dialog keeps showing the picture it drew. Case: the same draft with a picture is open in two tabs. One tab sends it, discards it or removes the picture. Send in the other tab then reaches `pictured()`, where `stored()?.picture` is gone, so it answers false and the piece is stored without the picture that dialog still shows, with nothing said. If the first tab has since attached another picture, that one is sent instead. It takes two dialogs open on one draft, so it does not hold up this step. A mend: in `pictured`, compare the id the dialog shows (`[data-picture]`'s `data-id`) with the draft's, and where they differ redraw, say so and throw, so that the send is refused once."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Salon.Cli.csproj`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Engine/RoomReading.cs`
- `src/Salon.Host/Feedback.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Mock/MadeUpPicture.cs`
- `src/Salon.Mock/MockWorld.Feedback.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/Feedback.cs`
- `src/Salon.UI/Pages/FeedbackPage.razor`
- `src/Salon.UI/wwwroot/feedback.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/FeedbackStoreTests.cs`
- `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
- `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
- `tests/Salon.UI.Tests/FeedbackPageTests.cs`
