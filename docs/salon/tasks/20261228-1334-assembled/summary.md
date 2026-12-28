---
task: 20261228-1334-assembled
address: SAL-TK-1081
workflow: assembled
stopped: gate
started: 2026-12-28T02:35:06Z
ended: 2026-12-28T07:42:03Z
branch: sal/tk-1081
base: 7e94e52184a8983c7f1bdbb9e22a38a49dcd8800
tokens: 210090
by-model: claude-haiku-5-5=183983, claude-sonnet-5-6=200890
budget: 0
---

# Task 20261228-1334-assembled

## Task

> A Specialist's `start_task` is refused while the project board has active posts by others that it was not yet told of. Each refusal shows at most 10 posts. A Specialist activated on 2026-12-28 met about 290 active posts, so its first task needs about 30 refused calls. Many of the posts are salon's own notices that some task was merged, tagged to nobody. A running Specialist also gets a refused start whenever another task merges during its turn.
>
> The code below was read, not run.
>
> ## What is wanted
>
> A post written by salon itself (`BoardAgent.Salon`) that is not tagged to the Specialist no longer holds its start. Everything else still does:
>
> - a post by the person, a Desk, a plan's owner, another Specialist or a task's step, tagged or not;
> - a post by salon that is tagged to this Specialist.
>
> ## Settled
>
> - Why this rule: salon tags the Specialists that a plan's post concerns, and a merged task's work is already in the commit that a new task starts from. The person decided earlier that a Specialist is given its unread posts before a task of its own starts, so that it knows of a split plan before dispatching. That holds as before.
> - Only the check before a start changes. What a turn is told at its beginning stays as it is, so salon's untagged posts are still given there, ten at a time.
> - A post left out of a refusal is not marked as given. It stays unread and is told at a later turn.
> - `read_board` still marks nothing as given.
>
> ## Where
>
> - `src/Salon.Engine/RoomBoard.cs`, `Untold` (about 184-204): it takes `Open().Unread(agent)` without the posts already shown this turn, and passes them to `BoardTelling.Turn`. Leave out salon's untagged posts there, before that call, so that the limit of 10 is spent on posts that hold the start. `Told` (about 148) does not change.
> - `src/Salon.Core/Board.cs` has `BoardAgent` and `BoardPost.Author` and `Tags`. Read it for how a tag is compared with an agent.
>
> ## Tests, in `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
>
> Copy `A_post_the_specialist_was_not_told_of_stops_a_start_once` (about 295) and `Posts_a_refused_start_answered_with_are_given_only_where_the_turn_succeeds` (about 344), with their helpers `Warn`, `Turn`, `Room`, `Start` and `Tasks`. Two tests are enough:
>
> 1. With more than 10 untagged posts by salon and nothing else unread, a start is not refused, and those posts are still told at the next turn.
> 2. With many untagged posts by salon, one post by salon tagged to the Specialist and one untagged post by another agent, the start is refused once. The refusal shows those two posts and none of the others. The second call starts the task.
>
> `Reading_the_board_marks_nothing_given` in `RoomBoardTests.cs` must still pass.
>
> ## Documents
>
> Both state the old rule. Say which posts hold a start and that salon's untagged ones do not:
>
> - `docs/salon/concepts/SAL-CN-14-board.md`, "The lasting agents", the item "Before a dispatch" (about 79-83);
> - `docs/salon/manual/server.md`, "A Specialist's tasks", the item "Unread posts first" (about 1261-1267). Change only that item, as other tasks are changing other sections of this file.
>
> It is done when the two tests pass, the other tests of `SpecialistDispatchTests` and `RoomBoardTests` pass, and both documents agree with the code.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: The change is written, but I did not get it built or tested. The build and test runs stayed queued behind the machine's memory and processors for over 20 minutes, and this step's time ran out before they started.  **What I changed**  - **`src/Salon.Engine/RoomBoard.cs`, `Untold`:** before the posts go to `BoardTelling.Turn`, it now leaves out posts by `BoardAgent.Salon` unless the post is tagged to this agent. The check compares tags with `BoardAgent.Equals`, so Specialist names match without regard to case. `Told` and `Call` are unchanged, so untagged salon posts are still given at a turn's beginning, and posts left out of a refusal are not marked given. - **`tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`:** two new tests, placed before the existing turn-telling test and using its helpers:   - `Untagged_posts_by_salon_stop_no_start_and_stay_unread_for_a_later_turn`: 11 untagged salon posts do not refuse a start, and all 11 are still unread after it.   - `A_refusal_shows_only_the_posts_that_hold_the_start`: with 12 untagged salon posts, one salon post tagged to the Specialist and one post by the Desk, the first start is refused, shows only those two posts, and the second start succeeds. - **`docs/salon/concepts/SAL-CN-14-board.md`:** "Before a dispatch" now says which posts hold a start and that salon's untagged ones do not. - **`docs/salon/manual/server.md`:** only the "Unread posts first" item changed, with the same rule.  **Not verified**  - The code has not been compiled. Neither the new tests nor the existing `SpecialistDispatchTests` and `RoomBoardTests` have run. The person should run `dotnet build -m:6`, then `dotnet test -m:6 --filter "FullyQualifiedName~SpecialistDispatchTests\|FullyQualifiedName~RoomBoardTests"`. - The first test checks that the untagged posts stay unread after the start. It does not check that a later turn's prompt shows them: the test helpers do not expose a turn's text. That is left to the existing telling path.  **Board posts:** I made none.  **Task name:** the first `name_task` call was refused for length, and the second name was accepted. | 3350 | 7c7aa332 |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | failed: - to fix: Board concept: 'neither' dangles; 'later turn' is wrong   `docs/salon/concepts/SAL-CN-14-board.md`, "Before a dispatch". The code is right; the text is not.   1. "Reading one with `read_board` is neither." now follows the sentence on salon's untagged posts. "Neither" meant "neither given nor shown", and "one" meant a post that holds the start. Both have lost what they refer to, so it now reads as a claim about salon's untagged posts. Move it next to the "given nor shown" sentence, or say it outright: "Reading a post with `read_board` does not count as either."   2. "A post left out is not given, and is told at a later turn." comes straight after "within the limits of a turn's", so it reads as a post cut by the limit. That is false for a post that holds the start: the next `start_task` of the same turn answers with it. The sentence is meant for salon's untagged posts, which the refusal does not take. Say that of them, and say that posts over the limit are answered by the next call. - to fix: server.md: 'still more posts are unread' is now false   `docs/salon/manual/server.md`, "Unread posts first".   1. "The same call made again starts the task, unless still more posts are unread, which it then answers with." With salon's untagged posts still unread, the second call starts the task. It must be more posts that hold the start.   2. "Only posts that arrived after its turn began count, and those left out by the limit of a turn's posts." is garbled: "only" is contradicted by what follows "and". The old wording said which posts are untold (those that arrived after the turn began, and those the limit left out); keep that sense, apart from the rule on who wrote them.   Also re-wrap the item: the line "those posts as a turn is told them. ..." runs past the width of its neighbours. - to fix: Test 1 does not show the posts are told next turn   The task's first test is that the untagged posts "are still told at the next turn". `Untagged_posts_by_salon_stop_no_start_and_stay_unread_for_a_later_turn` only counts `Board.Unread` right after the first turn. Shown posts are marked given only as the next turn begins (`RoomBoard.Told`), so the count would still be 11 if `Untold` had wrongly recorded the left-out posts as shown. Run a second turn and assert that its message contains, for example, "plain salon words 11.".   The author's account says the helpers do not expose a turn's text. The `Turn` helper only discards it: the `Talk.Scripted` lambda receives the `TurnRequest`, whose `Message` holds the text (`RoomBoardTests.Turn` reads it the same way). - follow-up: Specialist's own texts still state the old rule   `src/Salon.Core/Texts/specialist.md` (lines 38-40) says `start_task` starts no task where the board has posts the Specialist has not been told of. `specialist-untold.md` says that where more posts are unread than are shown, the next call answers with them. Neither is now true of salon's untagged posts. The task named only the two documents, but these are what the Specialist is told. | 85187 |  |
| implement | 2 | claude-haiku-5-5 | passed: The change is in place and builds. The tests I could run pass. The full suite and the process tier did not run.  **What holds now**  - **Code (`src/Salon.Engine/RoomBoard.cs`, `Untold`):** before the posts go to `BoardTelling.Turn`, it leaves out posts by `BoardAgent.Salon` that are not tagged to this agent. The tag check uses `BoardAgent.Equals`, so Specialist names match without regard to case. `Told` and `read_board` are unchanged. A post left out of a refusal is not marked given, so it is still told at a later turn's beginning. The summary comment on `Untold` now says it takes the posts that hold a start. - **Tests (`tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`):**   - `Untagged_posts_by_salon_stop_no_start_and_are_told_at_a_later_turn`: with 11 untagged salon posts, a start is not refused, and a second turn's message contains `> plain salon words 11.`. The `Turn` helper now returns the turn's message, so this check reads it.   - `A_refusal_shows_only_the_posts_that_hold_the_start`: 12 untagged salon posts, one tagged salon post and one Desk post. The first start is refused, shows the tagged and Desk posts only, and the second start succeeds. - **Documents:**   - `docs/salon/concepts/SAL-CN-14-board.md`, "Before a dispatch": says which posts hold a start, that salon's untagged ones do not, and that reading with `read_board` counts as neither given nor shown. The unclear "neither" sentence is gone.   - `docs/salon/manual/server.md`, "Unread posts first": rewritten to match. Only that item changed. - **Specialist texts:** `src/Salon.Core/Texts/specialist.md` and `specialist-untold.md` no longer state the old rule. The specialist.md sentence needed three rounds to meet the 25-word limit in `TextRulesTests`.  **Verification**  - `build` passed. - `SpecialistDispatchTests` and `RoomBoardTests`: 34 passed. - `TextRulesTests`: 14 passed, after the specialist.md change. - `Reading_the_board_marks_nothing_given` is in `RoomBoardTests`, which passed. - **Unverified:** the broader suite, and the other tests that read the Specialist prompts, were not run. The person should run `dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"` to cover them.  **Choices I made**  - I changed the two Specialist texts as well as the two documents the task named. The confirm step flagged them, and the Specialist would otherwise be told the old rule. - The `Turn` helper now returns the message, so the tests can assert what a later turn is shown.  **Board posts:** I made none. | 4375 | 80f5c05d |
| check | 2 | driver | passed: checks passed | 0 |  |
| confirm | 2 | claude-sonnet-5-6 (high) | failed: - to fix: specialist.md: 'Read them' now points at the wrong posts   `src/Salon.Core/Texts/specialist.md`, "Your tasks". The new sentence "Salon's posts not tagged to you do not hold a start: they reach you at the start of a turn." sits between "`{{startTool}}` starts no task and answers with them." and "Read them. Then make the same call again". "Read them" now reads as: read salon's untagged posts, which the refusal does not show. It should mean the posts the refusal answers with. A Specialist is told this text. Move the sentence on salon's posts after the whole instruction, that is after "salon answers with the next ones first." - to fix: Documents say the Specialist's own posts hold its start   The old concept text said "while a post by another is active". The change drops "by another". `docs/salon/concepts/SAL-CN-14-board.md`, "Before a dispatch", now says "A post holds the start where it is by anyone but salon". That includes the Specialist's own posts, which it is never given (`Board.Unread` leaves out `p.Author.Equals(reader)`), so by this text its own post would hold every start. That is false. `docs/salon/manual/server.md`, "Unread posts first", has the same phrase, "those by anyone but salon". In both, say that a post by the Specialist itself holds nothing, for example "by anyone but salon and the Specialist itself". | 55014 |  |
| implement | 3 | claude-haiku-5-5 | passed: The change is in place and the three test classes I ran pass: `SpecialistDispatchTests` and `RoomBoardTests` (34 tests) and `TextRulesTests` (14 tests). I did not run the full first-tier suite or the process tier.  **What holds now**  - **Code (`src/Salon.Engine/RoomBoard.cs`, `Untold`):** before the posts go to `BoardTelling.Turn`, posts by `BoardAgent.Salon` that are not tagged to this agent are left out. Those posts still reach the Specialist at a turn's beginning. `Told` and `read_board` are unchanged, and a post left out of a refusal is not marked given. - **Tests (`tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`):**   - `Untagged_posts_by_salon_stop_no_start_and_are_told_at_a_later_turn`: with 11 untagged salon posts, a start is not refused, and a later turn's message shows them.   - `A_refusal_shows_only_the_posts_that_hold_the_start`: with 12 untagged salon posts, one tagged salon post and one Desk post, the first start is refused and shows only the tagged and Desk posts. The second start succeeds.   - The `Turn` helper now returns the turn's message so the tests can read it. - **Specialist texts (`src/Salon.Core/Texts/specialist.md`, `specialist-untold.md`):** the sentence on salon's untagged posts now follows the whole instruction, after "salon answers with the next ones first", so "Read them" refers to the posts the refusal answers with. The `specialist-untold.md` text carries no old rule and is unchanged in this round. - **Concept (`docs/salon/concepts/SAL-CN-14-board.md`, "Before a dispatch"):** a post holds the start where it is by anyone but salon and the Specialist itself, or by salon and tagged to the Specialist. The Specialist's own posts are never given to it, so they hold nothing. Salon's untagged posts hold no start. A `read_board` read still counts as neither given nor shown. - **Manual (`docs/salon/manual/server.md`, "Unread posts first"):** the same rule, and only that item changed.  **Choices I made**  - I changed the two Specialist texts as well as the two documents the task named, because the Specialist is told this rule and the reviewer flagged it. - The `Turn` helper returns the message, so the tests can assert what a later turn is shown.  **Unverified**  - The full first-tier suite, which the check step runs. The tests of other code that reads the Specialist prompts were not run. The person can run `dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"`, and expect it to pass.  **Board posts:** I made none. | 1475 | 1d90e401 |
| check | 3 | driver | passed: checks passed | 0 |  |
| confirm | 3 | claude-sonnet-5-6 (high) | passed: - follow-up: Two loose sentences in the board's documents   Neither changes what the rule is, as the sentences beside each one settle it.   1. `docs/salon/concepts/SAL-CN-14-board.md`, "Before a dispatch": in "while an active post holds the start that the Specialist has neither been given nor been shown", the clause after "that" reads as being about the start, but it means the post. For example: "while an active post that the Specialist has neither been given nor been shown in this turn holds the start".   2. `docs/salon/manual/server.md`, "Unread posts first": "Salon's other posts, untagged, do not hold the start" suggests that all of salon's other posts are untagged. A plan's post tagged only to an owner or another Specialist holds no start either. For example: "Salon's posts not tagged to the Specialist do not hold the start". | 60689 |  |

## Stopped attempts

- check attempt 3: began anew

## Texts that judged

- confirm attempt 3: role `633ED7594A27B64A`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,401 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,401 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 12,401 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 3, `test` 3, `build` 1, 4 refused
- confirm attempt 1: `read_file` 9, `search_files` 8
- implement attempt 2: `search_files` 8, `read_file` 6, `build` 2, `test` 8, 3 refused
- confirm attempt 2: `read_file` 4, `search_files` 4
- implement attempt 3: `read_file` 4, `search_files` 1, `test` 2, 1 refused
- confirm attempt 3: `read_file` 7, `search_files` 6

## Loops

- confirm back to implement, iteration 1
- confirm back to implement, iteration 2

## Friction

- refused: implement attempt 1: `name_task` refused once: "The name is 47 characters long, and the most is 40. Use a few plain words, not a sentence."
- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- refused: implement attempt 1: `test` refused once: "'SpecialistDispatchTests, RoomBoardTests' is not a test name. A name is 1 to 200 letters, digits, '.' and '_'."
- waited: 1 h 23 min in all to start or for the machine's resources
- refused: implement attempt 2: `read_file` refused once: "No match for after in this file."
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 2: `describe_change` refused once: "The text is 118 words. Say it in at most 100."
- refused: implement attempt 3: `describe_change` refused once: "The text is 110 words. Say it in at most 100."
- review finding: confirm attempt 3: passed with findings: "- follow-up: Two loose sentences in the board's documents   Neither changes what the rule is, as the sentences beside each one settle it.   1. `docs/salon/concepts/SAL-CN-14-board.md`, "Before a dispatch": in "while an active post holds the start that the Specialist has neither been given nor been shown", the clause after "that" reads as being about the start, but it means the post. For example: "while an active post that the Specialist has neither been given nor been shown in this turn holds the start".   2. `docs/salon/manual/server.md`, "Unread posts first": "Salon's other posts, untagged, do not hold the start" suggests that all of salon's other posts are untagged. A plan's post tagged only to an owner or another Specialist holds no start either. For example: "Salon's posts not tagged to the Specialist do not hold the start"."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Texts/specialist-untold.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/RoomBoard.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
