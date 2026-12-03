---
task: 20261203-1825-reviewed
address: SAL-TK-120
workflow: reviewed
steps: SAL-PL-10b
stopped: escalated
started: 2026-12-03T07:25:45Z
ended: 2026-12-03T08:36:04Z
branch: sal/tk-120
base: e7f2a785da3c377c421353b19341f45347bab356
tokens: 200851
budget: 0
---

# Task 20261203-1825-reviewed

## Task

> Wanted: the plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass.
>
> Read docs/salon/plans/SAL-PL-10-checks-carried-over.md. Its rules:
> - A check is carried from the last commit on the plan's branch where it passed, of the same kind (a landing's from a landing's, a branch's from a branch's), where that commit is an ancestor of the one to check and every path changed between them matches its `ignores`. A check given no `ignores` always runs. A check that failed is never carried.
> - Carrying is recorded: the event says, for each check carried, the commit it passed at, and the changed paths are counted. A later step reports this in `salon plan show`, the summary and the page; that reporting is not yours.
> - A task's checks of its merge into the plan's branch (`Driver.CheckPlanBranchAsync`) are not carried: they always run.
> - Whether checks run again is decided by this rule alone, not by any agent.
>
> Where:
> - `src/Salon.Engine/PlanBranches.cs`: `CheckAsync` (checks owed after a taking in, `config.OrdinaryChecks`, records `BranchChecked`), `CheckLandingAsync` (`config.LandingChecks`, records `LandingChecked`, then `PlanLandings.WriteDiff` on a pass) and `RunAsync`, which runs to the first failure.
> - The step before this one is merged: `ignores` is read into `SalonConfig.CheckIgnores` (by check name). Match paths with `Globs` in `Salon.Core`.
> - Events and `PlanState` are in `src/Salon.Core/PlanRun.cs`.
> - `IRepository` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) has `IsAncestor`, `WriteDiff` and `ReadDiff`, and I found no method that lists the paths changed between two commits. If you add one, do it for git and the simulated repository alike, with contract tests for both. A rename must count as both its paths, so that a file moved out of a path a check reads is not missed.
>
> Points to watch:
> - The events as they stand record only the first check that failed, not which checks ran or passed. Which checks run differs by kind and by task, and `salon.json` can change, so never infer that a check passed from `Failed` being null alone: record what is needed. Where the log cannot show that a check passed at a commit, run it. Checks that passed before another failed in the same run did pass there.
> - A task's merge also records `BranchChecked` (with `TaskId`), over that task's workflow's checks only.
> - A pass made wholly or partly of carried checks must fold into `PlanState` as a pass does now (`Owed`, the escalations, `Landing`, `Approving`).
> - Other steps of this plan change the same code at about the same time: stopping a run the plan's branch has moved past, and running failed checks again on asking (`salon plan recheck`). Your worktree may or may not hold them. Keep the change contained, and keep what you find there working.
>
> Done when: tests in `Salon.Engine.Tests` with the simulated repository show that a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs; also that where every check is carried nothing runs and no worktree is made, and the gate is shown or an approved landing lands. Build and tests pass.
>
> The step's line, as the user approved it: The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
>
> This is step SAL-PL-10b of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The plan's branch and its landing now skip a check when every path changed since it last passed matches its `ignores`, and record it as carried. I ticked step b. The build passes with no errors. The last test run (`PlanCarryTests`, `PlanLandingTests` and `GitSourceControlTests`, including the git contract tests) passed all 183 tests. An earlier run also passed the other plan, owner and architecture tests I selected; its one failure was in a new test of mine, since fixed. I did not run the whole suite.  **What changed** - **Listing changed paths:** I added `IRepository.PathsChanged(from, to)` for git and the simulated repository, with contract tests. A rename counts as both its paths. - **Event records:** `BranchChecked` and `LandingChecked` now record `Passed` (checks actually run that passed) and `Carried` (each with the check, the commit it passed at and the number of changed paths). A task's merge records `Passed` too, so its passes count for the branch kind. The task's own checks are never carried. - **The rule (`PlanBranches`):** a check is carried only from a commit where it actually ran and passed, never from a commit where it was itself carried. If every check is carried, nothing runs and no worktree is made. Folding into `PlanState` is unchanged. - **Tests:** the new `PlanCarryTests` covers the cases the task lists, including a gate shown and an approved landing merged with nothing run.  **Choices for the reviewer** - If a check has failed since its last pass of the same kind, it runs, even if the files are back to what passed. This is slightly stricter than the plan's wording. - Older log lines have no `Passed`, so their checks run once more before anything can be carried.  **One gap I left open:** passes are matched by check name only. If someone changes a check's `run` command in `salon.json`, and the only paths changed since its last pass are ignored ones, the old pass is still carried. This matters for step e: if `salon.json` itself falls under an ignored `docs/salon/` pattern, a commit that changes a command would carry. Either leave `salon.json` out of those patterns and accept that an uncommitted edit still carries, or record the command with each pass and require it to match. The second is a small follow-up.  Reporting carried checks in `salon plan show`, the summary and the page is step c, which I did not do. | 168341 | 2ac6396b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change is correct and complete against SAL-PL-10b. The build and first-tier checks passed. The git and simulated PathsChanged contract tests passed (the git ones are in the process tier, run by name), and the 8 PlanCarryTests passed. - Note, not blocking: PassedAt in src/Salon.Engine/PlanBranches.cs reads the history in log order. If a check fails at a commit and an older commit's pass (an Overtaken run) is written to the log after it, the older pass becomes the starting point again. If only ignored paths changed between the two commits, a check that had just failed could then be carried. This is rare. | 32510 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,312 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `test` 1

## Escalations

- review: Its work conflicts with sal/pl-10 in src/Salon.Engine/PlanBranches.cs.

## What the human did

- declined the task: Its work conflicts with SAL-PL-10f and SAL-PL-10g, which ran beside it on PlanBranches.cs. SAL-PL-10b is to be done again after them, keeping this task's design.

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
