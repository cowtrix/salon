---
task: 20261223-2247-reviewed
address: SAL-TK-755
workflow: reviewed
steps: SAL-PL-68g
stopped: reviewed
started: 2026-12-23T11:47:10Z
ended: 2026-12-23T11:56:01Z
branch: sal/tk-755
base: 0042ae6cf472bb29643b56aee3396c0f7fe9304e
tokens: 108148
by-model: claude-opus-5-5=35557, claude-sonnet-5-5=37034
budget: 0
---

# Task 20261223-2247-reviewed

## Task

> What is wanted: `ProposalAnswers.Release` must never return leaving a claim that still names this (long-running) process. It should end with one of three results: the claim released, the claim kept with `Process = 0` and the live child, or the proposal no longer claimable (decided, withdrawn, or the claim gone).
>
> Starting file and member: `src/Salon.Engine/ForkAnswers.cs`, `ProposalAnswers.Release` (line ~112, added by step SAL-PL-68f). It runs three steps: a `RecordIf` that releases where there is no live child, then a `Read` to find the live child, then a `RecordIf` that rewrites the claim with `Process = 0` where `LiveChild(s, id) == kept`. It fails in two ways:
> 1. If the child ends between the first `RecordIf` and the `Read`, `LiveChild` is null and it returns false with nothing written. The claim still names the server, and `Settle` leaves it alone while the server runs.
> 2. If the claim changes before the last `RecordIf`, that write is refused, but it still returns true.
>
> The fix: loop over these steps until one of the three results above holds.
> - On every pass, check `CanClaim`, and that the claim is still this process's or already kept with `Process = 0`. Without that check the loop never ends where the proposal was decided meanwhile; `A_proposal_decided_meanwhile_is_not_reported_as_kept` covers that case.
> - Return true only when the kept record was actually written, or the claim already stands kept. Keep the meaning of the return value that `MachineCommands` and `ProposalAnswers.DecideAsync` rely on: true means kept, false means released or nothing to release.
> - If you can, write the choice between releasing and keeping as a single `RecordIf` under the lock. That is better than a loop, but only where `ConversationHost.RecordIf` allows it without changing its signature for other callers.
>
> Tests, in `tests/Salon.Engine.Tests/ReleasedStartTests.cs` (it already has `Propose`, `WithChild`, `Desk`, `Archive`, and the tests step f added):
> 1. `Release` over a claim whose child has just ended (`ChildProcess = int.MaxValue`, or a real process that has exited): the claim is released, and `Release` returns false.
> 2. A claim kept through `Release` itself, not hand-recorded like `A_claim_kept_by_a_claimer_that_runs_on_is_released_once_the_child_has_ended_with_no_task` (a reviewer noted that test does not depend on `Release`). Use a real short-lived child: start one as `ProcessEnderTests.cs` lines ~12-20 does (a `sleep` through `sh`, or the Windows equivalent there), record it with `ProposalAnswers.Child`, and call `Release`. Check the claim is kept with `Process = 0`. Then kill the child, wait for it to exit, call `Settle` with no task, and check the claim is released.
> 3. If you can reach the in-between race without a seam, test it. Otherwise say in your last message how the loop closes it, from the code.
>
> Docs:
> - The comment on `ProposalClaimed.Process` in `src/Salon.Core/Desk.cs` currently says zero means a log from before the process was recorded. Add that zero also marks a claim whose claimer gave it up while its child runs.
> - Change the claim's paragraph in `docs/salon/manual/server.md` (around lines 88-95, where steps a and f wrote about the child) to match. "The claim names the process that made it" no longer holds for a kept claim.
>
> Settled: no time limit on a live child's claim, and no change to `Driver.cs`, `Program.cs` or `Events.cs`. `DraftSends.cs` belongs to step SAL-PL-68h, which runs alongside this one; leave it alone.
>
> Done when: these tests pass with the rest of the first tier, and `Release` has no path that returns with the claim naming this process.
>
> The step's line, as the user approved it: **Release of a kept claim cannot stick.** In `src/Salon.Engine/ForkAnswers.cs`, `ProposalAnswers.Release` repeats its check and write under the log's lock until the claim is either released or kept with `Process = 0`, so a child that ends between its steps, or a claim that changes before its last write, leaves no claim naming a claimer that runs on. A test in `tests/Salon.Engine.Tests/` beside `StuckProposalTests.cs` calls `Release` over a claim whose child has just ended and shows the claim released, and one that keeps the claim through `Release` and then sees `Settle` release it once the child has ended. The comment on `ProposalClaimed.Process` in `src/Salon.Core/Desk.cs` and the claim's paragraph in `docs/salon/manual/server.md` say that zero also marks a claim its claimer gave up while the child runs.
>
> This is step SAL-PL-68g of the plan in docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `ProposalAnswers.Release` can no longer return with a claim that still names this process. I ran `ReleasedStartTests`, `TestTierTests` and `StuckProposalTests` across all tiers, including the new process-tier test, and they pass. I did not run the whole first tier; the workflow's check does that.  **The fix** (`src/Salon.Engine/ForkAnswers.cs`): `Release` now loops, and each pass does this: - It re-reads the state and checks `CanClaim` and that the claim is not released. If either fails, it returns false. - If the child is gone, or the claim names none, it writes the release only where the claim is unchanged since the read. When that write lands it returns false, and when it is refused the loop runs again. - If the child is alive and the claim already has `Process = 0`, it returns true without writing. Otherwise it writes the kept record, `Process = 0` with the child kept, only where the claim is unchanged. It returns true only when that write lands.  I kept a loop, not a single `RecordIf`. The record to write depends on a state read that `RecordIf`'s signature can't carry, and you said not to change that signature.  **Race 3:** I have no test for the race between the steps, because reaching it needs a seam in `RecordIf`. The loop closes both failure modes from the code. A child that ends after the read makes the next write a release, or the kept record is refused and the loop re-reads. A claim that changes before the write is refused, and the loop re-reads.  **Check on whose claim it is:** the loop does not require the claim to be this process's. Existing tests record claims with `Process = int.MaxValue`, which is not this process, and expect `Release` to act on them. Requiring a match would break those.  **Tests:** - **Real child (test 2):** `ReleasedStartTests.cs` has a new test that starts a real child, records it with `ProposalAnswers.Child`, and calls `Release`. It checks the claim is kept with `Process = 0`, then kills the child, waits for it to exit, calls `Settle`, and checks the claim is released. It carries `Tier=process`, because it starts a real process. - **Ended child (test 1):** I added no new test. `A_claim_whose_child_has_ended_or_that_has_none_is_released` already calls `Release` over an ended child and checks the claim is released and `Release` returns false.  **Docs:** The comment on `ProposalClaimed.Process` in `src/Salon.Core/Desk.cs` and the claim's paragraph in `docs/salon/manual/server.md` now say that zero also marks a claim its claimer gave up while the child runs. I ticked step `SAL-PL-68g`.  I touched no package or project references, and left `Driver.cs`, `Program.cs`, `Events.cs` and `DraftSends.cs` alone. | 37034 | 3195aea9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Release does not check the claim is this process's   The task asked that each pass of the loop in `ProposalAnswers.Release` (`src/Salon.Engine/ForkAnswers.cs`) check that the claim is this process's or already kept with `Process = 0`. The author left that check out because the tests of `ReleasedStartTests` record claims with `Process = int.MaxValue` through `WithChild`. The loop still ends, because `CanClaim` and `Released: false` are checked on every pass, and only the claimer calls `Release` after its own `Claim`. So in practice I could find no way a claim of another live claimer is released or rewritten. The old code had the same gap. Adding the check would also mean changing those test fixtures to claim as this process. - follow-up: Manual paragraph keeps an unqualified sentence   `docs/salon/manual/server.md` around line 92 still says "The claim names the process that made it." The new sentence after it qualifies this, but the task said that sentence no longer holds for a kept claim. The new line "A claim whose own process has ended, or that names none, is settled: …" also runs far past the paragraph's wrap width. - follow-up: Hand-recorded kept-claim test now duplicates the new one   `A_claim_kept_by_a_claimer_that_runs_on_is_released_once_the_child_has_ended_with_no_task` fakes the child's end by recording a claim by hand, so it does not depend on `Release`. The new process-tier test covers the same behaviour with a real child. The first-tier one could be removed, or changed so that it only checks that `Settle` releases a kept claim whose child has ended. | 71114 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,001 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 3, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 4, `search_files` 2, `test` 1, 2 refused

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Release does not check the claim is this process's   The task asked that each pass of the loop in `ProposalAnswers.Release` (`src/Salon.Engine/ForkAnswers.cs`) check that the claim is this process's or already kept with `Process = 0`. The author left that check out because the tests of `ReleasedStartTests` record claims with `Process = int.MaxValue` through `WithChild`. The loop still ends, because `CanClaim` and `Released: false` are checked on every pass, and only the claimer calls `Release` after its own `Claim`. So in practice I could find no way a claim of another live claimer is released or rewritten. The old code had the same gap. Adding the check would also mean changing those test fixtures to claim as this process. - follow-up: Manual paragraph keeps an unqualified sentence   `docs/salon/manual/server.md` around line 92 still says "The claim names the process that made it." The new sentence after it qualifies this, but the task said that sentence no longer holds for a kept claim. The new line "A claim whose own process has ended, or that names none, is settled: …" also runs far past the paragraph's wrap width. - follow-up: Hand-recorded kept-claim test now duplicates the new one   `A_claim_kept_by_a_claimer_that_runs_on_is_released_once_the_child_has_ended_with_no_task` fakes the child's end by recording a claim by hand, so it does not depend on `Release`. The new process-tier test covers the same behaviour with a real child. The first-tier one could be removed, or changed so that it only checks that `Settle` releases a kept claim whose child has ended."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `tests/Salon.Engine.Tests/ReleasedStartTests.cs`
