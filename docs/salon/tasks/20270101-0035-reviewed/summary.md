---
task: 20270101-0035-reviewed
address: SAL-TK-1249
workflow: reviewed
steps: SAL-PL-118e
stopped: reviewed
started: 2026-12-31T13:35:05Z
ended: 2026-12-31T13:50:50Z
branch: sal/tk-1249
base: 6aceb3636b4cc771704237e51911edc31b49c3e0
tokens: 190356
by-model: claude-opus-5-6=58834, claude-sonnet-5-6=72688
budget: 0
---

# Task 20270101-0035-reviewed

## Task

> WHERE TO START
> - src/Salon.Engine/CheckTurn.cs, `TakeAsync` and `Place`: the whole fault is here. Where `TakeAsync` finds its entry missing (`mine < 0`), it fills `earlier` anew and adds the entry under the id it had. `Place` compares ids with `earlier`.
> - tests/Salon.Engine.Tests/CheckTurnTests.cs: `Ask`, `Marks` and `Until` are the helpers. Copy `A_run_that_stops_being_the_head_goes_back_to_its_place_also_past_a_rewrite_that_drops_the_marks`: it has runs that become and stop being heads, and it edits the file under `QueueFiles.Hold`.
> - tests/Salon.Engine.Tests/HeadCommandTests.cs: `AsksForItsTurnAsAHead` and `Hung`.
>
> THE FAULT
> A asks before B, behind a holder. Both have been heads and stopped, so both go through `Place` at every look. A's entry alone is lost, and A joins again at the back. A's `earlier` now holds B, while B's `earlier` still holds A's id. When the holder leaves, each run that finds itself first moves behind the other, without end. This was found by reading and has not been run, so see the new test fail on the code as it is before you change it.
>
> WHAT IS SETTLED
> - A run that joins again takes a new id and goes to the back. B's `earlier` then names an id that is no longer in the file, which does no harm. The run's own `earlier` is still filled from the file as it joins again, as today.
> - Everything in `TakeAsync` that uses the id after that must use the new one: finding its entry, the answer whether it is first, `Leave` on cancelling, and `_held`, which `Attach` and `Dispose` read. An old id left in any of these would leave an entry in the file that holds up the check until the process ends.
> - The first entry of a repository's check holds the turn by its place alone, and older salons read it so. Put nothing before it, and add no member to the file.
> - A run that already holds the turn and whose entry is lost is not this step's matter.
>
> THE TEST
> - Holder, then A, then B, each waited for until it waits. Make both heads and wait until the file marks both, so that both have really been heads. Then stop both and wait until no mark is left.
> - Under `QueueFiles.Hold`, take A's entry out of the file. A joins again within a poll or so. Wait until the file has three entries again, and do not look for A by its old id.
> - Let the holder leave. B has the turn while A does not. B leaves, and then A has it.
>
> THE WAIT IN HeadCommandTests
> `AsksForItsTurnAsAHead` waits with `CheckTurnTests.Until`, which gives up after 30 seconds (`Soon`). One way is an optional patience on `Until`, which this caller gives as `Hung`. The other callers keep 30 seconds.
>
> IN YOUR CLOSING ACCOUNT
> The person reads it at the gate and judges from it whether runs that wait for a check's turn always get it. Say in plain words whether the new test failed before the change, whether you know of any other way that waiting runs can hold each other up or that two runs can hold one turn, and what was not proven.
>
> The step's line, as the user approved it: **Check turns never give way for ever.** In `CheckTurn.TakeAsync` a waiting run whose entry is missing from `check-turns.json` joins again at the back under a new id, so that no other waiting run still counts it among the runs that asked before. Today it joins under its old id, and two runs that have both been heads can then each give the first place up to the other without end, which holds every run of that check. A test in `tests/Salon.Engine.Tests/CheckTurnTests.cs` lets two runs be heads and stop, takes the entry of the one that asked first out of the file, lets it join again, and catches that either run never has the turn once the holder leaves, that the run that joined again goes first, and that two runs hold the turn at once. `AsksForItsTurnAsAHead` in `tests/Salon.Engine.Tests/HeadCommandTests.cs` waits for a whole task to start as long as that file's `Hung` says, in place of 30 seconds.
>
> This is step SAL-PL-118e of the plan in docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-118e is built and ticked. A waiting run whose entry is missing from `check-turns.json` now joins again at the back under a new id (`src/Salon.Engine/CheckTurn.cs`). Its lookup, first-place answer, cancel, `Attach` and `Dispose` all use the new id.  **Did the new test fail before the change?** Yes. With the code as it was, neither waiting run got the turn after the holder left, and the test timed out at that point. With the change, the `CheckTurnTests` and `HeadCommandTests` selection passes (20 tests). The new test also checks that the run that joined again goes second, that both runs never hold the turn at once, and that no entry is left behind.  `AsksForItsTurnAsAHead` now waits as long as `Hung` allows (5 minutes) for the task to ask for its turn. `CheckTurnTests.Until` takes that as an optional argument, and other callers keep 30 seconds. All three changed files are on the plan's list.  **Do runs that wait always get the turn?** I know of no other way for waiting runs to block each other in a circle. They can still wait a long time or indefinitely: - **Head runs:** a run that is not a head waits as long as head runs keep arriving. This is the plan's intent, and there is no upper limit. - **Failed leave:** if a run cannot remove its entry because the file cannot be changed, the entry stays until that process ends. Every later run of that check waits behind it, which could be a long time if the process is the server. - **Long holder:** the holder is never interrupted, so everyone waits for it to finish.  **Can two runs hold one turn?** Yes, in one case I know of, which this step does not cover. If the holder's own entry disappears, for example because someone deletes or hand-edits the file, the next waiting run takes the turn while the first is still running. Salon's own error message for an unreadable file suggests mending or deleting it.  **What is not proven:** - That no other circle exists comes from reading the code. Each run now counts as earlier only ids older than its own, so all runs agree on one order. - The test covers one scenario, with all three runs in one process. - I did not test a run that is a head at the moment it joins again, or separate processes. Cancelling and `Attach` after rejoining have no test of their own. - I did not run the process tier, since nothing here changes what starts git, salon or a server. | 72688 | b0cc69ba |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The new test failing on the old code   I could not run the new test against the old `CheckTurn.cs`; the implement step says it timed out waiting for either run after the holder left. Reading agrees. Under the old id, `other` still counts `lost` as earlier and `lost` counts `other` as earlier. Whichever is first is then moved behind the other by `Place` at every look, so `other.Taken.WaitAsync(Soon)` runs out. To see it, take out the line `entry = entry with { Id = ... }` in `TakeAsync`, make the first id a `Guid` again, and run `A_former_head_that_lost_its_entry_asks_from_the_back_and_every_run_still_has_its_turn`. It should time out after 30 seconds. - unverified: Cancel and Attach after joining again were only read   The new test covers `Dispose` after joining again: no entry is left in the file. No test cancels a run that has joined again, or attaches a command to one. By reading, both are right: the outer `catch` calls `Leave(entry.Id)` with the reassigned `entry`, and `_held` is set from the same variable, which `Attach` reads. The task's test did not ask for these cases. - follow-up: A holder whose entry is lost lets a second run start   The task sets this aside, and the author's account names it. A run that already has the turn never looks at the file again, and `Attach` does nothing where its entry is missing. If `check-turns.json` is deleted or edited while a check runs, the next waiting run takes the turn beside it. The error for an unreadable file (`Read` in `src/Salon.Engine/CheckTurn.cs`) tells the person to "Mend the file or delete it", which can lead to exactly this. A later step could have the message say to do so only when no check runs, or have `Attach` write the holder's entry back in first place. | 117668 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,591 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 4, `test` 3, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 3, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: The new test failing on the old code   I could not run the new test against the old `CheckTurn.cs`; the implement step says it timed out waiting for either run after the holder left. Reading agrees. Under the old id, `other` still counts `lost` as earlier and `lost` counts `other` as earlier. Whichever is first is then moved behind the other by `Place` at every look, so `other.Taken.WaitAsync(Soon)` runs out. To see it, take out the line `entry = entry with { Id = ... }` in `TakeAsync`, make the first id a `Guid` again, and run `A_former_head_that_lost_its_entry_asks_from_the_back_and_every_run_still_has_its_turn`. It should time out after 30 seconds. - unverified: Cancel and Attach after joining again were only read   The new test covers `Dispose` after joining again: no entry is left in the file. No test cancels a run that has joined again, or attaches a command to one. By reading, both are right: the outer `catch` calls `Leave(entry.Id)` with the reassigned `entry`, and `_held` is set from the same variable, which `Attach` reads. The task's test did not ask for these cases. - follow-up: A holder whose entry is lost lets a second run start   The task sets this aside, and the author's account names it. A run that already has the turn never looks at the file again, and `Attach` does nothing where its entry is missing. If `check-turns.json` is deleted or edited while a check runs, the next waiting run takes the turn beside it. The error for an unreadable file (`Read` in `src/Salon.Engine/CheckTurn.cs`) tells the person to "Mend the file or delete it", which can lead to exactly this. A later step could have the message say to do so only when no check runs, or have `Attach` write the holder's entry back in first place."

## Files reported changed

- `src/Salon.Engine/CheckTurn.cs`
- `tests/Salon.Engine.Tests/CheckTurnTests.cs`
- `tests/Salon.Engine.Tests/HeadCommandTests.cs`
