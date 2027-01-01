---
task: 20261231-2210-reviewed
address: SAL-TK-1242
workflow: reviewed
steps: SAL-PL-118b
stopped: reviewed
started: 2026-12-31T11:10:38Z
ended: 2026-12-31T11:40:00Z
branch: sal/tk-1242
base: 664a3e94bdf6e97e427451b281385d2eb175c3f1
tokens: 369993
by-model: claude-opus-5-6=88234, claude-sonnet-5-6=193525
budget: 0
---

# Task 20261231-2210-reviewed

## Task

> Read first, in docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md, the parts on check turns and on which commands go first under "The author's choices". They are settled. In short: a head's run goes before the other runs that wait for a check's turn; the run that holds the turn keeps it, and is not moved up in the machine's queue for the head behind it; whether a run works for a head is asked while it waits, not fixed when it asked; a merge queue that cannot be read makes nobody the head; heads of different repositories rank alike; no new file.
>
> WHERE TO START
> - src/Salon.Engine/CheckTurn.cs: `TakeAsync`, `Change`, `Wanted` and the private record `Entry`. All of the ordering is here. Its class comment says "in the order asked" and needs correcting.
> - src/Salon.Engine/ResourceQueue.cs: the model, already merged for the machine's queue. See `ResourceRequest.Head`, `QueueEntry.Head` and `ClaimAsync`. The question is asked before the file's lock is taken, at each look, because the answer reads another file and looks at processes. A waiter writes only its own entry's mark. The mark is left out of the JSON where false. An older salon drops it when it rewrites the file, and the waiter writes it back at its next look.
> - src/Salon.Engine/MergeQueue.cs: `HeadsAQueue`, the one question of who is a head. Use it through what the callers already have; add no second one.
>
> THE HARD PART
> check-turns.json does not mark who holds the turn. The first entry of a repository's check holds it by position alone, and an older salon that shares the file reads it so. Therefore:
> - No entry may be put before the first entry of its repository and check while that one lives. Sorting at read time, as the machine's queue does, is not enough: an older salon would take the turn by position beside a newer run that took it by rank.
> - A mark of who holds cannot be the only proof of holding, as an older salon drops it.
> - One way that meets both: under the lock, at its own look, a waiting head moves its entry to just behind the first entry of its repository and check (behind heads that asked before it). When the holder leaves, the head is then already first, for old and new salons alike. You may choose another way that keeps the two rules above.
> - A run that stops being the head while it waits goes back behind those that asked before it, so the order asked must survive the move. `Entry.StartedAt` is the start of the process, not when the turn was asked for. Say in the code what happens to that order when an older salon rewrites the file and drops a member it does not know.
> - What works today must go on working: an entry whose process and command are both gone is passed over, `Attach` keeps a turn while its command lives, a rerun keeps its turn, an entry that is missing from the file is added again, and cancelling a wait leaves the line.
>
> WHO ASKS, AND FOR WHOM
> A run's turn and its claim must ask the same question.
> - src/Salon.Engine/PlanBranches.cs: `CheckRuns.RunAsync` makes the call of `TakeAsync` for the driver and for the plan branches, and already has the parameter `head`, which it gives to its `ResourceRequest`. `RunChecksAsync` in the same file passes `Head`, which names the plan.
> - src/Salon.Engine/Driver.cs: `RunCheckAsync` already passes `HeadOf(holder)` to `CheckRuns.RunAsync`; the checks of a plan's branch after a merge name the plan. It probably needs no change.
> - src/Salon.Engine/StepTools.cs: `TakeTurnAsync` makes the other call of `TakeAsync`. `_head`, given to the claim a few lines after the turn is taken, is the question to use.
> Make the question a required argument, as `ResourceRequest.Head` is, so that no caller can forget it. These tests call `TakeAsync` and change with it: CheckTurnTests, CheckStepPauseTests, PauseGivesUpJobsTests, LostQueueFileTests, RunCheckToolTests.
>
> TESTS (tests/Salon.Engine.Tests)
> - CheckTurnTests.cs: use its helper `Ask`. Copy `Runs_of_one_check_take_turns_in_the_order_they_asked` for the order, and `A_turn_whose_holders_process_is_gone_is_passed_over` for a test that writes the turns file by hand. Cover: a head that asked last goes next, and the holder keeps its turn; a run that becomes the head while it waits moves ahead, and one that stops being it goes back to its place; two heads keep the order they asked in; no head changes nothing, including what the file holds; a rewrite that drops the new members, as an older salon makes, never lets two runs hold the turn.
> - ResourceQueueTests.cs, `A_waiter_moves_ahead_while_it_works_for_a_head_and_back_after_also_past_a_rewrite_that_drops_the_mark`: shows how to change the head while waiting and how to drop the mark by hand.
> - HeadCommandTests.cs: its `Join` puts a holder in a merge queue, and its tests show whose place each caller names. Add there that the turn is asked for the same holder, for a check of a plan's branch and for `run_check`. `Two_plans_runs_of_one_check_take_turns_and_the_waiting_one_holds_no_claim` in CheckTurnTests.cs shows two plans that wait for one check.
>
> DOCUMENTS
> - docs/salon/concepts/SAL-CN-6-claim.md, "Heads go first". Replace its last paragraph ("This rule orders claims only…"), which this step makes untrue, with what now holds of a check's turn. Also correct its opening: a head is the first place in a merge queue whose process still runs, as `HeadsAQueue` skips a place whose process has gone. Keep the heading as it is: the plan's gate shows this section alone to a person who has not read the code, so it must read plainly by itself.
> - docs/salon/manual/architecture.md, "Sharing the machine", the paragraph that begins "A check marked `alone` or `landing`": it says turns go in the order asked.
>
> YOUR SUMMARY
> It is shown to the person at the plan's gate. Say plainly: what a head may still wait behind at a check's turn; whether two runs of one check can ever hold the turn at once when an older salon shares the file; whether a run can go first after it stopped being the head, and for how long; and what you did not prove, such as a real older build run beside this one.
>
> The step's line, as the user approved it: **Heads first in a check's turn line.** `CheckTurn.TakeAsync` takes the same question as `ResourceRequest` does after SAL-PL-118a. Among the runs waiting for a check's turn, a head's run is next, and the run holding the turn keeps the turn. A run that is no longer at the head waits behind the runs that asked before the run did. An older salon reading `check-turns.json` still takes the first entry as the holder. The callers in `Driver.cs`, `PlanBranches.cs` and `StepTools.cs` pass the question. SAL-CN-6 says the rule under "Heads go first", and `docs/salon/manual/architecture.md`, "Sharing the machine", changes where the order of check turns is described. Tests copy `tests/Salon.Engine.Tests/CheckTurnTests.cs` and catch a head served after an earlier waiter, a held turn taken from the holder, a former head served first, and two runs that both take the turn.
>
> This is step SAL-PL-118b of the plan in docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A head's run now has the next turn at a check's turn line, and SAL-PL-118b is ticked. The build passes, and so do the tests I selected. I did not run the workflow's full `test` check; salon runs that next.  **What changed** - `CheckTurn.TakeAsync` now requires the same "are you a head?" question as a claim. `PlanBranches.cs` and `StepTools.cs` pass it; `Driver.cs` needed no change. - A waiting head marks its entry `head` and moves it to just behind the first entry, after any heads that asked before it. With no head, `check-turns.json` holds what it did before. - The order asked is kept in each waiting run's memory, not in the file, so an older salon rewriting the file cannot lose it. - SAL-CN-6 "Heads go first" and `docs/salon/manual/architecture.md` now say the rule. - I added tests to `CheckTurnTests.cs` and `HeadCommandTests.cs`, and updated the other callers in the tests.  **For the plan's gate**  *What a head may still wait behind at a check's turn:* - The run that has the turn. Its claim is not moved up in the machine's queue, so the head also waits for however long that run waits for the machine. - The run that was next in line, if the turn had just come free when the head looked. - Heads that asked before it. - An agent's call stops waiting after as long as a call waits in the machine's queue and leaves the line. Its next call asks anew, behind the heads then waiting. - An older salon's runs never count as heads.  *Can two runs of one check hold the turn at once when an older salon shares the file?* Not because of this change. Nothing is ever put before the first entry. The only run that can leave first place is that run itself, before it has started. As before, deleting the file while a check runs would let a second run start.  *Can a run go first after it stopped being the head, and for how long?* - A former head moves back at its next look, about every 100 ms, and looks before it takes the turn. - The question is asked just before the file is locked. A run that stops being the head in between can still take the turn, and then keeps it until it ends. That gap is normally a moment, and at most the 8 seconds a look waits for the lock. - An older salon rewriting the file drops the `head` marks until each run writes its own back. In that moment a head that asked later can pass one that asked earlier.  **Not verified** - I did not run a real older build beside this one; a test removes `head` from the file by hand instead. - I did not run the new tests against the old code to see them fail. - I did not run the whole process tier. | 193525 | 9ab098af |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A real older salon sharing check-turns.json   The older build is stood in for only by a test that strips `head` from the file by hand. By reading, the change is safe: `Place` never inserts before the first entry of a line, and an unknown member is ignored by the older reader. To prove it, run a salon built before SAL-TK-1242 and one built from this branch on one data folder, each starting the same `alone` check of one repository several times, with one holder at the head of the merge queue. Expect never two runs of the check at once, the holder always first in `check-turns.json`, and `head` back on the waiting head's entry within about a second of the older salon rewriting the file. - follow-up: Two former heads can give way to each other for ever   src/Salon.Engine/CheckTurn.cs, `TakeAsync` and `Place`. An entry that is missing from the file is added again under the same id, while other waiting runs still hold that id in their `earlier` set. Found by reading, not run. Say A asked before B, in two processes, and both have been heads and stopped. A's entry alone is lost and A joins again at the back, so A's `earlier` now holds B while B's `earlier` still holds A. When the holder leaves, B is first and moves behind A, then A is first and moves behind B, at every look. Neither starts until one is cancelled or becomes a head again.      It needs one live entry to be dropped while the other stays, such as by a hand edit of the file or one wrong answer from `ProcessIdentity.IsAlive`. A lost or deleted file does not cause it, as every run then joins again with a fresh `earlier`. That makes it very unlikely, so it does not hold this change. Giving the entry a new id when it joins again would end it: B's `earlier` would no longer name A, which now truly asked after B. - follow-up: 30 s limit on a task's start in HeadCommandTests   tests/Salon.Engine.Tests/HeadCommandTests.cs, `AsksForItsTurnAsAHead`, waits with `CheckTurnTests.Until`, which gives up after 30 seconds. In `An_agents_run_check_call_asks_for_its_turn_as_the_task` that wait covers starting a whole task up to its agent's `run_check` call. The same file gives a whole task on a loaded machine 5 minutes (`Hung`). The 59 selected tests took 4 seconds here, so there is much room, but a very busy machine could fail the test with the code right. Letting `Until` take its limit, and passing `Hung` here, would settle it. | 176468 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,416 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 17, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 6, `test` 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: A real older salon sharing check-turns.json   The older build is stood in for only by a test that strips `head` from the file by hand. By reading, the change is safe: `Place` never inserts before the first entry of a line, and an unknown member is ignored by the older reader. To prove it, run a salon built before SAL-TK-1242 and one built from this branch on one data folder, each starting the same `alone` check of one repository several times, with one holder at the head of the merge queue. Expect never two runs of the check at once, the holder always first in `check-turns.json`, and `head` back on the waiting head's entry within about a second of the older salon rewriting the file. - follow-up: Two former heads can give way to each other for ever   src/Salon.Engine/CheckTurn.cs, `TakeAsync` and `Place`. An entry that is missing from the file is added again under the same id, while other waiting runs still hold that id in their `earlier` set. Found by reading, not run. Say A asked before B, in two processes, and both have been heads and stopped. A's entry alone is lost and A joins again at the back, so A's `earlier` now holds B while B's `earlier` still holds A. When the holder leaves, B is first and moves behind A, then A is first and moves behind B, at every look. Neither starts until one is cancelled or becomes a head again.      It needs one live entry to be dropped while the other stays, such as by a hand edit of the file or one wrong answer from `ProcessIdentity.IsAlive`. A lost or deleted file does not cause it, as every run then joins again with a fresh `earlier`. That makes it very unlikely, so it does not hold this change. Giving the entry a new id when it joins again would end it: B's `earlier` would no longer name A, which now truly asked after B. - follow-up: 30 s limit on a task's start in HeadCommandTests   tests/Salon.Engine.Tests/HeadCommandTests.cs, `AsksForItsTurnAsAHead`, waits with `CheckTurnTests.Until`, which gives up after 30 seconds. In `An_agents_run_check_call_asks_for_its_turn_as_the_task` that wait covers starting a whole task up to its agent's `run_check` call. The same file gives a whole task on a loaded machine 5 minutes (`Hung`). The 59 selected tests took 4 seconds here, so there is much room, but a very busy machine could fail the test with the code right. Letting `Until` take its limit, and passing `Hung` here, would settle it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/manual/architecture.md`
- `src/Salon.Engine/CheckTurn.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/CheckStepPauseTests.cs`
- `tests/Salon.Engine.Tests/CheckTurnTests.cs`
- `tests/Salon.Engine.Tests/HeadCommandTests.cs`
- `tests/Salon.Engine.Tests/LostQueueFileTests.cs`
- `tests/Salon.Engine.Tests/PauseGivesUpJobsTests.cs`
- `tests/Salon.Engine.Tests/RunCheckToolTests.cs`
