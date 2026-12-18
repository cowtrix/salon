---
task: 20261218-1428-assembled
address: SAL-TK-539
workflow: assembled
stopped: gate
started: 2026-12-18T03:28:56Z
ended: 2026-12-18T03:38:25Z
branch: sal/tk-539
base: 4e76af121bccf99a7d626a03f301713f3e319a5f
tokens: 327126
by-model: claude-opus-5-5=68123, claude-sonnet-5-5=190880
budget: 0
---

# Task 20261218-1428-assembled

## Task

> A person can write a plain message to a Specialist from the page, and the Specialist takes a turn on it.
>
> Now: the page's command bar offers a message box for a Specialist's conversation and the column offers a Message button, but the server refuses with "That cannot be talked to." `MachineCommands.SendAsync` (src/Salon.Cli/MachineCommands.cs) handles only plans' owners and Desks. This was found by reading the code, so confirm it first.
>
> What exists to reuse: `salon specialist say <repository> <name> <text>` (src/Salon.Cli/Program.cs) records the message and gives a turn. `MachineCommands` already recognises a Specialist's node (`SpecialistOf`, used by `AnswerAsync`), and the page's Retry launches a detached turn through `TaskLauncher.SpecialistRetryAsync`.
>
> Wanted:
> - `SendAsync` to a Specialist's node records the person's message in its conversation, the same way the CLI does, and has it take a turn without holding the page for the turn's length. No second path for what the CLI already does.
> - As for the Desk and owners: an empty message is refused; a message is kept even when no turn can be taken, and the answer says why none was taken (busy, paused, at a spending limit or the provider's usage limit, as the engine words it). A Specialist that is not active or is archived is refused with the reason.
> - Check what follows an answer to a Specialist's question or fork from the page (`AnswerSpecialistAsync`). If it records the answer but gives no turn, give it one the same way.
> - Update docs/salon/manual (server.md, page.md) where they say how a Specialist is written to.
>
> Done when: first-tier tests cover a sent message being recorded and a turn given, the empty, refused and not-taken cases, and the existing Desk and owner behaviour is unchanged; the manual says it can be done from the page.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A message written to a Specialist from the page is now recorded in its conversation and a turn is started for it, without the page waiting for the turn. The build passes and the first-tier test classes I selected pass; I did not run the whole suite or the process tier.  **The problem, confirmed by reading the code:** `SendAsync` handled only plans' owners and Desks, so a Specialist got "That cannot be talked to."  **What happens now** (`src/Salon.Cli/MachineCommands.cs`): - The message is recorded as `salon specialist say` records it, then the existing `salon specialist turn` is started. - An empty message is refused. A Specialist that is not active or is archived is refused with the reason, as is one whose committed definition does not hold. - Where no turn can be taken, the message is kept and the answer reads "Said. <name> has not taken its turn: …". The reasons covered are paused, a failed turn waiting to be retried, a spending limit, the provider's usage limit, or a turn already under way.  **How the reason is found:** the detached command reports success before it knows whether it will take a turn, so the server has to check first. I moved the checks in `TakeTurnAsync` into one function in `SpecialistRoom`, so the command and the page word them the same way.  **Answers to questions and forks** already started a turn, but didn't say when none was taken. They now do, including when the Specialist is mid-turn: "Answered. <name> has not taken its turn: A turn is under way, and the next one answers it."  **Other changes:** - `MachineCommands` now needs the spending limit factory, so its constructor calls in the tests changed. - `server.md` and `page.md` now say a Specialist can be written to from the page. - I added no packages or project references.  **Not verified:** no test starts a real `salon` from a sent message. The test shows the launch is attempted, then runs the turn command inside the test and checks it answers the message. Sending one message on an installed server would confirm the whole path.  **Possible follow-up:** from reading the code, Desk and owner messages seem to have the same gap, where a turn held back after launch is not reported on the page. I left them unchanged. | 190880 | a3eecd5d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Sending to a Specialist matches the CLI's say and turn   `SendAsync` now handles a Specialist's node before plans and Desks (src/Salon.Cli/MachineCommands.cs). It refuses an empty message and refuses a Specialist with no grant, worded by `SpecialistRoom.NothingRuns`, which `say` also uses through the room's constructor. It writes the trimmed message as Human, then starts the detached `specialist turn` through `TaskLauncher.SpecialistTurnAsync`, so there is no second turn path. The spending limit comes from `spending.Listed(...).NewWorkRefusal`, the same way `Factories.cs:148` builds the room's own limit. `TakeTurnAsync` was changed to use `HeldBack`. I checked the order: paused returns before `Settle`, then stopped (unless retrying), then the spending refusal, then the provider's usage limit. That is the same as before. - note: Answers to questions and forks now say why no turn   `AnswerSpecialistAsync` already started a turn. It now goes through `GiveSpecialistTurnAsync` as well, so a turn that is held back is reported ('Answered. X has not taken its turn: …') and no longer launched for nothing. The answer is recorded and the semaphore released before the turn is asked for, so the 'busy' check cannot see the answer's own lock. - note: Tests are real and pass   I ran the three new tests in SpecialistTurnTests (7 cases), plus SpecialistAnswerTests, DeskTests and MachineCommandsTests, on the first tier; all pass. The first test proves the launch was tried by finding the stand-in program's name in the answer. It then runs the turn command inside the test and checks the message is answered, which is acceptable under the project's rule against tests that start salon. The test for messages that get no turn has one row for each reason (paused, busy, failed, spent, provider limit) and checks that the message is kept each time. A broken implementation would fail these tests. - follow-up: Desk and owner turns held back after launch go unreported   The author found the same gap for Desks and owners: their detached turns answer before they know whether they will be held back. The Specialist path now checks first; the other two could get the same check. This task did not ask for it. - unverified: No end-to-end send on a real server   No test sends a message from a started server through a real detached `salon specialist turn`. The process tier was not run, and the change does not alter what starts a process. | 136246 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,472 tests passed

## Tool calls

- implement attempt 1: `search_files` 21, `read_file` 23, `list_files` 3, `build` 1, `test` 1
- review attempt 1: `read_file` 9, `search_files` 8, `test` 2, 1 refused

## Friction

- refused: review attempt 1: `read_file` refused once: "This file has 4 part(s)."
- review finding: review attempt 1: passed with findings: "- note: Sending to a Specialist matches the CLI's say and turn   `SendAsync` now handles a Specialist's node before plans and Desks (src/Salon.Cli/MachineCommands.cs). It refuses an empty message and refuses a Specialist with no grant, worded by `SpecialistRoom.NothingRuns`, which `say` also uses through the room's constructor. It writes the trimmed message as Human, then starts the detached `specialist turn` through `TaskLauncher.SpecialistTurnAsync`, so there is no second turn path. The spending limit comes from `spending.Listed(...).NewWorkRefusal`, the same way `Factories.cs:148` builds the room's own limit. `TakeTurnAsync` was changed to use `HeldBack`. I checked the order: paused returns before `Settle`, then stopped (unless retrying), then the spending refusal, then the provider's usage limit. That is the same as before. - note: Answers to questions and forks now say why no turn   `AnswerSpecialistAsync` already started a turn. It now goes through `GiveSpecialistTurnAsync` as well, so a turn that is held back is reported ('Answered. X has not taken its turn: …') and no longer launched for nothing. The answer is recorded and the semaphore released before the turn is asked for, so the 'busy' check cannot see the answer's own lock. - note: Tests are real and pass   I ran the three new tests in SpecialistTurnTests (7 cases), plus SpecialistAnswerTests, DeskTests and MachineCommandsTests, on the first tier; all pass. The first test proves the launch was tried by finding the stand-in program's name in the answer. It then runs the turn command inside the test and checks the message is answered, which is acceptable under the project's rule against tests that start salon. The test for messages that get no turn has one row for each reason (paused, busy, failed, spent, provider limit) and checks that the message is kept each time. A broken implementation would fail these tests. - follow-up: Desk and owner turns held back after launch go unreported   The author found the same gap for Desks and owners: their detached turns answer before they know whether they will be held back. The Specialist path now checks first; the other two could get the same check. This task did not ask for it. - unverified: No end-to-end send on a real server   No test sends a message from a started server through a real detached `salon specialist turn`. The process tier was not run, and the change does not alter what starts a process."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/SpecialistAnswerTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
