---
task: 20261225-0342-reviewed
address: SAL-TK-840
workflow: reviewed
steps: SAL-PL-81c
stopped: reviewed
started: 2026-12-24T16:42:14Z
ended: 2026-12-24T17:07:58Z
branch: sal/tk-840
base: 031ddf18aa75bfdf7c25cbdf3da12e383e3301f8
tokens: 533773
by-model: claude-opus-5-6=156431, claude-sonnet-5-6=220911
budget: 0
---

# Task 20261225-0342-reviewed

## Task

> Draw a conversation's open actions inside their messages, in one column, behind a new flag `Conversation.Inline` that only the made-up scene `actions` sets. Real conversations, and every other scene, are drawn exactly as today.
>
> Read first, in `docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md`: "The author's choices" (with its two sketches) and the lines of steps c, d and g. Then `docs/salon/styles/layout.md`, "The command bar"; `docs/salon/styles/visual.md`, the numbered rules at the top; `AGENTS.md`, "Looking at the page". The files below are a start, not a limit.
>
> WHERE TO START
> - `src/Salon.UI/IWorldFeed.cs`, record `Conversation`: `Inline` goes beside `Rowed`.
> - `src/Salon.UI/World/ConversationView.razor`: the opening block (`rowed`, `rows`, `loose`, `body`, `shownDrafts`), the `div.rows` markup, `MessageItem`, `WidgetItem` (its last argument means compact and also leaves out the agent's name above the card), `ActionLine`, `RowKey`, `FocusAfter`.
> - `src/Salon.UI/ConversationRows.cs`: already merged. `Of(items, drafts, inline)` groups and orders; `ConversationRow.At` is the row's time, null where not known. It needs no change.
> - `src/Salon.UI/World/Widgets/PendingItem.razor`: the header with `From`. All widget views and `DraftView` draw through it.
> - `src/Salon.UI/wwwroot/salon.css`: the rules from `.conversation .rows` to `.conversation .action-lines`, and `.widget.pending[data-pending="open"]`.
> - `src/Salon.Mock/MockWorld.cs`: `Conversation(id)`, `Rowed(string)`, `AddPlan`, `AskingAtGate`, `ShownAs`.
> - `src/Salon.Mock/Scenes.cs`: `Actions`, and `GateAsks` as the model for three choices, one of ticks.
> - `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`: its first test is the one to copy.
>
> SETTLED
> - Inline applies in the command bar's panel (`Docked`), at every width: it does not depend on `_spread`, and it wins where `_spread` is true and `Rowed` is set too.
> - Every row is drawn as a message, including a row with neither message nor `Belongs`: with Inline set nothing stands loose above the rows, drafts included. The just-sent message (`unlisted`) still shows at the top.
> - Header of a row with no message: the conversation's agent (`WorldSession.SpeakerName`, already in `name`) for a Desk, a plan's owner or a Specialist, else the widget's `From`; then `ConversationRow.At` where known, and no `time` element where it is null; then the `Belongs` words where there are any.
> - Below the text: open actions as full cards, not compact, then the answered and ended lines as `ActionLine` words them today.
> - Do not use the class `actions-lane` for inline actions: `salon.css` grows the panel through `.bar-panel:has(.actions-lane)`, and `chat.js` reads that class.
> - The edge of an open inline card has the colour of the state that waits on the person, `--awaiting`. Today's rule for open cards uses `--accent`; keep that for cards drawn the old way.
> - `PendingItem` leaves out `From` only where the name in the message's header is the same words. A plan's choice has its own address as `From` (`DEM-PL-2c`), a draft has its target, and in the Desk's conversation of this scene one choice is from `DEM-PL-2`: those stay. The name is not repeated above the card either.
> - One attribute, chosen by you, marks every open action a row draws, widget or draft, in the lane and inline. Say its name in your account: `SAL-PL-81d` counts by it.
> - Pass `inline` to `ConversationRows.Of` at both calls. `FocusAfter` returns null without `_spread` and drops rows with neither message nor `Belongs`; neither may hold for an Inline conversation.
> - The strip "Waiting on you" is not drawn with Inline set.
>
> THE SCENE
> - The new `MockWorld` method sets or unsets Inline for a conversation. The scene sets it for all three of its conversations and keeps `Rowed`, which the lane's tests need.
> - DEM-PL-2 needs a step `AtGate`, so that `AddPlan` makes a landing. Both plans of the scene share one `steps` array today; DEM-PL-1 stays as it is. `AskingAtGate` and `ShownAs` act on the last plan added, which is DEM-PL-2.
> - `AddPlan` sets the landing's `QuotedAt` to `MockWorld.Start`, and everything said while a scene is built has that same time. So set `QuotedAt` earlier, through `ShownAs`: the gate's message then stands below the newer ones.
> - In `docs/salon/manual/page.md` change only the words about `actions` in the list of scenes, and the scene's own description in `Scenes.cs` where it no longer fits.
>
> NOT IN THIS STEP
> - `SAL-PL-81d`: the markers "N above" and "N below" with Inline set, `chat.js`, and answered lines that say the answer or open.
> - `SAL-PL-81e`: what a question's or a proposal's card shows when open.
> - `SAL-PL-81g`: the row and lane lines of `layout.md`, and taking anything out.
>
> TESTS
> - A new test, copied from the first one without `SetSpread`, fails where an open action is missing or outside its message, where the three choices of DEM-PL-2's gate are not in one message, and where a header shows a time that is not known. For the last, `World.Asking(...)` gives the plan an open choice away from its gate, which has no time.
> - It also asserts the gate message's words, "Gate b of DEM-PL-2", as drawn. The review of `SAL-PL-81a` noted that nobody had seen the made-up world's `Belongs` words on the page and no test holds them.
> - The existing tests of the lane, the compact form and the strip stay, with Inline unset for the conversation they draw.
>
> DONE WHEN
> - The tests of `tests/Salon.UI.Tests` pass, the new one among them.
> - You have looked at `actions` at widths 1400 and 390, on `/plane?at=demo%2F%40desk` and `/plane?at=demo%2F%40plan%2FDEM-PL-2`, with the panel open. Check that there is one column, that the panel does not grow to the right, that cards in one message are told apart, that nothing is cut off at 390, and that the gate's three choices stand in one message under its words and time.
> - You have looked at `long-conversation` as `AGENTS.md` asks, and it is drawn as before.
> - Your account says what you saw in each look, since the person reads it at the gate `SAL-PL-81f`.
>
> The step's line, as the user approved it: **Actions drawn inside their message.** `src/Salon.UI/IWorldFeed.cs` defines `Conversation.Inline`, false by default, and `MockWorld` defines a method that sets or unsets it for a conversation, beside its `Rowed` method. Where `Inline` is set, `ConversationView` draws the rows at every width in one column, in the command bar's panel: the message's text, then its open actions as full cards (not compact), each with the edge that "The author's choices" give an open one, then the answered and ended lines. A row with no message is drawn as a message of the conversation's agent, headed by the agent's name for a Desk, a plan's owner or a Specialist (else the widget's `From`), by the row's time that `SAL-PL-81b` defines, where one is known, and by the `Belongs` words where there are any. The view passes `inline`, which `SAL-PL-81b` defines, to `ConversationRows.Of` wherever it calls `Of` for a conversation with `Inline` set, `FocusAfter` included, and to no other. Where `Inline` is set, `PendingItem` leaves out its `From` where the message around the card shows the same name. Every open action that a row draws, in the lane or inside a message, is marked by an attribute that the view defines and that `SAL-PL-81d` uses. The scene `actions` of `src/Salon.Mock/Scenes.cs` sets `Inline` on its conversations and gives the owner of DEM-PL-2 a plan waiting at a gate that asks three choices, one of them of ticks, built as the scene `gate-asks` (`GateAsks`) builds them, with the time `SAL-PL-81a` defines set earlier than the owner's newest message. The rule "Every pending item has one shape" of `docs/salon/styles/layout.md` is kept. The lines of `layout.md` about rows and the lane still describe every real conversation, and `SAL-PL-81g` rewrites them. `docs/salon/manual/page.md` is updated where its list of scenes describes `actions`: the actions stand inside their messages, and a plan's owner has a gate that asks three choices. A test in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, copying its first test of the scene `actions` without `SetSpread`, catches an open action left out or drawn outside its message, a gate's choices not in one message, and a header that shows a time where none is known. The tests of that file that look for the lane, the compact form or the strip in the scene `actions` are not removed: until `SAL-PL-81g` they run with `Inline` unset, since real conversations still draw what those tests cover. The author looks at the scene at widths 1400 and 390.
>
> This is step SAL-PL-81c of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-81c` is built and ticked. In the made-up scene `actions`, the command bar's panel now draws each conversation in one column, with open actions as full cards inside their messages. Only that scene sets `Conversation.Inline`; real conversations and other scenes are drawn as before.  **Checks:** the build passes and `Salon.UI.Tests` passes (4010 tests, 0 failed), including the new inline tests. The project's test filter leaves out the process, slow, live and flaky tests.  **For `SAL-PL-81d`:** every open action a row draws, widget or draft, carries `data-open-action`. No test checks it yet, because nothing reads it.  **What I saw in the looks** - **Desk at 1400:**   - There is one column, and the panel does not grow to the right.   - Cards sit inside their message and are told apart by their borders, gaps and headers. Their left edge is in the awaiting colour.   - The draft is inside its message, and answered or ended actions are single lines below.   - "Desk" is not repeated on the cards. The gate choice that came from `DEM-PL-2` still names its source. - **`DEM-PL-2` owner at 1400:**   - There is one column.   - All three gate choices, including the one with ticks, are in one message under "Gate b of DEM-PL-2" and its time.   - That message sits below the newer ones. - **Desk and owner at 390:** nothing is cut off, and the gate's three choices stay in one message. - **`long-conversation` at 1280:** drawn as before, with the actions lane, the widened panel and the "9 below" marker.  **Choices I made** - A header with no message shows the agent's name, then the time if known, then the gate words. - A card leaves out its sender only when the header above already says the same words. - After an answer, focus moves to the next open action, which can be a draft.  **Not verified** - I did not try focus or the keyboard in a real browser; tests cover where focus is sent. - I did not look at dark mode or the Specialist's conversation. - The 1400 looks came before I added a missing space between the name and time in the header with no message. I checked that fix at 390.  **Left for later steps** - `SAL-PL-81d`: the markers in the inline view, `chat.js`, and answered lines that open to their card. - `SAL-PL-81e`: how open questions and proposals are drawn. - `SAL-PL-81g`: the layout style lines and any removal.  **One thing seen but not changed:** when a conversation is scrolled, the "Newest ↑" button covers the end of a speaker's name, most visibly at 390. I recorded it as a follow-up in the report. | 220911 | 27d43a32 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Focus is lost after a gate's choice is answered   For SAL-PL-81d, which owns the focus after an answer. In the scene `actions`, `/plane?at=demo%2F%40plan%2FDEM-PL-2`, pressing "Choose" on DEM-PL-2c leaves the focus on the page's body, not on DEM-PL-2d. `ConversationView.AnswerAsync` returns as soon as the outcome has a message, before it uses what `FocusAfter` gave. `MockWorld.AnswerChoiceAsync` always answers with a message ("DEM-PL-2c is answered: …"), even when the answer is taken. This code is older than this change and the lane has it too. The Desk's own actions answer with no message, and there the focus moves correctly: I saw it go to the next card of the same message, and from the gate's message to the next message. I did not check whether the real server's answer to a plan's choice carries a message as well. - follow-up: A loose question drawn outside a message passes the test   For SAL-PL-81d, which changes the same test file. In `Inline_every_open_action_stands_inside_a_message_in_one_column_at_every_width`, `MessageOf` is `Li(cut, item).Closest(".said > li")`. `Closest` starts at the element itself, and an action drawn loose is itself an `li.holds-widget` directly under `ol.said`, so `Assert.NotNull` holds for it. The added question "Is this one drawn too?", which has neither message nor `Belongs`, would therefore pass if it were drawn loose above the rows. The other cases are held: actions with a `Row` by the message's text, the loose draft because it would have no `li[data-item]`, and the gate's choices by `Assert.Same`. Starting from the parent element (`Li(cut, item).ParentElement!.Closest(".said > li")`) closes the gap. The page itself draws every row as a message. - follow-up: "Newest" covers the owner's name at 390   At width 390 on `/plane?at=demo%2F%40plan%2FDEM-PL-2`, once the list is scrolled, the "Newest ↑" button lies over the end of "Owner of DEM-PL-2" in the conversation's heading. The rule `.conversation .jump` is older than this change. The person will meet it when trying the narrow window at SAL-PL-81f. - unverified: The Specialist's inline conversation was not looked at   Neither the author nor I opened the Specialist's conversation of the scene `actions`, and no new test draws it. It goes through the same branch of `ConversationView` as the Desk's and the owner's. | 312862 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,395 tests passed

## Tool calls

- implement attempt 1: `search_files` 17, `read_file` 28, `build` 4, `test` 3, `look` 6, `plan_step` 1
- review attempt 1: `read_file` 22, `build` 1, `search_files` 12, `look` 13, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Focus is lost after a gate's choice is answered   For SAL-PL-81d, which owns the focus after an answer. In the scene `actions`, `/plane?at=demo%2F%40plan%2FDEM-PL-2`, pressing "Choose" on DEM-PL-2c leaves the focus on the page's body, not on DEM-PL-2d. `ConversationView.AnswerAsync` returns as soon as the outcome has a message, before it uses what `FocusAfter` gave. `MockWorld.AnswerChoiceAsync` always answers with a message ("DEM-PL-2c is answered: …"), even when the answer is taken. This code is older than this change and the lane has it too. The Desk's own actions answer with no message, and there the focus moves correctly: I saw it go to the next card of the same message, and from the gate's message to the next message. I did not check whether the real server's answer to a plan's choice carries a message as well. - follow-up: A loose question drawn outside a message passes the test   For SAL-PL-81d, which changes the same test file. In `Inline_every_open_action_stands_inside_a_message_in_one_column_at_every_width`, `MessageOf` is `Li(cut, item).Closest(".said > li")`. `Closest` starts at the element itself, and an action drawn loose is itself an `li.holds-widget` directly under `ol.said`, so `Assert.NotNull` holds for it. The added question "Is this one drawn too?", which has neither message nor `Belongs`, would therefore pass if it were drawn loose above the rows. The other cases are held: actions with a `Row` by the message's text, the loose draft because it would have no `li[data-item]`, and the gate's choices by `Assert.Same`. Starting from the parent element (`Li(cut, item).ParentElement!.Closest(".said > li")`) closes the gap. The page itself draws every row as a message. - follow-up: "Newest" covers the owner's name at 390   At width 390 on `/plane?at=demo%2F%40plan%2FDEM-PL-2`, once the list is scrolled, the "Newest ↑" button lies over the end of "Owner of DEM-PL-2" in the conversation's heading. The rule `.conversation .jump` is older than this change. The person will meet it when trying the narrow window at SAL-PL-81f. - unverified: The Specialist's inline conversation was not looked at   Neither the author nor I opened the Specialist's conversation of the scene `actions`, and no new test draws it. It goes through the same branch of `ConversationView` as the Desk's and the owner's."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
