---
task: 20261128-2357-reviewed-3
address: SAL-TK-25
workflow: reviewed
stopped: escalated
started: 2026-11-28T12:58:05Z
ended: 2026-11-28T15:02:54Z
branch: sal/tk-25
base: b94891fb3598016ca50d8a06c0c678b1c9faa2c8
tokens: 259423
budget: 0
---

# Task 20261128-2357-reviewed-3

## Task

> Build step C3 of docs/salon/plans/resource_queue_plan.md and settle Open (e) and (f). Read the plan first, especially "What the code shows" on the step's timeout and the provider's tool timeout, Open (e) and (f), and C3. Built and merged: the queue; `StepTools` claiming for `build`/`test` calls; checks claiming (the two tasks before this one). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not change how checks or claims work beyond what is said here.
>
> Decisions (the user's, taking the author's leans):
> (f) The step's clock must not run out in a wait. `StepRequest.Timeout` is `StepTimeoutMinutes` (30) over the whole provider step (src/Salon.Engine/Driver.cs ~812) and the provider stops the step at it. Add a longest wait: `resourceWaitMinutes` in salon.json (src/Salon.Core/SalonConfig.cs, SalonJson.cs; read, validated from 1 to `SalonConfig.LongestStepTimeoutMinutes`, written back only when given), default 30. It is an allowance per step attempt for all the waiting its calls do: each wait is limited to what is left of it, a call that cannot get its claim within what is left fails with a clear message ("waited N minutes for resources, the longest a step may wait; try again later or lower `claims`"), and the step's timeout given to the provider is `StepTimeoutMinutes` plus the allowance, so no honest wait costs the step its working time. Where no queue is handed to the Driver, the timeout is as it is now.
> (e) The agent is told, and keeps its place. Claude Code gives up on a call after the tool timeout plus a margin (`MCP_TOOL_TIMEOUT` = tool timeout + `ClaudeCommand.ToolTimeoutMargin`, one minute: src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs ~75-76). So a call that is queued must answer before that, and a wait plus a run of the full tool timeout must still end inside it. When a call has waited a set slice (a named constant, 45 seconds; it must be shorter than the margin) without being granted, `StepTools` answers it, without running anything, "build is queued for resources (3rd of 4). Call build again to keep waiting; your place is kept." and keeps the waiting claim as a pending one, keyed by tool and selection. A later call for the same tool and selection takes up the same pending claim and goes on waiting (the slice starts again; the time counts against the allowance of (f)). A pending claim that is granted while the agent is not calling is released, and its place given up, if no call comes for it within 60 seconds of the grant (a named constant), so that an idle grant cannot hold the machine; a call after that queues again from the back and is told so. A pending claim is cancelled by a call to a different tool or selection, by the end of the step, and by `DisposeAsync`. A wait that finishes inside the slice is not answered early: the call simply runs. Take the place in line from the queue's state (`ResourceQueue.Read()`); add whatever small read-only accessor is needed to the queue to report a waiter's position.
> Tell the agent in advance: in `PromptBuilder.Tools` (src/Salon.Core/PromptBuilder.cs ~115-137) add, where `build` or `test` is offered, one plain sentence that a call may be queued behind other work on the machine and, if it answers that it is queued, should be called again the same way and its place is kept. A step with no `build`/`test` gets the prompt it gets now. Check the existing prompt tests and update only what must follow.
>
> The recorded events stay as they are (D1, a later task, records the queue). A queued answer is a tool call that returned a message and ran nothing: record it as a finished call that ended without running (choose the least disruptive existing form, such as `ToolCallFinished` with End "queued" or a refusal without the word refused; say what you chose), and make sure the page's call states, `TaskView` and `StepDetail` still handle an unknown end gracefully (do not change the page, only check it does not break).
>
> Tests (tests/Salon.Engine.Tests and Salon.Core.Tests): with a fake queue that grants late, a call is answered "queued" after the slice with its position and a second call takes up the same claim and then runs; a pending claim granted and not collected is released after its grace; a different tool or selection cancels it; the step ending cancels it; the allowance: two waits add up, the next that would pass it fails with the message; the step timeout given to the provider is the step's plus the allowance when a queue is handed in and unchanged otherwise (use the fake provider to read the `StepRequest`); `resourceWaitMinutes` reads and validates; the prompt sentence appears only with build/test. Use short test values for the slice and the grace through `internal` settable properties as `Driver.ToolTimeout` is done. Keep existing assertions unchanged except where a string or the timeout must follow.
>
> Done when build and the whole test suite pass. In your summary, say exactly what the agent sees for a queued call, how the pending claim ends in each case, and what the provider is given as the step timeout.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: C3 builds on claiming that is not in this worktree. The task says the queue, `StepTools` claiming for build/test calls, and checks claiming are built and merged. In this checkout only the queue exists (A1–A6, plus B's claims in config and `ClaimWarnings`). `ResourceQueue` and `ResourceClaim` are referenced only by `ResourceQueue.cs`, `MachineBudget.cs`, `ClaimWarnings.cs` and tests. `StepTools.CallAsync` runs `ToolProcess.RunShellAsync` with no claim. `Driver` has no queue parameter or property, and `RunChecks` has no claim. So there is no claim in a call to turn into a pending one, and no queue handed to the Driver to give the step an allowance. Doing C3 would mean building C1, C2 and the Driver plumbing as well. That is a different and larger change than "do not change how claims work beyond what is said here" allows. To proceed, either base this task on the commits that hold the C1 and C4 work (the two earlier tasks), or widen the brief to include them. | 259423 (217583 cached) |  |

## Tool calls

- implement attempt 1: none carried out, 1 refused

## Escalations

- implement: Cannot be done as asked: C3 builds on claiming that is not in this worktree. The task says the queue, `StepTools` claiming for build/test calls, and checks claiming are built and merged. In this checkout only the queue exists (A1–A6, plus B's claims in config and `ClaimWarnings`). `ResourceQueue` and `ResourceClaim` are referenced only by `ResourceQueue.cs`, `MachineBudget.cs`, `ClaimWarnings.cs` and tests. `StepTools.CallAsync` runs `ToolProcess.RunShellAsync` with no claim. `Driver` has no queue parameter or property, and `RunChecks` has no claim. So there is no claim in a call to turn into a pending one, and no queue handed to the Driver to give the step an allowance. Doing C3 would mean building C1, C2 and the Driver plumbing as well. That is a different and larger change than "do not change how claims work beyond what is said here" allows. To proceed, either base this task on the commits that hold the C1 and C4 work (the two earlier tasks), or widen the brief to include them.

## What the human did

- declined the task
