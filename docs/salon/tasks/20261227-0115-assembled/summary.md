---
task: 20261227-0115-assembled
address: SAL-TK-964
workflow: assembled
stopped: gate
started: 2026-12-26T14:16:25Z
ended: 2026-12-26T15:10:26Z
branch: sal/tk-964
base: b630c179ff2f71f197a79a49f36b06cb05388de3
tokens: 526787
by-model: claude-opus-5-6=156884, claude-sonnet-5-6=213019
budget: 0
---

# Task 20261227-0115-assembled

## Task

> WHAT IS WRONG
> Where every step passed and marks of a merge are left in files, `DriveAsync` in `src/Salon.Engine/Driver.cs` escalates (`case Finish ... when MarksLeft() is { } marks`), naming the last step of the work. Its comment says that a retry is to go back to the author. That does not always happen, and only an author can take the marks out. No author runs, the marks stay, and the task escalates again. SAL-TK-949 was to end such dead ends.
>
> This was found by reading; nothing was run. Show each case with a failing test first.
> - `Driver.RetryAsync` and `FollowWaitAsync` hand `Work.Retry` the state's `CurrentStep`, not the step that the escalation names. `Escalated` leaves `CurrentStep` alone unless it is `BeforeRun`.
> - Case 1, no loop and no user's gate, such as a mend of a plan run with `direct` or `light` (a plan's task runs without the last gate): `CurrentStep` is the review. The escalation does not set `OfFinish` and the review passed, so `TaskState.RetryStep` returns the review itself.
> - Case 2, any workflow with a gate, also `reviewed` with its loops: the first such escalation comes with the review as `CurrentStep`, as the approval still stands, and a retry goes to the author. The work then comes back to the gate. If marks are still there and the person approves, `CurrentStep` is the gate. No loop goes from the gate, so `RetryStep` returns the gate, which only opens again.
>
> WHAT IS WANTED
> 1. A retry of that escalation, with or without a note, counts as of the last step of the work (`Workflow.LastOfTheWork`). Where a loop goes from that step, the step it goes back to runs. With no loop, the last author that the step verifies runs, as after a review that failed the work. The steps after it follow.
> 2. Do not set `OfFinish` on it: `Marks_of_a_merge_left_in_files_are_retried_by_the_author` holds that.
> 3. A finish that escalated for another reason goes on as now: with no note, only the finish is tried again.
> 4. The author is told the true reason, as SAL-TK-956 built it (`SentBackUnfinished` in `TaskState`, `PromptBuilder.SentBack`).
> 5. A task that has already escalated this way is mended too. So tell this escalation from the others by what is recorded already, and not by a new field on `Escalated`.
>
> TELLING IT APART
> - The nearest neighbour is the next case in `DriveAsync`: `Unauthorised()` at the finish, for a Specialist's task. It too has no `OfFinish` and a last step that passed. It names the last step of the workflow, so with no gate it names the same step as this one. Its retry must go on as it does now.
> - So "passed, and not `OfFinish`" is not enough, and nor is the step named.
> - One way, suggested and not settled: `Work.Retry` asks `MarksLeft()` again and hands the answer to `RetryStep`. It reads the files and the logs as they are, and `MarksLeft` is asked before `Unauthorised`. Another is the reason in the log. Choose, and say why in your account.
> - `MarksLeft` also answers where the files could not be read. Treat that as the same escalation, as a loop does today.
> - Keep `RetryStep` the one place that names the step. `AfterHandMerge` in `Driver.cs` and `src/Salon.Mock/MockTask.cs` call it too.
> - Correct the comment at the escalation and those on `RetryStep` and `RetryAsync` where they no longer say what happens.
>
> TESTS
> - Case 1, retried with a note and without: the author runs, then the check and the review, and the task ends approved once the marks are out. A conflict of the task's own begins only where a loop goes to an author, so with no loop the marks must come from a mend. Copy `A_mend_that_leaves_a_mark_in_a_file_escalates_and_is_not_merged`, `Conflicting` and `Mend` in `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`. Put the new test in `tests/Salon.Engine.Tests/PlanConflictTests.cs`, as another task is changing `PlanSchedulerTests.cs`. The author's prompt holds the reason and does not say that the review did not pass.
> - Case 2: extend `A_conflict_left_unresolved_escalates_naming_the_file_and_the_retried_work_comes_back_to_the_person` in `tests/Salon.Engine.Tests/MergeBackTests.cs`, or copy it: the retried author leaves the marks again, the person approves, and the next retry runs the author.
> - The neighbour: a Specialist's task refused at its finish, in a workflow with no gate, is retried at the step it is retried at today. `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs` has the fixture.
> - An escalated finish retried with no note still runs no step: `A_finish_that_escalated_is_retried_without_running_a_step` in `PlanConflictTests.cs` stays as it is.
>
> DOCUMENT
> `docs/salon/concepts/SAL-CN-3-escalation.md`, "A task", and no other section:
> - The numbered list says in order which step a retry runs. Add this case in its right place, and see that the items after it still hold.
> - In the paragraph "Every note a task is retried with is kept", "That author is told that the work passed" becomes "The author is told that the work passed", since an author that a loop goes back to is told the same.
>
> DONE when the tests above pass with the repository's checks, and SAL-CN-3 says what the code does.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A retry of the "marks of a merge are still in files" escalation now runs an author. Both cases failed in tests before the fix and pass after it. The build passes, and so does a selection of 910 first-tier tests around retries, conflicts, escalation and the page.  **The fix** - `Work.Retry` asks `MarksLeft()` again and passes the answer to `TaskState.RetryStep`, which is still the one place that names the step. - `RetryStep` uses it only where the work had passed and the escalation was not `OfFinish`. It then counts from the last step of the work: that step's loop target, or else the last author it verifies. - A Specialist's task refused at its finish retries as before. It is only refused once no marks are left. - I corrected the comments at the escalation, on `RetryStep`, `RetryAsync` and `SentBackBy`.  **Why ask the files again, not read the reason in the log** - It doesn't depend on the wording of a message, so tasks that have already escalated are mended too. - If someone has since removed the marks and recorded that with `salon update`, a retry behaves as it did before and sends no author after marks that are gone. In that one situation the retry does not count as of the last step of the work.  **Tests** - **Mend with no loop:** a new test in `PlanConflictTests`, with and without a note. - **Gated workflow:** I extended the existing test in `MergeBackTests`. - **Neighbouring Specialist refusal:** a new test in `DelegatedAuthorityTests`. It passed before and after the fix. It uses a plan's task, because only a plan's task may run `direct` without the gate.  **SAL-CN-3, "A task"** - I added the case as item 2 of the list and changed "That author" to "The author". - I also made one change you didn't ask for. "An escalation from a task's finish … retried with no note tries only the finish again" now says "other than for such marks", because it would otherwise contradict item 2.  **Left as it is:** after a gate, the retry is still recorded as coming from the gate, so the summary reads "after approve escalated, had implement run again".  I did not run the process tier, since nothing that starts git, salon or a server changed. I also did not test the case where the files can't be read; it goes through the same path. | 162417 | a37f0ccc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-CN-3 item 2 is false once the marks are gone   The new item 2 in docs/salon/concepts/SAL-CN-3-escalation.md says without condition that after an escalation for marks of a merge the retry counts as of the last step of the work, so an author runs. The code does that only while MarksLeft() still answers at the retry (Work.Retry in src/Salon.Engine/Driver.cs, `marksLeft: MarksLeft() is not null`).      Where the marks were taken out by hand and recorded with `salon update`, or where the escalation was for files that could not be read and they now can be and hold no marks, marksLeft is false. The escalation has no OfFinish and the work passed, so with no loop RetryStep returns the step the task stood at: the review, or the gate after an approval. No author runs, with a note or without. The implement account says this for the hand-removed marks, but the concept does not. The task is done only when SAL-CN-3 says what the code does.      Mend: keep the choice of asking MarksLeft() again, as the task offered it. Say in item 2 that it applies while the marks are still there, or the files still cannot be read, when the task is retried, and that otherwise the items after it decide. Then check the later sentence 'An escalation from a task's finish, other than for such marks, ...' against it. That line also now runs well past the width the paragraph is wrapped at; wrap it again.      The comment at the escalation in DriveAsync ('a retry is to run an author') and the end of the summary on RetryAsync ('an author takes them out, with a note or without') make the same unconditional claim. Put the condition in one of them. - follow-up: Marks removed by hand: the retry skips the check   Found by reading, not run. After an escalation for marks, a person may take them out in a merge commit and record it with `salon update` (BringUpToDate, RecordMerge). FinishEscalated is false, so Work.Retry never reaches the BroughtUpSinceEscalated branch that runs FirstAfterAuthors() for a finish that escalated. In `direct` or `light` with no gate, only the review runs again, and the task then finishes and merges into the plan's branch with the `check` step never run on the hand merge. After an approved gate, only the gate opens again. It was so before this change, and it follows from the way of telling the escalation apart that the task itself suggested, so it is not held against the work. The steps after the last author should run there, as they do for an OfFinish escalation. A Specialist's refusal at the finish must keep its retry, so that needs the recorded reason (UnfinishedReason) or the like to tell the two apart. | 185798 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A retry of the "marks of a merge are still in files" escalation now runs an author while the marks remain, or the files still can't be read. The build passes.  **The fix** - `Work.Retry` asks `MarksLeft()` again and passes the answer to `TaskState.RetryStep`, which is still the one place that names the step. - `RetryStep` uses it only where the work had passed and the escalation was not `OfFinish`. It then counts from the last step of the work: that step's loop target, or else the last author it verifies. - A Specialist's task refused at its finish retries as before, because it is only refused once no marks are left. - I corrected the comments at the escalation and on `RetryStep`, `RetryAsync` and `SentBackBy`.  I asked the files again rather than reading the reason in the log. This doesn't depend on the wording of a message, so tasks that have already escalated are mended too. The catch: if the marks are gone by the time of the retry, no author is sent after them, and the retry behaves as it did before.  **SAL-CN-3, "A task"** - **New item 2:** the retry counts as of the last step of the work only while the marks are still there, or the files still can't be read. The review found my earlier wording claimed this unconditionally. Once no mark is left, the later items decide, applied to the step the task stood at (the review, or the gate after an approval). - **"The author":** "That author" is now "The author", as the task asked. - **One change you didn't ask for:** the sentence about a finish escalation retried with no note now says "other than for marks of a merge", so it doesn't contradict item 2. I also rewrapped that paragraph.  **Tests** - **Mend with no loop:** a new test in `PlanConflictTests`, with and without a note. - **Gated workflow:** I extended the existing test in `MergeBackTests`. - **Specialist refusal:** a new test in `DelegatedAuthorityTests`, which passed both before and after the fix. It uses a plan's task, because only a plan's task may run `direct` without the gate.  Both failing cases failed before the fix in my first attempt and passed after it, as did a selection of 910 first-tier tests. This attempt changed only the concept and two comments. I rebuilt and re-ran `PlanConflictTests`, `MergeBackTests`, `DelegatedAuthorityTests` and `TextRulesTests`, and all 78 passed.  **Left as it is** - **Marks removed by hand:** if they're merged out and recorded with `salon update`, a retry only reruns the step the task stood at. In `direct` or `light` with no gate, `check` then never runs on the hand merge. It was like this before; I found it by reading and haven't run it. It's worth a follow-up task. - **Summary wording after a gate:** the retry is still recorded as coming from the gate, so the summary reads "after approve escalated, had implement run again".  **Not verified:** no test covers the case where the files can't be read, though it takes the same path as marks found. I didn't run the process tier, since nothing that starts git, salon or a server changed. | 50602 | 10f5aff4 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Marks removed by hand: the retry skips the check   Carried over from the first review; found by reading, not run. After an escalation for marks, a person may take them out in a merge commit and record it with `salon update`. The escalation has no OfFinish, so `Work.Retry` in src/Salon.Engine/Driver.cs never reaches the BroughtUpSinceEscalated branch that runs FirstAfterAuthors(). With `direct` or `light` and no gate, only the review runs again, and the task then merges into the plan's branch with `check` never run on the hand merge. After an approved gate, only the gate opens again. It was so before this change, and SAL-CN-3 item 2 now says which step is retried there. A mend must leave the retry of a Specialist's refusal at the finish as it is, so it needs something recorded, such as the reason, to tell the two apart. | 127970 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,492 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,492 tests passed

## Tool calls

- implement attempt 1: `search_files` 21, `read_file` 23, `test` 3, `build` 1, 2 refused
- review attempt 1: `read_file` 13, `search_files` 8, `test` 1
- implement attempt 2: `read_file` 2, `search_files` 6, `build` 1, `test` 1
- review attempt 2: `read_file` 7, `search_files` 8, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 29 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Marks removed by hand: the retry skips the check   Carried over from the first review; found by reading, not run. After an escalation for marks, a person may take them out in a merge commit and record it with `salon update`. The escalation has no OfFinish, so `Work.Retry` in src/Salon.Engine/Driver.cs never reaches the BroughtUpSinceEscalated branch that runs FirstAfterAuthors(). With `direct` or `light` and no gate, only the review runs again, and the task then merges into the plan's branch with `check` never run on the hand merge. After an approved gate, only the gate opens again. It was so before this change, and SAL-CN-3 item 2 now says which step is retried there. A mend must leave the retry of a Specialist's refusal at the finish as it is, so it needs something recorded, such as the reason, to tell the two apart."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Mock/MockTask.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/MergeBackTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
