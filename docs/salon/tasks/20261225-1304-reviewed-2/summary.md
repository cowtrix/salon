---
task: 20261225-1304-reviewed-2
address: SAL-TK-869
workflow: reviewed
steps: SAL-PL-81q
stopped: reviewed
started: 2026-12-25T02:04:59Z
ended: 2026-12-25T02:39:16Z
branch: sal/tk-869
base: c476fbf4fbbe71f264a86121aae24f86d8d40edf
tokens: 505982
by-model: claude-opus-5-6=116223, claude-sonnet-5-6=273536
budget: 0
---

# Task 20261225-1304-reviewed-2

## Task

> Where to start for each fault, by its number in the line. The list is no limit within the step's files.
>
> `ConversationView.razor` below is `src/Salon.UI/World/ConversationView.razor`.
>
> (1) Markers and "Newest ↑"
> - `ConversationView.razor`: `Marker` is drawn first and last inside `div.said-scroll` (lines 53 and 111); the `.jump` button is at 123. In `salon.css`, `.lane-marker` (1112-1117) is sticky with height 0, so its button lies over the rows, and `.jump` (172 and 1118-1119) is placed absolutely.
> - `chat.js`: `start` finds a marker's press by `[data-hidden]` within the section, so a marker outside the list still works. `watchLane` counts again when the list changes size. A marker that takes room when it appears makes the list smaller, which may change the count and make the marker go again: make sure it cannot flicker, for example by room that does not depend on the count. `keepPlace` answers only what changes inside the list.
> - Outside the bar (a task's Step tab, a link's conversation in the column) the list does not scroll by itself, so no marker shows there. Leave no empty band there.
> - `tests/Salon.UI.Tests/ChatStateTests.cs` reads `div.said-scroll > :not(.lane-marker)` and may need a new selector. It is not in the `Files:` item but is in the plan's territory.
>
> (2) Address tags
> - `src/Salon.UI/World/Widgets/ProposalView.razor`, line 32, and `EscalationView.razor`, line 15, draw the address as `span.tag` inside `p.fork`. A rule in `salon.css` is enough. Tags with long text, such as the paths and hosts of a proposal's steps, must still wrap at 390.
>
> (3) and (8) Focus
> - `ConversationView.razor`: `FocusAfter` looks only among open actions, so it gives null for a proposal that waits, and the box where nothing else is open. `focusAction` in `chat.js` finds an item by `data-item`; each answered item's `li` has one, and `tabindex="-1"`.
> - After "Start now" and "Drop wait" the focus goes to that proposal's own line, whether it waited or was held (a held one is open until the press).
> - For (8), "no box to write in" is a conversation with neither its own form (`Writes`) nor the bar's box. In the bar the focus still goes to the box after the last answer.
> - A refused press leaves the focus where it is: the test `A_refused_answer_leaves_the_focus_where_it_was` holds that.
>
> (4) and (7) Words of a taken answer
> - `_answerTold` is set in `AnswerAsync` and drawn as `p.answer-told` above the list. `DraftView.ActAsync` does not go through the conversation, so the conversation must be told when a draft's act is done. A refused act of a draft is not in the line; leave what happens then as it is.
> - (7) is about the task page's Step tab, drawn by `src/Salon.UI/World/TaskSubject.razor`, line 41, with neither `Docked` nor `Writes`. The words must be in view there while the focus moves on as the document says. In the bar their place stays.
>
> (5) `docs/salon/styles/layout.md`: lines 117-119. The words to match are in `docs/salon/manual/page.md`, "A proposal approved to wait". For (8), the sentences on the focus are at `layout.md` 109-110 and `page.md` 558-560. If (1) changes where markers stand, `layout.md` 107 and `page.md` 557 say "over the list".
>
> (6) Only a test, unless it finds a fault. `Line` in `ConversationView.razor` also expands the item, which is what shows the box.
>
> Tests: in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs` the names no longer begin with `Inline_`, whatever the line says. Copy:
> - `After_an_answer_focus_goes_to_the_next_open_card_on_the_page_and_after_the_last_to_the_box` for (3) and (8), and `A_conversation_outside_the_bar_is_drawn_the_same_way_and_draws_no_draft` for a conversation outside the bar;
> - `The_words_of_a_taken_answer_go_once_a_message_is_sent_from_elsewhere_on_the_page`, with its fixture `ToldOfAnAnswerAsync`, for (4);
> - `A_tasks_answered_question_takes_a_follow_up_after_one_press_on_its_line` for (6).
>
> Look at the page as the line says. `AGENTS.md`, "Looking at the page", has the paths and steps. At 390, scroll until a marker and "Newest ↑" both show, and check that neither lies over a button or a header. In the Step tab, answer the last open question and see where the focus and the words are.
>
> `SAL-PL-81m` runs beside this step, in other files. The person reads this step's account at gate `SAL-PL-81k`: go through the eight faults by number, and say which you saw mended on a page and which only in a test.
>
> The step's line, as the user approved it: **Flaws seen at the first gate are mended.** Eight faults of the one arrangement are mended: six found before `SAL-PL-81f` and two, (7) and (8), by the review of `SAL-PL-81g`. (1) The markers ("9 below") and "Newest ↑" no longer cover a button or a header of the conversation, at any width: they stand outside the part that scrolls, and their coming and going does not move the rows being read. (2) At a width of 390 an address tag such as `SAL-PR-3` stays on one line beside its title. (3) After "Start now" or "Drop wait" the focus goes to that proposal's own line, and is not lost. (4) The words of a taken answer above the list (`_answerTold` in `src/Salon.UI/World/ConversationView.razor`) go also once a draft of that conversation is sent, returned or dismissed. (5) `docs/salon/styles/layout.md`, "The command bar", says that "Start now" and "Drop wait" stand beside the line of a proposal drawn as one line, as `docs/salon/manual/page.md` does. (6) An answered choice of a planning task that is opened from its line shows its box for more words, which no test covers today. (7) On a task's page at full width, where the whole page scrolls and not the list, the words of a taken answer are in view once the answer is taken. (8) On that page, which has no box to write in, the focus goes to the line of the item just answered when no other action is open, and is not lost; `layout.md` and `page.md` say so. Tests in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, copying that file's tests named `Inline_`, catch a lost focus after "Start now" and after the last answer on a task's page, an answer's words that stay after a draft is sent, and an opened answered choice without its box. The author looks at the scenes `actions` and `long-conversation` at widths 1400 and 390, scrolled and not, and at a task's Step tab in the scene `questions`.
>
> This is step SAL-PL-81q of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All eight faults are mended, and `SAL-PL-81q` is ticked in the plan.  \| # \| Fault \| What changed \| How it was checked \| \|---\|---\|---\|---\| \| 1 \| Markers and "Newest ↑" covered buttons and headers \| They now stand outside the scrolling list, in room of a fixed height \| **Seen on a page:** `actions` and `long-conversation` at 1400 and 390, scrolled. Nothing was covered. The Step tab shows no marker and no empty band. \| \| 2 \| Address tag broke over two lines at 390 \| The tag no longer wraps \| **Seen on a page:** `SAL-PR-3` stays on one line \| \| 3 \| Focus lost after "Start now" or "Drop wait" \| It goes to that proposal's own line \| **Seen on a page** for "Start now" on a waiting proposal. **Test only** for "Drop wait" and for a held proposal. \| \| 4 \| Words of a taken answer stayed after a draft was acted on \| They go once it is sent, returned or dismissed \| **Test only** (the test sends a draft; return and dismiss use the same code) \| \| 5 \| `layout.md` did not say the buttons stand beside a one-line proposal \| It now does \| Doc change, nothing to look at \| \| 6 \| No test that an opened answered choice shows its box \| Added one; it passes, so there was no fault \| **Test only** \| \| 7 \| Words of a taken answer out of view on a task's page \| They stay at the top of the window \| **Seen on a page**, with the temporary mock change below \| \| 8 \| Focus lost after the last answer on a task's page \| It goes to the line of the item just answered \| **Seen on a page**, with the temporary mock change below \|  **One visible change for the gate:** in the command bar, the room for the markers is kept even when none shows. The list is therefore a little shorter, with an empty strip below it, and also above it where there is no name header.  **Temporary mock change:** the mock refuses answers to a task's questions. For (7) and (8) I changed `MockWorld.cs` to accept them, looked, and put it back.  **Tests:** - The related UI test classes ran. The only failure was one of my new tests, which had set up the task page wrongly; after fixing it, `ConversationRowsViewTests` passed (31 tests). - `ChatScriptTests` and `ChatPageTests` passed (20 tests). - I did not run the whole suite; the check step does.  **Not verified:** nothing was looked at on a real server, where the change to an answered item can arrive after the answer itself. The focus handles that case, and tests cover it.  All changed files are in the step's `Files:` list. | 273536 | cd2f51c0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: (7) and (8) not seen on a page in this review   The mock refuses every answer to a task's question (src/Salon.Mock/MockWorld.cs:509-513), so an answer's words and the focus after the last answer on a task's Step tab could not be looked at here. The author saw them only with a temporary change to the mock, since put back. What I could confirm: the focus is held by After_the_last_answer_on_a_page_with_no_box_focus_goes_to_the_answered_items_line; the words are placed by salon.css:1120 (sticky at the top), and salon.css has no other sticky or fixed bar at the top of a task's page that would cover them. The Step tab at 390, scrolled, shows no marker and no empty band. - follow-up: No script test of focusAction's onlyIfLost   src/Salon.UI/wwwroot/chat.js:58-61 leaves the focus alone where something else has it. ConversationRowsViewTests counts the calls to focusAction but does not read this argument, and ChatScriptTests calls focusAction only without it. If the guard broke, a person who began to type elsewhere before the answered item was redrawn would lose the focus to that item's line, and no test would fail. One test on LanePage in tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs would hold both cases: focus in another box stays, focus on the body moves. - follow-up: ChatStateTests still excludes .lane-marker in the list   tests/Salon.UI.Tests/ChatStateTests.cs:44, 76 and 104 read `div.said-scroll > :not(.lane-marker)`. The markers now stand outside .said-scroll, so the exclusion does nothing and tells a reader they are still inside. `div.said-scroll > *` says what holds. | 232446 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,573 tests passed

## Tool calls

- implement attempt 1: `read_file` 45, `search_files` 28, `build` 5, `look` 20, `test` 5, `report` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 19, `build` 1, `search_files` 9, `look` 8, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 10 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: (7) and (8) not seen on a page in this review   The mock refuses every answer to a task's question (src/Salon.Mock/MockWorld.cs:509-513), so an answer's words and the focus after the last answer on a task's Step tab could not be looked at here. The author saw them only with a temporary change to the mock, since put back. What I could confirm: the focus is held by After_the_last_answer_on_a_page_with_no_box_focus_goes_to_the_answered_items_line; the words are placed by salon.css:1120 (sticky at the top), and salon.css has no other sticky or fixed bar at the top of a task's page that would cover them. The Step tab at 390, scrolled, shows no marker and no empty band. - follow-up: No script test of focusAction's onlyIfLost   src/Salon.UI/wwwroot/chat.js:58-61 leaves the focus alone where something else has it. ConversationRowsViewTests counts the calls to focusAction but does not read this argument, and ChatScriptTests calls focusAction only without it. If the guard broke, a person who began to type elsewhere before the answered item was redrawn would lose the focus to that item's line, and no test would fail. One test on LanePage in tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs would hold both cases: focus in another box stays, focus on the body moves. - follow-up: ChatStateTests still excludes .lane-marker in the list   tests/Salon.UI.Tests/ChatStateTests.cs:44, 76 and 104 read `div.said-scroll > :not(.lane-marker)`. The markers now stand outside .said-scroll, so the exclusion does nothing and tells a reader they are still inside. `div.said-scroll > *` says what holds."

Said by agents, in their own words:

- implement attempt 1:
  > The mock refuses every answer on a task node, so the step's look at a task's Step tab after an answer needed a temporary edit of MockWorld.cs, a build and a revert. A mock that records task answers would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/DraftView.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
