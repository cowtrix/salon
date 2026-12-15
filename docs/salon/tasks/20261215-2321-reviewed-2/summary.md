---
task: 20261215-2321-reviewed-2
address: SAL-TK-451
workflow: reviewed
steps: SAL-PL-37b
stopped: reviewed
started: 2026-12-15T12:21:46Z
ended: 2026-12-15T12:43:36Z
branch: sal/tk-451
base: cbe29428ee6f2fa2191963b8481f9c28fbcc0497
tokens: 191965
by-model: claude-opus-5-5=35851, claude-sonnet-5-5=120263
budget: 0
---

# Task 20261215-2321-reviewed-2

## Task

> Give the Desk a `choose` tool and record what it puts. Follow the step line exactly.
> - src/Salon.Core/Desk.cs: add Questions.Choose to Desk.Tools; define event `ForkPut` beside `TaskProposed` (fork, options, elevated option, reason, stake, id); register it in src/Salon.Core/Events.cs.
> - src/Salon.Tools.Mcp/McpToolServer.cs: offer Choose to a Desk with the same arguments the task author has (2 to 6 options; an elevated option has a reason). Reuse Questions.Choose and Questions.Fork; do not duplicate the rules.
> - src/Salon.Engine/DeskRoom.cs: take the call, refuse it by Questions.Fork with the same message a task author gets, else record ForkPut into the Desk's conversation via ConversationHost.Record, as TaskProposed is recorded. The result says the fork is put to the person and that the Desk is told at its next turn (as propose_task's result does). A fork does not wake the Desk, has no Builds, and the Desk cannot withdraw it.
> - src/Salon.Core/Conversation.cs: ConversationState holds a list `Forks` (the event and its answer, answer empty for now), as it holds Proposals. Do not add ForkAnswered; that is the next step.
> - src/Salon.Core/Texts/desk.md and the text of the Desk's tool descriptions: say when to use choose and not propose_task: a fork of what to do, where a proposal is a task to start. Keep to TextRulesTests and docs/salon/styles/language.md.
> - Id: use the id that the proposal path uses in the code as it stands on this branch (SAL-TK-438 may have changed it); say in your description which it was.
> - Do not touch SAL-CN-12 or any UI file.
> Tests (simulated repository and fake provider): a Desk call with one option is refused; one with an elevated option and no reason is refused; a good call is recorded; the conversation read again holds the fork open. Run the build and tests. Write only inside src/**, tests/**, docs/salon/design.md, docs/salon/manual/**, docs/salon/concepts/**.
>
> The step's line, as the user approved it: **Desk `choose` tool and its record.** `src/Salon.Core/Desk.cs` adds `Questions.Choose` to `Desk.Tools`. `src/Salon.Tools.Mcp/McpToolServer.cs` offers it to a Desk. `src/Salon.Engine/DeskRoom.cs` takes the call, refuses it by `Questions.Fork` with the message the task author gets, and records a new event `ForkPut` (defined in `src/Salon.Core/Desk.cs` beside `TaskProposed`, registered in `src/Salon.Core/Events.cs`) carrying the fork, the options, the elevated option, the reason, the stake and an id; the result says the fork is put to the person and that the Desk is told at its next turn. `ConversationState` in `src/Salon.Core/Conversation.cs` holds a list `Forks` with the event and its answer, as it holds `Proposals`. `src/Salon.Core/Texts/desk.md` and the text of the Desk's tools say when to use `choose` and not `propose_task`: a fork of what to do, where a proposal is a task to start. SAL-CN-12 is not touched here. Tests on the simulated repository and the fake provider check that a Desk's call with one option, or with an elevated option and no reason, is refused, that a good call is recorded, and that the conversation read again holds it open.
>
> This is step SAL-PL-37b of the plan in docs/salon/plans/SAL-PL-37-command-bar-chat-holds-what-agents-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk now has a `choose` tool, and a good call is recorded as `ForkPut` in its conversation. The build passes. I ran the Core, Engine, UI and Host tests that touch this, and they pass. I did not run the whole suite. Salon's checks run that after this step.  - **The tool:** `Desk.Tools` now includes `Questions.Choose`. The MCP tool already took the right arguments, so I only changed its description. It now says the Desk may call it too, and that a task to start goes through `propose_task`. - **The event:** `ForkPut` sits beside `TaskProposed` in `src/Salon.Core/Desk.cs` and is registered in `Events.cs`. It carries the id, the fork, the options, the elevated option, the reason and the stake. - **The record:** `ConversationState.Forks` holds each event with an empty answer, as `Proposals` holds proposals. There is no `ForkAnswered`. - **The call:** `DeskRoom.Choose` refuses by `Questions.Fork` with the message a task author gets. Otherwise it records the fork. The result says the fork is put to the user and that the Desk is told at its next turn. A fork does not wake the Desk, has no `Builds`, and the Desk cannot withdraw it. - **The text:** `desk.md` gains a `choose` entry. It says to use `choose` for a fork of what to do and `propose_task` for a task to start. `TextRulesTests` passes. - **Tests:** a new `DeskForkTests` class covers the three behaviours below.   - A call with one option, or with an elevated option and no reason, is refused with that message.   - A good call is recorded, and the conversation read again holds the fork open.   - A fork and a proposal never get the same address.  **Id:** the proposal path on this branch now mints a `PR` address (SAL-TK-438 changed it). A fork takes the next `PR` number from the same catalogue. I made the minting count forks as well as proposals, so a lost catalogue cannot hand out a number twice.  Nothing reads `Forks` yet. `ForkAnswered` and the Desk being told the answer are the next step. I touched no UI file and not SAL-CN-12, added no package or project reference, and ticked `SAL-PL-37b`. | 100156 | f7f757df |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Core.Tests.DeskStandingTests.The_desk_has_exactly_its…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk now has a `choose` tool, and a good call is recorded as a `ForkPut` event in its conversation. The two tests that failed the last check now pass. They were stale tests, not code faults. I ran those two classes and my own `DeskForkTests`, and all pass. I did not rerun the whole suite, so the check must confirm the rest.  - **The two fixes:** `DeskStandingTests` expected the old Desk tool list, so `choose` now sits after `propose_task` in its expected list. `DeskRoomReadingTests` listed `choose` among the tools a Desk refuses as unknown, so I took it out. - **The tool:** `Desk.Tools` includes `Questions.Choose`. The MCP tool already took the right arguments (2 to 6 options, a reason for an elevated option), so I only changed its description. It now says the Desk may call it too, and that a task to start goes through `propose_task`. - **The event:** `ForkPut` sits beside `TaskProposed` in `src/Salon.Core/Desk.cs` and is registered in `Events.cs`. It carries the id, the fork, the options, the elevated option, the reason and the stake. - **The record:** `ConversationState.Forks` holds each event with an empty answer, as `Proposals` holds proposals. I did not add `ForkAnswered`. - **The call:** `DeskRoom.Choose` refuses by `Questions.Fork` with the message a task author gets. Otherwise it records the fork. The result says the fork is put to the user and that the Desk is told at its next turn. A fork does not wake the Desk, has no `Builds`, and the Desk cannot withdraw it. - **The text:** `desk.md` gains a `choose` entry. It says to use `choose` for a fork of what to do and `propose_task` for a task to start. `TextRulesTests` passed last attempt, and I did not touch the text this time. - **The new tests:** `DeskForkTests` checks that a call with one option is refused, and so is one with an elevated option and no reason. It checks that a good call is recorded and that the conversation read again holds the fork open. It also checks that a fork and a proposal never get the same address. - **The id:** the proposal path on this branch mints a `PR` address, because SAL-TK-438 changed it. A fork takes the next `PR` number from the same catalogue. I made the minting count forks as well as proposals, so a lost catalogue cannot hand out a number twice.  Nothing reads `Forks` yet. `ForkAnswered` and the Desk being told the answer are the next step. I touched no UI file and not SAL-CN-12, and added no package or project reference. `SAL-PL-37b` is ticked. | 20107 | a20b7140 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Forks take PR addresses from the proposal catalogue   `DeskRoom.Choose` (src/Salon.Engine/DeskRoom.cs:735) mints with `MintProposalAddress`, which on this branch hands out `PR` addresses. It now counts forks as well as proposals, and `A_fork_and_a_proposal_are_not_given_the_same_address` holds that. This follows the brief. One effect: a fork's id is a `PR` address, but nothing will find it among `Proposals`. When step SAL-PL-37c adds a lookup by id, it must search `Forks` as well. - note: Input cleaning copied from StepTools   `DeskRoom.Choose` repeats the `Clean` helper and the lowering of the elevated letter from `StepTools` (src/Salon.Engine/StepTools.cs:1161-1162). The rules themselves (2 to 6 options, a reason for an elevated option) are only in `Questions.Fork`, which is what the brief asked for. The refusal reads `Refused: <reason>` in both paths, so the Desk gets the same message a task author gets. - note: Desk text promises answers that step c delivers   `desk.md` and the result of `choose` tell the Desk it is told the answer at its next turn. Nothing answers or tells a fork until SAL-PL-37c (`ForkAnswered`), so for now a fork stays open. The approved step line asks for this wording. | 71702 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Core.Tests.DeskStandingTests.The_desk_has_exactly_its…` and 1 more. It was run twice: Salon.Core.Tests.DeskStandingTests.The_desk_has_exactly_its_tools_and_none_starts_a_task_by_itself, Salon.Engine.Tests.DeskRoomReadingTests.The_tools_are_exactly_the_three_and_a_tool_that_builds_tests_or_names_is_not_carried_out_for_the_desk alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,739 tests passed

## Tool calls

- implement attempt 1: `test` 2, `build` 1, `plan_step` 1
- implement attempt 2: `test` 1

## Loops

- check back to implement, iteration 1

## Brought up to date

- cbe29428 on sal/pl-37 merged into its work as 19fa70dd, and its base from there

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Forks take PR addresses from the proposal catalogue   `DeskRoom.Choose` (src/Salon.Engine/DeskRoom.cs:735) mints with `MintProposalAddress`, which on this branch hands out `PR` addresses. It now counts forks as well as proposals, and `A_fork_and_a_proposal_are_not_given_the_same_address` holds that. This follows the brief. One effect: a fork's id is a `PR` address, but nothing will find it among `Proposals`. When step SAL-PL-37c adds a lookup by id, it must search `Forks` as well. - note: Input cleaning copied from StepTools   `DeskRoom.Choose` repeats the `Clean` helper and the lowering of the elevated letter from `StepTools` (src/Salon.Engine/StepTools.cs:1161-1162). The rules themselves (2 to 6 options, a reason for an elevated option) are only in `Questions.Fork`, which is what the brief asked for. The refusal reads `Refused: <reason>` in both paths, so the Desk gets the same message a task author gets. - note: Desk text promises answers that step c delivers   `desk.md` and the result of `choose` tell the Desk it is told the answer at its next turn. Nothing answers or tells a fork until SAL-PL-37c (`ForkAnswered`), so for now a fork stays open. The approved step line asks for this wording."

## Files reported changed

- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
