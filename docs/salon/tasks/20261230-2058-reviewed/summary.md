---
task: 20261230-2058-reviewed
address: SAL-TK-1161
workflow: reviewed
steps: SAL-PL-112a
stopped: reviewed
started: 2026-12-30T09:58:02Z
ended: 2026-12-30T13:20:01Z
branch: sal/tk-1161
base: df5c738db95fa62119edaff9c3b5d9c9d88c8308
tokens: 657572
by-model: claude-opus-5-6=206368, claude-sonnet-5-6=244836
budget: 0
---

# Task 20261230-2058-reviewed

## Task

> Two parts: make the refusal of a file clash cover the missing case, then remove the "side by side" list. Do the refusal first: it is what replaces the list.
>
> ## The refusal
>
> Start at `CheckSharedFiles` in `src/Salon.Core/PlanChoices.cs`. It pairs each step with those of lower-numbered plans, and reports on the later step. `laterChecked` is false where the later plan is approved, so a draft of a lower number is never reported. `PlanRuns.Refusals` in `src/Salon.Core/PlanRun.cs` is what an approval and the column read. It keeps only problems whose `Plan` is the plan or one that it needs, so the problem must carry the draft's address in `Plan`, and the draft's step in `Letter` and `Line`.
>
> Settled:
> - One plan approved and the other not: report on the step of the one not approved, whichever number is higher. The message names that step first, and its advice (`after ...` or a `Same file:` item) is for that step. `Others` names the approved plan.
> - The `Same file:` item that clears a clash is the one on the step reported on, as it is today for a draft of a higher number. An item on the running plan's step does not excuse the draft. The outer filter `l.Step.SameFile is null` looks at the later step only, so it needs care here.
> - Two drafts, and two steps of one plan: as now.
> - Two approved plans: refused nothing, except a step that a change adds or rewrites (`held`, from `TogetherAdded`), which is as now.
> - A held step of an approved plan against a draft: the draft is reported on, whatever the numbers. `TogetherAdded` keeps only problems of the changed plan, so the change is then not refused, and the draft is refused at its own approval.
>
> Bring the summary above `CheckSharedFiles` into line, and the paragraph on `SharedFile` in `docs/salon/concepts/SAL-CN-7-plan.md` (the one that begins "A step lists the files it changes"), which says "the higher plan number".
>
> Tests: in `tests/Salon.Core.Tests/PlanTests.cs`, copy `An_approved_plans_step_is_compared_with_and_never_refused` with its helpers `Shared`, `Listing` and `Gate`. Its last assertion, `Assert.Empty(...)` for a draft 1 beside an approved 2, is the gap itself, and becomes a problem on plan 1. The new test must fail on the code as it stands. Cover the item on the draft's step (clears) and on the running plan's step (does not), and that `PlanRuns.Refusals` for the draft holds the message. The tests beneath it on `Added` guard changes to an approved plan and should pass unaltered.
>
> ## The removal
>
> - `src/Salon.Core/PlanSideBySide.cs`: `Lines` and its private `ToDo` go. `Ended` stays in this class under this name, because `CurrentPlans`, `DraftSubjects`, `ProposalWaits`, `FolderTaskFeed` and `RoundCost` call it. The class summary describes the lines, so rewrite it for what is left. `PlanOnBranch`, in the same file, stays.
> - `src/Salon.Core/PlanView.cs`: `SideBySide` goes, and with it the `approved` parameter of `OfUnapproved` and its doc line, which only the lines used.
> - `src/Salon.Host/FolderTaskFeed.cs`: the comparison in `Same`, and the local `approved` passed to `OfUnapproved`. Keep the stamp in `RefreshUnapproved` that holds each branch's tip and `Ended`: the refusals depend on it.
> - `src/Salon.UI/Components/PlanCommands.razor`: only the "Side by side" entry of `.plan-asks`. My search of `src` found `plan-beside` nowhere but on that `dd`, so there may be no style rule to remove. Leave Territory, Budget, "Worked out" and its fold as they are: a later step of the plan rebuilds them.
> - `src/Salon.Cli/PlanCheck.cs`: `WriteSideBySide` and its calls in `Run` and `Approve`. `WriteUnread` stays, in both places. Its message now says that the plan could not be read as its branch has it, and still says where the checkout's copy is read instead, and why. In `Approve`, remove what is left unused.
>
> Tests that read the lines:
> - `tests/Salon.Core.Tests/PlanSideBySideTests.cs`: all test the lines. If you find no other test of `Ended` for a declined plan and a landed one, keep that case here as a direct test of `Ended`.
> - `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`, `The_check_and_the_approval_say_what_runs_side_by_side_...`: remove the lines, and keep the end of it, that an unread plan is named.
> - `tests/Salon.Engine.Tests/PlanApprovalTests.cs`, `A_plan_is_not_approved_while_a_plan_it_needs_cannot_be_read_from_its_branch`: asserts the old message.
> - `tests/Salon.Host.Tests/FeedTests.cs`, `A_plan_not_approved_says_what_it_may_run_beside_...`: it is also a test that the feed refreshes when a running plan's branch moves and when that plan ends. Keep that by asserting on `Refusals` instead: give both plans' steps a shared path in `Files:`, so the refusal goes once the running plan's step is ticked on its branch. `A_plan_not_approved_is_judged_by_a_needed_plan_as_its_branch_has_it`, just below, shows the form.
> - `tests/Salon.UI.Tests/PlanColumnTests.cs`: `A_plan_not_approved_shows_what_may_run_side_by_side` goes. The two assertions in the test above it that the entry is absent can go too.
>
> "Side by side" in `layout.md`, `page.md`, `Scenes.cs` and the plane's code is about layout and other things. Leave it.
>
> ## For the account
>
> A person judges this step at a gate from your account alone. Say in it, with the test that shows each, that a draft which clashes with a running plan is refused whichever number is higher, and that the list is gone from the column, from `salon plan check` and from `salon plan approve`.
>
> The wider rule may newly refuse drafts already in `docs/salon/plans`. Nobody has checked which. If you can run the built `salon plan check` against the repository, name in the account each draft that is newly refused and the running step it clashes with; if you cannot, say that it was not checked. Do not edit those plans' documents.
>
> The step's line, as the user approved it: **File clash refused; side by side goes.** In `PlanChoices.CheckSharedFiles` (`src/Salon.Core/PlanChoices.cs`), a clash between a step of a plan not approved and a step of an approved plan is reported on the unapproved one, whatever the numbers of the two. Two approved plans are still refused nothing. `PlanSideBySide.Lines` is removed, keeping `Ended`, with `PlanView.SideBySide`, its comparison in `src/Salon.Host/FolderTaskFeed.cs`, the "Side by side" entry and `.plan-beside` style of `PlanCommands.razor`, and `WriteSideBySide` in `src/Salon.Cli/PlanCheck.cs`; the message there about an unread plan stops naming "side by side". The step changes the description of `SharedFile` in `docs/salon/concepts/SAL-CN-7-plan.md`. In `tests/Salon.Core.Tests/PlanTests.cs`, `An_approved_plans_step_is_compared_with_and_never_refused` asserts the gap: its name stays true, and a new test catches a draft that is approved beside a running plan of a higher number with a path they share and no `Same file:` item. The tests of the lines are removed.
>
> This is step SAL-PL-112a of the plan in docs/salon/plans/SAL-PL-112-plan-column-shows-each-fact-once.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-112a is built whole and ticked. The build and the tests I selected passed.  **A draft that clashes with a running plan is now refused, whichever number is higher** - **Draft with the lower number:** shown by the new test `A_plan_not_approved_is_refused_for_a_file_a_running_plan_of_a_higher_number_lists`.     - The problem is on the draft's step, and its advice is `after SAL-PL-2a`.     - `PlanRuns.Refusals` for the draft holds the message.     - A `Same file:` item on the draft's step clears it. One on the running plan's step does not. - **Draft with the higher number:** shown by the first assertions of `An_approved_plans_step_is_compared_with_and_never_refused`. I changed its last assertion: a draft numbered below the approved plan is now refused. - **Changes to approved plans:** as settled, such a change is no longer refused for a clash with a draft. The draft is refused at its own approval. Shown by `A_change_to_an_approved_plan_is_not_refused_for_a_file_a_plan_not_approved_lists`.  I brought the summary above `CheckSharedFiles` and the `SharedFile` paragraph in SAL-CN-7 into line.  **The "side by side" list is gone**  No test asserts that it is absent, since the project's rules bar tests that removed things are gone. The code that built and showed it is deleted. - **The column:** a look at an unapproved plan in the made-up world shows Territory and Budget, with no list. `A_plan_not_approved_is_approved_with_its_documents_budget_or_another` still passes for that column. - **`salon plan check` and `salon plan approve`:** `The_check_and_the_approval_name_a_running_plan_they_cannot_read_from_its_branch` runs both. A plan that cannot be read from its branch is still named, with a new message that no longer mentions the list.  `PlanSideBySide.Ended` is kept and now has its own direct test. In the feed test, the shared file is listed only on the running plan's branch, not also on main. That way the test does not depend on the declined-plan problem below.  **Not checked** - **Existing drafts:** I did not check which drafts in `docs/salon/plans` are now newly refused. I could not run `salon plan check` here, and no plan counts as approved in this worktree. Running it in the main checkout with this build would name each one and the running step it clashes with. I edited no plan document beyond the tick. - **Old code:** I did not run the new refusal test against it. From reading the old code, it would fail, because the lower-numbered draft got no problem. - **Tests:** I ran selected classes without the process, slow, live or flaky tiers.  **Follow-up**  A declined plan that had been approved can still cause drafts to be refused, now including lower-numbered ones. The advice would be to add `after` a step that will never run. I found this by reading the code. Leaving finished plans (`Ended`) out of the comparison would fix it, but that goes beyond what this step settles. | 213271 | 2a2c1716 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Unread-plan message denies reading the checkout's copy   `WriteUnread` in `src/Salon.Cli/PlanCheck.cs` now prints `TST-PL-2 could not be read as its branch has it, and read as the checkout has it: <why>`. The suffix `, and read as the checkout has it` was written for the old opening, `is left out of what runs side by side`, where it carried on from `is`. After `could not be read` it carries on from `could not be`, so the sentence says that the plan could be read neither from its branch nor from the checkout. That is the opposite of what happens. The task asked that the message still say where the checkout's copy is read instead, and the person sees it in `salon plan check` and `salon plan approve`. Give the suffix its own verb, such as `, and is read as the checkout has it instead`, and change the assertion in `A_plan_is_not_approved_while_a_plan_it_needs_cannot_be_read_from_its_branch` (`tests/Salon.Engine.Tests/PlanApprovalTests.cs`, line 214), which holds the present words. - unverified: Which existing drafts are newly refused   Neither the author nor I could run `salon plan check`, and the worktree has no plan logs, so no plan counts as approved here. The person is to run this build's `salon plan check` in the main checkout and compare its output with that of the installed build. Each new line of the form `SAL-PL-<n>: Step SAL-PL-<n><x> on line … and step SAL-PL-<m><y> both list …`, with n lower than m, is a draft newly refused, and names the running step it clashes with. Where there is no such line, no draft is newly refused. - follow-up: A plan declined after approval still refuses drafts   I confirmed by reading what the author reports. `CurrentPlans.Read` marks the checkout's copy of an ended plan `Approved = true` and goes on, while `Declined` comes only from the document's folder. `PlanDeclines` moves only a never-approved plan to `declined/`. So the unticked steps of a plan declined after its approval still count in `CheckSharedFiles`, though SAL-CN-7 says that declined plans are not compared. This was so before for drafts of a higher number, and now holds for lower ones too. The refusal advises `after` a step that will never run. Setting `Declined` from the plan's state in `CurrentPlans.Read` may mend it, once its other readers are checked. - follow-up: plan.md still puts `Same file:` on the later step   `src/Salon.Core/Texts/plan.md`, line 91, tells a planner: "Where they may share the file without an order, give the later step an indented item such as `- Same file: …`". For a draft of a lower number beside a running plan, the item must now stand on the draft's step, and one on the running plan's step does not count. The refusal tells the planner so, but only after the check has failed. The text should say that against an approved plan the item goes on the step of the plan being written. In `owner-tool-propose-change.md`, line 12, and in the summary of `Plans.TogetherAdded`, a changed step is said to be refused for a file that any other step lists. That is no longer so where the other step is a draft's. | 238408 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-112a is built whole and ticked. The build passed, and the selected tests pass after one fix.  **A draft that clashes with a running plan is now refused, whichever number is higher** - **Draft with the lower number:** `A_plan_not_approved_is_refused_for_a_file_a_running_plan_of_a_higher_number_lists` shows it.     - The problem is on the draft's step, its advice is `after SAL-PL-2a`, and `PlanRuns.Refusals` for the draft holds the message.     - A `Same file:` item on the draft's step clears it. One on the running plan's step does not. - **Draft with the higher number:** the first assertions of `An_approved_plans_step_is_compared_with_and_never_refused` show it. I changed its last assertion, so a draft numbered below the approved plan is now refused too. - **Changes to approved plans:** as settled, such a change is no longer refused for a clash with a draft. The draft is refused at its own approval. `A_change_to_an_approved_plan_is_not_refused_for_a_file_a_plan_not_approved_lists` shows it.  **The "side by side" list is gone**  The code that built and showed it is deleted. No test asserts its absence, because the project's rules bar that. - **The column:** a look at an unapproved plan in the made-up world shows Territory and Budget, with no list. The column test `A_plan_not_approved_is_approved_with_its_documents_budget_or_another` passes. - **`salon plan check` and `salon plan approve`:** `The_check_and_the_approval_name_a_running_plan_they_cannot_read_from_its_branch` runs both.  **Since the review** - **Unread-plan message:** it now reads `... could not be read as its branch has it, and is read as the checkout has it instead: <why>`. The test's assertion matches. - **Outdated wording:** I also corrected three places my change had made wrong. These are the summary of `Plans.TogetherAdded` and the two files below.  **Files outside the plan's list** - `src/Salon.Core/Texts/plan.md`: it told planners to put `Same file:` on the later step. It now adds that against an approved plan's step, the item goes on their own step. - `src/Salon.Core/Texts/owner-tool-propose-change.md`: it told a plan's owner that a clash with any step is refused. It now says an approved plan's step.  **Other changes** - I brought the summary above `CheckSharedFiles` and the `SharedFile` paragraph in SAL-CN-7 into line. - `PlanSideBySide.Ended` is kept and now has its own direct test. - In the feed test, the shared file is listed only on the running plan's branch, so the test does not depend on the problem under Follow-up.  **Not checked** - **Existing drafts:** I did not check which drafts in `docs/salon/plans` are now newly refused. I could not run `salon plan check` here, and no plan counts as approved in this worktree. Running this build's check in the main checkout and comparing it with the installed build's output would show them. I edited no plan document beyond the tick. - **Old code:** I did not run the new refusal test against it. From reading the code, it would fail there. - **Tests:** I ran selected classes, without the process, slow, live or flaky tiers.  **Follow-up**  A plan declined after approval can still cause drafts to be refused, now including lower-numbered ones. The advice would be to add `after` a step that will never run. Marking such a plan `Declined` in `CurrentPlans.Read` may fix it, once its other readers are checked. That goes beyond this step, so I left it. | 31565 | 819d7727 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Which existing drafts are newly refused   Neither the author nor I could run `salon plan check`, and no plan counts as approved in the worktree. The person is to run this build's `salon plan check` in the main checkout and compare its output with that of the installed build. Each new line of the form `SAL-PL-<n>: Step SAL-PL-<n><x> on line … and step SAL-PL-<m><y> both list …`, with n lower than m, is a draft newly refused, and names the running step it clashes with. Where there is no such line, no draft is newly refused. - follow-up: A plan declined after approval still refuses drafts   `CurrentPlans.Read` (`src/Salon.Engine/CurrentPlans.cs`) marks the checkout's copy of an ended plan `Approved = true`, while `Declined` comes only from the document's folder (line 141). So the open steps of a plan declined after its approval are still compared in `CheckSharedFiles`, though SAL-CN-7 says that declined plans are not. This was so before for drafts of a higher number, and now holds for lower ones too. The refusal advises `after` a step that will never run. The new feed test lists the shared file on the plan's branch alone, so it does not show this. Setting `Declined` from the plan's state may mend it, once the other readers of `Declined` are checked. - follow-up: A running plan that waits on a clashing draft   `PlanRuns.Refusals` also keeps the problems of every plan that the judged plan needs, and `PlanChanges` and `GateShowing` call it for a change to an approved plan. Where a running plan waits on a draft of a lower number, and that draft shares a file with a running step, any change to the running plan is now refused until the draft is mended. This already held for drafts of a higher number, and follows the rule in the code that a plan waiting on a refused one could never finish. But the new sentence in SAL-CN-7, "the change is not refused for it, and that plan's approval is", has this exception and does not say so. I found this by reading; no test covers it. | 174328 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,802 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,802 tests passed

## Tool calls

- implement attempt 1: `read_file` 21, `search_files` 23, `delete` 1, `move` 1, `build` 3, `list_files` 2, `test` 1, `look` 5, `plan_step` 1
- review attempt 1: `read_file` 12, `search_files` 16, `build` 1, `test` 1
- implement attempt 2: `search_files` 4, `read_file` 5, `build` 2, `test` 2
- review attempt 2: `read_file` 6, `search_files` 11, `test` 4

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 1 h 1 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Which existing drafts are newly refused   Neither the author nor I could run `salon plan check`, and no plan counts as approved in the worktree. The person is to run this build's `salon plan check` in the main checkout and compare its output with that of the installed build. Each new line of the form `SAL-PL-<n>: Step SAL-PL-<n><x> on line … and step SAL-PL-<m><y> both list …`, with n lower than m, is a draft newly refused, and names the running step it clashes with. Where there is no such line, no draft is newly refused. - follow-up: A plan declined after approval still refuses drafts   `CurrentPlans.Read` (`src/Salon.Engine/CurrentPlans.cs`) marks the checkout's copy of an ended plan `Approved = true`, while `Declined` comes only from the document's folder (line 141). So the open steps of a plan declined after its approval are still compared in `CheckSharedFiles`, though SAL-CN-7 says that declined plans are not. This was so before for drafts of a higher number, and now holds for lower ones too. The refusal advises `after` a step that will never run. The new feed test lists the shared file on the plan's branch alone, so it does not show this. Setting `Declined` from the plan's state may mend it, once the other readers of `Declined` are checked. - follow-up: A running plan that waits on a clashing draft   `PlanRuns.Refusals` also keeps the problems of every plan that the judged plan needs, and `PlanChanges` and `GateShowing` call it for a change to an approved plan. Where a running plan waits on a draft of a lower number, and that draft shares a file with a running step, any change to the running plan is now refused until the draft is mended. This already held for drafts of a higher number, and follows the rule in the code that a plan waiting on a refused one could never finish. But the new sentence in SAL-CN-7, "the change is not refused for it, and that plan's approval is", has this exception and does not say so. I found this by reading; no test covers it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanChoices.cs`
- `src/Salon.Core/PlanSideBySide.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Core.Tests/PlanSideBySideEndedTmp.cs`
- `tests/Salon.Core.Tests/PlanTests.cs`
- `tests/Salon.Engine.Tests/PlanApprovalTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
