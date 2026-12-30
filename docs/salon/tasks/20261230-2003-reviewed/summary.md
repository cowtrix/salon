---
task: 20261230-2003-reviewed
address: SAL-TK-1154
workflow: reviewed
steps: SAL-PL-105h
stopped: reviewed
started: 2026-12-30T09:03:02Z
ended: 2026-12-30T09:31:31Z
branch: sal/tk-1154
base: d60a4eb4190382221fc00e3cbee52c70ce66e2e3
tokens: 306299
by-model: claude-opus-5-6=87493, claude-sonnet-5-6=131313
budget: 0
---

# Task 20261230-2003-reviewed

## Task

> What is said of the code here comes from reading the plan's branch; nothing was run. The files are a start and no limit on where to look.
>
> ## Where to start
>
> - `src/Salon.Engine/PlanScheduler.cs`
>   - `CheckAsync`: its last `catch` is where checks that could not be run are recorded, as `_failed[ChecksOf(plan)]`. A check that ran and failed does not come here: it is recorded in the plan's log and already ends the place.
>   - `Owed(now)`: leaves such a plan out until `Patience` has passed.
>   - `Waits(key, now)`: asks the same question of any key. `Wanted` already uses it for `TakingInOf(plan)`, which is the pattern to follow.
>   - `Wanted`: the one place where a plan's place is decided, at every look. It never asks about `ChecksOf(plan)`; that is the fault.
>   - `Ready`: gives up, at the end of the look, the place of every plan for which `Wanted` answered null, and joins again when it answers a gate. So the return at the back needs no code of its own.
>   - `Read`: with `head` false it neither lands nor takes in at a reached gate.
> - `docs/salon/concepts/SAL-CN-20-merge-queue.md`, "Rules": the third paragraph lists where a plan gives its place up and when it takes one again.
> - `docs/salon/plans/SAL-PL-105-merge-queues.md`, "The queue's rules": the rules this fits into.
>
> ## Settled
>
> - It holds for a reached gate not yet shown and for an approved landing alike, and for the checks owed after a taking in as for the landing's own.
> - "A mend of its branch is at work" is `state.Mending is { Merged: null }`, as the checked-out-branch case in `Wanted` has it. The other reasons in `Wanted` for giving a place up still apply to a plan with such a mend.
> - The entry in `_failed` is not cleared when checks later pass, and `CheckAsync` can also throw after it has recorded a result (`PlanLandings.WriteDiff` runs after `LandingChecked`). An approved landing that is up to date and has no checks left to run must not be kept from merging by an old entry.
> - Use the `now` passed to the look, and the same `Patience` as `Owed`, so that the place comes back at the look where the checks may be tried again.
> - The approval stays: append nothing to the plan's log for this.
> - The entry stays in memory. After a restart the server tries the checks once and gives the place up again if they cannot start.
> - `Wanted` in `src/Salon.Engine/Driver.cs` is asked only for a mend at work, which keeps the place, so it needs no change for this.
> - `Owed` also offers checks owed after a taking in for a plan behind the head. That is as today; leave it.
>
> ## Tests
>
> In `tests/Salon.Engine.Tests/LandingQueueTests.cs`. Copy `Checks_held_for_a_paused_task_hold_nobody_up_until_it_is_resumed` for the shape: `Show`, `Approve`, `Look`, `Holders`, and `Occupy` to see that a plan comes back behind another holder. `A_head_whose_checks_another_run_is_still_making_keeps_its_place` shows how to bring an approved landing to owed checks (`MoveMain("notes.txt")`, `Approve`, `Next`).
>
> - To make checks impossible to start, give the scheduler's internal `Commands` a runner that throws. A `TableCommandRunner` throws for a line it has no answer for. Assert that `CheckAsync` returned a reason, so that the test cannot pass on a check that merely failed. Put `_checks` back for the second plan and for the return.
> - `CheckAsync` stamps the failure with the scheduler's own clock, while these tests pass the fixed `Noon` to `Next`. With the system clock, `Noon` is earlier than the stamp, so the checks count as left at every look at `Noon`. To see the plan come back, pass a time at least `Patience` after the stamp, or build the scheduler with a clock of the test's own (`TestEngine.PlanScheduler` takes `time`).
> - Beyond the three the step names, cover a reached gate with no approval, and a mend at work that keeps the place while an entry stands.
> - Each new test of the fault should fail without the change to `Wanted`. Say in the summary whether you saw that.
>
> ## Done when
>
> A second landing merges while the first plan's checks are left; the first plan's approval still stands, and it lands with no second gate once its checks can run; the existing tests of `LandingQueueTests` and `PauseHoldTests` pass; and `SAL-CN-20` states the rule, with the exception for a mend at work and the return at the back.
>
> The step's line, as the user approved it: **Checks that cannot start free the queue.** Where the checks of a plan's branch or of its landing could not be run, `PlanScheduler` leaves them for `Patience`, five minutes, and tries again, but `Wanted` in `src/Salon.Engine/PlanScheduler.cs` keeps the plan's place meanwhile. A plan at the head whose checks can never start so holds up every merge into the repository's branch. The plan gives its place up while those checks are left, unless a mend of its branch is at work, and takes a place again, at the back, when they are to be tried again. An approval stands meanwhile. The step updates `SAL-CN-20`. Tests catch a head whose checks cannot be started and that keeps a second landing from merging, an approval lost by it, and a plan that does not come back once its checks can be run.
>
> This is step SAL-PL-105h of the plan in docs/salon/plans/SAL-PL-105-merge-queues.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-105h is built. A plan whose checks could not be run now gives up its place in the merge queue for the five minutes they are left, then rejoins at the back. I ticked the step in the plan.  **What changed** - **The rule** (`Wanted` in `src/Salon.Engine/PlanScheduler.cs`): the plan takes no place while its failed-to-start checks are left. A mend of its branch at work keeps the place. - **Old failures:** the failure only counts while there are checks still to run, so a landing that has since been checked merges normally. - **One addition you didn't ask for**, in the same file: a saved reading of a plan could still name a gate after the plan lost its place. If the five minutes ran out between `Next` and `Owed`, its landing checks could run while it wasn't at the head. Those checks are now passed on only for the head. No test covers this timing window. - **Concept:** `SAL-CN-20` states the rule, the mend exception and the return at the back.  **Tests** (4 new, in `LandingQueueTests`) - A second landing merges while the first plan's checks can't start. The first plan keeps its approval and later lands with no second gate. - A reached gate with no approval, whose landing checks can't start, holds nobody up and takes a place again later. - A mend at work keeps the place despite the failure. - An old failure doesn't stop a checked landing from merging.  The first two failed with the new condition removed. The other two guard the exceptions, and failed when I removed those.  `LandingQueueTests` and the related selection, including `PauseHoldTests`, passed within the first test tier. I ran no `process`-tier tests, as the change starts no git, salon or server. I did not run a separate full build; the `check` step does that. | 131313 | 53c9f0c3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test that landing checks stay with the head   In `Ready` of `src/Salon.Engine/PlanScheduler.cs`, `read.Gate is not null && head` stops a kept reading from handing landing checks to a plan that has given its place up. The change is right, but no test fails if `&& head` is taken out. It needs no race to test: in `A_reached_gate_whose_landing_checks_cannot_start_holds_nobody_up_until_they_are_tried_again`, after `FailToStartChecks(One)`, call `_scheduler.Next(Noon)` and then `await _scheduler.CheckAsync(One)`, and assert that `Plan(One).Landing` is still null. From reading, without `&& head` the kept reading still names the gate, so the checks would run and the gate would be shown off the head. I did not run this. | 174986 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,892 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 10, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 6, `test` 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: No test that landing checks stay with the head   In `Ready` of `src/Salon.Engine/PlanScheduler.cs`, `read.Gate is not null && head` stops a kept reading from handing landing checks to a plan that has given its place up. The change is right, but no test fails if `&& head` is taken out. It needs no race to test: in `A_reached_gate_whose_landing_checks_cannot_start_holds_nobody_up_until_they_are_tried_again`, after `FailToStartChecks(One)`, call `_scheduler.Next(Noon)` and then `await _scheduler.CheckAsync(One)`, and assert that `Plan(One).Landing` is still null. From reading, without `&& head` the kept reading still names the gate, so the checks would run and the gate would be shown off the head. I did not run this."

## Files reported changed

- `docs/salon/concepts/SAL-CN-20-merge-queue.md`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Engine.Tests/LandingQueueTests.cs`
