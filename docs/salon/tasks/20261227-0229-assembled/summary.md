---
task: 20261227-0229-assembled
address: SAL-TK-971
workflow: assembled
stopped: gate
started: 2026-12-26T15:29:35Z
ended: 2026-12-26T16:01:27Z
branch: sal/tk-971
base: ba31218962c0d006c36accfc582f9ea050a7779a
tokens: 360388
by-model: claude-opus-5-6=93900, claude-sonnet-5-6=172588
budget: 0
---

# Task 20261227-0229-assembled

## Task

> WHAT IS WRONG
> Where every step passed and marks of a merge are left in files, the task escalates at its finish (`case Finish { Outcome: Approved } when MarksLeft() is { } marks` in `src/Salon.Engine/Driver.cs`). A person may take the marks out in a merge commit and record it with `salon update`. The retry then runs only the step the task stood at: the review, or the gate after an approval. `check` never runs on what the person merged, and the task can merge with it unchecked.
>
> This was found by reading; nothing was run. Show each case with a failing test first.
>
> WHAT IS THERE
> - `Work.Retry` in `Driver.cs`: where `State.FinishEscalated` and `State.BroughtUpSinceEscalated` hold and there is no note, it runs `FirstAfterAuthors()`, the first check after the last author. The escalation for marks deliberately does not set `OfFinish`, so it never gets there. It falls to `TaskState.RetryStep` with `marksLeft` false, which returns the step the task stood at.
> - `RequireBranchAtHead()` is also asked only where `FinishEscalated`.
> - `Escalated` in `src/Salon.Core/TaskState.cs` clears `BroughtUpSinceEscalated`, and `BroughtUpToDate` sets it.
> - The next case at the finish, `Unauthorised()` for a Specialist's task, has no `OfFinish` either.
>
> WHAT IS WANTED
> 1. Where the work had passed when the task escalated, no mark is left, and the branch was brought up to date since the escalation, a retry with no note runs from the first check after the last author, and every step after it, as a retried finish does. A gate opens again after them.
> 2. With a note, such a retry goes to the author, as a retried finish with a note does.
> 3. While marks are left, or the files cannot be read, the retry stays as it is: an author runs.
> 4. A branch that was moved with nothing recording it is refused at such a retry, as at a finish.
> 5. A Specialist's task refused at its finish, with nothing brought up since, is retried at the step it is retried at today.
> 6. A task that has already escalated this way is mended too, so tell the cases apart by what is recorded already, with no new field on `Escalated`.
> 7. Keep `FinishOnly` for a real finish escalation. Correct the comments that no longer say what happens.
>
> `src/Salon.Mock/MockTask.cs` calls `RetryStep` as well.
>
> TESTS
> - In `tests/Salon.Engine.Tests/PlanConflictTests.cs`. Models to copy: `With_no_loop_marks_a_mend_left_in_files_are_retried_by_the_author`, `A_conflict_resolved_by_hand_is_recorded_and_the_retried_task_is_merged` and `A_finish_is_not_retried_over_a_branch_moved_with_nothing_recording_it`.
> - Marks taken out by hand and recorded, in a workflow with no loop and no gate: `check` runs, then the review, and no author. Where the hand merge breaks the check, the task does not merge.
> - The same after an approved gate: `check` and the review run before the gate opens again.
> - The same with a note: the author runs.
> - Marks taken out by hand and not recorded: the retry is refused.
> - `A_task_refused_at_its_finish_is_retried_at_its_last_step_and_no_author_runs` in `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs` stays as it is.
>
> DOCUMENT
> `docs/salon/concepts/SAL-CN-3-escalation.md`, "A task" only: the end of item 2 of the numbered list says that with no mark left the review or the gate runs again. Say what now happens, and see that the paragraph on retrying a finish still reads true beside it.
>
> DONE when these tests pass with the repository's checks and SAL-CN-3 says what the code does.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A retry now runs `check` and the review on a hand merge made after the work had passed. The build passes, and so do the test classes I ran that cover retries; the workflow's `check` runs the whole first tier.  **The fix** (`Work.Retry` in `src/Salon.Engine/Driver.cs`): a task counts as passed if its step succeeded when it escalated. That is already in the log, so tasks that have already escalated this way are mended too, with no new field on `Escalated`. If such a task was brought up to date since and no mark is left, it is retried as a finish is:  - **No note:** it runs from the first check after the last author, and a gate opens again after that. - **With a note:** it goes to the author.  `FinishOnly` is still only used for a real finish escalation.  **Tests** (`PlanConflictTests.cs`): I wrote them before the fix, and five cases failed, showing:  - With no loop, `check` was skipped, so a hand merge that broke it was still approved. - A note went to the review instead of the author. - A hand merge nothing had recorded was not refused at the retry. - After an approved gate, the author ran again.  The case where a recorded merge leaves the marks in already passed, and still does. `DelegatedAuthorityTests` is unchanged and passes.  **Also changed:** SAL-CN-3, plus the comments in `Driver.cs`, `TaskState.cs` and `Events.cs` that no longer said what happens. The old paragraph on retrying a finish didn't fit a Specialist's task refused at its finish, so I reworded it. `MockTask.cs` needed no change.  **One behaviour to know about:** the refusal for an unrecorded branch move applies to every retry of passed work. That includes a Specialist's refused task with nothing brought up, and one with marks still left. It has to, because an unrecorded move never counts as brought up to date. With the branch where the log expects it, those retries behave as before.  **Not covered:** there is no separate test for a refused Specialist's task that was then brought up to date; it takes the same code path as the other cases. I didn't run the process tier, as nothing that starts git, salon or a server changed. | 172588 | 5a7c3180 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Marks fixed by hand cannot be recorded if plan has not moved   `BringUpToDate` in src/Salon.Engine/Driver.cs records a merge by hand only where its second parent is a commit the task did not hold (`!Repo.IsAncestor(second, head)`). After salon began the merge itself, the task already holds the other branch's tip. Until that branch gains a commit, marks taken out by hand cannot be recorded with `salon update`. The new tests work round this: `MarkedMend` adds docs/notes/later.md to the plan's branch so that there is something to merge. Before this change a retry then ran an author from the log's head and passed over the person's commit. Now it is refused, as item 4 asks, until the branch is moved back or the other branch gains a commit. A way to record such a commit would make the hand fix usable in the usual case. The refusal in `RequireBranchAtHead` also does not name `salon update` or say what can be done. - follow-up: The summary of Work.Retry sits on RequireDraftSubject   In src/Salon.Engine/Driver.cs the summary that opens "The retry of an escalated task" stands above the summary of `RequireDraftSubject`, so that method has two and `Retry` has none. This was so before the task. It belongs on `Retry`, where it could also say that passed work brought up to date since is retried as a finish is. | 187800 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,521 tests passed

## Tool calls

- implement attempt 1: `search_files` 25, `read_file` 12, `list_files` 1, `test` 3, `build` 1
- review attempt 1: `read_file` 13, `search_files` 7, `test` 1

## Friction

- waited: 15 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Marks fixed by hand cannot be recorded if plan has not moved   `BringUpToDate` in src/Salon.Engine/Driver.cs records a merge by hand only where its second parent is a commit the task did not hold (`!Repo.IsAncestor(second, head)`). After salon began the merge itself, the task already holds the other branch's tip. Until that branch gains a commit, marks taken out by hand cannot be recorded with `salon update`. The new tests work round this: `MarkedMend` adds docs/notes/later.md to the plan's branch so that there is something to merge. Before this change a retry then ran an author from the log's head and passed over the person's commit. Now it is refused, as item 4 asks, until the branch is moved back or the other branch gains a commit. A way to record such a commit would make the hand fix usable in the usual case. The refusal in `RequireBranchAtHead` also does not name `salon update` or say what can be done. - follow-up: The summary of Work.Retry sits on RequireDraftSubject   In src/Salon.Engine/Driver.cs the summary that opens "The retry of an escalated task" stands above the summary of `RequireDraftSubject`, so that method has two and `Retry` has none. This was so before the task. It belongs on `Retry`, where it could also say that passed work brought up to date since is retried as a finish is."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
