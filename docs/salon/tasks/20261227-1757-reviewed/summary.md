---
task: 20261227-1757-reviewed
address: SAL-TK-1026
workflow: reviewed
steps: SAL-PL-92n
stopped: reviewed
started: 2026-12-27T06:57:06Z
ended: 2026-12-27T07:34:46Z
branch: sal/tk-1026
base: 46b723e5165d99f61bdfc8bcaec0b8cfa44286f4
tokens: 203338
by-model: claude-opus-5-6=51645, claude-sonnet-5-6=100048
budget: 0
---

# Task 20261227-1757-reviewed

## Task

> Salon writes a submodule's files into a worktree with `FillSubmodules`. Four places in `src/Salon.Engine` call it before a check runs. `A_check_reads_a_file_of_a_submodule` in `tests/Salon.Engine.Tests/SubmoduleTests.cs` holds the fill for a step's attempt. Write one test for each of the other three. If one of those calls were deleted, its test must fail.
>
> Where to start in `SubmoduleTests.cs`:
> - `A_check_reads_a_file_of_a_submodule` has the check to copy: the `findstr`/`grep` command, `WriteConfig`, `Commit`, `AddSubmodules`.
> - `A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand` has a plan on real git: the document, `PlanApprovals.Approve`, `PlanLog`, `TestEngine.Branches(...)`.
>
> The three places:
> 1. `Driver.CheckPlanBranchAsync` runs the plan's checks after a task of the plan is merged into the plan's branch. `Merged` in `tests/Salon.Engine.Tests/PlanCarryTests.cs` shows the set-up on the simulated repository: approve with `src/**`, then `StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] })`. The result is the `BranchChecked` event in the plan's log.
> 2. `PlanBranches.RunChecksAsync` runs the checks the plan's branch owes after it took in the repository's branch: a commit on main, `TakeIn(log)`, then `await CheckAsync(log)`. `TookIn` and the tests after it in `PlanCarryTests.cs` show the order. The result is again a `BranchChecked`.
> 3. `Driver.RunOnBaseAsync` runs a task's failed check once more on the task's base commit, and `SharedWithBaseAsync` above it compares the failures.
>
> For 1 and 2, assert that the check that reads the submodule is in `Passed` of the right `BranchChecked`, so that a check carried from an earlier run cannot satisfy the test. As `Carried` is used in `PlanCarryTests.cs`, a check is carried only where the configuration has `CheckIgnores` for it.
>
> For 3, a missing fill shows only through the comparison:
> - The base is run only where the failed check's output names a failure, so the check needs a reader. `tests/Salon.Engine.Tests/CheckBaseFailureTests.cs` shows `CheckReaders` with `DotnetTestReader.ReaderName`, and the output it reads (`Failing`).
> - The base run records no event of its own. Make a check that fails in the task because of what the task wrote, and passes on the base only if the submodule's file is there. Where the file is missing it must print the same named failure as in the task.
> - With the fill, the failure is the task's own. Without it, salon calls the failure the base's. `A_tasks_own_failure_is_not_excused` shows what to assert.
> - A report text committed to the test repository and printed by the command keeps the command short on Windows and on Linux.
>
> Prove each test: take out its one `FillSubmodules` call for a moment, see that test fail for that reason, and put the call back.
>
> These tests are in the `process` tier, which no check of this task runs. Run `SubmoduleTests` with the `test` tool and `everyTier` true. Say in your account what that run answered, and for each of the three tests what it said with its call taken out.
>
> The step's line, as the user approved it: **Tests for the other three fills.** The tests in `SubmoduleTests` run on real git and catch the removal of each fill that no test holds today: the fill of the worktree in which `Driver.cs` runs a plan's checks, the fill of the worktree in which `Driver.RunOnBaseAsync` runs a failed check at the base, and the fill in `PlanBranches.RunChecksAsync`. In each, a check reads a file of a submodule. The step changes no code outside the tests.
>
> This is step SAL-PL-92n of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I added the three tests to `tests/Salon.Engine.Tests/SubmoduleTests.cs`, and each one fails when its `FillSubmodules` call is removed. `SubmoduleTests`, run with `everyTier` true, answered **13 passed, 0 failed, 0 skipped**, both before the removals and again after the calls were put back.  \| Call removed \| Test \| What it said \| \|---\|---\|---\| \| `Driver.CheckPlanBranchAsync` \| `A_check_of_a_plans_branch_after_a_task_reads_a_file_of_a_submodule` \| `Assert.Contains()` failed: `"build"` not found, `Passed` was `[]` \| \| `PlanBranches.RunChecksAsync` \| `A_check_of_a_plans_branch_that_took_main_in_reads_a_file_of_a_submodule` \| `Assert.Contains()` failed: `"build"` not found, `Passed` was `[]` \| \| `Driver.RunOnBaseAsync` \| `A_check_run_on_the_base_reads_a_file_of_a_submodule` \| `Assert.DoesNotContain()` failed: found `"base"`, in "…very failure is the base's, at commit cf4…" \|  - **Third test's workflow:** it runs `reviewed`, not `direct`, because `direct` doesn't send work back after a failed check. My first run failed on that. - **Shared set-up:** I moved the build-reads-the-submodule set-up from `A_check_reads_a_file_of_a_submodule` into a helper, so the two plan tests use it too. - **Code outside the tests:** nothing has changed. The calls I removed for the proofs are restored. - **Checks:** these tests are in the `process` tier, so the task's `check` step won't run them. I didn't run the rest of the suite or a separate `build`.  I ticked `SAL-PL-92n` in the plan. | 100048 | 10adc090 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The grep forms of the three checks ran on no Linux   SubmoduleTests answered 13 passed, 0 failed, 0 skipped here, on Windows, so only the findstr commands ran. By reading, the grep command in A_check_run_on_the_base_reads_a_file_of_a_submodule does the same as the Windows one: it prints report.txt and exits 1 where either file is not as expected. To confirm, run on Linux: dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~SubmoduleTests". Expect 13 passed. | 103290 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5E01B9C828036F5D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,811 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 11, `test` 6, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 4, `test` 2

## Friction

- waited: 20 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: The grep forms of the three checks ran on no Linux   SubmoduleTests answered 13 passed, 0 failed, 0 skipped here, on Windows, so only the findstr commands ran. By reading, the grep command in A_check_run_on_the_base_reads_a_file_of_a_submodule does the same as the Windows one: it prints report.txt and exits 1 where either file is not as expected. To confirm, run on Linux: dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~SubmoduleTests". Expect 13 passed."

## Files reported changed

- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
