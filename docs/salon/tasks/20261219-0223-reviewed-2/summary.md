---
task: 20261219-0223-reviewed-2
address: SAL-TK-584
workflow: reviewed
steps: SAL-PL-51j
stopped: reviewed
started: 2026-12-18T15:23:40Z
ended: 2026-12-18T15:33:24Z
branch: sal/tk-584
base: 27a762c34dee473661bc5f43ec587be50fa9e02f
tokens: 191883
by-model: claude-opus-5-5=28890, claude-sonnet-5-5=134103
budget: 0
---

# Task 20261219-0223-reviewed-2

## Task

> Make `read_board` answer one page at a time, and test the board tools through the MCP server. Read `docs/salon/concepts/SAL-CN-14-board.md` first.
>
> The fault: `BoardTelling.Board` (`src/Salon.Core/BoardTelling.cs:95`) joins every active post, and every expired one when asked, into one answer with no limit. `RoomBoard.Call` (`src/Salon.Engine/RoomBoard.cs`) carries out `read_board` for the Desk, Specialists and plan owners. The tools are declared in `src/Salon.Tools.Mcp/McpToolServer.cs`, which packs the arguments into the `select` list that `RoomBoard.Call` reads.
>
> What is wanted:
> - `read_board` answers at most 10 posts and 4,000 characters, newest first. With the answer comes a count of the posts not shown and exactly how to ask for the next page: a new optional argument such as the id to read before. The expired-but-not-archived posts asked for come in the same pages, marked expired. A single post is at most 500 characters, so a page always holds at least one post, and every post is reachable by following the pages. A page reads the board as it stands when that page is asked for. Posts may arrive or expire between pages: none may be skipped by paging, and newer posts are simply not on older pages.
> - Show each post as the turn's telling does (untrusted words under the author's name, with id, date, expiry, tags and what it is about), reusing `BoardTelling`. `read_board` marks nothing given.
> - Declare the new argument in `McpToolServer.cs` and the tool's description, and update the board text the agents read (`Texts`, `BoardTelling.Standing`).
>
> Tests (in `tests/`):
> - Through the MCP server (see the existing tests of `McpToolServer`), send `post`, `read_board` and `withdraw_post` for the Desk and for a plan's owner, and check each reaches that room's board and answers.
> - An answer over 10 posts or 4,000 characters.
> - A post that no page reaches, with many long posts, both with and without expired posts asked for.
> - Paging that stays correct when a post arrives between pages.
>
> Docs: update SAL-CN-14 on how `read_board` answers.
>
> Touch only `src/Salon.Core/`, `src/Salon.Engine/`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/concepts/`. Another step is adding salon's own posts in `PlanLog`/`PlanDeclines`/`PlanLandings`/`Driver` at the same time, so leave those files alone. Keep `start_task`'s board check (`SpecialistRoom`, `RoomBoard.Told`) working as it is.
>
> Done when the build and the repository's checks pass and the tests above pass.
>
> The step's line, as the user approved it: **read_board answers in pages of 10 posts.** `read_board` answers at most 10 posts and 4,000 characters at a time, newest first, with a count of the rest and how to ask for the next page, in place of every active post at once. Tests send `post`, `read_board` and `withdraw_post` through the MCP server for the Desk and a plan's owner, and catch an answer over the limit and a post that no page reaches. The step updates SAL-CN-14. Changes `src/Salon.Core/`, `src/Salon.Engine/`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/concepts/`.
>
> This is step SAL-PL-51j of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `read_board` now answers one page at a time: at most 10 posts and 4,000 characters, newest first. SAL-PL-51j is ticked.  **What changed** - **Pages:** when older posts are left, the answer counts them and gives the call for the next page: `before` with the oldest post's number, plus `expired` true if expired posts were asked for. The 4,000 characters cover the whole answer, not just the posts. - **Expired posts:** they come in the same pages, marked as expired or withdrawn. - **One read per page:** each page is built from a single read of the board, so a post that expires while the page is being built can't appear twice or be missed. - **Docs and agent text:** I updated SAL-CN-14, the board text agents are given and the tool's description.  **One behaviour change to check:** as the brief asked, `read_board` no longer marks posts as given. Before this, what an agent read counted as given. So a post it has read but not been told of in a turn is still told at a later turn, and can still stop a Specialist's `start_task` once. I didn't change the `start_task` check itself. I replaced the test that expected the old marking with one for the new behaviour.  **Tests:** the build passes, and the test classes I selected pass, including the new ones. - The paging tests are in `RoomBoardTests`. They cover the post count, the character limit with and without expired posts, and a post arriving between pages. - The new `McpBoardTests` sends `post`, `read_board` and `withdraw_post` through the MCP server in a Desk's turn and a plan owner's turn. It opens a server, so it's marked `process` and the task's `test` check won't run it.  I didn't run the whole suite; salon's checks do that next. | 134103 | 55ed3482 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: McpBoardTests runs only in the process tier   `tests/Salon.Engine.Tests/McpBoardTests.cs` starts `McpToolServer`, so `TestTierTests` requires the `process` trait, and the task's `test` check never runs it. I ran it by hand with everyTier, together with RoomBoardTests, TestTierTests and RealUseTests: all 49 passed. The paging itself is also tested in the first tier, in RoomBoardTests. | 57780 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,686 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 19, `list_files` 2, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 4, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: McpBoardTests runs only in the process tier   `tests/Salon.Engine.Tests/McpBoardTests.cs` starts `McpToolServer`, so `TestTierTests` requires the `process` trait, and the task's `test` check never runs it. I ran it by hand with everyTier, together with RoomBoardTests, TestTierTests and RealUseTests: all 49 passed. The paging itself is also tested in the first tier, in RoomBoardTests."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `src/Salon.Core/BoardTelling.cs`
- `src/Salon.Core/Texts/board.md`
- `src/Salon.Engine/RoomBoard.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/McpBoardTests.cs`
- `tests/Salon.Engine.Tests/RoomBoardTests.cs`
