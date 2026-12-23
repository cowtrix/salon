---
task: 20261223-2250-reviewed
address: SAL-TK-756
workflow: reviewed
steps: SAL-PL-68h
stopped: reviewed
started: 2026-12-23T11:50:30Z
ended: 2026-12-23T12:01:15Z
branch: sal/tk-756
base: 51b6674ef4f8de56dbd654e89ea74ea9b360d76d
tokens: 115987
by-model: claude-opus-5-5=32567, claude-sonnet-5-5=50853
budget: 0
---

# Task 20261223-2250-reviewed

## Task

> What is wanted: when a Desk draft's send fails, times out or throws while the act's process still runs, the claim is not released. Instead the claimer gives up its share: it writes the claim again with `Process = 0`, keeping the act's process. The next send settles that claim once the act's process has ended, even while the claimer (the server) runs on. A failure to record the act's process never fails the send.
>
> Starting files and members:
> - `src/Salon.Engine/DraftSends.cs`:
>   - `SendAsync` (lines ~34-63) settles a stale claim only where `!ProcessIdentity.IsAlive(stale.Process, stale.ProcessStarted)`. Make a `Process` of 0 count as no claimer explicitly, as `ProposalAnswers.Settle` does with `stale.Process > 0 &&`; do not rely on what `IsAlive(0, …)` returns. `SendAsync` also calls `Release(id)` in its `catch` and on `!done.Done`.
>   - `Child` (line ~125) records the act's process. Catch `IOException`, `UnauthorizedAccessException`, `SalonSetupException` and `System.Text.Json.JsonException` there and return false, so nothing escapes into `TaskLauncher.LaunchAsync` (which calls `started` with no catch, line ~555) while the act's process runs unread.
>   - `Release` (line ~136): replace it with the rule above. With no act's process recorded, or one that has ended, write `DraftReleased` as now. Where the act's process lives, rewrite the claim with `Process = 0`, `ProcessStarted = null`, the same `Holder`, `Text`, `ChildProcess` and `ChildStarted`. Do this under the log's lock (`RecordIf`). Repeat until the claim is released, kept, or no longer this process's, so that a process ending between the steps leaves no claim naming this process.
>   - `Settle` (line ~145) already leaves a claim whose act's process lives. Keep that.
> - `src/Salon.Engine/ForkAnswers.cs`, `ProposalAnswers.Release` (line ~112): this is the model, from step SAL-PL-68f. Step SAL-PL-68g is changing it at the same time to loop; copy the idea and leave that file alone.
> - `src/Salon.Core/Conversation.cs`, the `DraftClaimed` arms (lines ~654-657). The second arm lets a `DraftClaimed` replace a claim only for the same `Process`/`ProcessStarted`, so it ignores the `Process = 0` record. Let it also accept a record with `Process = 0` whose `ChildProcess`/`ChildStarted` match the current claim's. It must still refuse a `DraftClaimed` of another live claimer.
> - `src/Salon.Core/Desk.cs`, `record DraftClaimed` (line ~214): update the comment on `Process` to say that zero also marks a claim its claimer gave up while the act's process runs.
>
> Tests, in `tests/Salon.Engine.Tests/DraftSendsTests.cs`. Copy its setup and `A_process_names_the_act_only_on_its_own_live_claim`. `SendAsync`'s `act` and `targetHolds` are delegates, so make the `act` call `sends.Child(...)` and then return not done or throw. For a live act's process use `Environment.ProcessId` with `ProcessIdentity.StartOf`. For one that really ends, start a short-lived child as `tests/Salon.Engine.Tests/ProcessEnderTests.cs` lines ~12-20 do, then kill it and wait for it to exit.
> 1. A failed send, and a throwing one, over a claim whose act's process lives: the draft stays claimed with `Process = 0`, and a second send is refused as "being sent" without calling `act`.
> 2. Your case: the claimer is still running (a second `DraftSends` with the same process stands for the server). The act's process ends without the id being written (`targetHolds` false). The next send goes ahead and calls `act` once.
> 3. An act's process that has ended, or none recorded: released as before.
> 4. In the fold, tested by recording events directly (`TestEngine.Conversations().Record`) and reading the state: a `DraftClaimed` of another live process does not replace the claim; the `Process = 0` record with the matching child does; one with a different child does not.
> 5. `Child` that fails (if a malformed log can make `RecordIf` throw) returns false and the send goes on. If no test can reach it, say so.
>
> Docs: in the draft-claim paragraph of `docs/salon/manual/server.md` (lines ~166-190, which step c changed), one or two sentences: a failed or timed-out send leaves a claim whose act's process still runs, with no claimer, and the next send settles it once that process ends.
>
> Settled: no new kind of event, no time limit, and no change to `Events.cs`, `Driver.cs`, `Program.cs` or `ForkAnswers.cs`.
>
> Done when: these tests pass with the rest of the first tier, and no path of `SendAsync` leaves a claim naming this process after it returns.
>
> The step's line, as the user approved it: **Failed draft send keeps live claim.** In `src/Salon.Engine/DraftSends.cs`, where the act of `SendAsync` is not done or throws, the claim is released only where no act's process is recorded on it or that process has ended. Where the act's process still runs (as after the launcher's minute runs out), the claimer gives up its share, as step `SAL-PL-68f` does for a proposal: it writes the claim again with `Process = 0` and the act's process kept, and the settling of the next send takes a `Process` of 0 as no claimer, so the claim is settled once the act's process ends. The fold in `src/Salon.Core/Conversation.cs` accepts that record over the claim it replaces, which its same-process rule now ignores, and still refuses a second `DraftClaimed` of another live claimer. A failure of `DraftSends.Child` to record the act's process is caught, and the send goes on with the claim of the claimer alone. Tests in `tests/Salon.Engine.Tests/` beside the tests of `DraftSends`: a failed send over a claim whose act's process lives leaves it claimed with no claimer, and a second send is refused; with the claimer still running, once that act's process ends without writing the draft's id, the next send goes ahead; one whose act's process has ended, or that has none, is released as before; a second `DraftClaimed` of another process does not replace the claim in the fold, tested by recording it directly.
>
> This is step SAL-PL-68h of the plan in docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A failed, throwing or timed-out draft send no longer releases the claim while the act's process still runs. The claimer gives up its share instead, and the next send settles the claim once that process ends. The run of `DraftSendsTests`, `TestTierTests` and `ConversationTests` passed with every tier on, including the new process-tier test. I did not run the rest of the first tier; the workflow's checks do that.  - **`src/Salon.Engine/DraftSends.cs`**:   - `SendAsync` now counts a claim with `Process` 0 as having no claimer, written out as `stale.Process > 0 &&`.   - `Release` loops. It writes `DraftReleased` where no act's process is recorded or it has ended, all under the log's lock. Where that process lives, it rewrites the claim with `Process = 0` and the act's process kept. It stops when the claim is released, kept, or no longer this process's.   - `Child` catches `IOException`, `UnauthorizedAccessException`, `SalonSetupException` and `JsonException` and returns false. - **`src/Salon.Core/Conversation.cs`**: the second `DraftClaimed` arm also accepts a record with `Process = 0` whose `ChildProcess`/`ChildStarted` match the current claim's. A `DraftClaimed` of another live claimer is still refused. - **`src/Salon.Core/Desk.cs`**: the comment on `Process` now says zero also marks a claim its claimer gave up. - **`docs/salon/manual/server.md`**: added the failed-send sentences to the draft-claim paragraph, and the new replacement rule. - **Tests** (in `DraftSendsTests.cs`):   - A failed send and a throwing one each leave the claim with `Process = 0`, and a second send is refused as "being sent" without calling `act`.   - A send over an ended or unrecorded act's process is released.   - The fold test covers another live claimer, a `Process = 0` record with a different child, and one with the matching child.   - The case where the act's process ends is a real short-lived child, killed and waited on. It carries `Tier=process`, because a first-tier test may not start a process. The "ended" cases use `int.MaxValue` as an ended process, as the existing tests do. - **Plan step**: `SAL-PL-68h` is ticked.  The new catch in `Child` has no test. I found no way to make `RecordIf` throw from a first-tier test, so I left it untested rather than write a test that only restates the code.  I added no packages or project references, and left `ForkAnswers.cs` alone. | 50853 | 71bc38d2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Child's new catch has no test   `DraftSends.Child` (src/Salon.Engine/DraftSends.cs) now catches IOException, UnauthorizedAccessException, SalonSetupException and JsonException and returns false. The author found no first-tier way to make `RecordIf` throw, and said so, as the task allowed. So nothing shows that the send goes on when recording the act's process fails. - follow-up: Settling once the act ends runs only in the process tier   Case 2, `A_claim_given_up_while_its_act_ran_is_settled_by_the_next_send_once_the_process_of_the_act_ends_though_the_server_runs_on`, starts a real child, as the task asked, so it carries `Tier=process`. The task's checks never run that tier. I ran it with every tier on and it passed. A first-tier test could record a `Process = 0` claim with an ended child (`int.MaxValue`) straight into the log and show that the next send goes ahead. That would hold the `stale.Process > 0` guard in `SendAsync` from the first tier. | 65134 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,005 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 7, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 2, `search_files` 2, `test` 1

## Brought up to date

- 51b6674e on sal/pl-68 merged into its work as 54731a4b, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: Child's new catch has no test   `DraftSends.Child` (src/Salon.Engine/DraftSends.cs) now catches IOException, UnauthorizedAccessException, SalonSetupException and JsonException and returns false. The author found no first-tier way to make `RecordIf` throw, and said so, as the task allowed. So nothing shows that the send goes on when recording the act's process fails. - follow-up: Settling once the act ends runs only in the process tier   Case 2, `A_claim_given_up_while_its_act_ran_is_settled_by_the_next_send_once_the_process_of_the_act_ends_though_the_server_runs_on`, starts a real child, as the task asked, so it carries `Tier=process`. The task's checks never run that tier. I ran it with every tier on and it passed. A first-tier test could record a `Process = 0` claim with an ended child (`int.MaxValue`) straight into the log and show that the next send goes ahead. That would hold the `stale.Process > 0` guard in `SendAsync` from the first tier."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DraftSends.cs`
- `tests/Salon.Engine.Tests/DraftSendsTests.cs`
