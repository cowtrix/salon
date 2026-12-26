---
task: 20261227-0229-reviewed
address: SAL-TK-972
workflow: reviewed
stopped: gate
started: 2026-12-26T15:29:42Z
ended: 2026-12-26T15:55:08Z
branch: sal/tk-972
base: 694f45657a737fd418b79f46ea791e886a63a8bf
tokens: 290907
by-model: claude-opus-5-6=91204, claude-sonnet-5-6=108499
budget: 0
---

# Task 20261227-0229-reviewed

## Task

> WHAT IS WRONG
> A plan's owner asks for a change to its plan, and the runner puts it to the user in two writes: `ChangeProposed` in the plan's log, then `OwnerAskSettled` in the owner's conversation (`DoAsync` in `src/Salon.Host/PlanRunner.cs`, `Propose` and `Settled` in `src/Salon.Engine/OwnerNews.cs`). If the server stops between the two, the ask is still open at the next start and the same change is put again under the next number. It takes the place of the one that waits. Where the user has already declined or approved the first, they are asked about it a second time.
>
> This was found by reading; nothing was run. Show it with a failing test first.
>
> WHAT IS THERE
> - `PlanChanges.Propose` in `src/Salon.Engine/PlanChanges.cs` looks under the log's lock only at whether the ask is still open (`asked`). It does not look at whether the ask was put already.
> - `PlanState.LastAsk` holds the number of the last ask that was put. `PlanChanges.Withdraw` in the same file already compares an open ask with it.
> - `ChangeProposed` records both `Change` and `Ask`, so the log says which change an ask became, also once that change is decided, taken back or replaced.
>
> WHAT IS WANTED
> 1. An ask that the plan's log already holds as put is not put again, whatever became of its change. This is decided under the log's lock.
> 2. Only the settling is left to do. The owner is told that it was done, with the number the change has in the log, in the words it is told today.
> 3. A new ask with the same lines is still a new change.
> 4. A change that came from no ask (`ask` is 0) goes on as now.
>
> Mend it in `PlanChanges.cs`, and in `OwnerNews.cs` only where that is needed. `PlanRunner.cs` needs no change.
>
> TESTS, in `tests/Salon.Engine.Tests/PlanChangeTests.cs`. Copy `A_change_taken_back_between_the_put_and_the_settling_is_taken_back_from_the_plans_log`, which already stands between the two writes:
> - `Propose` for one ask twice with no settling between: one `ChangeProposed` in the log, and the second answer names the same change. Settled after it, the ask is closed and the owner is told the change is put to the user.
> - The same where the user declined the change between the two: nothing waits on the user again.
> - The owner then asks for the same lines anew: a second change is put.
>
> DONE when these tests pass with the repository's checks.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: An owner's ask that the plan's log already holds as put is no longer put again, so the user isn't asked a second time about a change they approved or declined.  **Failing first:** I wrote the new test in `PlanChangeTests.cs` before the fix. Both rows (change still waiting, change declined) failed: the same ask came back as "It is change 2." instead of change 1.  **Fix:** it is all in `PlanChanges.Propose` (`src/Salon.Engine/PlanChanges.cs`). Under the log's lock, it first looks for a `ChangeProposed` that records this ask. If there is one, it writes nothing and returns that change, so the owner is told its number in the usual words. A change with no ask (`ask` 0) behaves as before. `OwnerNews.cs` and `PlanRunner.cs` are unchanged.  **Tests:** - The new test covers one ask put twice, with and without the user declining in between. It then checks that the same lines asked anew become change 2. - `PlanRequestTests` had a test expecting the old behaviour, where a second put of one ask made change 2. I removed that second half and renamed it `A_change_is_recorded_as_the_answer`. `PlanRequestOutcomeTests` already covers a request moving to a later change. - The plan change, runner, request, request outcome and owner room tests I selected passed (86 in all). I did not run the whole first tier; the `check` step does that.  **One limit, found by reading and not reproduced:** ask numbers come from the owner's conversation in salon's data folder, while the plan's log is in the repository. If that conversation ever started over, a new ask could reuse an old number and be answered with the old change instead of being put. Other code already relies on these numbers only rising, and I put this in the report as a follow-up. | 108499 | 31102047 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A restarted owner conversation reuses ask numbers   `PlanChanges.Propose` now takes an ask as put wherever the plan's log holds a `ChangeProposed` with the same `Ask`. That number is the ask's `Seq` in the owner's conversation, which is in salon's data folder under the repository's key, while the plan's log is in the repository. If the conversation starts from nothing while the plan still runs (data folder lost, or the repository listed under another key), a new ask can get a number the log already holds. It would then not be put, and the owner would be told the old change's number. Before this change such an ask was put.      I found this by reading; nothing was run. No code I found in `src` deletes or moves an owner's conversation, and the task asked for this comparison. `PlanChanges.Withdraw` and `OwnerRoom.Propose` already compare ask numbers with `LastAsk` on the same assumption. A mend would tie the ask to its conversation, for example by an identity recorded with it. | 182408 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,517 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 11, `test` 3
- review attempt 1: `read_file` 10, `search_files` 8, `test` 1

## Friction

- waited: 13 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A restarted owner conversation reuses ask numbers   `PlanChanges.Propose` now takes an ask as put wherever the plan's log holds a `ChangeProposed` with the same `Ask`. That number is the ask's `Seq` in the owner's conversation, which is in salon's data folder under the repository's key, while the plan's log is in the repository. If the conversation starts from nothing while the plan still runs (data folder lost, or the repository listed under another key), a new ask can get a number the log already holds. It would then not be put, and the owner would be told the old change's number. Before this change such an ask was put.      I found this by reading; nothing was run. No code I found in `src` deletes or moves an owner's conversation, and the task asked for this comparison. `PlanChanges.Withdraw` and `OwnerRoom.Propose` already compare ask numbers with `LastAsk` on the same assumption. A mend would tie the ask to its conversation, for example by an identity recorded with it."

## Files reported changed

- `src/Salon.Engine/PlanChanges.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanRequestTests.cs`
