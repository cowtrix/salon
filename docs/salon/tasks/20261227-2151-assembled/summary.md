---
task: 20261227-2151-assembled
address: SAL-TK-1045
workflow: assembled
stopped: gate
started: 2026-12-27T10:51:06Z
ended: 2026-12-27T12:01:55Z
branch: sal/tk-1045
base: 4b6ed1875badcd72e692b96b6946bcb182ba3fc0
tokens: 485077
by-model: claude-opus-5-6=111569, claude-sonnet-5-6=261939
budget: 0
---

# Task 20261227-2151-assembled

## Task

> ## What is wanted
>
> A plan's owner asks for a change to its approved plan with `propose_change`. From the moment that ask is recorded, a step that it touches is not started. Today salon can start the step first, and then refuses the change because the step has started.
>
> What was seen on 27 December 2026: SAL-PL-94g became ready at 10:22:42 UTC and its owner was told. At 10:23:22 the owner asked for a change that drops the step, and gave no brief on purpose, trusting salon to hold the step while the change waits. Only a pause made by hand kept the step from starting. Earlier that day SAL-PL-94f was started in the same way, before its owner could put another step ahead of it.
>
> ## The cause
>
> This was read in the code and not run, so confirm it with a failing test first.
>
> - `PlanRunner.RunOnceAsync` (`src/Salon.Host/PlanRunner.cs`) starts the steps that `scheduler.Next` gives. Only after that does `DoAsync` go over `news.Asks()` and put the owner's change to the person with `news.Propose`.
> - `OwnerNews.Holds` (`src/Salon.Engine/OwnerNews.cs`) decides whether a ready step is held. It looks at whether the owner was told of the step, has briefed it, or has ended its turn. It does not look at an open ask. So when the owner's turn ends, the next round starts the step and then puts the change.
> - Under a pause of the plan, `AskHeld` in `PlanRunner.cs` leaves the ask unsettled, so that it is done after Resume. In the first round after Resume the step again goes first.
> - Once a change is put, all is well: `PlanChange.Holds` in `src/Salon.Core/PlanRun.cs` keeps the scheduler from giving the step, and `PlanTasks` refuses to start it.
>
> ## What is settled
>
> - **The hold belongs in `OwnerNews.Holds`.** Putting the asks before the starts in a round is not enough by itself: the owner's turn runs in another process, and an ask can be recorded after the asks were read and before the step is started. Look at the owner's conversation as it is when the question is asked for each step, since starting an earlier step in the same round takes time.
> - **What an ask touches is worked out as for a change that waits.** `PlanChanges.Read` (`src/Salon.Engine/PlanChanges.cs`) gives `Touched` and `For` from the ask's lines, territory and tokens, as `PlanChanges.Propose` uses them. `PlanChange.Holds` is the rule for a step's letter, and a part such as `a.1` counts as its step (`StepLetters.StepOf`). Use one rule for both, not a second copy.
> - **Which ask counts.** An open ask of kind `Owner.ProposeChange` that the plan's log has not yet put: its `Seq` is above `PlanState.LastAsk`, as `PlanChanges.Withdraw` and `OwnerRoom` judge it. An ask that was put and not yet settled, because the server stopped between the two, holds nothing by itself: the change it became does, or the person has decided that change.
> - **A brief does not free the step.** A step that the owner briefed and then touched with an ask is held.
> - **An owner paused on its own** still has its ask put, and the ask holds its steps until then. Today `Holds` returns early there, before anything about the ask could be seen. For every other step such an owner holds nothing, as now.
> - **A touched step that the owner was not told of yet** is held without telling the owner to brief it. It is told when the step is free and still ready.
> - **Where what an ask touches cannot be read,** hold the plan's steps for that round and do not throw. `RunOnceAsync` starts a step where `Holds` throws. The ask is settled or refused later in the same round, so this cannot hold a step for good.
> - **A refused ask** is settled and told to the owner as now, and its steps are free from the next round. An ask that is taken back, or replaced by another, frees its steps too, except those that the new one touches.
> - **Read a plan against an ask only where such an ask is open.** A round with none does no more reading than today. `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs` counts what a round reads, and must pass unchanged.
>
> ## How to tell that it is done
>
> Tests of the first tier, which have no `Tier` mark, use the simulated repository, and hold each of these:
>
> 1. The owner is told of a ready step, asks for a change that drops or alters it, gives no brief, and its turn ends. The next round does not start the step. It puts the change, and the step stays held while the change waits.
> 2. The same ask is made and the plan is then paused. After Resume, the first round does not start the step and puts the change.
> 3. An ask that is refused when it is put: the owner is told so, as today, and the step starts in a later round.
> 4. In each of the first two, a ready step that the ask does not touch starts as before.
> 5. A step that the owner briefed before it asked is held, and so is a step named only by a `For:` line, and a part of a touched step.
>
> Tests 1, 2 and 3 go through `PlanRunner.RunOnceAsync`, since the fault is in the order of a round. Make 1 and 2 fail on the code as it stands before you mend it, and say in your account that they did.
>
> Patterns to copy:
>
> - `tests/Salon.Engine.Tests/OwnerNewsTests.cs`: how `Holds` is tested, and its private `Runner`.
> - `tests/Salon.Engine.Tests/PlanChangeTests.cs`: `Proposes`, `ToldTurn`, `OwnerTurn` and `TakesBack`, and `The_owner_proposes_a_change_and_is_told_what_the_user_decides`, which runs a round, and records an ask that is refused when it is put.
> - `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs`: a `PlanRunner` with a data folder, which a recorded pause needs. `tests/Salon.Engine.Tests/PauseMovesTests.cs` records and lifts a pause of a plan. Do not change either file. Put a test that needs both in the new file `tests/Salon.Host.Tests/OwnerAskHoldsTests.cs`.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-11-plan-change.md`, "Rules": it says that the steps a change touches do not start "while a change waits". Say that this holds from the owner's asking, before salon has put the change, and through a pause, and that a refused ask frees them.
> - `docs/salon/concepts/SAL-CN-12-plan-owner.md`: "A step is held for that turn only" and, under "Paused", "nothing waits for it" each need this exception.
>
> What agents are told in `propose_change` already promises that the steps do not start, so it needs no change.
>
> ## Outside this task
>
> - How gates are shown. A gate that a change touches is withdrawn when the change is put, as now.
> - A start that was already under way when the owner asked: the ask is then judged against the started step, as now. If you find that a start handed to `StartStepAsync` can still be overtaken by an ask before the task is recorded, say so in your account and do not mend it here.
> - The order of the other work in a round.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A step that its plan's owner has asked to change is no longer started before salon puts the change. Tests 1 and 2 failed on the old code: `TST-PL-1a` was started in both, so the cause in the task is confirmed.  **The fix** - `OwnerNews.Holds` now holds a ready step that an open `propose_change` ask touches, whether or not the owner briefed it. It reads the conversation each time it is asked about a step. - What an ask touches comes from the same reading a change uses, and `PlanChange.Holds` is the one rule for both. - An owner paused on its own now holds the steps its ask touches, and no others. To see the ask, salon now reads that owner's conversation. - If what an ask touches can't be read, the plan's steps are held for that round. - I changed one thing you didn't ask for, in `OwnerRoom`: a replacing ask is now recorded before the old one is settled. Otherwise there was a moment with no open ask, when a step both touch could start. - `SAL-CN-11` and `SAL-CN-12` describe the new rule.  **Tests** The new tests are in `tests/Salon.Host.Tests/OwnerAskHoldsTests.cs`. The last run selected the plan, owner, pause, runner, conversation, tier and architecture tests under the first-tier filter, and all passed. `OwnerNewsCountsTests` and `PauseMovesTests` are unchanged. I did not run the slower tiers.  **Not mended** A start already under way can still be overtaken by an ask, between `Holds` answering and the task being recorded. The change is then refused because the step has started. A start made by hand doesn't look at open asks either. I found both by reading the code, not by running it, and noted them in the report. | 261939 | fcfb5538 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A refused ask does not hold a step named only by `For:`   `PlanChanges.Read` leaves `For` empty in every reading that it refuses: `return new(null, changed.Touched, [], refusals) { Named = looked, Unread = unread }`. So where an open ask would be refused, `OwnerNews.AskedToChange` holds the steps its lines alter, but not a step that only its `For:` line names. That step can start in the same round, before the ask is settled and the owner is told. The task says a refused ask's steps are free from the next round.      The effect is small. The same round refuses the ask, and the step would start one round later anyway. The code also uses `Touched` and `For` as `Read` gives them, as the task settled. To close it, let the refused reading carry `Plans.For(plan, lines)` where the change adds to the territory, and add a row to `OwnerAskHoldsTests` for a refused ask with `For: b`. `A_refused_ask_frees_its_step_and_the_owner_is_told` covers only an altered step. Found by reading, not run. - follow-up: An ask can still overtake a start already handed over   The task put this outside its scope and asked for it to be reported. `PlanRunner.RunOnceAsync` calls `news.Holds(step)` and then `commands.StartStepAsync`. An ask recorded after `Holds` answers and before the task is in the plan's log does not stop the start, because the start looks only at a change already put (`PlanChange.Holds` in the plan's state). The ask is then refused because a task is doing the step. The author reports the same, and that a start made by hand does not look at open asks either. Closing both needs a look at the owner's open asks where the start is recorded, under the plan log's lock. - follow-up: Two new sentences in the concepts could be clearer   `SAL-CN-11`: "Those steps do not start from the owner's asking already, before salon has recorded the change as waiting" is hard to read. Suggested: "This holds from the moment the owner asks, before salon has recorded the change as waiting, and through a pause that keeps salon from recording it."      `SAL-CN-12`: "The owner is told of such a step only once it is free and still ready" is true only of a step the owner was not told of before it asked. In the usual case the owner was told first, and `Holds` does not tell it again once the step is free. Suggested: "Where the owner was not yet told of such a step, it is told once the step is free and still ready." | 223138 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,948 tests passed

## Tool calls

- implement attempt 1: `read_file` 26, `search_files` 21, `test` 7
- review attempt 1: `read_file` 8, `search_files` 8, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 50 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A refused ask does not hold a step named only by `For:`   `PlanChanges.Read` leaves `For` empty in every reading that it refuses: `return new(null, changed.Touched, [], refusals) { Named = looked, Unread = unread }`. So where an open ask would be refused, `OwnerNews.AskedToChange` holds the steps its lines alter, but not a step that only its `For:` line names. That step can start in the same round, before the ask is settled and the owner is told. The task says a refused ask's steps are free from the next round.      The effect is small. The same round refuses the ask, and the step would start one round later anyway. The code also uses `Touched` and `For` as `Read` gives them, as the task settled. To close it, let the refused reading carry `Plans.For(plan, lines)` where the change adds to the territory, and add a row to `OwnerAskHoldsTests` for a refused ask with `For: b`. `A_refused_ask_frees_its_step_and_the_owner_is_told` covers only an altered step. Found by reading, not run. - follow-up: An ask can still overtake a start already handed over   The task put this outside its scope and asked for it to be reported. `PlanRunner.RunOnceAsync` calls `news.Holds(step)` and then `commands.StartStepAsync`. An ask recorded after `Holds` answers and before the task is in the plan's log does not stop the start, because the start looks only at a change already put (`PlanChange.Holds` in the plan's state). The ask is then refused because a task is doing the step. The author reports the same, and that a start made by hand does not look at open asks either. Closing both needs a look at the owner's open asks where the start is recorded, under the plan log's lock. - follow-up: Two new sentences in the concepts could be clearer   `SAL-CN-11`: "Those steps do not start from the owner's asking already, before salon has recorded the change as waiting" is hard to read. Suggested: "This holds from the moment the owner asks, before salon has recorded the change as waiting, and through a pause that keeps salon from recording it."      `SAL-CN-12`: "The owner is told of such a step only once it is free and still ready" is true only of a step the owner was not told of before it asked. In the usual case the owner was told first, and `Holds` does not tell it again once the step is free. Suggested: "Where the owner was not yet told of such a step, it is told once the step is free and still ready.""

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `tests/Salon.Host.Tests/OwnerAskHoldsTests.cs`
