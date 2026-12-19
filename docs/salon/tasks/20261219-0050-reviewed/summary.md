---
task: 20261219-0050-reviewed
address: SAL-TK-576
workflow: reviewed
steps: SAL-PL-51i
stopped: reviewed
started: 2026-12-18T13:50:15Z
ended: 2026-12-18T14:16:58Z
branch: sal/tk-576
base: 5abe476ed0db0fc68db9806baa4a0f56f8ca818c
tokens: 140898
by-model: claude-opus-5-5=36437, claude-sonnet-5-5=68024
budget: 0
---

# Task 20261219-0050-reviewed

## Task

> Make the page read a repository's board once, at one time, so that no post is ever listed twice.
>
> The fault: `DeskFeed.RefreshBoards` (`src/Salon.Host/DeskFeed.cs:274-292`) builds a board's posts from `store.Active()`, `store.Expired()` and `store.Archived()`. Each of those calls reads `board.jsonl` again and takes its own `now` (`src/Salon.Engine/ProjectBoard.cs`). A post that expires between two of those calls, or is withdrawn by another process between them, is listed twice under one id. The bar's board view keys its list items by post id, so that render fails.
>
> What is wanted:
> - `ProjectBoard` offers one read that returns every post in the log together with the single `now` it was read at. That can be a snapshot of the posts with each one's standing (active, expired or archived), worked out from one read and one `now` using `BoardRules.IsActive`/`IsExpired`/`IsArchived`. Keep `Active`, `Expired`, `Archived`, `Unread`, `Post`, `Withdraw` and the mark as they are, because the rooms and tools use them. A parallel step may page `read_board`, so don't touch `RoomBoard`/`BoardTelling`.
> - `DeskFeed` builds `BoardDetail` from that one read. Each post appears once, in exactly one standing.
> - SAL-CN-14 (`docs/salon/concepts/SAL-CN-14-board.md`) says the person reads, posts and withdraws on a repository's board in the command bar, where a pressed board mark points the bar. Where it still says a part is not built, bring that in line with what is built now: the store, the page, and the lasting agents' turns and tools.
>
> Tests (in `tests/`, beside the existing board and DeskFeed tests):
> - a post listed twice when it expires between reads (use a time provider that moves on between calls, or between the store's reads);
> - a post withdrawn between reads listed twice;
> - the snapshot puts each post in exactly one standing at the time given.
>
> Touch only `src/Salon.Engine/ProjectBoard.cs`, `src/Salon.Host/`, `tests/` and `docs/salon/concepts/`.
>
> Done when the build and the repository's checks pass and the tests above pass.
>
> The step's line, as the user approved it: **Board read in one pass on the page.** `DeskFeed` builds a board's posts from one read of the board's log at one time, so a post that expires or is withdrawn while the page reads the board is listed once, and the command bar does not fail on two posts of one id. A test catches a post listed twice when it expires between reads. SAL-CN-14 says the person reads, posts and withdraws on the board in the command bar. Changes `src/Salon.Engine/ProjectBoard.cs`, `src/Salon.Host/`, `tests/` and `docs/salon/concepts/`.
>
> This is step SAL-PL-51i of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The page now reads a repository's board once, at one time, so a post that expires or is withdrawn during the read is listed only once. The selected tests passed (9 in `ProjectBoardTests`, 7 in `BoardFeedTests`).  **Changes** - **One read:** `ProjectBoard.All()` in `src/Salon.Engine/ProjectBoard.cs` returns every post with its standing (active, expired or archived). It works from one read of the log and one `now`. The other board operations are unchanged. - **Page:** `DeskFeed.RefreshBoards` builds `BoardDetail` from that one read. - **Tests:** one checks that each post gets exactly one standing. Two check that a post is listed once when it expires, or is withdrawn by another writer, while the feed reads the board. - **SAL-CN-14:** it now says the person reads, posts and withdraws on the board in the command bar. The concept says task steps read and post, but they aren't given the board yet, so I added a "Not built yet" line. `SAL-PL-51g` should remove that line when it builds this. - **Plan:** I ticked `SAL-PL-51i`.  **Not verified:** I didn't run the two new double-listing tests against the old code, so that they would fail there is reasoned from the code. I also didn't run a full build or the whole test suite; salon's checks do that next. | 68024 | 929881c5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: New feed tests not run against the old DeskFeed   I could not run the two new BoardFeedTests against the old RefreshBoards, which read Active, Expired and Archived one after another. From the code, they would fail there. The feed's other GetUtcNow calls in Refresh are few, far fewer than the 100 posts. So the stepping clock moves between the old Active() and Expired() reads while posts are still left to expire or be withdrawn, and that gives a duplicate id. The tests also start no process. - follow-up: PostStanding duplicates the page's BoardStanding   ProjectBoard.cs adds PostStanding (Active, Expired, Archived), and DeskFeed.Entry maps it one-to-one onto Salon.UI's BoardStanding. The mapping's `_ =>` arm turns any new value into Archived without a word. The task could not write src/Salon.UI or move the enum to Core, so this is fine for now. A later step could keep one enum in Salon.Core and drop the mapping. | 72874 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,664 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 9, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 3, `test` 1

## Brought up to date

- 5abe476e on sal/pl-51 merged into its work as 3bb0b9fc, and its base from there

## Friction

- waited: 19 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: New feed tests not run against the old DeskFeed   I could not run the two new BoardFeedTests against the old RefreshBoards, which read Active, Expired and Archived one after another. From the code, they would fail there. The feed's other GetUtcNow calls in Refresh are few, far fewer than the 100 posts. So the stepping clock moves between the old Active() and Expired() reads while posts are still left to expire or be withdrawn, and that gives a duplicate id. The tests also start no process. - follow-up: PostStanding duplicates the page's BoardStanding   ProjectBoard.cs adds PostStanding (Active, Expired, Archived), and DeskFeed.Entry maps it one-to-one onto Salon.UI's BoardStanding. The mapping's `_ =>` arm turns any new value into Archived without a word. The task could not write src/Salon.UI or move the enum to Core, so this is fine for now. A later step could keep one enum in Salon.Core and drop the mapping."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `src/Salon.Engine/ProjectBoard.cs`
- `src/Salon.Host/DeskFeed.cs`
- `tests/Salon.Engine.Tests/ProjectBoardTests.cs`
- `tests/Salon.Host.Tests/BoardFeedTests.cs`
