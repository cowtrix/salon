---
task: 20261215-1018-reviewed-2
address: SAL-TK-406
workflow: reviewed
steps: SAL-PL-31c
stopped: reviewed
started: 2026-12-14T23:18:44Z
ended: 2026-12-14T23:26:43Z
branch: sal/tk-406
base: a6ff6ed008fce8599e45362eca7cd4d2709fc587
tokens: 221266
by-model: claude-opus-5-5=65854, claude-sonnet-5-5=89558
budget: 0
---

# Task 20261215-1018-reviewed-2

## Task

> **Why.** A call that still waits in the machine's queue is told "Its turn is likely in under a minute" (`StillWaiting` in `src/Salon.Engine/StepTools.cs`), and can be told so again and again. The queue's estimate is to be true, or not given where it cannot be told. This was found by reading the code and has not been reproduced, so reproduce both cases in tests.
>
> **The two cases.**
>
> 1. `ResourceQueue.Until` (`src/Salon.Engine/ResourceQueue.cs`) gives a held claim that has outrun its expected time a time left of zero. Its time left is unknown (null), not zero. `QueueForecast.Until` already gives no estimate where a held claim's time is unknown.
> 2. `QueueForecast.Until` (`src/Salon.Core/QueueForecast.cs`) looks only at the budget, while the queue also admits by the machine's free memory (`Budget.Admitted(..., _readings?.Memory())`). Where the forecast would admit the waiter now and the queue does not admit it because of free memory, there is no estimate.
>
> `StillWaiting` already says nothing of the turn where there is no estimate, so it should need no change. An estimate that is truly under a minute stays. `QueueForecastTests` expects zero from the pure forecast in some cases; keep what the forecast itself says where that is right.
>
> **Docs.** Section 11 of `docs/salon/design.md` ("Sharing the machine") and `docs/salon/concepts/SAL-CN-6-claim.md` say when no time is given.
>
> **Done when** tests catch both cases, each of which answers "under a minute" today. `tests/Salon.Core.Tests/QueueForecastTests.cs` and `tests/Salon.Engine.Tests/ResourceQueueTests.cs` are the places to start. Leave `ResourceQueue.LongestWait` and the step's time limit alone; a later step of this plan (SAL-PL-31d) changes them. Change nothing outside `src/**`, `tests/**`, `docs/salon/design.md`, `docs/salon/concepts/**` and `docs/salon/manual/**`.
>
> The step's line, as the user approved it: **The queue's estimate is true or absent.** In `ResourceQueue.cs` and `QueueForecast.cs`, a held claim that has outrun its expected time has an unknown time left, not zero. A forecast that would admit a waiter now, while the queue does not admit the waiter because of the machine's free memory, is no estimate. Section 11 of `docs/salon/design.md` and SAL-CN-6 say when no time is given. Tests catch both cases that today answer "under a minute".
>
> This is step SAL-PL-31c of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The queue now gives no estimate in both cases that used to answer "under a minute". The new tests pass with the fix, and all three failed without it, showing 0 s, 0 s and 30 s.  **The fix** is in `ResourceQueue.Until` (`src/Salon.Engine/ResourceQueue.cs`): - **Outrun claim:** a held claim past its expected time now has an unknown time left rather than zero. An estimate that is truly under a minute is still given. - **Free memory:** there is no estimate where the budget would admit the waiter now but the queue does not. - **One step further than asked:** the same applies when the waiter held back by free memory is *ahead* of the caller. The forecast would otherwise assume that waiter starts now, and could again say "under a minute" each time.  `QueueForecast.cs` is unchanged, although the step's line names it. The pure forecast already treats an unknown time as no estimate, and its zero answers are right on the budget alone. Only the queue knows about free memory, so the check belongs there. `StillWaiting` needed no change.  **Tests:** the three new ones are in a new class, `QueueEstimateTests`, in `ResourceQueueTests.cs`. They move their own clock and start no process, so they run in the first tier and salon's checks cover them.  **Docs:** section 11 of `docs/salon/design.md` and SAL-CN-6 now say when no time is given. I ticked SAL-PL-31c in the plan. `LongestWait` and the step's time limit are untouched.  I ran only the tests related to the queue, the forecast and the test tiers, not the whole suite. The `ResourceQueueTests` class is in the process tier, but running it by name included it, and it passed. | 89558 | 3450eb14 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defect blocks this change. `ResourceQueue.Until` now gives a held claim past its expected time an unknown time left. It gives no estimate where the budget would admit the waiter, or one ahead of it, now and the queue's own admission does not. `StillWaiting` then says nothing of the turn. An estimate truly under a minute is still given: the first new test asserts 30 seconds. - Beyond the task's wording: a waiter behind one that free memory keeps back also gets no estimate. This is right, because the forecast would otherwise start the one ahead at once and repeat the same false estimate. It has its own test and is in both documents. - `QueueForecast.cs` is unchanged although the step's line names it. This is sound: it already gives null for an unknown time left, and its zero answers are right for the budget alone. Only the queue knows the free memory. Ticking SAL-PL-31c whole is therefore correct. - The three tests in `QueueEstimateTests` assert what was asked for and run in the first tier, with a clock the test moves and no process started. By reading, each would fail on the old code (0 s, 0 s and 30 s, as the author reports); I could not run them against the old code. I ran `QueueEstimateTests`, `QueueForecastTests`, `ResourceQueueTests` and `TestTierTests`: 39 passed, 0 failed. - Minor, not blocking: in `docs/salon/design.md` line 1774 ("known. Its place is kept: …") was not wrapped again and runs well past the width of the lines around it. SAL-PL-31d edits this paragraph and can wrap it then. | 131708 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,427 tests passed

## Tool calls

- implement attempt 1: `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- No defect blocks this change. `ResourceQueue.Until` now gives a held claim past its expected time an unknown time left. It gives no estimate where the budget would admit the waiter, or one ahead of it, now and the queue's own admission does not. `StillWaiting` then says nothing of the turn. An estimate truly under a minute is still given: the first new test asserts 30 seconds. - Beyond the task's wording: a waiter behind one that free memory keeps back also gets no estimate. This is right, because the forecast would otherwise start the one ahead at once and repeat the same false estimate. It has its own test and is in both documents. - `QueueForecast.cs` is unchanged although the step's line names it. This is sound: it already gives null for an unknown time left, and its zero answers are right for the budget alone. Only the queue knows the free memory. Ticking SAL-PL-31c whole is therefore correct. - The three tests in `QueueEstimateTests` assert what was asked for and run in the first tier, with a clock the test moves and no process started. By reading, each would fail on the old code (0 s, 0 s and 30 s, as the author reports); I could not run them against the old code. I ran `QueueEstimateTests`, `QueueForecastTests`, `ResourceQueueTests` and `TestTierTests`: 39 passed, 0 failed. - Minor, not blocking: in `docs/salon/design.md` line 1774 ("known. Its place is kept: …") was not wrapped again and runs well past the width of the lines around it. SAL-PL-31d edits this paragraph and can wrap it then."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/design.md`
- `src/Salon.Engine/ResourceQueue.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
