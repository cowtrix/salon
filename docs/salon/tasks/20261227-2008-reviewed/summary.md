---
task: 20261227-2008-reviewed
address: SAL-TK-1039
workflow: reviewed
steps: SAL-PL-97a
stopped: reviewed
started: 2026-12-27T09:09:00Z
ended: 2026-12-27T09:21:49Z
branch: sal/tk-1039
base: a5987fcc1f7aad5e55dcb5bd9ac0226dc2f33407
tokens: 196016
by-model: claude-opus-5-6=52854, claude-sonnet-5-6=90308
budget: 0
---

# Task 20261227-2008-reviewed

## Task

> This step only provides data. SAL-PL-97b draws it later as items in the conversation with the plan's owner, so nothing on the page changes now.
>
> Start here:
> - `src/Salon.Core/PlanRun.cs`, `PlanState.Apply`: the cases `ChangeProposed`, `ChangeApproved`, `ChangeRejected` and `ChangeWithdrawn` (the last goes through `TookBack`). They are where each outcome is known, with the event's `At`. `ChangeProposed` sets `Change`, whose `Replaces` holds the number of the change that still waited: that is the replacement case.
> - `PlanRun.cs`, the records `PlanChange`, `ChangeDecision` and `ChangeWithdrawal`: what the state keeps today. `PlanChange` already has `Ask` and has no time. `Decided` and `Withdrawn` have neither time nor ask, and a replaced change is kept nowhere once the next one is decided or taken back. So the history has to be kept by the fold.
> - `src/Salon.Core/PlanView.cs`, the record `PlanChangeView` and the lines of `PlanView.Of` that set `TakenBack` and `Change`: the new list takes the same `!declined && !landed` condition.
> - `src/Salon.Host/FolderTaskFeed.cs`, the private method `Same(PlanView, PlanView)`: it compares the waiting change by number and refusals only. A list in a record compares by reference, so compare the new list by its items, as the method does for `PassedUnchanged`.
>
> Settled:
> - The events and the log's JSON stay as written. Everything needed is in them already. `Ask` is 0 where a change came from no ask, and stays 0 in the view.
> - The time of a replaced change's outcome is the time the later change was put.
> - The list holds past changes only: the waiting one is in `PlanView.Change` and not in the list.
> - Existing code builds `PlanChange` and `PlanChangeView` by their positional parameters (`Scenes.cs`, `PlanColumnTests.cs`, `PairedPageTests.cs`, `PlanViewTests.cs`). Add the new values as `init` properties, as `Budget` and `Ask` are, so that those callers stand.
> - `ChangeDecision`, `ChangeWithdrawal`, `Decided` and `Withdrawn` have other readers. Do not change what they hold or how they compare.
> - `PlanView.TakenBack`, its place in `Same`, and the column that draws it stay for now.
>
> Tests, in `tests/Salon.Core.Tests/PlanViewTests.cs`: copy `A_change_its_owner_took_back_is_shown_until_another_change_is_put`, which folds events through the fixture `Approved(Text, then)`. Give the events distinct `At` values, so that the time a change was put and the time of its outcome cannot be mistaken for each other. For the finished plan, `Only_a_failed_steps_escalation_is_open_on_a_plan_that_has_landed_and_none_on_a_declined_one` shows the `LandingMerged` and `PlanDeclined` events to add. Cover both a landed and a declined plan. Worth a case of its own: change 1 replaced by 2, then 2 taken back or decided, with both still in the list and 1 naming 2.
>
> It is done when a view made from such a log lists each past change with its number, time put, ask, outcome and time of outcome, the waiting change has its time and ask, and the tests above pass.
>
> In your account, name the new members and their types: the next step's brief is written from them.
>
> The step's line, as the user approved it: **Read a plan's past changes from its log.** `PlanView` gains the list of a plan's past changes, and the waiting change gains its time and its ask, so that a conversation can show each change. `Salon.Core` defines the list from the events the plan's log already holds: the number, the time the change was put, the owner's ask, the outcome (approved, declined with the reason, taken back with the owner's reason, or replaced by a later number) and the time of the outcome. A new `ChangeProposed` while a change waits replaces the waiting one. A declined or landed plan has an empty list. `PlanView.TakenBack` stays until `SAL-PL-97b` stops reading it, and `PlanState.TakenBack` stays as it is. The method `Same` in `FolderTaskFeed.cs` compares the new list and the waiting change's time and ask, so that a page is told when the history moves. Tests copy the change cases in `tests/Salon.Core.Tests/PlanViewTests.cs` and cover each outcome, a replacement and a finished plan.
>
> This is step SAL-PL-97a of the plan in docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A view made from a plan's log now lists its past changes, and the waiting change carries its time and ask. I ticked `SAL-PL-97a`. Nothing on the page looks different yet.  **New members, for the `SAL-PL-97b` brief** (all in `Salon.Core`):  - `enum ChangeOutcomeKind`: `Approved`, `Declined`, `TakenBack`, `Replaced`. - `record PastChange(int Number, DateTimeOffset Put, long Ask, ChangeOutcomeKind Outcome, DateTimeOffset Ended)`, with two more `init` properties:   - `string Reason`: the person's reason for declining, or the owner's for taking it back; empty otherwise.   - `int? ReplacedBy`: the number of the change that replaced it; null otherwise. - `PlanView.PastChanges` (`IReadOnlyList<PastChange>`): in the order the changes ended. It does not include the waiting change, and is empty for a declined or landed plan. - `PlanState.PastChanges` (same type): kept by the fold, including for ended plans. - `PlanChangeView.Put` (`DateTimeOffset`) and `PlanChangeView.Ask` (`long`, 0 where it came from no ask). - `PlanChange.Put` (`DateTimeOffset`).  A past change keeps no `Why` or `Difference`. The plan shows a decided change as a single line, so the step didn't ask for them.  `Same` in `FolderTaskFeed.cs` now also compares the past changes and the waiting change's time and ask. The events and the log's JSON are unchanged, as are `Decided`, `Withdrawn` and both `TakenBack` members. I changed no files beyond the four the plan lists, and added no packages or references.  **Checks:** the build passed, and the selected tests passed, including three new ones in `PlanViewTests.cs`. I ran only first-tier tests. There is no separate test for the new comparisons in `Same`. | 90308 | 51314f18 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds the new comparisons in FolderTaskFeed.Same   src/Salon.Host/FolderTaskFeed.cs:1057 is right by reading, but no test fails if the line is lost: tests/Salon.Host.Tests never names ChangeProposed, ChangeRejected or PastChanges. The line matters alone where a change is put and declined between two reads of the feed: Change is null and TakenBack is unchanged on both sides, so little but PastChanges may tell the page. The task placed its tests in PlanViewTests.cs, so this is not held against the step. SAL-PL-97b draws the list and adds Host tests; one there could put and decline a change between two reads and expect the feed to report a change. | 105708 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,930 tests passed

## Tool calls

- implement attempt 1: `search_files` 9, `read_file` 9, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 6, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: No test holds the new comparisons in FolderTaskFeed.Same   src/Salon.Host/FolderTaskFeed.cs:1057 is right by reading, but no test fails if the line is lost: tests/Salon.Host.Tests never names ChangeProposed, ChangeRejected or PastChanges. The line matters alone where a change is put and declined between two reads of the feed: Change is null and TakenBack is unchanged on both sides, so little but PastChanges may tell the page. The task placed its tests in PlanViewTests.cs, so this is not held against the step. SAL-PL-97b draws the list and adds Host tests; one there could put and decline a change between two reads and expect the feed to report a change."

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
