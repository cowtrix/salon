---
task: 20261223-1928-reviewed
address: SAL-TK-727
workflow: reviewed
steps: SAL-PL-66c.2
stopped: reviewed
started: 2026-12-23T08:28:14Z
ended: 2026-12-23T08:44:49Z
branch: sal/tk-727
base: bc4656054f5d138ebb1ec6eb05f8920e89c1a28e
tokens: 268819
by-model: claude-opus-5-5=60748, claude-sonnet-5-5=147323
budget: 0
---

# Task 20261223-1928-reviewed

## Task

> This part only adds tests. It finishes step SAL-PL-66c. The code is already merged (part c.1), so change no code unless a test shows a real fault. If you find one, fix it in `src/Salon.Engine/Driver.cs` and say so.
>
> What's already there:
> - **Merge checks:** `Driver.CheckPlanBranchAsync` (`src/Salon.Engine/Driver.cs`, around line 2585) calls `PlanBranches.Carried(Repo, log, false, config, names, commit, taskId, TaskRuns())` and runs only the checks that aren't carried.
> - **`TaskRuns()`** (around line 2677) builds the task's own runs from its `CheckResult`s. It skips a result with no `Commit` and a pass whose `Rerun` isn't null, and groups the rest by commit, the later result standing.
> - **`RunChecks`** now sets `CheckResult.Commit = head` for every result.
> - **`PlanBranchUnchecked`** (around line 2571) is read by `Driver.MergeAsync` (around line 765). It raises `Driving` only where the plan's branch still has checks to run.
>
> The tests go in `tests/Salon.Engine.Tests/PlanTaskCarryTests.cs`. Copy its fixtures, which part c.1 wrote: `Planned`, `Ignoring`, the `Plans` ignore list (the plan's document and `docs/salon/tasks/**`), `Start`, `LastOfBranch`, and `Builds` counting `checks.Table.CommandLines`. For a check that fails and then passes on its rerun, copy how `tests/Salon.Engine.Tests/CheckRerunTests.cs` and `CheckStepRerunTests.cs` script that through `checks.Table.AnswersOnce(...)`. For a loop back to an author, find how an existing driver test scripts a check failure that sends the task back to its author with a new commit (look in `CheckStepRerunTests.cs` and `ReviewFixTests.cs`), and copy that. Read `src/Salon.Engine.Tests/SimulatedTestRepo` and `TestEngine` for anything else you need.
>
> Add these tests, each counting the check commands that ran on the merge:
> 1. **The branch moved in `src/`.** After the task's check step passed and before the merge, commit a change to a `src/` file on the plan's branch. The merge runs the checks, and `Carried` is empty.
> 2. **A loop back to an author.** A check fails, the author changes a source file, and the check passes at the new head. If the results at the older commit could carry, they mustn't: the merge carries from the newest head only, or runs the check. Assert that no carry names the older commit, and that a check whose newest result failed runs.
> 3. **A pass on a rerun.** A check that passed unchanged on a rerun (`CheckResult.Rerun` not null, exit 0) isn't carried and runs on the merge.
> 4. **A skipped check carried by the branch.** The task's step skips a check (`CheckSkipped`), and an earlier `BranchChecked` on the plan's branch (from an earlier task or a taking in) passed it at an ancestor with only ignored paths changed since. That check is carried on the merge, and `CarriedCheck.Task` is null for it.
> 5. **`PlanBranchUnchecked` after a carried merge.** Show it through what reads it. For example, after a merge where every check was carried, `MergeAsync` (or the path that reads it) raises no `Driving` for more checks, and the plan's state has the merge commit in `Checked`.
>
> Done means: the five tests pass, `PlanTaskCarryTests` and `Salon.Engine.Tests` pass, and the change stays within `tests/**`, the plan's document and (only if a fault is found) `src/Salon.Engine/Driver.cs`. Run the test class while you work, then the project once. Not the whole suite.
>
> The part's line: Driver-level tests in `tests/Salon.Engine.Tests/`, with the check commands counted: where the branch moved in `src/` the checks run; where a loop back to an author changed a source file after the check passed the checks run; a check that passed unchanged on a rerun runs on the merge; a check skipped by the step is carried by the branch's earlier run; `PlanBranchUnchecked` is false after a carried merge, shown through what reads it.
>
> This is part SAL-PL-66c.2 of step SAL-PL-66c of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md. The step's line, as the user approved it: **Task merge carries instead of rerunning.** In `src/Salon.Engine/Driver.cs`, `RunChecks` sets `CheckResult.Commit` to the head for every result, and `CheckPlanBranchAsync` builds the task's results from its own log (a pass with `ExitCode` 0 and no `Rerun`, a failure with another exit code, at a commit; `CheckSkipped` and a result of a rerun give none), asks the rule that `SAL-PL-66b` defines which checks of the workflow are carried, and runs only the rest. Where every check is carried, it makes no worktree and runs nothing, and appends `BranchChecked` with `Passed` empty and `Carried` set. A run, a pause or an abort is handled as now. `src/Salon.Engine/PlanRechecks.cs` changes `Unpassed` so that a task's merge's carried checks are removed from a recheck. Tests in `tests/Salon.Engine.Tests/`, beside the tests of a task's merge into a plan's branch, with the check commands counted: a task whose check step passed and whose branch did not move merges and runs no check command, and its `BranchChecked` carries every check; where the branch moved in `src/`, the checks run; where a loop back to an author changed a source file after the check passed, the checks run; a check that passed unchanged on a rerun runs on the merge; a check skipped by the step runs on the merge unless the branch's earlier run carries it; `PlanBranchUnchecked` is false after a carried merge; the `plans` check, which has no `ignores`, runs.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the five tests to `tests/Salon.Engine.Tests/PlanTaskCarryTests.cs`, and they pass. `Salon.Engine.Tests` as a whole also passes (2701 tests, none failed). I found no fault, so I changed no code. I ticked `SAL-PL-66c.2`, which completes `SAL-PL-66c`.  1. **Branch moved in `src/`:** a probe at the start of the review step commits `src/elsewhere.txt` onto `tst/pl-1`. Both checks run on the merge: `BranchChecked.Carried` is empty and `Passed` is `build, test`. The build command ran twice, once for the task's step and once for the merge. 2. **Loop back to an author:** with the `reviewed` workflow, the build fails first and then passes at a newer commit. Every check is carried from the commit where it passed, none from the failing one, and `Passed` is empty. 3. **Pass on a rerun:** the `test` check times out once, then passes on its rerun. The task's own result for it has `Rerun` set, so it isn't carried. It runs on the merge, which makes three runs in all. `build` is carried. 4. **Skipped check carried by the branch:** I wrote a passing `BranchChecked` for `build` onto the plan's log at the branch tip before the task started. `build`'s ignores include `src/**`, so the task's step skips it. The merge carries it from that earlier commit with `Task` null, runs no build command, and `test` runs. 5. **`PlanBranchUnchecked` after a carried merge:** I held the merge by checking the plan's branch out, then released it with `MergeAsync`.    - **First `MergeAsync`:** it raises `Driving` once, because the merge's checks aren't recorded yet. No new check command runs, `Passed` is empty, and the merge commit is in `Checked`.    - **Second `MergeAsync`:** it raises no `Driving`, runs nothing, and leaves a single `BranchChecked`.  I did not write a test for a check whose newest result failed. A task can't reach its merge in that state, so the loop test shows only that carries come from the newer passing commit.  `CarriedCheck` names its commit `From`, not `Commit`.  I did not run the process tier or the rest of the solution's tests. | 115359 | eb861eb1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Loop-back test passes whatever the carry does   `A_check_that_failed_before_a_loop_back_to_its_author_is_carried_from_the_commit_it_passed_at` in `tests/Salon.Engine.Tests/PlanTaskCarryTests.cs` makes `build` fail once. The `reviewed` workflow's check step runs `build` before `test`, and `RunChecks` (`src/Salon.Engine/Driver.cs` around line 3110) stops at the first failure. So no check ever passes at the older commit: the only `CheckResult` there is `build`'s failure, and `test` never runs at it. That makes `Assert.All(made.Carried, c => Assert.Equal(passedAt, c.From))` hold even if the task's runs or the carry rule took an older commit's results. The task asked for exactly that to be shown: "If the results at the older commit could carry, they mustn't … Assert that no carry names the older commit". As written, the test has nothing at the older commit that could carry, so it can never fail. The fix: make the check that fails come after one that passes. For example, use `checks.Table.AnswersOnce(<test's command>, 1, "broke")`, so `build` passes at the older commit and again at the newer one. Then assert that `build`'s carry is `From` the newer head and none names the older commit, and keep the count of check commands. Rename the test to say what it then shows. | 77666 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the loop-back test the review sent back. All nine tests in `PlanTaskCarryTests` pass. I did not re-run all of `Salon.Engine.Tests` this attempt. It passed last attempt (2701 tests), before this edit, which touches one test. I changed no code under `src/`, found no fault, and left `SAL-PL-66c.2` ticked from last attempt.  **The fix:** - **What was wrong:** `build` failed first, and `RunChecks` stops at the first failure. So no check had passed at the older commit, and the test could not fail whatever the carry did. - **What it does now:** `test` fails once, and also fails when its named test is run alone, so the task loops back to its author. The test uses the same scripting as `CheckStepRerunTests`. `build` passes at both the older commit and the newest head. - **What it asserts:**   - The older and newest commits differ, and `build` passed at both.   - Every carry is `From` the newest head, and none names the older commit.   - `BranchChecked.Passed` is empty. The merge runs no check command, because both checks are carried. - **Name:** `After_a_loop_back_to_its_author_a_check_that_passed_at_the_older_commit_is_carried_only_from_the_newest_head`.  **The other four tests, unchanged:** 1. **Branch moved in `src/`:** both checks run on the merge, `Carried` is empty, and `build` ran twice. 2. **Pass on a rerun:** `test` has `Rerun` set, so it is not carried and runs on the merge. `build` is carried. 3. **Skipped check carried by the branch:** the merge carries `build` from an earlier `BranchChecked` with `Task` null and runs no build command. `test` runs. 4. **`PlanBranchUnchecked` after a carried merge:** the first `MergeAsync` raises `Driving` once and puts the merge commit in `Checked`. The second raises none and runs nothing.  **Gaps:** - There is no test for a check whose newest result failed. A task cannot reach its merge in that state. - I did not run the process tier. | 31964 | 995ac694 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: pass | 43830 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,951 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,951 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 27, `list_files` 1, `test` 3, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 6, `search_files` 3
- implement attempt 2: `search_files` 4, `read_file` 3, `test` 2
- review attempt 2: `read_file` 2, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."

## Files reported changed

- `tests/Salon.Engine.Tests/PlanTaskCarryTests.cs`
