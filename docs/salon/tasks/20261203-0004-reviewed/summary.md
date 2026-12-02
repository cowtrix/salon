---
task: 20261203-0004-reviewed
address: SAL-TK-112
workflow: reviewed
steps: SAL-PL-7b
stopped: reviewed
started: 2026-12-02T13:04:47Z
ended: 2026-12-02T13:11:40Z
branch: sal/tk-112
base: 7c3a39c06f295d49ae4391e79a1bf678747e82f1
tokens: 122212
budget: 0
---

# Task 20261203-0004-reviewed

## Task

> Today a task shows as waiting on the person for its questions only after the asking step has ended: `TaskState.WaitsOnAnswers` (`src/Salon.Core/TaskState.cs`, about line 69) requires `Phase == StepPhase.Asking`. While the step still runs, a question it has put does not show. Make a task whose running step has a question open that blocks show as waiting on the person, on the page and in the Desk's status, as soon as the question is put. It stops when the question is answered (or withdrawn, so that none that blocks is open) or when the step ends. A step that ends asking, with blocking questions still open, goes on waiting as it does now. What blocks is `Questions.Blocks`: everything except a fork put with `meanwhile`, which must not make the task show as waiting. `TaskState.Unanswered` already lists open blocking questions; the running case concerns those of the step that is running (`CurrentStep`, `Phase == StepPhase.InProgress`, outcome Running, not finished). Questions are appended during the step by `src/Salon.Engine/StepTools.cs` (about lines 827 and 845).
>
> Where it shows: `TaskView.WaitsOnAnswers` (`TaskView.cs`, about lines 222 and 508); `WorldView.cs` (`waits` about line 385, `Stalled` about line 412); `Desk.State` in `Desk.cs` (about line 604, "waiting on the user's answers to what its planner asked"); `src/Salon.UI/Format.cs` (lines 26, 77, 91); `Components/TaskDetail.razor` (banner about line 148); `Components/InterveneCommands.razor` (lines 50 and 98).
>
> Traps. Do not simply widen `TaskState.WaitsOnAnswers` without going through every use of it, because the engine relies on its present meaning:
> - `Driver.AnswerAsync` (about line 416) drives the task on when it was waiting and no longer is.
> - `Driver.GiveUpAsync` (about line 619) takes the `WaitsOnAnswers` case and only appends `Escalated`. A running step must still take the later case, which stops it and records its `StepFinished`.
> - A task whose step is in progress in the log but which no process drives is stalled, not running. It must still show as stalled and still offer Resume (`WorldView.Stalled` and `InterveneCommands` both exclude `WaitsOnAnswers` today). `TaskState` does not know whether a process drives the task; `TaskView.DrivenBy` does.
> - A task with a running step must keep its Decline control on the page when the questions banner is shown in place of the running one.
> - `Planner.Next` must behave as it does now: a running step is not stopped or held because it asked.
> A separate view-level condition, leaving the engine's meaning alone, is one clean way.
>
> Not asked for: today `Driver.AnswerAsync` is refused while a process drives the task (it takes the task's lock), so a reply sent from the page while the step still runs is refused. This step is about what is shown; do not change when an answer is accepted. If you find the step cannot be done without changing that, say so in your result.
>
> Tests in both `tests/Salon.Core.Tests` (see `QuestionWaitViewTests.cs`) and `tests/Salon.UI.Tests`: a running step with an open blocking question shows the task as waiting (world node `WaitsOnHuman`, not stalled, the page's "Waiting on you" label and banner, the Desk's status text); a fork with `meanwhile` does not; once the question is answered or withdrawn it stops; once the step ends without asking it stops; a step that ends asking still waits as before; an undriven in-progress step with an open question still shows as stalled. The existing question tests in `Salon.Engine.Tests` (`QuestionWaitTests.cs`, `QuestionAnswerTests.cs`) must still pass.
>
> The step's line, as the user approved it: A question shows the task as waiting on the person as soon as it is put. A task whose running step has a question open that blocks is shown on the page and in the Desk's status as waiting on the person, and stops being so when it is answered or the step ends. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
>
> This is step SAL-PL-7b of the plan in docs/salon/plans/SAL-PL-7-planner-follow-ups.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task whose running step has an open blocking question now shows as waiting on you, on the page and in the Desk's status. The build passes. The tests I selected by name all pass, including the new ones and the existing `QuestionWaitTests` and `QuestionAnswerTests`. I did not run the whole suite or look at the page in a browser. I ticked SAL-PL-7b in the plan.  **You may be asked before you can reply.** A reply or withdrawal sent while a process drives the task is still refused, because `Driver.AnswerAsync` can't take the task's lock. The page now says "Waiting on you" and offers the answer controls during that time, but they only work once the step ends. I didn't change this, as the task asked. It is worth a follow-up step, either to accept answers during a run or to say on the page that the reply has to wait.  **How it works** - `TaskState.WaitsOnAnswers` means what it did before, so the driver and planner behave as before. - The new `TaskState.RunningStepAsks` is true when the step under way has an open blocking question. A fork put with `meanwhile` doesn't count. - `TaskView.WaitsOnAnswers` is now worked out from two stored values: `EndedAsking` (the old case), or `RunningStepAsks` while a process drives the task. An undriven task therefore still shows as stalled and offers Resume. A driven one shows the questions banner with Decline and no Resume. - In `WorldView`, the running step's node is also marked as waiting on you, as an asking step's node already was.  **Tests** - I added tests in `QuestionWaitViewTests.cs` and `InterveningUiTests.cs`, with a `Samples.RunningThen` helper. - One existing UI test now sets `EndedAsking`, because `WaitsOnAnswers` can no longer be set directly.  No packages or project references were added. | 91566 | 59bff119 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete. The engine's meaning is left alone. `TaskState.WaitsOnAnswers` is unchanged, so `Driver.AnswerAsync`, `Driver.GiveUpAsync` and `Planner.Next` behave as before. The new `TaskState.RunningStepAsks` is shown only through `TaskView`: `WaitsOnAnswers` there is now `EndedAsking \|\| (RunningStepAsks && DrivenBy is not null)`. - That view-level `WaitsOnAnswers` reaches every place the task names: `WorldView` `waits` and `Stalled`, `Desk.State`, `Format.Label` and `Format.cs` line 91, the `TaskDetail` banner, and `InterveneCommands`. An undriven step under way keeps the stalled banner with Resume. A driven one shows the questions banner, which keeps Decline through `InterveneCommands`. Both places that build views for the Desk (`DeskRoom.cs:114`) and the page (`FolderTaskFeed.cs:672`) set `DrivenBy`, so the Desk's status line does show the new case. - `WorldView.cs:447` (the step node): the waiting flag now also covers a Running step, and now requires the node's step to be `CurrentStep`. That is right for both the asking case and the running case. - Tests cover each case the task lists, in `QuestionWaitViewTests` and `InterveneInTheTaskPageTests`: running and waiting, a fork with `meanwhile`, answered or withdrawn, the step ending, undriven and stalled, and the planner not holding the step. The page tests check the label and the banner with only Decline. The old ended-asking test was updated to `EndedAsking`. I ran `QuestionWaitViewTests`, `InterveneInTheTaskPageTests`, `QuestionWaitTests` and `QuestionAnswerTests`: all 53 pass. - The plan step `[[b]]` is ticked, and the change builds all of it. - Minor, not blocking: `RunningStepAsks` counts any open blocking question whose `StepId` is the current step. A question left open by an earlier attempt of that step would therefore make a later attempt show as waiting. This is arguably right, since the question is still owed an answer. Also, when the banner switches, the `@key` of `InterveneCommands` changes from `running` to `asking`, which resets its local state. That is harmless. | 30646 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,221 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/WorldView.cs`
- `tests/Salon.Core.Tests/QuestionWaitViewTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
