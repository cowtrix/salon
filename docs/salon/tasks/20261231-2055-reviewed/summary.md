---
task: 20261231-2055-reviewed
address: SAL-TK-1236
workflow: reviewed
steps: SAL-PL-118c
stopped: reviewed
started: 2026-12-31T09:55:48Z
ended: 2026-12-31T11:14:48Z
branch: sal/tk-1236
base: 575ba2f86fc604918ebe305094399a86e49c714c
tokens: 884806
by-model: claude-opus-5-6=245148, claude-sonnet-5-6=394510
budget: 0
---

# Task 20261231-2055-reviewed

## Task

> What is wanted: when an approval of a landing is cleared by anything but the person's own act or the merge, the person can read that the gate was approved, when, and in one plain sentence why it asks again. Today the approval is dropped silently.
>
> Read first: "Why a gate asks again" under "The author's choices" in the plan document, `docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md`. It settles which causes have a note, the sentence for each older form of `LandingWithdrawn.Reason`, and what ends a note. Do not reopen it.
>
> **The fold: `src/Salon.Core/PlanRun.cs`**
> - `PlanState.Approving` is set by `LandingApproved` and cleared in many arms of `PlanState.Apply`, and in the member above it that handles a `BranchRechecked` with `All`. The end of `Apply`, where `Refusal` is already dropped with the approval, is the one place that sees all of them: compare `Approving` before and after the event there, instead of adding to each arm.
> - The causes that need a sentence: `LandingWithdrawn`; a failed `LandingChecked`; a failed `BranchChecked`, after a task and after a taking in; a failed `BranchRechecked` with `All`; a `TaskMerged` that is not the mend's; a `StepWritten` on the plan's branch; a `ChangeProposed` that touches the gate; a `BranchConflicted` without `ApprovalStands`. The plan document gives words only for `LandingWithdrawn`; write the others in the same manner: one sentence, no commit hash, no command.
> - `BranchTookIn` and the `TaskMerged` of the plan's mend change only the `Commit` of `Approving`. Neither is a clearing, and the time to show stays that of the `LandingApproved`.
> - `LandingRevised`, `LandingRejected` and `PlanDeclined` leave no note, and end one left by an earlier clearing. A new `LandingApproved` and a `LandingMerged` end it too. Nothing else does: a later failure, taking in or `LandingChecked` keeps the first sentence.
> - `PlanLanding` is compared by value with `Landing`, `HeldGate` and `Approving` in many places, so do not put the time on it. Keep the time of the approval in a member of its own.
> - `LandingWithdrawn` gains the plain sentence as an optional member, left out of the JSON where null, as `Shown` beside it is left out where false. `Reason` keeps its words: `PlanSummary.cs` prints it.
>
> **The writers of `LandingWithdrawn`**, each to write the sentence. New logs and older ones should say the same words for the same cause, so keep the sentences in one place in Core:
> - `PlanLandings.cs`, in the method that merges an approved landing: gate ticked not by its landing, branch moved, a choice without an answer (`Unanswered`), a Specialist's work no longer allowed (`Unauthorised`). The last two set `Shown`.
> - `PlanBranches.cs`: `MovedUnderMend`, and the taking in, where the approved commit is not the branch's tip.
> - `PlanScheduler.cs`: a mend that was given up or did not end in a merge. It also appends what `MovedUnderMend` returns.
> `Unanswered` holds a command and the "is at" and "is ticked on" reasons hold hashes, which is why an older `Reason` is recognised by its form and not shown. SAL-PL-118a changes who asks for the machine in `PlanBranches.cs`; leave that alone.
>
> **The view: `src/Salon.Core/PlanView.cs` and `src/Salon.Host/FolderTaskFeed.cs`**
> - The new member belongs on `PlanView`, not on `PlanLandingView`: `Landing` is null while the plan is on its way back to the gate, and the note must stand then too. Null for a plan that is declined or landed, as `Landing` is in `PlanView.Of`.
> - `Same(PlanView, PlanView)` in `FolderTaskFeed.cs` lists members one by one. One left out there never reaches an open page.
> - `PlanView.Checks` already says why a landing went round again while its checks run. Look at what it says, so that the column does not tell the same thing twice in different words.
>
> **The page: `src/Salon.UI/Components/PlanCommands.razor`**
> - It is drawn for the whole plan and, with `Step`, for one gate. The landing is the `plan-landing` section, drawn only where `shownLanding` is not null, and the outer `@if` draws nothing for a gate with no landing. The note must appear in both columns, with and without a landing shown, only for its own gate, and also where `Moves` is null.
> - It is plain text, not a banner or a warning, never folded and never only in a tip. `tests/Salon.UI.Tests/ColumnOrderTests.cs` lists the selectors that count as waiting on the person: while no landing is shown, nothing waits.
>
> **The command: `src/Salon.Cli/PlanCheck.cs`**
> - `salon plan show` prints a landing that waits, or else an approved one not merged, at the end of the method. Neither branch runs while the plan is on its way back, so the note needs a place that covers that. It prints the page's words, from one member.
>
> **Tests to copy**
> - `tests/Salon.Core.Tests/PlanScheduleTests.cs`: `An_approval_of_a_landing_stands_through_a_taking_in_and_ends_when_it_is_merged_or_anything_fails`, with the `Approved` helper and `Gated`, already folds most of the clearings. `A_conflict_and_a_mend_are_written_to_the_log_and_read_back` shows how a line of an older log is made and read.
> - `tests/Salon.Engine.Tests/PlanShowTests.cs`: `Approved`, `Shown` and the theory about a landing "tip", "approved" and "moved" for `salon plan show`.
> - `tests/Salon.UI.Tests/PlanColumnTests.cs`: its tests that find `.plan-landing`, for the plan's column and the gate's.
> - For the older forms of `Reason`, use the text the writers above produce, hashes and command included, and assert the whole sentence shown.
>
> **Scenes**
> - In `src/Salon.Mock/Scenes.cs`, `LandingSkipped` and `LandingRefused` are the nearest: `ChecksPlan`, then `ShownAs` with a changed view. Show a gate that asks again and a plan on its way back to one.
> - `docs/salon/manual/page.md` describes scenes and also names them in one long line. Several plans add to that line, so insert only your own name there and leave the rest as it is.
>
> **Documents**
> - SAL-CN-10 (`docs/salon/concepts/SAL-CN-10-gate.md`): the new heading is exactly "Why a gate asks again", since the landing gate quotes it by that name. The person reads the section there with nothing around it, so it must make sense alone: every cause with the sentence salon writes, what ends the note, and which acts leave none.
> - `docs/salon/styles/layout.md`, "The right-hand column": the bullet on a plan's "Over estimate" list is a model of how a place is ruled.
> - `docs/salon/manual/commands.md`: the paragraph on a refused merge of an approved landing says what `salon plan show` prints beneath a landing; the note belongs near it.
>
> **Your summary** is quoted to the person at the landing gate, who judges from it whether every way of withdrawing an approval says why in a sentence they can read. Say that plainly, name any way that does not, and say what you saw at 390 and at 1280 wide.
>
> The step's line, as the user approved it: **A gate says why it asks again.** `PlanState.Apply` in `src/Salon.Core/PlanRun.cs` keeps, for an approval that is cleared as "The author's choices" says, the gate, the time of the `LandingApproved` and one plain sentence. `PlanView` gains the three as a member of its own, set whether or not the gate is shown, and `FolderTaskFeed.cs` compares the member. `LandingWithdrawn` gains the plain sentence, written by each writer in `PlanLandings.cs`, `PlanBranches.cs` and `PlanScheduler.cs`. A `LandingWithdrawn` without the sentence is given one in `PlanRun.cs` by the form of its `Reason`, as "The author's choices" says. `PlanCommands.razor` shows the note where the landing of the gate stands, in the column of the plan and of the gate, and `salon plan show` prints the same words. The step adds the place to `docs/salon/styles/layout.md`, "The right-hand column": never folded and never only in a hint. A new heading "Why a gate asks again" in SAL-CN-10 lists each cause with the sentence salon writes. The step updates `docs/salon/manual/page.md` and `commands.md`. A scene in `src/Salon.Mock/Scenes.cs` shows a gate that asks again and a plan on the way back to a gate, and the author looks at both at 390 and 1280 wide. Tests copy the folds in `tests/Salon.Core.Tests/PlanScheduleTests.cs` and catch a wrong or missing reason for each way of clearing an approval, no reason from a log of an older build with `BranchConflicted` without `approvalStands` or `LandingWithdrawn` without the new sentence, a commit's hash or a command in the note from any form of an older `Reason`, a note at a first showing, a note left after a new approval or a landing, a note missing while the gate is not shown, and `salon plan show` or the page leaving the note out.
>
> This is step SAL-PL-118c of the plan in docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Every way salon withdraws an approval of a landing now says the gate, when it was approved and why, in one plain sentence. The one weak case is an older log with a reason salon doesn't recognise: it says only "Salon withdrew the approval."  The line reads, for example: "Gate b was approved 2026-11-25 19:20, and that approval was withdrawn. The plan's branch was changed by hand after the approval." It shows in the plan's column, the gate's column and `salon plan show`, including while the plan is still on its way back to the gate. Older logs get the sentence too, with no commit hashes or commands in it.  Your own send back, revert and decline show nothing. A new approval or a merged landing removes the line.  **What I saw at 390 and at 1280 wide**, in the two new mock scenes: - **Gate shown again:** the line is plain text below the buttons and above the landing, in both the plan's column and the gate's. - **On the way back:** it sits above the "Checking" line in both columns, with no landing shown. - **Layout:** it wraps cleanly at both widths, with nothing folded or cut off. I didn't look at dark mode.  **Two things that may surprise you:** - **Gate ticked by hand:** that gate may never ask again, but the line stays until a new approval, a landing or a decline, as the plan's rules say. - **A file outside the step's list:** I changed `src/Salon.Core/PlanChecks.cs`, with a matching line in `PlanCheck.cs`. This stops the checks' "Started again: …" line repeating what the new line already says.  **Checks:** the build passes, and so do all the Core tests and the UI, engine and host tests I selected. I didn't run the whole suite. No test drives a real landing through to the new sentence; the tests cover how each recorded cause turns into its sentence.  I ticked `SAL-PL-118c` as built whole. | 312812 | a7a96bf1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test catches a wrong sentence from a withdrawal's writer   The step asks for tests that "catch a wrong or missing reason for each way of clearing an approval", and SAL-PL-118c is ticked as built whole. No test asserts the sentence that any writer of `LandingWithdrawn` records. The tests in `PlanScheduleTests` and `PlanShowTests` build the event themselves, with `Why` given or with a typed `Reason`. If `Why = AsksAgainWhy.Unanswered` and `Why = AsksAgainWhy.Unauthorised` were swapped in `src/Salon.Engine/PlanLandings.cs` (549 and 556), or `MovedByHand` were written for the ticked gate (519), every test would pass and the person would read a false reason. By reading, the sentences written today are right; what is missing is the test the step names.      First-tier tests on the simulated repository already drive most of these writers and stop at `Assert.Single(... OfType<LandingWithdrawn>())`. Assert there the whole sentence, as words, not as the constant, from `State().AsksAgain?.Why` or the event's `Why`:   - `tests/Salon.Engine.Tests/PlanLandingTests.cs`: `An_approval_does_not_outlive_a_commit_made_by_hand_on_the_plans_branch` (680), `An_approval_that_waits_on_a_taking_in_is_withdrawn_when_the_plans_branch_was_moved_by_hand` (702), `Taking_in_withdraws_an_approval_for_a_commit_the_plans_branch_has_left` (745), `An_approval_is_withdrawn_when_its_gate_was_ticked_by_hand_and_not_landed` (769).   - `tests/Salon.Engine.Tests/LandingQueueTests.cs`: `A_mend_that_stops_for_good_withdraws_the_approval` (220, both rows: given up, and did not end in a merge), `A_commit_by_hand_during_an_approved_mend_withdraws_the_approval` (684).   - The two that set `Shown`, a choice without an answer and a Specialist's work no longer allowed: I found no test that asserts their `LandingWithdrawn`. Extend one that reaches them if there is one, or add one for each.   No new test is needed for a writer that an existing test already drives. - to fix: Older "no answer" rows are not the text the writer produces   `An_older_logs_withdrawal_is_said_in_a_plain_sentence` in `tests/Salon.Core.Tests/PlanScheduleTests.cs` (590 and 591) names the choices as `SAL-CH-4` and `SAL-CH-5`. The task says to use the text the writers produce. `Unanswered` in `src/Salon.Engine/PlanLandings.cs` (127 to 133) writes the plan's address with the step's letter and the choice's title: `A choice has no answer: TST-PL-1c (Which colour). Answer each with ...`. Use that form in both rows. The result shown does not change, as only the opening words are matched. - follow-up: page.md does not say when "Checks restarted" is left out   `docs/salon/manual/page.md` (285) says the status is headed "Checks restarted" where a landing went round again. `PlanState.RestartedUntold` now leaves that line out where the note on the withdrawn approval gives the same cause: a task merged, or the branch changed by hand. `docs/salon/styles/layout.md` says so; the manual's sentence, and the paragraph on `salon plan show` in `commands.md`, do not. A clause in each would do. | 309976 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Every way salon withdraws an approval of a landing now says the gate, when it was approved and why, in one plain sentence. The one weak case is an older log with a reason salon doesn't recognise, which says only "Salon withdrew the approval."  The line reads, for example: "Gate b was approved 2026-11-25 19:20, and that approval was withdrawn. The plan's branch was changed by hand after the approval."  - **Where it shows:** in the plan's column, the gate's column and `salon plan show`, including while the plan is still on its way back to the gate. - **Older logs:** they get a sentence too, with no commit hashes or commands in it. - **When it doesn't show:** your own send back, revert and decline leave no line. A new approval or a merged landing removes it. - **Gate ticked by hand:** that gate may never ask again, but the line stays until a new approval, a landing or a decline, as the plan's rules say.  **What I saw at 390 and at 1280 wide**, in the two new mock scenes (from the first attempt; the page code hasn't changed since): - **Gate shown again:** the line is plain text below the buttons and above the landing, in both columns. - **On the way back:** it sits above the "Checking" line in both columns, with no landing shown. - **Both widths:** it wraps cleanly, with nothing folded or cut off. I didn't look at dark mode or at a real plan.  **What the review asked for:** - **Writer tests:** tests now assert the sentence each of the seven withdrawal writers records. With deliberately wrong sentences in place, they failed at all seven, and I then restored the originals. - **Older "no answer" rows:** both now use the text the writer actually produces, and the other older-log rows follow their writers' form too. - **Manual:** `page.md` and `commands.md` now say that "Checks restarted" or "Started again: …" is left out where the new line already gives that cause.  **A file outside the step's list:** I changed `src/Salon.Core/PlanChecks.cs`, with a matching line in `PlanCheck.cs`, so the checks' "Started again: …" line doesn't repeat the new line.  **Checks:** the build passes, and the selected Core, UI and Engine tests pass (68, 132 and 130). The whole suite was not run.  I ticked `SAL-PL-118c` as built whole in the first attempt. | 81698 | 58eb6685 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: No test holds that the open page is given the note   `Same(PlanView, PlanView)` in `src/Salon.Host/FolderTaskFeed.cs` now compares `AsksAgain`, and by reading that is right. I found no test that would fail if that line were removed: an open page would then keep an old note, or miss a new one, wherever nothing else of the plan changed. The step's list of tests does not name this case, and the gap is the same for any member left out of `Same`. One test that goes over the members of `PlanView` would cover them all. | 180320 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,442 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,442 tests passed

## Tool calls

- implement attempt 1: `read_file` 37, `search_files` 38, `build` 3, `test` 8, `look` 5, `plan_step` 1
- review attempt 1: `read_file` 20, `search_files` 20, `build` 1, `look` 3, `test` 2, 1 refused
- implement attempt 2: `search_files` 16, `read_file` 13, `test` 3, `build` 1
- review attempt 2: `read_file` 18, `search_files` 7, `build` 1, `look` 4, `test` 1

## Session compressions

- implement attempt 1: 1
- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 32 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: No test holds that the open page is given the note   `Same(PlanView, PlanView)` in `src/Salon.Host/FolderTaskFeed.cs` now compares `AsksAgain`, and by reading that is right. I found no test that would fail if that line were removed: an open page would then keep an old note, or miss a new one, wherever nothing else of the plan changed. The step's list of tests does not name this case, and the gap is the same for any member left out of `Same`. One test that goes over the members of `PlanView` would cover them all."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Core.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/LandingQueueTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
