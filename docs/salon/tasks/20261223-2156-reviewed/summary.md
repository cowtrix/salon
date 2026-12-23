---
task: 20261223-2156-reviewed
address: SAL-TK-748
workflow: reviewed
steps: SAL-PL-68c
stopped: escalated
started: 2026-12-23T10:56:21Z
ended: 2026-12-23T11:12:29Z
branch: sal/tk-748
base: 71d069665577f6df25e808e37475ccaaa44001f0
tokens: 46844
by-model: claude-sonnet-5-5=46844
budget: 0
---

# Task 20261223-2156-reviewed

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
| implement | 1 | claude-sonnet-5-5 | failed: The fault is real, but the fix cannot be made inside the territory. Faults found: for all four acts a child process writes the draft's id (GateSentBack/Retried/LandingRevised via `Detached` commands, or the conversation room), and `LaunchAsync` starts it and returns on its "driving" line or exit, so a claimer that dies after `Begin` leaves a claim whose child may still write the id. `DraftSends.Settle` then finds the id missing and releases it, so the next send goes out twice. Recording the child needs a second `DraftClaimed` event on the standing claim, but the fold in `src/Salon.Core/Conversation.cs:654` applies a `DraftClaimed` only `when d.Sendable`, which needs `Claim is null`. It would ignore the child record. `ProposalClaimed` at line 675 has no such guard. `Conversation.cs` is outside the plan's territory, and no new event kind is allowed. To proceed, add `src/Salon.Core/Conversation.cs` to the territory. Change the fold so a `DraftClaimed` replaces the claim where the draft is current, not ended, and the claim has the same `Process` and `ProcessStarted`. Then I will add `ChildProcess`/`ChildStarted` to `DraftClaimed`, a `DraftSends.Child` callback, an optional `started` parameter on `InterveneAsync` and `SendBackLandingAsync`, the `Settle` rule, the test and the `server.md` paragraph. A separate gap is that a `LaunchAsync` timeout (`Settled` false) returns not-done while the child lives, so `Release` frees a claimer-alive claim. That needs its own step. | 46844 |  |

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 5

## Escalations

- implement: Cannot be done as asked: The fault is real, but the fix cannot be made inside the territory. Faults found: for all four acts a child process writes the draft's id (GateSentBack/Retried/LandingRevised via `Detached` commands, or the conversation room), and `LaunchAsync` starts it and returns on its "driving" line or exit, so a claimer that dies after `Begin` leaves a claim whose child may still write the id. `DraftSends.Settle` then finds the id missing and releases it, so the next send goes out twice. Recording the child needs a second `DraftClaimed` event on the standing claim, but the fold in `src/Salon.Core/Conversation.cs:654` applies a `DraftClaimed` only `when d.Sendable`, which needs `Claim is null`. It would ignore the child record. `ProposalClaimed` at line 675 has no such guard. `Conversation.cs` is outside the plan's territory, and no new event kind is allowed. To proceed, add `src/Salon.Core/Conversation.cs` to the territory. Change the fold so a `DraftClaimed` replaces the claim where the draft is current, not ended, and the claim has the same `Process` and `ProcessStarted`. Then I will add `ChildProcess`/`ChildStarted` to `DraftClaimed`, a `DraftSends.Child` callback, an optional `started` parameter on `InterveneAsync` and `SendBackLandingAsync`, the `Settle` rule, the test and the `server.md` paragraph. A separate gap is that a `LaunchAsync` timeout (`Settled` false) returns not-done while the child lives, so `Release` frees a claimer-alive claim. That needs its own step.

## What the human did

- declined the task: The task keeps the territory it started with, so no retry can write the file the step needs. A new task takes the step.

## Friction

- stopped: implement attempt 1: escalated: "Cannot be done as asked: The fault is real, but the fix cannot be made inside the territory. Faults found: for all four acts a child process writes the draft's id (GateSentBack/Retried/LandingRevised via `Detached` commands, or the conversation room), and `LaunchAsync` starts it and returns on its "driving" line or exit, so a claimer that dies after `Begin` leaves a claim whose child may still write the id. `DraftSends.Settle` then finds the id missing and releases it, so the next send goes out twice. Recording the child needs a second `DraftClaimed` event on the standing claim, but the fold in `src/Salon.Core/Conversation.cs:654` applies a `DraftClaimed` only `when d.Sendable`, which needs `Claim is null`. It would ignore the child record. `ProposalClaimed` at line 675 has no such guard. `Conversation.cs` is outside the plan's territory, and no new event kind is allowed. To proceed, add `src/Salon.Core/Conversation.cs` to the territory. Change the fold so a `DraftClaimed` replaces the claim where the draft is current, not ended, and the claim has the same `Process` and `ProcessStarted`. Then I will add `ChildProcess`/`ChildStarted` to `DraftClaimed`, a `DraftSends.Child` callback, an optional `started` parameter on `InterveneAsync` and `SendBackLandingAsync`, the `Settle` rule, the test and the `server.md` paragraph. A separate gap is that a `LaunchAsync` timeout (`Settled` false) returns not-done while the child lives, so `Release` frees a claimer-alive claim. That needs its own step."
- waited: implement attempt 1: the escalation stood 15 min until it was acted on

## Files reported changed

- `src/Salon.Core/Desk.cs`
