---
task: 20261223-1853-reviewed
address: SAL-TK-725
workflow: reviewed
steps: SAL-PL-66b
stopped: reviewed
started: 2026-12-23T07:53:44Z
ended: 2026-12-23T08:07:51Z
branch: sal/tk-725
base: b7f223c28d1e029baedd3d3e1cf01378e6e3bd09
tokens: 251167
by-model: claude-opus-5-5=78058, claude-sonnet-5-5=95051
budget: 0
---

# Task 20261223-1853-reviewed

## Task

> Extend the carry rule of SAL-PL-10 in two ways. (1) A task's own check results can be a carry's source. (2) A landing can carry a check that isn't `landing: true` from the branch's own runs. This step changes the rule and its tests only. The driver doesn't call the new entry yet: step SAL-PL-66c does that, and it also sets `CheckResult.Commit` for every result. So build task results by hand in your tests. Don't change `Driver.cs`.
>
> Settled (from the plan, don't revisit):
> - There is one rule. A check is carried to a commit when the newest commit behind it, by ancestry, where a source says how the check stood, passed it, and every path changed since, less `BearingOnChecks` (the catalogue), matches the check's `ignores`. Add no same-tree or fast-forward rule. A check with no `ignores` always runs.
> - A task's sources are only that task's own results, each as (commit, passed names, failed name). Which results count (a pass with no rerun, a failure, never a skip) is decided by the caller in step c. Here the input is just a list of runs with a task id.
> - Of two commits where results stand, the newer decides. At one commit, the later run stands (keep the existing `stood` logic).
> - A carry from a task run sets `CarriedCheck.Task` to the task id. That property was added by SAL-PL-66a in `src/Salon.Core/PlanRun.cs`. A carry from the plan's own runs leaves `Task` null.
> - For a landing, `RunOf` also reads `BranchChecked` and the branch's `BranchRechecked` (`Of != ForLanding`), but only for names in `config.OrdinaryChecks` (`src/Salon.Core/SalonConfig.cs:77`). A `landing: true` check (`LandingOnly`) is read from landing runs only.
>
> Starting files:
> - `src/Salon.Engine/PlanCarry.cs`: `Carried(PlanLog log, bool landing, SalonConfig config, IReadOnlyList<string> checks, string commit)`, `RunOf` and `CheckRun`. This is the whole rule today. `CheckRun` has no name filter, so for a landing, a branch run must count only for ordinary checks. You could give `CheckRun` an optional task id, filter by name per check, or do something similar.
> - `src/Salon.Engine/PlanBranches.cs:372-376`: `RunAsync` calls `Carried(...)`. Adjust that call to the new signature. A plan's own runs pass no task results.
> - `src/Salon.Engine/Driver.cs`, about line 3115: read it to see that the driver holds an `IRepository` (`Repo`) and calls the static `PlanBranches.BearingOnChecks`. The driver has no `PlanBranches` instance. So the one entry step c will call should be reachable from the driver: for example an `internal static` method taking the `IRepository`, the plan's log, the config, the check names, the target commit and the task's runs with its id. `RunAsync` then uses the same method. Make that entry the single place the rule lives.
>
> Tests: `tests/Salon.Engine.Tests/PlanCarryTests.cs`. Copy its fixtures: `Merged`, `TookIn`, `MoveMain`, `Runner`, `Checks`, `Ignoring`, `Tip`, `Log`, `LastOfLanding`, and the `SimulatedTestRepo`. For the task-run cases, call the new entry directly with hand-made runs. `InternalsVisibleTo` covers `Salon.Engine.Tests`. Add the cases the step's line lists:
> - A task result at the head carries to a merge whose only change is the plan's document.
> - It doesn't carry when the branch moved in a `src/` path.
> - It carries when the branch moved only in ignored paths.
> - An older pass doesn't carry past a newer failure.
> - A check with no `ignores` runs.
> - A landing carries an ordinary check from the branch's passed run at the same commit.
> - A `landing: true` check isn't carried from a branch run.
> - A change to `docs/salon/salon.json` between the source and the landing makes the check run. Use a config whose `ignores` don't cover that file.
> - A failed branch run is no source for a landing.
> - Assert `Task` on the task carries and null on the others.
>
> Existing test to change: `A_pass_of_the_branchs_checks_is_not_carried_to_a_landing` (line 207) asserts the old behaviour. Under the new rule, `build` is carried from the branch's passed run and `process` (`LandingOnly`) still runs. Rewrite that test to that effect, and keep the other existing tests passing.
>
> Done means: the new and changed tests pass, `Salon.Engine.Tests` passes, and the change stays within `src/Salon.Engine/PlanCarry.cs`, `src/Salon.Engine/PlanBranches.cs`, `tests/**` and the plan's document. Run `Salon.Engine.Tests` filtered to `PlanCarryTests` while you work, then the project once. Not the whole suite.
>
> The step's line, as the user approved it: **Carry rule reads task results.** In `src/Salon.Engine/PlanCarry.cs`, `PlanBranches.Carried` takes, besides the log, a list of the task's own results as runs (commit, passed, failed) with the task's id, and puts them with the log's runs before it picks the newest commit behind the target. A carry from such a run sets `CarriedCheck.Task`. For a landing, `RunOf` also reads the branch's `BranchChecked` and `BranchRechecked` runs, but only for names in `config.OrdinaryChecks`. `PlanBranches.cs` changes where `RunAsync` calls `Carried`. The rule's sources are one method that `Driver.CheckPlanBranchAsync`, changed in `SAL-PL-66c`, calls with the task's results. Tests in `tests/Salon.Engine.Tests/PlanCarryTests.cs`, on the simulated repository: a task result at the head carries to a merge whose only change is the plan's document; the same result does not carry where the branch moved in a `src/` path; it carries where the branch moved only in ignored paths; a result at an older commit does not carry past a failed result at a newer one; a check with no `ignores` runs; a landing carries a check from the branch's passed run at the same commit; a `landing: true` check is not carried from a branch run; a change to `docs/salon/salon.json` between the source and the landing makes the check run; a failed branch run is not a source.
>
> This is step SAL-PL-66b of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The carry rule now reads a task's own check results, and a landing also reads the branch's runs for ordinary checks. `Salon.Engine.Tests` passes (2692 tests, run with the first-tier filter). I didn't run the process tier or the whole suite.  - **Entry:** `PlanBranches.Carried` in `src/Salon.Engine/PlanCarry.cs` is now one `internal static` method. It takes the `IRepository`, the plan's log, `landing`, the config, the check names, the target commit, an optional task id and the task's runs. `RunAsync` in `PlanBranches.cs` calls it with no task runs. `Driver.cs` is untouched. - **Run type:** The runs are passed as `PlanBranches.CheckRun(Commit, Passed, Failed)`, now `internal`. It gained `TaskId` and `OfBranch`, both set by the rule. Step SAL-PL-66c can build these from the task's results. - **Task carries:** A carry from a task run sets `CarriedCheck.Task` to the task id. A carry from the plan's own runs leaves it null. - **Landing carries:** A landing also reads `BranchChecked` and the branch's `BranchRechecked` runs. It reads them only for names in `config.OrdinaryChecks`, so a `landing: true` check is read from landing runs alone. - **Tests:** I added all the cases in the step's line to `tests/Salon.Engine.Tests/PlanCarryTests.cs`. They call the entry directly with hand-made task runs. `A_pass_of_the_branchs_checks_is_not_carried_to_a_landing` is rewritten as `A_pass_of_the_branchs_checks_is_carried_to_a_landing_but_a_check_for_landings_only_runs`. It now expects `build` carried from the branch's pass and `process` run. - **Two existing tests changed:** `A_pass_on_a_commit_that_is_not_an_ancestor_is_not_carried` and `Nothing_is_carried_from_a_run_that_was_stopped` expected `build` to run on a landing. The branch's pass now carries it. I changed their configs so only `process` ignores paths, which keeps what each test checks. - **Failed runs:** A failed branch run isn't a source, and it also blocks an older pass from carrying past it. This is the same rule as for a task failure. The test for it has a failed run at a newer commit than the pass. - **Plan:** I ticked `SAL-PL-66b`. I added no package or project reference. | 58785 | 1bb6999c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Newer-failure task test passes without the failure   `A_task_pass_at_an_older_commit_is_not_carried_past_a_task_failure_at_a_newer_one` (tests/Salon.Engine.Tests/PlanCarryTests.cs) moves the branch in `Read` (`other.txt`) between `older` and `newer`. `Notes` doesn't ignore `other.txt`, so the pass at `older` couldn't carry even with no failure at `newer`. The test would pass if the rule took the older pass and ignored the newer failure. Move the branch only in ignored paths between `older` and `newer`, for example `MoveMain(repo, Ignored)`, then `newer`, then `MoveMain(repo, "notes/b.md")`. Then only the failure at `newer` stops the carry. Also check it the other way: without the failed run, the same setup carries `build` with `Task` set. - to fix: Failed-branch-run test passes without the failure   `A_failed_branch_run_is_no_source_for_a_landing` puts the failed `BranchChecked` at a commit after `TookIn(repo, Read)`. The merge's passed run is behind it, and `other.txt` changed since that pass, so the pass can't carry anyway. The test would pass if a failed branch run counted as a pass, and it also passes under the old rule, which read no branch run for a landing. Put the failure at a commit that only ignored paths separate from the merge's pass. For example: `var failed = TookIn(repo, Ignored)`, record `Failed = "build"` there, and take the landing at `failed` or after a further ignored change. Then only the failure stops the carry. Optionally, have it fail at the target itself, so the test shows that a failure is never a source. - follow-up: salon.json landing test would pass under the old rule   `A_change_to_the_repositorys_config_between_the_pass_and_the_landing_has_the_check_run` asserts an empty carry. That also holds where a landing reads no branch run at all, which was the old behaviour. It does fail if `BearingOnChecks` ever dropped `docs/salon/salon.json`, so it guards that part. Pairing it with a carry at the same setup minus the salon.json change would show that the empty carry comes from the salon.json change. | 95392 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The carry rule now reads a task's own check results, and a landing also reads the branch's runs for ordinary checks. This attempt only changed three tests. The `PlanCarryTests` selection passes (23 tests). I didn't re-run the whole `Salon.Engine.Tests` project this attempt, and I ran no process tier or full suite.  **What the rule does** - **Entry point:** `PlanBranches.Carried` in `src/Salon.Engine/PlanCarry.cs` is one `internal static` method. It takes the `IRepository`, the plan's log, `landing`, the config, the check names, the target commit, an optional task id and the task's runs. - **Plan runs:** `RunAsync` in `PlanBranches.cs` calls it with no task runs. `Driver.cs` is untouched. - **Run type for step SAL-PL-66c:** The runs are passed as `PlanBranches.CheckRun(Commit, Passed, Failed)`, now `internal`. - **Task carries:** A carry from a task run sets `CarriedCheck.Task` to the task id. A carry from the plan's own runs leaves it null. - **Landings:** A landing also reads `BranchChecked` and the branch's `BranchRechecked` runs, only for names in `config.OrdinaryChecks`. A `landing: true` check is read from landing runs alone. - **Failures:** A failed run, branch or task, is no source. It also stops an older pass from carrying past it.  **Tests changed this attempt** (the review's three findings) - **Task pass past a newer failure:** The branch now moves only in ignored paths between the older pass and the newer run. With a pass at the newer commit, `build` carries from there with `Task` set. With a failure there instead, nothing carries. - **Failed branch run:** A passed branch run carries `build` first, with only ignored changes since. After a failed run at a commit in between, nothing carries. - **`salon.json` change:** The same setup with an ignored-path change carries `build`. After a `docs/salon/salon.json` change, nothing carries.  **Tests from the first attempt:** They cover every case in the step's line. `A_pass_of_the_branchs_checks_is_not_carried_to_a_landing` is rewritten to expect `build` carried and `process` run. In `A_pass_on_a_commit_that_is_not_an_ancestor_is_not_carried` and `Nothing_is_carried_from_a_run_that_was_stopped`, only `process` now ignores paths. A branch pass would otherwise carry `build` there.  I ticked `SAL-PL-66b` in the plan and added no package or project reference. | 36266 | d7ac0da0 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Non-ancestor test now checks only the landing check   `A_pass_on_a_commit_that_is_not_an_ancestor_is_not_carried` now ignores paths for `process` only. Under the new rule, a branch pass would carry `build`, so the author removed its ignores. The non-ancestor case is still covered, but only through `process`. That is enough for this step. No change is needed. | 60724 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,942 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,942 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 2, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 3
- implement attempt 2: `search_files` 1, `read_file` 1, `test` 1
- review attempt 2: `read_file` 2, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- follow-up: Non-ancestor test now checks only the landing check   `A_pass_on_a_commit_that_is_not_an_ancestor_is_not_carried` now ignores paths for `process` only. Under the new rule, a branch pass would carry `build`, so the author removed its ignores. The non-ancestor case is still covered, but only through `process`. That is enough for this step. No change is needed."

## Files reported changed

- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanCarry.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
