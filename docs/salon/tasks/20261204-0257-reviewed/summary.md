---
task: 20261204-0257-reviewed
address: SAL-TK-152
workflow: reviewed
steps: SAL-PL-17a
stopped: reviewed
started: 2026-12-03T15:57:31Z
ended: 2026-12-03T16:13:21Z
branch: sal/tk-152
base: 4045d13aaabb6d99b75f3a7da34e2d883abedc9c
tokens: 231343
budget: 0
---

# Task 20261204-0257-reviewed

## Task

> Step a of plan SAL-PL-17, "A failed check says why" (docs/salon/plans/SAL-PL-17-failed-checks-say-why.md; read it). Build this step only. Later steps do the rest: b changes what mends, owners, authors and reviewers are shown; c reads --blame-hang runs; d judges faults and reruns.
>
> 1. Keeping the output
> - Define one function in `Salon.Core` that keeps the first 4,000 and the last 8,000 characters of a failed check's output and says between them how many characters were removed. Shorter output is returned unchanged. `CutText` in `src/Salon.Engine/ToolProcess.cs` already does this kind of cut, but it is internal to Engine.
> - Use it where the output is now cut to the last 4,000 characters (`PlanTasks.OutputKept`): `PlanBranches.RunInWorktreeAsync` (`src/Salon.Engine/PlanBranches.cs`, used after main is taken in and for a landing) and `Driver.CheckPlanBranchAsync` (`src/Salon.Engine/Driver.cs`, after a task merges). `ReportText.FirstErrors` goes on reading the whole output. A task's check step goes on recording the whole output.
> - Look at what reads the recorded `Output` of `BranchChecked` and `LandingChecked`, so that a longer text breaks no bound there. Changing how much `PlanScheduler.FixText` and `OwnerNews.Printed` show is step b's work.
>
> 2. A run stopped at its limit
> - `CheckRuns.RunAsync` (in `PlanBranches.cs`) gives a run that passes `checkTimeoutMinutes` exit code -1 and appends "[The check was stopped after N minutes.]". `DotnetTestReader` (`src/Salon.Core`) does not read that line, so a stopped run whose finished test projects all passed can read as Passed.
> - Such a run, of a check that has a reader, must read as `ReportEnd.BrokenOff`, never Passed. Its reason says: the limit; how long the check's recent completed runs took, where any are kept; and the test projects that gave a result.
> - The recent times are those in `command-runs.json` (`CommandRuns.Of(repositoryRoot, kind)` with `CommandKinds.Check(name)`, reached through `IResourceQueue.Runs`; see `MeasuredClaims.Takes`). Only completed runs are recorded there. With no queue, no runs, or a file that cannot be read (`ResourceQueueException`), the times are left out and the check's result stands. The person chose (choice 67) that the limit stays as set and the report says the slowness.
> - A report is derived from the output text and never recorded (`CommandReport.cs`), so what the reason needs has to be in the text a check leaves, and has to survive the cut above (a project's summary line may fall in the removed middle).
> - Salon's own tests may print the time-limit line inside their output. Only the line salon itself added at the end of a run should count.
> - `ReportText.Line` clips a reason to 100 characters and the whole line to 200; see that the one-line form of a stopped run still says it was stopped at its limit. Check the other places that read a check's output with a reader (`DotnetBuildReader` too, `PromptBuilder`, `TaskView`, `SummaryWriter`, `Desk`) behave sensibly with the new reading. `StepTools.ReportOf`, which covers build and test tool calls, should keep working as it does.
>
> Tests (under tests/**)
> - The cut: short output unchanged; long output keeps the start and the end with the removed count. Both recording paths (after a task merges, and `PlanBranches` after taking main in or for a landing) record the start and the end.
> - A stopped run whose finished projects all passed reads as BrokenOff, with the limit, the recent durations where kept, and the projects that gave a result; and without durations where none are kept.
>
> Done when the build and tests pass and the above holds. Tick step a with `plan_step`, or split it if only part is built. Update docs/salon/design.md only where it now says something untrue; step j writes the section on this plan.
>
> The step's line, as the user approved it: `Salon.Core` defines one function that keeps 4,000 characters of start and 8,000 of end of a failed check's output with the number removed between; `PlanBranches.RunInWorktreeAsync` and `Driver.CheckPlanBranchAsync` record that in place of the 4,000-character tail. A run stopped at its limit reads as BrokenOff, never Passed, with a reason giving the limit, how long the check's recent completed runs took (from `command-runs.json`, where any) and the test projects that gave a result. Tests: both cuts; a stopped run whose finished projects passed.
>
> This is step SAL-PL-17a of the plan in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've finished building and testing step a, and I'm writing up the result now.  I built step a of SAL-PL-17 whole and ticked it in the plan. `build` passed. A selected test run of the Core, UI and Engine classes this change touches also passed (256 tests).  **What changed** - **The cut:** `CheckOutput.Kept` (new file, `src/Salon.Core/CheckOutput.cs`) keeps the first 4,000 and last 8,000 characters of a failed check's output and says how many were removed between. Both places that record to a plan's log use it, and `PlanTasks.OutputKept` is gone. - **Stopped runs:** when a run hits its limit, salon now adds up to two lines before its existing time-limit line. One gives the recent completed run times, if any are kept. The other names the test projects that gave a result, worked out from the whole output so a later cut can't lose them. - **Reading them:** `DotnetTestReader` and `DotnetBuildReader` read such a run as `BrokenOff`, and the reason starts with the limit, so the clipped one-line form still says it. The lines count only at the very end of the output. - **One addition beyond the step:** an author sent back after a stopped run now gets the end of the output as well as the report (`PromptBuilder.SentBack`). Without this, the new `BrokenOff` reading would have hidden the log that may show what hung. Step b can reshape it.  **What reads the longer recorded output** - The mend text and the owner's news still cut to their own last 3,000 and 1,500 characters; changing those is step b's work. - `salon plan recheck` prints the recorded output as it is, so it can now print about 12,000 characters instead of 4,000. - I found no other length limit on it.  **Not verified** - I didn't run the process-tier tests, including the existing time-out tests in `CommandRunnerSeamTests` and `CheckQueueTests`. The text they assert on is still written. - `docs/salon/design.md` is unchanged; I found nothing in it that this makes untrue. - I added no package or project references. | 161425 | ff8e61d0 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.PlanChecksBegunTests.A_failed_check_keep…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Step a is built, and it stays ticked in the plan as `[[a]]`. This attempt fixed the one failing test from the last `check`.  **The failure.** `PlanChecksBegunTests` still assumed that only the tail of a failed check's output is recorded. The start is now kept too, and the test's short output is recorded whole. I moved its compiler error into the part the cut removes, so it still shows that errors are read from the whole output. I renamed it to `A_failed_check_keeps_the_errors_from_the_removed_middle_of_a_long_output`. No production code changed in this attempt.  **What the step does** - **Keeping output:** `CheckOutput.Kept` in `Salon.Core` keeps the first 4,000 and last 8,000 characters of a failed check's output, and says how many were removed between them. Both recording paths, in `Driver` and `PlanBranches`, use it. - **Stopped runs:** `CheckOutput.Stopped` writes the limit at the end of the output, with recent run times and the test projects that gave a result where there are any. `DotnetTestReader` reads such a run as BrokenOff, and `DotnetBuildReader` does the same. - **Reviewer prompt:** for a stopped run, `PromptBuilder` also shows the end of the output, because the report doesn't say what the run was doing.  **Verification.** `build` passed. The selected tests (`PlanChecksBegunTests`, `CheckOutputTests`, `StoppedCheckTests`, `PlanLandingTests`, `PlanTaskTests`) passed: 12 in Core and 71 in Engine. I didn't run the whole suite, which salon's `check` does next, or the process-tier tests. I only spot-checked the earlier attempt's code in this one, and didn't re-audit every reader of the recorded output.  I made no change to `docs/salon/design.md` in this attempt, and added no package or project references. The other steps of the plan are untouched. | 30393 | 976c52cd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: the doc comment on `StoppedRun` (src/Salon.Core/CheckOutput.cs:25-29) describes `Before`, `Recent` and `Projects` but not `Minutes`. - Minor, not blocking: `PromptBuilder` (src/Salon.Core/PromptBuilder.cs:301-307) now also shows an author the end of a stopped run's output, alongside the report. That is reasonable, because the report of a stopped run does not say what the run was doing. No test covers it, and it touches what authors are shown, which is close to step b's work. - Verified: `CheckOutput.Kept` keeps the first 4,000 and the last 8,000 characters and says how many were removed between them. `PlanBranches.RunInWorktreeAsync` and `Driver.CheckPlanBranchAsync` use it in place of `PlanTasks.OutputKept`, which has been removed. `FirstErrors` still reads the whole output; the renamed `PlanChecksBegunTests` test puts the error in the removed middle to prove it. A task's check step still records the whole output. - Verified: everything that reads the recorded output stays within a bound. `OwnerNews.Printed` keeps 1,500 characters, `PlanScheduler.FixText` keeps `OutputLimit`, and `PlanRun` only passes the text along. - Verified: `CheckRuns.RunAsync` adds the recent run times, read from `command-runs.json` through `MeasuredClaims.Recent`, and the projects that gave a result, read from the whole output before any cut, as lines at the end of the output. The cut keeps the end, so these lines survive it. With no queue, no runs, or a `ResourceQueueException`, the times are left out. Only the lines salon added at the very end count: `StopOf` reads them backwards from the last line, and a test shows the same line printed earlier in the output is ignored. - Verified: `DotnetTestReader` reads a stopped run as BrokenOff even when every finished project passed. The reason starts with the limit, so the 100-character clip in `ReportText.Line` keeps it; a test checks this. `DotnetBuildReader` also reads a stopped run as BrokenOff. `StepTools.ReportOf` is unaffected, because tool-call output never carries salon's line. - Verified tests: short output and long output; a stopped run recorded after a task merges, after main is taken in, and for a landing; stopped runs with recent durations, with no runs, with an unreadable file, with no queue, and with a project's summary cut away. Plan step a is ticked and fully built. docs/salon/design.md says nothing about the 4,000-character tail, so it needed no change. The build passed and all 6,564 tests passed. | 39525 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.PlanChecksBegunTests.A_failed_check_keep…`
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,564 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- implement attempt 2: `build` 1, `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/CheckOutput.cs`
- `src/Salon.Core/DotnetBuildReader.cs`
- `src/Salon.Core/DotnetTestReader.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/MeasuredClaims.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `tests/Salon.Core.Tests/CheckOutputTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
- `tests/Salon.Engine.Tests/StoppedCheckTests.cs`
