---
task: 20261225-0410-reviewed-2
address: SAL-TK-844
workflow: reviewed
steps: SAL-PL-81e
stopped: reviewed
started: 2026-12-24T17:11:00Z
ended: 2026-12-24T17:33:15Z
branch: sal/tk-844
base: ce687be98018b0ef317e30eff78043cac3cf0194
tokens: 472685
by-model: claude-opus-5-6=122901, claude-sonnet-5-6=226883
budget: 0
---

# Task 20261225-0410-reviewed-2

## Task

> What is wanted: in the full drawing, an open question can be read and answered, and an open proposal approved or declined, without opening anything first. Read your step's line in `docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md` and that plan's heading "The author's choices", the item "What is open at once".
>
> The files below are a start, not a limit.
>
> **Question: `src/Salon.UI/World/Widgets/AskView.razor`**
> - Today the background and the reply form are inside `.thread`, drawn only when `Expanded`.
> - In the full drawing of an open question, the background goes through `LongText` (`src/Salon.UI/Components/LongText.razor`, used as `ProposalView` uses it for its reason) and the reply form is there at once, where the question may be answered. Earlier replies stay behind the toggle that counts them.
> - An answered question of a task still takes a follow-up (`CanFollowUp`). Keep its box reachable while `Expanded` is set, as now: SAL-PL-81d relies on that.
> - The compact form is drawn from the same body, with its own form in `Buttons`. It must stay as it is: background and replies behind "Details", and one reply form, not two.
>
> **Proposal: `src/Salon.UI/World/Widgets/ProposalView.razor`**
> - In the full drawing of an open proposal, the workflow's steps (with their loops) and the description box go behind one disclosure named "Details", closed at first.
> - The name, facts, warning about rights, reason, "Approve" and "Decline" stay outside it.
> - "Approve" still sends the description as it stands, edited or not, with Details closed. What the person typed is kept when Details is closed and opened, and when the same proposal is drawn again. "Approve" is still disabled while the text is blank; see that a person who has closed Details over an emptied box can tell why.
> - A refusal stays in plain sight, outside Details.
> - An open proposal that may not be answered shows its description as text and has no form; that text goes behind Details too.
> - Answered and ended proposals are already folded by `PendingItem`; do not put a second fold inside that one. The compact form does not change.
>
> **What this reaches.** Both views are also drawn in full in real conversations in a window under 1100 px, in the command bar's panel and on a task page's Step tab (`src/Salon.UI/World/TaskSubject.razor`). They change there too, and that is intended.
>
> **Tests**
> - `tests/Salon.UI.Tests/ChatTests.cs`: the tests under "C1" hold the old folding. `A_collapsed_thread_shows_no_replies_background_or_box…` uses `w3`, an answered question; `A_reply_box_is_there_only_when_the_thread_is_open…` and the replying tests use `w2`, an open one. Change those whose rule changes, and add one that catches an open question that cannot be answered without first opening something: copy `Replying_sends_the_words_to_the_node_and_item…` without its `Expand`.
> - `tests/Salon.UI.Tests/ProposalViewTests.cs`: copy `Approve_answers_approve_with_the_text_as_proposed_or_as_edited`, and catch a proposal that cannot be approved while its details are folded. The first test of the file lists what an open proposal shows; have it also hold what stands outside Details. Later tests in the file cover the workflow's steps, the rights and the web warning.
> - The tests of the compact form should pass unchanged. If one needs a change, the compact form has changed.
>
> **Documentation.** `docs/salon/manual/page.md`: change the passages that describe a question's thread or a proposal's body, if they no longer hold. "Every pending item has one shape" is a place to start. What it says of the compact form in the lane still holds. The rule "Open, it has its buttons" in `docs/salon/styles/layout.md` is kept.
>
> **Not in this step**
> - `PendingItem.razor`, `ChooseView.razor`, `ConversationView.razor` and `chat.js` belong to SAL-PL-81d, which runs at the same time. In `salon.css`, keep to the rules of the question and proposal cards.
> - Nothing is removed from the lane, the older arrangement or the compact form.
>
> **Look before you finish** (`AGENTS.md`, "Looking at the page")
> - Scene `actions` on the Desk (`/plane?at=demo%2F%40desk`) at widths 1400 and 390, with an open question and an open proposal, Details closed and open.
> - Scene `questions`: a task's question on its Step tab and in the bar.
> - A conversation in the older arrangement, in a window under 1100 px.
>
> The person reads your account at the gate. Say in plain words what changed on the cards, what you saw at each width, and what you could not check.
>
> The step's line, as the user approved it: **Question and proposal open in full.** In the full drawing of `src/Salon.UI/World/Widgets/AskView.razor`, an open question shows its background (through `LongText`, as `ProposalView` shows its reason) and its reply box before anything is pressed; earlier replies stay behind the toggle that counts them. In the full drawing of `ProposalView.razor`, the workflow's steps and the description box are behind one "Details" disclosure, and the facts, the warning about rights, the reason, "Approve" and "Decline" stay outside. The compact form is not changed. Both views are also drawn in full in the older arrangement, in a window under 1100 px, both in the command bar's panel and on a task page's Step tab, which change with them. The rule "Open, it has its buttons" of `docs/salon/styles/layout.md` is kept. `docs/salon/manual/page.md` is updated where it describes a question's thread or a proposal's body. Tests in `tests/Salon.UI.Tests/ChatTests.cs` and `ProposalViewTests.cs` catch an open question that cannot be answered without first opening something, and a proposal that cannot be approved while its details are folded.
>
> This is step SAL-PL-81e of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The plan step is built and ticked: in the full drawing, an open question can be answered, and an open proposal approved or declined, without opening anything first.  **What changed on the cards** - **Open question:** the background, what it blocks and the reply box show at once. A long background shows its first line, which opens the whole text. Only earlier replies stay folded. - **Open proposal:** name, facts, rights warning, reason, Approve and Decline stay in sight. The workflow's steps and the description are behind "Details", closed at first. - **Emptied description:** Approve is off, and "The description is empty" says why, even with Details closed. - **Compact and finished cards:** the compact form is unchanged, and so are answered and ended items. A held proposal is also left as it was.  **A choice I made:** an open question with no earlier replies now has no "No replies yet" button, because there is nothing to open. Pressing it in "Waiting on you" only moves focus to it.  **What I saw** - **Scene `actions`, width 1400:** open questions and a proposal, with Details closed and open, and the emptied-description line. I fixed a stray indent line beside the reply box. - **Width 390:** the question, and the proposal with Details closed and open. It all fitted the width. - **Scene `questions`, width 1000:** a task's question in the bar, open with its reply box. This is also the older arrangement under 1100 px.  **Not checked** - I didn't see a task's question on its Step tab; the tab I opened was showing the check step. - The mock proposal has no workflow steps or reason, so I didn't see either in a browser.  **Checks:** the build passed, and all 4012 `Salon.UI.Tests` in the filtered tiers passed. After that test run I added one CSS rule (the build passed with it), edited `page.md` and renamed one new test. I didn't build or test after the rename.  **A file outside the plan's list:** I changed `tests/Salon.UI.Tests/SentMoveUiTests.cs`. One of its tests clicked the replies button on a question with no replies, which no longer exists.  **Worth a follow-up:** when a proposal comes with a newly assembled workflow, any rights limited to named hosts now show only inside "Details", along with its steps. | 226883 | 3449796e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Named-host rights show only inside a proposal's Details   src/Salon.UI/World/Widgets/ProposalView.razor: for an assembled workflow, a right such as `web-read: github.com` is drawn only as a tag on its step, and the steps are now behind "Details". A named workflow lists the same right in `ul.rights`, outside Details. So a person can approve an assembled proposal without seeing that it grants web access to named hosts. The banner for unrestricted access stays outside in both cases, which is what the task asked for. Drawing `ul.rights` for an open assembled proposal too would make the two alike. The person should decide this at gate SAL-PL-81f. - follow-up: No test holds steps inside Details or the warning outside   tests/Salon.UI.Tests/ProposalViewTests.cs: the first test holds that the box is inside Details and that the name, facts, reason and buttons are outside. Its proposal has no assembled workflow and no rights. The tests of the steps and of `p.banner` find them anywhere on the card, so they would still pass if the steps were drawn outside Details, or if the unrestricted web access warning were folded into it. `An_open_proposal_that_may_not_be_answered_shows_its_text_and_no_form` likewise does not say that the text is behind Details. The code is right in all three cases, by reading. One assertion in each of `An_assembled_workflow_is_shown_as_its_steps…`, `A_right_for_any_host_says…` and the unanswerable test would hold them; the warning matters most. - unverified: Steps, reason and rights warning not seen in a browser   The proposal of the scene `actions` has a named workflow, no reason and no rights. How assembled steps look inside Details, and how the reason and the red banner sit above it, was judged from the code and the component tests only. A long background shown by its first line was not seen in a browser either: every background I saw was short. | 245802 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,397 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 18, `build` 2, `test` 1, `look` 15, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 25, `build` 1, `search_files` 10, `look` 13, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `look` refused once: "Give a view: the name of what the project is to serve."
- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `send_report` refused once: "The title of finding 2 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 1: passed with findings: "- follow-up: Named-host rights show only inside a proposal's Details   src/Salon.UI/World/Widgets/ProposalView.razor: for an assembled workflow, a right such as `web-read: github.com` is drawn only as a tag on its step, and the steps are now behind "Details". A named workflow lists the same right in `ul.rights`, outside Details. So a person can approve an assembled proposal without seeing that it grants web access to named hosts. The banner for unrestricted access stays outside in both cases, which is what the task asked for. Drawing `ul.rights` for an open assembled proposal too would make the two alike. The person should decide this at gate SAL-PL-81f. - follow-up: No test holds steps inside Details or the warning outside   tests/Salon.UI.Tests/ProposalViewTests.cs: the first test holds that the box is inside Details and that the name, facts, reason and buttons are outside. Its proposal has no assembled workflow and no rights. The tests of the steps and of `p.banner` find them anywhere on the card, so they would still pass if the steps were drawn outside Details, or if the unrestricted web access warning were folded into it. `An_open_proposal_that_may_not_be_answered_shows_its_text_and_no_form` likewise does not say that the text is behind Details. The code is right in all three cases, by reading. One assertion in each of `An_assembled_workflow_is_shown_as_its_steps…`, `A_right_for_any_host_says…` and the unanswerable test would hold them; the warning matters most. - unverified: Steps, reason and rights warning not seen in a browser   The proposal of the scene `actions` has a named workflow, no reason and no rights. How assembled steps look inside Details, and how the reason and the red banner sit above it, was judged from the code and the component tests only. A long background shown by its first line was not seen in a browser either: every background I saw was short."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
- `tests/Salon.UI.Tests/SentMoveUiTests.cs`
