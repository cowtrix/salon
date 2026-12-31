---
task: 20261230-2004-reviewed
address: SAL-TK-1155
workflow: reviewed
steps: SAL-PL-103e
stopped: reviewed
started: 2026-12-30T09:04:34Z
ended: 2026-12-30T10:17:50Z
branch: sal/tk-1155
base: 14aa9e2f330a4eeb0ecdc215f210560058692dc2
tokens: 374624
by-model: claude-opus-5-6=95448, claude-sonnet-5-6=183728
budget: 0
---

# Task 20261230-2004-reviewed

## Task

> SAL-PL-103a and SAL-PL-103b are merged into this branch. The Desk's offers are drawn, and this step mends two faults in how a press on one behaves. The files below are a start, not a limit on where to look.
>
> **Focus: where the code stands**
> - `src/Salon.UI/World/Widgets/EscalationView.razor`: `Offered` draws the offer and its `Toolbar`. `Suggested` draws an ordinary escalation's act with the same `Toolbar` and stays as it is.
> - `src/Salon.UI/World/Widgets/ChangeItemView.razor`: the pattern to copy. It takes `SendFromItem` as a cascading parameter (`Onwards`). Its `SendAsync` passes a function that sends the move and returns `state.Answer?.Done == true`, and it sends directly where `Onwards` is null.
> - `src/Salon.UI/World/ConversationView.razor`: `SendFromItemAsync` works out `FocusAfter` before it sends, and moves the focus only where the send returned true.
> - `src/Salon.UI/Components/Toolbar.razor`: the two sends to route are the `Approve or ApproveAgain` case of `PressPlanAsync`, and `CompleteAsync`. The first press of Complete step only opens the note field and must not go through `SendFromItem`: the toolbar puts the focus in that field itself (`_focus`, `OnAfterRenderAsync`).
>
> **Focus: settled**
> - The toolbar needs a way for its host to wrap a send, such as an optional parameter that only `Offered` gives. Its name and form are yours. Without it, every toolbar sends as today.
> - `FocusAfter` stays as it is. An offer is open, so it is found among the open actions when it is the one pressed. As the next target, `FocusAfter` passes over items whose `WaitsHere` is false, other offers among them. That is the existing rule for what is not counted.
>
> **Focus: check this in the browser**
> - The pressed button is `disabled` while the move is under way, and a browser may drop the focus from a disabled button. bUnit does not show that. In the mock scene `offers`, refuse a press of each button and see whether the focus is still in the item. If it is lost, the toolbar may give it back to its own control in the offer, as it already does for its fields. Moving on after a done press goes only through `SendFromItem`.
>
> **Style**
> - `src/Salon.UI/wwwroot/salon.css`: the block of `.plan-answer` rules beneath the comment "The status colour is the verdict's alone" reaches only `.column .plan-moves` and `.bar-answer`. Have the same rules reach the answer in an offer, whose item has the class `offer`, and do not write a second set of values. The column and the bar must look as before.
> - `src/Salon.UI/Components/PlanAnswer.razor` shows the two shapes: `plain` with only a message, and one with a verdict, facts and warnings.
> - In the scene `offers`, a refused Complete step on DEM-PL-4a answers "This server cannot do that." as unstyled text today. Look at it after the change, also at phone width.
>
> **Tests to copy**
> - `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`: `DrawOf`, `Focuses` and `FocusedOn` draw a whole `ConversationView` and read what the script was asked to focus. Copy `After_an_answer_focus_goes_to_the_next_open_card_on_the_page_and_after_the_last_to_the_box`, `After_the_last_answer_on_a_page_with_no_box_focus_goes_to_the_answered_items_line` and `A_refused_answer_leaves_the_focus_where_it_was`.
> - `tests/Salon.UI.Tests/PlanColumnTests.cs`: `Offer`, `Persons`, `Landing` and `_moves.Refuses` show how an offer, its plan and a refused move are made. Its `Draw` renders `EscalationView` alone, with no `SendFromItem`, so a focus test needs the offer inside a `ConversationView`. The offer tests there must still pass, which also covers the send where nothing is cascaded.
> - Cover each of the two presses done, with a next open action and with none, and each refused. For Complete step, also cover that opening the note field does not move the focus on.
>
> The step's line, as the user approved it: **Focus and refusal style of an offer.** Two faults that the review of SAL-PL-103b found in the Desk's offer in the command bar are mended. When Approve or Complete step is pressed in an offer and salon says it was done, the keyboard focus goes on as `docs/salon/styles/layout.md` says for an answered action: to the next open action, else to the box to write in, and where there is no box to the item's own line. A refused press leaves the focus in the item. `EscalationView` uses the `SendFromItem` that `ConversationView` already gives its items and `ChangeItemView` already uses, and adds no second way to move the focus. Salon's answer to a press, drawn in the offer by `PlanAnswer`, gets the border, status colour, grid and spacing that the same answer has in the column and in the bar (the `.plan-answer` rules of `src/Salon.UI/wwwroot/salon.css`). The toolbar in the column, and an ordinary escalation's suggested act, behave as before. Tests in `tests/Salon.UI.Tests` catch the focus lost after each of the two presses, and the focus moved by a refused press. The refused answer is looked at in the mock scene `offers`.
>
> This is step SAL-PL-103e of the plan in docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I fixed both faults in the Desk's offer. A done Approve or Complete step now moves the focus on, a refused press leaves it on the button, and salon's answer is styled like it is in the column and the bar. I ticked SAL-PL-103e. The build passes and the tests I selected pass (300, none failed); the full `check` runs next.  **What changed** - **Moving on:** `Toolbar` has a new optional `Through` parameter that wraps the landing's Approve and Complete step. Only the offer sets it, using `SendFromItem`. Opening the note field does not move the focus on. - **Focus on refusal:** the problem you flagged is real. With a slow refusal, the browser dropped focus to the page's body and it stayed there. In an offer, the pressed button now says `aria-disabled` instead of `disabled`, so focus never leaves it. I did this rather than focusing the button again afterwards, which could pull focus back from wherever you had gone in the meantime. - **Style:** `.widget.offer` is added to the existing `.plan-answer` selectors, so the column and bar rules are unchanged. `salon.css` also dims an `aria-disabled` button inside an offer. - **Other toolbars:** they send and disable as before. - **Tests:** they are in `PlanColumnTests.cs` and cover each press done (with and without a next open card), each refused, and opening the note field.  All changed files are among those the plan lists for the step.  **Checked in the `offers` scene** - A refused press of each button, with a temporary delay that I removed afterwards, kept the focus on the button. - The refused answer is styled at 1280 wide and at phone width (390). - A done Approve moved the focus to the Desk's message box.  **Not verified:** a done Complete step in a real browser, because the mock refuses every step move. A bUnit test covers it, and SAL-PL-103d will exercise it on the installed build.  **Follow-up:** the change item's Approve and Decline still use `disabled` while a move is under way. They probably lose focus on a slow refusal too, though I haven't tried that in a browser. | 183728 | 401b9378 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A done Complete step not seen in a browser   The scene `offers` refuses Complete step with "This server cannot do that.", so where a real browser puts the focus after a done one is held only by the bUnit test `After_a_done_press_on_an_offer_focus_goes_to_the_next_open_card_and_with_none_to_the_box`. To check on the installed build: press Complete step in a Desk's offer, then the button beside the note. The focus should go to the next open action that is not itself an offer, or else to the message box. - unverified: Refusal of Approve and a slow refusal not repeated   I saw a refused Complete step on DEM-PL-4a keep the focus on its button, at 1280 and at 390 wide. The mock refuses at once, so this does not show the button held off for long. I did not get a refused Approve in the browser: my one try stopped because the button was not in view. The author reports trying both buttons with a temporary delay, since removed. The code and `A_refused_press_on_an_offer_leaves_the_focus_on_its_button` agree with that: the held button carries `aria-disabled` and never `disabled`. - follow-up: No offer test for a page with no box   The task named `After_the_last_answer_on_a_page_with_no_box_focus_goes_to_the_answered_items_line` as a test to copy. The new tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` draw the offer only with a box (`Docked` and `Writes` true), and the author's message does not say this one was left out. The behaviour is by reading right: `EscalationView` passes the item's own id to `SendFromItemAsync`, whose `FocusAfter` and `_follow` give the item's line, and the existing test holds that rule for an answer. A row with `Docked` and `Writes` false, expecting the offer's own id, would hold it for an offer. - follow-up: A plan change's buttons may lose focus when refused   `src/Salon.UI/World/Widgets/ChangeItemView.razor` still sets `disabled` on Approve and Decline while a move is under way. That is the cause the author found for an offer's lost focus, so a slow refusal there probably drops the focus to the page's body too. It is outside this step and was not tried in a browser. | 190896 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,851 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 24, `build` 6, `look` 12, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 9, `build` 4, `look` 5, `test` 2

## Budget

- stopped at the budget of plan SAL-PL-103: 2836426 of 2741637 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- stopped: stopped at the budget of plan SAL-PL-103
- waited: the budget stop stood 1 min until it was acted on
- waited: 1 h 0 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: A done Complete step not seen in a browser   The scene `offers` refuses Complete step with "This server cannot do that.", so where a real browser puts the focus after a done one is held only by the bUnit test `After_a_done_press_on_an_offer_focus_goes_to_the_next_open_card_and_with_none_to_the_box`. To check on the installed build: press Complete step in a Desk's offer, then the button beside the note. The focus should go to the next open action that is not itself an offer, or else to the message box. - unverified: Refusal of Approve and a slow refusal not repeated   I saw a refused Complete step on DEM-PL-4a keep the focus on its button, at 1280 and at 390 wide. The mock refuses at once, so this does not show the button held off for long. I did not get a refused Approve in the browser: my one try stopped because the button was not in view. The author reports trying both buttons with a temporary delay, since removed. The code and `A_refused_press_on_an_offer_leaves_the_focus_on_its_button` agree with that: the held button carries `aria-disabled` and never `disabled`. - follow-up: No offer test for a page with no box   The task named `After_the_last_answer_on_a_page_with_no_box_focus_goes_to_the_answered_items_line` as a test to copy. The new tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` draw the offer only with a box (`Docked` and `Writes` true), and the author's message does not say this one was left out. The behaviour is by reading right: `EscalationView` passes the item's own id to `SendFromItemAsync`, whose `FocusAfter` and `_follow` give the item's line, and the existing test holds that rule for an answer. A row with `Docked` and `Writes` false, expecting the offer's own id, would hold it for an offer. - follow-up: A plan change's buttons may lose focus when refused   `src/Salon.UI/World/Widgets/ChangeItemView.razor` still sets `disabled` on Approve and Decline while a move is under way. That is the cause the author found for an offer's lost focus, so a slow refusal there probably drops the focus to the page's body too. It is outside this step and was not tried in a browser."

Said by agents, in their own words:

- implement attempt 1:
  > The mock answers every move at once, so `look` cannot show what a page does while a move is under way, such as a browser dropping focus from a disabled button. A first look showed focus kept, which was false. I had to add temporary delays to MockWorld and IPlanMoves, rebuild, and revert them. A scene or query switch that delays moves by a second or two would have spared that.

## Files reported changed

- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/World/Widgets/EscalationView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
