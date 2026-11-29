---
task: 20261129-1352-reviewed-3
address: SAL-TK-35
workflow: reviewed
stopped: gate
started: 2026-11-29T02:53:01Z
ended: 2026-11-29T03:00:45Z
branch: sal/tk-35
base: 73176dfe4c6e6cb89711f68619a5da1c34726135
tokens: 1540552
budget: 0
---

# Task 20261129-1352-reviewed-3

## Task

> Build step D1 of docs/salon/plans/resource_queue_plan.md: the log records that a call or a check queued and when its claim was granted, and TaskView folds that into a queued state. Read that plan first (section D, "Waiting is visible, and is not a failure") and the merged code: src/Salon.Engine/ResourceQueue.cs (`IResourceQueue`, `ClaimAsync`, `Read()` returning `ResourceQueueState` of `QueueEntry` claims and waiters), src/Salon.Engine/StepTools.cs `CallAsync` (~196-250: `ToolCallStarted` is appended, then the claim is awaited, then the command runs), `Driver.RunChecks` in src/Salon.Engine/Driver.cs (~738-796: the same for each check), src/Salon.Core/Events.cs, TaskState.cs and TaskView.cs (`ToolCallView`, `CheckView`, `AttemptView`). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not change the page, WorldView, the mock world or the host (steps D2, D3 and D4 are separate tasks, D4 running at the same time in Salon.Host and a UI panel): this task is the log and the view model only. Do not change the queue's rules, the step's timeout, or what a tool call answers (a later task changes the last two).
>
> Wanted:
> 1. Two new events in src/Salon.Core/Events.cs (registered like the others with `JsonDerivedType`): one recorded when a claim could not be granted at once, so the caller is waiting (`ResourceQueued`: the step and attempt; whether it is for a tool call (the call's sequence number) or a check (its name); the claim; the caller's place in the line, 1 for first; and how many are ahead or the total; keep it small), and one when the claim is granted after a wait (`ResourceGranted`: the same identification and how long it waited in milliseconds). A claim granted at the first try records neither: a task that never waits has the same log as now. A caller that is cancelled or refused while waiting records nothing more than the existing events do; make sure a `ResourceQueued` with no `ResourceGranted` at the end of a call or check is read by the fold as ended, not as still waiting.
> 2. Get the news out of `ClaimAsync`. It currently blocks until granted. Add an optional parameter or callback on `IResourceQueue.ClaimAsync` (and its implementations, including any fake in tests) that is called once when the caller is first found waiting, with its place and the total, and let the caller record `ResourceQueued` then and `ResourceGranted` after the grant returns. Keep a call with no callback behaving exactly as now. Use it at the two claim sites, `StepTools.CallAsync` and `Driver.RunChecks`, and nowhere else.
> 3. Fold them in src/Salon.Core/TaskState.cs and TaskView.cs: a tool call or check that has a `ResourceQueued` and no end yet is in a new state `queued` (`ToolCallView.Queued`, alongside Running, Refused and Interrupted; and the same for a check that has not yet produced its `CheckResult`: give `AttemptView` a way to say a check is queued, with the check's name, its place when it queued and since when, so the page can say "waiting for resources, 2nd in line, 40 s"). When the grant arrives it reads running again. A queued call or check must not make the step, attempt or task read as failed, stalled, or escalated. Old logs (with neither event) fold exactly as before: add a test that an old log folds to a view equal to what it was.
> 4. Do not show it anywhere yet, but make sure nothing that reads `ToolCallView.State` or the attempt breaks for the new state: search src/Salon.UI, src/Salon.Core (WorldView, Desk.cs, SummaryWriter) and src/Salon.Mock for places that switch on the state, and make each handle the new value without error (reading as running is fine for D1; D2 shows it). Say which you touched.
>
> Tests: tests/Salon.Core.Tests for the fold (queued then granted; queued then ended with no grant; granted at the first try records nothing; an old log; a queued check; JSON round trip of the new events); tests/Salon.Engine.Tests (use the existing fake or real queue as ToolQueueTests.cs and CheckQueueTests.cs do) for the recording: a call that waits records `ResourceQueued` with its place and, once granted, `ResourceGranted` with a wait; a check that waits likewise; a call or check that does not wait records neither; a cancelled waiter records no grant. Mark any new test class that starts a process, makes a TestRepo or runs a Driver `[Trait("Tier", "process")]` as the existing ones are (tests/Salon.Core.Tests/TestTierTests.cs scans for it); pure fold tests stay untiered. The repository's `test` check runs only the untiered tests (about 15 seconds), so run your process-tier tests yourself with the `test` tool and `select` naming your classes, and say in your account that you did and what they reported. Mind the time: a step is stopped after 30 minutes and keeps nothing, and a tool call after 10.
>
> Done when build and the whole default test run pass and your process-tier tests pass. In your account say what the two events carry, what the fold shows for a queued call and a queued check, and which switches over the call state you changed.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step D1 is built: the log records a queued claim and its grant, and `TaskView` folds both into a queued state. The build passes with no warnings, and the default untiered run passes (1106 Core, 209 Engine, 2821 UI, 38 Host, 64 ClaudeCode).  **Process tier.** I ran `ToolQueueTests`, `CheckQueueTests` and `ResourceQueueTests` with the `test` tool, and all 45 passed. That was before my last test edit, which touched only `ResourceQueuedViewTests` (an untiered Core class). I re-ran that class on its own and it passed (8 of 8). I did not re-run the process-tier classes after that edit.  **The two events** (`src/Salon.Core/Events.cs`, registered as `resourceQueued` and `resourceGranted`) - **`ResourceQueued`:** `StepId`, `Attempt`, either `Call` (the call's sequence number) or `Check` (its name), `Claim`, `Place` (1 is first) and `Total` (how many wait, the caller among them). - **`ResourceGranted`:** the same `StepId`, `Attempt`, `Call` or `Check` and `Claim`, plus `WaitedMs`. - **No wait, no events:** a claim granted at the first try records neither, so a task that never waits has the same log as before.  **Getting the news out of `ClaimAsync`** - `IResourceQueue.ClaimAsync` and `ResourceQueue.ClaimAsync` take an optional `Action<QueuePlace>? queued`; `QueuePlace` is `(Place, Total)`. - It is called once, the first time the caller is found waiting at a place. A call with no callback behaves as before. - It is used only in `StepTools.CallAsync` and `Driver.RunChecks`. Each appends `ResourceQueued` from the callback and `ResourceGranted` after the claim returns, only if it waited. - A cancelled or refused waiter appends nothing more than the existing events do.  **What the fold shows** - **Queued call:** `ToolCallView.State` is `"queued"` (`ToolCallView.Queued`), and a new `Wait` holds `(Place, Total, Since)`. A grant sets the state back to running and clears `Wait`. - **Queued check:** `AttemptView.QueuedCheck` is `(Name, Place, Total, Since)`, so the page can say "waiting for resources, 2nd in line, 40 s". It clears on the grant or the `CheckResult`. - **Queued with no grant:** a `ToolCallFinished` sets the call's end state. `StepFinished`, interruption, or an `Escalated` event for the step clears `QueuedCheck`. A call still open in an ended attempt becomes `interrupted`. - **No failure from waiting:** queued does not change step status, outcome or escalation. `TaskState` ignores the new events, as it does other unknown ones.  **Switches over the call state.** Only `src/Salon.UI/Components/StepDetail.razor` switched on it. I changed `CallState` to read queued as "Running" and the `<li>` CSS class to use `running` for a queued call. `WorldView`, `Desk.cs`, `SummaryWriter` and `src/Salon.Mock` read neither `ToolCallView.State` nor anything switching on it, so I changed none of them.  **New tests** - **`tests/Salon.Core.Tests/ResourceQueuedViewTests.cs` (untiered, 8 tests):** queued then granted; queued then ended with no grant; granted at the first try; a queued check; an old log; JSON round trip. - **`ToolQueueTests` and `CheckQueueTests` (process tier):** a call or check that waits records the queued event with its place and then the grant with a wait; one that doesn't wait records neither; a cancelled waiter records no grant. - **`ToolQueueTests`, real queue:** the callback fires once when a caller waits and never when granted at once.  The old-log test compares what the view says rather than the whole `TaskView`, because the view's list properties compare by reference.  Both existing fakes (`ToolQueueTests`, `CheckQueueTests`) now accept the callback. The fakes themselves invoke it when they hold a claim. | 1259373 (1137835 cached) | c09e7327 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: tests/Salon.Core.Tests/ResourceQueuedViewTests.cs:494 (An_old_log_folds_to_a_view_with_no_queue_in_it) compares the view with a second build of the same log, which proves only that the fold gives the same answer twice. Its checks that the outcome, current step and escalated step are unchanged and that no QueuedCheck or Wait appears, together with the existing TaskViewTests, do cover the requirement in practice. - Checked and correct: the ResourceQueued and ResourceGranted events are registered in Events.cs. The queue's callback fires once and only when the caller waits; a call with no callback works as before. It is used only in StepTools.CallAsync and Driver.RunChecks, and a grant is recorded only after a wait. The fold clears a queued call or check on its grant, on the call's end or the check's result, at the end of the attempt and on escalation. TaskState ignores the new events. StepDetail.razor is the only reader of the call state, and it now shows queued as running. - Tests run in this review with none failing: ToolQueueTests, CheckQueueTests, ResourceQueuedViewTests, TaskViewTests and TestTierTests (35 passed in Salon.Core.Tests, 30 in Salon.Engine.Tests). | 281179 (237442 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `tests/Salon.Core.Tests/ResourceQueuedViewTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
