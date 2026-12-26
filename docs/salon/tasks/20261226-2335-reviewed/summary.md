---
task: 20261226-2335-reviewed
address: SAL-TK-956
workflow: reviewed
stopped: gate
started: 2026-12-26T12:35:22Z
ended: 2026-12-26T13:16:14Z
branch: sal/tk-956
base: 02997170999889419cb9ad77ef8b93c0525fa4ec
tokens: 321065
by-model: claude-opus-5-6=98845, claude-sonnet-5-6=123375
budget: 0
---

# Task 20261226-2335-reviewed

## Task

> Goal: when every step of a task passed, the task then escalated because it could not be finished, and a retry runs the author again, the author's prompt gives the true reason. Today it gives a wrong one.
>
> What is wrong. `PromptBuilder.SentBack` (`src/Salon.Core/PromptBuilder.cs`, line 737) knows only `TaskState.SentBackBy`, the step the retry came from. After such an escalation it writes one of two untrue things:
> - "Step `review` did not pass. Its result:" above a result that passed, where that step has a result.
> - "The person deciding at `approve` sent the work back.", where the workflow's last step is a gate.
>
> What is wanted. In both cases the author is told that the work passed but the task could not be finished, and is given the escalation's reason, quoted with `Fenced`. The reason is often written to the person: `TakeInConflict` in `src/Salon.Engine/Driver.cs` (line 2133) tells them how to merge by hand and what a retry does. So say that these are salon's words to the person, and not instructions to the author. The person's note already has its own section, "A note on why this step runs again", earlier in the prompt. Leave it there, and do not print it twice.
>
> Which escalations count. Those recorded when the last finished step had passed, and that did not stop a step before it ran:
> - `Escalated.OfFinish`, from `TakeInConflict`.
> - The escalation for marks of a merge left in files (`Driver.cs` line 1686). It names the last step of the work, which passed, and does not set `OfFinish`. Its retry gives the author the same wrong words. Do not set `OfFinish` on it: that flag also decides what a retry without a note runs, and `Marks_of_a_merge_left_in_files_are_retried_by_the_author` holds that it is not set.
> When `TaskState.Apply` folds an `Escalated`, `Phase` is `Succeeded` in these cases and `Failed` where a step failed.
>
> Where to start: `TaskState.Apply` in `src/Salon.Core/TaskState.cs`, the cases `Escalated` and `Retried`, and `SentBackBy` with its summary (line 257). The state does not keep the reason today. Have it keep the reason from the events the log already holds, and add no field to an event, so that a task that has already escalated is told rightly too.
>
> Traps:
> - What is kept lives and ends with `SentBackBy`. A later `LoopIteration`, `GateSentBack`, `ConflictBegun`, or retry of a real failure ends it.
> - It outlasts a stop before the run. If the author sent back this way is stopped before it runs (`Escalated.BeforeRun`) and retried (`Retried.BeforeRun`), it is still told of the finish, and not of the reason for that stop. `A_retry_of_a_step_stopped_before_it_ran_leaves_it_as_it_was_about_to_run` in `tests/Salon.Core.Tests/InterveningTests.cs` shows that order of events.
> - `PromptBuilder.LastAccount` (line 759) says "It is the result above" where the step sent itself back. Where the last step of the work is the author itself, the new words print no result, so its account must be given whole.
>
> What does not change: which step a retry runs (`TaskState.RetryStep`), and the prompt after a failed review, a failed check, a failed author, or a gate where the person did send the work back.
>
> Tests, in `InterveningPromptTests` in `tests/Salon.Core.Tests/InterveningTests.cs`, which has the helpers `State` and `Done`. Copy `A_gate_that_sent_the_work_back_says_so_and_not_that_no_result_was_recorded` (line 573), which cuts out the one section:
> - A finish that escalated, where the last step is a review that passed. The prompt holds the reason and the note, and not "did not pass".
> - The same where the last step is a gate. The prompt does not say that the person sent the work back.
> - An escalation for marks left, without `OfFinish`, named at the review that passed.
> - A finish that escalated, then a real failure of the review that sends the work back. The prompt gives the review's result as now, and nothing of the finish.
> - The stop before the run, and the author's own account, from the traps above.
> - A failed review or check that escalated and was retried reads as it does today.
> In `tests/Salon.Engine.Tests/PlanConflictTests.cs`, extend `With_no_loop_a_finish_retried_with_a_note_goes_back_to_the_author` (line 245) to look at the prompt that the author was really given.
>
> Done when these tests pass, and the first three have been seen to fail on the old code.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: An author run again after an unfinished finish is now told that the work passed but the task could not be finished. The prompt quotes the escalation's reason as salon's words to the person, not as instructions. It no longer says a passing review "did not pass", or that the person at the gate sent the work back.  - **State** (`src/Salon.Core/TaskState.cs`): the new `SentBackUnfinished` keeps the reason from events the log already holds, so tasks that have already escalated are told correctly too. No event gained a field. It starts and ends with `SentBackBy`, and survives a stop before the run. - **Prompt** (`src/Salon.Core/PromptBuilder.cs`): `SentBack` uses that reason when there is one. `LastAccount` then gives an author's own account in full. - **Unchanged:** which step a retry runs, and the prompt after a failed review, check or author, or after a gate sent the work back.  **Tests:** I added tests for your cases to `InterveningPromptTests`, plus one for a gate that sends the work back after an unfinished finish. I also extended `With_no_loop_a_finish_retried_with_a_note_goes_back_to_the_author` to read the prompt the author was really given.  On the old code, your first three tests failed, as did the stop-before-run test and the engine test. With the change, the selected classes pass. I didn't run the whole first tier; the `check` step does that.  **Docs:** I couldn't edit `docs/salon/concepts/SAL-CN-3-escalation.md`, which doesn't say what such an author is told. The report has a suggested sentence for it. | 123375 | fc10dc31 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: SAL-CN-3 does not say what the author is told   `docs/salon/concepts/SAL-CN-3-escalation.md` (lines 38 to 47) says that a finish retried with a note goes back to the author though the work passed, but not what that author is told. The author of this change reported that it could not edit the file. After "though it passed." it could say: "That author is told that the work passed but the task could not be finished, and is given the escalation's reason as salon's words to the person. So is one that runs again because marks of a merge were left in files." The next sentence, on a step stopped before it ran, still holds as written. | 197690 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,468 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 8, `list_files` 1, `test` 4
- review attempt 1: `read_file` 13, `search_files` 10, `test` 1

## Friction

- waited: 27 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: SAL-CN-3 does not say what the author is told   `docs/salon/concepts/SAL-CN-3-escalation.md` (lines 38 to 47) says that a finish retried with a note goes back to the author though the work passed, but not what that author is told. The author of this change reported that it could not edit the file. After "though it passed." it could say: "That author is told that the work passed but the task could not be finished, and is given the escalation's reason as salon's words to the person. So is one that runs again because marks of a merge were left in files." The next sentence, on a step stopped before it ran, still holds as written."

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
