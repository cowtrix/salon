---
task: 20261216-1309-assembled
address: SAL-TK-470
workflow: assembled
stopped: gate
started: 2026-12-16T02:10:00Z
ended: 2026-12-16T02:28:56Z
branch: sal/tk-470
base: 1d263268e6f3550dc2d88788819f3115a1dfcb12
tokens: 132999
by-model: claude-opus-5-5=30806, claude-sonnet-5-5=71387
budget: 0
---

# Task 20261216-1309-assembled

## Task

> Bug reported by the user from live use: in the command bar's chat, a pending item (for example a Desk's proposed task) is drawn at the very bottom of the conversation, where it is easily missed. It should be at the top, prominently visible.
>
> Cause: `src/Salon.UI/World/ConversationView.razor` lists `(said ?? []).Reverse().OrderBy(i => i.Widget is { Open: true })`, so the list is newest first and open items are sorted to the END. The list is drawn top to bottom (`.conversation .said` in `salon.css` is `flex-direction: column`), the message box is at the top of the bar's panel, and `chat.js` treats scroll position zero as the newest. The comment there ("comes last, nearest the bar") and SAL-PL-37h's line "the bar reads bottom-up" assumed the box was at the bottom. It is not.
>
> Wanted: open items come first, above all messages, newest first among themselves; the other items follow, newest first. An item that is answered or ended goes back to its place in time order. The unlisted message just sent by the user stays visible and sensibly placed. This applies wherever `ConversationView` is used. Correct the comment.
>
> Tests: `tests/Salon.UI.Tests/ChatTests.cs` has `Items_are_in_the_reverse_order_of_the_feed_with_the_newest_first_and_open_items_last`, which asserts the wrong order. Change it and its name so that it asserts that an open item older than later messages is listed first.
>
> Documents: `docs/salon/manual/page.md` says "Open items are last, below the messages." (near line 155); say they are first. In `docs/salon/design.md`, the section "a conversation holds widgets as well as messages, and reads bottom-up" (near lines 607 to 624) says "The newest is at the bottom with the box fixed beneath". Correct it to what the page does: the box is at the top of the bar's panel, open items are first, then the rest newest first. Keep it as a dated change, as design.md records changes; do not rewrite the quoted words of the person. Correct any other line in these two files that says open or newest items are at the bottom.
>
> Done when an open item is drawn first in the chat (check with `look`, with the bar's panel open on a scene that has a pending item and later messages), the tests and checks pass, and the two documents agree with the page.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| fix | 1 | claude-sonnet-5-5 | passed: Open items are now listed first in the chat, above all messages, newest first; everything else follows, newest first. An item that is answered or ended goes back to its place in time order.  **Changes** - `ConversationView.razor`: new ordering and corrected comment. The message you have just sent sits below the open items and above all other messages. The change applies wherever the view is used. - `chat.js`: its comment about what is at scroll position zero is updated. - `ChatTests.cs`:   - The ordering test is renamed to `Open_items_are_listed_first_above_later_messages_and_each_group_is_newest_first`. It now adds a message later than every open item and checks the open items are above it.   - A second test expected the old order, so I updated it and renamed it to `…move_them_back_to_their_place_in_time`. - `page.md`: now says open items are first. - `design.md`: added a change dated 2026-12-16 and removed "reads bottom-up" from the section's bold title. Your quoted words are unchanged.  **Checks** - The build passes. - The selected first-tier tests pass, including all of `ChatTests`. I did not run the whole suite, which the check step does, or the process tier. - With `look` on the `escalation-chat` scene, both pending items were drawn at the top, and stayed there after I sent a message and got a reply.  **Worth knowing** - With several or tall open items, or a short window, a new message and its reply can fall below the visible area. That follows from the order you asked for. - The "Waiting on you" strip under the list now repeats what is already at the top. It still helps once you have scrolled, so I left it; you could drop or move it in a later task. | 71387 | cc721c11 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Open items drawn first in the bar's chat, checked with look   I built the worktree and used look on escalation-chat at /plane?at=demo%2F%40desk, with the bar's panel opened by Message. Both open escalations were drawn above the Desk's older message. After I sent "Hello there", the reply came first among the messages, then my message, then the older message. The open items stayed at the top. - note: Ordering in ConversationView.razor is right   `shown` lists the open items newest first, then the unlisted sent message, then everything else newest first. An answered item has Open false, so it drops back into time order. The second ChatTests case (w2 still open stays first, answered w4 goes back between w2 and w3) shows this with literal expected orders. The wrong comment is gone and the new one is accurate. - note: Ordering test still partly restates the code   In `Open_items_are_listed_first_above_later_messages_and_each_group_is_newest_first`, `Expected()` recomputes the order with Reverse().OrderByDescending(Open), which repeats the code. That pattern was there before this change. The new assertions do carry the requirement: the open widgets fill the first slots, and a message later than every question comes right after them. The test fails under the old order. - note: design.md: the original bold title was edited   The 2026-11-26 entry's title lost "and reads bottom-up". A dated line was added saying the conversation "no longer reads bottom-up", which now points at words the title no longer holds. The person's quoted words are unchanged. This is acceptable, but keeping the old title and relying on the dated change alone would have preserved the record better. | 61612 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,808 tests passed

## Tool calls

- fix attempt 1: `build` 1, `test` 2, `look` 3
- review attempt 1: `build` 1, `look` 2

## Friction

- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Open items drawn first in the bar's chat, checked with look   I built the worktree and used look on escalation-chat at /plane?at=demo%2F%40desk, with the bar's panel opened by Message. Both open escalations were drawn above the Desk's older message. After I sent "Hello there", the reply came first among the messages, then my message, then the older message. The open items stayed at the top. - note: Ordering in ConversationView.razor is right   `shown` lists the open items newest first, then the unlisted sent message, then everything else newest first. An answered item has Open false, so it drops back into time order. The second ChatTests case (w2 still open stays first, answered w4 goes back between w2 and w3) shows this with literal expected orders. The wrong comment is gone and the new one is accurate. - note: Ordering test still partly restates the code   In `Open_items_are_listed_first_above_later_messages_and_each_group_is_newest_first`, `Expected()` recomputes the order with Reverse().OrderByDescending(Open), which repeats the code. That pattern was there before this change. The new assertions do carry the requirement: the open widgets fill the first slots, and a message later than every question comes right after them. The test fails under the old order. - note: design.md: the original bold title was edited   The 2026-11-26 entry's title lost "and reads bottom-up". A dated line was added saying the conversation "no longer reads bottom-up", which now points at words the title no longer holds. The person's quoted words are unchanged. This is acceptable, but keeping the old title and relying on the dated change alone would have preserved the record better."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `tests/Salon.UI.Tests/ChatTests.cs`
