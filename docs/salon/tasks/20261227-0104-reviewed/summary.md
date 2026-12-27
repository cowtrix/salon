---
task: 20261227-0104-reviewed
address: SAL-TK-963
workflow: reviewed
steps: SAL-PL-91a
stopped: reviewed
started: 2026-12-26T14:04:27Z
ended: 2026-12-26T14:24:28Z
branch: sal/tk-963
base: 2c97b5b39ddecc732055590bc4b8152a90b3ed02
tokens: 242104
by-model: claude-opus-5-6=69507, claude-sonnet-5-6=103090
budget: 0
---

# Task 20261227-0104-reviewed

## Task

> Build the model and the store of feedback, with their tests and documents. Nothing uses them yet: later steps add the page's modal and list, the recorded place, a picture kept in the piece's folder, a command, and tools for agents. Build none of those here.
>
> **Start from**
> - `src/Salon.Engine/ProjectBoard.cs`: the store to copy from. Take `Locked` and `Hold` (a lock file opened with `FileShare.None`, retried with `DeskNotes.RetryStep`), `Replace` (write a `.pending` file, then move it over), `ReadText` (shares read, write and delete) and the exception type with a sentence for the person. Do not take its append-only log: a delete here must take the words off the disk.
> - `tests/Salon.Engine.Tests/ProjectBoardTests.cs`: the test class and fixture to copy, with its temporary data folder and `HandClock`. `Two_writers_on_one_board_lose_no_post` is the model for the test of two writers, and `A_torn_or_unknown_last_line_loses_no_other_post` for the test of a piece that cannot be read.
> - `docs/salon/concepts/SAL-CN-14-board.md`: the form of a concept document ("Definition", "Rules").
> - `docs/salon/README.md`, "Concepts": the table that lists each concept.
> - `docs/salon/manual/server.md`, "The board's store": the form and the neighbour of the new section on where feedback is kept.
>
> **Settled**
> - The word is "feedback", for what the person gives. "Friction" stays what salon works out from a task's log or an agent reports (`src/Salon.Core/Friction.cs`). A friction that the person meets is feedback of the kind friction; the other kind is design idea. Agents' friction has no state.
> - Feedback is kept once per machine, never in git and not by repository. The repository open when it was given is context on the piece, and may be absent.
> - The person may set any state and reopen a piece. The limits on what agents may set come in a later step, so the store itself refuses only what the step's line names.
>
> **Easy to get wrong**
> - The highest number in use does not give the next number: after the newest piece is deleted, its number would be given again. Keep the last number given on disk, under the same lock. If that record is missing or unreadable, no number of a piece still on disk may be given again, also of a piece that cannot be read.
> - `TimeProvider.GetUtcNow()` has no local offset. The kept time must hold the offset of the machine's zone and read back with it.
> - An edit must leave no copy of the earlier words behind, and a delete must remove everything in the piece's folder, a leftover `.pending` file too. The test should search the files under `feedback/` for the words. A delete that could not remove everything must fail with a message, not report success.
> - A list read while another writer deletes a piece must not fail. A piece that cannot be read, or whose state or kind this build does not know, must not hide the others.
> - A place, a picture and who set a state are added to a piece later. A piece written by this build must still be readable then.
>
> **Documents**
> The concept and the manual say what is built. Say what feedback is, its kinds, its states and the store's rules. Do not describe the page, the command or the agents' tools as if they existed.
>
> The step's line, as the user approved it: **Feedback's model and store.** `src/Salon.Core/Feedback.cs` defines feedback: a kind (friction or design idea), words, the time with its offset, salon's version, the recorded place (empty so far), and a state (open, taken up by a named task or plan, done, set aside with a reason). `FeedbackStore` in `src/Salon.Engine` keeps each piece in a folder of its own under `feedback/` in the data folder, numbered for the machine, under a lock; it adds, lists, edits, sets a state and deletes, and never reuses a number. Set aside without a reason, taken up without a name, and empty words are refused. The step writes the concept document for "feedback" (address from `request_address`), lists the concept in `docs/salon/README.md`, and says where the store is in `server.md`, copying `ProjectBoard`'s lock and test. Tests catch: a deleted piece's words left on disk; two writers given one number; a number reused; a piece that cannot be read hiding the others.
>
> This is step SAL-PL-91a of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built the model and the store of feedback (`SAL-PL-91a`), with tests and documents, and ticked the step. Nothing uses them yet. The build passes, and so does a first-tier run of `FeedbackStoreTests` and the architecture, tier, text-rule and registration tests. I left the full test run to the `check` step.  **What changed** - `src/Salon.Core/Feedback.cs` holds the piece, its two kinds and four states, and the refusals: empty words, taken up without a name, set aside without a reason. The recorded place is an empty type for a later step to fill. - `src/Salon.Engine/FeedbackStore.cs` keeps each piece in `feedback/<number>/piece.json` and adds, lists, edits, sets a state and deletes. - `tests/Salon.Engine.Tests/FeedbackStoreTests.cs` is the new test class. - The documents are the new concept `docs/salon/concepts/SAL-CN-19-feedback.md`, a row in `docs/salon/README.md`, and "Feedback's store" in `server.md`.  All these files are on the plan's list, and I added no package or project reference.  **Choices later steps should know** - **List takes the lock.** Unlike the board's reads, this stops a piece dropping out of a list while it is being rewritten. - **Unreadable pieces:** `List` leaves them out without saying so, and `Delete` still removes them by number. If the list page (`SAL-PL-91e`) should show them, the store has to report their numbers. - **Older builds:** if a later build adds fields such as the place, an edit by this build would drop them. Reading pieces written by this build from a later one is unaffected, provided the new fields aren't `required`. - **Repository:** the store takes any string. Step `SAL-PL-91b` decides whether that is the repository's key on the machine's list.  One test, for a delete that can't remove everything, only checks anything on Windows, because other systems let you delete an open file. | 103090 | 388f38bd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The list cannot say which pieces it passed over   `FeedbackStore.List` drops a piece it cannot read without a word, also one whose file another program holds shut for a moment (`Read` turns that `FeedbackException` into null). `Delete` removes such a piece, but only by a number the person has no way to learn, so its words stay on disk unseen. This is what SAL-PL-91a asked for. SAL-PL-91e, which draws the list, should have the store give the numbers it passed over. `FeedbackStore.cs` is not in that step's `Files` line today. - follow-up: Place fields must not be `required` in SAL-PL-91c   `FeedbackPlace` is an empty record here. If this build edits or sets the state of a piece written by a later build, it writes the place back as `{}` and drops every other field it does not know. If SAL-PL-91c gives `FeedbackPlace` `required` properties, such a piece can then no longer be read and leaves the list. The comment on `Feedback` says this of the piece's own properties, but `FeedbackPlace` and `FeedbackState` carry no such note, and SAL-PL-91n adds who set the state to one of them. - follow-up: A piece's number is not held to its folder's name   `FeedbackStore.Read(number)` returns whatever `number` stands in `piece.json`, and `Write` picks the folder from that value. If a person copies folder `5` to `6` by hand, `SetState(6, …)` or `Edit(6, …)` writes over piece 5. Salon never makes such a folder itself. Counting a piece as unreadable where `piece.Number != number` would close it; SAL-PL-91h changes this file next. | 139014 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,485 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 8, `list_files` 1, `request_address` 1, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `build` 1, `search_files` 6, `test` 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: The list cannot say which pieces it passed over   `FeedbackStore.List` drops a piece it cannot read without a word, also one whose file another program holds shut for a moment (`Read` turns that `FeedbackException` into null). `Delete` removes such a piece, but only by a number the person has no way to learn, so its words stay on disk unseen. This is what SAL-PL-91a asked for. SAL-PL-91e, which draws the list, should have the store give the numbers it passed over. `FeedbackStore.cs` is not in that step's `Files` line today. - follow-up: Place fields must not be `required` in SAL-PL-91c   `FeedbackPlace` is an empty record here. If this build edits or sets the state of a piece written by a later build, it writes the place back as `{}` and drops every other field it does not know. If SAL-PL-91c gives `FeedbackPlace` `required` properties, such a piece can then no longer be read and leaves the list. The comment on `Feedback` says this of the piece's own properties, but `FeedbackPlace` and `FeedbackState` carry no such note, and SAL-PL-91n adds who set the state to one of them. - follow-up: A piece's number is not held to its folder's name   `FeedbackStore.Read(number)` returns whatever `number` stands in `piece.json`, and `Write` picks the folder from that value. If a person copies folder `5` to `6` by hand, `SetState(6, …)` or `Edit(6, …)` writes over piece 5. Salon never makes such a folder itself. Counting a piece as unreadable where `piece.Number != number` would close it; SAL-PL-91h changes this file next."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `tests/Salon.Engine.Tests/FeedbackStoreTests.cs`
