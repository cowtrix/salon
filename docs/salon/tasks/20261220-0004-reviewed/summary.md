---
task: 20261220-0004-reviewed
address: SAL-TK-630
workflow: reviewed
steps: SAL-PL-56c
stopped: reviewed
started: 2026-12-19T13:04:24Z
ended: 2026-12-19T13:33:08Z
branch: sal/tk-630
base: e2b2058d031f058e0b65ea4ac69ed9a7cc097835
tokens: 911706
by-model: claude-opus-5-5=225697, claude-sonnet-5-5=460312
budget: 0
---

# Task 20261220-0004-reviewed

## Task

> Let the person ask the repository's Desk about one quotation of a waiting landing without leaving the landing: an Ask Desk control beside the quotation, and a question draft in the header's command bar.
>
> Read first: `docs/salon/plans/SAL-PL-56-ask-about-a-landing.md` ("Where it fits", "Which words the person saw"); `docs/salon/styles/layout.md` ("Where each thing is read and answered", "The command bar", "The right-hand column", "Width"); `docs/salon/manual/page.md`, the bullets "The column never holds a chat" and "A gate shows what to read". Steps a and b are merged; b's account is `docs/salon/tasks/20261219-2321-reviewed/summary.md`. This is step c. Opening the source from the exchange or reply, and hiding an earlier exchange from a new checkout, are step d. The mock scene and the walk through at all widths are step e. Build neither.
>
> ## What is there
> - `src/Salon.UI/Components/GateQuoteList.razor` draws the quotations. `PlanCommands.razor` uses it, for the plan and for its gate step, and is drawn by `World/WorldColumn.razor`.
> - `PlanLandingView.ReferenceTo(repository, plan, position)` (`src/Salon.Core/PlanView.cs`) makes the `QuoteReference`, or null where it cannot. `position` is the place in `Quotes`. `Waits` and `Approved` say how the landing stands.
> - `SentMoves.AskAsync(commands, about, question, conversation)` calls `ITaskCommands.AskDeskAsync`. It shares the key `MessageTo(desk)` with ordinary messages to that Desk, so one of either is in flight at a time.
> - Outcomes: not done, "Not sent. ...", nothing was written; done, with "Said. The Desk has not taken its turn: ...", the question is saved; done with an empty message, saved and a turn started.
> - `src/Salon.UI/Layout/CommandBar.razor` holds the one box (`_text`), names the listener, parses with `Bar.Parse`, and sends. Its listener follows `WorldSession`. `WorldSession`, `SentMoves` and `OptionalParts` are scoped to one person's page.
>
> ## The control
> - Show Ask Desk beside each quotation that was found, on a landing that waits and is not approved, where a reference can be made and the server takes commands. A missing quotation keeps "Not found" and has no control; no `Read:` line means none.
> - Keep the present way to open a quotation. Tell controls apart by accessible name where a gate quotes several passages.
> - Pressing it keeps the selection, opens the bar's panel and puts focus in the question. The column draws no box and no conversation.
>
> ## The draft
> - Before Send, the bar shows the recipient (that repository's Desk), the plan and gate, the short commit and the quotation's source, apart from the question.
> - The subject is fixed when Ask Desk is pressed. Selecting something else changes neither subject nor recipient. Never take the recipient from the current listener.
> - Hold the question apart from the bar's ordinary text, so that an ordinary draft, for the Desk or a plan's owner, is there unchanged afterwards. Drafts last for the page session and are not kept across a reload.
> - A second Ask never overwrites an unsent question: offer to return to it or to discard it explicitly.
> - Moving to another repository closes the composer and keeps the draft for its own repository, with a way back to it. A key that now names another checkout must not get the draft: compare the reference's `Checkout`.
> - Cancel returns focus to the control that opened the draft if it is still there, else to the landing or the current selection. On a narrow page the person can get back to the same gate and draft without selecting the plan again.
>
> ## A leading slash
> Only while a question with an attached quotation is being composed, a leading `/` is plain text: no command runs, and no command list, "Command" label or `/` key is shown for it. In ordinary mode it stays a command. Make this a state of the composer, not a guess from the words. Test the same line, such as `/close`, both ways.
>
> ## Sending
> - Send through `SentMoves.AskAsync`, with the usual guards: blank text, a message already in flight, a Desk that is answering, a read-only server. The box is now disabled while the listener answers; a question must still be open to typing then, with only Send held.
> - On refusal keep the question and its subject, and show why. Where the landing has changed, offer a return to the current landing. Never attach the words to another passage by themselves: that takes a new press of Ask Desk.
> - A saved question whose turn did not start is sent: show that it waits and do not restore it as a draft.
> - An answer that comes late must not clear or overwrite what was typed since, nor touch another draft.
> - Because the key is shared, check that a refused question is not shown or restored as a failed ordinary message (`told` in `CommandBar`, `Restore` in `World/ConversationView.razor`), nor the reverse.
> - Reading, the landing's permitted acts and the rest of the page stay usable throughout. Asking answers no choice and gives a plan's owner no turn.
>
> ## Tests
> In `tests/Salon.UI.Tests`, through the rendered components and the real `SentMoves` and command interface; `CommandBarTests`, `OneChatTests` and `AskDeskTests` show how. Use controlled completions, not sleeps. Cover:
> - found, missing, approved and unnameable quotations, from the plan and from the gate step, and the right position where two quotations have the same name;
> - a change of selection while composing, and another repository and back;
> - a plan owner's draft and an ordinary Desk draft, both kept;
> - a second Ask, with return and with discard;
> - the slash line in both modes;
> - a refused send, a saved question with no turn, a busy Desk, a duplicate submission, and a late completion with newer typing;
> - focus on opening and on Cancel, as far as these tests can show it.
> Keep both skins alike: the control and the composer are outside the skins, so neither skin gets code of its own for this.
>
> ## Docs
> - `layout.md`: amend the line on `/` in "The command bar" with the one exception, and say where the control and the draft's subject stand.
> - `page.md`: describe the journey under a heading `Ask about a landing`, exactly so worded, because the plan's gate quotes that section to the person. Write it for a person using the page. Do not describe reopening a source from a reply, which is not built yet.
>
> ## Bounds
> Write only in `src/` and `tests/` of Salon.Core, Engine, Host and UI, `src/Salon.Cli`, `src/Salon.Mock`, and the docs `manual/page.md`, `manual/server.md`, `styles/layout.md` and `concepts/SAL-CN-10-gate.md` under `docs/salon`. If something outside is needed, say so and do not change it.
>
> Done when the cases above and the existing suites pass. In your final message say where the draft is held, what step d can use to show a question's source, what you could not check without a browser, and where the code contradicts the plan.
>
> The step's line, as the user approved it: **Ask without leaving the landing.** Put Ask Desk by the quotation in the right-hand column, which keeps the selection and offers a way to the bar. Follow The command bar in layout.md. Only the header bar takes messages and names the listener before sending. Amend its line about slash commands in this step. Only while composing a question with an attached quotation, a leading slash is literal. Exercise the same line as a command in ordinary mode and as text in this draft. Use the existing pending-message handling. Keep the text on refusal, show why and leave reading and permitted gate actions available. Do not clear newer typing on a late completion. Test selection changes, another repository, the owner's draft, an ordinary Desk draft, a second Ask and a failed send through the shared interaction and command paths. Keep both skins alike. Update `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`. In the page manual put the journey under the heading `Ask about a landing`.
>
> This is step SAL-PL-56c of the plan in docs/salon/plans/SAL-PL-56-ask-about-a-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The work is finished: Ask Desk now sits beside each found quotation of a waiting landing and opens a question in the header's command bar. Step `c` of the plan is ticked.  The build passed. The new tests and the related UI, Host and Engine tests I selected passed; I did not run the whole suite.  **What you get** - The bar shows the Desk, plan and gate, short commit and source apart from the question. They stay fixed if you select something else. - While you write a question, a leading `/` is plain text; otherwise it is still a command. - A refused question stays in the box with the reason, and a late answer does not clear newer typing. - A second Ask asks you to keep or discard the unsent question. - `layout.md` is updated, and `page.md` has the `Ask about a landing` section.  **Where the draft is held:** in `WorldSession.Questions` (`src/Salon.UI/QuestionDrafts.cs`), in memory for the page session only. There is at most one per repository checkout.  **For step d:** `QuestionDraft.About` is the `QuoteReference` and `Source` is its label while the question is unsent. After sending, use the reference recorded on the conversation line and `GateSources.ForReading`. The page can now filter by checkout through `RepositoryView.Checkout`.  **Not checked without a browser** - Real focus movement on opening and Cancel. - Where the header's "Question" button sits next to the waiting count. - Narrow-page layout. - The mock scenes set no landing checkout, so they show no Ask Desk control. That is for step e.  **Where the code differed from the plan** - The page had no way to tell which checkout holds a repository key. I added `RepositoryView.Checkout`, filled in by `FolderTaskFeed`, and updated one Host test to match. - The mock world still takes a question without its passage.  **One judgement call to check:** if the same plan and gate are quoted again, your next press of Ask Desk carries the unsent words to the new passage without the keep-or-discard prompt, because the old one can no longer be sent. This happens even if you press a different passage. | 323236 | 54d9027e |
| check | 1 | driver | failed: check failed: test: 3 tests failed: `Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own…` and 2 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Ask Desk now sits beside each found quotation of a waiting landing and opens a question in the header's command bar. Step `SAL-PL-56c` is ticked in the plan.  The last check failed on three tests, now fixed: - **`CommandBar.razor`:** a property named `Box` is a word the plane-skin scan forbids outside the plane, so it is now `Words`. - **`MachineTests.cs`:** two Host tests did not expect the new checkout on each repository.  The build passes, and so do the tests I selected: the three that failed, plus the feed, command bar and Ask tests. I did not rerun the whole suite; salon's check does that.  **What you get** - The bar shows the Desk, plan and gate, short commit and source apart from the question. They stay fixed if you select something else. - While you write a question, a leading `/` is plain text; otherwise it is still a command. - A refused question stays in the box with the reason, and a late answer does not clear newer typing. - A second Ask asks you to keep or discard the unsent question. - `layout.md` is updated, and `page.md` has the `Ask about a landing` section.  **Where the draft is held:** in `WorldSession.Questions` (`src/Salon.UI/QuestionDrafts.cs`), in memory for the page session only. There is at most one per repository checkout.  **For step `SAL-PL-56d`:** while a question is unsent, `QuestionDraft.About` is its `QuoteReference` and `Source` is the source's label. After sending, use the reference recorded on the conversation line with `GateSources.ForReading`. The page can filter by checkout through `RepositoryView.Checkout`.  **Not checked without a browser** - Real focus movement on opening and on Cancel. - Where the header's "Question" button sits next to the waiting count. - The narrow-page layout. - The mock scenes set no landing checkout, so they show no Ask Desk control. That is for step `SAL-PL-56e`.  **Where the code differed from the plan** - The page had no way to tell which checkout holds a repository key. I added `RepositoryView.Checkout`, filled in by `FolderTaskFeed`. - The mock world still takes a question without its passage.  **One judgement call to check:** if the same plan and gate are quoted again, your next press of Ask Desk carries the unsent words to the new passage without the keep-or-discard prompt, because the old one can no longer be sent. This happens even if you press a different passage. | 62726 | de500502 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A mouse press cannot reach the header's "Question" button   The new `.bar-question` button (`CommandBar.razor`, in `.bar-side`) lies on the stand-in inside `.bar-wrap`. In `src/Salon.UI/wwwroot/bar.js` the wrap's `pointerdown` handler calls `reopen()` for every press except one on `.bar-others`. The panel (z-index 20, against 1 for `.bar-side`) then covers the button before the press ends, so the browser gives the button no click and `Return` does not run. The comment above `others` in that file describes exactly this hazard. The person gets the panel with the ordinary line in it, and the button that would return to the question is beneath the panel. This is the only way back from another repository, and the way back to the same gate and draft on a narrow page, both of which the task asks for. `page.md` also promises it. Let `.bar-question` by in both the `pointerdown` and `mousedown` handlers, as `.bar-others` is. The bUnit tests click the element directly, so they cannot see this; a test of the script in `tests/Salon.Engine.Tests/Scripts/` that presses the button with a real pointer would. I found this by reading the script and the styles, not in a browser: no mock scene shows Ask Desk. - to fix: server.md still says the page has no control for this   `docs/salon/manual/server.md` line 67, under "A question about a quoted passage", says "The page does not yet offer a control for this." This change adds that control, so the sentence is now false. The file is within what the author could write. Remove the sentence or point to "Ask about a landing" in `page.md`. - unverified: Focus after "Go to the current landing" from elsewhere   `GoToLandingAsync` selects the landing's node and calls the script's `back` in the same synchronous part of the click handler. As I understand Blazor, the script call goes out before the column is drawn again. Where something else was selected, `[data-landing=...]` would not be on the page yet, and the focus would go to the heading of the old column. The selection itself does move. I could not watch this in a browser. Calling `back` after the render, as `_focusQuestion` does for opening, would avoid the doubt. - unverified: Ask Desk and the composer were not seen in a browser   The mock scenes give no checkout for a landing, so `look` cannot show the control, the subject lines, the "Question" button beside the waiting count, or the layout below 640 pixels. Real focus on opening and on Cancel is also unseen. SAL-PL-56e adds the scene. - follow-up: Ask Desk pressed while a question is on its way   While a sent question waits for salon's answer its draft is still held. Pressing Ask Desk on another passage then says "This question is unsent." If the first is accepted before the person chooses, `QuestionDrafts.Discard` clears `Instead` with it, the composer closes and the new press is lost. If the landing was quoted again meanwhile, `Ask` copies the words already sent into the new draft. The window is short and nothing is sent to the wrong place. | 238274 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Step `SAL-PL-56c` is built and ticked in the plan, and the review's points are fixed. The build passes, as do the 140 tests I selected, including the browser tests of the bar script. I did not rerun the whole suite; salon's check does that.  **What you get** - Ask Desk sits beside each found quotation of a waiting, unapproved landing, and opens a question in the header's command bar. - The bar shows the Desk, plan and gate, short commit and source apart from the question. They stay fixed if you select something else. - While you write a question, a leading `/` is plain text; otherwise it is still a command. Your ordinary draft is left as it was. - A refused question stays in the box with the reason, and a late answer does not clear newer typing. - A second Ask asks you to keep or discard the unsent question. - `layout.md` is updated, `page.md` has the `Ask about a landing` section, and `server.md` now points to it.  **Fixed since the review** - A mouse press now reaches the header's "Question" button. A browser test holds this. - `server.md` no longer says the page has no control for this. - "Go to the current landing" now moves focus after the page has redrawn. - If you press Ask Desk on another quotation while a question is being sent, the new draft now opens once the send succeeds, instead of being lost.  **Where the draft is held:** in `WorldSession.Questions` (`src/Salon.UI/QuestionDrafts.cs`), in memory for the page session only. There is at most one per repository checkout.  **For step `SAL-PL-56d`:** while a question is unsent, `QuestionDraft.About` is its `QuoteReference` and `Source` is the source's label. After sending, use the reference recorded on the conversation line with `GateSources.ForReading`. The page can filter by checkout through `RepositoryView.Checkout`.  **Not checked in a browser** - Ask Desk, the composer and the narrow layout on the real page. The mock scenes give no landing checkout, so no control appears; that is for `SAL-PL-56e`. - Real focus movement on opening, on Cancel and after "Go to the current landing".  **Left as it is** - A pinned bar covers the "Question" button, so you have to close the bar to use it. - If the landing is quoted again while a question is being sent and you press Ask Desk then, the new draft starts with those words. You could send them twice.  **Where the code differed from the plan** - The page had no way to tell which checkout holds a repository key. I added `RepositoryView.Checkout`, filled in by `FolderTaskFeed`. - The mock world still takes a question without its passage.  **One judgement call to check:** if the same plan and gate are quoted again, your next press of Ask Desk carries the unsent words to the new passage without the keep-or-discard prompt, because the old one can no longer be sent. This happens even if you press a different passage. | 74350 | 614087d2 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Ask Desk and the composer were not seen in a browser   The mock scenes give no checkout for a landing, so `look` shows neither the control, the subject lines nor the header's "Question" button. Not seen: their layout beside the waiting count and below 640 pixels, and real focus on opening, on Cancel and after "Go to the current landing". The last now runs after the render, which answers the earlier doubt by reading only. The browser test does hold that a real press on `.bar-question` reaches the button. I looked at the `questions` scene at 1440 and 500 pixels: the count for other agents still sits where it should inside the new `.bar-side`. SAL-PL-56e adds the scene. - follow-up: No direct way to the gate from an open composer   "Question" in the header is drawn only for a draft that is not being composed, and "Go to the current landing" only where the landing has changed. On a narrow page, pressing Back on the column while composing clears the selection but leaves the composer open, because `Session.Repository` does not change. The person then sees the draft with no button to its gate. Cancel and then "Question" does lead back to both without selecting the plan, so the task's requirement is met, but nothing says so. Making the plan and gate in `.bar-subject` (`CommandBar.razor`) a button that calls `GoTo` would mend it. SAL-PL-56e walks this path and is a good place for it. - follow-up: A pinned bar covers the "Question" button   With the bar pinned, the panel (z-index 20) lies over `.bar-side` (z-index 1). After Cancel or a move to another repository, a mouse cannot reach "Question" until the bar is unpinned. `.bar-others` has the same limit. `page.md` says a kept question is reached from "Question" in the header and does not mention this. The way back could also be drawn inside the panel. - follow-up: Words on their way can be copied to a requoted landing   If the landing is quoted again while a question is being sent, and Ask Desk is pressed before the answer, `QuestionDrafts.Ask` copies the words already sent into the new draft. If the first send is then accepted, the new draft still holds them and the person could send them twice. The window is short and nothing is sent without a press of Send. The author names this as left. `Ask` cannot tell that the held draft is on its way; a mark on the draft set in `AskAsync` would let it start the new one empty. | 213120 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 3 tests failed: `Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own…` and 2 more. It was run twice: Salon.UI.Tests.SkinSeamTests.Nothing_outside_the_planes_own_files_names_a_ring_a_slot_a_zoom_band_a_layout_or_a_position, Salon.Host.Tests.MachineFeedTests.Tasks_of_every_listed_repository_are_shown_each_under_its_key_in_the_order_of_the_list, Salon.Host.Tests.MachineFeedTests.A_missing_repository_is_marked_and_looked_for_again_only_after_ten_seconds_while_others_go_on alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,316 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,317 tests passed

## Tool calls

- implement attempt 1: `read_file` 38, `search_files` 35, `list_files` 1, `build` 2, `test` 7, `plan_step` 1, 1 refused
- implement attempt 2: `search_files` 6, `read_file` 3, `build` 1, `test` 1
- review attempt 1: `read_file` 13, `build` 1, `search_files` 8, `test` 1, 1 refused
- implement attempt 3: `search_files` 2, `read_file` 6, `build` 1, `test` 1
- review attempt 2: `read_file` 16, `build` 1, `test` 2, `search_files` 7, `look` 2

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Ask Desk and the composer were not seen in a browser   The mock scenes give no checkout for a landing, so `look` shows neither the control, the subject lines nor the header's "Question" button. Not seen: their layout beside the waiting count and below 640 pixels, and real focus on opening, on Cancel and after "Go to the current landing". The last now runs after the render, which answers the earlier doubt by reading only. The browser test does hold that a real press on `.bar-question` reaches the button. I looked at the `questions` scene at 1440 and 500 pixels: the count for other agents still sits where it should inside the new `.bar-side`. SAL-PL-56e adds the scene. - follow-up: No direct way to the gate from an open composer   "Question" in the header is drawn only for a draft that is not being composed, and "Go to the current landing" only where the landing has changed. On a narrow page, pressing Back on the column while composing clears the selection but leaves the composer open, because `Session.Repository` does not change. The person then sees the draft with no button to its gate. Cancel and then "Question" does lead back to both without selecting the plan, so the task's requirement is met, but nothing says so. Making the plan and gate in `.bar-subject` (`CommandBar.razor`) a button that calls `GoTo` would mend it. SAL-PL-56e walks this path and is a good place for it. - follow-up: A pinned bar covers the "Question" button   With the bar pinned, the panel (z-index 20) lies over `.bar-side` (z-index 1). After Cancel or a move to another repository, a mouse cannot reach "Question" until the bar is unpinned. `.bar-others` has the same limit. `page.md` says a kept question is reached from "Question" in the header and does not mention this. The way back could also be drawn inside the panel. - follow-up: Words on their way can be copied to a requoted landing   If the landing is quoted again while a question is being sent, and Ask Desk is pressed before the answer, `QuestionDrafts.Ask` copies the words already sent into the new draft. If the first send is then accepted, the new draft still holds them and the person could send them twice. The window is short and nothing is sent without a press of Send. The author names this as left. `Ask` cannot tell that the held draft is on its way; a mark on the draft set in `AskAsync` would let it start the new one empty."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/GateQuoteList.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/QuestionDrafts.cs`
- `src/Salon.UI/SentMoves.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/bar.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.UI.Tests/AskAboutLandingTests.cs`
