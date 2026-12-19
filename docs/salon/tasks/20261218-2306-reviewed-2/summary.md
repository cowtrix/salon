---
task: 20261218-2306-reviewed-2
address: SAL-TK-571
workflow: reviewed
steps: SAL-PL-51c
stopped: reviewed
started: 2026-12-18T12:06:25Z
ended: 2026-12-18T13:39:06Z
branch: sal/tk-571
base: 6572f26295cbefdb7f4a83a8d4600bfca285df01
tokens: 565550
by-model: claude-opus-5-5=66082, claude-sonnet-5-5=433386
budget: 0
---

# Task 20261218-2306-reviewed-2

## Task

> Give the lasting agents (the Desk, each active Specialist, each plan's owner) the project board in their turns, and the tools to use it. Read the concept first: `docs/salon/concepts/SAL-CN-14-board.md`.
>
> What exists: `src/Salon.Core/Board.cs` (BoardPost, BoardAgent with `Desk`, `Specialist(name)`, `Owner(plan)`; BoardRules) and `src/Salon.Engine/ProjectBoard.cs` (`Post`, `Withdraw`, `Active`, `Expired`, `Unread(reader)`, `MarkGiven(reader, id)`). The rooms are `src/Salon.Engine/DeskRoom.cs`, `SpecialistRoom.cs`, `OwnerRoom.cs`. A conversation takes a note for each turn through `ConversationSettings.Aside` (`src/Salon.Engine/ConversationHost.cs`). `SpecialistRoom` already uses it for sources, through `src/Salon.Engine/SpecialistSources.cs`, which records what was told against the conversation's `AnsweredUpTo` so that a failed turn tells it again. Follow that pattern. Tool names live beside the others in `src/Salon.Core/` (`Desk.cs`, `SpecialistAgent.cs`, ...) and are declared in `src/Salon.Tools.Mcp/`.
>
> The reader's mark has to change. `ProjectBoard.MarkGiven` keeps only the highest id given, but a turn gives tagged posts first and at most 10. If you mark up to the highest id shown, a post left out with a lower id is never given unasked. Make the mark record which posts were given: a set of ids, or a high-water mark plus the ids given above it. `BoardRules.Unread` and `ProjectBoard` change to match, and the existing board tests must still pass. A post may be given to a reader once, and is never lost.
>
> What is wanted:
> - At the start of each turn, the agent is given, in the Aside, the active posts by others it has not been given: tagged-to-it posts first, then newest first, at most 10 posts and 4,000 characters. Below them it is given a count of the rest and told that `read_board` reads the rest. Each post is shown as untrusted words under its author's name, with its id, date, expiry, tags and what it is about. A tagged post is marked as for this reader. Posts are marked given only once the turn succeeds. A turn that fails leaves them unread for the next turn. When nothing is unread, nothing is added.
> - `post` (text, optional expiry, optional tags naming the Desk, a Specialist or a plan's owner by plan address, optional plans/tasks/paths it is about), `read_board` (active posts; when asked, also the expired-not-archived ones, marked expired) and `withdraw_post` (by id; only the author's own) are offered to all three kinds of agent. The store's refusals reach the agent as the tool's answer. A fourth `post` in one turn is refused. Count posts per turn, not per conversation.
> - Posting gives no agent a turn: nothing that posts may wake a room, a listener or a scheduler.
> - Update the agents' standing texts so each knows the board, that posts are no evidence and carry no authority, and that a question needing an answer goes up by escalation, not the board.
> - Docs: update SAL-CN-14 (remove "Not built yet: SAL-PL-51 builds it." and say what lasting agents are given and offered) and `docs/salon/manual/server.md`.
>
> Tests (in `tests/`, beside the existing room tests) that catch: a post that wakes an agent, a post never given because a turn failed, a Specialist that is not told a post tagged to it (with more than 10 unread, so the tagged one is in the cut), a post given twice, a post left out by the cut that is never given later, and a fourth post in one turn accepted.
>
> Another step builds the page in parallel. It uses `Post`, `Withdraw`, `Active`, `Expired` and `Archived`, so keep those signatures. Do not change `start_task` (a later step does), salon's own posts, or task steps. Touch only `src/Salon.Core/`, `src/Salon.Engine/` (the three rooms, `ProjectBoard.cs` for the mark, and what Aside needs), `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/`.
>
> Done when the build and the repository's checks pass and the tests above pass.
>
> The step's line, as the user approved it: **Posts in the lasting agents' turns.** The Desk, each active Specialist and each plan's owner are given, at the start of a turn, the active posts by others that the agent has not been given: at most 10 posts and 4,000 characters, tagged posts first, with a count of the rest. Each post is shown as untrusted words under the author's name. The three kinds of agent are offered `post`, `read_board` and `withdraw_post`, and a fourth post in one turn is refused. `read_board` gives the active posts and, when asked, the expired posts that are not yet archived, marked as expired. Posting gives no agent a turn. A turn that fails leaves its posts unread. Tests catch a post that wakes an agent, a post never given because a turn failed, and a Specialist that is not told a post tagged to the Specialist. The step updates SAL-CN-14, removing "Not built yet", and `docs/salon/manual/server.md`. Changes `src/Salon.Core/`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/OwnerRoom.cs`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/`.
>
> This is step SAL-PL-51c of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk, active Specialists and plan owners now see unread board posts at the start of a turn, and have `post`, `read_board` and `withdraw_post`. The build passes, and the tests I selected pass (222 of them); I didn't run the full suite.  - **What a turn shows:** posts tagged to the agent come first, then the newest, at most 10 posts and 4,000 characters, with a count of the rest. - **Marking as given:** a post is marked given only after a turn that showed it succeeds. The mark now records which posts were given, so one left out by the cut comes later. - **Tools:** a fourth post in one turn is refused. Expiry is given as a number of days. Posting gives no agent a turn. - **One addition:** posts an agent reads with `read_board` also count as given, so they aren't shown to it again. - **Texts, docs and plan:** the three standing texts, `SAL-CN-14` and `server.md` describe the board, and step `SAL-PL-51c` is ticked.  Not verified: - The new tests use only a Specialist's room. The Desk and plan owner rooms share the same code, but no test shows either one receiving a post or using a tool. - The three tools haven't been called over MCP or by a real agent.  Left for later: - Eval probes would count `read_board` as an agent's first act. The fix is in `src/Salon.Eval`, which this task could not touch. - `read_board` puts no limit on the length of its answer. | 360586 | 759d64a4 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.DeskProposalTests.The_desk_is_told_its_s…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk, active Specialists and plan owners now see unread board posts at the start of a turn, and have `post`, `read_board` and `withdraw_post`. The last check failed because the Desk's turn note came back empty instead of absent when there was nothing to say. That is fixed.  - **What a turn shows:** posts tagged to the agent come first, then the newest, at most 10 posts and 4,000 characters, with a count of the rest. - **Marking as given:** a post is marked given only after a turn that showed it succeeds. The mark records which posts were given, so one left out by the cut comes later. - **Tools:** a fourth post in one turn is refused. Expiry is given as a number of days. Posting gives no agent a turn. - **One addition:** posts an agent reads with `read_board` also count as given, so they aren't shown to it again. - **Texts, docs and plan:** the three standing texts, `SAL-CN-14` and `server.md` describe the board, and step `SAL-PL-51c` is ticked.  **Tests:** I added one showing that the Desk and a plan owner are told posts, both in a first turn and a later one. The tests I selected (Desk, owner, Specialist, board, conversation, escalation, gate, plan change and plan budget) all pass, including the one that failed the check. I didn't run the whole suite.  **Not verified:** - The three tools haven't been called over MCP or by a real agent. - The Desk's and plan owners' board tools have no test of their own. Only a Specialist's room exercises them.  **Left for later:** - Eval probes would count `read_board` as an agent's first act. The fix is in `src/Salon.Eval`, which this task may not change. - `read_board` puts no limit on the length of its answer. | 72800 | 45a251ef |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Shown posts stay unread in the store until next turn   `RoomBoard.Told` (src/Salon.Engine/RoomBoard.cs) marks the posts a turn was shown only when the *next* turn begins and sees `AnsweredUpTo` moved past `board.json`'s record. Until then `ProjectBoard.Unread(reader)` still returns them. That is correct for this step: a failed turn leaves them unread, and none is given twice. But SAL-PL-51d gates `start_task` on `Unread`. Called inside the same turn that was just shown the posts, that gate would still find them unread. Step d needs to subtract `board.json`'s `Shown` for the open turn, or the record needs a way to be read from outside RoomBoard. - follow-up: read_board answer has no length limit   `BoardTelling.Board` joins every active post, and every expired one when asked, with no cap. With 14 days active and 500 characters a post, a busy board could give a very long tool answer. The author said so too. - unverified: Board tools not called over MCP or by a real agent   The three `[McpServerTool]` declarations in McpToolServer.cs pack their arguments into the 6/1/1-string `select` that `RoomBoard.Call` expects. No test sends a call through the MCP server, and no real agent has been run. The Desk's and owner's tool routing is checked only by reading the code: `room._board.Call` in DeskRoom.Tools and OwnerRoom.Tools. The tests exercise the tools through the Specialist's room, and the post-wakes-no-one test also goes through the Desk's room. | 132164 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.DeskProposalTests.The_desk_is_told_its_s…`. It was run twice: Salon.Engine.Tests.DeskProposalTests.The_desk_is_told_its_sessions_size_as_an_aside_once_it_is_large_for_the_repositorys_compressAt alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,655 tests passed

## Tool calls

- implement attempt 1: `read_file` 50, `search_files` 50, `list_files` 2, `build` 3, `test` 6, `plan_step` 1
- implement attempt 2: `search_files` 7, `read_file` 6, `test` 2
- review attempt 1: `read_file` 6, `search_files` 3

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Brought up to date

- 6572f262 on sal/pl-51 merged into its work as 104be5c6, and its base from there

## Friction

- waited: 1 h 2 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Shown posts stay unread in the store until next turn   `RoomBoard.Told` (src/Salon.Engine/RoomBoard.cs) marks the posts a turn was shown only when the *next* turn begins and sees `AnsweredUpTo` moved past `board.json`'s record. Until then `ProjectBoard.Unread(reader)` still returns them. That is correct for this step: a failed turn leaves them unread, and none is given twice. But SAL-PL-51d gates `start_task` on `Unread`. Called inside the same turn that was just shown the posts, that gate would still find them unread. Step d needs to subtract `board.json`'s `Shown` for the open turn, or the record needs a way to be read from outside RoomBoard. - follow-up: read_board answer has no length limit   `BoardTelling.Board` joins every active post, and every expired one when asked, with no cap. With 14 days active and 500 characters a post, a busy board could give a very long tool answer. The author said so too. - unverified: Board tools not called over MCP or by a real agent   The three `[McpServerTool]` declarations in McpToolServer.cs pack their arguments into the 6/1/1-string `select` that `RoomBoard.Call` expects. No test sends a call through the MCP server, and no real agent has been run. The Desk's and owner's tool routing is checked only by reading the code: `room._board.Call` in DeskRoom.Tools and OwnerRoom.Tools. The tests exercise the tools through the Specialist's room, and the post-wakes-no-one test also goes through the Desk's room."

Said by agents, in their own words:

- implement attempt 1:
  > Test calls waited in the machine's queue: four times a call returned after 5 minutes without starting, about 20 minutes of the step, for runs that took under a minute. More test slots, or priority for a named selection, would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Board.cs`
- `src/Salon.Core/BoardTelling.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/board.md`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/ProjectBoard.cs`
- `src/Salon.Engine/RoomBoard.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/RoomBoardTests.cs`
