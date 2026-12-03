---
task: 20261204-0041-reviewed-2
address: SAL-TK-138
workflow: reviewed
steps: SAL-PL-9i
stopped: reviewed
started: 2026-12-03T13:41:23Z
ended: 2026-12-03T14:06:40Z
branch: sal/tk-138
base: c7f924d86d809953b151bcf6000f52746696f13d
tokens: 446313
budget: 0
---

# Task 20261204-0041-reviewed-2

## Task

> Why: the person said of a plan whose landing had restarted that it "is in fact going back through the gate, which perhaps indicates our visibility here is poor", and agreed that the first errors of a failed build should be kept.
>
> What is there now:
> - Plan events are in `src/Salon.Core/PlanRun.cs`: `BranchTookIn`, `BranchChecked` (TaskId empty after a taking in), `BranchRechecked`, `LandingChecked`, `ChecksStopped`, `LandingWithdrawn`. They are folded into PlanState there. Nothing records that checks began.
> - Checks run in `src/Salon.Engine/PlanBranches.cs` (`CheckAsync` after a taking in, `CheckLandingAsync` at a gate, `RunInWorktreeAsync`, `CheckRuns`), in `Driver.cs` (`CheckPlanBranchAsync`, after a task's merge) and in `PlanRechecks.cs` (checks run again after a failure).
> - A run is stopped and recorded as `ChecksStopped` when the branch moves. A run that ends before the move is seen records nothing.
> - A failed check keeps only the last `PlanTasks.OutputKept` characters of output. `config.ReaderOf(check)` gives the reader where `reads` names one (`src/Salon.Core/CommandReport.cs`, `DotnetBuildReader.cs`, `DotnetTestReader.cs`).
> - `salon plan show` is `src/Salon.Core/PlanSummary.cs`. The page's landing is `PlanLandingView`/`LandingOf` in `src/Salon.Core/PlanView.cs`, which is null while a gate's checks are still running, and is drawn in `src/Salon.UI/Components/PlanCommands.razor` (plan node and gate step). The owner is told the output in `Printed` in `src/Salon.Engine/OwnerNews.cs`.
>
> Build:
> 1. The plan's log records when checks on the plan's branch begin: which checks, on which commit, and why (a gate reached, a taking in of a commit it names, a task's merge). A recheck is for the reason of the failure it runs again. Record enough to say which checks have passed and which is running since when. Carried checks are not run.
> 2. `salon plan show` and the landing on the page say what is under way, e.g. "Checking on 867d777: build passed, process running since 00:46" (`build` and `process` are check names). On the page this must show while the checks run, before there is a landing to approve.
> 3. Each time a landing went round again, both say the commit that sent it, e.g. "Started again: main moved (fa03c14)."
> 4. A run whose result was dropped because the branch moved says so, whether it was stopped or ended before the move was seen.
> 5. A check that fails on the plan's branch keeps, with the end of what it printed, the first errors its reader finds, read from the whole output before it is cut, so a crash's cause is not lost. Keep a bounded few. For the test reader that means the failed tests, or why the run broke off. With no reader, or a reader that returns null, keep the end only. The owner is told the errors first, then the end.
>
> Pitfalls: existing logs without the new events or fields must still read and fold. A run cut off (server or driver stopped) records no end, so a begin must not read as under way for ever, and a rerun must replace it. New events must not disturb what is owed, approved or escalated. `FolderTaskFeed.cs` compares plan views in a private `Same`: any new field must be compared there or the page will not update. Do not change how a gate is coloured or counted under "Waiting on you"; another step does that.
>
> Done when: tests in `Salon.Core.Tests`, `Salon.Engine.Tests` and `Salon.UI.Tests` cover the begin records and their folding (including an old log), the text in `salon plan show` and on the page, a restart naming the commit, a dropped result, a cut-off run, and errors kept from the start of a long output and told to the owner first. Build and tests pass. If the `look` tool is available, look at a mock scene showing a landing under check. Write only within src/** and tests/**, apart from ticking your step with the tool given for that.
>
> The step's line, as the user approved it: **What a landing is doing.** The plan's log records when checks on the plan's branch begin, which, on which commit, and why: a gate reached, a taking in of a commit it names, a task's merge. `salon plan show` and the landing on the page then say what is under way, as "Checking on 867d777: build passed, process running since 00:46", and each time a landing went round again, the commit that sent it: "Started again: main moved (fa03c14)." A run whose result was dropped because the branch moved says so. A check that fails on the plan's branch keeps, with the end of what it printed, the first errors its reader finds (`DotnetBuildReader`, `DotnetTestReader`, where `reads` names one), so a crash's cause is not cut off; the owner is told those first. Tests in `Salon.Core.Tests`, `Salon.Engine.Tests` and `Salon.UI.Tests`.
>
> This is step SAL-PL-9i of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step `i` and ticked it. The plan's log now records when checks on its branch begin, and `salon plan show` and the page say what is under way.  ## What changed - **Begin records:** a `checksBegun` record is written as each check starts. It holds the commit, the checks to run (carried ones left out), those already passed, why, and the gate, taken-in commit or task. This covers taking in, gates, task merges and rechecks. - **Cut-off runs:** a run cancelled or failing inside a living process records `checksCutOff`. A killed one records nothing, so the begin record also names the process (id and start time). `plan show` and the page ignore it once that process is gone, and a rerun replaces it. - **Display:** both show "Checking on 867d777: build passed, process running since …" in local time. On the page this appears on the plan and on its gate step, before there is a landing to approve. - **Restarts:** they read "Started again: main moved (fa03c14)." or "the branch moved". I also added "a task was merged", for a task that merges onto the plan's branch while its landing is under way. - **Dropped results:** a result that ends before the move is seen is now recorded (`ChecksStopped` with `ended`). `plan show`, the page and the plan summary say so. - **First errors:** a failed check keeps why the run broke off, if it did, and up to five failed tests or build errors, read from the whole output. The owner is told these before the end of the output. I also put them in the text a mend task is given.  Existing logs without the new records or fields still read. I made no change to gate colouring or "Waiting on you", and added no package or project reference.  ## Verification - The last build passed. I changed one line of summary wording after it, and the `PlanSummary` and `PlanChecks` tests passed after that. - A wide run (plan, owner, UI, host and architecture tests) had one failure, in a dropped-result test I had just written with the wrong setup. I replaced it with a landing test, corrected its expected restart wording, and the affected tests then passed. I did not run the whole suite. - I looked at the plan node in the `plans` mock scene, which now shows a landing under check, and both lines appear as intended. I took a picture of the gate step too but did not open it. - I changed one existing test: a run cancelled by its caller now leaves a begin and a cut-off record, but still no result.  ## Limits - A result is only dropped where salon already refused to record it: a landing whose branch moved, or taking-in checks replaced by a newer taking in or a declined plan. A task's merge checks, and taking-in checks where a task merged unseen, are still recorded against the older commit, as before. - No test covers the page updating after a checking process is killed (the new condition in `FolderTaskFeed`), or the errors kept after a task's merge or a recheck. - Only one run shows as under way. If two overlap, the one that began a check most recently is shown. | 347267 | 1b7c45b5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking: src/Salon.Cli/PlanCheck.cs:261 wraps `checking.Said(...)` in a string interpolation that adds nothing. - Not blocking: the summary of `RecordStopped` in src/Salon.Engine/PlanBranches.cs still says "Records a run as stopped", but it now also records a result that was dropped (`ended`). - Not blocking: `PlanState` keeps only the last restart (`Restarted`), so `salon plan show` and the page give one "Started again" line, not one for each time. That fits the example in the task, but earlier restarts of the same landing are only in the log. - Not blocking: in the mock (src/Salon.Mock/Scenes.cs:526), gate e is shown under check while steps c and d before it are still running. A real plan would not check a landing then. It is fine for showing the text. | 99046 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,467 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `look` 1, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 3, `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/RunningChecks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Core.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksStoppedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
