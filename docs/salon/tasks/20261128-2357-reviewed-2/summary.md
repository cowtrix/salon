---
task: 20261128-2357-reviewed-2
address: SAL-TK-24
workflow: reviewed
stopped: escalated
started: 2026-11-28T12:57:44Z
ended: 2026-11-28T15:02:50Z
branch: sal/tk-24
base: b94891fb3598016ca50d8a06c0c678b1c9faa2c8
tokens: 180878
budget: 0
---

# Task 20261128-2357-reviewed-2

## Task

> Build steps C4, C5 (for checks) and C7 of docs/salon/plans/resource_queue_plan.md, and take the decision on Open (g). Read the plan first ("What the code shows" on checks, Open (g), section C). Built and merged: the queue (src/Salon.Engine/ResourceQueue.cs, MachineBudget.cs), the declared costs (`SalonConfig.CheckClaims`), and, by the task before this one, `Driver` holding an optional queue and `StepTools` claiming for tool calls (see how it claims, attaches the command's process and releases in a `finally`, and mirror it). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not change StepTools' tool-call behaviour, the step's timeout or `MCP_TOOL_TIMEOUT`, or what an agent is told (the task after this one).
>
> The decision (Open (g), the user's, taking the author's lean): checks run through the async tool path, so that they can wait for a claim, be cancelled and be timed out. A check that hangs today hangs for ever (`Processes.RunShell` is synchronous, has no timeout and cannot be stopped, src/Salon.Engine/Git.cs ~32 and ~81-90, used at src/Salon.Engine/Driver.cs `RunChecks` ~735-756). That changes on purpose.
>
> Build:
> 1. `Driver.RunChecks` becomes async and runs each check through `ToolProcess.RunShellAsync` (src/Salon.Engine/ToolProcess.cs) with the task's cancellation token, so that abandoning or stopping the task ends a running or queued check with everything it started. Make the callers async as needed (keep the edit to the check path; the rest of Driver stays as it is).
> 2. A check timeout. Add `checkTimeoutMinutes` to salon.json (src/Salon.Core/SalonConfig.cs, SalonJson.cs: read, validated from 1 to `SalonConfig.LongestStepTimeoutMinutes` like the other timeouts, written back only if given), default 60 minutes: a whole test suite is slow and the plan records runs of many minutes, so this must not be the tool's 10. A check stopped by its timeout is recorded as a `CheckResult` with exit code -1 and an output that says it was stopped after N minutes, so it fails the step and the readers (`dotnet-test`'s broken-off handling) see it. A check stopped because the task was stopped ends the step as an interrupted one does today (look at how the driver treats `DriverInterruptedException` and cancellation, and do the same; do not record a failed check for a stop).
> 3. Do not clip a check's output. `ToolProcess` keeps 20,000 characters (`OutputLimit`, head 2,000), but the check readers need the whole output (a failing test can be in the middle) and checks record it whole today. Give `ToolProcess.RunShellAsync` a way to take a different limit (for example an optional parameter, default unchanged for tool calls) and let checks keep everything, as `Processes.RunShell` did. A test shows an output of well over 20,000 characters is recorded whole by a check and is still clipped for a tool call.
> 4. C4. Each check claims `config.CheckClaims.GetValueOrDefault(name)` before it runs and releases when it ends (exit, timeout, stop, throw), with the command's process attached as for a tool call. A check with no claim runs at once. With no queue handed to the Driver, nothing queues and checks run as before (apart from 1 to 3).
> 5. C5 (checks). A claim larger than the budget fails the check at once with the message from `ResourceBudget.Refusal`, recorded as a `CheckResult` with exit code -1 and that message as its output, not a wait.
> 6. C7. A test with two real driver processes on a throwaway git repository, each running a check that claims the whole budget (use the QueueProbe pattern in tests/QueueProbe, or the CLI with a fake provider if that is simpler): the two checks run one after the other, never together. Use short timeouts, clean up the processes in `finally`, and say how long it takes. If a real two-driver test proves impractical on this machine, say why and write the strongest test that is practical (two drivers in one process sharing the queue file), and say so plainly in the summary.
>
> Tests (tests/Salon.Engine.Tests): the existing check tests pass with only the edits the async change forces; add: a check claims and releases (exit, timeout, stop, throw); a second driver's check waits for the first; a check stopped by the task ends the step as interrupted, not failed; a check that runs past `checkTimeoutMinutes` (give the test a very short one) is recorded as -1 with the explanation and fails the step; an oversized claim is refused with both numbers; output over 20,000 characters is kept; a Driver with no queue runs checks without queueing; `checkTimeoutMinutes` reads, validates (0 and too large refused) and does not appear in written-back config unless given (tests/Salon.Core.Tests).
>
> Done when build and the whole test suite pass. In your summary, say what a hung check now does, what a stopped task does to a running or queued check, and where `checkTimeoutMinutes` is read.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: The brief says the task before this one made `Driver` hold an optional `ResourceQueue` and made `StepTools` claim, attach the command's process and release in a `finally` for tool calls. None of that is in this worktree. Neither Driver.cs, StepTools.cs, ToolProcess.cs, Processes.cs nor Git.cs mentions a queue, claim or resource. Only ResourceQueue, MachineBudget, ClaimWarnings and SalonConfig.CheckClaims exist. C4, C5 and C7 build on that work, and there is no StepTools claim code to mirror. If I invented the Driver queue property and the claiming myself, it would probably conflict with that task when merged and would break the instruction not to change StepTools' tool-call behaviour. To proceed, this task has to be based on the commit where that earlier task (C1 to C3 and C6) landed, or that task has to be merged first. Then C4, C5 and C7, and the check timeout and unclipped check output, can be built on it. | 180878 (150928 cached) |  |

## Escalations

- implement: Cannot be done as asked: The brief says the task before this one made `Driver` hold an optional `ResourceQueue` and made `StepTools` claim, attach the command's process and release in a `finally` for tool calls. None of that is in this worktree. Neither Driver.cs, StepTools.cs, ToolProcess.cs, Processes.cs nor Git.cs mentions a queue, claim or resource. Only ResourceQueue, MachineBudget, ClaimWarnings and SalonConfig.CheckClaims exist. C4, C5 and C7 build on that work, and there is no StepTools claim code to mirror. If I invented the Driver queue property and the claiming myself, it would probably conflict with that task when merged and would break the instruction not to change StepTools' tool-call behaviour. To proceed, this task has to be based on the commit where that earlier task (C1 to C3 and C6) landed, or that task has to be merged first. Then C4, C5 and C7, and the check timeout and unclipped check output, can be built on it.

## What the human did

- declined the task
