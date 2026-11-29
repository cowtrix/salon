---
task: 20261129-0201-reviewed
address: SAL-TK-26
workflow: reviewed
stopped: escalated
started: 2026-11-28T15:01:20Z
ended: 2026-11-28T15:43:47Z
branch: sal/tk-26
base: 0ccc50c6c90c6cd470e4995bf65f1723a9ed3573
tokens: 0
budget: 0
---

# Task 20261129-0201-reviewed

## Task

> Build steps C4, C5 (for checks) and C7 of docs/salon/plans/resource_queue_plan.md, and take the decision on Open (g). An earlier attempt at this task failed because the work it builds on was not yet in its worktree. That work is now merged: read it first and build on it. You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not change the step's timeout, `MCP_TOOL_TIMEOUT`, or what an agent is told about queued calls, and do not change how a tool call claims (a later task does the wait allowance and queued answers).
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
| implement | 1 | claude-sonnet-5-5 | failed: claude was stopped after 30 minutes without finishing. ⚠ claude.ai connectors are disabled because ANTHROPIC_API_KEY or another auth source is set and takes precedence over your claude.ai login · Unset it to load your organization's connectors | 0 |  |

## Tool calls

- implement attempt 1: `build` 1, `test` 6

## Escalations

- implement: No loop to retry

## What the human did

- declined the task: Started before the test tiers were committed; the step ran out of time on whole-suite test runs and kept nothing. Started again from the current commit.

## Files reported changed

- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/ToolProcess.cs`
- `tests/Salon.Core.Tests/CheckTimeoutConfigTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
