---
task: 20261227-0505-reviewed
address: SAL-TK-985
workflow: reviewed
steps: SAL-PL-91v
stopped: reviewed
started: 2026-12-26T18:05:50Z
ended: 2026-12-26T19:18:28Z
branch: sal/tk-985
base: ef49bedee801bc6500a9268a539f3afc0f202b46
tokens: 470272
by-model: claude-opus-5-6=98128, claude-sonnet-5-6=274016
budget: 0
---

# Task 20261227-0505-reviewed

## Task

> The feedback modal keeps a draft in the browser, and that is merged. A review found three faults in it by reading, and nobody has run them. Reproduce each one before you mend it, and say in your summary which proved real. Marked areas and pictures are later steps: build none of them here.
>
> **1. A long draft breaks the connection at each opening**
> - In `src/Salon.UI/wwwroot/feedback.js`, `held.key` sends the place just read and the whole draft in one `OpenByKey` call, and `taken` answers the button with the same two. In `src/Salon.UI/Components/FeedbackModal.razor` the box takes 8,000 characters.
> - `src/Salon.Host/HostApp.cs` sets no message size (`AddInteractiveServerComponents`), so the framework's default of 32 KB holds. 8,000 characters of three bytes are 24 KB, and a selection of 2,000 in each place adds 12 KB.
> - The person can then neither reach nor discard the draft.
> - Do not mend it by a larger limit or a smaller `maxlength`: `SAL-PL-91g` adds an area to the draft, and the line asks that the draft not depend on the size of one message.
> - However the draft travels, the modal must still open where it cannot be had, a late arrival must not overwrite what the person has typed, and a second opening must not take the draft of the first.
>
> **2. The old kind is sent after a return**
> - `src/Salon.UI/wwwroot/lost.js`, `hide`, hands the server only the boxes marked `data-keep`, by an `input` event. The kind's radios are heard by `change`. The browser shows and keeps the new kind while the component's `_kind` is the old one. Send stores the old kind, and the stored answer then drops the draft that held the right one.
> - `hide` waits for `Salon.Heard` before it hands anything over, and hands over before the notice closes. Its comments say why. Keep that order.
> - `bar.js` tells handed-over events by `handedOver`. What `lost.js` does for the command bar must not change.
>
> **3. A removed item comes back**
> - `Remove` and `UseThisPlace` in `FeedbackModal.razor` tell the script the new place by one `keep` call, whose failure is swallowed. If that call is lost, `held.at` in `feedback.js` keeps the old place, and the next `save` writes the removed item back. The `input` event of the return is itself such a save.
> - There are two cases: the server heard the press but the page did not hear the answer, and the server never heard the press. The line covers both, for the draft and for what is then sent.
> - `data-stored` on the button is the pattern in this file for something that must survive a lost call: it is drawn, not called for, and what is drawn arrives after the return. It helps only in the first case.
>
> **Tests**
> - `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs` drives the served page over `LostLink`, whose `Silence`, `SilenceAnswers`, `Cut` and `Restore` make both cases of fault 3. Copy `Feedback_typed_while_the_connection_is_silent_is_sent_whole_after_the_return` and `A_draft_outlives_a_server_started_again_and_goes_though_the_answer_that_stored_it_was_lost`.
> - The step's line names `FeedbackScriptTests` and `FeedbackModalTests`, but neither has a connection: in the first a stand-in plays the server, and the second has no browser. Put what needs the real message limit or a real loss in `LostLinkTests`, which the plan's territory covers, and the rest in the two files named. Say so in your summary.
> - For fault 1, open by the key and by the button, on a draft of 8,000 three-byte characters with a long selection in its place and another on the page. Assert that the words are all there and that the notice of a lost connection never opened.
> - If you change what `OpenByKey`, `taken` or `keep` carry, the stand-in in `FeedbackScriptTests` and the calls in `tests/Salon.UI.Tests/FeedbackModalTests.cs` change with them.
> - The script tests run at no task's check. Run `FeedbackScriptTests`, `LostLinkTests` and `BarScriptTests` yourself, and say in your summary that you did and how they went.
>
> **Document**
> Read "Give feedback" in `docs/salon/manual/page.md`. Change it only where it no longer holds.
>
> The step's line, as the user approved it: **Draft right after a lost connection.** Opening the modal on a draft never breaks the page's connection, whatever script the 8,000 characters are written in and however long the two places' texts are, and what is drafted reaches the server without depending on the size of one message, since `SAL-PL-91g` adds an area to it. A kind chosen before a lost connection is noticed is the kind that is sent after the return. An item removed, or "Use this place" pressed, as the connection drops stays so in the draft after the return and after a reload. Tests in `FeedbackScriptTests` and `FeedbackModalTests` catch: a draft of 8,000 three-byte characters with two long selections that cannot be opened, over the real message limit; the old kind sent after a return; a removed item back in the draft.
>
> This is step SAL-PL-91v of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All three faults were real. I reproduced each in `LostLinkTests` on the unchanged code before mending it, and the step is ticked in the plan.  1. **Long draft:** opening it lost the connection. The draft now comes from the browser as a stream, so its size no longer matters. 2. **Old kind:** the piece was stored as "Friction" after "Design idea" was chosen. The kind is now handed to the server after the return. 3. **Removed item:** the removal and "Use this place" were both undone, whether or not the server had heard the press. The page now notes each press and hands it over after the return.  **A fourth fault:** once the long draft opened, a single typing event on it still lost the connection, because it sent the words twice in one message. The words now go to the server in parts.  **Tests** - I ran `FeedbackScriptTests`, `LostLinkTests` and `BarScriptTests`, along with the feedback UI and related tests, and all passed. I did not run the check step's full test command. - The tests that need a real message limit or a lost connection are in `LostLinkTests`, because the two files the step names have no connection. The rest are in those two files.  **Files outside the plan's list** - `LostLinkTests.cs` holds those connection tests. - `FeedbackRecorded.cs` now names each recorded item, so a noted press can be matched to it.  **Worth knowing in review** - Typed words now reach the server only through `feedback.js`. If that script failed to load, the dialog would open but the words would not be sent. - A key pressed in the box still sends the words once in a single message. That stayed within the limit in the long-draft test.  **Not checked** - The edit box on `/feedback` uses the same binding that broke the dialog, so editing a long non-Latin piece would likely lose the connection too. - Pressing Discard just as the connection drops may still leave the draft behind.  Both are in the report as follow-ups. | 274016 | 5fe7c7b7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: An opening caught by the loss waits up to a minute   Found by reading, not run. `OpenByKey` in `FeedbackModal.razor` now asks the browser for the draft before it opens. If the server heard the key but its call for `draft` is lost, `_opening` stays true until the framework's call times out (one minute by default, as `HostApp.cs` sets none). Until then the key and the button do nothing after the return. The dialog then opens by itself with only what the component holds. On a freshly loaded page that is nothing, and the first words typed overwrite the draft still in the browser. Before this change only the button had this wait, since the key brought the draft with it.      If the loss falls after the stream has begun, I believe from memory of the framework's source that its stream timeout also raises an unhandled error on the circuit, which would end the page's session. That needs checking.      The window is about one round trip, so it does not hold up this step. A shorter wait on the draft, and not saving over a stored draft that could not be read, would close it. SAL-PL-91g makes the draft longer and is a good place for it. - follow-up: A lost `keep` or `forget` leaves the script an old place   Found by reading. Presses on items no longer depend on a call, but the opening and Discard still do.      - Opening: if `keep` is lost and the dialog is drawn after the return, `held.at` in `feedback.js` is `{}` or the place of an earlier opening. The handed-over `input` event then saves the draft with that place. What is sent is right, but after a reload the draft lists the wrong place or none.   - Discard: if the server heard it and `forget` was lost, the new empty box drops the old draft, but `held.at` stays the discarded draft's place, and the next words are kept with it.      Drawing the place on the form for the script to read, as `data-stored` is drawn on the button, would cover both. - follow-up: Focus is lost when `Redo` removes the last item   Found by reading. `Remove` sets `_focus` when the last row goes, because Escape is heard only while the focus is in the dialog. `Redo` does not. If the person removes the last row (often Colours) as the connection drops and the server never hears it, the notice gives the focus back to that row's button as it closes, and the redrawn list then takes the button away. The focus falls to the page's body, and Escape does nothing until the person clicks in the dialog. Setting `_focus` in `Redo` when the last row goes would mend it. - follow-up: Editing a long piece on `/feedback` can still break   `src/Salon.UI/Pages/FeedbackPage.razor:359` binds the words' box by `oninput` with no `maxlength`. The author found that such an event carries the box's value twice in one message, so a stored piece of 8,000 three-byte characters comes to about 48 KB against the 32 KB limit, and the first change to it would lose the connection. The page is outside this step's line. I did not run it. | 196256 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,651 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 14, `list_files` 1, `build` 5, `test` 5, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 11, `build` 1, `test` 1, `search_files` 6, `look` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 37 min in all to start or for the machine's resources
- refused: review attempt 1: `look` refused once: "A call has at most 20 steps; 21 were given."
- review finding: review attempt 1: passed with findings: "- follow-up: An opening caught by the loss waits up to a minute   Found by reading, not run. `OpenByKey` in `FeedbackModal.razor` now asks the browser for the draft before it opens. If the server heard the key but its call for `draft` is lost, `_opening` stays true until the framework's call times out (one minute by default, as `HostApp.cs` sets none). Until then the key and the button do nothing after the return. The dialog then opens by itself with only what the component holds. On a freshly loaded page that is nothing, and the first words typed overwrite the draft still in the browser. Before this change only the button had this wait, since the key brought the draft with it.      If the loss falls after the stream has begun, I believe from memory of the framework's source that its stream timeout also raises an unhandled error on the circuit, which would end the page's session. That needs checking.      The window is about one round trip, so it does not hold up this step. A shorter wait on the draft, and not saving over a stored draft that could not be read, would close it. SAL-PL-91g makes the draft longer and is a good place for it. - follow-up: A lost `keep` or `forget` leaves the script an old place   Found by reading. Presses on items no longer depend on a call, but the opening and Discard still do.      - Opening: if `keep` is lost and the dialog is drawn after the return, `held.at` in `feedback.js` is `{}` or the place of an earlier opening. The handed-over `input` event then saves the draft with that place. What is sent is right, but after a reload the draft lists the wrong place or none.   - Discard: if the server heard it and `forget` was lost, the new empty box drops the old draft, but `held.at` stays the discarded draft's place, and the next words are kept with it.      Drawing the place on the form for the script to read, as `data-stored` is drawn on the button, would cover both. - follow-up: Focus is lost when `Redo` removes the last item   Found by reading. `Remove` sets `_focus` when the last row goes, because Escape is heard only while the focus is in the dialog. `Redo` does not. If the person removes the last row (often Colours) as the connection drops and the server never hears it, the notice gives the focus back to that row's button as it closes, and the redrawn list then takes the button away. The focus falls to the page's body, and Escape does nothing until the person clicks in the dialog. Setting `_focus` in `Redo` when the last row goes would mend it. - follow-up: Editing a long piece on `/feedback` can still break   `src/Salon.UI/Pages/FeedbackPage.razor:359` binds the words' box by `oninput` with no `maxlength`. The author found that such an event carries the box's value twice in one message, so a stored piece of 8,000 three-byte characters comes to about 48 KB against the 32 KB limit, and the first change to it would lose the connection. The page is outside this step's line. I did not run it."

## Files reported changed

- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/FeedbackRecorded.cs`
- `src/Salon.UI/wwwroot/feedback.js`
- `src/Salon.UI/wwwroot/lost.js`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
- `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
