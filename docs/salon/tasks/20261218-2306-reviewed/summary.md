---
task: 20261218-2306-reviewed
address: SAL-TK-570
workflow: reviewed
steps: SAL-PL-51b
stopped: reviewed
started: 2026-12-18T12:06:20Z
ended: 2026-12-18T13:34:09Z
branch: sal/tk-570
base: 14626fa1c00f63f6cadcfefc067bf1454dca8982
tokens: 540329
by-model: claude-opus-5-5=70621, claude-sonnet-5-5=399087
budget: 0
---

# Task 20261218-2306-reviewed

## Task

> Put each repository's project board (concept SAL-CN-14, `docs/salon/concepts/SAL-CN-14-board.md`) on the page, read and written in the command bar.
>
> What exists: the store is built. `src/Salon.Core/Board.cs` (BoardPost, BoardAgent, BoardRules) and `src/Salon.Engine/ProjectBoard.cs` (`Post`, `Withdraw`, `Active`, `Expired`, `Archived`; one log per repository under `boards/` in the data folder; config `BoardConfig` from `SalonConfig`). Use that API as it is. Another step is changing the reader marks in `ProjectBoard.cs`/`Board.cs` at the same time, so do not change those two files. The page side is made up so far: `NodeKind.Board` (`src/Salon.Core/WorldView.cs`), `BoardDetail(IReadOnlyList<WorldMessage>)` and `IWorldFeed.Board` (`src/Salon.UI/IWorldFeed.cs`), `DeskFeed.Board` returning null (`src/Salon.Host/DeskFeed.cs:214`), boards added only by `src/Salon.Mock/MockWorld.cs`/`Scenes.cs`, and `src/Salon.UI/World/WorldColumn.razor:360` drawing a board's messages in the right-hand column through `ConversationView Board="true"`.
>
> What is wanted:
> - `DeskFeed` gives every repository one board node (a mark on the plane at the repository's level, and a row of the list) and answers its posts. Reshape `BoardDetail` as you need: each post with its author (as `BoardAgent.ToString()` names it), text, date, expiry, tags and what it is about, and whether it is active, expired (expiry passed or withdrawn, with which) or archived.
> - Pressing the board's mark points the command bar at the board (as it does for the Desk or a Specialist: see `src/Salon.UI/Layout/CommandBar.razor`, `SentMoves.MessageTo`, `ITaskCommands.SendAsync`). There the person reads the posts, and what the person sends is a post by `BoardAgent.Person` with the default expiry and no tags. The bar gains no field. The person can withdraw any post from there. Posts are shown as their authors' words, not salon's. Expired posts are marked as expired. Archived posts are folded behind a disclosure, closed by default, and reachable.
> - `WorldColumn.razor` stops drawing a board's messages in the right-hand column. A conversation takes place in the command bar (`docs/salon/styles/layout.md`). The column may say what the board is, with no messages.
> - The board never shows that it waits on the person: no waiting mark, no count in what waits, no notice.
> - Bring `MockWorld`/`Scenes` boards to the new shape so the made-up scenes still draw.
> - Docs: add the board to "Where each thing is read and answered" in `docs/salon/styles/layout.md`, and describe it in `docs/salon/manual/page.md`.
>
> Tests (in `tests/`, beside the existing UI/Host tests) that catch: a post made in the bar that the board does not then hold (through the feed, against a real `ProjectBoard` in a temporary data folder), and an archived post that the person cannot reach. Also cover a withdrawal from the bar and that the board node never reports waiting on the person.
>
> Touch only `src/Salon.Host/`, `src/Salon.UI/`, `src/Salon.Mock/`, `tests/`, `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`. Agents' tools and turn delivery belong to other steps.
>
> Done when the build and the repository's checks pass, the tests above pass, and the page shows a board's posts in the command bar and nowhere in the right-hand column.
>
> The step's line, as the user approved it: **Board on the page.** `src/Salon.Host/DeskFeed.cs` answers each repository's board, and the board is a mark on the plane and a row of the list. Pressing the mark points the command bar at the board, where the person reads posts, posts, and withdraws a post. Expired posts are marked as expired, and archived posts are folded away behind a disclosure. `src/Salon.UI/World/WorldColumn.razor` stops drawing a board's messages in the right-hand column, which keeps the rule of `docs/salon/styles/layout.md` that a conversation takes place in the command bar. The step adds the board to that document's "Where each thing is read and answered" and to `docs/salon/manual/page.md`. The board shows no sign of waiting on the person. Tests catch a post made in the bar that the board does not then hold, and an archived post that the person cannot reach. Changes `src/Salon.Host/`, `src/Salon.UI/`, `src/Salon.Mock/`, `tests/`, `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`.
>
> This is step SAL-PL-51b of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Each repository now has a board on the page, read and written in the command bar, and SAL-PL-51b is ticked.  - **The board:** pressing its mark points the bar at it. What you send becomes a post, you can withdraw any post, and archived posts are folded under a closed "Archived" disclosure. - **The right-hand column:** it no longer draws a board's posts, and now offers a "Message" button for the board. - **Waiting:** the board never shows as waiting on you. - **The rest:** the mock scenes, the layout document and the manual follow. I added host and UI tests, and updated old tests that expected posts in the column.  **Checks:** the build passes. The full test run had one failure, the rule that flags untiered tests that start processes: names in my new host test matched helpers that do. After renaming them, the build, that rule and the board's host tests pass. I didn't run the full suite again after that rename.  **Not checked:** I haven't looked at the board in a browser, so its layout and styling are unseen.  **Left to do:** the board concept (SAL-CN-14) still says the page part isn't built, and this step couldn't edit it. | 399087 | 4b0c599e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A board's posts are read in three passes   `DeskFeed.RefreshBoards` builds a `BoardDetail` from `store.Active()`, `store.Expired()` and `store.Archived()`. Each call reads `board.jsonl` again and takes its own `now`. A post can expire between two of these reads, or be withdrawn by another process between them. It is then listed twice with the same id. `BoardView` keys its `<li>` by `post.Id`, and Blazor throws when two siblings share a key, so the bar would fail for that render. The window is milliseconds wide. A fix that keeps to this step's files is to take each id once, for example with `DistinctBy(p => p.Id)` after the concatenation. Another is a single read in `ProjectBoard` that sorts each post into its standing, which is a change for the step that owns `ProjectBoard.cs`. - follow-up: SAL-CN-14 does not yet say the board is on the page   The concept still says the page side is not built. The task limited this step to Host, UI, Mock, tests and two docs, so the author was right to leave it. SAL-PL-51c updates SAL-CN-14 and can say then that the board is read and written in the command bar. | 141242 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,653 tests passed

## Tool calls

- implement attempt 1: `read_file` 50, `search_files` 53, `build` 5, `test` 9, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 10, `search_files` 4, `build` 1, `look` 2, `test` 1

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 2 part(s)."
- waited: 1 h 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A board's posts are read in three passes   `DeskFeed.RefreshBoards` builds a `BoardDetail` from `store.Active()`, `store.Expired()` and `store.Archived()`. Each call reads `board.jsonl` again and takes its own `now`. A post can expire between two of these reads, or be withdrawn by another process between them. It is then listed twice with the same id. `BoardView` keys its `<li>` by `post.Id`, and Blazor throws when two siblings share a key, so the bar would fail for that render. The window is milliseconds wide. A fix that keeps to this step's files is to take each id once, for example with `DistinctBy(p => p.Id)` after the concatenation. Another is a single read in `ProjectBoard` that sorts each post into its standing, which is a change for the step that owns `ProjectBoard.cs`. - follow-up: SAL-CN-14 does not yet say the board is on the page   The concept still says the page side is not built. The task limited this step to Host, UI, Mock, tests and two docs, so the author was right to leave it. SAL-PL-51c updates SAL-CN-14 and can say then that the board is read and written in the command bar."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FreshCommands.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/ITaskCommands.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/BoardView.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/BoardFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/TaskQuestionChatTests.cs`
- `tests/Salon.UI.Tests/BoardBarTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
