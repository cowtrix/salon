---
task: 20261225-0410-reviewed
address: SAL-TK-843
workflow: reviewed
steps: SAL-PL-81d
stopped: reviewed
started: 2026-12-24T17:10:55Z
ended: 2026-12-24T18:01:58Z
branch: sal/tk-843
base: ce687be98018b0ef317e30eff78043cac3cf0194
tokens: 778513
by-model: claude-opus-5-6=152828, claude-sonnet-5-6=472857
budget: 0
---

# Task 20261225-0410-reviewed

## Task

> What is wanted: where a conversation has `Inline` set, the markers "N above" and "N below" work for the actions drawn inside messages, the focus moves on after an answer, and an answered or ended action is one line that says its answer and opens to the whole card with one press. Read your step's line in `docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md` and that plan's heading "The author's choices" (the drawings, and the items on answered lines and on where the person lands).
>
> The files below are a start, not a limit.
>
> **Where things are now**
> - `src/Salon.UI/World/ConversationView.razor`: `inline` and `rowed` are set at the top. Both calls of `Marker(...)` are drawn for `rowed` only. `Within` draws a row's actions inside its message, through `OpenCards` and then `EndedLines`; `ActionLine` makes today's plain text. `Parameters` sets what a task's question or choice may still take. `AnswerAsync` and `FocusAfter` deal with the focus.
> - The attribute step c defined is `data-open-action`. It is on the `li` of every open action, widget or draft, in the lane and inline.
> - `src/Salon.UI/wwwroot/chat.js`: `watchLane` counts `.actions-lane > li`. `focusAction` finds what gets the focus.
> - `src/Salon.UI/World/Widgets/PendingItem.razor` draws the kind, the state, `Said` and the folded body for every widget that waits, and for `DraftView`, except a sent draft, which is its own one line. `OtherView.razor` (an unknown tool, always ended) does not use `PendingItem`.
> - `src/Salon.UI/World/Widgets/ChooseView.razor` makes its `Said` at the top. `src/Salon.UI/QuestionWidgets.cs` shows what a choice holds: `Picked` for ticks, `TakenBy`, and words in `Replies` for a fork only.
>
> **Markers**
> - Drawn at every width where `Inline` is set, counting the elements with `data-open-action`, and going to the nearest. The lane's markers keep working, and their tests stay.
> - Do not put the class `actions-lane` on inline markup: the panel grows by it.
>
> **Answered and ended lines (inline only)**
> - Each shows kind, headline cut to one line, state, and the answer with who gave it. The words of the answer come from the card's own `Said`; do not word them a second time in `ActionLine`. Drawing the ended item through its own widget view, with `PendingItem` giving the one-line form, is one way that does this.
> - One press opens the whole card. For a task's answered question that one press must also lead to the follow-up box: `AskView` draws the box only while `Expanded` is set, and `ConversationView` passes `Expanded`.
> - Ended drafts and unknown tools need a line too.
> - `ChooseView` says the letters ticked, or "none", and the words of a fork answered in words, cut, each with who gave it. A plan's choice answered in words says only who answered, since its words are not held.
> - The lane's lines for real conversations may stay as they are.
>
> **Focus: a known fault to mend.** The review of step c found that the focus is lost after a gate's choice is answered, and the code shows why. `AnswerAsync` returns early on any outcome with a message, before it uses the focus target. `AnswerChoiceAsync` answers a taken choice with `new CommandOutcome(true, "… is answered: …")`, in the real `src/Salon.Host/PlanMoves.cs` as in `src/Salon.Mock/MockWorld.cs`. So a done outcome must move the focus even where it carries a message, and a refused one must leave it. The widget keeps the returned string as its refusal, so check too that a taken answer's message is not drawn as a failure.
>
> **Tests**
> - `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`: copy the marker tests that run over `LanePage` through `RunLaneAsync`, such as `Pressing_the_marker_below_brings_the_nearest_hidden_action_into_view_and_focuses_it`. `LanePage` has no `data-open-action` on its items yet, so it needs it once the script counts by that. They need Edge or Chrome.
> - `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`: copy that file's tests of the focus after an answer in the lane and of a refused answer. Cover the focus where `FakeCommands` answers `new CommandOutcome(true, "…")`, a line that does not say the answer, and a task's answered question that can no longer take a reply.
> - For that last one: `MockWorld.Conversation` returns a task's questions before it reads the inline flag, so `World.Inline(...)` has no effect on such a task. `OneConversationFeed` in `tests/Salon.UI.Tests/ProposalViewTests.cs` gives the view any `Conversation`, `Inline` included; the node must be of kind Task.
> - Mend the helper `MessageOf` in `ConversationRowsViewTests.cs`. It uses `Closest(".said > li")`, which also matches the action's own `li` when that is drawn loose in the list, so a test can pass with the action outside its message.
>
> **Not in this step**
> - `AskView.razor` and `ProposalView.razor` belong to SAL-PL-81e, which runs at the same time. In `salon.css`, keep to the rules of markers and answered lines.
> - The lane, the older arrangement, the strip and the compact form stay, with their tests. Their removal, and the lines about rows and the lane in `layout.md`, are later steps.
>
> **Look before you finish** (`AGENTS.md`, "Looking at the page")
> - Scene `actions` at widths 1400 and 390: the Desk (`/plane?at=demo%2F%40desk`), the plan's owner (`/plane?at=demo%2F%40plan%2FDEM-PL-2`) and the Specialist's conversation, whose inline drawing no one has looked at yet.
> - Press a marker, answer the gate's choices one after another, and open an answered line.
> - Scene `long-conversation`, whose real arrangement must look and answer as before.
> - At 390 the older button "Newest ↑" already covers the end of the header "Owner of DEM-PL-2" once the list is scrolled. Mending that is not asked; say whether the new markers cover anything too.
>
> The person reads your account at the gate, to judge the new arrangement. Say what you saw at each width, in plain words, and what you could not check.
>
> The step's line, as the user approved it: **Markers count inline; answers open.** Where `Inline` is set, the command bar's panel draws the markers "N above" and "N below" at every width, and `watchLane` in `src/Salon.UI/wwwroot/chat.js` counts the elements carrying the attribute that `SAL-PL-81c` defines, so that the markers count inline actions and go to the nearest. `FocusAfter` in `ConversationView` moves the focus, after an answer, to the next open action of the same message, else to the next open action in the list, else to the box to write in. Where `Inline` is set, the line of an answered or ended action shows its kind, its headline cut to one line, its state and the answer with who gave it, and is a control that opens to the whole card with one press, so that a task's question or choice still takes a follow-up. The words of the answer are those the card's header shows (`Said`), made in one place, and not made a second time by `ActionLine`. A question's header and the header of a choice taken by an option give the answer today. `ChooseView` is changed to give it for a choice answered by ticks (the letters ticked, or "none") and for a fork answered in words (the words, cut), each with who gave it; the folded card of the older arrangement then shows the same. A plan's choice does not hold the words it was answered in (`QuestionWidgets.Of(PlanChoiceView)`), so its line, where answered in words, says who answered. A proposal's state word is its answer. The rule of `docs/salon/styles/layout.md` that an answered item "is one line with the answer and who gave it" is kept. A script test in `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`, copying the test of the markers over `LanePage`, catches inline actions that are not counted or not reached (process tier, needs Edge or Chrome). Tests in `ConversationRowsViewTests.cs` catch the focus lost after an answer, a line of an answered action that does not say the answer, and a task's answered question that can no longer take a reply.
>
> This is step SAL-PL-81d of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-81d` is built and ticked. In inline conversations the markers now count and reach actions inside messages at every width, focus moves on after a taken answer, and each answered or ended action is one line that opens with one press. The build passes. The test classes I selected pass (879 tests, including the browser script tests); the full suite is left to the check step.  **What changes beyond the scene** When an answer is taken but comes with a message, that message used to show as a red failure and focus stayed put. It's now a plain line above the list, and this applies to real conversations too. A gate choice always has one, such as "DEM-PL-2d is answered: option a, …".  **What I saw at width 1400** - **Desk:** the answered lines and "8 below" show. The marker covered the end of one line at the bottom edge until scrolled. - **Plan's owner:** "below" went to the next waiting choice. Choosing it turned it into "Chosen · Its starter only by you" and moved focus to the tick choice. "Above" went back to the open question, and an answered line opened to its card. - **Specialist:** the answered line reads "Chosen · Yes by you" and the open choice is a full card. I didn't answer anything there.  **What I saw at width 390** - **Answered lines:** the headline is cut to a few letters ("Is the …"), and the answer is cut too ("you: Yes, n…"). I kept one row as asked; two rows in narrow windows would read better if you want that. - **Gate choices:** choosing one moved focus to the next, and the message showed above the list. - **Markers:** they cover the top-right and bottom-right corners of the list, but not the header. "Newest ↑" still covers the header, as before.  **Long conversation (width 1280)** The real arrangement looks as before. Choosing an option there left an "answered" line and moved focus to the next question.  **Things you might hit while judging** - **Approve doesn't work in the mock:** it refuses with "Choose an option or say something, not both." I saw this in `long-conversation`; from the code, the `actions` scene should do the same. I didn't fix it. - **Open questions:** inline, you have to press "No replies yet" to get the reply box. That card belongs to `SAL-PL-81e`. - **Drafts:** Send and Dismiss don't move focus, and a sent draft's line doesn't open.  **Not checked** - I didn't answer two gate choices in a row in one browser session, or send the tick choice there. - I didn't try the keyboard, dark pages, a real salon or a task page's Step tab. - The follow-up box on a task's answered question is covered only by a component test, since no scene shows a task inline.  **Files outside the plan's list** - `WidgetTable.cs` holds the small record that tells a card it's drawn as a line. - `OtherView.razor` needed its own change because unknown tools don't use `PendingItem`.  I also fixed the `MessageOf` test helper, which could pass with an action sitting outside its message. | 342656 | 952eb7ef |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-81d` is built and ticked. The build passes, all 4023 UI tests pass, and the 20 browser script tests for the chat pass. The rest of the suite is left to the check step.  **What works now** - **Markers:** where a conversation is inline, "N above" and "N below" are drawn at every width, count the actions inside messages and go to the nearest. - **Focus:** after a taken answer it moves to the next open action, even when the answer comes back with a message. A refused answer leaves it where it was. - **Answered and ended actions:** each is one line that opens with one press. A task's answered question then offers its follow-up box. - **Choices:** ticked choices show the letters or "none", and a fork answered in words shows the words.  **Mended in this attempt** - **The two failed tests:** my earlier change showed a taken answer's message above the list everywhere. A conversation without rows now shows it on the card again, as before. - **Focus after the last answer:** in the command bar it went nowhere. It now goes to the bar's message box, and a new browser test covers it.  **One limit:** without rows, such as a real conversation in a narrow window, a taken answer's message is still drawn in the failure style. Two existing tests require that, so I left it. Inline conversations show it as a plain line.  **What I saw at width 1400** - **Desk:** the answered lines and "8 below" show. The marker covers the end of the line at the bottom edge until you scroll. - **Plan's owner:**   - "Below" went to the next waiting choice.   - I answered all three gate choices in a row. Focus moved on each time, then to the message box.   - The answered lines read "The last fifty by you", "Its starter only by you" and "a by you", with a plain message above the list. - **Specialist:** the answered line reads "Chosen · Yes by you" and the open choice is a full card. I didn't answer it. The column beside it also says "No Specialist 'Exports' is listed", which I didn't look into.  **What I saw at width 390** - **Answered lines:** the headline is cut to a few letters ("Is the …"), and a long answer is cut too. I kept one row, as asked. - **Gate choices:** answering one moved focus to the next, and the message showed above the list. - **Markers:** they cover the list's top-right and bottom-right corners, not the header. "Newest ↑" still covers the end of the header, as before.  **Long conversation (width 1280):** it opened without delay and looks arranged as before.  **Seen in the first attempt, not repeated** - "Above" went back to the open question, and an answered line opened to its card. - On the long conversation, choosing an option left an "answered" line and moved focus to the next question. - **Approve refuses in the made-up world** with "Choose an option or say something, not both."  **Also worth knowing while judging** - **Open questions:** inline, you press "No replies yet" to get the reply box. That card belongs to `SAL-PL-81e`. - **Drafts:** Send and Dismiss don't move focus, and a sent draft's line doesn't open.  **Not checked:** keyboard use beyond sending the tick choice, dark pages, a real salon and a task page's Step tab. The follow-up box is covered only by a component test, since no scene shows a task inline.  **Files outside the plan's list** - `WidgetTable.cs` holds the small record that tells a card it is drawn as a line. - `OtherView.razor` needed its own change because unknown tools don't use `PendingItem`.  I also fixed the `MessageOf` test helper, which could pass with an action sitting outside its message. | 130201 | dd9d335f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A taken answer's message stays above the list   In `ConversationView.razor`, `_answerTold` is set only by a later taken answer. A refused answer returns before that line, and sending a message does not touch it. So "DEM-PL-2c is answered: option a …" stays under the header for as long as the panel shows that conversation, also beside a later refusal of another action. For a gate's choice it also repeats what the answered line says. The same muted line now carries warnings in real rowed conversations, such as "… was started, but the Desk could not be told. Do not approve it again.", which are easy to miss in that style. Clear it when the next answer or message is sent, and consider whether a warning needs more weight. - follow-up: A waiting proposal's buttons are behind its line   A proposal in state Waiting counts as answered, so inline it is drawn as a closed line, and `PendingItem` draws `Actions` ("Start now", "Drop wait") only once the line is open. `docs/salon/manual/page.md` says of these buttons: "They stand in its header, outside the fold". The step's text asks for one line that opens, and the lane's plain text had no buttons at all, so this is no fault of the step. The person should judge it at the gate, and `SAL-PL-81g` should either change the manual or keep the buttons on the line. Read from the code; the scene `actions` was not seen to hold such a proposal. - follow-up: A sent draft's line does not open   `DraftView` draws a sent draft as `p.draft-sent`, with its kind, target and "Sent", and no control. Every other ended action inline now opens with one press, so the text that was sent cannot be read again from its line. The task describes a sent draft as "its own one line", so leaving it was a fair reading, and the author said so. - follow-up: A dismissed draft opens to the Desk's words, not the edit   `DraftView` says that an ended draft "keeps what was edited, to copy". Inline, a dismissed draft moves from `ol.inline-actions` to `ul.ended-cards`, which makes a new `DraftView`; the kept edit has been removed by then, so the opened card starts from `Draft.Text`. In the older arrangement the same component stays in one list and keeps the edited text. Read from the code, not tried on the page. It matters once `SAL-PL-81g` makes inline the only arrangement. - unverified: A task's follow-up box was not seen on a page   No made-up scene draws a task's conversation inline, so opening a task's answered question and sending a follow-up is held only by the component test `Inline_a_tasks_answered_question_takes_a_follow_up_after_one_press_on_its_line`, which passes. A task's choice (`ChooseView`, by the same `CanFollowUp` and `Expanded`) was read in the code and has no test of its own inline. | 305656 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer…` and 1 more. It was run twice: Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer_that_carries_a_message_shows_it_on_the_page, Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer_that_carries_a_message_still_shows_it_once_the_fork_is_shown_answered alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,408 tests passed

## Tool calls

- implement attempt 1: `read_file` 50, `search_files` 37, `list_files` 1, `build` 2, `test` 3, `report` 1, `look` 15, `plan_step` 1, 4 refused
- implement attempt 2: `read_file` 17, `search_files` 19, `build` 3, `test` 6, `look` 12, `plan_step` 1
- review attempt 1: `read_file` 29, `build` 1, `search_files` 10, `look` 10, `test` 2

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A taken answer's message stays above the list   In `ConversationView.razor`, `_answerTold` is set only by a later taken answer. A refused answer returns before that line, and sending a message does not touch it. So "DEM-PL-2c is answered: option a …" stays under the header for as long as the panel shows that conversation, also beside a later refusal of another action. For a gate's choice it also repeats what the answered line says. The same muted line now carries warnings in real rowed conversations, such as "… was started, but the Desk could not be told. Do not approve it again.", which are easy to miss in that style. Clear it when the next answer or message is sent, and consider whether a warning needs more weight. - follow-up: A waiting proposal's buttons are behind its line   A proposal in state Waiting counts as answered, so inline it is drawn as a closed line, and `PendingItem` draws `Actions` ("Start now", "Drop wait") only once the line is open. `docs/salon/manual/page.md` says of these buttons: "They stand in its header, outside the fold". The step's text asks for one line that opens, and the lane's plain text had no buttons at all, so this is no fault of the step. The person should judge it at the gate, and `SAL-PL-81g` should either change the manual or keep the buttons on the line. Read from the code; the scene `actions` was not seen to hold such a proposal. - follow-up: A sent draft's line does not open   `DraftView` draws a sent draft as `p.draft-sent`, with its kind, target and "Sent", and no control. Every other ended action inline now opens with one press, so the text that was sent cannot be read again from its line. The task describes a sent draft as "its own one line", so leaving it was a fair reading, and the author said so. - follow-up: A dismissed draft opens to the Desk's words, not the edit   `DraftView` says that an ended draft "keeps what was edited, to copy". Inline, a dismissed draft moves from `ol.inline-actions` to `ul.ended-cards`, which makes a new `DraftView`; the kept edit has been removed by then, so the opened card starts from `Draft.Text`. In the older arrangement the same component stays in one list and keeps the edited text. Read from the code, not tried on the page. It matters once `SAL-PL-81g` makes inline the only arrangement. - unverified: A task's follow-up box was not seen on a page   No made-up scene draws a task's conversation inline, so opening a task's answered question and sending a follow-up is held only by the component test `Inline_a_tasks_answered_question_takes_a_follow_up_after_one_press_on_its_line`, which passes. A task's choice (`ChooseView`, by the same `CanFollowUp` and `Expanded`) was read in the code and has no test of its own inline."

Said by agents, in their own words:

- implement attempt 1:
  > `look`'s click step does not scroll its target into view and refuses a name or selector that matches several things, so reaching one card in a long list took several extra looks of guessed wheel steps. A click that scrolls first would have spared them.

## Files reported changed

- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/OtherView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/World/Widgets/WidgetTable.cs`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
