---
task: 20261226-2204-reviewed
address: SAL-TK-948
workflow: reviewed
stopped: gate
started: 2026-12-26T11:04:11Z
ended: 2026-12-26T11:50:28Z
branch: sal/tk-948
base: cd2b38376fb414ce5e6f6e426f3dbea1ac13b352
tokens: 276692
by-model: claude-opus-5-6=82516, claude-sonnet-5-6=111660
budget: 0
---

# Task 20261226-2204-reviewed

## Task

> What is wrong. Rows of buttons in a `div class="commands"` have no spacing of their own. Two were seen:
> - Under a plan change that waits on the person (`section.plan-change` in `src/Salon.UI/Components/PlanCommands.razor`), the Reason field, Approve and Decline stand edge to edge, at 1440 and at 390 pixels wide.
> - Under a draft of the Desk (`src/Salon.UI/World/Widgets/DraftView.razor`), at 390 wide Dismiss wraps under Return to Desk with about 1 pixel between the lines, and at 1440 the buttons are only a text space apart.
> Opposite acts so close are easy to press by mistake, above all on a phone.
>
> The cause. `src/Salon.UI/wwwroot/salon.css` has no general rule for `.commands`. Its only rule that names the class is `.widget.draft .commands { flex-wrap: wrap; }`, which does nothing on a row that is not flex.
>
> An earlier task, SAL-TK-946, was stopped at its review and is not in the repository. What it established:
> - This general rule, placed before `.toolbar`, spaced the plan change's row: `.commands { align-items: center; display: flex; flex-wrap: wrap; gap: 0.5rem; }`, with `.commands input[type="text"] { flex: 1 1 14rem; min-width: 0; }`. It is the spacing of `.toolbar`, whose own margin still wins where an element has both classes.
> - It also added `.conversation .commands { display: block; }`. That was the fault: a draft is only drawn inside `section.conversation`, so the draft's buttons lost the general rule again. The rule was meant for the `salon answer` lines in `src/Salon.UI/World/ConversationView.razor`, but it did nothing for them, as they are inline elements.
>
> What is wanted.
> - The general rule above, for every row of the class, the one inside a conversation too. Add no `.conversation .commands` rule. The `salon answer` lines may take the general spacing.
> - The span in `src/Salon.UI/Components/AllowMore.razor` stays inline: `span.commands { display: inline-flex; }`.
> - Remove `.widget.draft .commands`, which the general rule then covers.
> - What the buttons do, their names and their order stay as they are.
>
> Test. In `tests/Salon.UI.Tests/WorldFrameTests.cs`, beside the tests of `WorldFrameWidthTests`, which read the stylesheet with `Css` and `Rule(selector)`. It catches two faults: `.commands` without flex, wrap and a gap; and a narrower rule for `.commands` that takes the row out of flex again, as `.conversation .commands` did. Show that it catches them: take the general rule out, run the test, put it back; add the `.conversation .commands` rule above, run the test, take it out. Give the result of each run in your account.
>
> Look, at 1440 and at 390 wide.
> - Scene `change-refused`: the plan's waiting change, with the Reason field, Approve and Decline clearly apart.
> - Scene `desk-drafts`, at `/plane?at=demo%2F%40desk`: press Message and scroll the conversation to the open drafts. Return to Desk, the send button and Dismiss are clearly apart, and wrapped lines have a gap.
> - In both, nothing is cut off and nothing scrolls sideways.
> The class is also used in `src/Salon.UI/Components/Toolbar.razor` and in `src/Salon.UI/Layout/CommandBar.razor` (the subject of a question, and `bar-kept`). Look at what a scene shows of these and of `AllowMore`, and name in your account what you could not see.
>
> Done when both rows are clearly apart at both widths, the test fails for each of the two faults and passes on the new stylesheet, and the account names what was not seen.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Rows of the class `commands` are now spaced and wrap with a gap. The plan change's row and the Desk draft's row are both clearly apart at 1440 and at 390.  **Change** - In `src/Salon.UI/wwwroot/salon.css` I added the general `.commands` rule before `.toolbar`, with its text input rule and `span.commands { display: inline-flex; }`. - I removed `.widget.draft .commands` and added no `.conversation .commands` rule. - The new test is `A_row_of_commands_is_spaced_and_wraps_wherever_it_stands` in `WorldFrameWidthTests`. - No markup, button name or button order changed.  **Test runs**  \| Stylesheet \| Result \| \|---\|---\| \| Original, before the rule was added \| Failed: no `display: flex` for `.commands` \| \| New, with the general rule taken out \| Failed the same way \| \| New, with `.conversation .commands { display: block; }` added \| Failed: lists `.conversation .commands` \| \| New, as delivered \| Passed, all 4 tests in `WorldFrameWidthTests` \|  The build passed. I did not run the rest of the test suite, which is left to `check`.  The test catches a narrower rule that changes a `.commands` row to something other than flex, but lets `display: none` through. It would not catch a narrower rule that only sets `flex-wrap: nowrap` or `gap: 0`.  **What I looked at** - **`change-refused`:** Reason, Approve and Decline are apart at both widths. At 390, Decline wraps to a second line with a gap. - **`desk-drafts`:** Return to Desk, the send button and Dismiss are apart at both widths. At 390, Dismiss wraps under "Retry with a note" with a gap. - **Command bar (`landing-ask`, 390 only):** the question's Cancel and Discard are apart, and the "This question is unsent" row wraps with a gap. - **Plan budget row:** it also has the class. "Budget" and its meter sit on one line, and the meter's existing `flex` rule now takes effect.  I saw nothing cut off and no sideways scrolling in the two required scenes.  **Not seen** - **`AllowMore`:** the `usage` scene draws no "Allow more" box. - **`salon answer` lines and `Toolbar`'s terminal rows:** these appear only when the server takes no commands, which none of the scenes I looked at does. - **`bar-kept`:** I saw it with one button only, partly hidden by a tooltip, so spacing between several of its buttons is unchecked. | 111660 | ec4937a8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Allow more on the Usage page was not seen   src/Salon.UI/Components/AllowMore.razor is drawn only where the server has spending commands and the repository has a limit. Salon.Mock has no spending commands, so no scene shows it. From the stylesheet, `span.commands { display: inline-flex; }` keeps it inline with a 0.5rem gap between the Tokens field and Allow more. To check: open /usage on a real server, for a repository with a limit, at 1440 and at 390 wide. The field and the button should be apart, with nothing cut off in the table cell. - unverified: Terminal rows and several kept questions were not seen   The `salon answer` lines in ConversationView.razor and the `toolbar commands` rows in Toolbar.razor are drawn only where the page takes no commands, and I did not see either. By reading, the `salon answer` lines become wrapped flex items with a 0.5rem gap, which the task allows, and the Toolbar rows keep .toolbar's margin, as .commands sets none. I also did not see `bar-kept` with more than one button; it takes the same general rule. | 165032 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DC4856A0FFCAAB4B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,420 tests passed

## Tool calls

- implement attempt 1: `search_files` 12, `read_file` 26, `test` 5, `build` 2, `look` 13
- review attempt 1: `read_file` 24, `search_files` 8, `build` 1, `look` 13, `test` 1

## Friction

- waited: 27 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Allow more on the Usage page was not seen   src/Salon.UI/Components/AllowMore.razor is drawn only where the server has spending commands and the repository has a limit. Salon.Mock has no spending commands, so no scene shows it. From the stylesheet, `span.commands { display: inline-flex; }` keeps it inline with a 0.5rem gap between the Tokens field and Allow more. To check: open /usage on a real server, for a repository with a limit, at 1440 and at 390 wide. The field and the button should be apart, with nothing cut off in the table cell. - unverified: Terminal rows and several kept questions were not seen   The `salon answer` lines in ConversationView.razor and the `toolbar commands` rows in Toolbar.razor are drawn only where the page takes no commands, and I did not see either. By reading, the `salon answer` lines become wrapped flex items with a 0.5rem gap, which the task allows, and the Toolbar rows keep .toolbar's margin, as .commands sets none. I also did not see `bar-kept` with more than one button; it takes the same general rule."

## Files reported changed

- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/WorldFrameTests.cs`
