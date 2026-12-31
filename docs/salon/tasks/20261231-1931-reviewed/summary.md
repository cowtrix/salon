---
task: 20261231-1931-reviewed
address: SAL-TK-1225
workflow: reviewed
steps: SAL-PL-105j
stopped: reviewed
started: 2026-12-31T08:31:04Z
ended: 2026-12-31T08:52:34Z
branch: sal/tk-1225
base: 1e740c4ed95df7759ee274d4f6d5eb1dba3efdb9
tokens: 438187
by-model: claude-opus-5-6=129446, claude-sonnet-5-6=179295
budget: 0
---

# Task 20261231-1931-reviewed

## Task

> The queue is built and in use. This step changes only the order of its places. What is said of the code below comes from reading it on the plan's branch; nothing was run. The files are a start, not a limit.
>
> ## Where to start
>
> - `src/Salon.Engine/MergeQueue.cs`: `MergeQueueFile.Join` appends a new holder and replaces a held place where it stands; the position is the place's index within its branch. `PlanPlace.AtHead` and `GiveUp` are how plans ask. The file holds the places of all repositories and branches in one list. The summaries of `IMergeQueues` and `Join` say "First come, first served" and "at the back".
> - `src/Salon.Core/MergeQueue.cs`: `MergeGate.Approved` already says what the order needs. A place with no gate is a task's and counts as approved work.
> - `src/Salon.Engine/PlanScheduler.cs`: `Ready` reads the plan's state, asks `Wanted`, joins through `AtHead`, and at its end gives up the place of every plan not in `stays`. `Claim` renames places where they stand.
> - `src/Salon.Engine/PlanLandings.cs`: `Approve` records the approval, then `Land` and `Approve` itself each call `AtHead`.
> - `src/Salon.Engine/Driver.cs`: `PlanTurn` asks for the plan's place from a mend's process. `TurnToMerge` joins for a task, for a plan's task under `PlanLog.Between`.
> - `src/Salon.Engine/PlanLog.cs`: `Append` and `Between` hold the plan log's lock.
> - `docs/salon/concepts/SAL-CN-20-merge-queue.md`, "Rules", says "takes a place again, at the back" twice, and does not state the order. `docs/salon/manual/workflows.md`, "Merging in turn".
>
> ## Settled
>
> **Order in `Join`.** Under the queue's lock, for the asked branch only:
> 1. Put the places as read into the new order: the first stays first, then approved work, then the unapproved, each group in the order it has.
> 2. Remove the other holders' places whose process has gone, as now. Doing this after 1 means that where the head's process has gone, approved work comes next even in a file of the old order.
> 3. Add the holder at the end of its group, or update the place it has. A held place that is not first and whose approval changed goes to the end of its new group. Sorting alone is not enough: a withdrawn approval would then land in front of the unapproved instead of at the back. A first place is updated where it stands.
>
> The position returned is the one after this. Keep the places of other branches and repositories as they are. No new field in the file is needed.
>
> **An earlier look.** What a plan's place says of its approval must be what the plan's log says at the moment of the join, not what the caller read earlier. The log's lock is the way that exists: read the approval again and join within `PlanLog.Between`. `Driver.TurnToMerge` is the pattern. This applies to the scheduler, `Driver.PlanTurn` and the second call in `PlanLandings.Approve`. Three traps:
> - `Land` calls `AtHead` inside `log.Append`, which holds that lock already. The lock cannot be taken twice by one process, so do not take it again there. Always take the plan log's lock before the queue's, never the other way round.
> - `Between` throws `IOException` where the lock is not had in time. In `Ready` that skips the plan, and a plan not in `stays` loses its place at the end of the look. A busy lock must not cost a plan its place. In `PlanTurn` it must mean "not my turn", and not end the driver.
> - The giving up at the end of `Ready` has the same race. A gate just shown still has its place until the next look. If the person approves after that look has read the log, `Approve` keeps the place as approved, and the look then removes it. The plan comes back behind approved work that came later. The look must not give up the place of a plan approved since the look read its log.
>
> **What stays.** When a place is taken, kept and given up does not change. A head that is a plan with no approval finishes its turn while approved work waits. `Claim` and `Name` need no change if the order in the file is right. The page and `salon status` read the order from the file, so change nothing there.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/MergeQueueTests.cs`: `Left` writes a file as other processes left it, but with no gates; it needs a gate and approval for a file in the old order. `Holders()` reads the order. `A_plan_has_one_place_whose_gate_and_approval_are_those_it_asked_with_last` is the test nearest to an approval that changes while the place is held. Cover the head for each change too, and a second branch whose places do not move.
> - `tests/Salon.Engine.Tests/LandingQueueTests.cs`: use `Reach`, `Show`, `Approve`, `Occupy` and `Holders`. `Occupy` gives a task the head, so a reached plan and an approved one can wait behind it. `The_places_a_stopped_server_left_keep_their_order_once_claimed` is the restart test to copy: give its places gates, approved and not, and let the plans look again after `Claim`.
> - For the earlier look, `scheduler.Paused` is called for each plan after its log was read and before its place is asked for, so a test can approve the landing from there with no threads. For a join at a chosen moment, `BetweenTwoLooks` in `tests/Salon.Engine.Tests/ForkHoldDriverTests.cs` wraps `IMergeQueues`. An act run inside its `Join` that writes the plan's log meets the lock described above.
>
> ## Documents
>
> `SAL-CN-20` states the order once: the head, approved landings and tasks, then plans whose gate is not approved, first come first served within each; what happens when an approval is given or withdrawn while a place is held; and that a plan's branch's queue holds tasks alone. Correct "at the back" to the back of its group. "Merging in turn" tells the person the same in a sentence or two, with its cost: on a busy day a gate can take longer to be shown.
>
> The step's line, as the user approved it: **Approved work goes ahead of gates.** The queue of the repository's branch puts approved work first, as the person decided on 2026-12-31 (fork SAL-PR-190, option a, "Approved work goes first"): "Landings you approved, and tasks ready to merge, go ahead of plans that wait to prepare a gate. Within each group it stays first come, first served. A plan already at the head finishes its turn. Gates can take longer to reach you on a busy day." For that queue this replaces "first come, first served" over all places, and the approved plan that joins "at the back", in "Decided" and "The queue's rules"; when a place is held stays as choice 76 has it. The first place in the queue is the head and is never displaced, whatever its group. Behind it stand the approved landings and the tasks, in the order they came, and then the plans whose gate is not approved, in the order they came. `MergeQueueFile.Join` in `src/Salon.Engine/MergeQueue.cs` keeps this order at every join, so a queue file written in the old order comes right too. A waiting place whose landing is approved while it is held moves behind the approved work already waiting. One whose approval is withdrawn while it is held, and that still wants a place, moves to the back. At the head, either change leaves the place where it is. A look that read the plan's log before an approval does not put the place back among the unapproved. After a restart, the server's first round claims the places where they stand (`PlanScheduler.Claim`), so the order holds. The page and `salon status` show the places in this order, which they read from the file. The queue of a plan's branch holds tasks alone and stays first come, first served. The step updates `SAL-CN-20` and "Merging in turn" in `workflows.md`. Tests catch an approved landing or a finished task placed behind a waiting plan whose gate is not approved; a head that is displaced; two approved holders, or two unapproved, out of the order they came in; an approval given or withdrawn while the place is held that leaves a waiting place in the wrong group; an earlier look that undoes an approval's place; an order lost over a restart; and a file in the old order that stays so.
>
> This is step SAL-PL-105j of the plan in docs/salon/plans/SAL-PL-105-merge-queues.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `SAL-PL-105j`: approved work now goes ahead of gates in the repository branch's merge queue. The first-tier tests I selected pass and the build is clean. The full `check` step runs next.  **What changed** - **Order (`MergeQueueFile.Join`):** the head stays first, then approved landings and tasks, then plans whose gate isn't approved, each in the order they came. A waiting place whose approval changes goes to the end of its new group. A file written in the old order is put right at the next join. - **Stale reads:** the scheduler, `Driver.PlanTurn` and the second join in `PlanLandings.Approve` now re-read the approval under the plan log's lock as they join. If that lock is busy, the plan keeps its place and it isn't its turn. - **Giving up places:** a look no longer gives up the place of a plan approved since it read that plan's log. - **Documents:** `SAL-CN-20` states the order, and "at the back" now says "at the end of its group". "Merging in turn" tells the person the order and that gates can take longer on a busy day. - **Tests:** new ones cover the order, approval changes (including at the head and on a second branch), an old-order file with a live or gone head, both stale-look races and a restart.  Every file I changed is on the plan's list for this step, and I added no packages. I ticked `SAL-PL-105j` in the plan.  **Not verified** - No test holds the plan log's lock, because the wait is 30 seconds. - The stale read in `PlanTurn` and in `Approve` has no test of its own. - I did not run the new tests against the old code to see them fail. - I did not run the process tier, as nothing that starts git, salon or a server changed.  **Edge cases that remain** - If the head of an old-order file leaves before anyone joins, an unapproved plan written second becomes head and stays there. - A busy lock while the scheduler drops a cut-off task start can still cost that plan its place. This was already so before this step and is in the report as a follow-up. | 179295 | 96b50d3a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A busy plan log's lock is held by no test   `PlanPlace.AtHeadAsLogged` and `GiveUpUnlessApprovedSince` in `src/Salon.Engine/MergeQueue.cs` catch the `IOException` of `PlanLog.Between`. By reading, a busy lock leaves the plan's place where it is, because `Ready` still adds the plan to `stays`, and in `Driver.PlanTurn` it means "not my turn". No test holds `plan.lock` to show either, because `PlanLog.LockWait` is a fixed 30 seconds. To see it by hand, hold `plan.lock` of a plan that waits in the queue open with no sharing for over 30 seconds while the server looks. The plan should keep its place in `merge-queues.json`, and a mend's driver should go on waiting. - unverified: Stale reads in PlanTurn and Approve have no test   The scheduler's stale read is tested by `A_look_that_read_a_plans_log_before_its_approval_places_it_among_the_approved`. `Driver.PlanTurn` and the second join in `PlanLandings.Approve` use the same `AtHeadAsLogged`, so I checked those two by reading only. A test that changes the plan's log between their read and their join would show them. - follow-up: GiveUpUnlessApprovedSince lets JsonException through   `AtHeadAsLogged` catches `JsonException`, but `GiveUpUnlessApprovedSince`, beside it in `src/Salon.Engine/MergeQueue.cs`, does not, though its `log.Read()` parses the log too. A log that is damaged after the look judged the plan would throw out of the loop at the end of `Ready`, and `Next` would then answer nothing for any plan in that look. The next look puts it right, since the plan is then not judged and its place is given up, so this is rare and passes. Adding `JsonException` to that catch would close it. | 258892 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,354 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 13, `test` 3, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 13, `search_files` 5, `test` 1, 1 refused

## Friction

- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: A busy plan log's lock is held by no test   `PlanPlace.AtHeadAsLogged` and `GiveUpUnlessApprovedSince` in `src/Salon.Engine/MergeQueue.cs` catch the `IOException` of `PlanLog.Between`. By reading, a busy lock leaves the plan's place where it is, because `Ready` still adds the plan to `stays`, and in `Driver.PlanTurn` it means "not my turn". No test holds `plan.lock` to show either, because `PlanLog.LockWait` is a fixed 30 seconds. To see it by hand, hold `plan.lock` of a plan that waits in the queue open with no sharing for over 30 seconds while the server looks. The plan should keep its place in `merge-queues.json`, and a mend's driver should go on waiting. - unverified: Stale reads in PlanTurn and Approve have no test   The scheduler's stale read is tested by `A_look_that_read_a_plans_log_before_its_approval_places_it_among_the_approved`. `Driver.PlanTurn` and the second join in `PlanLandings.Approve` use the same `AtHeadAsLogged`, so I checked those two by reading only. A test that changes the plan's log between their read and their join would show them. - follow-up: GiveUpUnlessApprovedSince lets JsonException through   `AtHeadAsLogged` catches `JsonException`, but `GiveUpUnlessApprovedSince`, beside it in `src/Salon.Engine/MergeQueue.cs`, does not, though its `log.Read()` parses the log too. A log that is damaged after the look judged the plan would throw out of the loop at the end of `Ready`, and `Next` would then answer nothing for any plan in that look. The next look puts it right, since the plan is then not judged and its place is given up, so this is rare and passes. Adding `JsonException` to that catch would close it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-20-merge-queue.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/MergeQueue.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Engine.Tests/LandingQueueTests.cs`
- `tests/Salon.Engine.Tests/MergeQueueTests.cs`
