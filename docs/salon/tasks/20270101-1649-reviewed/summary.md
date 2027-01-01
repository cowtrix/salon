---
task: 20270101-1649-reviewed
address: SAL-TK-1277
workflow: reviewed
stopped: gate
started: 2027-01-01T05:49:48Z
ended: 2027-01-01T05:58:59Z
branch: sal/tk-1277
base: cff24150866d041bceb82ae3622035171d4c10d6
tokens: 224526
by-model: claude-opus-5-6=68555, claude-sonnet-5-6=87416
budget: 0
---

# Task 20270101-1649-reviewed

## Task

> The server draws each repository's project board again every 500 ms, whether or not anything changed. Two parts of that work grow for good, because posts and recorded turns are never deleted. Make a pass over an unchanged board do neither. Both were found by reading the code; nothing was measured.
>
> **1. The turns since a post was given**
> - `RefreshBoards` in `src/Salon.Host/DeskFeed.cs` calls `Entry` for every post, archived ones too. For each agent tagged or given the post, `Entry` calls `BoardRules.Delivery` (`src/Salon.Core/Board.cs`), which walks all of that agent's recorded turns. A pass so costs posts times agents times turns.
> - The private record `Receipted` in `DeskFeed.cs` is already built again only when the receipts were read again. Let it also hold, for each post and agent, the time the post was first given and the place of that turn among the agent's turns. The turns since are then a subtraction.
> - Keep one rule for what counts as given, not a second copy beside `Delivery`. `Delivery` is also used by tests in `tests/Salon.Core.Tests/BoardTests.cs` and `tests/Salon.Engine.Tests/RoomBoardTests.cs`.
>
> **2. The posts**
> - `ProjectBoard.ReadingSince` (`src/Salon.Engine/ProjectBoard.cs`) reads and parses the whole of `board.jsonl` on every call, through `All()` and `Read()`. Its private method `Receipts` already avoids that for `receipts.jsonl`: it parses again only where the file's length has changed.
> - Do the same for the posts. `board.jsonl` is only appended to as well; a withdrawal is a line of its own.
>
> **To stay as it is**
> - What the page shows: every post, its standing, the agents listed and their order, the times and the counts.
> - A post's standing, and whether a post is still to be given, depend on the time and on the marks. Work them out at every pass: a post must still expire on the page with no new line in any file.
> - The order of the reads in `ReadingSince`, marks first and posts last, for the reason its comment gives. The length is taken before the file is read, as `Receipts` does.
> - The formats of `board.jsonl`, `marks.json` and `receipts.jsonl`, and how marks are kept.
>
> **Tests**
> - Copy `The_turns_are_parsed_again_only_once_more_have_been_written` in `tests/Salon.Engine.Tests/ProjectBoardTests.cs` for the posts: not parsed again where nothing was written, and read again after a new post and after a withdrawal.
> - In `tests/Salon.Host.Tests/BoardFeedTests.cs`, a post that expires between two refreshes, with nothing written, is shown as expired. `A_receipt_and_each_later_turn_reach_the_page_with_no_new_post` and the two tests in which a post changes while the board is read must still pass.
> - `A_post_is_given_when_the_agents_first_turn_shown_it_says_and_its_later_turns_are_counted` in `BoardTests.cs` holds the rule: the first turn that was shown the post counts, and Specialists' names that differ only in case are one agent.
>
> **Done when** the tests pass and your closing account says, with the members that show it, what a pass over an unchanged board still does.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A pass over an unchanged board now neither walks the recorded turns for each post nor parses `board.jsonl`. The build passes, and so do the selected first-tier tests, including the two new ones and the existing ones the task named.  **What changed** - **Turns since a post was given:** the new `BoardHistory.Of` (`src/Salon.Core/Board.cs`) records an agent's turn count, and for each post the time and place of the first turn shown it. That is now the only rule for what counts as given. `Receipted.Of` builds it only when the receipts are read again, and "turns since" is a subtraction. - **`Delivery`:** the old signature is kept for the existing tests and goes through the same rule. - **Posts:** `ProjectBoard.ReadingSince` keeps the parsed posts (`BoardLog`) while the log's length is unchanged. The order of the reads is as before. - **Tests:** one shows the posts are parsed again only after a new post or a withdrawal. The other shows a post expiring on the page with nothing written.  **What a pass over an unchanged board still does**  `DeskFeed.RefreshBoards` does this for each repository that isn't missing: - **`ProjectBoard.ReadingSince`:**   - `Marks` reads and parses the whole of `marks.json`.   - `Receipts` and `Log` each check their file's length.   - `Standing` works out every post's standing against the clock, archived posts too. - **`DeskFeed.Entry`, for every post:**   - It finds the tagged agents and the others shown the post.   - For each one it calls `BoardRules.Delivery`, which is a lookup. For an agent not given the post, it also checks the post and the mark.   - It sorts the others and builds a new `BoardEntry`. - **`DeskFeed.Signature`:** it builds a string for both the previous and the new board, including every post's text and receipts, and compares them.  So a pass still grows with the number of posts and listed agents, though no longer with the number of turns. I've reported this as a follow-up.  **One edge that differs:** if `board.jsonl` becomes unreadable after it has been read, but its length can still be checked, the page keeps showing the cached posts. It reports no problem until the length changes. `receipts.jsonl` already behaves this way.  **Not verified:** nothing was measured, so I can't say how much faster a pass is. I didn't run the process tier, since nothing that starts git, salon or a server changed. The manual needs no change. | 87416 | a866b2dc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: server-memory.md does not name BoardLog or BoardHistory   The `DeskFeed` page row in `docs/salon/manual/server-memory.md` ("Which types count under each capability") lists what a `BoardReading` holds by type name, and says `DeskFeed.Receipted` "indexes those turns". A reading now also holds a `BoardLog`, which is what keeps the `BoardPost`s from one pass to the next, and `Receipted` holds a `BoardHistory` for each agent with its `BoardGiving`s, no longer the turns themselves. The page's rule that an unlisted object counts as its listed holder does still places them under page, so nothing there is counted wrongly. Naming the types would keep the row as complete as SAL-TK-1270 made it. | 137110 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,908 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 4, `build` 1, `test` 1
- review attempt 1: `read_file` 10, `search_files` 4, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: server-memory.md does not name BoardLog or BoardHistory   The `DeskFeed` page row in `docs/salon/manual/server-memory.md` ("Which types count under each capability") lists what a `BoardReading` holds by type name, and says `DeskFeed.Receipted` "indexes those turns". A reading now also holds a `BoardLog`, which is what keeps the `BoardPost`s from one pass to the next, and `Receipted` holds a `BoardHistory` for each agent with its `BoardGiving`s, no longer the turns themselves. The page's rule that an unlisted object counts as its listed holder does still places them under page, so nothing there is counted wrongly. Naming the types would keep the row as complete as SAL-TK-1270 made it."

## Files reported changed

- `src/Salon.Core/Board.cs`
- `src/Salon.Engine/ProjectBoard.cs`
- `src/Salon.Host/DeskFeed.cs`
- `tests/Salon.Engine.Tests/ProjectBoardTests.cs`
- `tests/Salon.Host.Tests/BoardFeedTests.cs`
