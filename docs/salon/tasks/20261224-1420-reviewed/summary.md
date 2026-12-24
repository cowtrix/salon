---
task: 20261224-1420-reviewed
address: SAL-TK-803
workflow: reviewed
stopped: reviewed
started: 2026-12-24T03:20:13Z
ended: 2026-12-24T03:35:04Z
branch: sal/tk-803
base: 263f5bb931cf77544690d401da8e0b6187a00949
tokens: 201743
by-model: claude-opus-5-5=61474, claude-sonnet-5-5=78795
budget: 0
---

# Task 20261224-1420-reviewed

## Task

> Mend the branch of plan SAL-PL-76, sal/pl-76. The person was shown what the plan's branch contains at gate SAL-PL-76f. The person sent the work back with the note below. Your worktree is the plan's branch as the branch stands. Change what the note asks. Change nothing more.
>
> Name a plan's step by its full address, such as `SAL-PL-5f1a`.
>
> The person's note:
>
> The lane, the markers, the compact actions, the focus after an answer and the narrow layout are right: keep them. Mend these, and look at the scene actions at /plane?at=demo%2F%40desk, 1500 pixels wide, with the panel opened by the button named Message.
>
> 1. A message scrolls out of sight while its own actions are still in view. The message Three things wait on you for the export has three actions, and the later ones stand beside an empty space, so the reader loses what prompted them. Keep the message in view beside its actions until the last of them has passed. Tried on the page and seen to work: .message-cell with align-self: start, position: sticky and a small top. A message taller than the list must still be readable to its end. The marker above and the button Newest must not cover it.
>
> 2. Each action in the lane has a line above its card with the name of the agent and the time, and the card names the agent again in its header. Say each once. The message beside it already gives the name and the time, so drop the line above the card; keep it, or what the action belongs to, only for an action with no message.
>
> 3. The buttons of a compact choice stand one a line where they would fit side by side, and Details takes a row the full width of the card. Set short options side by side, wrapping where they do not fit, and make Details a small button beside the others where there is room.
>
> 4. Show that the script tests for messages arriving while the reader is scrolled away fail when keepPlace is taken out of chat.js: take it out, run them, put it back, and say in the last message what was seen.
>
> From the plan's owner:
>
> The person tried the actions lane at gate SAL-PL-76f and sent it back. Keep the lane, the hidden-action markers, the compact actions, the focus after an answer and the narrow layout as they are. Mend the four points below.
>
> Check by `look`ing at the scene `actions` (`salon serve --mock actions`) at `/plane?at=demo%2F%40desk`, 1500 pixels wide, with the bar's panel opened by the button named "Message". Also look at 1000 px, to confirm that the narrow arrangement is unchanged.
>
> 1. **Keep a message in view beside its actions.**
>    - Today the message "Three things wait on you for the export…" scrolls out of sight while its later actions are still in view, so they stand beside an empty space. Keep the message in view beside its actions until the last of them has scrolled past.
>    - The person tried this in the browser and saw it work: `.message-cell` with `align-self: start; position: sticky; top: <small>`, scoped to the rows layout (`.bar-panel:has(.actions-lane) .conversation .row > .message-cell`, or the like) in `src/Salon.UI/wwwroot/salon.css`. The rows rules are about lines 1076–1101: `.conversation .row`, `.message-cell`, `.actions-lane`, `.lane-marker`, `.jump`.
>    - The "N above" marker (`.lane-marker.above`, sticky at `top: 0`) and the "Newest ↑" button (`.jump`, absolute) must not cover the stuck message. Give the message a top offset or padding that clears them, or move them so they do not overlap the message column.
>    - A message taller than the visible list must still be readable to its end. A sticky cell taller than the scroll area would hide its own bottom, so prevent that: for example, only stick a cell no taller than the list, or let a tall cell scroll within a bounded height. Check it with a long message; if the scene has none, add one to `src/Salon.Mock/Scenes.cs` `Actions`, beside a row with two or more actions.
>    - Narrow windows and conversations not drawn as rows must not change.
> 2. **Say the agent and time once.**
>    - In `src/Salon.UI/World/ConversationView.razor`, `WidgetItem(item, widget, mayWrite, compact)` (about line 323) draws `<span class="who">@widget.From</span> <time>` above each card, and the card's `PendingItem` header names the agent again.
>    - For an action in the lane of a row that has a message, drop that line above the card: the message beside it gives the name and the time. Keep any `item.Tag`.
>    - For an action in a row with no message, keep the line, or rely on the row's `Belongs` heading; one of them, not both doubled.
>    - Outside the lane, nothing changes.
> 3. **Set compact buttons side by side.**
>    - In a compact choice (`src/Salon.UI/World/Widgets/ChooseView.razor`, the `<ul class="options compact-options">` in `<Buttons>`, about line 39), the option buttons stand one per line where they would fit side by side.
>    - `.widget .options` (salon.css about line 1135) sets a column; find what wins over `.conversation .actions-lane .compact-options` (about line 1085), for example a rule on `.widget .options li` or on the buttons. Make short options sit side by side, wrapping where they do not fit.
>    - "Details" (`.details-toggle` in `src/Salon.UI/World/Widgets/PendingItem.razor`, about line 25, styled about line 1087) takes a full-width row. Make it a small button that sits beside the answer buttons where there is room. Do the same for the compact buttons of a proposal (`.compact-buttons`, `ProposalView.razor` about line 33).
> 4. **Show that the arrival tests catch a missing `keepPlace`.**
>    - In `src/Salon.UI/wwwroot/chat.js`, `start` pushes `keepPlace(list)` (about line 43; the function is at about line 81). Take that call out, run the arrival tests of `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs` (a message added above while scrolled away leaves the visible row in place; one added at the top leaves it at the top), then put it back exactly and run the whole `ChatScriptTests` class again.
>    - Say in your last message which tests failed without it, with their messages, and that all passed with it back.
>    - Commit nothing of the removal.
>
> Tests (first tier, in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, copying how its tests open `actions` and call `SetSpread(true)`):
> - an action in the lane of a row with a message has no `.who` line above its card;
> - an action of a row with no message keeps its line or its heading;
> - outside the lane, the `.who` line is drawn as before.
>
> Update the rows rule of `docs/salon/styles/layout.md` "The command bar" in a sentence: the message stays in view beside its actions, and each action names its agent once.
>
> Settled: newest first; no change to narrow windows, to unrowed conversations or to "The right-hand column".
>
> Done when `dotnet build`, the first tier and `ChatScriptTests` (process tier; Edge or Chrome is needed) pass, and the last message says what was seen at 1500 and 1000 px and in point 4.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All four mends are in. The full first tier has not run, only `Salon.UI.Tests`, which passed (3,971). `ChatScriptTests` and `ConversationRowsViewTests` passed in a separate run with `everyTier`, and the build passed. I did not run `Salon.Engine.Tests` apart from `ChatScriptTests`.  **1. Message stays in view.** - In `salon.css`, the rows layout now has `.message-cell` with `align-self: start`, `position: sticky` and `top: 2rem`. The 2rem clears the "N above" marker and the Newest button. - The cell has `max-height: calc(100vh - 14rem)` and scrolls within itself, so a tall message can be read to its end. - I added a long message with two actions to the `Actions` scene in `Scenes.cs`. - **1500 px:** "Three things wait on you for the export" stays beside Approve and the other actions until the last one passes. The long message scrolls inside its cell and the markers don't cover it. - **1000 px:** the narrow arrangement looks the same. - **Side effect:** with the wheel over a message taller than that limit, the message scrolls before the list does. I only saw this in headless pictures.  **2. Agent and time once.** Actions in the lane no longer draw the line above the card (`WidgetItem` in `ConversationView.razor`). The tag still shows. A row with no message keeps its `Belongs` heading. Outside the lane the line is drawn as before. I added two tests in `ConversationRowsViewTests.cs`: - Lane actions have no `.who` line, and rows with no message have their heading. - Outside the lane the `.who` line is still there.  **3. Compact buttons.** `PendingItem.razor` now puts the answer buttons and Details in one wrapping `.compact-row`. The option list and the proposal's `.compact-buttons` use `display: contents` inside it. Details is a small button. At 1500 px the choice buttons, the proposal's Approve and Decline, and Details sit side by side. Long option labels wrap within their own button.  **4. `keepPlace` removed.** - I took out `cleanups.push(keepPlace(list))` and ran `ChatScriptTests`: 13 passed, 1 failed. - The one that failed was `A_row_added_above_while_the_list_is_scrolled_away_leaves_the_row_being_read_where_it_was`. Its message was `Expected: "30"`, `Actual: "120"` (`ChatScriptTests.cs:254`). - The test for a row added at the top passed without it, as it would, since nothing needs keeping in place there. - I put the call back exactly, and the whole `ChatScriptTests` class passed (14). Nothing of the removal remains.  I also added one sentence to the rows rule in `layout.md` saying the message stays in view and each action names its agent once. No packages or references were added. | 78795 | 2911bdb4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Details sits between a question's reply box and Reply   In a compact question (for example 'May the batch size be raised to a thousand rows?'), the new `.compact-row` in `PendingItem.razor` puts Details beside the reply textarea, and the Reply button wraps under them. So Details ends up in the middle of the reply form. Choices and proposals look right: their options, Approve/Decline and Details sit side by side. A question might read better with Details after Reply. - follow-up: A capped tall message takes the wheel before the list   `.message-cell` in rows now has `max-height: calc(100vh - 14rem); overflow-y: auto`. That cap follows the window's height, not the list's. With the pointer over a message taller than the cap, the wheel scrolls the message before the list, as the author said. In the scene at a height of 900 the new long message fits, so the inner scroll never showed. It still reads to its end, because the cell scrolls along with its row. - unverified: The keepPlace removal run was not repeated   I did not take keepPlace out of chat.js myself: this step may not change files. I ran `ChatScriptTests` (14) and `ConversationRowsViewTests` (15) with every tier, and all passed. The author says only one test failed without keepPlace: `A_row_added_above_while_the_list_is_scrolled_away_leaves_the_row_being_read_where_it_was` (Expected "30", Actual "120"). The test of a row added at the top passed without it. | 122948 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,262 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 7, `list_files` 1, `build` 1, `look` 7, `test` 3, 3 refused
- review attempt 1: `read_file` 13, `search_files` 2, `build` 1, `look` 10, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 1: `test` refused once: "Give select. A call without names runs the whole suite, which the workflow's check runs after your step. Name the tests you added and those your change may have broken."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-803, so its log is not given."
- review finding: review attempt 1: passed with findings: "- follow-up: Details sits between a question's reply box and Reply   In a compact question (for example 'May the batch size be raised to a thousand rows?'), the new `.compact-row` in `PendingItem.razor` puts Details beside the reply textarea, and the Reply button wraps under them. So Details ends up in the middle of the reply form. Choices and proposals look right: their options, Approve/Decline and Details sit side by side. A question might read better with Details after Reply. - follow-up: A capped tall message takes the wheel before the list   `.message-cell` in rows now has `max-height: calc(100vh - 14rem); overflow-y: auto`. That cap follows the window's height, not the list's. With the pointer over a message taller than the cap, the wheel scrolls the message before the list, as the author said. In the scene at a height of 900 the new long message fits, so the inner scroll never showed. It still reads to its end, because the cell scrolls along with its row. - unverified: The keepPlace removal run was not repeated   I did not take keepPlace out of chat.js myself: this step may not change files. I ran `ChatScriptTests` (14) and `ConversationRowsViewTests` (15) with every tier, and all passed. The author says only one test failed without keepPlace: `A_row_added_above_while_the_list_is_scrolled_away_leaves_the_row_being_read_where_it_was` (Expected "30", Actual "120"). The test of a row added at the top passed without it."

## Files reported changed

- `docs/salon/styles/layout.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
