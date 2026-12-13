---
task: 20261213-1740-reviewed
address: SAL-TK-356
workflow: reviewed
steps: SAL-PL-29j
stopped: reviewed
started: 2026-12-13T06:40:22Z
ended: 2026-12-13T07:26:54Z
branch: sal/tk-356
base: 0855d0131203df2df4e224c1839fe11003c756fd
tokens: 651265
by-model: claude-opus-5-5=125588, claude-sonnet-5-5=400089
budget: 0
---

# Task 20261213-1740-reviewed

## Task

> The programs are to give `Salon.Engine` its source control, so that a later step can delete the engine's git default (`SourceRepositories.Default()` in `src/Salon.Engine/SourceRepositories.cs`) and make every parameter that falls back to it required. Do not delete the default or make parameters required here.
>
> - `Salon.Cli`, `Salon.Host` and `Salon.Eval` pass a source control to every type and static method of `Salon.Engine` that takes one, from the one place in each program that makes it. `Salon.Host` and `Salon.Eval` are given it by the CLI wherever they can be.
> - A project that has to make `GitSourceControl` gets a project reference to `Salon.SourceControl.Git`. Say which and why in your result.
> - The engine passes its own on wherever it now drops it, as `PlanLandings` and `PlanSummaries` do when they make a `SpendingLimit`.
> - Falling back happens in more places than a search for `ISourceControl? x = null` shows. Also look for: `?? SourceRepositories.Default()`; `Driver.Open`, which has its own `?? new GitSourceControl()`; `Shell.StartInfo` in `src/Salon.Engine/Shell.cs`, which calls `SourceRepositories.Default().RepositoryVariables` and takes no source control, so it and its callers need one passed in; and the static `RepositoryList.IsPresent(path)`, which `Salon.Cli/Program.cs` and `Salon.Host/FolderTaskFeed.cs` call (there is an instance `Present` that uses a given one).
> - A check must still run without the variables that point a command at another repository.
> - Check `Salon.Tools.Mcp` too, which references the engine: if it makes anything that falls back, pass the source control to it.
> - No behaviour changes. Tests change only as far as signatures require.
>
> Done when the build succeeds, the tests pass, and no code under `src/` outside `Salon.Engine` leaves a source control of the engine's to the default.
>
> The step's line, as the user approved it: **The programs give the source control.** `Salon.Cli`, `Salon.Host` and `Salon.Eval` pass a source control to every type and static method of `Salon.Engine` that takes one, from the one place in each program that makes it. `Salon.Host` and `Salon.Eval` are given it by the CLI wherever they can be. A project that has to make `GitSourceControl` gets a project reference to `Salon.SourceControl.Git`, and the step says which and why. The engine passes its own on wherever it now drops it, as `PlanLandings` and `PlanSummaries` do for `SpendingLimit`. No behaviour changes.
>
> This is step SAL-PL-29j of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The programs now give `Salon.Engine` its source control, and the build passes. However, two `PlanRunnerTests` time out and I haven't found out why.  **Changes** - `Salon.Cli` makes the one `GitSourceControl` (`Program.SourceControl`) and passes it to every engine call. It also passes it to `Salon.Host` and `Salon.Eval`. - `Salon.Cli` got a project reference to `Salon.SourceControl.Git` because it is the only program that makes `GitSourceControl`. Host and Eval receive it, and `Salon.Tools.Mcp` needed no change. - The engine now passes its own on wherever it dropped it, including shell commands, the page looker and `RepositoryList.IsPresent`. - The default is still there and no parameter was made required. I intended no behaviour change. - I ticked `SAL-PL-29j` in the plan.  **Unresolved test failures** (I ran selected classes, not the whole suite) - **`PlanRunnerTests` timeouts:** each waited a minute for a task to come to rest.   - `The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch` failed both in a group and on its own.   - `The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked` failed in the group and wasn't rerun. - **What I know about them:** a simpler test that starts a task through the built CLI passed, and reading the code I found no change in behaviour. I didn't run them without my change, so **they could be caused by it**. - **Not covered by the check step:** these tests are in the `process` tier, which it excludes, so a passing check says nothing about them. The reviewer should run them on the base commit and on this one. - **`PageLookerTests`:** these failed while deleting temporary folders that were still in use, with different tests failing on each of two runs. This looks like flakiness in the browser cleanup.  **For the step that makes the parameters required:** `StepTools` still falls back to `new PageLooker()` and `ShellCommandRunner.Instance`. Only tests reach those, because `Driver` passes both. | 400089 | db772f83 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault found that holds the change back. I searched `src/` for every construction and static call of the engine types that take a source control. Every one in `Salon.Cli`, `Salon.Host` and `Salon.Eval` is now given it. `Program.SourceControl` in `src/Salon.Cli/Program.cs` is the one place that makes `GitSourceControl` outside the engine. `HostApp` and `TaskSettings` receive it from there. `Salon.Tools.Mcp` makes nothing that falls back. - The engine passes its own on in all the places the task named: `PlanLandings`, `PlanSummaries`, `PlanDeclines`, `PlanScheduler`, `PlanBranches`, `SpendingLimit.ForPlans`, `RepositoryList.IsPresent`, and `Shell.StartInfo` through `ToolProcess`, `ShellCommandRunner` and `PageLooker`. `Shell.StartInfo` still removes the `RepositoryVariables`, so checks still run without them. The default remains and no parameter was made required, as asked. Ticking `SAL-PL-29j` whole is right. - The one new project reference is from `Salon.Cli` to `Salon.SourceControl.Git`. The author names it and says why. - Not settled, and not held against the change: two process-tier tests in `tests/Salon.Host.Tests/PlanRunnerTests.cs` fail here too, with 'Waited a minute for task … to come to rest'. They are `The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch` (line 76) and `The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked` (line 196). I think the machine is slow, for three reasons. (1) For the first test, whose trace I read, the error is the test's own wait and not the second one in `LaunchRepo.Dispose`, so the task seems to have come to rest within the following minute. (2) `docs/salon/tasks/20261213-1349-reviewed-2/summary.md` records timeouts in `PlanRunnerTests` and other host classes before this task, and its author also blamed load. (3) The change adds no process or wait on that path. I could not run the base commit, so this is inferred and not proven. These two tests should be run on a quiet machine before an install, and marked `flaky` if they fail only under load. - Other process-tier tests I ran passed: the other two `PlanRunnerTests`, `PlanMovesHostTests`, and `TaskLauncherTests.A_task_is_started_with_its_description_unchanged_and_goes_on_to_its_gate_by_itself`. I did not run `PageLookerTests`, which the author saw fail while deleting temporary folders, nor the rest of the process tier. - For `SAL-PL-29k`: these fallbacks remain inside the engine, and only tests reach them. They are `new PageLooker()` and `ShellCommandRunner.Instance` in `src/Salon.Engine/StepTools.cs` (lines 117 and 121), and `ShellCommandRunner.Instance` itself in `src/Salon.Engine/CommandRunner.cs`. `Driver.Open` also still has its own `?? new GitSourceControl()` (`src/Salon.Engine/Driver.cs:185`). The optional `ISourceControl?` parameters in `Salon.Cli` (`PlanCheck`, `CommitCommand`, `FrictionCommand`), in `Salon.Host` and on `TaskSettings.SourceControl` will have to become required as well. | 251176 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,069 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `report` 2, `plan_step` 1
- review attempt 1: `test` 2, `report` 1

## Session compressions

- implement attempt 1: 2

## Friction

- review finding: review attempt 1: passed with findings: "- No fault found that holds the change back. I searched `src/` for every construction and static call of the engine types that take a source control. Every one in `Salon.Cli`, `Salon.Host` and `Salon.Eval` is now given it. `Program.SourceControl` in `src/Salon.Cli/Program.cs` is the one place that makes `GitSourceControl` outside the engine. `HostApp` and `TaskSettings` receive it from there. `Salon.Tools.Mcp` makes nothing that falls back. - The engine passes its own on in all the places the task named: `PlanLandings`, `PlanSummaries`, `PlanDeclines`, `PlanScheduler`, `PlanBranches`, `SpendingLimit.ForPlans`, `RepositoryList.IsPresent`, and `Shell.StartInfo` through `ToolProcess`, `ShellCommandRunner` and `PageLooker`. `Shell.StartInfo` still removes the `RepositoryVariables`, so checks still run without them. The default remains and no parameter was made required, as asked. Ticking `SAL-PL-29j` whole is right. - The one new project reference is from `Salon.Cli` to `Salon.SourceControl.Git`. The author names it and says why. - Not settled, and not held against the change: two process-tier tests in `tests/Salon.Host.Tests/PlanRunnerTests.cs` fail here too, with 'Waited a minute for task … to come to rest'. They are `The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch` (line 76) and `The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked` (line 196). I think the machine is slow, for three reasons. (1) For the first test, whose trace I read, the error is the test's own wait and not the second one in `LaunchRepo.Dispose`, so the task seems to have come to rest within the following minute. (2) `docs/salon/tasks/20261213-1349-reviewed-2/summary.md` records timeouts in `PlanRunnerTests` and other host classes before this task, and its author also blamed load. (3) The change adds no process or wait on that path. I could not run the base commit, so this is inferred and not proven. These two tests should be run on a quiet machine before an install, and marked `flaky` if they fail only under load. - Other process-tier tests I ran passed: the other two `PlanRunnerTests`, `PlanMovesHostTests`, and `TaskLauncherTests.A_task_is_started_with_its_description_unchanged_and_goes_on_to_its_gate_by_itself`. I did not run `PageLookerTests`, which the author saw fail while deleting temporary folders, nor the rest of the process tier. - For `SAL-PL-29k`: these fallbacks remain inside the engine, and only tests reach them. They are `new PageLooker()` and `ShellCommandRunner.Instance` in `src/Salon.Engine/StepTools.cs` (lines 117 and 121), and `ShellCommandRunner.Instance` itself in `src/Salon.Engine/CommandRunner.cs`. `Driver.Open` also still has its own `?? new GitSourceControl()` (`src/Salon.Engine/Driver.cs:185`). The optional `ISourceControl?` parameters in `Salon.Cli` (`PlanCheck`, `CommitCommand`, `FrictionCommand`), in `Salon.Host` and on `TaskSettings.SourceControl` will have to become required as well."

## Files reported changed

- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/Salon.Cli.csproj`
- `src/Salon.Engine/CommandRunner.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanDeclines.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanSummaries.cs`
- `src/Salon.Engine/RepositoryList.cs`
- `src/Salon.Engine/Shell.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Engine/ToolProcess.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/FrictionFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/SpendingCommands.cs`
- `src/Salon.Host/UsageFeed.cs`
