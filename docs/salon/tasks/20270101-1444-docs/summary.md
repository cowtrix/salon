---
task: 20270101-1444-docs
address: SAL-TK-1270
workflow: docs
stopped: gate
started: 2027-01-01T03:44:53Z
ended: 2027-01-01T03:46:33Z
branch: sal/tk-1270
base: 9c0da19b3dfbfc98e3029c21dc6a9629e64190ff
tokens: 192334
by-model: claude-opus-5-6=58228, claude-sonnet-5-6=75878
budget: 0
---

# Task 20270101-1444-docs

## Task

> `docs/salon/manual/server-memory.md` tells a reader of a heap dump which capability each type counts under. The server now keeps the board's receipts in memory, and the page does not name their types, so a reading would not know where to put them. Add them.
>
> ## What is there
>
> - `src/Salon.Host/DeskFeed.cs` has the field `_readBoards`, which keeps for each repository the last `BoardReading` and a `Receipted`, a private record of `DeskFeed` with each agent's turns and the agents each post was shown to. Both grow with the board's `receipts.jsonl`.
> - `src/Salon.Engine/ProjectBoard.cs` has `BoardReading` and `BoardReceipts`, which holds the `BoardTurn`s. Find where `BoardTurn` and the posts that a reading holds are declared.
> - In `server-memory.md`, "Which types count under each capability", the second table has three rows for `DeskFeed`. The row for the page names only the types of `Salon.UI`, such as `BoardDetail`, for boards.
>
> ## Wanted
>
> - The table of feeds says that `DeskFeed` holds the board readings and the turns of receipts, by their type names, and that they count under **page**: `DeskFeed` keeps them only to draw the board on the page.
> - The first table, and the sentence below it that says which data types are in `Salon.Core` and which in `Salon.Engine`, stay true. Name the types there if the page's own rules need it for a reader to place them.
> - Look whether anything else in `DeskFeed` that keeps a board's data is missing from the table, and add it in the same way.
> - Change nothing under "Readings" or in the instructions for taking one: the person is filling those in.
>
> It is done when a reader who finds `BoardReading`, `BoardReceipts`, `BoardTurn` or `Receipted` under `DeskFeed` in a heap dump can place it from the page alone, and every type named exists in the code under that name.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I added the board's receipt types to the `DeskFeed` row counted under **page** in `docs/salon/manual/server-memory.md`, in the "Which types count under each capability" section.  The row now also names these, each checked against its declaration:  \| Type \| Declared in \| \|---\|---\| \| `BoardReading`, `StandingPost`, `BoardReceipts` \| `src/Salon.Engine/ProjectBoard.cs` \| \| `BoardPost`, `BoardTurn` \| `src/Salon.Core/Board.cs` \| \| `DeskFeed.Receipted` (private, nested) \| `src/Salon.Host/DeskFeed.cs` \|  - **First table:** I left it and the sentence below it unchanged. The feed table already names types that aren't in the first table, such as `BoardDetail`, so a reader can place the new ones from their row. - **Smaller types:** I didn't name `BoardAgent`, `BoardMark`, `BoardShown` or `BoardWithdrawal`. The page already says an unlisted object held by a listed type counts the same way. - **Other board data:** apart from `_boards` (`BoardDetail`, already listed) and `_readBoards`, I found no other `DeskFeed` field that keeps a board's posts or receipts. - **Board settings:** the private record `DeskFeed.Models` holds each repository's `BoardConfig` and agent models. I left it out, because these are settings read from `salon.json` rather than the board's data.  I didn't change "Readings" or the instructions for taking one. I placed the types by reading the code, not from a heap dump. | 75878 | d6a69c88 |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 116456 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `ACF917A978FD6256`

## Tool calls

- write attempt 1: `read_file` 9, `search_files` 6
- review attempt 1: `read_file` 6, `search_files` 5

## Friction

None the log has.

## Files reported changed

- `docs/salon/manual/server-memory.md`
