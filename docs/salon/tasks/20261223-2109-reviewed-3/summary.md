---
task: 20261223-2109-reviewed-3
address: SAL-TK-743
workflow: reviewed
steps: SAL-PL-68d
stopped: reviewed
started: 2026-12-23T10:09:43Z
ended: 2026-12-23T10:33:59Z
branch: sal/tk-743
base: b8244893fb9013dcba710a06ef9dab809ec56124
tokens: 238892
by-model: claude-opus-5-5=73953, claude-sonnet-5-5=90986
budget: 0
---

# Task 20261223-2109-reviewed-3

## Task

> What is wanted: "Start now" and "Drop wait" of a proposal that waits or is held stand in the item's header, outside the fold, drawn only on a page that may write.
>
> First: `look` at the `waiting-proposals` scene (`src/Salon.Mock/Scenes.cs`, one waiting and one held proposal) at 1280 and at 640 pixels wide, with the waiting item folded and opened, and say in your last message whether the two buttons stack, as they are before your change. Look again after it.
>
> Starting files and members:
> - `src/Salon.UI/World/ConversationView.razor`, `Parameters` (line ~271): `CanAnswer` is now `mayWrite && item.Widget is { Open: true }`. Set it to `mayWrite` for a `ProposalWidget` whose `State` is `ProposalState.Waiting` or `Held`, beside the existing `AskWidget or ChooseWidget` case.
> - `src/Salon.UI/World/Widgets/ProposalView.razor`: the `form.say` with the two buttons (lines ~156-167) is in the body, under `waits && Answer is not null`, with a comment that it is not gated on `CanAnswer`. Move it into an `<Actions>` fragment of `PendingItem`, drawn where `waits && CanAnswer`, keeping the `SentMark` while a move is on its way and the `disabled="@sent"`. Remove that comment. Keep the words and tips; add no sentence. The open proposal's Approve/Decline form stays in the body.
> - `src/Salon.UI/World/Widgets/AskView.razor` lines ~13-22: how its Withdraw button sits in `<Actions>`; copy that.
> - `src/Salon.UI/World/Widgets/PendingItem.razor`: `@Actions` at the end of the header (line ~15), outside the `<details class="fold">`.
> - `src/Salon.UI/wwwroot/salon.css`, rule `.widget.pending > header { flex-wrap: wrap; }` (line ~1078): the two buttons in one row that wraps as a row at 640 pixels.
>
> Docs: `docs/salon/styles/layout.md` lines 100-103, "Every pending item has one shape": allow the one exception, that an answered proposal that waits (or is held) keeps "Start now" and "Drop wait" in its header on a page that may write. Make the same change to the bullet "Every pending item has one shape" in `docs/salon/manual/page.md` (line ~482), and keep the bullet "A proposal approved to wait" (line ~489) consistent with it.
>
> Tests in `tests/Salon.UI.Tests/ProposalViewTests.cs`, copying `Decline_answers_decline_with_no_text` (pressing a button and checking the option sent) and `ChatTests.cs` line ~366 (`RenderAsk(this, open, canAnswer: false)`, no form where it may not answer): a waiting proposal with `CanAnswer` false has no "Start now"/"Drop wait"; with `CanAnswer` true it has them in the header while its body is folded; pressing each sends `Widgets.StartNow` or `Widgets.DropWait`; a held proposal has them exactly once. Add one test through `ConversationView` (as `ProposalViewTests.cs` near line 334 renders a conversation) that a page that only reads draws none.
>
> Settled: words stay "Start now" and "Drop wait"; one place serves waiting and held; no change to `MachineBlock.razor` or the queue. Done when the scene shows the buttons in the header in one row at both widths, the tests pass, and the docs say so.
>
> The step's line, as the user approved it: **Proposal buttons move to the header.** First `look` at the `waiting-proposals` scene, at the width of 1280 and of 640 pixels, with the item folded and opened, and say in the last message whether the two buttons stack. In `src/Salon.UI/World/ConversationView.razor`, `Parameters` sets `CanAnswer` to `mayWrite` for a `ProposalWidget` that is `Waiting` or `Held`. In `src/Salon.UI/World/Widgets/ProposalView.razor`, "Start now" and "Drop wait" move from the body into the `Actions` of `PendingItem`, drawn where `waits && CanAnswer`, in one row that wraps at 640 pixels, with the mark of a move on its way; the comment that says `CanAnswer` is not used goes. Styles are changed in `src/Salon.UI/wwwroot/salon.css` (the rule `.widget.pending > header`), and no sentence is added. The rule it checked is "Every pending item has one shape" in `docs/salon/styles/layout.md` (lines 100 to 103: open, it has its buttons; answered, it is one line with the answer and who gave it). The step breaks it for one case and changes that line to allow the exception: an answered proposal that waits keeps "Start now" and "Drop wait" in its header on a page that may write. It makes the same change to the bullet "Every pending item has one shape" of `docs/salon/manual/page.md`, beside the bullet "A proposal approved to wait". Tests in `tests/Salon.UI.Tests/`, copying a test of `AskView`'s Withdraw button: a waiting proposal on a page that only reads has no such buttons, one on a page that writes has them with its body folded, and pressing one sends `Widgets.StartNow` or `Widgets.DropWait`; a held proposal has them once.
>
> This is step SAL-PL-68d of the plan in docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: "Start now" and "Drop wait" of a waiting or held proposal now stand in the item's header, outside the fold, only on a page that may write. The UI and Host tests I ran pass (77 in the UI project, 9 in Host), the build passes, and I checked both widths in `look`.  **Before:** I looked at 640 wide only, with the held item open and the waiting item folded. The two buttons stacked: they sat in the body of the held proposal, right-aligned, one above the other. On the folded waiting proposal they were not shown. I did not take a 1280 picture or open the waiting item before the change.  **After:** `look` shows "Start now" and "Drop wait" side by side in one row in the header, folded or open, at both 640 and 1280. At 640 the row still has room. I did not test a width narrow enough to make it wrap.  **What changed:** - **`ConversationView.razor`:** `CanAnswer` is `mayWrite` for a `ProposalWidget` that is `Waiting` or `Held`. - **`ProposalView.razor`:** the buttons moved from the body into `PendingItem`'s `<Actions>`, drawn where `waits && CanAnswer`, with `SentMark` and `disabled="@sent"` kept. The "not gated" comment is gone, and the words and tips are unchanged. - **`salon.css`:** I wrapped the buttons in a `<span class="wait-moves">` and gave it its own `.wait-moves` rule, so the two wrap as one row rather than as separate header items. I did not change the `.widget.pending > header` rule. - **Docs:** `layout.md` and `page.md` now allow the exception: a proposal that waits or is held keeps both buttons in its header on a page that may write. The `page.md` bullet "A proposal approved to wait" says the same.  **Tests** (`ProposalViewTests.cs`): - A waiting proposal with `CanAnswer` false has no buttons. - With `CanAnswer` true it has them in the header, with its body folded. - Pressing each sends `Widgets.StartNow` or `Widgets.DropWait`. - A held proposal has them once. - A conversation that only reads draws neither.  I selected the proposal tests and `ChatTests` for this run. A test named `LayoutDocTests` is also in the selection, but I did not check that it exists, so I can't say it ran. The full first-tier suite is left to the workflow's check step.  Step `SAL-PL-68d` is ticked. I added no packages or project references. | 64606 | 6ceb0134 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test shows a page that writes draws the buttons   The new line in `src/Salon.UI/World/ConversationView.razor` `Parameters` (CanAnswer = mayWrite for a Waiting or Held ProposalWidget) is the only thing that makes "Start now" and "Drop wait" show on a page that may write. No test catches it if it is deleted. The ProposalViewTests set CanAnswer by hand, and `A_waiting_or_held_proposal_on_a_page_that_only_reads_draws_no_buttons` passes with or without the line. (For a waiting proposal, Open is false, so without the line CanAnswer is false and nothing is drawn.) If the line were lost, the person could no longer start or drop a waiting proposal, and every test would stay green. Fix: in `ProposalInConversationTests`, make the read-only test one row of a theory and add a row that passes `commands`, so `mayWrite` is true. The waiting proposal should then draw both buttons in its header and the read-only page none. Pressing Start now there could check that the commands get `Widgets.StartNow` for that item, as `Approving_in_the_conversation_asks_the_commands_...` does. While there: the new rule in `src/Salon.UI/wwwroot/salon.css` (line ~1079, `.widget.pending .wait-moves`) starts with a stray space that its neighbours lack. - unverified: Before-change look done only at 640   The step asked for a look before the change at 1280 and 640, with the waiting item folded and opened. The author looked only at 640, with the held item open, and said the buttons stacked in the body there. I cannot look at the code as it was before. After the change I looked at 640 and 1280, with the waiting item folded and opened. Both buttons sit in one row in the header of both the held and the waiting item, outside the fold. I did not try a width narrow enough to make the row wrap. | 91998 |  |
| implement | 2 | claude-sonnet-5-5 | passed: "Start now" and "Drop wait" of a waiting or held proposal now stand in the item's header, outside the fold. They show only on a page that may write. I ran the proposal tests and they pass (47, `ProposalViewTests.cs`). I did not run the full first-tier suite, and I did not build or look again this attempt.  **Before the change:** I looked at 640 wide only, with the held item open and the waiting item folded. The two buttons stacked in the body of the held proposal, right-aligned, one above the other. They were not shown on the folded waiting proposal. I took no 1280 picture and did not open the waiting item before the change.  **After the change (looked at last attempt):** the buttons sit side by side in one row in the header, folded or open, at 640 and 1280. I tried no width narrow enough to make the row wrap, and I did not look again this attempt.  **What changed:** - **`ConversationView.razor`:** `CanAnswer` is `mayWrite` for a `ProposalWidget` that is `Waiting` or `Held`. - **`ProposalView.razor`:** the buttons moved from the body into `PendingItem`'s `<Actions>`, drawn where `waits && CanAnswer`. The `SentMark` and `disabled="@sent"` are kept. The words and tips are unchanged, and the "not gated" comment is gone. The open proposal's Approve/Decline form stays in the body. - **`salon.css`:** the two buttons sit in a `<span class="wait-moves">` with its own rule, so they wrap as one row. I did not change `.widget.pending > header`. This attempt I removed the stray leading space on that new rule. - **Docs:** `layout.md` and `page.md` allow the one exception to "Every pending item has one shape". The `page.md` bullet "A proposal approved to wait" says the same.  **Tests:** - **`ProposalViewTests.cs`, per view:** a waiting proposal with `CanAnswer` false has no buttons. With `CanAnswer` true it has them in the header with its body folded. Pressing each sends `Widgets.StartNow` or `Widgets.DropWait`. A held proposal has them once. - **`ProposalInConversationTests`, added this attempt after the review:** the read-only test is now a theory. With no commands, a waiting and a held proposal draw neither button. With commands, each draws both buttons once. A new test presses "Start now" through `ConversationView` and checks the commands get `Widgets.StartNow` for that item. Without the `CanAnswer` line in `ConversationView.razor`, the with-commands row fails.  Step `SAL-PL-68d` is ticked. I added no packages or project references. | 26380 | 2fa2b0ca |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: No look before the change at 1280 or with item open   The step asked for a look before the change at 1280 and at 640 pixels, with the waiting item folded and opened. The author looked only at 640 wide, with the held item open. They reported that the two buttons stacked in its body there and were missing on the folded waiting item. I can't serve the code as it was before the change. After the change I looked at 640 wide with the conversation open. Both the held and the waiting item show "Start now" and "Drop wait" side by side in the header, and the waiting item's details stay folded. I didn't try a width narrow enough to make the row wrap. - follow-up: Rewrapped page.md bullet has one overlong line   In `docs/salon/manual/page.md`, the bullet "A proposal approved to wait" now has a line of about 110 characters ("wraps, and only on a page that may write. A dropped one is ended…"). Its neighbours wrap at about 95. This is a tidy-up only; what the bullet says is right. | 55908 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,976 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,978 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `build` 2, `look` 6, `search_files` 17, `test` 2, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 8, `search_files` 4, `build` 1, `look` 5, `test` 1
- implement attempt 2: `search_files` 4, `read_file` 3, `test` 1
- review attempt 2: `read_file` 3, `test` 1, `search_files` 1, `build` 1, `look` 2

## Loops

- review back to implement, iteration 1

## Brought up to date

- b8244893 on sal/pl-68 merged into its work as 783ad086, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 6 min in all to start or for the machine's resources
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: No look before the change at 1280 or with item open   The step asked for a look before the change at 1280 and at 640 pixels, with the waiting item folded and opened. The author looked only at 640 wide, with the held item open. They reported that the two buttons stacked in its body there and were missing on the folded waiting item. I can't serve the code as it was before the change. After the change I looked at 640 wide with the conversation open. Both the held and the waiting item show "Start now" and "Drop wait" side by side in the header, and the waiting item's details stay folded. I didn't try a width narrow enough to make the row wrap. - follow-up: Rewrapped page.md bullet has one overlong line   In `docs/salon/manual/page.md`, the bullet "A proposal approved to wait" now has a line of about 110 characters ("wraps, and only on a page that may write. A dropped one is ended…"). Its neighbours wrap at about 95. This is a tidy-up only; what the bullet says is right."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
