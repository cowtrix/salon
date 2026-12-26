---
task: 20261227-0036-docs
address: SAL-TK-958
workflow: docs
stopped: gate
started: 2026-12-26T13:36:58Z
ended: 2026-12-26T13:40:17Z
branch: sal/tk-958
base: 212b982126452e656a0e7cd500e4e671b49f6b6f
tokens: 185243
by-model: claude-opus-5-6=42279, claude-sonnet-5-6=100685
budget: 0
---

# Task 20261227-0036-docs

## Task

> Add two sentences to `docs/salon/concepts/SAL-CN-3-escalation.md`, under "A task". Nothing else is to change.
>
> The paragraph that begins "Every note a task is retried with is kept" says that an escalation from a task's finish, retried with a note, sends the work back to the author of the last step of the work, "though it passed". It does not say what that author is told. SAL-TK-956, now merged, settled that in code and could not write this file.
>
> Directly after "though it passed.", and before "A step stopped before it ran", say this, in these words or clearer ones of the same length:
>
> "That author is told that the work passed but the task could not be finished, and is given the escalation's reason, as salon's words to the person and not as instructions. So is an author that runs again because marks of a merge were left in files."
>
> Check the words against the code as merged, and correct them where they differ from it:
> - `PromptBuilder.SentBack` in `src/Salon.Core/PromptBuilder.cs`: the branch on `state.SentBackUnfinished` is what the author reads.
> - `TaskState` in `src/Salon.Core/TaskState.cs`: `SentBackUnfinished` and `UnfinishedReason`, and how `Escalated`, `Retried`, `LoopIteration` and `GateSentBack` set and clear them.
> - `InterveningPromptTests` in `tests/Salon.Core.Tests/InterveningTests.cs`: `A_task_that_could_not_be_finished_tells_the_author_why_and_not_that_the_review_did_not_pass` covers both cases, the finish that escalated and the marks of a merge left in files.
>
> The sentence on a step stopped before it ran still holds as written. Rewrap the lines of that paragraph only as far as the new words need.
>
> Done when the paragraph says what the author is told in both cases, agrees with the code, and the diff touches no other paragraph and no other file.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I added the two sentences to `docs/salon/concepts/SAL-CN-3-escalation.md` under "A task", between "though it passed." and "A step stopped before it ran". I used your wording unchanged, and no other paragraph or file is touched.  **Checked against the code, by reading it:** - `PromptBuilder.SentBack` tells the author that the work passed but the task could not be finished. It quotes the reason as salon's words to the person, not as instructions. - `TaskState` keeps that reason both for a finish that escalated and for merge marks left in files, because the last step had passed in both cases. - A loop back, a send back from a gate or a conflict begun clears it. A retry after a failed step replaces it with nothing. A retry after a stop before the run keeps it. - `A_task_that_could_not_be_finished_tells_the_author_why_and_not_that_the_review_did_not_pass` covers both cases.  **Not verified:** I ran no tests, as I have no shell and only documentation changed.  **Possible follow-up, also in the report:** the comment at `src/Salon.Engine/Driver.cs:1685` says a retry after merge marks goes back to the author. From the code, it wouldn't if the workflow has no loop from its last step and that step is a reviewer; the reviewer would run again instead. This seems reachable only by starting a mend by hand with such a workflow. The new sentences are still accurate, since they only describe an author that does run again. | 100685 | 4852a823 |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The loop's author is told the same, and that is not said   docs/salon/concepts/SAL-CN-3-escalation.md:45. "That author" points back to the author reached "with no loop from there". In the code, an author that a loop goes back to is told the same: `TaskState.RetryStep` returns `loop.BackTo`, and `Retried` sets `SentBackUnfinished` from `UnfinishedReason` whichever way the step was chosen. The new sentence is true and is the wording the task gave, so it need not hold this change. "The author is told ..." in place of "That author is told ..." would cover both. - follow-up: Comment at Driver.cs:1685 promises more than the code does   The comment on the escalation for marks of a merge says "a retry is to go back to the author". That escalation does not set `OfFinish`, and its last step passed. So where the workflow has no loop from the last step of the work and that step is a reviewer or a check, `TaskState.RetryStep` returns that step itself, even with a note, and no author runs. The author of this change reported the same, and reading `RetryStep` confirms it. The new document sentence stays true, as it speaks only of an author that does run again. Either the comment or the retry wants mending. | 84558 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `BE48C48AD796AF3A`

## Tool calls

- write attempt 1: `read_file` 5, `search_files` 9
- review attempt 1: `read_file` 4, `search_files` 7

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: The loop's author is told the same, and that is not said   docs/salon/concepts/SAL-CN-3-escalation.md:45. "That author" points back to the author reached "with no loop from there". In the code, an author that a loop goes back to is told the same: `TaskState.RetryStep` returns `loop.BackTo`, and `Retried` sets `SentBackUnfinished` from `UnfinishedReason` whichever way the step was chosen. The new sentence is true and is the wording the task gave, so it need not hold this change. "The author is told ..." in place of "That author is told ..." would cover both. - follow-up: Comment at Driver.cs:1685 promises more than the code does   The comment on the escalation for marks of a merge says "a retry is to go back to the author". That escalation does not set `OfFinish`, and its last step passed. So where the workflow has no loop from the last step of the work and that step is a reviewer or a check, `TaskState.RetryStep` returns that step itself, even with a note, and no author runs. The author of this change reported the same, and reading `RetryStep` confirms it. The new document sentence stays true, as it speaks only of an author that does run again. Either the comment or the retry wants mending."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
