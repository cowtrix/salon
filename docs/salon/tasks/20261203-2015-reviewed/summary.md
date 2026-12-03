---
task: 20261203-2015-reviewed
address: SAL-TK-124
workflow: reviewed
steps: SAL-PL-10h
stopped: reviewed
started: 2026-12-03T09:15:07Z
ended: 2026-12-03T09:26:05Z
branch: sal/tk-124
base: 9e9fb1b6179da10bc536281c6ca27cda176fdfc6
tokens: 223429
budget: 0
---

# Task 20261203-2015-reviewed

## Task

> Wanted: the plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass.
>
> This step, as b, was built once already, by SAL-TK-120, and its review passed. That work could not be merged: SAL-PL-10f (a run the branch moves past is stopped) and SAL-PL-10g (`salon plan recheck`) ran beside it, changed `PlanBranches.cs` too, and were merged first. Both are in your worktree now. Build this step again on top of them. The earlier work is kept at the tag `salon/declined/sal/tk-120`; its design was found right, and you may follow it:
> - `IRepository.PathsChanged(from, to)`, for git and the simulated repository alike, with contract tests for both; a rename counts as both its paths.
> - The events record which checks passed and which were carried, with the commit each was carried from, so that a pass is never inferred from `Failed` being null.
> - Tests in `PlanCarryTests` with the simulated repository.
>
> Read docs/salon/plans/SAL-PL-10-checks-carried-over.md. Its rules:
> - A check is carried from the last commit on the plan's branch where it passed, of the same kind (a landing's from a landing's, a branch's from a branch's), where that commit is an ancestor of the one to check and every path changed between them matches its `ignores`. A check given no `ignores` always runs. A check that failed is never carried.
> - Carrying is recorded: the event says, for each check carried, the commit it passed at, and the changed paths are counted. A later step reports this in `salon plan show`, the summary and the page; that reporting is not yours.
> - A task's checks of its merge into the plan's branch are not carried: they always run.
> - Whether checks run again is decided by this rule alone, not by any agent.
>
> How it meets what f and g built:
> - f: `RunAsync` returns null where the branch left the commit, and `RecordStopped` writes `ChecksStopped`. A run that was stopped passed nothing: never carry from it. Where every check is carried, nothing is run, so nothing is stopped.
> - g: `PlanRechecks.cs`. A recheck runs the check that failed and those that run left unrun (`FailedChecks.Checks`, `BranchRechecked.Checks`), on the commit it failed at, through `RunInWorktreeAsync`, and is never carried. A check that passes in a recheck (`BranchRechecked`) has passed at that commit, and may be carried from it; where the recheck failed, those listed after the failed one did not run.
> - The review of the earlier attempt noted that its `PassedAt` read the history in log order: where a check failed at a commit and an older commit's pass (an overtaken run) was written to the log after it, the older pass became the starting point again, and a check that had just failed could be carried. Choose the starting point by the commits' ancestry, not the order of the log, and test that case.
>
> Where:
> - `src/Salon.Engine/PlanBranches.cs` and `PlanRechecks.cs`; events and `PlanState` in `src/Salon.Core/PlanRun.cs`; `ignores` is read into `SalonConfig.CheckIgnores` by check name; match paths with `Globs` in `Salon.Core`.
>
> Done when: tests in `Salon.Engine.Tests` with the simulated repository show that a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, a base that is not an ancestor runs, a stopped run is not carried from, a recheck's pass may be carried from, and an older pass written after a failure is not the starting point; also that where every check is carried nothing runs and no worktree is made, and the gate is shown or an approved landing lands. Build and tests pass.
>
> This is step SAL-PL-10h of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.
>
> The step's line, as the user approved it: The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
>
> This is step SAL-PL-10h of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-10h` again on top of f and g, and ticked it in the plan. The build passes. So do the selected tests, including the new `PlanCarryTests` and the `PathsChanged` contract tests for both git and the simulated repository.  ## What changed - **Changed paths:** `IRepository.PathsChanged(from, to)` is new for both repositories. A rename counts as both its paths. - **Events:** `BranchChecked` and `LandingChecked` now record `Passed` and `Carried` (check, commit it passed at, number of paths changed). `BranchRechecked` records `Passed`. Older log entries have no `Passed`, so nothing is carried from them, though their failures still count. - **The rule** is in the new file `src/Salon.Engine/PlanCarry.cs`. For each check with `ignores`, it takes the newest ancestor commit, by ancestry rather than log order, where a run of the same kind passed or failed it. If that was a failure, the check runs. At a single commit, the later run counts, so a recheck's pass replaces the failure. - **Nothing to run:** where every check is carried, no worktree is made and the result is recorded as a pass.  ## Choices to check in review - **Task merge checks** are never carried, but they now record what passed, and a later branch check may be carried from them. I counted them as the branch's kind. - **Rechecks** leave out any check that the failed run had carried, because it already counts as passed at that commit. The recheck itself applies no carrying.  ## Not done or not verified - I couldn't read the tag `salon/declined/sal/tk-120` with the tools I had, so I built from your description of its design. - I didn't run the whole first tier, which salon's checks will. In the process tier I ran only the new git `PathsChanged` tests, not the `Driver` tests, although `Driver.cs` now records `Passed`. - `salon plan show`, the summary and the page don't mention carried checks yet; that is step c. - I added no package or project references.  ## For step e The rule compares only paths, not how a check is defined. If a check's `ignores` cover `docs/salon/salon.json` (for example `docs/**`), changing that check's command would still let the old pass be carried. Salon's own `ignores` should leave `salon.json` out. | 181873 | 6d5bfcc0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete. `PlanCarry.cs` picks the starting point by ancestry: it keeps the newest commits behind the one to check where a run of the same kind said how the check stood, and carries only where every one of them passed and the check ignores every path changed since. An older pass written to the log after a failure therefore cannot be the starting point, and `An_older_pass_recorded_after_a_failure_is_not_what_a_check_is_carried_from` tests that case. - Runs that were stopped (`ChecksStopped`) are never read as passes. A recheck's `BranchRechecked.Passed` counts at its commit, and its kind comes from `Of`. A task's merge in `Driver.cs` records `Passed` but carries nothing. `Unpassed` leaves out of a recheck the checks its failed run carried. Each of these has a test in `PlanCarryTests`. - `IRepository.PathsChanged` is implemented for git (`--no-renames`, so a rename gives both its paths) and for the simulated repository. The contract tests cover both: I ran them, and the 4 git cases passed alongside the simulated ones. - Every case the task's 'Done when' names has a test in `PlanCarryTests`, including the case where every check is carried: nothing runs, no worktree is made (the worktree root is blocked by a file to prove it), the gate is shown, and an approved landing lands. I ran `PathsChanged`, `PlanCarryTests` and `PlanRecheck`: 31 passed. The workflow checks also passed: the build, and 6,338 tests. - The plan's tick of h is right: the step is built whole. - Small style point that needs no change: the reworded `<summary>` of `CheckLandingAsync` in `src/Salon.Engine/PlanBranches.cs:216` has a line about 150 characters long. The doc comments around it wrap near 120. | 41556 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,338 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanCarry.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
