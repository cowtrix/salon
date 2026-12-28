---
task: 20261228-1058-assembled
address: SAL-TK-1073
workflow: assembled
stopped: gate
started: 2026-12-27T23:58:04Z
ended: 2026-12-28T01:14:02Z
branch: sal/tk-1073
base: d377995b22ec08bd2e54507db67292eb3b0c4bf1
tokens: 481803
by-model: claude-opus-5-6=118949, claude-sonnet-5-6=243905
budget: 0
---

# Task 20261228-1058-assembled

## Task

> A task of an approved plan must run all of the repository's ordinary checks, not only `build` and `test`.
>
> The report came from project-nova on 2026-12-27, at the person's request. As reported, and not checked here: its `salon.json` has checks beyond `build` and `test`, such as `web-test` and `web-tours`. A plan step wrote a browser tour that was to pass in `web-tours`; the step's task never ran that check, was merged and was ticked. The tour then failed on the plan's branch, where no author is sent back to mend it.
>
> Everything below about the code was read on `main` at acb629c4, not run. Line numbers may have moved.
>
> ## The cause
>
> - `PlanScheduler.Workflow` in `src/Salon.Engine/PlanScheduler.cs` (42) is the built-in `reviewed`. Every step, part and conflict mend the server starts runs under it, and so does a mend a plan's owner asks for (`src/Salon.Engine/OwnerNews.cs`, 510).
> - The check step in `src/Salon.Engine/Templates/reviewed.json` names `build` and `test`. No setting or step mark changes that, and a repository's file cannot take a built-in's name.
> - After the task merges, `CheckPlanBranchAsync` in `src/Salon.Engine/Driver.cs` (2743) runs the checks the task's workflow names, so the others are missed there too. They first run at a taking in or a landing.
> - `SalonConfig.OrdinaryChecks` in `src/Salon.Core/SalonConfig.cs` (97) is already documented as "The names of the checks a task runs, and a plan's branch after a merge". Assembled workflows follow it (`src/Salon.Core/Assembly.cs`, 59). The built-in ones do not.
>
> ## Settled
>
> - When a task of an approved plan starts under a built-in workflow whose check step names `build` and `test`, that step is given `config.OrdinaryChecks` in their place. This covers steps, parts and both kinds of mend, whether the server or a person starts the task.
> - The checks are fixed when the task starts, in the workflow the task records. A task already started keeps the checks it has.
> - A check marked `landing: true` still runs only at a landing. A check whose `ignores` match every changed path is still skipped, as `RunChecks` in `Driver.cs` (3287) does today.
> - A failure of any of these checks goes through the loop back to the author that `reviewed` has.
> - The checks after the merge, and a recheck of them (`src/Salon.Engine/PlanRechecks.cs`, 172 to 204), follow the recorded workflow and so take in the same checks.
> - Unchanged: a workflow file of the repository named with `salon task <file> --steps`, which keeps its own checks; a task of no approved plan, including one with `--builds`; assembled workflows; the `plan`, `docs` and `specialist` workflows; the workflow's id, which `src/Salon.Core/PlanBudget.cs` (68) uses to find past costs.
> - Where the repository has no ordinary checks, the start is refused as it is now.
> - No new setting and no new step mark.
>
> ## Where to start
>
> `StartAsync` in `Driver.cs` (278 to 344) binds the workflow, holds it to the rules with `ConfigLoader.RequireAtStart` (`src/Salon.Engine/Setup.cs`, 114) and then drops the last user's gate for a plan's task. The checks must be filled in before `RequireAtStart`, so that the rules see what will run. Look also for code that compares a task's recorded workflow with the built-in of the same name (`Setup.cs`, from 204, and `DelegatedAuthority.Refusals`), so that the filled-in checks are not taken for a changed workflow.
>
> ## Tests
>
> Copy from `PlanTaskTests`, `PlanTaskCarryTests`, `PlanConflictTests` and `PlanRecheckTests` in `tests/Salon.Engine.Tests`. They are to catch:
>
> - a plan step that merges though a third ordinary check fails, or whose failure does not go back to the author;
> - a third check that does not run on the plan's branch after the merge where nothing lets it be carried;
> - a mend that runs only `build` and `test`;
> - a `landing: true` check that runs in a step's task;
> - a third check that runs though its `ignores` match every changed path;
> - a task of no plan, or a step started with the repository's own workflow file, whose checks change.
>
> ## Documents
>
> - `docs/salon/manual/workflows.md`: under "Workflows", which checks a built-in workflow runs in a plan's task; under "A check's ignores", that a slow check with no `ignores` now runs for every step.
> - `docs/salon/concepts/SAL-CN-8-plan-step.md`: where it says what a step's task runs. Correct `SAL-CN-9-plan-branch.md` only where it is no longer true.
>
> ## Outside this task
>
> A setting or step mark that names a workflow, refusing to tick a step because of a check its text names, and how much of a failed check's output is kept.
>
> It is done when the tests above pass and the documents agree. Say in the account what a repository with slow checks will notice.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A task of an approved plan under `direct`, `light` or `reviewed` now runs every ordinary check in place of `build` and `test`. The new and affected tests pass; I did not run the full suite.  **What changed** - **The rule:** `Templates.WithOrdinaryChecks` in `Setup.cs` fills in the checks, and `StartAsync` in `Driver.cs` applies it to plan tasks before the start rules are checked. That covers steps, parts and mends. - **After the merge:** the checks are fixed in the workflow the task records, so the plan's branch and rechecks use the same ones. - **Unchanged:** tasks of no plan and the repository's own workflow files run the checks they name. A repository with no ordinary checks is still refused. - **Documents:** `workflows.md` and `SAL-CN-8` now say this. `SAL-CN-9` was still true, so I left it. - **Tests:** they are in the new file `PlanTaskChecksTests.cs`. I added no package or project references.  **What a repository with slow checks will notice** - Plan-step and mend tasks take longer, because every check not marked `landing: true` now runs in the task. - A check is skipped only when its `ignores` cover every changed path. - It runs again on the plan's branch after the merge unless its result can be carried, and again each time work goes back to the author. - Checks may also wait longer for the machine's memory and processors. - To limit this, give a slow check `ignores`, or mark it `landing: true` and name it in `landing`.  This repository behaves as before: its only extra check, `process`, is for landings only.  **Not verified** - I ran the related test classes by name with the project's filter, so no `process`, `slow`, `live` or `flaky` tests ran. The `check` step runs the rest of the filtered suite. - I did not check project-nova's report or its `salon.json`.  **Worth a follow-up:** a step's author is given only `build`, `test` and `report`, so may be unable to run a check like `web-tours` before the check step does. It can now send the work back, and `reviewed` allows only a limited number of returns. | 198984 | bbfdbb79 |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Engine.Tests.PlanChecksKeptTests.A_run_cut_short_goes…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A task of an approved plan under `direct`, `light` or `reviewed` now runs every ordinary check in place of `build` and `test`. The last check run's two failures are fixed.  **What changed** - **The rule:** `Templates.WithOrdinaryChecks` in `src/Salon.Engine/Setup.cs` fills in the checks. `StartAsync` in `Driver.cs` applies it to plan tasks before the start rules are checked, so it covers steps, parts and mends. - **After the merge:** the checks are fixed in the workflow the task records, so the plan's branch and rechecks use the same ones. - **Unchanged:** tasks of no plan and the repository's own workflow files run the checks they name. A repository with no ordinary checks is still refused. - **Documents:** `workflows.md` and `SAL-CN-8` say this. `SAL-CN-9` was still true, so I left it. - **Tests:** the new ones are in `PlanTaskChecksTests.cs`. I added no package or project references.  **The failed check** Both failures were the same case in `PlanChecksKeptTests`. It expected a task's merge to run only two checks, but it now runs all three, including `lint`. The test was out of date, not the code. I updated its expected checks, so the interrupted run is now cut off at `lint` in all three situations.  **What a repository with slow checks will notice** - Plan-step and mend tasks take longer, because every check not marked `landing: true` now runs in the task. - A check is skipped only when its `ignores` cover every changed path, so a slow check with no `ignores` runs for every step. - It runs again each time work goes back to the author. It also runs on the plan's branch after the merge, unless its result can be carried over. - Checks may also wait longer for the machine's memory and processors. - To limit this, give a slow check `ignores`, or mark it `landing: true` and name it in `landing`.  This repository behaves as before, because its only extra check, `process`, runs at landings only.  **Not verified** - I ran 235 tests in the related classes, and all passed. I did not rerun the whole filtered suite after fixing the test; the `check` step does that. - No `process`, `slow`, `live` or `flaky` tests ran. - I did not check project-nova's report or its `salon.json`.  **Worth a follow-up:** a step's author is given only `build`, `test` and `report`, so may be unable to run a check like `web-tours` before the check step does. A failure now comes back to the author, but `reviewed` allows only a limited number of returns. | 44921 | d1f4b05f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A step's author cannot run the third check itself   The `build` and `test` tools are the only checks an author is offered (`src/Salon.Engine/StepTools.cs`, 1420). A plan step that writes a tour for `web-tours` first learns that it fails from the check step, and `reviewed` sends it back at most twice before the task escalates. The implementer named this too. It is worth its own task: let an author run any check that its workflow's check step names. - follow-up: `running` is now the same in every row of a theory   In `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs`, `A_run_cut_short_goes_on_from_the_check_that_was_running` now has `"lint"` as `running` in all six rows, since a task's merge runs all three checks. The parameter can go and `Lint` be used in its place. The test itself still holds what it says. - unverified: The case reported from project-nova was not replayed   The rule was tested here with a made-up third check on the simulated repository. project-nova's `salon.json` was not seen. To confirm it, install this build, start a new step of an approved plan there and open the task's `workflow.json`: its check step should name every check of `salon.json` that is not `landing: true`, `web-test` and `web-tours` among them, and the plan's log should show the same checks passed or carried after the merge. A task started before the install keeps `build` and `test`. | 237898 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Engine.Tests.PlanChecksKeptTests.A_run_cut_short_goes…` and 1 more. It was run twice: Salon.Engine.Tests.PlanChecksKeptTests.A_run_cut_short_goes_on_from_the_check_that_was_running alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,356 tests passed

## Tool calls

- implement attempt 1: `search_files` 25, `read_file` 32, `list_files` 1, `build` 3, `test` 2, 1 refused
- implement attempt 2: `read_file` 2, `search_files` 2, `list_files` 1, `build` 1, `test` 3
- review attempt 1: `read_file` 26, `search_files` 17, `build` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 50 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A step's author cannot run the third check itself   The `build` and `test` tools are the only checks an author is offered (`src/Salon.Engine/StepTools.cs`, 1420). A plan step that writes a tour for `web-tours` first learns that it fails from the check step, and `reviewed` sends it back at most twice before the task escalates. The implementer named this too. It is worth its own task: let an author run any check that its workflow's check step names. - follow-up: `running` is now the same in every row of a theory   In `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs`, `A_run_cut_short_goes_on_from_the_check_that_was_running` now has `"lint"` as `running` in all six rows, since a task's merge runs all three checks. The parameter can go and `Lint` be used in its place. The test itself still holds what it says. - unverified: The case reported from project-nova was not replayed   The rule was tested here with a made-up third check on the simulated repository. project-nova's `salon.json` was not seen. To confirm it, install this build, start a new step of an approved plan there and open the task's `workflow.json`: its check step should name every check of `salon.json` that is not `landing: true`, `web-test` and `web-tours` among them, and the plan's log should show the same checks passed or carried after the merge. A task started before the install keeps `build` and `test`."

## Files reported changed

- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Setup.cs`
- `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskChecksTests.cs`
