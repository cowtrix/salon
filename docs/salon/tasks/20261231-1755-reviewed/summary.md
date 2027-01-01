---
task: 20261231-1755-reviewed
address: SAL-TK-1218
workflow: reviewed
steps: SAL-PL-113a
stopped: reviewed
started: 2026-12-31T06:55:53Z
ended: 2026-12-31T08:12:37Z
branch: sal/tk-1218
base: 00dc30b7c32af2e153b967f0b6fd8f91cd4b4db1
tokens: 741497
by-model: claude-opus-5-6=214494, claude-sonnet-5-6=312509
budget: 0
---

# Task 20261231-1755-reviewed

## Task

> Start here:
> - `src/Salon.Engine/RoomBoard.cs`, class `RoomBoard`: `Told`, `Untold`, `ShownThisTurn` and the record `Kept` (`board.json`). Today `Told` moves the mark of the turn before, when the next turn begins.
> - `src/Salon.Engine/ConversationHost.cs`: `ConversationSettings` (beside the init properties such as `RenewsWhere`) for the hook, and the end of the private `TurnAsync` to call it. `RunTurnAsync` calls `TurnAsync` from four places (first try, retry after a lost session, second turn of a hand-over, follow-up after a warning), so a hook called inside `TurnAsync` covers all four.
> - `src/Salon.Engine/ProjectBoard.cs`: `Append` (closes off a torn line), `Read`, `Marks`, `MarkGiven`, `Locked`. `Append` is written for `board.jsonl` and its `Line`; the new file needs the same care.
> - `src/Salon.Core/Board.cs`: `BoardPost`, `BoardRules.Make` (sets the new field), `BoardRules.Unread` and `Marked`.
> - The constructors of `DeskRoom`, `OwnerRoom` and `SpecialistRoom`, where `Settings` is built and `_board.Told` is called.
>
> What the code does that is easy to miss:
> - `AnsweredUpTo` does not tell whether a turn succeeded. A hand-over turn with nothing else said succeeds and leaves it unchanged. `ConversationState.EndedWell` (`src/Salon.Core/Conversation.cs`) lists the turns that ended well by number. It leaves out failed, aborted and limited turns. Use it for a record that has a turn number; keep the `AnsweredUpTo` comparison for a record from an older build, which has none.
> - A turn stopped at the provider's limit is no success, whatever `Succeeded` says. Do not call the hook for one.
> - `Told` runs before `TurnStarted` is appended: the turn's number is then `state.Turns + 1`, and `OpenTurn` is null. `Untold` runs during the turn, when `OpenTurn` holds the number. `ShownThisTurn` matches on `AnsweredUpTo` today; match on the turn's number instead, or a hand-over turn can take up the record of another turn.
> - On a turn that begins a session, `Aside` and `Opening` both run, so `Told` runs twice for one turn. The second call must neither write a line nor lose the record.
> - On the second turn of a hand-over, `Aside` is not called, so `Told` does not run and `board.json` holds nothing for that turn. It still counts as a turn since if it succeeds: the hook then writes a line with no posts. The hook therefore needs the turn's number and a time for it from the host. Where `board.json` does hold the turn, use the time kept there, so that a line written again after a crash is the same line. A crash before the hook of a turn that has no record loses that one line; that is accepted.
> - A turn whose board could not be read was shown no post, and still counts as a turn since.
> - `MarkGiven` throws for a post that the board does not have. `Told` filters those out today; the hook must too.
>
> Settled:
> - The order is the line, then the mark, then clearing `board.json`. After a crash between any two, the next `Told` finishes the work and the duplicate line counts for nothing.
> - Nothing the hook throws may fail the turn or stop the follow-up turns. Where the line could not be written, leave the mark and `board.json` as they are, so that the next `Told` tries again.
> - The one read takes the marks first and the posts last, with the receipts between them. As the line is written before the mark, a mark that covers a post then never comes without its receipt.
> - Agents are compared as `BoardAgent` compares them: Specialists' names that differ only in case are one.
> - Drawing anything on the page is SAL-PL-113b, and so is the use of the new read in `DeskFeed`.
>
> Tests to copy:
> - `tests/Salon.Engine.Tests/RoomBoardTests.cs`: the helper `Turn`, with `succeeds: false` for a failed turn, and `A_post_told_in_a_turn_that_failed_is_told_again`.
> - `tests/Salon.Engine.Tests/ProjectBoardTests.cs`: `HandClock` for times, and `A_torn_or_unknown_last_line_loses_no_other_post` for `receipts.jsonl`.
> - For a post shown by a refused `start_task`: `A_post_the_specialist_was_not_told_of_stops_a_start_once` in `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`. Its `Turn` runs code during the turn, so a post can be written there. Let the clock move between the turn's start and the post, or the test cannot catch a receipt timed before its post.
> - For hand-over turns: `A_turn_of_a_request_that_fails_or_writes_no_note_keeps_the_session` in `tests/Salon.Engine.Tests/HandoverTests.cs`. Its Desk case, where the turn succeeds with no note, gives the second turn.
> - For a crash: put back the `board.json` that stood before the hook, with the line written and the mark not moved, and then with neither done, and give the next turn.
> - `tests/Salon.Core.Tests/BoardTests.cs` for the rule in `Board.cs`.
>
> Docs: in `docs/salon/concepts/SAL-CN-14-board.md`, "The lasting agents", the items "Given" and "Before a dispatch" say when a post counts as given. In `docs/salon/manual/server.md`, "The board's store", the sentence that `board.json` records what the last turn was shown "until a turn answers" changes, and `receipts.jsonl` is described beside `marks.json`.
>
> Done when each fault that the step's line names has a test that fails without the change, a hand-over's second turn counts once as a turn since, and the present board tests pass.
>
> The step's line, as the user approved it: **Record posts given and turns taken.** `ProjectBoard` (`src/Salon.Engine/ProjectBoard.cs`) gains a file `receipts.jsonl` beside `board.jsonl`. Each line stands for one turn of a lasting agent that succeeded, and holds the agent, the turn's number, the time at which the turn began and, for each post that the turn was shown, the post's number and the time at which the post was shown. A turn may have been shown no post. The time at which the turn began serves only to tell two lines apart, and is never the time of a receipt. The file is appended to under the board's lock as `board.jsonl` is. A line that cannot be read is passed over, and a second line with the same agent, turn number and turn's time counts for nothing. `board.json` also keeps the turn's number and time, and the time at which each post was shown. `RoomBoard.Told` and `RoomBoard.Untold` each take a post's time from the clock after they have read the post from the board, so that no post is shown before it was written. The posts' times stand in `board.json` in a field of their own, and `Shown` stays a list of numbers, so that an older and a newer build can each read the other's file. `ConversationSettings` (`src/Salon.Engine/ConversationHost.cs`) gains a hook that runs after each turn that succeeded, set by `DeskRoom`, `OwnerRoom` and `SpecialistRoom`. `RoomBoard` uses the hook to write the line, then the mark, and only then to clear `board.json`, and writes only what `board.json` holds for the turn that ended. `RoomBoard.Told` does the same for a turn whose end a crash cut off. A failed turn leaves neither line nor mark. A `board.json` without a turn number, from an older build, moves the mark as today and writes no line. A line that cannot be written does not fail the turn. `BoardPost` gains a field, set on every new post, which says that receipts were recorded from the start of the post. `ProjectBoard` also gains one read that gives the posts with their standing, the marks and the receipts, each file read once, the marks first and the posts last. The read parses `receipts.jsonl` again only where the file has grown since what the caller read before, because the file gains a line at every turn and `DeskFeed` reads the board every 500 ms. `src/Salon.Core/Board.cs` defines the one rule that SAL-PL-113b draws from. An agent is given a post at the time at which the post was shown, as the agent's first line that names the post holds it, and the turns since are the agent's later lines. An agent without such a line is not yet given only where the post has the new field and `Unread` holds the post for the agent, and otherwise has no record. The step changes "The lasting agents" in `docs/salon/concepts/SAL-CN-14-board.md` and "The board's store" in `docs/salon/manual/server.md`. Tests copy `tests/Salon.Engine.Tests/RoomBoardTests.cs` and `ProjectBoardTests.cs`. They catch a receipt for a failed or running turn, a failed turn counted as a turn since, a turn counted twice or a post lost after a crash between the writes, a post shown by a refused `start_task` with no receipt, a receipt timed before its post where the post was written during the turn and shown by a refused `start_task`, a mark passed over an expired post that reads as given, and a tagged agent shown as not yet given a post from before the change.
>
> This is step SAL-PL-113a of the plan in docs/salon/plans/SAL-PL-113-board-read-receipts.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-113a and ticked it in the plan. The build passes, and the tests of the classes I selected pass (76 in Core, 156 in Engine).  **What changed** - **Receipts:** `ProjectBoard` now keeps `receipts.jsonl`, with one line for each turn of a lasting agent that succeeded. A failed, aborted, running or limit-stopped turn gets no line. - **When the mark moves:** it now moves when the turn ends, after the line is written. `board.json` is removed last, and the agent's next turn finishes anything a crash or a failed write left undone. - **The hook:** `ConversationSettings.TurnSucceeded` is set by all three rooms. - **For SAL-PL-113b:** new posts carry `Receipted`, `ProjectBoard.ReadingSince` is the one read, and `BoardRules.Delivery` is the rule. - **Docs:** I updated "The lasting agents" in SAL-CN-14 and "The board's store" in `server.md`.  **Behaviour to know about** - **If the next turn still cannot write an owed line:** that turn is told "The project board could not be read" and is shown no post. `board.json` is left as it was, so a later turn tries again. A permanently unwritable `receipts.jsonl` therefore stops posts being told until someone fixes it. - **A changed test:** `Posts_a_refused_start_answered_with_are_given_only_where_the_turn_succeeds` expected the mark to move at the next turn. It now checks as soon as the turn ends.  **Files the plan does not list** I changed `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`. It holds that changed test, and the setup needed to test that a post shown by a refused `start_task` gets a receipt timed no earlier than the post.  **Not verified** - I did not run the new tests against the old code. Most use the new types, so they would not compile there. - I did not run the `process` tier, as the change does not touch what starts git, salon or a server. - The workflow's `check` step runs the full first tier; I ran only selected classes. | 198866 | f1ffacbc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: An unshown post is receipted if the second telling fails   `src/Salon.Engine/RoomBoard.cs`, `Told`. On a turn that begins a session, `Aside` and `Opening` both call `Told`, and `ConversationState.Message` drops the aside where `first` is true, so the agent sees only what the second call returns.      The first call records turn N with the unread posts in `Shown` and `ShownAt`. If the second call then throws in `Open()` or `Unread` (a `BoardException`, or a configuration that cannot be read), the agent is told only "The project board could not be read", but `board.json` still holds those posts for turn N. When turn N succeeds, `TurnSucceeded` finds `kept.Turn == turn`, writes a receipt for the posts and moves the mark. The agent never saw them and is never told them again: the posts are lost, and the receipts say they were given.      The same happens where a crash falls between `Told` and `TurnStarted`: the next turn has the same number, and if its `Told` cannot read the board it takes up the posts recorded for the turn that never began.      The code before this change guarded against both. It cleared `Shown` whenever `AnsweredUpTo <= kept.Answered`, before opening the board ("also where the board then cannot be read"). The change narrows that guard to `kept is { Turn: null }`. The task says that a turn whose board could not be read was shown no post, and still counts as a turn since.      To mend: before the board is opened, where the record is of the turn about to begin (`kept.Turn == state.Turns + 1`), record it with `Shown` and `ShownAt` empty, keeping its turn and time. Add a test in which the board can be read at the first telling of a session's first turn and not at the second. The turn must get a line with no posts, and the post must stay unread and be told at the next turn. - to fix: A hand-over's second turn can be recorded before its first   `src/Salon.Engine/RoomBoard.cs`, `TurnSucceeded`. Where `board.json` still holds an earlier turn that ended well, the else branch writes the line of the turn that has just ended and leaves the earlier one for a later `Told`. The lines are then in the wrong order, and `BoardRules.Delivery` counts turns since by the order of the lines.      The way there: the first turn of a hand-over, N, is shown a post and succeeds with no note. Salon crashes before the line of N is written, or that write fails. The request is still open with its `Turn` set, so turn N+1 is given without `Aside` (`ConversationHost.TurnAsync` passes it only where `handover?.Turn is null`), and nothing settles N first. N+1 succeeds and its line is appended. The next `Told` then appends N. The post reads as given at N with N+1 left out of its turns since, and as the file is only appended to, the count stays one short for good. The task asks that a hand-over's second turn counts once as a turn since. The same wrong order comes about where `Told` of N+1 could not write the owed line and the hook of N+1 could write its own.      To mend: in `TurnSucceeded`, finish an earlier turn that `board.json` holds and that ended well, as `Settle` does, before the line of the turn that has just ended is written. Add a test that puts back the `board.json` of a hand-over's first turn, with its line not written, before the second turn runs, and expects the lines in the order N, N+1 and one turn since. `Both_turns_of_a_hand_over_count_once_each` covers only the run with no crash. | 219484 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-113a, ticked it in the plan, and fixed both faults the review found. The last run of the selected test classes passed (41 tests in Core, 136 in Engine).  **What the change does** - **Receipts:** `ProjectBoard` now keeps `receipts.jsonl`, with one line for each turn of a lasting agent that succeeded. A failed, aborted, running or limit-stopped turn gets no line. - **When the mark moves:** it now moves when the turn ends, after the line is written. `board.json` is removed last, and the agent's next turn finishes anything a crash or a failed write left undone. - **The hook:** all three rooms set `ConversationSettings.TurnSucceeded`. - **For SAL-PL-113b:** new posts carry `Receipted`, `ProjectBoard.ReadingSince` is the one read, and `BoardRules.Delivery` is the rule. - **Docs:** I updated "The lasting agents" in SAL-CN-14 and "The board's store" in `server.md`.  **The two review faults** - **A post receipted though never shown:** `RoomBoard.Told` now empties the posts recorded for the turn about to begin before it opens the board. If the second telling of a session's first turn cannot read the board, the turn gets a line with no posts, and the post is told next time. - **A hand-over's turns out of order:** `TurnSucceeded` now finishes an earlier successful turn before writing the line of the turn that just ended.  Each fix has a new test in `RoomBoardTests.cs`.  **Behaviour to know about** - **If an owed line still cannot be written:** the agent's later turns are told "The project board could not be read" and are shown no post, until the file can be written again. - **Turns since in that case:** such a turn also gets no line of its own, so the count of turns since runs one short for each. - **A changed test:** `Posts_a_refused_start_answered_with_are_given_only_where_the_turn_succeeds` expected the mark to move at the next turn. It now checks as soon as the turn ends.  **Files the plan does not list** I changed `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`. It holds that changed test, and the setup needed to test that a post shown by a refused `start_task` gets a receipt timed no earlier than the post.  **Not verified** - I did not run the new tests against the code without the change or the fixes. Most use new types, so they would not compile against the old code. - I did not run the `process` tier, as the change does not touch what starts git, salon or a server. - I ran selected test classes only; the workflow's `check` step runs the full first tier. | 113643 | 59a19b93 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: No test holds the Desk's and the owner's receipt hook   Every receipt test in `tests/Salon.Engine.Tests/RoomBoardTests.cs` and `SpecialistDispatchTests.cs` runs a Specialist's room. `DeskRoom.cs` and `OwnerRoom.cs` do set `TurnSucceeded = _board.TurnSucceeded`, which I checked by reading, but no test would fail if either line were lost: `The_Desk_and_a_plans_owner_are_told_a_post_in_their_first_turn_and_a_later_one` would still pass, as the next `Told` settles the turn before. The receipt would then come one turn late, and the second turn of a hand-over would get no line. An assertion in that test that each room's turn is in `ReadingSince().Receipts` as soon as it ends would hold both. SAL-PL-113b, which draws these receipts, could add it. - follow-up: Unwritable receipts let a start pass unread posts   `RoomBoard.Untold` calls `Settle` before it reads the unread posts. Where an earlier turn's line is still owed and `receipts.jsonl` cannot be written, `Settle` throws, `Untold` returns null, and `start_task` goes ahead though an unread post holds the start. In the same state `Told` shows no post and says the board could not be read, though it can be. This needs a write that keeps failing, loses no post, and matches how `Untold` already treats a board that cannot be read, so it does not hold this change. The owed record must not be overwritten, so a mend would tell the posts without recording them as shown. | 209504 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,234 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,236 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 16, `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 6, `test` 1
- implement attempt 2: `read_file` 5, `search_files` 10, `test` 5
- review attempt 2: `read_file` 8, `search_files` 7, `test` 1, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- waited: 31 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: No test holds the Desk's and the owner's receipt hook   Every receipt test in `tests/Salon.Engine.Tests/RoomBoardTests.cs` and `SpecialistDispatchTests.cs` runs a Specialist's room. `DeskRoom.cs` and `OwnerRoom.cs` do set `TurnSucceeded = _board.TurnSucceeded`, which I checked by reading, but no test would fail if either line were lost: `The_Desk_and_a_plans_owner_are_told_a_post_in_their_first_turn_and_a_later_one` would still pass, as the next `Told` settles the turn before. The receipt would then come one turn late, and the second turn of a hand-over would get no line. An assertion in that test that each room's turn is in `ReadingSince().Receipts` as soon as it ends would hold both. SAL-PL-113b, which draws these receipts, could add it. - follow-up: Unwritable receipts let a start pass unread posts   `RoomBoard.Untold` calls `Settle` before it reads the unread posts. Where an earlier turn's line is still owed and `receipts.jsonl` cannot be written, `Settle` throws, `Untold` returns null, and `start_task` goes ahead though an unread post holds the start. In the same state `Told` shows no post and says the board could not be read, though it can be. This needs a write that keeps failing, loses no post, and matches how `Untold` already treats a board that cannot be read, so it does not hold this change. The owed record must not be overwritten, so a mend would tell the posts without recording them as shown."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Board.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/ProjectBoard.cs`
- `src/Salon.Engine/RoomBoard.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Core.Tests/BoardTests.cs`
- `tests/Salon.Engine.Tests/ProjectBoardTests.cs`
- `tests/Salon.Engine.Tests/RoomBoardTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
