---
task: 20261227-0229-reviewed-2
address: SAL-TK-973
workflow: reviewed
stopped: gate
started: 2026-12-26T15:29:49Z
ended: 2026-12-26T16:43:03Z
branch: sal/tk-973
base: 80631231f394d03e1ce95d93f5b3687000864265
tokens: 500599
by-model: claude-opus-5-6=124161, claude-sonnet-5-6=252277
budget: 0
---

# Task 20261227-0229-reviewed-2

## Task

> Reviewers and authors of recent tasks reported these small gaps. Each stands alone. The person has decided the first, so do that one first. Where one of the others turns out larger than it reads here, leave it and say so in your report.
>
> 1. A PLAN SAYS SINCE WHEN ITS BRANCH HAS HELD MAIN
> While a step runs that started without taking main in, a plan says "main not taken in · last taken in <time>". The time is `PlanState.TookInAt`, which only a taking in sets. A plan's approval and a landing bring the branch level with main as well. So after a landing the time is too old, and after an approval with no taking in since, the line is missing.
> Wanted:
> - The line gives the time since which the branch has held main as main then was: `PlanState.HeldSince` in `src/Salon.Core/PlanRun.cs`, set by an approval, a landing and a taking in.
> - Its words are true of all three, for instance "main not taken in · up to date as of 14:02". The page's field label "Last taken in" in `src/Salon.UI/Components/PlanDoingLine.razor` changes with it.
> - The page, `salon status` and `salon plan show` say the same. `src/Salon.Cli/StatusCommand.cs` and `src/Salon.Cli/PlanCheck.cs` print `PlanDoing.Said`; the page draws the field itself.
> - `TookInAt` keeps its meaning, on `PlanState` and as `TaskDispatched` records it.
> What to know:
> - `PlanActivity.Of` in `src/Salon.Core/PlanDoing.cs` knows that a task lacks main by comparing the task's recorded `TookInAt` with the plan's, and the line goes once main is taken in after the task started. After an approval both are null, so that comparison cannot tell. `Start` in `src/Salon.Engine/PlanTasks.cs` is where it is known (`lacks`). One way is a second optional field on `TaskDispatched`, written beside `TookInAt`, with the `HeldSince` of that moment.
> - A log written before this change must still be read. A task already under way may show no line.
> - Correct the comments on the fields, on `PlanDoing.TookIn` and at the head of `PlanDoingLine.razor`.
> Tests: the line after an approval, after a landing and after a taking in, each with its own time; no line where the branch lacked nothing; and the line gone once main is taken in, or a gate lands, while the task runs. Copy `A_step_started_without_taking_main_in_says_when_it_was_last_taken_in_until_main_is_taken_in_again` in `tests/Salon.Core.Tests/PlanActivityTests.cs`, whose words change. For what is recorded at a start, copy `A_task_started_without_taking_main_in_records_when_it_was_last_taken_in` in `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs`, which must still hold. `A_plan_just_approved_starts_its_step_without_taking_main_in_until_the_interval_has_passed` in the same file has the set-up for a plan just approved.
>
> 2. REFUSALS OF `read_file` THAT NAME WHAT CLASHED
> Agents in most recent tasks were refused with "Choose part (optionally whole), line with lines, or after or offset with count." The words do not say which arguments clashed, and the task's log keeps only the path, so the cause is not known.
> - `ReadFile` in `src/Salon.Tools.Mcp/McpToolServer.cs` turns every clash into a call with the path alone, and `src/Salon.Engine/StepFiles.Read.cs` answers it with those words.
> - Wanted: the refusal names the arguments that were given together and may not be, for instance "part and line do not go together.", and then the modes as now. `lines` without `line` is named as that. No call that is refused today is accepted, and none that is accepted is refused. The refusal is recorded in the log as now, so the friction list then shows the cause.
>
> 3. THE TIER TEST NAMES THE WORD IT MATCHED
> `A_test_with_no_tier_starts_no_process` in `tests/Salon.Core.Tests/TestTierTests.cs` names the test or class but not the text that made it look like a process starter. One author spent two test runs on that. Give the matched text, or the helper it was reached through, in the failure. What is found does not change.
>
> 4. THE PLAN AUTHOR IS TOLD THE WHOLE FORM OF AN ANSWERED QUESTION
> `src/Salon.Core/Texts/plan.md` says that an entry "is headed `**Choice N of <task>: <title>.**`". `Headed()` in `src/Salon.Core/PlanQuestions.cs` takes it only as a list item, `- **Choice …`. One author lost a whole attempt to that. Say in the text that it is a list item, with the dash in the form shown. Do not change what is accepted.
>
> 5. MADE-UP SCENES, so that the `look` tool can show states no scene has. In `src/Salon.Mock/Scenes.cs`:
> - a check of a plan's branch that was kept from before a restart (`KeptFromBefore`): one passed row and one advisory failed row, in `LandingChecks` or a scene beside it;
> - a plan whose waiting change was taken back by its owner (`TakenBack` on `PlanView`), with a reason;
> - a plan with a step under way that started without main, which shows the line of item 1.
> Look at each on the page and say in your report what you saw.
>
> 6. TWO MISSING TESTS
> - The plan summary's lines for a change taken back (`ChangeWithdrawn` in `src/Salon.Core/PlanSummary.cs`): add the event to the test in `tests/Salon.Engine.Tests/PlanSummaryTests.cs` that writes one event for each branch of the writer and already has `ChangeRejected`.
> - "kept from before the restart, not run again" in `src/Salon.Core/CitedLogs.cs` (`Kept`): that `CitedLogs.Of` says it with the checks' names where checks were kept, and does not where none were.
>
> DONE when item 1 is done, each of the others is done or left with its reason, and the repository's checks pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All six items are done. The last build passed, and the selected test classes passed with every tier included. I did not run the whole suite; the `check` step does that.  1. **"Main not taken in" line:** it now reads "main not taken in · up to date as of <time>", and the page's field label is "Up to date as of". The time comes from `HeldSince`, so it is right after an approval, a landing or a taking in.    - A task records `HeldSince` when it starts, and `TookInAt` keeps its meaning.    - A task already under way in an older log shows no line.    - I renamed `PlanDoing.TookIn` to `UpToDateAsOf`, and `PlanTask.TookInAt` to `HeldSince`, since only this line read it. 2. **`read_file` refusals:** they now name what clashed, for instance "part and line do not go together.", then list the modes. `lines` without `line` is named as that. The same calls are accepted and refused as before. 3. **Tier test:** a failure now gives the matched text, or the helper or member it was reached through. What it finds is unchanged. 4. **`plan.md`:** it now says an answered question's entry is a list item that starts with its dash. 5. **Made-up scenes:** I looked at all three on the page.    - `change-taken-back` (new): the plan shows "Change 1 was taken back by the plan's owner: The step it added is already done by another plan."    - `behind-main` (new): the plan shows "main not taken in" with "Up to date as of 18:00:00".    - `landing-checks`: the passed `build` row and the failed advisory `browser` row now say "kept from before the restart".    - In `landing-checks`, the `browser` row's output names a Billing test while its report names a Demo one. This comes from the existing sample data, and I left it. 6. **Missing tests:** both are added.  **Manual:** I couldn't write `docs/salon/manual/page.md`. Its list of scenes should add `change-taken-back` (a waiting change taken back by the plan's owner) and `behind-main` (a step under way that started without main). It should also say that `landing-checks` shows rows kept from before a restart. | 204584 | c92db0b9 |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Core.Tests.TextsTests.The_planners_example_question_h…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: All six items are done. The last check failed on two cases of one test, which still expected the old heading form in `plan.md`. The test now takes the form with its dash and reads it exactly as written.  1. **"Main not taken in" line:** it now reads "main not taken in · up to date as of <time>", and the page's field label is "Up to date as of".    - The time comes from `HeldSince`, so it is right after an approval, a landing or a taking in.    - A task records `HeldSince` when it starts, and `TookInAt` keeps its meaning.    - A task already under way in an older log shows no line.    - I renamed `PlanDoing.TookIn` to `UpToDateAsOf`, and `PlanTask.TookInAt` to `HeldSince`, since only this line read it. 2. **`read_file` refusals:** they now name what clashed, for instance "part and line do not go together.", then list the modes. `lines` without `line` is named as that. The same calls are accepted and refused as before. 3. **Tier test:** a failure now gives the matched text, or the helper or member it was reached through. What it finds is unchanged. 4. **`plan.md`:** it now says an answered question's entry is a list item that starts with its dash. What the parser accepts is unchanged. 5. **Made-up scenes:** I looked at all three on the page in the first attempt, and haven't changed them since.    - `change-taken-back` (new): the plan shows "Change 1 was taken back by the plan's owner: The step it added is already done by another plan."    - `behind-main` (new): the plan shows "main not taken in" with "Up to date as of 18:00:00".    - `landing-checks`: the passed `build` row and the failed advisory `browser` row say "kept from before the restart". 6. **Missing tests:** both are added.  **Verification:** all the `Salon.Core` tests now pass (2859). The other test projects passed in the last check, and I've changed none of their code since. I didn't run the `process` tier.  **Left for later:** - **Manual:** I can't write `docs/salon/manual/page.md`. Its scenes should add `change-taken-back` (a waiting change taken back by the plan's owner) and `behind-main` (a step under way that started without main). Its sentence on `landing-checks` should say the scene also shows rows kept from before a restart. - **Sample data:** in `landing-checks`, the `browser` row's output names a Billing test while its report names a Demo one. This is older data, and I left it. | 47693 | 5abb290b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: lines without line hides what else was given   In `ReadFile` of `src/Salon.Tools.Mcp/McpToolServer.cs`, `lines` without `line` is tested before any other clash. So `{part: 1, lines: 40}`, `{after: "…", lines: 40}` and `{offset: 9, lines: 40}` are all refused with only "lines is given without line." The refusal and the friction list then do not say that part, after or offset was given too, and an agent that adds `line` is refused a second time. The task asks for `lines` without `line` to be named as that, and the modes follow the sentence, so this does not hold the change. Naming the other arguments as well, for instance "lines is given without line, and does not go with part.", would show the whole cause. The rows of `A_read_with_arguments_that_clash_reaches_the_tool_naming_them` cover `lines` only on its own. - follow-up: page.md lacks the two new scenes and the kept rows   The author could not write `docs/salon/manual/page.md`. Its list of scenes (near line 669) should add `change-taken-back` (a running plan whose waiting change its owner took back) and `behind-main` (a running plan with a step under way that started without main). Its sentence on `landing-checks` (line 234) should say that the scene also shows a passed row and a failed advisory row kept from before a restart. | 248322 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Core.Tests.TextsTests.The_planners_example_question_h…` and 1 more. It was run twice: Salon.Core.Tests.TextsTests.The_planners_example_question_heading_is_read_by_the_parser alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,546 tests passed

## Tool calls

- implement attempt 1: `search_files` 36, `read_file` 25, `build` 2, `test` 3, `look` 3
- implement attempt 2: `search_files` 5, `read_file` 8, `test` 1
- review attempt 1: `read_file` 12, `build` 1, `search_files` 13, `look` 3, `test` 2

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- waited: 44 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: lines without line hides what else was given   In `ReadFile` of `src/Salon.Tools.Mcp/McpToolServer.cs`, `lines` without `line` is tested before any other clash. So `{part: 1, lines: 40}`, `{after: "…", lines: 40}` and `{offset: 9, lines: 40}` are all refused with only "lines is given without line." The refusal and the friction list then do not say that part, after or offset was given too, and an agent that adds `line` is refused a second time. The task asks for `lines` without `line` to be named as that, and the modes follow the sentence, so this does not hold the change. Naming the other arguments as well, for instance "lines is given without line, and does not go with part.", would show the whole cause. The rows of `A_read_with_arguments_that_clash_reaches_the_tool_naming_them` cover `lines` only on its own. - follow-up: page.md lacks the two new scenes and the kept rows   The author could not write `docs/salon/manual/page.md`. Its list of scenes (near line 669) should add `change-taken-back` (a running plan whose waiting change its owner took back) and `behind-main` (a running plan with a step under way that started without main). Its sentence on `landing-checks` (line 234) should say that the scene also shows a passed row and a failed advisory row kept from before a restart."

## Files reported changed

- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Engine/StepFiles.Read.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Core.Tests/TestTierTests.cs`
- `tests/Salon.Core.Tests/TextsTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs`
- `tests/Salon.Engine.Tests/ReviewFilesTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
