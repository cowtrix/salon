---
task: 20270101-2312-assembled
address: SAL-TK-1300
workflow: assembled
stopped: gate
started: 2027-01-01T12:12:37Z
ended: 2027-01-01T12:31:17Z
branch: sal/tk-1300
base: d23e06dcd5faff3b8a62dae67dad231f49194cc8
tokens: 295307
by-model: claude-opus-5-6=87284, claude-sonnet-5-6=120739
budget: 0
---

# Task 20270101-2312-assembled

## Task

> Make the posts that a lasting agent reads with `read_board` count as shown in that turn, so that they no longer hold a Specialist's `start_task`.
>
> ## The fault
>
> The Specialist `page` was new and had about 90 unread posts on the project board. Its first `start_task` was refused 15 times before a task started, by its own account. Each refusal shows at most 10 posts and 4,000 characters, marks those as shown, and the next call answers with the next ones. The Specialist read posts with `read_board` meanwhile, but that counts for nothing, so the same posts were shown to it again by refusals. Any new Specialist meets this, as no post has been given to it yet.
>
> What follows was found by reading the code. Nothing was run.
>
> ## Where
>
> - `src/Salon.Engine/RoomBoard.cs`
>   - `BoardCalls.Read` answers a page and marks nothing. `BoardCalls` is shared: a lasting agent calls it through `RoomBoard.Call`, and an authoring step of a task through `src/Salon.Engine/StepTools.cs`.
>   - `RoomBoard.Untold` picks the posts that hold a start, leaves out those in `Kept.Shown` of the turn under way, and records what it shows with `Showing`.
>   - `RoomBoard.Close` makes the receipt and the mark from that record once the turn has succeeded.
> - `src/Salon.Core/BoardTelling.cs`: `Page` makes the text of a page and returns only the text. `Turn` returns the text and the ids it gave.
> - `src/Salon.Core/Texts/specialist-untold.md`: the text of the refusal.
>
> ## What is wanted
>
> 1. Where a lasting agent (the Desk, a Specialist, a plan's owner) calls `read_board` in a turn, the active posts that the answer printed are recorded as shown by that turn, in the same record as the posts of `Told` and `Untold`, with the time they were shown.
> 2. So a later `start_task` of the same turn is not held by them, and they are marked given, with a receipt, when the turn ends and has succeeded. A turn that fails gives none of them, as now.
> 3. Only posts that are unread to the agent are recorded: not its own, not one already given, and not one this turn has been shown already. No post stands twice in the record. Expired posts are never recorded.
> 4. Only posts that the answer really printed count. Those that the limits of the page left out stay unread.
> 5. Steps of tasks are as before: they have no receipts and no marks.
> 6. Where the record cannot be written, or the board cannot be read, the agent gets an answer or a refusal as it does today. No post may count as shown that the agent was not answered with.
> 7. The refusal's text says in one short sentence that posts read with `read_board` in this turn count too, so that an agent with many unread posts may page through the board instead of calling `start_task` again and again. Name the tool by a placeholder filled from `BoardTools.Read`, as `startTool` is.
>
> Keep as it is: which posts hold a start, the limits of a page and of a turn's posts, what a turn is told at its beginning, and that a board that cannot be read stops no start. Do not start a new Specialist at the current posts: older posts may hold warnings that still apply.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-14-board.md`, "The lasting agents": the items "Given", "Receipts", "Read" and "Before a dispatch". Two sentences say the opposite of what is wanted: "Reading marks nothing given: a post read here and not told in a turn is told at a later one." and "Reading a post with `read_board` counts as neither given nor shown."
> - `docs/salon/manual/server.md`, the item "Unread posts first."
> - The comment above `BoardCalls.Read`.
>
> Change only these passages.
>
> ## How to tell it is done
>
> Tests beside those in `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`, such as `A_post_the_specialist_was_not_told_of_stops_a_start_once`, `A_post_a_refused_start_shows_gets_a_receipt_timed_when_it_was_shown` and `Posts_a_refused_start_answered_with_are_given_only_where_the_turn_succeeds`, show that:
>
> - a post read with `read_board` in the turn does not hold a start of that turn;
> - a post that the page left out still holds it;
> - with more unread posts than one refusal shows, paging through the board with `before` and then calling `start_task` once starts the task;
> - a post read in a turn that succeeds is given, with a receipt timed when it was read, and is not told at the next turn;
> - a post read in a turn that fails is told again, and holds a start again;
> - a post both told or refused with and then read has one entry in the receipt;
> - an expired post that was read gets no receipt;
> - `read_board` by a step of a task leaves no mark and no receipt.
>
> The existing tests of the board and of dispatch pass. Where one of them asserts that reading marks nothing for a lasting agent, change it and say so in the summary.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Posts that the Desk, a Specialist or a plan's owner reads with `read_board` now count as shown in that turn. A Specialist with a large backlog can page through the board and then call `start_task` once.  The build passes, and so do the selected board, dispatch and text-rule tests (82 in all, the new ones among them). `build` and `test` in the `check` step run the full first tier. I didn't run the `process` tier, as nothing I changed starts git, salon or a server.  **What changed** - **Recording:** `BoardTelling.Page` now also returns the ids of the posts it printed. `RoomBoard` records the unread, active ones this turn hasn't been shown yet, with the time they were shown. The existing end-of-turn step then gives them with a receipt only if the turn succeeds. - **Failures:** if the record can't be written, the agent still gets its page and the posts stay unread. - **Steps of tasks:** they record and mark nothing, as before. - **Refusal text:** one new sentence in `specialist-untold.md`: "Posts you read with `read_board` in this turn count too, so you may page through the board instead of calling `start_task` again and again." - **Documents:** I updated the "Given", "Read" and "Before a dispatch" items of SAL-CN-14, the "Unread posts first" item in `server.md`, and the comment above `BoardCalls.Read`. "Receipts" needed no change.  **Tests** - I removed `Reading_the_board_marks_nothing_given` from `RoomBoardTests.cs`, which asserted the old behaviour. The new tests in `SpecialistDispatchTests.cs` replace it. - I added a `read_board` call to an existing test in `StepBoardTests.cs`, to show that a step leaves no mark and no receipt. - I added one test you didn't list: a page is still answered when it can't be recorded.  This applies to the Desk and plan owners too: a post they read in a successful turn is no longer told to them at the next one. | 120739 | 9870039f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: specialist.md does not say that reading the board counts   src/Salon.Core/Texts/specialist.md, "Your tasks", still tells a Specialist only to make the same `start_task` call again, and that salon "answers with the next ones first" where there are more posts than one answer shows. A Specialist learns that posts read with `read_board` count too only from its first refusal (specialist-untold.md). One sentence there, with the tool named by a placeholder, would let a new Specialist page through the board before its first start. The task asked for the refusal's text only, so this change is complete without it. | 174568 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,103 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 9, `build` 1, `test` 1
- review attempt 1: `read_file` 12, `search_files` 11, `test` 1, 1 refused

## Friction

- waited: 6 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: specialist.md does not say that reading the board counts   src/Salon.Core/Texts/specialist.md, "Your tasks", still tells a Specialist only to make the same `start_task` call again, and that salon "answers with the next ones first" where there are more posts than one answer shows. A Specialist learns that posts read with `read_board` count too only from its first refusal (specialist-untold.md). One sentence there, with the tool named by a placeholder, would let a new Specialist page through the board before its first start. The task asked for the refusal's text only, so this change is complete without it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/BoardTelling.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist-untold.md`
- `src/Salon.Engine/RoomBoard.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/RoomBoardTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.Engine.Tests/StepBoardTests.cs`
