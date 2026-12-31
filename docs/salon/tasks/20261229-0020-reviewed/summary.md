---
task: 20261229-0020-reviewed
address: SAL-TK-1114
workflow: reviewed
steps: SAL-PL-104a
stopped: reviewed
started: 2026-12-28T13:20:02Z
ended: 2026-12-28T13:46:31Z
branch: sal/tk-1114
base: 6c756217fd88ed096bed5e6f42073de6b698684b
tokens: 414288
by-model: claude-opus-5-6=123566, claude-sonnet-5-6=167156
budget: 0
---

# Task 20261229-0020-reviewed

## Task

> Why: a merge that carries every check writes a `BranchChecked` with nothing in `Passed`, and `Carried` never reads the record's own `Carried` list. The next merge, taking in or landing therefore finds no pass and runs everything again.
>
> **Start here**
> - `src/Salon.Engine/PlanCarry.cs`: `Carried`, `RunOf`, `Advised` and the `CheckRun` record. This is the one place the rule lives. Keep it there, and keep its summary comment true.
> - `src/Salon.Core/PlanRun.cs`, to read: `CarriedCheck` (`From`, `Task`), `BranchChecked`, `LandingChecked`, `BranchRechecked`, `CheckPassedUnchanged`, and `AdvisedCheck.Rerun`.
> - `src/Salon.Engine/PlanBranches.cs`, `RunChecksAsync`, and `src/Salon.Engine/Driver.cs`, `CheckPlanBranchAsync`, to read: both append `CheckPassedUnchanged` when the rerun passes, before the run's own result, and still list the check among `Passed`. An advisory check that passed on a rerun is in `Advised`, with its `Rerun` set.
> - `Driver.TaskRuns`, to read: it already leaves out a task's pass that needed a rerun. That stays as it is.
> - `src/Salon.Engine/PlanKept.cs`, `Resumed`, to read: a run gone on with after a cut or a pause keeps earlier passes and names them in `Kept`.
>
> **Points that are easy to get wrong**
> - A carried entry speaks for the commit `From`, not for the commit of the record that holds it. It only fills in where no run that is read says how the check stood at `From`. It never replaces such a run, whichever comes first in the log.
> - A failure at the record's own commit (for example `recheck --all` at a commit that had carried the check) is newer by ancestry than `From`, so the existing walk to the newest commit ends the carry. Keep that walk.
> - A landing reads the branch's records for the ordinary checks only (`OfBranch`). The same limit holds for the carried entries of those records. A merge and a taking in read no `LandingChecked`, so they read none of its carried entries.
> - `CarriedCheck.Task` must survive a second carry: today `from` takes the task from the run, and a run of the plan's log has none.
> - A pass that needed a rerun still stands at its own commit: a landing on the very commit where the branch's run passed the check on a rerun carries it from there, as today. It is only no source for a different commit. That landing then records a carried entry whose `From` is the rerun's commit, and that entry must not become a source for another commit either.
> - Such a pass is still how the check stood at its commit, so an older clean pass is not reached past it: the check runs.
> - `CheckPassedUnchanged` names a commit and a check, not a run. A later run that passes the check at that commit with no rerun makes it a source again. A later result that only kept the pass (`Kept`) is no such run. Where the log does not tell which run a rerun belongs to, have the check run.
>
> **Tests to copy**
> - `tests/Salon.Engine.Tests/PlanCarryTests.cs`, where the new tests go: `A_check_carried_twice_is_carried_from_the_commit_it_ran_at_with_every_path_changed_since_counted` for the shape, `Checks()` with `checks.Table.CommandLines` for counting commands, `Carry` and `Ran` for the rule alone.
> - `tests/Salon.Engine.Tests/PlanTaskCarryTests.cs`, `A_merge_that_only_ticks_the_plan_carries_what_the_tasks_check_step_passed_and_runs_no_check_command`: a real merge that carries from the task's check step. It works because its `ignores` cover `docs/salon/plans/**` and `docs/salon/tasks/**`. The configurations of `PlanCarryTests` ignore only `notes/**`, so there every merge runs its checks. A landing in `PlanCarryTests` also runs `process`, which is for landings only and which no merge passes: for the test that a landing runs nothing, use a landing list of ordinary checks.
> - `tests/Salon.Engine.Tests/CheckRerunTests.cs`, `A_faulted_check_after_taking_in_is_run_once_more` and its `Faulting`: a check of the plan's branch that passes on a rerun.
>
> Besides the cases in the step's line, cover: the second carry names the first task; a carried entry does not hide a failure recorded at its source commit; and a landing's carry of a rerun's pass at the same commit is no source for the next commit.
>
> **Documents**
> - `docs/salon/manual/workflows.md`, "A check's ignores": the list of which runs say how a check stood, and the sentences on a pass that needed a rerun, which today speak of a task's check step only.
> - `docs/salon/concepts/SAL-CN-10-gate.md`: the sentence "the merge's checks are carried by the rule of a check's `ignores` and may run none, and a landing carries from the branch's runs for the checks that are not `landing: true`".
>
> **Not part of this step**: skipping a check for a plan that changed only documents, and sharing passes between two runs at one commit. Later steps of the plan do both.
>
> The step's line, as the user approved it: **A recorded carry counts as a pass.** `Carried` in `src/Salon.Engine/PlanCarry.cs` reads the carried checks that a `BranchChecked` record holds, and for a landing those that a `LandingChecked` record holds. Each is a pass of that check at the commit `CarriedCheck.From`, by the task `CarriedCheck.Task`. Changed paths are therefore compared from the commit where the check really ran, and a later carry names that commit and task. A carried entry is no run, so a carried entry never replaces what a run at the source commit said. A failure recorded at the source commit or at a later one, a `recheck --all` failure included, still ends the carry. Which records a merge, a taking in and a landing read stays as today. A pass that a run of the plan's branch got only on a rerun, as `CheckPassedUnchanged` records, is no longer a source for another commit, and a later run that passes the check there without a rerun is a source. Tests in `tests/Salon.Engine.Tests/PlanCarryTests.cs` count the check commands. A landing on a commit whose merge carried checks from the task's check step runs none of those checks. A merge of documents after a code task's merge runs none. A failure recorded after a carry, a code path changed since the source commit, or a pass that needed a rerun at the source commit has the check run. The step updates "A check's ignores" in `docs/salon/manual/workflows.md` and the rule in `docs/salon/concepts/SAL-CN-10-gate.md`.
>
> This is step SAL-PL-104a of the plan in docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-104a` is built and ticked: a check that a recorded run carried now counts as a pass, so the next merge, taking in or landing need not run it again. The build passes, and the plan carry, task carry, rerun, recheck and nearby plan tests of the first tier pass.  **What changed** - **Carried entries:** `Carried` in `src/Salon.Engine/PlanCarry.cs` reads them from `BranchChecked` records, and for a landing from `LandingChecked` records too. Each is a pass at its `From` commit by its task, and it never replaces what a run at that commit said. - **Reruns:** a pass that needed a rerun is carried only to its own commit, until a later clean run of the check there. The log doesn't say which run a rerun belongs to. So a later result counts as clean only if a run of the same kind was recorded after the rerun with that check still to pass. Otherwise the check runs. - **Tests and documents:** the new tests are in `PlanCarryTests.cs`. I updated "A check's ignores" in `docs/salon/manual/workflows.md` and the rule in `docs/salon/concepts/SAL-CN-10-gate.md`. All four files are ones the plan lists.  **One choice to check:** a rerun recorded by any run on the plan's branch, a landing's included, also stops a merge or taking in from carrying that commit's pass to another commit. This errs towards running the check.  **Not verified** - I didn't run the new tests against the old code to see them fail. - I didn't run the whole first tier; the `check` step does that. - I ran no process-tier tests, as nothing that starts git, salon or a server changed. | 167156 | 6781fdfd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Manual names a task for every carried entry   docs/salon/manual/workflows.md, "A check's ignores": "Each such entry is a pass at the commit it was carried from, by the task whose check step passed it there". An entry carried from a run of the plan's branch names no task (`CarriedCheck.Task` is null there, and the code keeps it null over a second carry). "by the task whose check step passed it there, where one did" would be exact. The behaviour is right; only the sentence is too wide. - follow-up: A landing's run bears on a merge through the rerun mark   src/Salon.Engine/PlanCarry.cs, `OnRerunOnly` reads the whole log whatever `landing` is. So a rerun recorded in a landing's full recheck stops a merge or a taking in from carrying the branch's clean pass at that commit, and a later clean run of a landing's checks there lets a merge carry a branch pass that had needed a rerun. Both are sound: the first only runs the check, and in the second the check did pass there without a rerun. The author named the first half in the result. The manual still says without qualification that "A landing's run is read by no merge"; a clause there on reruns would spare the next reader the question. | 247132 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,555 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 13, `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 10, `test` 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- follow-up: Manual names a task for every carried entry   docs/salon/manual/workflows.md, "A check's ignores": "Each such entry is a pass at the commit it was carried from, by the task whose check step passed it there". An entry carried from a run of the plan's branch names no task (`CarriedCheck.Task` is null there, and the code keeps it null over a second carry). "by the task whose check step passed it there, where one did" would be exact. The behaviour is right; only the sentence is too wide. - follow-up: A landing's run bears on a merge through the rerun mark   src/Salon.Engine/PlanCarry.cs, `OnRerunOnly` reads the whole log whatever `landing` is. So a rerun recorded in a landing's full recheck stops a merge or a taking in from carrying the branch's clean pass at that commit, and a later clean run of a landing's checks there lets a merge carry a branch pass that had needed a rerun. Both are sound: the first only runs the check, and in the second the check did pass there without a rerun. The author named the first half in the result. The manual still says without qualification that "A landing's run is read by no merge"; a clause there on reruns would spare the next reader the question."

Said by agents, in their own words:

- implement attempt 1:
  > In engine tests, SimulatedChecks answers PassingTest itself, so it is never in Table.CommandLines and Table.Holds cannot hold it. A new test waiting for that line spun until the 10-minute limit stopped the test call, which named no hanging test. A summary line on SimulatedChecks saying so, or recording that command in the table too, would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/PlanCarry.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
