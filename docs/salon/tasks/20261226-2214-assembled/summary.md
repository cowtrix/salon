---
task: 20261226-2214-assembled
address: SAL-TK-949
workflow: assembled
stopped: gate
started: 2026-12-26T11:14:50Z
ended: 2026-12-26T12:18:42Z
branch: sal/tk-949
base: 810156ae278355bbf0d7c000092c43c016caf2f3
tokens: 679790
by-model: claude-opus-5-6=192772, claude-sonnet-5-6=294246
budget: 0
---

# Task 20261226-2214-assembled

## Task

> Goal: when a task has escalated because its review or check failed the work, and the workflow has no loop for that step, a retry runs the author again, then the steps after it. Today such a retry runs only the failed step again, on unchanged files.
>
> The person's decision, 26 December 2026: "Yes the light workflow should still be able to retry back to the implementer, it should just escalate on one review failure as it did here." So a failed `confirm` still stops the task at once. Add no loop to any workflow, and leave what `Planner.Next` does after a failure as it is.
>
> Of the built-in workflows, `light` and `direct` have no loops, so both have the gap, at the check and at the review. `reviewed`, `docs`, `plan` and `specialist` have a loop from each such step. A repository's own workflow file or an assembled workflow can have the gap too.
>
> Start here:
> - `src/Salon.Engine/Driver.cs`: `Work.Retry` (line 2379) and `SentBackTo` (2410), which takes the step from `workflow.Loops` and falls back to the failed step. `FollowWaitAsync` retries through the same method. `AfterHandMerge` (2433) says in words what a retry will do. The summary of `RetryAsync` (829) states the old rule.
> - `src/Salon.Mock/MockTask.cs` line 221 repeats the loop lookup. Put the rule in one place in `src/Salon.Core` that both use.
> - `src/Salon.Core/TaskState.cs`: `AttemptHistory` and `FinishedAttempt.NoAccount` tell an attempt that gave a result from one that gave none.
>
> The rule for a retry, in this order:
> 1. What `Retry` settles before it calls `SentBackTo` stays: a step stopped before it ran, and a finish that escalated and is retried with no note.
> 2. A check that faulted, or failed only as the base does, runs again itself, as now.
> 3. A loop from the failed step decides, as now.
> 4. With no loop, a Verify step whose last attempt gave a failing review goes back to the last author before it that it verifies. A check step that failed goes back to the last author before it.
> 5. With no loop, a finish that escalated and is retried with a note goes back to the author in the same way as from the last step of the work, though that step passed.
> 6. Otherwise the failed step runs again: an author that failed, a reviewer whose attempt gave no review (no answer, stopped at its time, `cannot_do`, a scope violation), and a step with no author before it.
>
> Settled:
> - The author is already given what it needs. `Retried.From` becomes `SentBackBy`, from which `PromptBuilder` prints the failed step's result, and the note goes to the step that runs. A Verify step is shown the retry notes and the author's new result. Prove this with a test and change `PromptBuilder` only if it fails.
> - An author run again that finds nothing to change passes, where the task has a commit from earlier, and the check and the review run again. This is for a review that failed only for want of a proof which the note or the author's new account then gives. The code already allows it: `Driver.cs` line 3669 fails an unchanged step only while `State.Head == State.BaseCommit`. Keep that condition and add the test. A first attempt that changes nothing still fails.
> - `AuthorToResolve` decides whether salon by itself sends a merge conflict to an author. It stays bound to a loop, so a workflow with no loop still escalates on a conflict. Only the words of `AfterHandMerge` follow the new rule. They are made before the escalation is recorded, so `State.FinishEscalated` is not yet set at that point.
> - The escalation reason "No loop to retry" (`Planner.cs` line 105) now misleads, as it stands beside a Retry that works. Say instead that the workflow does not send the work back by itself.
>
> Say what a retry does wherever it is said, and agree in all of them:
> - the page: the tip of Retry in `src/Salon.UI/Acts.cs` line 181, "Run the failed step again". It is a short tip.
> - the terminal: the usage text in `src/Salon.Cli/Program.cs`, `salon retry` at line 46 and the explanations from line 171. Line 1764 is about a faulted check and stays true.
> - agents: `src/Salon.Core/Texts/owner-tool-retry-task.md`, the description of `retry_task` in `src/Salon.Tools.Mcp/McpToolServer.cs` line 596, and `src/Salon.Core/Texts/desk.md` line 73, which says that a check with no loop only runs again and that no one reads the note.
> - documents: `docs/salon/concepts/SAL-CN-3-escalation.md` under "A task" and "In a plan"; `docs/salon/manual/workflows.md`, where `direct` and `light` are described; `docs/salon/manual/commands.md` line 205. Give the whole rule once, in SAL-CN-3, and keep the others short.
>
> Tests:
> - `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`, `The_light_workflow_escalates_without_a_retry_when_confirmation_is_refused` (line 242), has the script to copy and must go on passing.
> - `tests/Salon.Engine.Tests/InterveningTests.cs` has the retry tests. `Retry_of_a_failed_check_with_no_loop_runs_that_check_again_and_nothing_before_it` (line 131) holds the old rule for a check and changes with it. `Retry_of_a_failed_agent_step_with_no_loop_runs_it_again_and_can_reach_the_gate` must still pass unchanged.
> - `tests/Salon.Engine.Tests/PlanConflictTests.cs` lines 153 and 268 hold the old words of `AfterHandMerge`.
> - `tests/Salon.Engine.Tests/UpToDateTests.cs`, `A_step_that_changes_nothing_after_work_was_merged_has_not_failed_for_that` (line 297), shows a script that changes nothing.
> - `tests/Salon.Engine.Tests/SummaryAndCliTests.cs` line 31 and `Approved/summary.md` beside it hold the old reason.
>
> Done when tests show each of these:
> - `light`, `confirm` fails: the task escalates at once with no loop. A retry with a note runs `implement`, `check` and `confirm` in that order. The prompt of `implement` holds the review's result and the note, and that of `confirm` holds the note and the author's new result.
> - The same retry where the author changes nothing reaches the gate.
> - `direct`: a retry after a failed review, and one after a failed check, runs `implement`.
> - With no loop, a reviewer that gave no answer runs again itself, and so does a check that faulted twice.
> - With no loop, a finish that escalated goes to the author when retried with a note, and only the finish is tried again without one.
> - A workflow with loops retries as before.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A retry now runs the author again, then the steps after it, when a review or check failed the work and the workflow has no loop for that step. So in `light`, a refused `confirm` still stops the task at once, and retrying it runs `implement`, `check` and `confirm`.  **The rule** is in one place, `TaskState.RetryStep`, which the real driver and the mock both use: - A loop from the failed step still decides, as before. - A faulted check, one that failed only as the base does, or a reviewer that gave no review runs again itself. - A finish that escalated goes back to the author only if you retry it with a note.  No workflow gained a loop, and `Planner.Next` treats a failure as before. I only reworded its reason from "No loop to retry" to "The workflow does not send the work back by itself". The page tip, terminal help, agent texts, the escalation concept (`SAL-CN-3`) and the manual now describe the new behaviour.  **Checks:** the build passed, and so did the retry-related test classes, including 527 engine and 31 Core tests run on every tier. The new and updated tests cover: - `light` retries, both where the author changes something and where it changes nothing; - `direct` after a failed check or review; - a reviewer that gave no answer, and a check that faulted twice; - a finish retried with a note.  I did not run the whole test suite; the workflow's checks come after this step. I also did not look at the page to see the new tip.  **One thing left:** if a finish escalates and you retry it with a note, the author's prompt says the last step "did not pass" and then shows its passing result. Workflows with loops already did this, and `direct` and `light` can now too. I reported it as a follow-up. | 227020 | 3b01b575 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: retry_task text is wrong for a silent reviewer with a loop   `src/Salon.Core/Texts/owner-tool-retry-task.md` now says without condition: "A check that faulted, or a reviewer that gave no review, runs again." For the reviewer this holds only where the workflow has no loop from that step. `TaskState.RetryStep` (src/Salon.Core/TaskState.cs:574) takes a loop from the failed step before it looks at whether the last attempt gave a review. In `reviewed`, which loops `review` to `implement`, a retry after a reviewer that gave no answer, was stopped at its time or broke its scope therefore runs `implement`, and `implement` gets the note. Rule 3 of the task and point 2 of the new list in SAL-CN-3 say the same, so the code is right and this text contradicts both. A plan's owner told this would write its note to the reviewer, and the author would read it. The task asks that every place that says what a retry does agrees.      Mend: put the loop first, as desk.md does. For example: "Where the workflow sends the failures of the failed step back to an earlier step, the earlier step runs. Where the workflow does not, work that a review or a check failed goes back to the author, and a reviewer that gave no review runs again. A check that faulted always runs again." The faulted check is right as it stands, because it comes before any loop. No code or test needs to change for this. - follow-up: Author is told a passed step "did not pass"   Where a finish escalated and is retried with a note, `Retried.From` is the workflow's last step, and `PromptBuilder.SentBack` (src/Salon.Core/PromptBuilder.cs:747) opens with "Step `x` did not pass. Its result:" before a result that passed. Workflows with a loop from the last step of the work already did this. With this change a workflow with no such loop does it too. The task said to change `PromptBuilder` only if the proof of the prompts failed, and it did not, so this is work for later: say that the task's finish escalated, and why. | 210390 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A retry now runs the author again, then the steps after it, when a review or check failed the work and the workflow has no loop for that step. So in `light`, a refused `confirm` still stops the task at once, and retrying it runs `implement`, `check` and `confirm`.  **The rule** is in one place, `TaskState.RetryStep`, which the real driver and the mock both use: - A faulted check, or one that failed only as the base does, runs again itself. - Otherwise a loop from the failed step decides, as before. - With no loop, work failed by a review or check goes back to the author. A reviewer that gave no review runs again itself. - A finish that escalated goes back to the author only if you retry it with a note.  No workflow gained a loop, and `Planner.Next` treats a failure as before. Only its reason changed, from "No loop to retry" to "The workflow does not send the work back by itself". The page tip, terminal help, agent texts, the escalation concept (`SAL-CN-3`) and the manual describe the new behaviour.  **This attempt** fixes the review's finding. The `retry_task` text for a plan's owner said a reviewer that gave no review always runs again. It now says a loop comes first, which matches the code and `SAL-CN-3`.  **Checks:** - **This attempt:** the build passed. The retry-related test classes passed, apart from the text rules, which caught one over-long sentence in my new wording. After I split it, the text rules and owner-news tests passed. - **First attempt:** the retry-related classes, including 527 engine and 31 Core tests, passed on every tier. - **Page:** I looked at the Retry tip on the mock page, and it reads "Run the failed work again".  I did not run the whole test suite; the workflow's checks come next.  **One thing left:** if a finish escalates and you retry it with a note, the author's prompt says the last step "did not pass" and then shows its passing result. Workflows with a loop from that step already did this, and `direct` and `light` can now too. I reported it as a follow-up. | 67226 | dc6c4337 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Author is not told that the finish escalated   Where a finish escalated and is retried with a note, `Retried.From` is the workflow's last step. `PromptBuilder.SentBack` (src/Salon.Core/PromptBuilder.cs:737) then tells the author one of two things. Where the last step has a result, it says "Step `x` did not pass. Its result:" above a result that passed. Where the last step is a gate, it says "The person deciding at `approve` sent the work back." Neither says that the finish could not be made, or why. Workflows with a loop from the last step of the work already did this. Since this change, workflows with no such loop do it too. The task said to change `PromptBuilder` only if the proof of the prompts failed, and that proof passes, so this change need not do it. The mend is to say that the task's finish escalated, with the escalation's reason. | 175154 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `DC4856A0FFCAAB4B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,458 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,458 tests passed

## Tool calls

- implement attempt 1: `search_files` 27, `read_file` 30, `build` 2, `test` 2
- review attempt 1: `read_file` 9, `search_files` 16, `test` 1
- implement attempt 2: `read_file` 6, `search_files` 11, `build` 1, `test` 2, `look` 3
- review attempt 2: `read_file` 6, `search_files` 14, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 37 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: Author is not told that the finish escalated   Where a finish escalated and is retried with a note, `Retried.From` is the workflow's last step. `PromptBuilder.SentBack` (src/Salon.Core/PromptBuilder.cs:737) then tells the author one of two things. Where the last step has a result, it says "Step `x` did not pass. Its result:" above a result that passed. Where the last step is a gate, it says "The person deciding at `approve` sent the work back." Neither says that the finish could not be made, or why. Workflows with a loop from the last step of the work already did this. Since this change, workflows with no such loop do it too. The task said to change `PromptBuilder` only if the proof of the prompts failed, and that proof passes, so this change need not do it. The mend is to say that the task's finish escalated, with the escalation's reason."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner-tool-retry-task.md`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Acts.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/Approved/summary.md`
- `tests/Salon.Engine.Tests/CheckStepRerunTests.cs`
- `tests/Salon.Engine.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
