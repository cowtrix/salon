---
task: 20261223-1117-reviewed
address: SAL-TK-715
workflow: reviewed
steps: SAL-PL-66d
stopped: reviewed
started: 2026-12-23T00:17:05Z
ended: 2026-12-23T00:28:57Z
branch: sal/tk-715
base: 74326b55fea49eaa68da73e86d19806b85063529
tokens: 117699
by-model: claude-opus-5-5=32676, claude-sonnet-5-5=52347
budget: 0
---

# Task 20261223-1117-reviewed

## Task

> Show, in the CLI, on the page and in the mock, a check carried to a task's merge, naming the task whose own check step it passed in. Step SAL-PL-66a already merged the data: `CarriedCheck` (`src/Salon.Core/PlanRun.cs` ~332) has an optional `Task`, and its `Said()` names the task when `Task` is set. `PlanState.TaskCarried` and `CarriedAt(BranchFailure.AfterTask, commit)` exist too. `PlanChecksRun.Ended(BranchChecked …)` (`src/Salon.Core/PlanChecksRun.cs`, which you read but don't change) already turns a task merge's `Carried` into `PlanCheckRow`s whose `CarriedBy` is the `CarriedCheck`, so `row.CarriedBy.Task` reaches the views. The engine doesn't produce such carries yet (that's a later step), so build them in tests and in the mock.
>
> What to change:
> - `src/Salon.Cli/PlanCheck.cs`, `WriteChecks` (~line 529): the carried line (~545) says "carried from <commit>, n paths changed since". Where `by.Task` is set, it also names the task, for example "carried from <commit> (<task>'s check step), …". Where every row of a run is carried (no row passed, failed, running, waiting or still to run), the heading doesn't present it as a run of checks. It says, for example, "No check was run after <task> was merged, at <commit>; carried:", and then the rows follow. The escalation path (~473) already calls `WriteCarried(state.CarriedAt(of, …))` with `AfterTask` and needs no change beyond what `Said()` gives.
> - `src/Salon.UI/Components/PlanChecksSection.razor`, the `PlanCheckState.Carried` case (~line 61): the muted text "passed at <commit>, n paths changed since" gains the source task's id in that same place, for example "passed in <task> at <commit>, …". Add no new label or word, no badge and no panel. The row stays a row of the checks list, as `docs/salon/styles/layout.md` says ("A plan's checks and a gate's checks are drawn as a task's checks are"). A merge where every check was carried isn't drawn as checks that ran: no running or duration text implies a run. Don't add a new label for that either. The existing heading ("Merge of <task>", ~line 99) and the carried rows say it.
> - `src/Salon.Mock/Scenes.cs`: the `plans` or `landing-checks` scene (the carried `format` row is near line 1836) gains a row, or a run, carried from a task, with `Task` set, so the reviewer can `look` at it.
> - `docs/salon/manual/commands.md`: update the sentence on how `salon plan show` says a check was carried. `docs/salon/manual/page.md`: update the Checks section's carried row. Both now say the source can be a task's check step, named by its id.
>
> Tests:
> - `tests/Salon.Cli.Tests/`: `plan show` on a log with a `BranchChecked` that has a task id, empty `Passed` and `Carried` entries with `Task` set names the task and the commit, and doesn't write the run as checks that ran.
> - `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`: a carried row from a task names the task and the commit, a carried row without `Task` reads as before, and a merge that ran nothing shows no running or ran text.
>
> Done means: those tests pass, existing tests in the projects you touch still pass, and the scene renders the task's carried row. Change nothing outside the plan's territory. Run only the test projects you touch.
>
> The step's line, as the user approved it: **Show a carried task check.** `src/Salon.Cli/PlanCheck.cs` has `salon plan show` write the carry of a task's merge as it writes the others, naming the task as the source, and say that no check ran where every check was carried. `PlanChecksSection.razor` draws the carried row with the source task's id in the place that says where it passed; no new label is added. The step keeps the rule of `docs/salon/styles/layout.md`, "A plan's checks and a gate's checks are drawn as a task's checks are": the carried row stays a row of the checks list, as a task's carried row is, and adds no panel of its own. `src/Salon.Mock/Scenes.cs` gives the `plans` or `landing-checks` scene a task's carried check. Updates `docs/salon/manual/commands.md` (the sentence on how `salon plan show` says a check carried) and `docs/salon/manual/page.md` (the Checks section's carried row). Tests in `tests/Salon.Cli.Tests/` and `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`: a carried row from a task names the task and the commit; a merge that ran nothing is not shown as a run. The reviewer looks at the scene with `look`.
>
> This is step SAL-PL-66d of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task's carried check now shows in `salon plan show`, on the page and in the mock scene. The tests I added and the existing tests in the touched test classes pass, and the scene renders the task's carried row.  I ran only `PlanShowTests` (12 passed) and `PlanChecksSectionTests` (7 passed), not the other classes in those two projects. The build is clean.  - **CLI** (`src/Salon.Cli/PlanCheck.cs`): a carried line with a task reads "carried from <commit> (<task>'s check step), n paths changed since". Where every row of a run is carried, the heading reads "No check was run after <task> was merged, at <commit>; carried:". The same heading shape is used for a landing or a taking in, because the check is on all-carried rows, not on the run's kind. - **Page** (`PlanChecksSection.razor`): the carried row reads "passed in <task> at <commit>, …". It adds no label, badge or panel. A merge that only carried checks shows no running or duration text. - **Mock** (`Scenes.cs`): `landing-checks` gains a `lint` row carried from `DEM-TK-4`, and its description now says "two carried, one from a task". I looked at it at `/plane?at=demo%2F%40plan%2FDEM-PL-1` and the row shows "passed in DEM-TK-4 at 4c1f09d". - **Docs**: the carried sentences in `docs/salon/manual/commands.md` and `docs/salon/manual/page.md` now say the source can be a task's check step, named by its id. - **Tests**: `tests/Salon.Cli.Tests/` doesn't exist, so the `plan show` test is in `tests/Salon.Engine.Tests/PlanShowTests.cs`, where the other `plan show` tests are. The UI tests are in `PlanChecksSectionTests`: a row with a task, a row without, and a merge that ran nothing.  The plan step `SAL-PL-66d` is ticked.  The scene's carried-from-task row sits in a landing run, because `landing-checks` is a landing scene. The engine will produce task carries only on a task merge. If you want the reviewer to see a task-merge run, a separate scene would be needed.  I added no packages or project references. | 52347 | 75945a63 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: The all-carried page test passed before the change too   `A_merge_that_ran_nothing_shows_no_running_or_ran_text` in tests/Salon.UI.Tests/PlanChecksSectionTests.cs would also pass on the old component, because a carried row never drew running or duration text. The task asked for this test, and it guards against a later change that adds such text, so I am not asking for it to be changed. Its `DoesNotContain("for 3 min")` assertion repeats the `.check.running` assertion and could be dropped. - follow-up: The mock's task carry is in a landing, not a merge   The task allowed `landing-checks` for this, so it is not a fault. In src/Salon.Mock/Scenes.cs the `lint` row is carried from DEM-TK-4 inside a landing run, which the engine is not planned to produce, because SAL-PL-66b carries a landing from the branch's runs. Once SAL-PL-66c lands, a scene with a task merge whose checks were all carried would show the case people will really meet. - follow-up: page.md line in the Checks list is not wrapped   docs/salon/manual/page.md around line 181: the edited line runs well past the ~95-column wrap of the lines around it. This is cosmetic. | 65352 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,840 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 11, `list_files` 1, `build` 1, `test` 3, `look` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 5, `list_files` 1, `build` 1, `look` 1, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: The all-carried page test passed before the change too   `A_merge_that_ran_nothing_shows_no_running_or_ran_text` in tests/Salon.UI.Tests/PlanChecksSectionTests.cs would also pass on the old component, because a carried row never drew running or duration text. The task asked for this test, and it guards against a later change that adds such text, so I am not asking for it to be changed. Its `DoesNotContain("for 3 min")` assertion repeats the `.check.running` assertion and could be dropped. - follow-up: The mock's task carry is in a landing, not a merge   The task allowed `landing-checks` for this, so it is not a fault. In src/Salon.Mock/Scenes.cs the `lint` row is carried from DEM-TK-4 inside a landing run, which the engine is not planned to produce, because SAL-PL-66b carries a landing from the branch's runs. Once SAL-PL-66c lands, a scene with a task merge whose checks were all carried would show the case people will really meet. - follow-up: page.md line in the Checks list is not wrapped   docs/salon/manual/page.md around line 181: the edited line runs well past the ~95-column wrap of the lines around it. This is cosmetic."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanChecksSection.razor`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`
