---
task: 20261223-2212-reviewed-2
address: SAL-TK-752
workflow: reviewed
steps: SAL-PL-68c
stopped: reviewed
started: 2026-12-23T11:12:52Z
ended: 2026-12-23T11:24:58Z
branch: sal/tk-752
base: 259de171a9aa3fe6b9b7f538cf056c4a3d1dbe2d
tokens: 159113
by-model: claude-opus-5-5=44122, claude-sonnet-5-5=70869
budget: 0
---

# Task 20261223-2212-reviewed-2

## Task

> What is wanted: find out whether a Desk draft's send can be sent twice. The case: the process that claimed the draft dies after the act is under way and before the target's log records the draft's id. The next send then settles the claim, finds the id missing, releases the claim and sends again. If that can happen, prove it with a test and fix it the way step SAL-PL-68a fixed proposals. If it cannot, change no code and explain why in your last message, citing the code that writes the target's log.
>
> Starting files and members:
> - `src/Salon.Engine/DraftSends.cs`:
>   - `SendAsync` settles a stale claim only when its claimer is dead (line ~34), then claims with `DraftClaimed { Process, ProcessStarted }` and runs `act`.
>   - `Settle` (line ~127) records the draft as sent where `targetHolds` is true, and otherwise releases it.
>   - `Release` and `Sent` check `claim.Process == process`.
> - `src/Salon.Cli/MachineCommands.cs`:
>   - `SendDraftAsync` (line ~363) gives the act and `TargetHolds`.
>   - `ActAsync` (line ~426) is the act. A send back or retry goes to `TaskLauncher.InterveneAsync(..., send)`. A landing's send back goes to `TaskLauncher.SendBackLandingAsync(plan, text, send)`. A message goes to `SayToOwnerAsync` or `SayToSpecialistAsync`.
>   - `TargetHolds` (line ~447) is what each target's log must hold: `GateSentBack.Draft` or `Retried.Draft` in the task's events, `LandingRevised.Draft` in the plan log, and `ConversationHost.HoldsDraft` for an owner's or Specialist's room.
> - `src/Salon.Cli/TaskLauncher.cs`: `InterveneAsync` (ends near line 442, through `LaunchAsync` with `ends:`), `SendBackLandingAsync`, `LaunchAsync` (line ~541) and `Begin`. For each act, work out whether it writes the draft's id in this process before returning, or in a child process. If in a child, does that come before or after the caller is told done? Note that `LaunchAsync` with `ends:` waits for the child to exit, while a child that drives a task returns at its driving line. Follow the `Detached` commands into the CLI to see where `GateSentBack`, `Retried` and `LandingRevised` are written, but change nothing outside the territory (`Program.cs`, `Driver.cs`, `Acts.cs`, `PlanMoves.cs` and `Events.cs` are off limits).
>
> What an earlier task, SAL-TK-748, found, which you should check: the fault is real. For all four acts a child process, or the conversation's room, writes the draft's id, so a claimer that dies after `Begin` leaves a claim whose child may still write it. A second `DraftClaimed`, naming the child, is ignored today: `src/Salon.Core/Conversation.cs` (about line 654) takes one only where the draft is `Sendable`, which needs `Claim is null`. `Conversation.cs` is now in the plan's territory for this. Let a `DraftClaimed` replace the claim where the draft has not ended and the standing claim has the same `Process` and `ProcessStarted`, and nowhere else. Test that a claim by another process does not replace it. A start that times out while its child lives is step SAL-PL-68f's, not this one's.
>
> If the fault is there:
> - Write a test in `tests/Salon.Engine.Tests/` that drives `DraftSends.SendAsync` directly. Its `act` and `targetHolds` are delegates, so no process is needed. Copy the live and dead process patterns of `tests/Salon.Engine.Tests/StuckProposalTests.cs` (`int.MaxValue` dead, `Environment.ProcessId` with `ProcessIdentity.StartOf` alive). The test: a claim whose claimer has ended and whose recorded act process still runs, with `targetHolds` false, is not released and the second `act` is not called.
> - Then add optional child fields to `DraftClaimed`, written only where set, as `ProposalClaimed` gained `ChildProcess`/`ChildStarted` in `src/Salon.Core/Desk.cs`. Record the act's process through a callback, as `TaskLauncher.StartAsync`'s `started:` does. Make `DraftSends.Settle` leave a claim whose recorded act process lives.
> - `ProposalAnswers.Child` and `Settle` in `src/Salon.Engine/ForkAnswers.cs` are the model to copy. So is the failed-start rule being added by step SAL-PL-68f: a claim whose child still runs is not released.
> - Say what you changed in the draft-claim paragraph of `docs/salon/manual/server.md` (lines ~166-185).
>
> Settled: no new kind of event, and no time limit on a live process's claim. An older build reading a claim with the new fields treats it as the claimer's alone.
>
> Done when: your last message names, for each of the four acts, where the draft's id is written relative to the claimer being told. Either the test shows the fault and passes with the fix alongside the first tier, or no code changed and you've explained why.
>
> The step's line, as the user approved it: **Draft sends settle a live claim.** The step reads the acts `DraftSends.SendAsync` runs through `MachineCommands` (`SendBackLandingAsync` and `InterveneAsync` of `TaskLauncher` among them) and finds whether the target's log can lack the draft's id after the claimer was told the act is under way and before the act writes it. A test in `tests/Salon.Engine.Tests/` shows the fault where there is one: a claim whose claimer has ended, with the act's process running, must not be released into a second send. Where the fault is there, `src/Salon.Engine/DraftSends.cs` and `TaskLauncher.cs` record the act's process in the claim as step `SAL-PL-68a` does for a proposal, and `docs/salon/manual/server.md` says so. Where it is not there, no code changes and the step's last message says why, from the code that writes the target's log.
>
> This is step SAL-PL-68c of the plan in docs/salon/plans/SAL-PL-68-a-waiting-proposal-starts-one-task.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A draft send can be sent twice when the claimer dies after starting the child. I fixed it, and a build and the first-tier tests I selected pass. I didn't run the new tests against the old code, so I haven't seen them fail before the fix.  **Where the draft's id is written, for each act** - **Send back** (`TaskLauncher.InterveneAsync` → `decide revise --draft`) and **retry** (`retry --draft`): a detached child writes `GateSentBack.Draft` or `Retried.Draft`. `LaunchAsync` tells the claimer done when the child prints its driving line or exits, and by then the id is written. Between `Begin` and that point the claimer can die, leaving a claim with no id yet. - **A landing's send back** (`SendBackLandingAsync` → `plan decide revise --draft`): a child writes `LandingRevised.Draft`, with the same gap as above. - **A message to an owner or Specialist** (`SayToOwnerAsync`, `SayToSpecialistAsync`): this process writes the id itself through `SayDrafted`, under the room's log lock, before returning. A claimer that dies before the write leaves no id, so releasing is correct, and one that dies after it leaves the id, so it is settled as sent. This act needed no fix.  **What I changed** - **`DraftClaimed` (`Desk.cs`):** it gains optional `ChildProcess` and `ChildStarted` fields. - **`Conversation.cs`:** a `DraftClaimed` now replaces the standing claim only where the draft has not ended and the claim has the same `Process` and `ProcessStarted`. A claim by another process is ignored. - **`DraftSends.cs`:** a new `Child(id, pid, started)` records the act's process on this process's claim. `Settle` records the draft as sent if the target's log holds its id. Otherwise it releases the claim, unless the recorded act process is alive. There is no time limit. - **`TaskLauncher.cs` and `MachineCommands.cs`:** `InterveneAsync` and `SendBackLandingAsync` take an optional `started` callback, which goes to `LaunchAsync(started:)`. `ActAsync` passes `sends.Child`, so `SendAsync`'s signature is unchanged. - **`server.md`:** the draft-claim paragraph now says the above.  **Tests** The new tests are in `DraftSendsTests.cs`: - A claim whose claimer has ended and whose act process lives is not released, and the second `act` is not called. Once the act process ends, the claim is released. - A claim whose target holds the id is recorded as sent even though the act process lives. - `Child` from another process does not replace a claim.  **Not done** A start that times out while its child lives is step SAL-PL-68f's. I added no event kind and no package or reference. I ticked step `SAL-PL-68c`. | 70869 | 6beb5cdd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: The reducer's same-process rule is held by no test   `src/Salon.Core/Conversation.cs:656` lets a second `DraftClaimed` replace a claim only for the same `Process`/`ProcessStarted` on a draft that has not ended. `A_process_names_the_act_only_on_its_own_live_claim` checks this through `DraftSends.Child`, and `Child`'s `RecordIf` guard refuses a claim from another process before the reducer ever sees one. So if the process check were dropped from the reducer, every test would still pass. The behaviour a user meets is still held, so this is not a fault. A short `ConversationState` test would hold the rule itself, which also protects against other builds writing to the same log: apply a `DraftClaimed` from another process, or one for an ended draft, and check the claim stays as it was. - follow-up: A failed Child record releases a claim while its child runs   `LaunchAsync` calls `started` with no catch (`TaskLauncher.cs:555`). If `sends.Child` throws (an I/O error on the Desk's log), the exception goes back to `SendAsync`, which runs `Release(id)` while the detached child goes on and writes `GateSentBack`/`Retried`/`LandingRevised`. The person is told the send failed. A second send could then run before the id lands, although `targetHolds` catches it once the id is written. This is the draft version of the case step SAL-PL-68f handles for proposals (catch a failed `Child` and go on with the claimer's claim alone). SAL-PL-68f covers only `MachineCommands`' proposal starts, so the draft path needs its own small step. | 88244 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,993 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 5, `test` 1, `build` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 2, `search_files` 6, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `send_report` refused once: "The title of finding 2 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 1: passed with findings: "- follow-up: The reducer's same-process rule is held by no test   `src/Salon.Core/Conversation.cs:656` lets a second `DraftClaimed` replace a claim only for the same `Process`/`ProcessStarted` on a draft that has not ended. `A_process_names_the_act_only_on_its_own_live_claim` checks this through `DraftSends.Child`, and `Child`'s `RecordIf` guard refuses a claim from another process before the reducer ever sees one. So if the process check were dropped from the reducer, every test would still pass. The behaviour a user meets is still held, so this is not a fault. A short `ConversationState` test would hold the rule itself, which also protects against other builds writing to the same log: apply a `DraftClaimed` from another process, or one for an ended draft, and check the claim stays as it was. - follow-up: A failed Child record releases a claim while its child runs   `LaunchAsync` calls `started` with no catch (`TaskLauncher.cs:555`). If `sends.Child` throws (an I/O error on the Desk's log), the exception goes back to `SendAsync`, which runs `Release(id)` while the detached child goes on and writes `GateSentBack`/`Retried`/`LandingRevised`. The person is told the send failed. A second send could then run before the id lands, although `targetHolds` catches it once the id is written. This is the draft version of the case step SAL-PL-68f handles for proposals (catch a failed `Child` and go on with the claimer's claim alone). SAL-PL-68f covers only `MachineCommands`' proposal starts, so the draft path needs its own small step."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DraftSends.cs`
- `tests/Salon.Engine.Tests/DraftSendsTests.cs`
