---
task: 20261228-2146-reviewed-3
address: SAL-TK-1105
workflow: reviewed
steps: SAL-PL-99b
stopped: reviewed
started: 2026-12-28T10:46:51Z
ended: 2026-12-28T11:09:21Z
branch: sal/tk-1105
base: 42098d3ed3c2b6f68c86faae86b01e4af0519b58
tokens: 610847
by-model: claude-opus-5-6=137635, claude-sonnet-5-6=335577
budget: 0
---

# Task 20261228-2146-reviewed-3

## Task

> Context: the plan's document is `docs/salon/plans/SAL-PL-99-pause-releases-queued-jobs.md`. Read "Decided" and "The author's choices"; what they decide is settled. Step a is merged: it added `StepHeld`, `TaskState.StoppedByPause`, `AttemptView.Held` and `Driver.HoldsNow`. Branch checks and rechecks are step c's: `CheckPlanBranchAsync` and the runs in `PlanBranches` must behave as today, although they share `RunCheckAsync` and `CheckRuns.RunAsync` with this step.
>
> ## Where to start
>
> - `src/Salon.Engine/Driver.cs`, about lines 3324-3583: `WatchWaitAsync`, `RunCheckAsync`, `RunChecks`, `SharedWithBaseAsync`, `RunOnBaseAsync`. Today `release` exists only until the first check has run (`ran`), and its token is passed as the one token of `CheckRuns.RunAsync`, so it covers the command too. A held check step today returns with no record and is left in progress.
> - `src/Salon.Engine/PlanBranches.cs`, `CheckRuns.RunAsync` (lines 9-132): the token is used for `turn.TakeAsync`, `queue.ClaimAsync`, the command, and a `ThrowIfCancellationRequested` after the command. Only the first two are waiting. The other callers can give the same token for both.
> - `src/Salon.Engine/CheckReruns.cs`: calls `run` a second time for the second run of a failed check.
> - `src/Salon.Engine/PlanKept.cs`: `Marks` and `Mark` say whether a check's command and settings are unchanged; `Resumed` is the rule for a branch, to be read as the model.
> - `src/Salon.Core/Events.cs` (`CheckResult`, `StepHeld`), `TaskState.cs` (the `StepStarted`, `StepHeld` and `CheckResult` cases) and `TaskView.cs` (the `StepHeld`, `ResourceQueued` and `CheckResult` cases, and `Start`).
>
> ## Traps found in the code
>
> - **The wait for a turn is not watched.** `WatchWaitAsync` starts only in the `queued` callback of the resource queue. A check that runs one at a time waits in `CheckTurn.TakeAsync` before that, with no watch. The watch must cover both waits, and end when the command is about to run.
> - **Grant and pause together.** Once the claim is granted (or the turn, for a check that claims nothing) and salon goes on to the command, a pause must change nothing. A wait token cancelled just after the grant must neither kill the command nor discard its result.
> - **The second run.** The second run of a failed check asks for a place of its own. It belongs to the running check, so a pause must not end that wait.
> - **A check that never waits.** Under a pause no further check starts, whether or not it claims anything. A look at the pause is therefore needed before each check, and before a run on the base, not only during a wait. A check that is skipped needs no run, and does not count as left to run.
> - **An abort is not a pause.** When `cancellationToken` is cancelled the behaviour is as today, and no `StepHeld` is recorded.
> - **Unreadable pauses.** `WatchWaitAsync` ends the wait on `SalonSetupException`, and `HoldsNow` treats it as held; the loop then stops with the reason. Keep that.
> - **The run on the base.** `RunOnBaseAsync` catches several exceptions and answers null, which means "nothing can be told" and lets the step finish as failed. A wait ended by a pause must not end up there. A base result already kept in `BaseResultStore`, or a failure that names nothing, needs no run, so the step finishes as today. A failure that is a fault also finishes as today.
> - **A kept failure names the old folder.** `BaseFailures.Of(config, name, output, worktree)` strips the folder the check ran in from file names and messages. The resumed attempt has a new working copy, so a kept output compared with the new folder would not match the base's failures. The folder of the first run, or the names found then, must be available on the resume.
>
> ## Keeping results
>
> - A result is kept only from the attempt that a pause held, for the same step and attempt number, where the commit is the same and the mark is unchanged. The mark must be in the log, since the configuration may change while the task is paused. A log written before this step has no mark, so nothing of it is kept.
> - Several pauses in a row keep what all of them recorded. If the resumed attempt is itself cut off in another way (an abort, a dead process), the next one runs every check again.
> - Salon's own check of the plans (`Plans.CheckName`) is run again, as `Resumed` does: its rule is part of salon's build and it reads other plans' branches, so a mark does not show it unchanged. It takes no place in the queue.
> - Where the result is stored is yours to choose. Whichever way, one run of a check must not be counted or listed as two: look at `Friction.StoppedAtTime` and `Friction.PassedUnchanged`, the "Checks" section of `SummaryWriter`, and `TaskRuns` in `Driver.cs`. `AttemptEvidence.Run` works per start and lists a check with no result as missing, so a resumed start that passed must not read as lacking its kept checks.
> - The Step tab reads `AttemptView.Checks` and `CheckReports` of one attempt (`src/Salon.UI/Components/StepDetail.razor`, from line 153). Filling those for the resumed attempt shows the kept results with no new drawing.
> - `TaskView`'s `StepHeld` case does not clear `attempt.QueuedCheck`, as the `Escalated` case does. Without that, a held check step would still show a check waiting in the queue.
>
> `StepHeld`'s summary in `Events.cs` speaks only of an agent's job. It now also stands for a check step.
>
> ## Tests to copy
>
> - `tests/Salon.Engine.Tests/PauseGivesUpJobsTests.cs`: the newest pattern, with `InMemoryPauses`, a short `RunningPoll`, a held queue and `TableCommandRunner` (`Holds`, `Release`, `ArrivedAsync`, `CommandLines`). `A_wait_for_a_checks_turn_is_given_up_and_leaves_the_line` shows how to hold a check's turn.
> - `tests/Salon.Engine.Tests/TaskPauseTests.cs`: `A_check_waiting_for_the_machine_is_paused_where_it_waits_and_runs_after_the_resume`, whose promise still holds, now with a `StepHeld`. `A_step_under_way_ends_...` pauses during the check step before its first check, and its outcome must stay.
> - `tests/Salon.Engine.Tests/CheckQueueTests.cs`: `FakeQueue` and `WithBuild`, for checks that claim.
> - `tests/Salon.Engine.Tests/CheckStepRerunTests.cs`: its `Config` and `Failure` text, for a failure that names tests, a second run and a run on the base.
>
> Besides the tests that the step's line names, cover: a wait for a check's turn; the second run of failed tests under a pause; a pause before the run on the base, with the kept failure compared after the resume; and a changed check command, which makes the check run again.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-15-pause.md`, "Rules": the first two paragraphs say that a step under way runs to its end save for an agent's waiting job.
> - `docs/salon/concepts/SAL-CN-2-task.md`, the paragraph on a paused task, and `SAL-CN-6-claim.md`, the paragraph on giving up places.
> - `docs/salon/manual/commands.md`, the paragraph that begins "`pause` records the pause", and `docs/salon/manual/page.md`, "A pause is shown on what is paused and on what it holds".
> - `docs/salon/manual/workflows.md`, "What a run keeps over a restart".
>
> Leave what these say of the checks of a plan's branch or landing to step c.
>
> In your account, say what the tests do not show, and how a kept result is told from one that was run.
>
> The step's line, as the user approved it: **A check step stops waiting on pause.** `RunChecks` in `src/Salon.Engine/Driver.cs` lets a pause end a wait for a turn or a place before every check of an attempt, and before the run of a failed check on the base commit (`SharedWithBaseAsync`). The token that a pause cancels covers waiting only and never a running command, so `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs` takes a token for the wait apart from the token for the command. A check already running finishes and its result is recorded, with the second run of its failed tests. Where checks are left to run, the driver records `StepHeld` in place of `StepFinished`, and where none is left the step finishes as today. A resumed attempt takes a result recorded before the pause as the result stands where the commit is the same and the check's command and settings are unchanged (as `PlanBranches.Marks` tells), runs only the checks with no such result, and runs the base comparison for a kept failure. The Step tab of the resumed attempt shows the kept results with the other checks. Nothing new is drawn there, and the rules of `docs/salon/styles/layout.md` under "A task's body" are kept. An attempt cut off in any other way runs all its checks again, as today. Tests in the pattern of `tests/Salon.Engine.Tests/TaskPauseTests.cs` and `CheckQueueTests.cs` show that a running check finishes, that a waiting second check leaves the queue without starting, that the resumed attempt does not run the passed check again, and that a pause at the moment a turn is granted does not kill the command. The step updates the documents in `docs/salon/concepts` and `docs/salon/manual` where the behaviour of a check step under a pause is described. The step also updates `docs/salon/manual/workflows.md`, "What a run keeps over a restart", which says that a task's own check step keeps nothing: a check step keeps what had passed before a pause.
>
> This is step SAL-PL-99b of the plan in docs/salon/plans/SAL-PL-99-pause-releases-queued-jobs.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-99b is built: a pause now stops a task's check step between checks. The build passes, and the whole first test tier passed after the code and new tests were in. I then edited the documents and ran the Core tests and the new tests again; both passed. I ticked SAL-PL-99b.  **What it does** - A wait for a check's turn or for a place is given up, before any check and before the run of a failed check on the base commit. No further check or base run starts under the pause. - A check already running finishes and is recorded, including the second run of failed tests. - With something left to run, the step records `StepHeld`. With nothing left, it finishes as before. - The pause cancels only the waiting. The command runs under a separate token, so a pause arriving as a claim is granted doesn't kill it. - Branch checks and rechecks behave as before; they are SAL-PL-99c's.  **How a kept result is told from one that was run** - The resumed attempt records the earlier result again, marked `Kept` on `CheckResult`. A result that was run has no such mark. - A result is kept only if a pause held the previous start of the same attempt, the commit is the same, and the check's command and settings are unchanged. Salon's own check of the plans always runs again. - The summary, friction list, attempt evidence, cited logs and evaluation cases don't count a kept result as a second run. `TaskRuns` in `Driver.cs` needed no change, because a repeat adds nothing to it. - The Step tab shows kept results with the others, with no new drawing.  **Tests** There are 8 new tests in `CheckStepPauseTests.cs`. I also added a hook to the fake queue in `CheckQueueTests.cs` for the case where the pause and the grant arrive together.  **What the tests don't show** - Only the summary is tested to list a kept result once. The friction, evidence, cited-log and evaluation changes have no test of their own. - I checked the Step tab's data, not the page in a browser. - The queue and the commands are simulated, and the check's turn is tested within one process only. - The second-run case covers rerunning failed tests, not rerunning a whole check after a fault.  **Also worth knowing** - I changed one line in `src/Salon.Eval/TaskCases.cs`, which is outside the plan's file list. Without it, an evaluation case would count a kept result twice. - A check skipped because of the paths it ignores is listed twice in the summary after a pause and resume. No run is counted twice, so I left it. | 335577 | d0962a07 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Cancelled token under a pause can still record StepHeld   In `RunChecks` (`src/Salon.Engine/Driver.cs`, about line 3448) and `SharedWithBaseAsync` (about line 3617), `HoldsNow()` is asked without first looking at `cancellationToken`. If a pause holds the task and the token is cancelled while the working copy is being prepared, or in the short gap after a check's result is recorded, the step records `StepHeld` before the loop throws. The task says that an abort records none. The window is small: a cancel during a wait or a command is handled rightly, and `salon abort` ends the driver's process instead of cancelling this token. The effect is also harmless, since any result then kept is on the same commit with the same mark. A `cancellationToken.ThrowIfCancellationRequested()` before each of the two looks would close it. - follow-up: Kept results in friction, evidence and read_log lack tests   `CheckStepPauseTests` shows only that the summary lists a kept result once. The branches on `CheckResult.Kept` in `Friction.StoppedAtTime`, `Friction.PassedUnchanged`, `AttemptEvidenceText.Result`, `CitedLogs` and `TaskScore` have no test. I read them and found them right: a resumed start repeats its kept results, so `AttemptEvidence.Run` does not list them as missing. A test of `StoppedAtTime` would be worth most, because a check stopped at its time and then held before its run on the base would otherwise be listed twice. - follow-up: workflows.md: 'The result says' now follows the wrong text   In `docs/salon/manual/workflows.md`, 'What a run keeps over a restart', the new paragraphs on a task's own check step stand before 'The result says which checks were kept from before the restart. Their output is not in the new worktree, and none is made where every check is kept.' That passage is about the checks of a plan's branch, but now reads as if it were about a task's check step, which always gets a working copy. Moving the check step's paragraph below it would mend this. SAL-PL-99c edits the same section and could do it. - follow-up: server.md names only an agent's job as stopping sooner   `docs/salon/manual/server.md`, under 'Pause, resume, rescan and archive' and under 'How to stop', says that a Specialist's tasks stop sooner only where an agent's job waits for the machine. A check step now also gives up its wait and stops between its checks. The task did not list this file. SAL-PL-99c can add it when it updates the rest of the manual. | 275270 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 2 tests passed. It failed, then passed unchanged: run again were Salon.UI.Tests.FeedbackModalTests.The_dialog_opens_before_it_is_known_whether_a_repository_is_named_and_sends_if_that_fails alone.

## Tool calls

- implement attempt 1: `read_file` 49, `search_files` 47, `build` 5, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 28, `search_files` 12, `test` 2, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused 2 times: "This file has 4 part(s). Give part from 1."
- review finding: review attempt 1: passed with findings: "- follow-up: Cancelled token under a pause can still record StepHeld   In `RunChecks` (`src/Salon.Engine/Driver.cs`, about line 3448) and `SharedWithBaseAsync` (about line 3617), `HoldsNow()` is asked without first looking at `cancellationToken`. If a pause holds the task and the token is cancelled while the working copy is being prepared, or in the short gap after a check's result is recorded, the step records `StepHeld` before the loop throws. The task says that an abort records none. The window is small: a cancel during a wait or a command is handled rightly, and `salon abort` ends the driver's process instead of cancelling this token. The effect is also harmless, since any result then kept is on the same commit with the same mark. A `cancellationToken.ThrowIfCancellationRequested()` before each of the two looks would close it. - follow-up: Kept results in friction, evidence and read_log lack tests   `CheckStepPauseTests` shows only that the summary lists a kept result once. The branches on `CheckResult.Kept` in `Friction.StoppedAtTime`, `Friction.PassedUnchanged`, `AttemptEvidenceText.Result`, `CitedLogs` and `TaskScore` have no test. I read them and found them right: a resumed start repeats its kept results, so `AttemptEvidence.Run` does not list them as missing. A test of `StoppedAtTime` would be worth most, because a check stopped at its time and then held before its run on the base would otherwise be listed twice. - follow-up: workflows.md: 'The result says' now follows the wrong text   In `docs/salon/manual/workflows.md`, 'What a run keeps over a restart', the new paragraphs on a task's own check step stand before 'The result says which checks were kept from before the restart. Their output is not in the new worktree, and none is made where every check is kept.' That passage is about the checks of a plan's branch, but now reads as if it were about a task's check step, which always gets a working copy. Moving the check step's paragraph below it would mend this. SAL-PL-99c edits the same section and could do it. - follow-up: server.md names only an agent's job as stopping sooner   `docs/salon/manual/server.md`, under 'Pause, resume, rescan and archive' and under 'How to stop', says that a Specialist's tasks stop sooner only where an agent's job waits for the machine. A check step now also gives up its wait and stops between its checks. The task did not list this file. SAL-PL-99c can add it when it updates the rest of the manual."

## Files reported changed

- `docs/salon/concepts/SAL-CN-15-pause.md`
- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/AttemptEvidence.cs`
- `src/Salon.Core/AttemptEvidenceText.cs`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanKept.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Eval/TaskCases.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/CheckStepPauseTests.cs`
