---
task: 20261204-1538-reviewed
address: SAL-TK-177
workflow: reviewed
stopped: reviewed
started: 2026-12-04T04:38:59Z
ended: 2026-12-04T05:03:48Z
branch: sal/tk-177
base: 8d3c0bf828875edab4ae83f18a5a17a68cbf2845
tokens: 188460
budget: 0
---

# Task 20261204-1538-reviewed

## Task

> Mend the branch of plan SAL-PL-17, sal/pl-17: its check `process` fails at 8d3c0bf82887. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> The first errors it found:
>
> Salon.Engine.Tests.CommandRunnerSeamTests.A_check_behind_a_claim_waits_in_the_queue_then_runs_and_releases_without_attaching: System.TimeoutException : The operation has timed out.
> Salon.Engine.Tests.ToolQueueTests.The_tool_timeout_does_not_run_while_the_call_waits: Assert.Equal() Failure: Values differ
> Salon.Engine.Tests.CommandRunnerSeamTests.A_held_check_keeps_the_task_running_until_released: System.TimeoutException : The operation has timed out.
> Salon.Engine.Tests.ToolQueueTests.A_call_that_waits_records_its_place_and_then_the_grant_with_the_wait: System.TimeoutException : The operation has timed out.
> Salon.Engine.Tests.CommandReportWordingTests.The_retry_after_a_crashed_build_is_given_the_reason: System.InvalidOperationException : Sequence contains no matching element
>
> What the check said, its end:
>
>
>      at Salon.Engine.Tests.ToolQueueTests.A_call_that_waits_records_its_place_and_then_the_grant_with_the_wait() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\tests\Salon.Engine.Tests\ToolQueueTests.cs:line 308
> --- End of stack trace from previous location ---
> [xUnit.net 00:18:28.55]     Salon.Engine.Tests.CommandReportWordingTests.The_retry_after_a_crashed_build_is_given_the_reason [FAIL]
>   Failed Salon.Engine.Tests.CommandReportWordingTests.The_retry_after_a_crashed_build_is_given_the_reason [2 m 37 s]
>   Error Message:
>    System.InvalidOperationException : Sequence contains no matching element
>   Stack Trace:
>      at System.Linq.ThrowHelper.ThrowNoMatchException()
>    at System.Linq.Enumerable.First[TSource](IEnumerable`1 source, Func`2 predicate)
>    at Salon.Engine.Tests.CommandReportWordingTests.The_retry_after_a_crashed_build_is_given_the_reason() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\tests\Salon.Engine.Tests\CommandReportWordingTests.cs:line 86
> --- End of stack trace from previous location ---
> [xUnit.net 00:29:34.21]     Salon.Engine.Tests.CheckQueueTests.A_check_past_its_timeout_is_recorded_as_minus_one_with_the_reason_and_releases [FAIL]
>   Failed Salon.Engine.Tests.CheckQueueTests.A_check_past_its_timeout_is_recorded_as_minus_one_with_the_reason_and_releases [15 s]
>   Error Message:
>    Assert.Single() Failure: The collection contained 2 items
> Collection: [FakeClaim { Attached = System.Diagnostics.Process, Disposed = 1, Id = "b67238194a18490d99e195d1da65c6cf", ThrowOnAttach = False }, FakeClaim { Attached = System.Diagnostics.Process, Disposed = 1, Id = "7762e73dde8b4365902117d9abc8b5da", ThrowOnAttach = False }]
>   Stack Trace:
>      at Salon.Engine.Tests.CheckQueueTests.A_check_past_its_timeout_is_recorded_as_minus_one_with_the_reason_and_releases() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\tests\Salon.Engine.Tests\CheckQueueTests.cs:line 200
> --- End of stack trace from previous location ---
>
> Failed!  - Failed:     6, Passed:   606, Skipped:     0, Total:   612, Duration: 32 m 37 s - Salon.Engine.Tests.dll (net10.0)
>   Salon.Launcher -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\src\Salon.Launcher\bin\Debug\net10.0\salon-launcher.dll
>   StubSalon -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\tests\StubSalon\bin\Debug\net10.0\stub-salon.dll
>   Salon.Host.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-17\plan-6f594364\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> [The check was stopped after 60 minutes.]
>
> From the plan's owner:
>
> The landing's `process` check of plan SAL-PL-17 ("A failed check says why", docs/salon/plans/SAL-PL-17-failed-checks-say-why.md) failed at 8d3c0bf82887: 6 of 612 tests in Salon.Engine.Tests, and the check was then stopped at its 60-minute limit while Salon.Host.Tests ran. These are process-tier tests ([Trait("Tier", "process")]), which the tasks' own `test` check does not run. Run them by name with the `test` tool's select.
>
> What the plan changed: a failed check, in a task's check step (step e) and on a plan's branch (step d), is run once more on the same commit where it faulted (time limit, broken-off run, crashed build) or where a few named tests failed. A task's check that still faults escalates the task and is NOT sent back to the author. See src/Salon.Core/CheckFaults.cs, src/Salon.Engine/CheckReruns.cs, Driver.RunChecks and src/Salon.Core/Planner.cs.
>
> From reading the code, two failures look like tests that still expect the old behaviour (confirm by running them):
> 1. CheckQueueTests.A_check_past_its_timeout_is_recorded_as_minus_one_with_the_reason_and_releases: a timed-out check is now run twice, so there are two claims where it asserts one. What must still hold: each claim is released, the recorded result is -1 with the reason, the task escalates, and there is no third run.
> 2. CommandReportWordingTests.The_retry_after_a_crashed_build_is_given_the_reason: a crashed build is now a fault, so there is no implement attempt 2. Make the test state what should happen now (one rerun, escalation as a fault, the crash's reason told), and keep its coverage of the reason's wording, for instance through the user's retry or whoever is now told.
>
> Four more failed, and the cause is not known to me:
> 3. CommandRunnerSeamTests.A_check_behind_a_claim_waits_in_the_queue_then_runs_and_releases_without_attaching (TimeoutException)
> 4. CommandRunnerSeamTests.A_held_check_keeps_the_task_running_until_released (TimeoutException)
> 5. ToolQueueTests.A_call_that_waits_records_its_place_and_then_the_grant_with_the_wait (TimeoutException)
> 6. ToolQueueTests.The_tool_timeout_does_not_run_while_the_call_waits (Assert.Equal: values differ)
> For each, find out whether the plan's changes broke it (compare with the repository's branch where that helps) or whether it is timing under the load of the full run. Mend what the code or the test has wrong. Do not just lengthen waits or loosen assertions without a cause you can state; if one passes alone and you find no cause, leave it and say so.
>
> Also look for other process-tier tests, in Salon.Host.Tests too, that still expect a failed, timed-out or crashed check to run once or to be sent back to the author; the stopped run never gave their result. And say whether anything the plan added could itself have made the tier slow enough to pass 60 minutes (a test whose check now runs twice against a long time limit, or a hang). Do not change the check's limit or docs/salon/salon.json. Do not weaken the rerun or fault behaviour to make a test pass. Step j of the plan (design.md and a new process-tier test) is not part of this mend.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I mended the six failing tests, changing test files only. The four classes that hold them passed when run by name (55 of 55, 1m 43s). I did not run the full process tier or any `Salon.Host.Tests`, so I can't say the `process` check will now pass within its 60 minutes.  ## Tests that expected the old behaviour (confirmed by running them) - **Timed-out check** (`CheckQueueTests`): it now asserts two claim requests, each claim released once, one recorded result of -1 with the reason, a fault on both runs, a faulted step and an escalation. I renamed it to match. - **Crashed build** (`CommandReportWordingTests`): it is now `A_crashed_build_is_run_once_more_then_escalates_as_a_fault_with_its_reason_told`. It asserts one `implement` attempt, a crash fault on both runs and an escalation naming the crash. It still checks the full "Reason: the build broke off: …" wording through `FailedCheckText.OfStep`, and the shortened form in the summary. It doesn't use the user's retry, because that only runs the check again and never reaches the author.  ## The four timeouts: load, not the plan All four passed alone before I changed anything. The crashed-build test took 6 s alone and 2 m 37 s in the full run, with the same code, so work on real git can slow by well over ten times there. I found nothing in the plan's changes that causes these four. I did not run them against the repository's branch.  - **`The_tool_timeout_does_not_run_while_the_call_waits`:** its 1 s tool timeout also had to cover a real `git --version`. The timeout is now 5 s and the queue delay 6 s, so the delay is still longer than the timeout. This adds about 5 s to the test. The failure excerpt didn't show which assertion differed, so this cause is inferred. - **The two `CommandRunnerSeamTests` and `A_call_that_waits_records_its_place…`:** the 120 s and 30 s waits that timed out only guard against a hang. I raised them to 5 minutes. This makes them less likely to fail under load but doesn't guarantee it. Other 30 s and 120 s waits in these files could fail the same way, and I left them.  ## Other process tests and the 60-minute limit - **`Salon.Host.Tests`:** I only searched and read code. I found no test there that sets a check reader or a check time limit, which a rerun would need here. I found none expecting a failed check to behave the old way. - **`Salon.Engine.Tests`:** the stopped run completed all 612, so these six were its only failures. - **Slowness from the plan:** I found no hang and no rerun against a long limit. The only timed-out real command that now runs twice that I found has a 0.7 s limit. The plan's new rerun tests use made-up commands and are not in the process tier. - **The limit is still a risk:** `Salon.Engine.Tests` alone took 32 m 37 s, and `AGENTS.md` gives 8 to 20 minutes for everything outside the slow and live tiers. The check could time out again on a busy machine. Shortening the tier (A4 and D1–D5 of `test_tiers_plan.md`) is separate work.  ## Something for the owner For a crashed build like the one in this test, the escalation's fault reason is only the first crash line, `… error : Process terminated.`. The report's more useful line (`System.IndexOutOfRangeException …`) appears in the summary and the Desk's task line, but not in that reason. I did not change this, as it is outside the mend. | 147570 | 5c299210 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - I ran all four changed test classes by name (CheckQueueTests, CommandReportWordingTests, CommandRunnerSeamTests, ToolQueueTests). All 55 tests passed, process-tier tests included. Salon's build and first-tier test checks also passed. - CheckQueueTests (renamed to A_check_past_its_timeout_is_run_once_more_recorded_as_minus_one_with_the_reason_and_releases_each_claim) now expects the rerun. It asserts one CheckResult of -1 with the reason, both Rerun.Fault and Rerun.FaultAgain set, and the step finished as faulted. It also asserts exactly 2 queue requests, so there is no third run, each of the two claims released once, and the task escalated. This is what the owner asked for, and the rerun behaviour is not weakened. - CommandReportWordingTests (renamed to A_crashed_build_is_run_once_more_then_escalates_as_a_fault_with_its_reason_told) states the new behaviour. There is one implement attempt and no send-back to the author, the build is rerun and crashes twice, and the task escalates with the crash's output in the reason. It keeps the old exact 'Reason: the build broke off: …' wording, now asserted through FailedCheckText.OfStep and SummaryWriter.Write, so the wording is still covered. - CommandRunnerSeamTests (both TimeoutException tests) and ToolQueueTests.A_call_that_waits…: these tests' checks and calls pass, so the plan's rerun code never runs in them. The author's cause, load under a 32-minute run, is the plausible one. The longer 5-minute waits only end a hung test and do not loosen any assertion; the reason is stated in a comment beside a named constant, `Hung`. A truly hung test would now take 5 minutes instead of 2 to fail, but that only matters if one hangs. - ToolQueueTests.The_tool_timeout_does_not_run_while_the_call_waits: the queue delay (6 s) is still longer than the tool timeout (5 s), so the property under test still holds. The old 1-second timeout left `git --version` too little time on a loaded machine, which explains the values-differ failure. The cause is stated in the test. - Not verified: I did not run the process tier of Salon.Host.Tests, and I could not read the author's answer to the owner's question of whether the plan made the tier slower. A grep of Host.Tests found no tests with failing or timed-out checks that would now be rerun. HostTests' 'exit 1' case only checks the page of a mock escalated task. Salon's process check on the plan's branch is what will confirm this. | 40890 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,687 tests passed

## Tool calls

- implement attempt 1: `test` 2, `report` 1
- review attempt 1: `test` 2

## Files reported changed

- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/CommandReportWordingTests.cs`
- `tests/Salon.Engine.Tests/CommandRunnerSeamTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
