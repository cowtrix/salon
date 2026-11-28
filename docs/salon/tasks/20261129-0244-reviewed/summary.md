---
task: 20261129-0244-reviewed
address: SAL-TK-30
workflow: reviewed
stopped: gate
started: 2026-11-28T15:44:02Z
ended: 2026-11-28T15:51:35Z
branch: sal/tk-30
base: 11fb1eaffd2eb9771a0b2edb6af21e7e5c3a3281
tokens: 1533877
budget: 0
---

# Task 20261129-0244-reviewed

## Task

> Build steps C4, C5 (for checks) and C7 of docs/salon/plans/resource_queue_plan.md, and take the decision on Open (g). Two earlier attempts at this task failed: the first because the work it builds on was not yet in its worktree, the second (SAL-TK-26) because it started before the test tiers were committed, so its `test` tool ran the whole suite and the step's 30 minutes ran out with nothing kept. Both are now merged: read the work first and build on it.
>
> Mind the time. The step is stopped after 30 minutes and a stopped step keeps nothing; one tool call is stopped after 10. The `test` tool with no `select` now takes about 12 seconds. A process-tier class can take minutes (`DriverTests` took over 5): run your own new classes by `select`, and the existing classes whose code you changed one or two at a time, never ten in one call and never the whole process tier. If time is short, finish with what you have run and say in your summary what you did not run. You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not change the step's timeout, `MCP_TOOL_TIMEOUT`, or what an agent is told about queued calls, and do not change how a tool call claims (a later task does the wait allowance and queued answers).
>
> What is already merged, which you must read and mirror:
> - The queue: src/Salon.Engine/ResourceQueue.cs (`IResourceQueue` with `ClaimAsync(ResourceRequest, CancellationToken)`, `ResourceClaim` with `Attach(Process)` and `Dispose`), MachineBudget.cs, ResourceBudget.cs (`Refusal(claim)`).
> - Declared costs: `SalonConfig.CheckClaims` (check name to claim map), `ToolCommands.Claims`.
> - Tool calls claim (task SAL-TK-23): `Driver.Resources` (`IResourceQueue?`, src/Salon.Engine/Driver.cs ~101) is handed to `StepTools` at Driver.cs ~790; `StepTools.CallAsync` (src/Salon.Engine/StepTools.cs ~205-215) takes the claim with `ClaimAsync(new ResourceRequest($"salon driver {Environment.ProcessId}", _taskId, _step.Id, claim), stop.Token)`, passes `held.Attach` to `ToolProcess.RunShellAsync(command, directory, timeout, token, onStarted)` and releases in a `finally`; a claim over the budget is refused with `ResourceBudget.Refusal`. `Program.NewDriver` hands in the real queue; a Driver with no queue does not queue.
> - Assembled workflows are re-held at start (task SAL-TK-22); this does not concern you except that Driver.cs has changed: read the current file.
>
> The decision (Open (g), the user's, taking the author's lean): checks run through the async tool path, so that they can wait for a claim, be cancelled and be timed out. A check that hangs today hangs for ever: `Driver.RunChecks` (src/Salon.Engine/Driver.cs, search `RunChecks`) uses `Processes.RunShell` (src/Salon.Engine/Git.cs), which is synchronous, has no timeout and cannot be stopped. That changes on purpose.
>
> Build:
> 1. `Driver.RunChecks` becomes async and runs each check through `ToolProcess.RunShellAsync` with the task's cancellation token, so that stopping or abandoning the task ends a running or queued check with everything it started. Make its callers async as needed; keep the edit to the check path.
> 2. A check timeout: `checkTimeoutMinutes` in salon.json (src/Salon.Core/SalonConfig.cs and SalonJson.cs: read, validated from 1 to `SalonConfig.LongestStepTimeoutMinutes` like the other timeouts, written back only if given), default 60 (a whole suite is slow, so not the tool's 10). A check stopped by its timeout is recorded as a `CheckResult` with exit code -1 and an output that says it was stopped after N minutes, so it fails the step and the `dotnet-test` reader's broken-off handling sees it. A check stopped because the task was stopped ends the step as an interrupted one does today (see how the driver treats cancellation and `DriverInterruptedException`, and do the same; record no failed check for a stop).
> 3. Do not clip a check's output. `ToolProcess` keeps 20,000 characters (`OutputLimit`, head 2,000) but the check readers need the whole output, and checks record it whole today. Give `ToolProcess.RunShellAsync` an optional way to take a different limit (default unchanged for tool calls) and let checks keep everything. A test shows an output of well over 20,000 characters is recorded whole by a check and still clipped for a tool call.
> 4. C4. Each check claims `config.CheckClaims.GetValueOrDefault(name)` before it runs, attaches the command's process and releases in a `finally` (exit, timeout, stop, throw), exactly as a tool call does. A check with no claim runs at once. With no queue on the Driver, nothing queues and checks run as before apart from 1 to 3.
> 5. C5 (checks). A claim larger than the budget fails the check at once with the message from `ResourceBudget.Refusal`, recorded as a `CheckResult` with exit code -1 and that message as output, not a wait.
> 6. C7. A test with two real driver processes on a throwaway git repository, each running a check that claims the whole budget (the pattern in tests/QueueProbe, or the CLI with a fake provider if that is simpler): the two checks run one after the other, never together. Use short timeouts, kill the processes in `finally`, and say how long it takes. If that proves impractical here, say why and write the strongest practical test (two drivers in one process sharing the queue file) and say so plainly.
>
> Test tiers (tests/ are in tiers: see docs/salon/plans/test_tiers_plan.md "Tiers", and tests/Salon.Core.Tests/TestTierTests.cs): every new test class that starts a process, makes a TestRepo or runs a `Driver` must carry `[Trait("Tier", "process")]`, as tests/Salon.Engine.Tests/ToolQueueTests.cs does, or the scanning test fails. This repository's `test` check runs only the untiered tests (about 12 seconds), so your process-tier tests are not run by the check: run them yourself with the `test` tool and `select` naming your classes, and say in your summary that you did and what they reported. Pure tests (config parsing and validation in tests/Salon.Core.Tests, the output-limit parameter if tested without a process) stay untiered.
>
> Tests (tests/Salon.Engine.Tests): the existing check tests pass with only the edits the async change forces; add: a check claims and releases (exit, timeout, stop, throw); a second driver's check waits for the first; a check stopped by the task ends the step as interrupted, not failed; a check that runs past `checkTimeoutMinutes` (give the test a very short one, with an internal settable like `Driver.ToolTimeout`) is recorded as -1 with the explanation and fails the step; an oversized claim is refused with both numbers; output over 20,000 characters is kept; a Driver with no queue runs checks without queueing; and in tests/Salon.Core.Tests `checkTimeoutMinutes` reads, validates (0 and too large refused) and does not appear in written-back config unless given.
>
> Done when build and the whole default test run pass and your process-tier tests pass. In your summary say what a hung check now does, what a stopped task does to a running or queued check, where `checkTimeoutMinutes` is read, and which tests you ran by hand.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Checks now run through the async tool path, with a claim, a timeout and a stop. The build passes (0 warnings) and the default test run passes.  C7 is the weaker test the task allowed. I wrote two drivers in one process over a shared queue file, not two real driver processes. A fake-provider CLI would have taken too long to build inside the 30-minute step. The test is `Two_drivers_sharing_the_queue_file_run_whole_budget_checks_one_after_the_other`. Each check claims the whole budget and appends `start` then `end` to a shared file, and the file must read start, end, start, end. The whole `CheckQueueTests` class takes about 30–36 seconds.  **What a hung check now does:** it is stopped after `checkTimeoutMinutes` (default 60). The check is recorded with exit code -1 and the output followed by `[The check was stopped after N minutes.]`. That fails the step, and the claim is released.  **What a stopped task does:** - **Running check:** the check and everything it started are killed. The claim is released, the step ends as interrupted (an `OperationCanceledException`), and no `CheckResult` or `StepFinished` is recorded. - **Queued check:** the wait ends and the command never starts.  **Where `checkTimeoutMinutes` is read:** - **Config:** `SalonConfig.CheckTimeoutMinutes` is an `int?`, null unless given. It is validated from 1 to `LongestStepTimeoutMinutes` in `SalonJson.ParseConfig`, and left out of the written config when null. - **Use:** `Driver.RunChecks` reads `config.CheckTimeoutOrDefault`. A new internal `Driver.CheckTimeout` overrides it for tests.  **Other changes:** - **Claims (C4, C5):** each check claims its `CheckClaims` entry, attaches the process and releases in a `finally`. A claim over the budget fails the check at once with `ResourceBudget.Refusal`, recorded as -1. A driver with no queue runs checks without queueing. - **Output:** `ToolProcess.RunShellAsync` takes an optional `outputLimit`. Tool calls keep the 20,000-character default, and checks pass `int.MaxValue` so nothing is clipped.  **Ran by hand with `select`:** - **`CheckQueueTests`, `ToolQueueTests`, `ToolProcessTests`:** 32 passed. `CheckQueueTests` has 11 tests, covering:   - claim and release on exit, timeout and an attach that throws;   - stop of a running check and of a queued check;   - a second check waiting for the first;   - an oversized claim refused with both numbers;   - output over 20,000 characters kept by a check and clipped for a tool call;   - no queue;   - the C7 test. - **`DriverTests`:** 27 passed. - **`CheckTimeoutConfigTests`:** 7 passed in Core. It covers the default, read and write-back, 0, negative and 10081 refused, and the maximum accepted. - **Default run:** all passed.  I did not run any other process-tier classes, such as the other classes that run checks. Only `DriverTests` and my own classes were exercised. | 1216985 (1111739 cached) | 88c3ada1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. Checks now run through `ToolProcess.RunShellAsync` with the task's cancellation token (src/Salon.Engine/Driver.cs:738-796). Each check claims, attaches its process and releases in a `finally`. A claim over the budget is recorded at once as -1 with the text from `ResourceBudget.Refusal`. A timeout is recorded as -1 with "[The check was stopped after N minutes.]" and fails the step. A stop throws `OperationCanceledException`, which leaves the step unfinished, the same way a provider step's cancellation does. With no queue on the Driver, or no claim for the check, it runs without the queue. - `checkTimeoutMinutes` is read in src/Salon.Core/SalonConfig.cs and checked in SalonJson.cs from 1 to `LongestStepTimeoutMinutes`. It defaults to 60 and is written back only when given (`JsonIgnore` WhenWritingNull). Tests in tests/Salon.Core.Tests/CheckTimeoutConfigTests.cs cover reading, refusing 0, -5 and 10081, and leaving it out when not given. - `ToolProcess.RunShellAsync` takes a new optional `outputLimit`, and checks pass `int.MaxValue`. `A_check_keeps_all_its_output_and_a_tool_call_clips_it` shows a check output of over 30,000 characters kept whole, while a tool call is still clipped. - I ran these by hand. CheckQueueTests (11) and CheckTimeoutConfigTests (7) all pass. The existing check tests also pass with no changes: DriverTests.A_failing_check_fails_the_step_and_its_output_is_logged, DriverTests.Checks_run_against_the_task_branch and CannotDoTests, 23 tests in all. - Minor: C7 is the fallback, not the main test asked for. `Two_drivers_sharing_the_queue_file_run_whole_budget_checks_one_after_the_other` (tests/Salon.Engine.Tests/CheckQueueTests.cs:470) runs two Drivers in one process over one queue file, not two driver processes. Its comment says so, but it gives almost no reason why two processes were impractical, and the task asked for that reason. - Minor: the 'throw' case of claim-and-release only tests `Attach` throwing, and `RunShellAsync` swallows that error. A failure that actually throws out of the check, such as `Process.Start` failing, is not tested. The `finally` covers that path, but no test checks it. - Minor: `A_second_check_waits_for_the_first_to_release` uses a fake queue that holds every claim, so it shows a waiting claim blocks the check, not that one driver's check waits for another's. The two-driver test is the one that covers waiting between drivers. | 316892 (264222 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 5
- review attempt 1: `test` 2

## Files reported changed

- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/ToolProcess.cs`
- `tests/Salon.Core.Tests/CheckTimeoutConfigTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
