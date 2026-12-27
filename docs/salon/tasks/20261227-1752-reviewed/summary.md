---
task: 20261227-1752-reviewed
address: SAL-TK-1025
workflow: reviewed
steps: SAL-PL-91g
stopped: reviewed
started: 2026-12-27T06:53:23Z
ended: 2026-12-27T08:25:44Z
branch: sal/tk-1025
base: 3e8e36c28dae2143fafafce7590dbba30c3db124
tokens: 988672
by-model: claude-opus-5-6=238793, claude-sonnet-5-6=511086
budget: 0
---

# Task 20261227-1752-reviewed

## Task

> Everything about giving feedback is already built except the area. Start in these files.
>
> ## Where to start
>
> - `src/Salon.UI/wwwroot/feedback.js`: `describe`, `labelOf`, `words`, `cut` and `BOXES` (how an element is told today, and what holds words the person is writing), `under` (a control or a plane's mark counts as one, not its inner shapes), `save`, `listed`, `change` (the draft, and presses on the drafted place), `inParts` (long words sent in parts).
> - `src/Salon.UI/Components/FeedbackModal.razor`: `_place`, `Redo`, `UseThisPlace`, `Discard`, `AskDraftAsync`, `OnKey`, the backdrop's `Close`.
> - `src/Salon.UI/FeedbackRecorded.cs`: `Recorded(place)` words the place for the modal, for the list page and for the Markdown copy (`FeedbackMarkdown.Of`).
> - `src/Salon.Core/Feedback.cs`: `FeedbackPlace`, `FeedbackElement`, `FeedbackRules.Clean(FeedbackPlace)`, `FeedbackTelling.Place` with `Said`.
> - `src/Salon.Engine/RoomReading.cs` answers `read_feedback` for the Desk and for Specialists, through `FeedbackTelling.TryRead`, so `DeskRoom.cs` probably needs no change. The tool's description is in `McpToolServer.cs`.
>
> ## The record
>
> - The area is a new nullable property of `FeedbackPlace`: a list of elements and a count of those left out. Nothing in it is `required`, as the comment on `FeedbackPlace` explains, so pieces and drafts without it still read.
> - An element's shortcode is the address of SAL-CN-1, such as `SAL-TK-7`, and not its tag or id. `AddressBadge.razor` draws it as `code.address`. Take the one in the element, else the one of the nearest thing around it that holds exactly one. For a mark of the plane, take the address its own text or label carries. Where there is none, record none; do not guess. Keep the tag and id as `describe` gives them.
> - `FeedbackRules.Clean` enforces all three bounds again on the server and tolerates null items and a negative count, since the page that sent it is not trusted. The 8,000 characters count every text of every element together. Elements are taken in document order until a bound is met, and the rest are counted as left out. What the person removes is not. With its last element removed, the area is null.
> - What `BOXES` matches is recorded without what it holds, as `describe` and `words` do now.
>
> ## Which elements
>
> - An element counts where it shows something of its own: text, a control, an image, or a mark of the plane. A control or a mark is one element, whatever is inside it. An element that only wraps others that count is not taken.
> - It is inside where the centre of its visible part lies in the rectangle. Clipped, scrolled away, hidden, or covered by something else is not visible.
> - Where no centre lies inside, as with a small rectangle in a long paragraph, take the innermost element under the rectangle's centre.
> - The hidden modal and the marking's own overlay are never taken.
>
> ## Marking
>
> - It runs wholly in `feedback.js` and needs no answer from the server. The modal is hidden, not closed: its box, words and kind stay in the page.
> - An overlay takes every press, so nothing beneath is pressed, scrolled or selected. For touch, use pointer capture and `touch-action: none`. A press without a drag draws nothing, and marking goes on.
> - By keyboard a rectangle stands in the middle of the window from the start and stays within the window. The overlay takes the focus and says its keys, on the screen and to a screen reader.
> - Escape and Enter belong to the marking. They must not close or send the modal, nor reach the page's other key listeners, and `Alt+Shift+F` does nothing meanwhile.
> - Escape leaves an area marked earlier as it was. Accepting replaces it. Either way the modal returns with the focus on "Mark area".
> - If the connection is lost while marking, the notice of `lost.js` lies above the overlay and keeps the keys. Marking can go on after the return.
> - At 640 pixels and below, `salon.css` hides the open panels under `body:has(.feedback-backdrop)`. While marking, do not let that rule hide what the person wants to mark.
>
> ## The draft and the server
>
> - Today `save` stores no draft without words, and `AskDraftAsync` takes none without words. A draft with an area and no words must be kept and opened. A draft with neither stays no draft.
> - "Use this place" replaces what was read at the opening and leaves the area. "Discard draft" drops the area too.
> - A removal follows the present way: `data-change`, noted in `[data-changes]`, done in the page and on the server, and done again after a lost connection without harm. An index would hit another element the second time, so give each element a mark of its own that the replay finds or does not. A removal noted before a second marking must not touch the new area.
> - One message of the page's connection has a size limit, which an area in three-byte characters can pass. Send the area in parts. An area accepted while the connection was down must reach the server after the return. The piece in edit on `/feedback` does both for its words: see `inParts`, the hidden `[data-words]` box and the comment above its listener in `feedback.js`, and how `lost.js` hands over `[data-keep]`.
>
> ## Showing it
>
> - The modal lists each element in a row with its own remove button, whose label tells it from the others, and says how many were left out. The list page and the Markdown copy show the same.
> - In `read_feedback`, every text of an element goes through `Said`, so it stands quoted. The count left out is a line of salon's own. The tool's description names the marked area.
> - In the mock, give one piece of the scene `feedback` (`Scenes.cs`, `AddFeedback`) an area, with some elements left out.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`: copy its `Page`, whose fake server draws the dialog, and `RunAsync`, with `tab.DragAsync` for the pointer. For touch, see `tab.TouchAsync` and `Hand` in `PlanePinchTests.cs`. Cover which elements are taken, the bounds, the keyboard alone, Escape, and the area after close and reload, with words and without.
> - `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`: only a served page has the message limit. Copy `A_long_draft_opens_by_the_key_and_by_the_button_without_breaking_the_connection` for a full area of three-byte characters that is marked, sent and listed. Copy `What_is_removed_or_taken_as_the_connection_drops_stays_so_in_the_draft_and_in_what_is_sent` for an area marked, and an element removed, as the connection drops.
> - `tests/Salon.UI.Tests/FeedbackModalTests.cs`: copy `What_a_press_names_to_feedback_js_is_what_the_component_removes` and `A_draft_opens_with_the_place_it_began_with_until_the_person_takes_this_one`.
> - `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`: copy `No_line_the_person_or_the_page_wrote_can_pass_for_salons_own`, with line breaks and salon's own phrases in every text of an element. Test `Clean` with an area that breaks each bound.
>
> The script tests and `LostLinkTests` are of the `process` tier, which the task's own checks do not run. Run the ones you add or touch yourself, and say in your report which ran.
>
> ## Documents
>
> - `layout.md`: the bullet that begins "The header ends with a button for feedback". Add the marking and what it does at phone width. Add also a clause the bullet lacks for what is already built: where no repository is named to read feedback, the dialog's foot says "Stays on this machine".
> - `page.md`: "Give feedback" (where "With nothing written there is no draft" is no longer true) and "Feedback list".
> - `server.md`: "Feedback's store", for the area in `piece.json` and its bounds, and the lines on `read_feedback`.
> - `SAL-CN-19-feedback.md`: the paragraph of the definition on the place.
>
> The step's line, as the user approved it: **Mark an area's elements.** "Mark area" in the modal hides the modal, keeping its draft, and the person draws a rectangle by pointer or touch, or by keyboard (arrows move it, Shift and arrows size it, Enter accepts, Escape cancels); the modal then returns. `feedback.js` records the innermost elements the rectangle covers: shortcode, visible text, role, label and classes, at most 40 elements, 200 characters a text and 8,000 characters in all, saying how many were left out. The person removes any element before sending; the draft keeps the area. The list page shows it, and `read_feedback` gives it to agents as quoted lines. The step updates `layout.md`, `page.md`, `server.md` and the concept. Tests catch: an element inside the rectangle missed or one outside taken; the bounds passed; marking impossible by keyboard; an area lost on close; a captured element passing for salon's own line.
>
> This is step SAL-PL-91g of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built "Mark area" and ticked SAL-PL-91g. The last build passed, and every test I ran passed.  **What it does** - "Mark area" hides the dialog and keeps what you wrote. You draw a rectangle by mouse, touch or keyboard, and the dialog returns. - The elements covered are listed with a remove button each, within the 40-element, 200-character and 8,000-character bounds, with a count of those left out. - The draft keeps the area, even with no words. The list page and the Markdown copy show it, and `read_feedback` gives every text as quoted lines. - I updated the mock scene, `layout.md`, `page.md`, `server.md` and the feedback concept.  **Files outside the plan's list** - `FeedbackRecorded.cs` and `FeedbackMarkdown.cs`, so the dialog, list page and Markdown copy show the same. - `FeedbackModalTests.cs` and `LostLinkTests.cs`, for tests the task asked for.  **Tests run** - **Browser tests (`process` tier):** all of `FeedbackScriptTests` and the two tests I added to `LostLinkTests`. - **Others:** `FeedbackToolsTests`, `FeedbackStoreTests` and `FeedbackModalTests`, plus other feedback tests matched by name. - **Not run:** the other `LostLinkTests` and the rest of the suite. - **Look:** I checked marking and the returned dialog at phone width on the mock page. I did not look at the list page with an area open, or at desktop width.  **Not verified** - Touch on a real phone, and use with a screen reader. - Drawing again after the lost-connection notice closes. - Marking over an open drawer or the plane.  **Choices the task left open** - Accepting a rectangle that covers nothing clears the earlier area. - The search for a nearby address stops at the header, main area or sidebar, so an unrelated address is not picked up. | 339961 | 61e0f98c |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I built "Mark area", SAL-PL-91g stays ticked, and the check that failed last time now passes. The build passes, as do all of `Salon.UI.Tests` (4260) and the feedback and lost-connection tests listed below.  **Why the check failed** `SkinSeamTests` keeps the plane's type names, `Mark` among them, out of the rest of the page, and it matched the button label "Mark area". The task and plan fix that wording, so I changed the test in `tests/Salon.UI.Tests/SkinContractTests.cs`. It now lets through "Mark area" only where the words end a piece of text (followed by `<`, `'` or `"`). A C# declaration such as `Mark area = …` is still caught.  **What it does** - "Mark area" hides the dialog and keeps what you wrote. You draw a rectangle by mouse, touch or keyboard, and the dialog returns. - The elements covered are listed with a remove button each, within the 40-element, 200-character and 8,000-character bounds, with a count of those left out. - The draft keeps the area, even with no words. The list page and the Markdown copy show it, and `read_feedback` gives every text as quoted lines. - I updated the mock scene, `layout.md`, `page.md`, `server.md` and the feedback concept.  **Files outside the plan's list** - `FeedbackRecorded.cs` and `FeedbackMarkdown.cs`, so the dialog, list page and Markdown copy show the same. - `FeedbackModalTests.cs` and `LostLinkTests.cs`, for tests the task asked for. - `SkinContractTests.cs`, for the check failure above.  **Tests run** - **Browser tests (`process` tier):** all of `FeedbackScriptTests` and all 21 tests of `LostLinkTests`. - **Others:** all of `Salon.UI.Tests`, `FeedbackToolsTests` and `FeedbackStoreTests`. - **Not run in this attempt:** the rest of the first tier, which the workflow's check runs. Apart from the one failure, it passed in the last check.  **Looked at on the mock page** - Marking over the plane at desktop width, by keyboard, and the dialog that returned. - The list page with a recorded area open. - Marking and the returned dialog at phone width, in the first attempt.  **Not verified** - Touch on a real phone, and use with a screen reader. - Carrying on a marking that was still open while the lost-connection notice came and went.  **Choices the task left open** - Accepting a rectangle that covers nothing clears the earlier area. - The search for a nearby address stops at the header, main area or sidebar, so an unrelated address is not picked up. | 52610 | c27c4983 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Back on a phone closes the dialog and strands the overlay   page.md ("With a chat or a dialog open, the browser's Back closes that first") and `over()` in src/Salon.UI/wwwroot/detail.js close the last `.modal-backdrop` by `dialog.click()`, on a window of 640 px or less with something selected, or with a chat's entry. While an area is being marked the feedback backdrop is only hidden (`html[data-marking] .feedback-backdrop { display: none }`), so Back still finds it and clicks it. `heard` in feedback.js lets that click by, because its target is not in the overlay, and `FeedbackModal.Close` takes the dialog off the page. Nothing then ends the marking: `end` is called only by Escape, by accepting and by `stop`. The overlay stays over the page with no dialog behind it and takes every press; a tap does nothing. When the person at last draws a rectangle, `accept` finds `form.isConnected` false and drops the area without a word. On a phone with no keyboard Back is the only way to cancel, since the overlay has no button and Escape has no key, so this is a likely press. The task says the modal returns either way, with the focus on "Mark area" and the earlier area as it was.      Mend it so that Back while marking ends the marking as Escape does: the dialog comes back with its earlier area. Also have the marking end if its form leaves the page for any other reason, so the overlay can never outlive the dialog. Add a script test: with the marking open at phone width, do what `over()` does (or run detail.js, as DetailScriptTests does with `popstate`), and check that no `.marking` and no `data-marking` is left and that the dialog is shown.      Found by reading; `look` has no step for Back. - to fix: No test of a marking open while the connection is lost   The task asks that, if the connection is lost while marking, the notice lies above the overlay and keeps the keys, and that marking can go on after the return. The author's report lists this as not verified, though `LostLinkTests` gives all that is needed and the author ran that class. The two tests added there finish each marking before the notice opens. By reading it should hold: lost.js listens on the window before the marking does, `showModal` puts the notice in the top layer, and closing it gives the focus back to the overlay. Add one test to tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs: open the marking, silence the link until the notice opens, press Escape and an arrow and see that the marking is still there and its rectangle has not moved, restore the link, then press Enter and see the elements listed in the dialog. Run it and say so. - follow-up: No test sees the count left out where a person reads it   `FeedbackRecorded.LeftOut` is shown in the dialog, on /feedback and in the Markdown copy. The tests check the count in the script's record, in `FeedbackRules.Clean` and in `read_feedback`, but none checks any of those three places. The draft in `What_a_press_names_to_feedback_js_is_what_the_component_removes` has `LeftOut = 1` and nothing looks for it. The mock's piece 6 shows "3 more elements left out" on the list page, which I saw. One assertion on the Markdown copy and one on the dialog would hold it. - unverified: Marking by finger on a real phone, and by screen reader   `A_finger_draws_the_rectangle` passes with touches made by the browser's tools, not by a hand. After an install, on a paired phone: open Feedback by the icon, press "Mark area", drag over a few things, and expect the page beneath not to scroll and the dialog to return listing them. With a screen reader on: press "Mark area" by keyboard and expect to hear "Mark area" and its keys, and the arrows to move the rectangle and not the reader's cursor. | 270416 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: I built "Mark area" and fixed both faults the review found. SAL-PL-91g stays ticked. The build passes, and the browser tests I ran pass.  **What it does** - "Mark area" hides the dialog and keeps what you wrote. You draw a rectangle by mouse, touch or keyboard, and the dialog returns. - The elements covered are listed, each with a remove button. The limits are 40 elements, 200 characters a text and 8,000 characters in all, with a count of those left out. - The draft keeps the area, even with no words. The list page and the Markdown copy show it, and `read_feedback` gives every text as quoted lines. - I updated the mock scene, `layout.md`, `page.md`, `server.md` and the feedback concept.  **Fixed since the review** - **Back on a phone:** it now ends the marking as Escape does, and the dialog returns with its earlier area. The marking also ends if its dialog leaves the page for any other reason. `page.md` mentions Back. - **Losing the connection while marking:** a new test in `LostLinkTests` shows that keys do nothing while the notice is up, and that marking goes on after the return. - **Count of elements left out:** tests now check it in the dialog, on the list page and in the Markdown copy.  **Files outside the plan's list** - `FeedbackRecorded.cs` and `FeedbackMarkdown.cs`, so the dialog, list page and Markdown copy show the same. - `FeedbackModalTests.cs`, `FeedbackPageTests.cs` and `LostLinkTests.cs`, for tests of this work. - `SkinContractTests.cs`: its check that keeps the plane's type names out of the rest of the page matched the button label "Mark area". The task fixes that wording, so the test now lets those words through where they end a piece of text.  **Tests run in this attempt** - All of `FeedbackScriptTests` and all 22 tests of `LostLinkTests` (`process` tier). - `FeedbackModalTests`, `FeedbackPageTests` and `SkinSeamTests`. - I left the rest of the first tier to the workflow's check.  **Looked at on the mock page, in earlier attempts** - Marking by keyboard at desktop width, and the dialog that returned. - The list page with a recorded area open. - Marking and the returned dialog at phone width.  **Not verified** - Touch on a real phone, and use with a screen reader. - The phone's own Back button. The test clicks the backdrop, which is what Back does in `detail.js`.  **Choices the task left open** - Accepting a rectangle that covers nothing clears the earlier area. - The search for a nearby address stops at the header, main area or sidebar, so an unrelated address is not picked up. | 118515 | cf39d731 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Finger, Back and screen reader on real devices   The tests draw by touches the browser's tools make, and stand in for Back by clicking the backdrop as `over()` in detail.js does. After an install, on a paired phone: open Feedback by the icon, press "Mark area" and drag over a few things. Expect the page beneath not to scroll, and the dialog to return listing them. Press "Mark area" again with something selected on the plane, then the phone's Back. Expect the dialog to return with the same elements, and the selection to stay. With a screen reader on, press "Mark area" by keyboard. Expect to hear "Mark area" and its keys, and the arrows to move the rectangle and not the reader's cursor. - follow-up: A phone without a keyboard is shown no way to cancel   At 390 px the overlay's hint reads "Drag, or use the keys: arrows move, Shift and arrows size, Enter accepts, Escape cancels." Without a keyboard only Back cancels, and only page.md says so. Back is also caught only where detail.js catches it: at 640 px or less, over a selection or a chat. A small Cancel on the overlay, or a hint for touch, would serve. The task did not ask for one, and drawing any rectangle also brings the dialog back, though that replaces the earlier area. | 207170 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `5E01B9C828036F5D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own…`. It was run twice: Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own_files_names_a_ring_a_slot_a_zoom_band_a_layout_or_a_position alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,906 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 11,907 tests passed

## Tool calls

- implement attempt 1: `read_file` 32, `search_files` 36, `list_files` 1, `build` 2, `test` 4, `report` 1, `look` 1, `plan_step` 1
- implement attempt 2: `search_files` 7, `build` 1, `test` 4, `look` 3, `read_file` 4
- review attempt 1: `read_file` 25, `build` 1, `search_files` 11, `test` 1, `look` 5
- implement attempt 3: `read_file` 12, `search_files` 12, `build` 1, `test` 2, `plan_step` 1
- review attempt 2: `read_file` 19, `build` 1, `test` 1, `search_files` 6, `look` 3

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- waited: 22 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Finger, Back and screen reader on real devices   The tests draw by touches the browser's tools make, and stand in for Back by clicking the backdrop as `over()` in detail.js does. After an install, on a paired phone: open Feedback by the icon, press "Mark area" and drag over a few things. Expect the page beneath not to scroll, and the dialog to return listing them. Press "Mark area" again with something selected on the plane, then the phone's Back. Expect the dialog to return with the same elements, and the selection to stay. With a screen reader on, press "Mark area" by keyboard. Expect to hear "Mark area" and its keys, and the arrows to move the rectangle and not the reader's cursor. - follow-up: A phone without a keyboard is shown no way to cancel   At 390 px the overlay's hint reads "Drag, or use the keys: arrows move, Shift and arrows size, Enter accepts, Escape cancels." Without a keyboard only Back cancels, and only page.md says so. Back is also caught only where detail.js catches it: at 640 px or less, over a selection or a chat. A small Cancel on the overlay, or a hint for touch, would serve. The task did not ask for one, and drawing any rectangle also brings the dialog back, though that replaces the earlier area."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/FeedbackMarkdown.cs`
- `src/Salon.UI/FeedbackRecorded.cs`
- `src/Salon.UI/Pages/FeedbackPage.razor`
- `src/Salon.UI/wwwroot/feedback.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
- `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
- `tests/Salon.UI.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
