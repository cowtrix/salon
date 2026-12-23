---
task: 20261223-2109-reviewed-2
address: SAL-TK-742
workflow: reviewed
steps: SAL-PL-68a
stopped: reviewed
started: 2026-12-23T10:09:39Z
ended: 2026-12-23T10:23:03Z
branch: sal/tk-742
base: a492ed2e53e0458468fd5fd6a7b16ef055c938fc
tokens: 147644
by-model: claude-opus-5-5=41797, claude-sonnet-5-5=64050
budget: 0
---

# Task 20261223-2109-reviewed-2

## Task

> What is wanted: a proposal's claim also names the child process that `TaskLauncher` starts for the task, so `ProposalAnswers.Settle` does not release a claim (and allow a second task) while that child is on its way to writing `TaskStarted`.
>
> Starting files and members:
> - `src/Salon.Core/Desk.cs`, `record ProposalClaimed` (line ~97): add optional `int? ChildProcess` and `DateTimeOffset? ChildStarted` (or an equivalent shape), left out of the JSON when not set, as the other optional members are. `ProposalState.Claim` (line ~305) holds this record. `Conversation.cs` line ~675 already folds each `ProposalClaimed` by replacing `Claim` (and clearing it where `Released`), so a second claim event with the child set replaces the first; `Conversation.cs` needs no change and is outside the territory.
> - `src/Salon.Cli/TaskLauncher.cs`: `StartAsync` (line ~159, already takes `proposal:`) and the private `LaunchAsync` (line ~539) gain an optional callback, called with the child's process id and start time right after `Begin` returns (before reading its output). Use `ProcessIdentity.StartOf(pid)` or the `Process`'s start time, matching how `Claim` records its own start so `ProcessIdentity.IsAlive` compares alike. Leave the other `LaunchAsync` callers alone.
> - `src/Salon.Engine/ForkAnswers.cs`, `ProposalAnswers`: add `Child(host, settings, id, childProcess, childStarted)`, writing with `host.RecordIf` a `ProposalClaimed` with this process's `Process`/`ProcessStarted` and the child set, refused unless the proposal's current `Claim` is this process's (same `Process` and `ProcessStarted`) and not released. Note `Claim`'s predicate refuses where already claimed, so `Child` needs its own. Rewrite `Settle` this way: claimer alive → leave (as now); else look for a started task (`StartedTask`) → found: record it as now (`WaitingProposalStarted` or `ProposalDecided`), whether or not the child lives; not found and the child is recorded and alive → leave the claim; not found and no child alive → release as now. `Stands` compares the claim by value; keep it working with the replaced claim. Update the doc comments of `Claim` and `Settle`.
> - `src/Salon.Cli/MachineCommands.cs`: pass the callback that calls `ProposalAnswers.Child` in `StartHeldAsync` (the `launcher.StartAsync` near line 104), in the approval path of `AnswerAsync` (near line 686), and in the follower's start (the lambda passed to `ProposalAnswers.DecideAsync` near line 785). Change nothing else there.
>
> Settled (do not revisit): the child does not claim (that would change `Program.cs`/`Driver.cs`, off limits here). No time limit: a live child with no task found holds the claim until the child ends (the person's choice 194). No new kind of event. Do not touch `Events.cs`, `Driver.cs`, `Program.cs`, `Acts.cs`, `PlanMoves.cs`, `PlanRechecks.cs`. The few instructions between `Begin` and recording the child remain a window; say so in the manual.
>
> Tests, in `tests/Salon.Engine.Tests/StuckProposalTests.cs` (copy its `Propose`, `Gone`, `StartTaskFor`, and `A_claim_whose_process_still_runs_holds_the_proposal` pattern; use `int.MaxValue` for a dead process and `Environment.ProcessId` with `ProcessIdentity.StartOf` for a live one):
> 1. claimer dead, child alive, no task: `Settle` leaves the claim, `Claim` is refused (no second start);
> 2. claimer dead, child alive or not, and a task's log names the proposal (`StartTaskFor`): `Settle` records that task and the claim is cleared;
> 3. no child, claimer dead: released as before;
> 4. claimer and child both dead, no task: released;
> 5. a claim with no new fields reads and settles as before;
> 6. a raw log line of `proposalClaimed` with the new fields, and one without, both read through the real reader of the Desk's log (write the lines into the log file and read with `ConversationHost.Read`), giving the same claim apart from the child. `tests/Salon.Core.Tests/EventLogFormatTests.cs` is the round-trip test of the log's serializer, for reference. Also test `Child` is refused when the claim is not this process's or was released.
>
> Docs: update the claim's paragraph in `docs/salon/manual/server.md` (lines ~88-91, "An approval first records `ProposalClaimed { Id }`..."): the claim names the starting child, a claim with a live child is left until its task is found, the window that stays, and that an older build reads such a claim as the claimer's alone.
>
> Done when: the build is clean, the tests above pass with the rest of the first tier, and the three `MachineCommands` starts pass the callback.
>
> The step's line, as the user approved it: **Proposal claim names the starting child.** In `src/Salon.Core/Desk.cs`, `ProposalClaimed` gains optional `ChildProcess` and `ChildStarted`, written only where set. In `src/Salon.Cli/TaskLauncher.cs`, `StartAsync` and `LaunchAsync` take an optional callback that is called with the child's process id and start time as soon as `Begin` returns. In `src/Salon.Engine/ForkAnswers.cs`, `ProposalAnswers.Child` records the child on the claim under the log's lock, refused unless the claim is still this process's, and `Settle` follows the choices above. `MachineCommands.cs` passes the callback in `StartHeldAsync`, in the approval path of `AnswerAsync` and in the follower's start (the lambda near `DecideAsync`). Tests in the first tier, copying `tests/Salon.Engine.Tests/StuckProposalTests.cs`: a claim whose claimer has ended and whose child lives is not released and starts no second task; once that child's log names the proposal, `Settle` records the task and clears the claim; a claim with no child and a dead claimer is released as before; a claim whose claimer and child have both ended with no task is released; a claim written without the new fields reads and settles as before; a log line with the new fields reads through the same event reader as a log line without them. Updates the claim's paragraph in `docs/salon/manual/server.md`.
>
> This is step SAL-PL-68a of the plan in docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A proposal's claim now names the child process that `TaskLauncher` starts, and `Settle` leaves a claim whose child is alive until a task is found. The build is clean. The selected tests, `StuckProposalTests` and `EventLogFormatTests`, passed. I did not run the rest of the first tier, which the check step does. I renamed one test after that run (a name-only edit), then rebuilt but did not rerun the tests.  - **Claim record:** `ProposalClaimed` in `Desk.cs` gains `int? ChildProcess` and `DateTimeOffset? ChildStarted`. Both are left out of the JSON when unset. - **Launcher:** `StartAsync` and `LaunchAsync` take an optional `started` callback. It is called with the child's id and start time (from `ProcessIdentity.StartOf(process)`) right after `Begin` returns, before the output is read. Other `LaunchAsync` callers are unchanged. - **`Child`:** `ProposalAnswers.Child` records the child on the claim. It is refused unless the claim is this process's (same `Process` and `ProcessStarted`) and not released. - **`Settle`:** a live claimer still means leave. Otherwise a started task is recorded, as now. With no task, a live child holds the claim, and anything else releases it. `Stands` compares by value and needed no change. - **Doc comments:** I updated those on `Claim` and `Settle`. - **Callers:** `MachineCommands.cs` passes the callback in `StartHeldAsync`, in the approval path of `AnswerAsync` and in the follower's start lambda. - **Manual:** `server.md` now says the claim names the child, a live child holds the claim with no time limit, the window between `Begin` and recording the child remains, and an older build reads such a claim as the claimer's alone.  **Tests:** the new tests in `StuckProposalTests.cs` cover your list, including the "claim with no new fields" case. They include: - a claimer that has ended with a live child and no task; - a task found, both waiting and open; - both processes dead; - `Child` accepted on this process's claim and refused on another process's claim or a released one; - raw log lines read through `ConversationHost.Read`, with and without the new fields.  **Not tested:** the real `Begin`-to-callback path in `TaskLauncher`, because it starts a process.  I added no packages or project references. I did not touch `Events.cs`, `Driver.cs`, `Program.cs`, `Acts.cs`, `PlanMoves.cs` or `PlanRechecks.cs`. I ticked `SAL-PL-68a`. | 64050 | bd51d10d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A launch that times out still releases a live child   In `TaskLauncher.LaunchAsync`, when the child has not printed its driving line within `Patience`, it returns `Done=false, Settled=false` ("It may still be starting"). Then `StartHeldAsync` and the approval path of `AnswerAsync` in `MachineCommands.cs` call `ProposalAnswers.Release` regardless. `Release` checks only `CanClaim`, so it clears a claim whose child was just recorded and may still be running. A later approval could then start a second task. This is the same fault this plan targets, but the step said to change nothing else in `MachineCommands`, so it was out of scope here. A later step could have `Release` (or its callers) leave a claim whose recorded child is alive, the way `Settle` now does. - follow-up: An exception in the child callback releases the claim   The `started` callback runs inside `LaunchAsync`, before the output is read. If `ProposalAnswers.Child` throws (for example, an IO error from `RecordIf`), the exception reaches the caller's `catch { Release; throw; }` while the child keeps running and its output is never read. This is unlikely, but catching and ignoring a failure to record the child (falling back to the claimer-only claim) would keep the start from failing for that reason. - unverified: The path from Begin to the callback is not tested   No first-tier test reaches the call to `started` in `TaskLauncher.LaunchAsync`, or the three `MachineCommands` lambdas that call `ProposalAnswers.Child`, because the launcher starts a real process. I checked them by reading only: all three starts pass the callback with the right host and settings (`desk` twice, and `settings` in the follower's start). | 83594 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,977 tests passed

## Tool calls

- implement attempt 1: `search_files` 10, `read_file` 11, `build` 2, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 4, `test` 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: A launch that times out still releases a live child   In `TaskLauncher.LaunchAsync`, when the child has not printed its driving line within `Patience`, it returns `Done=false, Settled=false` ("It may still be starting"). Then `StartHeldAsync` and the approval path of `AnswerAsync` in `MachineCommands.cs` call `ProposalAnswers.Release` regardless. `Release` checks only `CanClaim`, so it clears a claim whose child was just recorded and may still be running. A later approval could then start a second task. This is the same fault this plan targets, but the step said to change nothing else in `MachineCommands`, so it was out of scope here. A later step could have `Release` (or its callers) leave a claim whose recorded child is alive, the way `Settle` now does. - follow-up: An exception in the child callback releases the claim   The `started` callback runs inside `LaunchAsync`, before the output is read. If `ProposalAnswers.Child` throws (for example, an IO error from `RecordIf`), the exception reaches the caller's `catch { Release; throw; }` while the child keeps running and its output is never read. This is unlikely, but catching and ignoring a failure to record the child (falling back to the claimer-only claim) would keep the start from failing for that reason. - unverified: The path from Begin to the callback is not tested   No first-tier test reaches the call to `started` in `TaskLauncher.LaunchAsync`, or the three `MachineCommands` lambdas that call `ProposalAnswers.Child`, because the launcher starts a real process. I checked them by reading only: all three starts pass the callback with the right host and settings (`desk` twice, and `settings` in the follower's start)."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `tests/Salon.Engine.Tests/StuckProposalTests.cs`
