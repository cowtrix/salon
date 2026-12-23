---
task: 20261223-0252-reviewed
address: SAL-TK-691
workflow: reviewed
steps: SAL-PL-67a
stopped: reviewed
started: 2026-12-22T15:52:10Z
ended: 2026-12-22T16:04:00Z
branch: sal/tk-691
base: 076b09185245d8a72290c5a592a32f90fb48fe0d
tokens: 160280
by-model: claude-opus-5-5=47826, claude-sonnet-5-5=64628
budget: 0
---

# Task 20261223-0252-reviewed

## Task

> Have the machine's queue order its waiters by one rule, and use that same order in every place that reads the queue. Today the waiters are taken in the order they asked.
>
> The rule (from "The author's choices" in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md):
> - Each waiter gets a key: `At + min(4 × TakesMs, 10 minutes)`. A waiter with no `TakesMs` gets `At + 10 minutes`.
> - Waiters are taken by key, lowest first. Ties go in the order asked: by `At`, then by position in the file.
> - A key never changes, so nothing waits for ever.
> - The first waiter in this order that does not fit still holds everyone behind it. Do not let a small claim pass a large one that does not fit. Leave the logic of `ResourceBudget.Admitted` (both overloads, `src/Salon.Core/ResourceBudget.cs`) as it is. It is to be given the waiters already in the new order.
>
> Where:
> - New file `src/Salon.Core/QueueOrder.cs`. It is a pure, static ordering over (asked at, expected time). Salon.Core cannot see the Engine's `QueueEntry`, so take a selector or a small record. It should also give the constants: the factor 4 and the 10-minute cap.
> - `src/Salon.Engine/ResourceQueue.cs`:
>   - `ClaimAsync`: inside `Change`, sort `state.Waiters` with QueueOrder before calling `Budget.Admitted`. `place` must then be the waiter's index in the ordered list. That index is used for the `QueuePlace` it reports, for `Until`, and for removal.
>   - `Until`: hand `QueueForecast.Until` the waiters in the same order. Change both the `byBudget` check and the `WaitingClaim` list.
>   - `Read()`: return the waiters in the order they will start. `src/Salon.Host/MachineFeed.cs` builds the page's list from `state.Waiters`, so the page's list will then follow without a change there. Check that it does.
> - The queue's file keeps its form. Waiters may still be written in the order asked, and the order is worked out by whoever reads the file. An older build that still drives a task takes waiters in the order asked. Each grant is still made under the lock and against the budget, so the two builds can run side by side. Change no field of `QueueEntry` or the file's document.
> - `src/Salon.Core/QueueForecast.cs`: it plays the line forward in the order given. Make sure its callers give it the ordered line. Its summary should say that the order is QueueOrder's.
> - Rewrite the summaries that say "Strictly first in, first out":
>   - the class summary of `ResourceQueue`
>   - the `ResourceQueueState` summary ("in the order they asked")
>   - the `Admitted` summary in `ResourceBudget.cs`
>   The new wording says the queue is ordered by QueueOrder and the first in that order that does not fit holds the rest.
>
> Tests, first tier:
> - In `tests/Salon.Core.Tests/` (a QueueOrder test file, plus forecast cases where useful):
>   - a short command starts before a long one that asked a minute earlier
>   - a short command that asked ten minutes after a long one starts after the long one
>   - a command never measured is passed for no longer than ten minutes. A command asking more than ten minutes after it comes behind it, however short.
>   - the first in the order that does not fit holds the rest
> - In `tests/Salon.Engine.Tests/ResourceQueueTests.cs`, through the real `ResourceQueue` with a fake `TimeProvider`:
>   - a short claim that asked later is granted before a long one that asked earlier
>   - a large first-in-order claim that does not fit keeps a smaller later one waiting
>   - the place a waiter is told, and `Read().Waiters`, agree with the grant order
>
> Docs:
> - Update `docs/salon/concepts/SAL-CN-6-claim.md`.
> - Update the section "Sharing the machine" in `docs/salon/manual/architecture.md`.
> - Both state the rule (four times the expected time, at most ten minutes, ten minutes when not measured) and that the first in order still holds the rest.
>
> Done when the queue grants, reports places, forecasts and lists in the one order, and the tests above pass. Change nothing outside the step's line. That means no record of what a wait was for, and no change to the reserve of memory.
>
> The step's line, as the user approved it: **Short commands first in the queue.** A new `src/Salon.Core/QueueOrder.cs` orders waiters by the rule under "The author's choices", from when each asked and how long its command is expected to run, with ties in the order asked. `ResourceQueue.ClaimAsync`, `ResourceQueue.Read` and `QueueForecast` use the one order, so that the place an agent is told, the time it is told and the page's list agree with who starts next. The summaries in `ResourceQueue.cs` and `ResourceBudget.cs` no longer say first in, first out of the whole queue. Tests in the first tier, in `tests/Salon.Core.Tests/` and `tests/Salon.Engine.Tests/ResourceQueueTests.cs`: a short command starts before a long one that asked a minute earlier; a short command that asked ten minutes after a long one starts after the long one; a command never measured is not passed for longer than ten minutes; the first in the order that does not fit holds the rest. Updates `docs/salon/concepts/SAL-CN-6-claim.md` and "Sharing the machine" in `docs/salon/manual/architecture.md`.
>
> This is step SAL-PL-67a of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The queue now takes waiters by one rule, and every reader of the queue uses the same order. The build passes. I ran the Core and Engine queue tests, `ArchitectureTests` and `TextRulesTests`, and they pass. I did not run the whole first-tier suite.  - **The rule:** the new `src/Salon.Core/QueueOrder.cs` gives each waiter the key `At + min(4 × TakesMs, 10 minutes)`, with 10 minutes when `TakesMs` is missing. It sorts lowest key first, then by `At`, then by position in the file. The factor 4 and the cap are public constants. - **Granting and places:** `ResourceQueue.ClaimAsync` sorts the waiters before calling `Budget.Admitted`. The place it reports and the removal both come from that sorted list. The removal is by id, so the file keeps its asked order and `QueueEntry` and the file's document are unchanged. - **Forecast and list:** `Until` gives `QueueForecast.Until` the same ordered list, for both the `byBudget` check and the `WaitingClaim` list. `Read()` returns the waiters in start order. `MachineFeed.cs:171` builds the page's list from `state.Waiters`, so it follows without a change there. - **Unchanged:** `ResourceBudget.Admitted` is untouched except its summary. - **Summaries and docs:** I rewrote the summaries in `ResourceQueue.cs`, `ResourceBudget.cs` and `QueueForecast.cs`. `SAL-CN-6-claim.md` and "Sharing the machine" in `architecture.md` now state the rule and that the first in order that does not fit still holds the rest. - **Tests:** the four Core cases are in the new `QueueOrderTests.cs`. Three more are in `QueueOrderTests`: a very long command is capped like an unmeasured one, ties go in the order asked, and the same cap applies to a measured long command. The "does not fit holds the rest" case is run against the real `Admitted`. - **Engine tests:** in the fake-clock `QueueEstimateTests` I added one test that a short claim asked later is granted first, with the places told and `Read()` agreeing. I added another that a large first-in-order claim keeps a smaller later one waiting. - **Plan:** `SAL-PL-67a` is ticked.  Because the file keeps its asked order, an older build still drives by asked order while this build drives by key. That is the side-by-side case the task described, and no test covers it.  I added no package or project reference. | 64628 | 249ed38c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Stale comment: a re-added waiter no longer asks from back   src/Salon.Engine/ResourceQueue.cs:146 still says a waiter not found in the line "asks from the back". The entry keeps the `At` it was made with, so a waiter dropped and added again goes back to its key's place in the order, not to the back. Only its position in the file, which breaks ties, is now last. The comment should say that. - follow-up: Unwrapped lines in the Admitted summary and SAL-CN-6   The new `Admitted` summary line in src/Salon.Core/ResourceBudget.cs runs to about 160 characters, where its neighbours wrap at about 120. In docs/salon/concepts/SAL-CN-6-claim.md the line ending "follow this order. The claim is measured, on Windows: the largest" is not wrapped like the rest of the paragraph. This is cosmetic only. - unverified: Old and new builds side by side not exercised   The file still lists waiters in the order asked, and removal is by id, so an older build reads the same file and drives by order asked. Each grant is still made under the lock and against the budget. I checked this by reading the code. No test runs the two orders against one file, and the task asked for none. | 95652 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,680 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 5, `list_files` 1, `build` 1, `test` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 5, `search_files` 3, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Stale comment: a re-added waiter no longer asks from back   src/Salon.Engine/ResourceQueue.cs:146 still says a waiter not found in the line "asks from the back". The entry keeps the `At` it was made with, so a waiter dropped and added again goes back to its key's place in the order, not to the back. Only its position in the file, which breaks ties, is now last. The comment should say that. - follow-up: Unwrapped lines in the Admitted summary and SAL-CN-6   The new `Admitted` summary line in src/Salon.Core/ResourceBudget.cs runs to about 160 characters, where its neighbours wrap at about 120. In docs/salon/concepts/SAL-CN-6-claim.md the line ending "follow this order. The claim is measured, on Windows: the largest" is not wrapped like the rest of the paragraph. This is cosmetic only. - unverified: Old and new builds side by side not exercised   The file still lists waiters in the order asked, and removal is by id, so an older build reads the same file and drives by order asked. Each grant is still made under the lock and against the budget. I checked this by reading the code. No test runs the two orders against one file, and the task asked for none."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/manual/architecture.md`
- `src/Salon.Core/QueueForecast.cs`
- `src/Salon.Core/QueueOrder.cs`
- `src/Salon.Core/ResourceBudget.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `tests/Salon.Core.Tests/QueueOrderTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
