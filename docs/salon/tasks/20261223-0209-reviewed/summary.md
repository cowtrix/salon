---
task: 20261223-0209-reviewed
address: SAL-TK-685
workflow: reviewed
steps: SAL-PL-65b
stopped: reviewed
started: 2026-12-22T15:10:13Z
ended: 2026-12-22T15:28:50Z
branch: sal/tk-685
base: 6ee7fd85cd0b554b157ab4bed37ac7928fd70c28
tokens: 230413
by-model: claude-opus-5-5=58946, claude-sonnet-5-5=112521
budget: 0
---

# Task 20261223-0209-reviewed

## Task

> Build a read-only reader that says which approved Desk proposals have finished waiting (due) and which are to be held. Step a, already merged on this branch, gave the Desk's log what this needs:
> - `TaskProposed.After`;
> - `ProposalDecided.Waiting`;
> - the events `WaitingProposalStarted`, `ProposalHeld` and `ProposalDropped`;
> - on `Proposal` (`src/Salon.Core/Desk.cs`): `Waiting`, `Held` and `Dropped`, folded in `Conversation.cs`.
>
> This step only reads. It records nothing and starts nothing. Later steps cover the rest, so leave them alone:
> - plan step addresses (`SAL-PL-n` plus a letter) are step c;
> - `propose_task`'s `after` is step d;
> - approval is step e;
> - the host follower that records `ProposalHeld` and starts tasks is step f.
>
> Pattern to follow: `src/Salon.Engine/RetryWaits.cs`.
> - It is made by `RetryWaitsFactory` in `src/Salon.Engine/Factories.cs` (~line 103) and registered in `src/Salon.Engine/EngineServices.cs` (~line 46).
> - It reads tasks through `TaskStates`: `archive.TaskIdOf(address)`, then `_tasks.Read(id)`, then `IsMerged` / `EndedUnmerged`. Parse an address with `Addresses.Parse`.
> - `TestEngine.RetryWaits(...)` in `tests/Salon.Engine.Tests/TestEngine.cs` (~line 50) shows how tests build it. `tests/Salon.Engine.Tests/RetryWaitTests.cs` shows simulated archives.
>
> Reading the Desk's log:
> - Use `ConversationHost.Read(directory)` (`src/Salon.Engine/ConversationHost.cs`).
> - The Desk's directory is `DeskRoom.Folder(dataFolder, repository)` (`src/Salon.Engine/DeskRoom.cs` ~line 142). Give the factory what it needs to reach it.
>
> What to build, in `src/Salon.Engine/ProposalWaits.cs`:
> - `ProposalWaitsFactory` in `Factories.cs`, registered in `EngineServices.cs`.
> - `StateOf(string address)` returns a small result with:
>   - a state: unknown, not done, done, or ended unmerged;
>   - a short reason fit to show the person, such as "SAL-TK-5 was declined".
>
>   Rules for the state:
>   - `SAL-TK-n`: done where the task `IsMerged`; ended unmerged where it `EndedUnmerged`; not done otherwise; unknown where no such task exists.
>   - `SAL-PR-n`: read that proposal in the Desk's log.
>     - Where it has a task (`Decided.TaskId`, set at approval or by `WaitingProposalStarted`), the state is that task's state.
>     - Where it is open or `Waiting` (held or not), it is not done.
>     - Where it was declined, withdrawn or `Dropped`, it ended unmerged.
>     - Where no such proposal exists, it is unknown.
>   - Any other address is unknown for now. Step c adds plan steps. Keep `StateOf` structured so that a third kind can be added beside the two.
> - `Due()`: the proposals that are `Waiting`, not `Dropped`, have no task, have a non-empty `After`, and every address of whose `After` is done. Read a repeated address once.
> - `Held()`: the proposals that are `Waiting`, not yet `Held`, have no task, and have at least one address in `After` that ended unmerged. Hold at once: do not wait for the rest of the list. Each one carries the first such address and its reason, so that step f can record `ProposalHeld { Id, Awaited, Why }` from it.
> - A waiting proposal is never both due and held. An unknown address makes a proposal neither due nor held.
>
> Tests, in `tests/Salon.Engine.Tests/`, on simulated archives and a simulated Desk log. Add a `TestEngine` helper beside `RetryWaits` if that helps.
> - A proposal waiting on a running task is neither due nor held.
> - Once that task merged, the proposal is due.
> - A declined awaited task holds it, with that address and reason.
> - In a chain, where PR-2 waits on PR-1 and PR-1 waits on a running task, PR-2 is not due while PR-1 waits. Once PR-1 has a merged task, PR-2 is due.
> - A proposal with `ProposalHeld` already recorded is not returned by `Held()` again.
> - A proposal waiting on a proposal the person declined (or the Desk withdrew) is held.
> - Open, started and dropped proposals are never returned.
>
> Done when:
> - the solution builds;
> - the new tests and the existing tests pass;
> - the only changes are `ProposalWaits.cs`, `Factories.cs`, `EngineServices.cs` and tests.
>
> Tick step b in `docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md`.
>
> The step's line, as the user approved it: **Reader of the waits of proposals.** `src/Salon.Engine/ProposalWaits.cs` defines `ProposalWaits.Due()`, `ProposalWaits.Held()` and `ProposalWaits.StateOf(address)`, made by a `ProposalWaitsFactory` in `Factories.cs` and registered in `EngineServices.cs`. It reads the Desk's log and the tasks' logs and writes nothing. For `SAL-TK-n` it uses `TaskStates` as `RetryWaits` does. For `SAL-PR-n` it reads that proposal: with a task, that task's state; waiting or open, not done; declined, withdrawn or dropped, ended unmerged. A proposal is due when every address is done, and held when any ended unmerged and no hold is recorded. Tests in `tests/Salon.Engine.Tests/` on simulated archives: a proposal waiting on a task that is still running is neither due nor held; once the task merged it is due; a declined task holds it; a chain of two proposals does not start the second while the first waits; a held proposal that has been held once is not returned again; a proposal waiting on a proposal the person declined is held.
>
> This is step SAL-PL-65b of the plan in docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `ProposalWaits` in `src/Salon.Engine/ProposalWaits.cs`. It reads the Desk's log and the tasks' logs and writes nothing. The new tests pass, as do `TestTierTests`, `RegisteredThingsSourceTests` and `RealUseTests`. I did not run the whole suite, and I did not run a separate build; the test runs built the solution without errors.  - **`StateOf(address)`:** it returns a state (unknown, not done, done or ended unmerged) and a short reason, such as "TST-PR-1 was declined".   - For `SAL-TK-n` it reads the task through `TaskStates`.   - For `SAL-PR-n` it reads the proposal. A dropped, withdrawn or declined proposal ended unmerged. A proposal with a task takes that task's state. An open or waiting proposal is not done.   - Any other address is unknown, and the switch in `StateOf` leaves room for a third kind (step c). - **`Due()`:** it returns the waiting proposals whose `After` addresses are all done. A repeated address is read once. - **`Held()`:** it returns the waiting, not-yet-held proposals with at least one address that ended unmerged. Each comes with the first such address and its reason, as a `ProposalToHold(Id, Awaited, Why)` for step f. - **Wiring:** `ProposalWaitsFactory` is in `Factories.cs` and registered in `EngineServices.cs`. It takes the data folder, the repository name and the repository root. - **Tests:** they are in `tests/Salon.Engine.Tests/ProposalWaitTests.cs`, with a `TestEngine.ProposalWaits` helper. They cover the cases you listed, and unknown addresses (`SAL-TK-9`, `SAL-PR-9`, a plan step) making a proposal neither due nor held. - **Plan:** step `SAL-PL-65b` is ticked.  I added no package or project reference.  For a proposal whose task has ended, the reason names the proposal's address, for example "TST-PR-1 ended without being merged". It does not name the task.  I did not check how plan steps or a `SAL-PR` with a started task behave beyond what these tests cover. | 79805 | 15eb79f7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Registration line is indented one space too far   `src/Salon.Engine/EngineServices.cs:47`: `.AddSingleton<ProposalWaitsFactory>()` has 9 spaces before it, while every other line of the chain has 8. Line it up with the lines around it. - to fix: Due half of the never-returned test passes whatever   `ProposalWaitTests.Open_started_and_dropped_proposals_are_never_returned` declines TST-TK-1 before it records the open, started and dropped proposals. Every address they wait on has ended unmerged, so `Assert.Empty(Due(repo))` would pass even if `Due()` dropped its `p.Waiting` filter. As it stands, nothing tests that `Due()` leaves out an open or dropped proposal. (The chain test does cover a started one.) Check `Due()` with TST-TK-1 merged: an open proposal and a dropped proposal that wait on it must not be due. The `Held()` half can stay as it is, with the task declined. That could mean two scenes, or one test for each function. - follow-up: Unknown plus ended-unmerged address still holds   The task says both 'an unknown address makes a proposal neither due nor held' and 'hold at once: do not wait for the rest of the list'. `Held()` holds a proposal whose list has an address that ended unmerged even when another address is unknown, and `A_declined_awaited_task_holds…` relies on that (TST-TK-7 is unknown). I think this is the better reading. Step d refuses unknown addresses at proposal time, so the case should not come up. The plan's owner may still want to confirm it. | 55074 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed both review items. The 10 `ProposalWaitTests` pass; I ran only that class, not the whole suite or a separate build.  **What the work is now** - **`ProposalWaits`** (`src/Salon.Engine/ProposalWaits.cs`) reads the Desk's log and the tasks' logs and writes nothing. - **`StateOf(address)`** returns a state (unknown, not done, done or ended unmerged) and a short reason, such as "TST-PR-1 was declined".   - `SAL-TK-n` reads the task through `TaskStates`.   - `SAL-PR-n` reads the proposal. With a task, it takes that task's state. Open or waiting means not done. Declined, withdrawn or dropped means ended unmerged.   - Any other address is unknown. The switch leaves room for plan steps (step c).   - When a proposal's task has ended, the reason names the proposal's address, for example "TST-PR-1 ended without being merged". It does not name the task. - **`Due()`** returns the waiting proposals that have no task and whose `After` addresses are all done. A repeated address is read once. - **`Held()`** returns the waiting proposals with no task and no hold recorded yet that have at least one ended-unmerged address. It holds at once, and each result carries the first such address and its reason (`ProposalToHold(Id, Awaited, Why)`) for step f. - **Wiring:** `ProposalWaitsFactory` is in `Factories.cs` and registered in `EngineServices.cs`. A `TestEngine.ProposalWaits` helper builds it for tests. - **Plan:** step `SAL-PL-65b` is ticked. I added no package or project reference.  **What I changed this attempt** - **Indentation:** the registration line in `EngineServices.cs` is now lined up with the others. - **Tests:** I split `Open_started_and_dropped_proposals_are_never_returned` in two. Its `Due()` half now runs with the awaited task merged, so an open or dropped proposal waiting on it would show up if `Due()` stopped filtering on `Waiting`. A new test, `Open_started_and_dropped_proposals_are_never_held`, runs the `Held()` half with the task declined.  **Left open** - Because of the "hold at once" rule, a proposal with one unknown address and one ended-unmerged address is still held. The declined-task test relies on this. Step d refuses unknown addresses at proposal time, so it should not come up, but the plan's owner may want to confirm it. - I did not check how plan steps behave. They are step c. | 32716 | 8acd7268 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Unknown plus ended-unmerged address still holds   Carried over from the last review. `Held()` holds a proposal at once when one address ended unmerged, even if another address is unknown. `A_declined_awaited_task_holds…` relies on this (TST-TK-7 is unknown). The task says both 'hold at once' and 'an unknown address makes a proposal neither due nor held'. Holding at once seems the better reading, and step d refuses unknown addresses when a proposal is made. The plan's owner may still want to confirm this reading. | 62818 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,695 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,696 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 18, `test` 2, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 1, `search_files` 1
- implement attempt 2: `search_files` 2, `read_file` 2, `test` 1, 3 refused
- review attempt 2: `read_file` 3, `search_files` 2, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 2: `edit_file` refused 3 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 2: `edit_file` refused or broken off 3 times for the same selection: "src/Salon.Engine/EngineServices.cs"
- review finding: review attempt 2: passed with findings: "- follow-up: Unknown plus ended-unmerged address still holds   Carried over from the last review. `Held()` holds a proposal at once when one address ended unmerged, even if another address is unknown. `A_declined_awaited_task_holds…` relies on this (TST-TK-7 is unknown). The task says both 'hold at once' and 'an unknown address makes a proposal neither due nor held'. Holding at once seems the better reading, and step d refuses unknown addresses when a proposal is made. The plan's owner may still want to confirm this reading."

## Files reported changed

- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `tests/Salon.Engine.Tests/ProposalWaitTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
