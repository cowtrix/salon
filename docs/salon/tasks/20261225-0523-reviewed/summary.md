---
task: 20261225-0523-reviewed
address: SAL-TK-849
workflow: reviewed
steps: SAL-PL-81p
stopped: reviewed
started: 2026-12-24T18:24:00Z
ended: 2026-12-24T18:43:29Z
branch: sal/tk-849
base: f7daacae134b69a7641fa1bb09bc5158bfc22c66
tokens: 450246
by-model: claude-opus-5-6=107170, claude-sonnet-5-6=235906
budget: 0
---

# Task 20261225-0523-reviewed

## Task

> What is wanted: three small faults of the inline arrangement mended, each with a test, and a waiting proposal in the scene `actions`. `Inline` is `Conversation.Inline`, set so far only by that scene.
>
> The files below are a start, not a limit. Each cause was found by reading the code; nothing was run.
>
> **1. The words of a taken answer go at the person's next act**
> - `src/Salon.UI/World/ConversationView.razor`: `AnswerAsync` sets `_answerTold` only near its end. A refused answer returns before that, so the old words stay above the list beside the new refusal.
> - They are to go once the next answer in that conversation is taken or refused, or a message is sent. A next answer with words of its own shows its own.
> - The view's own `SendAsync` is not the only way a message is sent: with `Writes` cleared the view draws no box, and the message is written elsewhere on the page. Sent moves are held in `SentMoves` (`src/Salon.UI/SentMoves.cs`), which the view reads through `Sent.On(SentMoves.MessageTo(Node.Id))` and hears of through `OnSent`. Cover a message sent that way too.
> - This holds for rows in the lane as well as inline. A real answer may carry a warning, such as that the Desk took no turn, so the words must still be shown at first and announced (`role="status"`).
>
> **2. A waiting proposal's buttons stand beside its line**
> - A proposal in state `Waiting` counts as answered, so inline it is a closed line. `src/Salon.UI/World/Widgets/PendingItem.razor` draws `Actions` in the header, and draws the header only once the line is open. `ProposalView.razor` puts "Start now" and "Drop wait" in `Actions` (`.wait-moves`).
> - They are to be seen and pressed without opening the line, on a page that may write. They are buttons of their own beside the line's control, never inside `button.ended-line`, and are drawn once, also when the line is open. At a narrow width they wrap and do not squeeze the line's words out.
> - Other widgets pass `Actions` too. No other answered or ended line is to gain a control.
> - The folded card of the older arrangement stays as it is.
>
> **3. A dismissed draft keeps the person's edit**
> - Inline, a dismissed draft moves from the list of open actions to that of ended ones (`OpenCards`, `EndedCards`). That makes a new `DraftView`, and by then the kept edit has been removed from `WorldSession.DraftEdits` and from the browser's storage. So the card opens to the Desk's words.
> - It is to open to the text as edited until the page is left.
> - The stored edit is still removed, as `docs/salon/manual/page.md` says, and `Sending_or_dismissing_removes_the_stored_edit` in `tests/Salon.UI.Tests/DraftItemTests.cs` must pass unchanged. So the text has to be held somewhere that lives as long as the page and is no kept edit.
> - A new draft that replaces one still shows the Desk's new text, and one draft's edit never shows on another draft or checkout.
>
> **Scene.** `Actions` in `src/Salon.Mock/Scenes.cs` gets a proposal that waits; the scene `waiting-proposals` in the same file shows how `Propose` is called for one. Every action of `actions` names a message (`row:`) or says what it belongs to (`belongs:`). Give it a message of its own. Where a test in `ConversationRowsViewTests.cs` fails only because the scene has one more action, mend it without weakening what it catches.
>
> **Tests: `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`**
> - Copy `Inline_an_answered_action_is_one_line_with_its_answer_which_one_press_opens_to_the_card`; its helper `DrawInline` draws any items and drafts.
> - For (1), start from `In_rows_focus_moves_on_after_an_answer_that_was_taken_with_something_to_say…`, then change `FakeCommands.Answer` to a refusal and answer another action. Cover a sent message too.
> - For (2), check that the buttons are there with the line closed, that they are not inside the line's control, that pressing one sends its option, and that they are absent on a page that may not write.
> - For (3), edit an open draft, dismiss it, have the feed give it as dismissed, and open its line. `DraftItemTests.cs` has `DraftCommands` and a feed whose conversation can change.
>
> **Documentation.** `docs/salon/manual/page.md`: "A proposal approved to wait" and the passage on the Desk's drafts, only where what they say no longer holds.
>
> **Not in this step**
> - A sent draft's line, which has no control, stays as it is.
> - The "N below" marker and the "Newest ↑" button can cover part of a card at a narrow width. The person is to judge that at the gate. Do not change it here, but say if your buttons end up beneath one.
>
> **Look before you finish** (`AGENTS.md`, "Looking at the page")
> - Scene `actions`, the Desk (`/plane?at=demo%2F%40desk`), at widths 1400 and 390: the waiting proposal's line closed and open; a draft edited, dismissed and opened again; an answer followed by another act.
> - Scene `waiting-proposals`, to see that the older arrangement is unchanged.
>
> The person reads your account at the gate. Say in plain words what now happens in each of the three cases, what you saw at each width, and what you could not check.
>
> The step's line, as the user approved it: **Answered lines keep buttons and edits.** Three faults that the review of `SAL-PL-81d` found are mended. (1) In `src/Salon.UI/World/ConversationView.razor`, the words of a taken answer that stand above the list (`_answerTold`) go once the person's next answer in that conversation is taken or refused, or a message is sent, so that they never stand beside a later refusal; real conversations in rows show these words too. (2) Where `Inline` is set, a proposal that waits on other work shows "Start now" and "Drop wait" beside its line without the line being opened, on a page that may write, as `docs/salon/manual/page.md` says of these buttons ("outside the fold"). They are buttons of their own, not inside the control that opens the line. (3) Where `Inline` is set, a draft that the person edited and then dismissed opens to the text as edited until the page is left, as in the older arrangement, and not to the Desk's first words. The scene `actions` of `src/Salon.Mock/Scenes.cs` gets a proposal that waits, so that the person sees its line at `SAL-PL-81f`. Tests in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, copying `Inline_an_answered_action_is_one_line_with_its_answer_which_one_press_opens_to_the_card`, catch an answer's words that stay beside a later refusal, a waiting proposal whose buttons need its line opened, and a dismissed draft that lost its edit. The author looks at the scene at widths 1400 and 390.
>
> This is step SAL-PL-81p of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All three faults are mended and plan step `SAL-PL-81p` is ticked. On the last run, the selected test classes passed (267 tests). An earlier, wider run of the UI and host tests also passed (4036 and 504). After that run I changed only CSS, which was followed by a passing build, and one passage in the manual.  **What now happens** 1. **Words after a taken answer:** they appear and are announced as before. They go when the next answer is taken or refused, or when a message is sent from anywhere on the page. 2. **A waiting proposal drawn as one line:** "Start now" and "Drop wait" stand beside the line, whether it is open or closed, and only on a page that may write. A refused press now says why there, instead of inside the closed card. 3. **A dismissed draft:** it opens to your edited text until you leave the page. The stored edit is still removed, and a sent draft is treated the same way.  **What I saw**  \| Scene \| Width \| Result \| \|---\|---\|---\| \| `actions`, Desk \| 1400 \| Buttons sit on the line, with its title slightly cut; they are drawn once when it is open. "Drop wait" with the line closed gave "Wait dropped" and no buttons. The dismissed draft opened to the edited text. \| \| `actions`, Desk \| 390 \| The badge and buttons wrap below the title, which is cut short. The dismissed draft opened to the edited text, though "Dismissed" on its line is cut to "Dism…". \| \| `actions`, plan owner's conversation \| 1400 and 390 \| The words after an answer were gone once I sent a message. \| \| `waiting-proposals` \| 1400 \| The older cards look as expected. \|  I used the plan owner's conversation for the answer check because the mock's answers in the Desk return no words.  **Your buttons and the markers:** at 390 they were not under the "N above" or "N below" markers. At 1400 they sit in the same columns as those markers, so one could cover "Drop wait" when the line is at the top or bottom of the list. No picture caught this happening, and I did not change the markers.  **Not checked** - I did not run the new tests against the old code. - A refused answer following a taken one is covered by a test, but I did not see it on the page. - I did not check dark mode, a screen reader, or `waiting-proposals` at 390. - I did not run the slower test tiers.  **Changes outside the plan's file list** - `src/Salon.UI/WorldSession.cs` holds the dismissed or sent draft's text for as long as the page is open. - In `tests/Salon.UI.Tests/PlaneTests.cs`, the fake browser storage returned the wrong thing on removal, which made a new test fail.  I also made the mock accept "Start now" and "Drop wait", because it refused every press and the scene's buttons would only have shown an error. The other things worth following up are in the report. The main one is that focus drops to the page after either button is pressed. | 235906 | 2ca17eb0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Focus is lost after "Start now" or "Drop wait"   On scene `actions` at 1400, pressing "Start now" beside the waiting proposal's line left focus on the page's body. `FocusAfter` in `src/Salon.UI/World/ConversationView.razor` looks only among open actions, and a waiting proposal is not one, so no next place is set when its buttons go. A keyboard user has to start again from the top of the page. The line's own control is still there and could take the focus. - follow-up: A draft's acts leave an earlier answer's words standing   `_answerTold` ends on an answer to an item or on a message held in `SentMoves`. A draft's "Return to Desk", send and "Dismiss" go straight from `DraftView.ActAsync` to the commands and touch neither, so by reading the code the words stay above the list after a draft is returned to the Desk, and beside a draft's refusal. The task named answers and messages through `SentMoves`, which are covered. The manual says that a return reaches the Desk as the person's message, so the same rule could hold there. - follow-up: layout.md still places the wait buttons only in the header   `docs/salon/styles/layout.md`, in the item on the one shape of pending items (about line 127), says a proposal that waits keeps "Start now" and "Drop wait" "in its header, outside the fold". Inline they now stand beside the line. `docs/salon/manual/page.md` was changed to say so. The task named only the manual, so this can go with the step that makes the one-column drawing the usual one. - unverified: A refusal after a taken answer, seen on the page   The clearing of the words by a later refusal was checked by reading `AnswerAsync` and by the passing test `The_words_of_a_taken_answer_do_not_stay_beside_a_later_refusal`, in the lane and inline. It was not seen in a browser. Nor were a screen reader, dark mode, or a refusal shown beside a shut line on the page. | 214340 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,425 tests passed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 23, `test` 3, `build` 2, `look` 17, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 21, `build` 1, `search_files` 6, `look` 12, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Focus is lost after "Start now" or "Drop wait"   On scene `actions` at 1400, pressing "Start now" beside the waiting proposal's line left focus on the page's body. `FocusAfter` in `src/Salon.UI/World/ConversationView.razor` looks only among open actions, and a waiting proposal is not one, so no next place is set when its buttons go. A keyboard user has to start again from the top of the page. The line's own control is still there and could take the focus. - follow-up: A draft's acts leave an earlier answer's words standing   `_answerTold` ends on an answer to an item or on a message held in `SentMoves`. A draft's "Return to Desk", send and "Dismiss" go straight from `DraftView.ActAsync` to the commands and touch neither, so by reading the code the words stay above the list after a draft is returned to the Desk, and beside a draft's refusal. The task named answers and messages through `SentMoves`, which are covered. The manual says that a return reaches the Desk as the person's message, so the same rule could hold there. - follow-up: layout.md still places the wait buttons only in the header   `docs/salon/styles/layout.md`, in the item on the one shape of pending items (about line 127), says a proposal that waits keeps "Start now" and "Drop wait" "in its header, outside the fold". Inline they now stand beside the line. `docs/salon/manual/page.md` was changed to say so. The task named only the manual, so this can go with the step that makes the one-column drawing the usual one. - unverified: A refusal after a taken answer, seen on the page   The clearing of the words by a later refusal was checked by reading `AnswerAsync` and by the passing test `The_words_of_a_taken_answer_do_not_stay_beside_a_later_refusal`, in the lane and inline. It was not seen in a browser. Nor were a screen reader, dark mode, or a refusal shown beside a shut line on the page."

Said by agents, in their own words:

- implement attempt 1:
  > `look` fails a step whose target is off screen ("not in view") rather than scrolling to it, and at width 390 the conversation needs opening first. Seeing one draft low in a list took several extra calls and guessed wheel distances. A `scroll into view` step, or click and type doing it themselves, would have spared that.

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/DraftView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
