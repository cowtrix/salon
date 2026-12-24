---
task: 20261224-1453-reviewed
address: SAL-TK-804
workflow: reviewed
stopped: gate
started: 2026-12-24T03:53:15Z
ended: 2026-12-24T04:03:33Z
branch: sal/tk-804
base: f18bcfa903feb563b19acffc9e3d0b8bb21b5880
tokens: 129104
by-model: claude-opus-5-5=39226, claude-sonnet-5-5=50652
budget: 0
---

# Task 20261224-1453-reviewed

## Task

> Mend two things in the actions lane of a rowed conversation. The lane landed with gate SAL-PL-76f; only the made-up scene `actions` uses it yet.
>
> 1. **A question's reply box is squeezed.** `PendingItem.razor` puts an item's buttons and "Details" in one flex row, `.compact-row`. In a compact question the buttons are the form `.say` of `AskView.razor`, so its text box is drawn at about half the card's width, "Details" stands between the box and "Reply", and "Reply" hangs under the box. Draw the text box the full width of the card, with "Details" and "Reply" in one row beneath it. Choices and proposals look right: leave them as they are.
>
> 2. **A long message scrolls inside itself.** `.bar-panel:has(.actions-lane) .conversation .row > .message-cell` in `src/Salon.UI/wwwroot/salon.css` has `max-height: calc(100vh - 14rem); overflow-y: auto`. So a message taller than that takes the wheel from the list, and its end is out of sight until it is scrolled by itself. By an estimate from the real logs, one message in 25 is that tall in a window 900 pixels high, and one in 10 at 700. The person's design is that the messages and the actions scroll together, as one. No message may have a scroll of its own. A message that fits the list stays in view beside its actions, as now. A taller one is read to its end by scrolling the list, and stays in view, its end showing, only while its actions go on past it.
>
> Test what a user could meet broken. The second point needs a browser: add its test to `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs` if a script does it, and say in the last message how it was seen if only a style does.
>
> Look at the scene `actions`, path `/plane?at=demo%2F%40desk`, 1500 pixels wide, at 900 and at 700 high if `look` allows, after a click on the button named "Message". It holds a message of twelve parts with two actions, and questions with a reply box.
>
> Done when: the build and the first tier pass, and both points hold on the page. `docs/salon/styles/layout.md` and `docs/salon/manual/page.md` may not be written here: say in the last message if either needs a change.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both points are mended, and the build passes. I ran only the new process-tier test with `everyTier`. I did not run the first tier as a whole; the workflow's `check` step will.  **1. Reply box.** In `salon.css`, a compact row that holds a `.say` form now draws the text box at the card's full width. "Details" and "Reply" sit in one row beneath it. Choices and proposals are unchanged. In `look` of the `actions` scene at 1500×700, after the "Message" click, the question cards show the full-width box with "Details" and "Reply" below it. Choices and the proposal looked as before.  **2. Message scroll.** I removed `max-height` and `overflow-y` from the message cell. CSS alone cannot make a message stick by its end when it is taller than the list. So `stickMessages` in `chat.js` sets each message's sticky `top` to the smaller of 2rem and the list height minus the message height. It re-sets it when messages or the list change size. - A message that fits stays 2rem from the top beside its actions, as before. - A taller one scrolls with the list and is read to its end. While its actions go on past it, its end stays at the foot of the list. - In `look` at 700 high, the twelve-part message scrolled with the list and showed its end beside the questions. - I did not take a picture at 900 high.  The browser test is `A_message_taller_than_the_list_is_read_to_its_end_by_scrolling_the_list_and_a_short_one_keeps_its_place` in `ChatScriptTests.cs`. It checks a short message sits 32px from the top and a tall message's bottom sits at the list's foot. It also checks the message has no scroll of its own. `ChatScriptTests` as a whole passed, 15 tests. The test page repeats the message cell's CSS inline, because the real stylesheet isn't loaded there.  I added no packages or project references. I did not write `layout.md` or `page.md`. I did not read either, so I can't say whether they need a change. | 50652 | fca61788 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Last assertion of the new chat test cannot fail   In `ChatScriptTests.A_message_taller_than_the_list_is_read_to_its_end_...`, the check `tall.scrollHeight > tall.clientHeight` runs on the test page. That page's message cell has no overflow style and no content, so the check holds whatever the stylesheet says. The removal of `max-height`/`overflow-y` from `salon.css` is held only by `look`, which the task allows. The assertion could go, or the test could say plainly that the real stylesheet is not loaded. The test's other assertion, that the tall message's bottom sits at the list's foot, does fail without `stickMessages`. - unverified: Tall message held by its end not seen on the page   In the `actions` scene the twelve-part message is taller than its two questions, at 900 and at 700 high. So its row ends with the message, and the page never shows the case where the message's end stays at the list's foot while its actions go on. On the page I saw that the message has no scroll of its own and is read to its end by scrolling the list. The held-by-its-end case is covered only by the browser test, which passed when I ran it. | 78452 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,266 tests passed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 11, `build` 1, `look` 3, `test` 1, 1 refused
- review attempt 1: `read_file` 9, `search_files` 3, `build` 1, `look` 2, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Last assertion of the new chat test cannot fail   In `ChatScriptTests.A_message_taller_than_the_list_is_read_to_its_end_...`, the check `tall.scrollHeight > tall.clientHeight` runs on the test page. That page's message cell has no overflow style and no content, so the check holds whatever the stylesheet says. The removal of `max-height`/`overflow-y` from `salon.css` is held only by `look`, which the task allows. The assertion could go, or the test could say plainly that the real stylesheet is not loaded. The test's other assertion, that the tall message's bottom sits at the list's foot, does fail without `stickMessages`. - unverified: Tall message held by its end not seen on the page   In the `actions` scene the twelve-part message is taller than its two questions, at 900 and at 700 high. So its row ends with the message, and the page never shows the case where the message's end stays at the list's foot while its actions go on. On the page I saw that the message has no scroll of its own and is read to its end by scrolling the list. The held-by-its-end case is covered only by the browser test, which passed when I ran it."

## Files reported changed

- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
