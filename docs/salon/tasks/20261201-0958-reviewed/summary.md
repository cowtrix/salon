---
task: 20261201-0958-reviewed
address: SAL-TK-96
workflow: reviewed
steps: SAL-PL-2e
stopped: reviewed
started: 2026-11-30T22:58:51Z
ended: 2026-11-30T23:21:46Z
branch: sal/tk-96
base: 10c949e183685f2da7da1d283e439cf64814b132
tokens: 450662
budget: 0
---

# Task 20261201-0958-reviewed

## Task

> Why: a plan's owner can be talked to only with `salon plan owner <address> <text>`. The bar on the page talks to a Desk or a task's agent, not to an owner. Steps a to c (an owner's turn sees its plan's branch; `IPlanMoves` and the moves in the right-hand column) are landed.
>
> Where (check against your branch):
> - `src/Salon.Core/WorldView.cs`: `NodeKind.Plan` and `NodeKind.PlanStep` nodes, `PlanNodeId`; a plan sits beneath its repository's Desk, its steps beneath it, and a plan's tasks beneath steps.
> - `src/Salon.UI/WorldSession.cs` `Listener` walks from the selection up through parents to the first thing with `MayBeTalkedTo`. `src/Salon.UI/Layout/CommandBar.razor` sends to it through `ITaskCommands.SendAsync` and draws `IWorldFeed.Conversation(id)` in the panel. `src/Salon.UI/World/WorldColumn.razor` has its own `speaker` switch for the Message button, which names only a Desk, an agent or a task's agent; its `NodeKind.Plan` case shows the moves.
> - `src/Salon.Host/DeskFeed.cs`: makes a Desk talkable, and gives its `Conversation` (who said each line, `Answering`, `Problem`, `Unanswered`), read on a timer. It also reads files such as the Desk's notes for the page, a pattern for the owner's note.
> - `src/Salon.Cli/MachineCommands.cs` `SendAsync` accepts only a Desk's node. `OwnerAsync` in `src/Salon.Cli/Program.cs` is what `salon plan owner` does; `IPlanCommands.OwnerTurnAsync` (`src/Salon.Host/PlanRunner.cs`) gives an owner a turn from the server, and `PlanRunner` also gives turns by itself to owners with something unanswered.
> - `src/Salon.Engine/OwnerRoom.cs` (`Folder`, `Ended`), `OwnerNews.cs`, `PlanNoteFile.cs` (the note; `Folder` and `Read`).
> - `src/Salon.Mock/MockWorld.cs` is the mock host.
>
> What is wanted:
> 1. A plan's node may be talked to.
> 2. `WorldSession.Listener` finds it for the plan and for anything beneath it that has no agent of its own (a step, a task of a step with no talkable agent, and what is inside it). Something beneath that does have a talkable agent still goes to that agent. Show the same in the right-hand column's Message button where it applies.
> 3. A message in the bar is said to the owner (in the owner's conversation, from the user) and the owner is given a turn through `Salon.Host`. As for a Desk, what was said is kept whatever becomes of the turn, and the answer says so truthfully if no turn was given. A plan that has ended has no owner (`OwnerRoom.Ended`): decide from that whether its node may be talked to, and refuse with its reason rather than accept a message that nothing will answer.
> 4. The bar's panel shows the owner's conversation, including salon's lines, and marks a turn under way, a problem and an unanswered message as the Desk's does. The speaker is named as the owner, not as the Desk.
> 5. The note left for the owner is shown read-only on the plan's node. Where there is none, show nothing or say so briefly; where it cannot be read, say why. `Salon.Core` does no I/O, so the host reads it.
>
> Bounds: a page does nothing itself, it asks through an interface in `Salon.UI`, and `Salon.Host` does it with the same engine code the command uses. `Salon.Core` and `Salon.Engine` name nothing of Claude Code. Labels short and usual; explanation goes behind a disclosure. Nothing outside `Salon.UI/Plane/` knows where anything is drawn. Later steps add escalations to the plan's nodes (f) and context size and turn duration to the conversation view (g): do neither here.
>
> Done when: tests cover the listener (plan, step, something beneath with and without an agent of its own) and a message reaching the owner, and all tests pass. A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
>
> The step's line, as the user approved it: The plan's owner may be talked to from the page: a plan's node may be talked to, `WorldSession.Listener` finds it for the plan and for anything beneath it that has no agent of its own, a message in the bar is said to the owner and the owner is given a turn through `Salon.Host`, the bar's panel shows the owner's conversation, and the note left for the owner is shown read-only on the plan's node; tests cover the listener and a message reaching the owner.
>
> This is step SAL-PL-2e of the plan in docs/salon/plans/SAL-PL-2-a-plan-on-the-page-may-be-acted-on.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan's owner can now be talked to from the page. The default test suite passes (ClaudeCode 75, Core 1509, UI 2943, Engine 920, Host 55). The process-tier tests I selected also pass: the new `PlanOwnerHostTests`, `PlanMovesHostTests`, the Desk host tests and `PlanRunnerTests`. I didn't run the other process, slow or live tests.  - **Who is talked to:** a live plan's node, its steps and anything beneath without a talkable agent go to the owner. A talkable agent beneath still gets its own messages. The right-hand column's Message button follows the same rule. - **Sending:** the message is kept in the owner's conversation and the owner is given a turn. If no turn is given, the answer says so. An ended or unapproved plan refuses with its reason. - **Bar:** it shows the owner's conversation, including salon's lines, and names the speaker "Owner of …". - **Note:** it appears read-only on the plan's node. Where there is none, nothing shows; where it can't be read, it says why. The host reads it through a new `OwnerRoom.Note` method.  An ended plan's past conversation isn't shown in the bar, since the plan can no longer be talked to. Its note still shows. `MockWorld` is unchanged because the mock has no plan nodes. | 381998 | 2268979c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Item 1 is done. `DeskFeed.Shown` marks a plan's node as talkable while it is live (`Live = !ended`). The page lists only approved plans (`FolderTaskFeed` drops unapproved ones), so this matches `OwnerRoom.Ended` for finished, declined and unapproved plans. - Item 2 is done. The existing walk in `WorldSession.Listener` now finds the plan for the plan, its step, a task with no talkable agent and that agent; a task with a talkable agent still goes to that agent. `PlanOwnerTests` covers each case. The Message button in `WorldColumn` falls back to the owner, labelled with `WorldSession.SpeakerName`. - Item 3 is done. `MachineCommands.SayToOwnerAsync` checks `OwnerRoom.Ended()` before writing and refuses with its reason. It saves the message as from the user with `ConversationHost.Say`, then gives a turn through `launcher.OwnerTurnAsync`. When no turn is given it answers truthfully: "Said. The owner has not taken its turn: …". This follows `salon plan owner` (`Program.OwnerAsync`). - Item 4 is done. `DeskFeed.Conversation` gives an owner's conversation with the speaker named "Owner", and salon's lines included. It shows a turn under way, a problem and an unanswered message the same way the Desk's does, read on the existing timer through `RefreshOwners`. The bar and panel name the speaker "Owner of <address>". - Item 5 is done. The host reads the owner's note (`OwnerRoom.Note` wraps `PlanNoteFile.Read`) and catches `PlanNoteException` as a problem. `OwnerNotePanel` shows the note read-only as escaped text, says why it cannot be read where it cannot, and shows nothing where there is none. - Tests: the 9 `PlanOwnerTests` and 5 `PlanOwnerHostTests` pass when run here. `PlanOwnerHostTests` is marked `[Trait("Tier", "process")]`. It covers a message reaching the owner and the owner answering, a message kept when no turn is given, refusal of an empty message and of a plan with no owner, a declined plan, and the note being read again. - Minor, not blocking: `Shown` marks a plan's node as talkable even when its repository is missing, while `Notes` and `PlanOf` check `Missing`. A message to such a node is refused with "That cannot be talked to." rather than accepted. | 68664 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 4
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 2

## Budget

- stopped at the budget of plan SAL-PL-2: 1370870 of 1000000 tokens

## What the human did

- had the task go on after it stopped at the repository's limit or its plan's budget

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/OwnerNotePanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
