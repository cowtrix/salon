---
task: 20270101-1425-assembled
address: SAL-TK-1267
workflow: assembled
stopped: gate
started: 2027-01-01T03:25:23Z
ended: 2027-01-01T03:45:32Z
branch: sal/tk-1267
base: 06b82292912a96591a2854bea2106c49ae5610e8
tokens: 354906
by-model: claude-opus-5-6=91175, claude-sonnet-5-6=172556
budget: 0
---

# Task 20270101-1425-assembled

## Task

> On a phone, give the closed command bar in the header a small button at its far right that opens the details of the agent the bar is pointed at, and not the chat.
>
> It was asked for from the page as feedback 33, in the person's words: "In mobile view, opening the chat of an agent does not focus that agent (intentional). However, this makes it tricky when you do just want to select an agent. Consider, in mobile, the chat message popup having a small button on the far right that does not bring up the chat but rather the details of the agent". They were on the plane at 414 by 785 pixels, with the focus on the closed bar. Today the only way is to open the chat and press "Details" in its panel.
>
> ## Wanted
>
> - In a narrow window (640 pixels and below), the closed bar has an icon button at its far right, after "+N" and "Question" where those are shown. One press opens the column of the bar's listener, exactly as the panel's "Details" does, and the chat's panel never opens, not even for a moment.
> - It is there on the terms of the panel's "Details": the window is narrow, there is a listener, and no command is being typed. Above 640 pixels it is not drawn.
> - The panel's "Details" stays as it is.
> - The button has a hint and a spoken name that names the agent, such as "Details of Desk". `docs/salon/styles/visual.md`, "Icons", has the rule. The sprite holds `panel-right-open`, `panel-right` and `info`; `info` is already used for short "About" and "Why" hints, so one of the other two is likely clearer.
> - It is easy to press with a thumb (the header's Menu button is 2.5rem square at this width), and the bar does not grow taller for it where its text leaves room.
> - Nothing in the closed bar lies under it: not the recipient's name, the count, "Answering" or the prompt. It does not overlap "+N" or "Question" either.
>
> ## Where to start
>
> - `src/Salon.UI/Layout/CommandBar.razor`: `<div class="bar-side">` holds the buttons that lie on the stand-in `.bar-fake`, and is where the button goes, last. The panel's button is `.bar-details`, and both should call the same `Details(WorldNode listener)`, which unpins the panel and calls `InColumn`.
> - `src/Salon.UI/wwwroot/bar.js`: `aside` lists the classes of the buttons on the stand-in whose press must not open the panel (`.bar-others, .bar-question`). Without the new button there, the press opens the panel, which covers the button before the click. The click handler calls `dismiss()` for `[data-bar-details]`, which keeps the panel shut as the focus moves; decide whether the new button carries that attribute, and see that the focus ends in the column and not in the chat's box.
> - `src/Salon.UI/wwwroot/salon.css`: `.bar-side` and the `padding-right` rules of `.bar-fake` just below it, with the `@media (max-width: 640px)` line that gives them for "+N", for "Question" and for both. Each of those needs room for the new button, and so does the bar with neither. In the later 640-pixel block, `.bar-fake` wraps and `.bar-to` takes a line of its own, so the name needs the room as well. The rule for `.bar-others` in that block sets `bottom`, `top` and `transform` on an element that is no longer positioned itself, so it seems to do nothing; check, and remove it if so.
>
> ## Tests
>
> - `tests/Salon.UI.Tests/PlanOwnerTests.cs`: copy `Details_in_a_phones_chat_opens_the_listeners_column` for the new button, with its pages that have a column and those that have none. It finds the panel's button by `.bar-details`, so give the new one a class of its own.
> - Test that the button is not drawn above 640 pixels, nor while a command is typed, nor with no one to talk to.
> - Test that it opens the listener's column when the bar is pointed at an agent other than the selection. `On_a_phone_the_button_for_the_others_points_the_bar_and_leaves_the_selection_and_the_column` in `tests/Salon.UI.Tests/OneChatTests.cs` shows how to point it.
> - `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`: add the new class to `A_button_that_lies_on_the_stand_in_takes_its_own_press`. These tests are of the tier `process`, which the ordinary check leaves out, so run this class yourself and say in your account what it reported.
>
> Look at the closed bar at 390 and 414 pixels, in light and dark: alone, with "+N", with "Question", with both, while an agent is answering, and with a long recipient's name. Say in your account which of these you looked at and which you could not arrange.
>
> ## Texts
>
> - `docs/salon/styles/layout.md`, in the section on the bar: the line "At 640 pixels and below the panel has "Details" for the listener." Say there that the closed bar has the button too.
> - `docs/salon/manual/page.md`, the item "**The bar**": "The panel there has "Details", which closes it and opens the listener's column". Say the same.
>
> Other tasks are changing other passages of these two documents and other rules of `salon.css`, so change only what this needs.
>
> It is done when one press on the button opens the agent's column on a phone without the chat showing, the tests above pass, and both documents say so.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: On a phone, the closed command bar now has an icon button at its far right that opens the details of the agent the bar is pointed at. One press opens the column, and the chat's panel stays shut.  **What changed** - `CommandBar.razor`: the button is last in `.bar-side`, named and hinted "Details of <agent>", with the `panel-right-open` icon. It calls the same `Details` method as the panel's button, which is unchanged. - `bar.js`: the button takes its own press. It also carries `data-bar-details`, so the panel is shut even if the button was reached by keyboard. - `salon.css`: the button is 2.5rem square. The closed bar leaves room for it alone, with "+N", with "Question" and with both. - `salon.css`: I removed the `.bar-others` rule in the 640-pixel block. The element isn't positioned and nothing gives it a transform, so the rule did nothing. - `layout.md` and `page.md` now say the closed bar has the button too. - I added tests to `PlanOwnerTests.cs` and one row to `BarScriptTests.cs`. No packages or references were added.  The button follows the panel's "Details" exactly, so it also shows while `/handover` is typed, because that command still names the listener. It is hidden for every other command.  **Test results** - `BarScriptTests`: 44 passed, 0 failed, including the new row. - `PlanOwnerTests`, `OneChatTests` and `CommandBarTests`: 82 passed, 0 failed.  **Closed bar, looked at**  \| Case \| Seen at \| \|---\|---\| \| Alone \| 390 light, 414 dark \| \| With "+N" \| 390 light, 414 dark \| \| With "Question" \| 390 light \| \| With both \| 390 light \| \| While answering, with "Question" \| 390 dark \| \| Long recipient (a Desk in a long-named repository) \| 390 light, 414 dark \|  Nothing lay under the button or overlapped it, and the bar grew no taller. A wide window (1440 pixels) shows no button. Pressing it on the page opened the column with focus on "Back".  For the "both" picture I temporarily added a line to a made-up scene in `Scenes.cs`, then took it out and rebuilt.  **Not verified** - **"Answering" with "+N":** I couldn't arrange it, because the made-up Desk never shows "Answering". - **A long step agent's name:** only the long repository name was looked at. - **A finger tap:** on a real phone, tap the button. The agent's column should open, with no chat and no keyboard.  **Worth a follow-up:** a kept question from another repository reads "Question in <repo>". With a long repository name it may be wider than the room reserved for it and cover the bar's text. That was true before this change; I found it by reading the CSS and haven't seen it happen. | 172556 | 3df63652 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Closed bar with "+N" and "Question" together   No scene as committed gave me both buttons beside a listener, so I did not see this state. The author saw it at 390 light by changing a scene for a moment. By the CSS, the two buttons and the new one fit inside the 11.8rem the bar now keeps free. While an agent is also answering at 390 pixels, about 164 pixels are left for "Answering… Message… /", which takes about 173 in my picture. The key mark would then wrap to a third line and the bar would grow. The task allows that where the text leaves no room, and nothing would be covered. To check: at 390 pixels, keep a question unsent, have another agent wait on you, and send a message to a third. Expect at most one more line and no overlap. - unverified: A finger's tap on a real phone   The looks press with a mouse in a headless browser. On a phone, tap the button at the far right of the closed bar. Expect the agent's column to open, with no chat shown, even briefly, and no on-screen keyboard. - follow-up: "Question in <repository>" can outgrow its room   A question kept from another repository is labelled "Question in <repository>" in CommandBar.razor, and .bar-question does not shrink. The room kept for it at 640 pixels and below is a fixed 6rem, so a long repository name would spread left over the bar's text. This was so before this change, and the new button does not alter it. Found by reading, not seen. | 182350 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,817 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 22, `build` 4, `test` 2, `look` 17
- review attempt 1: `read_file` 28, `build` 1, `search_files` 11, `look` 15, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: Closed bar with "+N" and "Question" together   No scene as committed gave me both buttons beside a listener, so I did not see this state. The author saw it at 390 light by changing a scene for a moment. By the CSS, the two buttons and the new one fit inside the 11.8rem the bar now keeps free. While an agent is also answering at 390 pixels, about 164 pixels are left for "Answering… Message… /", which takes about 173 in my picture. The key mark would then wrap to a third line and the bar would grow. The task allows that where the text leaves no room, and nothing would be covered. To check: at 390 pixels, keep a question unsent, have another agent wait on you, and send a message to a third. Expect at most one more line and no overlap. - unverified: A finger's tap on a real phone   The looks press with a mouse in a headless browser. On a phone, tap the button at the far right of the closed bar. Expect the agent's column to open, with no chat shown, even briefly, and no on-screen keyboard. - follow-up: "Question in <repository>" can outgrow its room   A question kept from another repository is labelled "Question in <repository>" in CommandBar.razor, and .bar-question does not shrink. The room kept for it at 640 pixels and below is a fixed 6rem, so a long repository name would spread left over the bar's text. This was so before this change, and the new button does not alter it. Found by reading, not seen."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/wwwroot/bar.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
