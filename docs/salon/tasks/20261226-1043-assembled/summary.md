---
task: 20261226-1043-assembled
address: SAL-TK-911
workflow: assembled
stopped: gate
started: 2026-12-25T23:43:25Z
ended: 2026-12-26T00:16:04Z
branch: sal/tk-911
base: 8856c8479a1b61696dcbd5b1d54930ffb85d64fc
tokens: 467831
by-model: claude-opus-5-6=91958, claude-sonnet-5-6=283915
budget: 0
---

# Task 20261226-1043-assembled

## Task

> A Specialist whose definition grants one of the repository's own workflow files cannot start a task on it. Mend that, in every place where a grant's workflows are checked.
>
> ## What happens
> A Specialist's definition granted `nova-core.json`, a file of `docs/salon/workflows/` whose `id` is `nova-core`. Its `start_task` was refused: "Specialist Core may not run the workflow 'nova-core': its grant permits nova-core.json."
>
> ## Cause, from reading the code (nothing was run)
> - A definition must name the file. `src/Salon.Core/Specialists.cs` (about line 283) checks the granted names against the built-in names and the file names of `docs/salon/workflows/*.json`.
> - `DelegatedAuthority.Refusals` (`src/Salon.Core/DelegatedAuthority.cs`) compares the granted names with `workflow.Id`, the id inside the file. An id may not contain a dot (`Validator.IsValidId`), so the two never match for a file. A built-in workflow passes because its name and id are the same.
> - `RetryAsync` in `src/Salon.Engine/SpecialistRoom.cs` (about line 543 to 567) makes the same comparison with the id of the task's saved workflow.
> - The comparison is also wrong the other way: a repository file whose id is `direct` passes under a grant of the built-in `direct`.
> - Nothing records which file or built-in a task's workflow came from. `task.json`, `workflow.json` and `TaskStarted` keep the id only, so a retry or a later check cannot tell today.
>
> ## What is wanted
> - A granted workflow file permits the workflow in that file, at the start, at a retry and at each later check.
> - Definitions go on naming the file. A workflow that is not granted is still refused, and the refusal names the workflow as a grant would name it.
> - A repository file whose id matches a granted built-in does not pass as that built-in.
>
> ## Settled
> - Salon works out the workflow's granted name when it loads the workflow: the built-in's name, or the file name where the file's full path lies directly in the repository's `docs/salon/workflows/`. It never takes this name from what the workflow file says, so a file cannot claim another name.
> - That name is recorded with the task as it starts, and every check compares the grant with the recorded name. An optional member of `TaskStarted` (`src/Salon.Core/Events.cs`), folded into `TaskState`, fits: `DelegatedWork.Refusal` is already given the state, so `PlanLandings.cs` need not change. Another task is changing that file, so leave it alone if you can.
> - A workflow from anywhere else has no granted name, and a Specialist's start on it is refused. This matters because `TaskLauncher.StartAsync` passes an assembled workflow as a temporary file that is also called `workflow.json`: a bare file name must not be compared.
> - A task recorded before this change has no such name. Judge it by its id, as today, so that tasks under way on built-in workflows are not stranded. A new start with no granted name is refused and does not fall back to the id.
> - Editing the workflow file after the start changes nothing: the task runs its saved copy.
>
> ## Where to start
> - `src/Salon.Cli/Program.cs`: `TaskAsync` and `LoadWorkflow`. This is where the name or path is known and then lost. `ModelSelection.Bind` runs on the workflow afterwards.
> - `src/Salon.Engine/Setup.cs`: `Templates.Resolve`, `Load` and `Names`.
> - `src/Salon.Engine/Driver.cs`: `TaskOptions`, and `StartAsync`, which calls `Refusals` before anything is made and appends `TaskStarted`.
> - The other callers of `Refusals`: `src/Salon.Engine/DelegatedWork.cs`, and the constructor of `WritingToday` in `src/Salon.Core/WritingAccount.cs`. The second is the account of a step that says whether the delegation still allows the task. It is built in `src/Salon.Core/StepExplanation.cs`.
>
> ## Tests
> Copy the fixture of `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`. Its `Launching` calls `Templates.Load(start.Workflow)`, so it must also load a file of the repository in the way the product does. `A_forbidden_workflow_starts_nothing` there is the refused case for a built-in. For a retry that a Specialist makes, copy `A_specialist_retries_what_waits_on_it` in `SpecialistEscalationTests.cs`. For later checks, copy `Authority_narrowed_or_revoked_before_landing…` and `A_plan_does_not_land_work_the_grant_no_longer_allows` in `DelegatedAuthorityTests.cs`. `tests/Salon.Core.Tests/SpecialistGrantsTests.cs` calls `Refusals` directly and rests on today's rule.
>
> With a workflow file whose id differs from its file name, the tests are to catch each of these:
> 1. A Specialist granted the file cannot start a task on it, or cannot retry that task after it escalated.
> 2. That task is refused at its gate or its merge although the grant still names the file, or is let through after the grant stops naming it.
> 3. A Specialist not granted the file starts a task on it.
> 4. A repository file whose id is `direct` is started, or retried, under a grant of `direct`.
> 5. A workflow file outside the repository's workflow folder, with the same file name as a granted one, is started.
> 6. A task whose log has no recorded name, on a granted built-in, is refused.
>
> At least one test is to go through the path that `salon task` takes, so that a name lost between the command line and the driver is caught.
>
> ## Manual and concept
> - `docs/salon/manual/architecture.md` has a table row that lists what `TaskStarted` keeps. Bring it into line.
> - In `docs/salon/manual/server.md`, "A Specialist's tasks", say in a sentence that a grant names a built-in workflow by its name and a repository's own by its file name, and that the id inside the file does not count.
> - `docs/salon/concepts/SAL-CN-2-task.md` says that the grant must permit the workflow. That stays true and needs no change.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist granted one of the repository's workflow files can now start, retry and land tasks on it. The solution builds, and the test classes I selected pass, including 9 new cases. I did not run the whole test tier; the `check` step does.  **The fix** - When salon loads a workflow it works out the name a grant would use: the built-in's name, or the file name if the file sits directly in `docs/salon/workflows/`. The file's contents can't set it. - That name is recorded on `TaskStarted`, and each grant check compares it instead of the workflow's id. - A file whose id is `direct` no longer passes under a grant of the built-in `direct`. - A workflow from anywhere else is refused to a Specialist, and the refusal says no grant names it. - Tasks recorded before this change are still judged by their id. - I brought the two manual pages into line. `PlanLandings.cs` is unchanged.  **Tests** - The new tests are in `tests/Salon.Engine.Tests/GrantedWorkflowFileTests.cs` and cover your six failure cases, one of them through `salon task`. - I added a `Data` property to `CommandedRepo` so that test can activate the Specialist.  **Not tested separately:** plan landing, and the "delegation allows" line in the step explanation, have no file-grant test of their own. Both read the same recorded name as the gate and retry checks that are tested. | 283915 | 6adccffd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: `salon explain` on a granted file has no test   StepExplanation.cs now passes the recorded WorkflowGrantName to WritingToday, which reads correctly. No test would fail if workflow.Id were passed there instead: StepWritingTests asserts TaskWithinDelegation only on a workflow whose id and grant name are the same. One case with a workflow file whose id differs from its file name would hold it. The task's six listed failures do not include this one, so it does not hold the change back. | 183916 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,153 tests passed

## Tool calls

- implement attempt 1: `search_files` 51, `read_file` 43, `build` 2, `test` 6, 3 refused
- review attempt 1: `read_file` 8, `search_files` 6, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: `salon explain` on a granted file has no test   StepExplanation.cs now passes the recorded WorkflowGrantName to WritingToday, which reads correctly. No test would fail if workflow.Id were passed there instead: StepWritingTests asserts TaskWithinDelegation only on a workflow whose id and grant name are the same. One case with a workflow file whose id differs from its file name would hold it. The task's six listed failures do not include this one, so it does not hold the change back."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/DelegatedAuthority.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Core/WritingAccount.cs`
- `src/Salon.Engine/DelegatedWork.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Setup.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Core.Tests/SpecialistGrantsTests.cs`
- `tests/Salon.Engine.Tests/CommandedRepo.cs`
- `tests/Salon.Engine.Tests/GrantedWorkflowFileTests.cs`
