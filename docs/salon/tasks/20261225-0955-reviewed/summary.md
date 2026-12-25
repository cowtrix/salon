---
task: 20261225-0955-reviewed
address: SAL-TK-854
workflow: reviewed
steps: SAL-PL-81g
stopped: reviewed
started: 2026-12-24T22:56:03Z
ended: 2026-12-25T00:54:59Z
branch: sal/tk-854
base: c0bf2f399d1803425707f0ade2a91df1383dc262
tokens: 860568
by-model: claude-opus-5-6=147888, claude-sonnet-5-6=564792
budget: 0
---

# Task 20261225-0955-reviewed

## Task

> What is wanted
>
> Every conversation is drawn in one arrangement at every width: rows, newest first by time, each open action as a full card inside its message, each answered or ended one as a line that opens. The page already draws this where a conversation has `Inline` set. This step makes it the only drawing and takes out the two others: the lane (`Rowed`, wide window) and the older list with its "Waiting on you" strip. `ConversationView` reads neither `Rowed` nor `Inline` afterwards.
>
> The files below are where to start, and no limit within the step's files.
>
> Where in the code
>
> `src/Salon.UI/World/ConversationView.razor`
> - The block at the top computes `shown`, `inline`, `rowed`, `rows`, `loose`, `body`, `looseItems` and `shownDrafts`, and the markup has three branches. The `inline` branch (`div.rows > div.row > ol.said > li`, with `Within`) is the one that stays. The message just sent (`unlisted`), "Nothing said yet.", the markers and the terminal commands under a task's conversation (which use `waiting`) stay too.
> - What serves only the removed arrangements goes: `SetSpread` and `_spread`, `GoToAsync` and `_widgets`, the strip, `EndedLines` and `ActionLine`, the `lane` side of `OpenCards`, the `rowed` argument of `MessageItem`, `InlineIn`, and the `stays` branch of `AnswerAsync` where nothing reaches it any more. Check each for other users before removing it.
> - What stays: `Marker`, `SetHidden`, `Within`, `EndedCards`, `Line`, `_openLines`, `_answerTold` and `FocusAfter`. `FocusAfter` must build its rows from the same items and drafts as the drawing does.
> - `InlineIn` also asks for `Docked`, so today a conversation outside the bar is never drawn inline. There are two such uses: a task's Step tab at full width (`src/Salon.UI/World/TaskSubject.razor`, line 41) and a link's conversation in the column (`src/Salon.UI/World/WorldColumn.razor`, line 96, which gives no `Node` and no `Commands`). Both take the one arrangement. There `.said-scroll` does not scroll by itself (`salon.css` gives the overflow to `.conversation.docked`), so check that the markers behave. Drafts stay in the bar only, as `Docked && Commands is not null` has it now.
>
> `src/Salon.UI/ConversationRows.cs`: `Of` loses its argument `inline` and always groups and orders. Its doc comments speak of actions "beside" a message and of "where inline is true"; they should say what is now so.
>
> `src/Salon.UI/wwwroot/chat.js`: `spreadQuery`, the part of `start` that calls `SetSpread`, and `stickMessages` with its call go. `focusAction`, `keepPlace` and `watchLane` stay.
>
> `src/Salon.UI/wwwroot/salon.css`: the rules named in the step's line are around lines 183, 1084-1105 and 1133-1134. The compact form's rules are written under `.actions-lane`; with the lane gone they match nothing, and can go here with it.
>
> What is left to later steps
>
> - `SAL-PL-81h` removes the compact form: `Compact`, `Line` and `Buttons` of `PendingItem`, the "Details" button, the cascading `Compact` value, and `Open` with its call in `chat.js`. Leave these and their component tests, though no conversation uses the compact form after this step.
> - `SAL-PL-81j` removes the flags `Rowed` and `Inline` from `Conversation`, what sets them in the feeds and scenes, the words of the two scenes, and the assertions on the flags. Leave these.
> - Known flaws of the inline drawing, which the plan's owner is proposing a separate step for: at 390 px a marker or "Newest ↑" covers part of a button or header; at 390 px an address tag breaks in two; the focus is lost after "Start now" or "Drop wait"; the words above the list stay after a draft is sent or dismissed; and `layout.md`, in "Every pending item has one shape", places the two wait buttons only in the header. Do not mend them here, but say in your account if this step makes one worse.
>
> Tests
>
> - `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`: the tests named `Inline_…`, drawn by `DrawInline`, are the pattern to copy. The tests of the lane and of a narrow window go; `DrawAsync` calls `SetSpread`. Before removing one, check whether it also covers something that stays (focus after an answer, order, drafts, what a refusal says), and keep that cover against the one arrangement if no `Inline_…` test has it.
> - `tests/Salon.UI.Tests/DraftItemTests.cs`, about lines 210-260, uses `SetSpread(true)`, `.actions-lane` and `.action-lines`.
> - `tests/Salon.UI.Tests/ChatTests.cs`: strip tests are at about 594-600, 628-682, 715-768 and 855-880, and the older order is asserted at 537-551. What waits on the person is now read from the open cards (`[data-open-action]`): exactly the open items are there, each with its question, and none once nothing is open. `View` in that file draws conversations that are not docked.
> - `tests/Salon.UI.Tests/ProposalViewTests.cs` (385-410), `SkinContractTests.cs` (280-287) and `OneChatTests.cs` (817) also name the strip.
> - `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs` (process tier, needs a browser): `MessagePage` and its test go with `stickMessages`. `LongPage` and `A_long_conversation_shown_after_being_hidden_…` wait for a place that `stickMessages` set. Rewrite them with inline markup, open actions marked `data-open-action`, and a stub view as in `LanePage`, so that the test fails where `SetHidden` is not told the counts within seconds of the panel being shown. `LanePage` and its tests stay, with the inline class in place of `actions-lane`.
> - Tests in `tests/Salon.Host.Tests` that assert the flags are left for `SAL-PL-81j`.
>
> Documents
>
> - `docs/salon/styles/layout.md`, "The command bar": the lines from "In a window under 1100 px" to the one on the focus after an answer become the one arrangement and its order by time. The next line, on scrolling, stays.
> - `docs/salon/manual/page.md`: the item "Every pending item has one shape" describes open items first, the lane, the compact form, the 1100 px width and the strip. The list of scenes further down names the width for `long-conversation`.
> - `docs/salon/concepts/SAL-CN-3-escalation.md`: the sentence "On a wide page it stands beside the Desk's message of the turn that passed it up".
> - `AGENTS.md`, "Looking at the page": the sentence with "at a width of 1100 pixels or more". The rule to look at `long-conversation` as well as `actions` stays.
>
> How to tell it is done
>
> - A search of `src` and `tests` for `SetSpread`, `stickMessages`, `GoToAsync`, `waiting-strip`, `actions-lane` and `message-cell` finds nothing in use, and `ConversationView.razor` names neither `Rowed` nor `Inline` of a conversation.
> - Look at `actions` (paths `/plane?at=demo%2F%40desk` and `/plane?at=demo%2F%40plan%2FDEM-PL-2`) and `long-conversation` (path `/plane?at=demo%2F%40desk`; open the conversation with the "Message" button, as `AGENTS.md` says), each at widths 1400 and 390. Scroll the long one and press a marker. Give in your account the time of each load and step; `look` names a time only over 10 seconds, so where it names none, say that. Mend one over 10 seconds: `long-conversation` has 900 rows.
> - Look also at a task's Step tab at full width with a question open (scene `questions`), and at a link's conversation in the column if a scene shows one. If none does, say so.
>
> The person reads this step's account at gate `SAL-PL-81k`. Say in it what a person sees changed, what was removed, and what you could not see on a page.
>
> The step's line, as the user approved it: **One drawing at every width.** `ConversationView` draws every conversation as `SAL-PL-81c` draws one with `Inline` set, and reads neither `Rowed` nor `Inline`. `ConversationRows.Of` loses the argument `inline` that `SAL-PL-81b` defines, and always groups and orders the rows. Removed are the lane, the older list and its strip, `GoToAsync` and the element references it uses, `SetSpread` and its media query, `stickMessages`, and the rules of `salon.css` for `.actions-lane`, the panel's growth to the right, the message held in view and `.waiting-strip`. Tests of removed behaviour are removed. A test of the strip that also covers what waits on the person (`ChatTests.cs`, `ProposalViewTests.cs`, `SkinContractTests.cs`) keeps that cover against the cards. In `ChatScriptTests.cs` the test of the tall message goes with `stickMessages`, and the test of a long conversation shown after being hidden, which reads the place `stickMessages` set, instead catches markers that do not show their counts within seconds. In `docs/salon/styles/layout.md`, "The command bar", the lines from "In a window under 1100 px" to the line on the focus after an answer are replaced by the one arrangement and its order by time; `docs/salon/manual/page.md`, the place in `docs/salon/concepts/SAL-CN-3-escalation.md` that says an escalation stands beside a message, and what `SAL-PL-77c` wrote in `AGENTS.md` and `page.md` about a width of 1100 pixels and the lane say the same. The author looks at the scenes `actions` and `long-conversation` at widths 1400 and 390, reports the time of each load and step, and mends one that takes more than 10 seconds.
>
> This is step SAL-PL-81g of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-81g` is built and ticked. Every conversation is now drawn one way at every width.  **What a person sees changed** - The command bar at any width, a task's page at full width and a link's conversation all show rows newest first by time. - Each open action is a full card inside its message. Each answered or ended one is a line that opens when pressed. Open actions are no longer moved above later messages. - "N above" and "N below" markers now appear wherever the list scrolls by itself, including narrow windows. - A link's conversation now has no list of what waits on you, only the cards. A task's page still has its buttons above the tabs.  **What was removed** - The side lane, the 1100 px switch and the panel's growth to the right. - The older list, its "Waiting on you" strip and go-to, the message held in view, and their styles and tests. - The documents named in the step now describe the one arrangement.  **Checks** - The selected UI and Host test classes and `ChatScriptTests` (19 tests, needs a browser) passed after their last fixes. I did not run the whole suite; the check step will. - Searches of `src` and `tests` for the six removed names find nothing. `ConversationView.razor` reads neither `Rowed` nor `Inline`.  **Looked at** - `actions` (Desk and `DEM-PL-2`) and `long-conversation` at 1400 and 390. In the long one I scrolled and pressed a marker, and the nearest question came into view with the focus on it. - A task's page at full width in `questions`: cards and lines draw correctly, and no markers appear, as the list does not scroll by itself there. So scrolling that page gives no count of what is off screen. - **Times:** `look` named no single load or step over 10 seconds in the `actions` and `long-conversation` looks. Whole calls took 10.7 to 19.1 seconds, including server start and waits, so there was nothing to mend.  **Not seen on a page** A link's conversation: the `concept` scene has one, but I could not open it with `look`. A component test covers it.  **Left for later steps** - `SAL-PL-81h`: the compact form's code. No conversation uses it now, and it has no component test since the lane's tests went. - `SAL-PL-81j`: the `Rowed` and `Inline` flags and the scene words. The `long-conversation` banner still says to use a width of 1100 pixels or more.  **Known flaws** The inline drawing's flaws now apply to every conversation. At 390 px a marker covers part of a button or card, and at 1400 it slightly overlaps a line of text. I did not mend any of them. | 470667 | ff2dae49 |
| check | 1 | driver | failed: check failed: test: 3 tests failed: `Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer…` and 2 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-81g` is built and ticked. Every conversation is now drawn one way at every width, and all 4037 UI tests pass.  **Why the last check failed** Three tests in `tests/Salon.UI.Tests/ChatStateTests.cs` still expected the removed older list, and I had not run that class. Only test code changed this time: - **Rewritten:** the test of an answered fork now reads salon's words above the list and finds the card as a shut line. - **Removed:** the other two, which other tests of the one arrangement already cover. - **Tightened:** "a done answer with no message shows nothing" now also checks the place above the list.  **What a person sees changed** - The command bar at any width, a task's page at full width and a link's conversation all show rows newest first by time. - Each open action is a full card inside its message. Each answered or ended one is a line that opens when pressed. Open actions are no longer moved above later messages. - "N above" and "N below" markers now appear wherever the list scrolls by itself, including narrow windows. - When salon has something to say about a taken answer, a task's page at full width now shows it as a quiet line above the conversation, not as a red banner on the card. The same goes for a narrow window. - A link's conversation now has no list of what waits on you, only the cards. A task's page still has its buttons above the tabs.  **What was removed** - The side lane, the 1100 px switch and the panel's growth to the right. - The older list, its "Waiting on you" strip and go-to, the message held in view, and their styles and tests. - The documents named in the step now describe the one arrangement.  **Checks** - `ChatScriptTests` (19 tests, needs a browser) passed in the first attempt, and nothing they read has changed since. The check step does not run them. - Searches of `src` and `tests` for the six removed names find nothing. `ConversationView.razor` reads neither `Rowed` nor `Inline`.  **Looked at (in the first attempt; no page code has changed since)** - `actions` (Desk and `DEM-PL-2`) and `long-conversation` at 1400 and 390. In the long one I scrolled and pressed a marker, and the nearest question came into view with the focus on it. - A task's page at full width in `questions`: cards and lines draw correctly. No markers appear, because the list does not scroll by itself there, so scrolling that page gives no count of what is off screen. - **Times:** `look` named no load or step over 10 seconds for `actions` or `long-conversation`. Whole calls took 10.7 to 19.1 seconds, including server start and waits, so there was nothing to mend.  **Not seen on a page** - A link's conversation: the `concept` scene has one, but I could not open it with `look`. A component test covers it. - The line above the list on a long task page. From the code, it could be off screen once focus moves to the next card.  **Left for later steps** - `SAL-PL-81h`: the compact form's code. No conversation uses it now. The step asked me to leave its component tests, but none remain: the tests that drew it went with the lane. - `SAL-PL-81j`: the `Rowed` and `Inline` flags and the scene words. The `long-conversation` banner still says to use a width of 1100 pixels or more.  **Known flaws** The inline drawing's flaws now apply to every conversation. At 390 px a marker covers part of a button or card, and at 1400 it slightly overlaps a line of text. I did not mend any of them. | 94125 | b9300b1d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A link's conversation was not seen on a page   `WorldColumn.razor` line 96 draws a link's conversation with no `Node` and no `Commands`. In the scene `concept`, `look` found no `path.link.talksto` to press with the step `implement` selected, so neither the author nor I have seen it. I read the code path: with no `Node` the head of a row with no message falls back to the widget's `From`, and no drafts or terminal commands are drawn. That reading shows no fault. - follow-up: Words on a taken answer may be off screen on a task's page   `AnswerAsync` in `ConversationView.razor` now always puts what a done answer still has to say in `p.answer-told` above the list. In the bar that place stays in view, because the list scrolls by itself. On a task's page at full width the whole page scrolls, and the focus moves on to the next open card, so the line can be above the window. It was drawn on the card before. The task asked for the `stays` branch to go, and the author names this in the account. I read this from the code and did not see it on a page: the made-up answer I gave there had nothing further to say. It belongs with the plan owner's proposed step for the flaws of the inline drawing. - follow-up: Last answer on a task's page leaves the focus nowhere   `layout.md` and `page.md` now say, for a conversation wherever it stands, that after the last open action the focus goes to the box to write in. On a task's page at full width the conversation is drawn with `Writes="false"` and outside `.bar-panel`, so `focusAction(section, null)` in `chat.js` finds neither `form.say textarea` nor `.bar-input`, and gives the focus to nothing. This is from reading the code. With another action still open the focus does move there: after I answered the choice in the scene `questions`, it was on the next open question. Either the script finds the bar's box from there too, or the two documents say this holds in the bar. - follow-up: Scene banner still asks for 1100 pixels or more   `src/Salon.Mock/Scenes.cs` line 164 still tells the reader to open `long-conversation` at a width of 1100 pixels or more, which no longer matters. The task leaves the words of the scenes to `SAL-PL-81j`; this is the place to change there. | 295776 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 3 tests failed: `Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer…` and 2 more. It was run twice: Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer_that_carries_a_message_shows_it_on_the_page, Salon.UI.Tests.DoneMessageInConversationTests.An_answered_choice_shows_its_fork_in_the_closed_fold_without_opening_it, Salon.UI.Tests.DoneMessageInConversationTests.A_done_answer_that_carries_a_message_still_shows_it_once_the_fork_is_shown_answered alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,426 tests passed

## Tool calls

- implement attempt 1: `read_file` 58, `search_files` 41, `delete` 1, `build` 2, `test` 9, `look` 22, `plan_step` 1, 4 refused
- implement attempt 2: `read_file` 7, `search_files` 12, `test` 2
- review attempt 1: `read_file` 27, `build` 1, `look` 12, `search_files` 12, `test` 2

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 1 h 21 min in all to start or for the machine's resources
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 169243, 166219
- review finding: review attempt 1: passed with findings: "- unverified: A link's conversation was not seen on a page   `WorldColumn.razor` line 96 draws a link's conversation with no `Node` and no `Commands`. In the scene `concept`, `look` found no `path.link.talksto` to press with the step `implement` selected, so neither the author nor I have seen it. I read the code path: with no `Node` the head of a row with no message falls back to the widget's `From`, and no drafts or terminal commands are drawn. That reading shows no fault. - follow-up: Words on a taken answer may be off screen on a task's page   `AnswerAsync` in `ConversationView.razor` now always puts what a done answer still has to say in `p.answer-told` above the list. In the bar that place stays in view, because the list scrolls by itself. On a task's page at full width the whole page scrolls, and the focus moves on to the next open card, so the line can be above the window. It was drawn on the card before. The task asked for the `stays` branch to go, and the author names this in the account. I read this from the code and did not see it on a page: the made-up answer I gave there had nothing further to say. It belongs with the plan owner's proposed step for the flaws of the inline drawing. - follow-up: Last answer on a task's page leaves the focus nowhere   `layout.md` and `page.md` now say, for a conversation wherever it stands, that after the last open action the focus goes to the box to write in. On a task's page at full width the conversation is drawn with `Writes="false"` and outside `.bar-panel`, so `focusAction(section, null)` in `chat.js` finds neither `form.say textarea` nor `.bar-input`, and gives the focus to nothing. This is from reading the code. With another action still open the focus does move there: after I answered the choice in the scene `questions`, it was on the next open question. Either the script finds the bar's box from there too, or the two documents say this holds in the bar. - follow-up: Scene banner still asks for 1100 pixels or more   `src/Salon.Mock/Scenes.cs` line 164 still tells the reader to open `long-conversation` at a width of 1100 pixels or more, which no longer matters. The task leaves the words of the scenes to `SAL-PL-81j`; this is the place to change there."

Said by agents, in their own words:

- implement attempt 1:
  > Test and look calls waited in the machine's queue for 5 to 15 minutes each, needing repeated calls to keep the place. Much of the 30-minute step went on waiting. A longer step limit, or queue time not counted against it, would have spared it.

## Files reported changed

- `AGENTS.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/ConversationRows.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
- `tests/Salon.UI.Tests/DraftItemTests.cs`
- `tests/Salon.UI.Tests/OneChatTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
