---
task: 20261205-0203-reviewed-2
address: SAL-TK-204
workflow: reviewed
steps: SAL-PL-18f
stopped: reviewed
started: 2026-12-04T15:03:51Z
ended: 2026-12-04T15:26:44Z
branch: sal/tk-204
base: a5e9974112ee6f2ecdd397aa27fcb2b1d5665d58
tokens: 191014
by-model: claude-opus-5-5=32413, claude-sonnet-5-5=126188
budget: 0
---

# Task 20261205-0203-reviewed-2

## Task

> Build your step as its line says; the line is the requirement, this is where to look. Read in the plan's branch, nothing run.
>
> - `src/Salon.Core/Rights.cs`: `HeldBy` (near line 177) gives rights to an author only, and `src/Salon.Engine/Driver.cs` (near line 1899) appends `RightsGranted` from it. The Core test `A_verifier_holds_no_right_whatever_its_step_says` is in `tests/Salon.Core.Tests/RightsGapTests.cs`.
> - `tests/Salon.Engine.Tests/RightsGrantDriverTests.cs` has no test with a verifier. Note that `Rights.Refusals` refuses rights on a step that is not an author, and `Preflight.Check` in `SalonConfig.cs` reports it, which `ConfigLoader.Require` in `Setup.cs` applies at a start. So starting such a workflow in the ordinary way is likely refused. The test must still show the driver running a verifier step that names a right and recording no `RightsGranted` for it. Do not loosen the refusal to get there (a task already started is pinned to its workflow, which may help). Check also that the verifier did run, so that the test cannot pass on a task that stopped earlier. If there is no honest way, say so in your last message.
> - `src/Salon.UI/Components/StepDetail.razor` (near line 72) shows the "Rights" line from `attempt.Granted`. No scene in `src/Salon.Mock` records `RightsGranted` (see `Scenes.cs` and `MockTask.cs`; `MockTask.Grant` is for resources, not rights). Add a step that holds a right, then look at its "Rights" line with `look`, and mend what looks wrong in `src/Salon.UI`.
>
> In your last message give the path that shows the scene, what you saw in the picture and what you mended, or that nothing needed mending. If `look` could not be used, say so and why.
>
> The step's line, as the user approved it: **Show that a verifier has no right.** `RightsGrantDriverTests` gains a test in which a verifier step names a right and the driver records no `RightsGranted` for the step. A scene of `Salon.Mock` has a step that holds a right. The agent looks at the "Rights" line of that step with `look`, and mends what looks wrong in `src/Salon.UI`.
>
> This is step SAL-PL-18f of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the verifier test and a mock scene with a step that holds rights. The "Rights" line needed no mending. I ticked SAL-PL-18f.  ## The test `RightsGrantDriverTests` has a new test, `A_verifier_step_that_names_a_right_runs_and_is_granted_nothing`. It runs the `reviewed` workflow with `web-read` on `implement`.  Both a start and a resume refuse rights on a verifier, so no ordinary workflow gets there, and pinning doesn't help because a resume checks again. The test passes a valid workflow whose step list it can change. Once the start has validated it, the `Driving` callback gives `review` the right. No refusal is loosened. The test therefore shows only that the driver itself grants a verifier nothing, not that such a workflow can be started.  It also checks that: - the provider was asked to run `review`; - the task reached its gate; - the only `RightsGranted` recorded is for `implement`.  ## The scene - **New scene:** `rights` in `Scenes.cs`, a `research` workflow whose `implement` step holds `web-read` and `search`. `search` isn't built yet according to `design.md`; it is there so the line shows two names. - **Mock tasks:** `MockTask.Start` now records `RightsGranted` as the driver does. - **Scene lists:** I added `rights` to the expected lists in `MockTests` and `ServeTests`.  ## What I saw View `rights`, path `/list?at=demo%2F20261125-0858-research%2Fimplement` (the same query on `/plane` works too).  The step's details show **RIGHTS: web-read, search** beside the commit. It is aligned like the other facts, wraps cleanly at 1000 px wide and reads well in dark mode. I changed nothing in `src/Salon.UI`. At 420 px wide the details panel wasn't visible in the picture, so I couldn't check the line at that width.  ## Worth a follow-up - **Reach of a right:** the line gives only names, so `web-read` for one host looks the same as for any host. The proposal preview and the task summary show more. Adding the hosts to the step's line would be a small change if you want it. - **List at 1000 px:** with a step selected, the list column is squeezed so far that "All tasks" breaks a few letters to a line and step names disappear. This isn't the "Rights" line, so I left it.  ## Checks The build passed. The selected tests passed: `RightsGrantDriverTests`, `RightsGapTests`, `MockTests`, `MockInterveneTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`, and the one `ServeTests` method whose expected text I changed. I didn't run the whole suite. I added no package or project references. | 126188 | 7dd425d8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Driver test (tests/Salon.Engine.Tests/RightsGrantDriverTests.cs, A_verifier_step_that_names_a_right_runs_and_is_granted_nothing): it is correct and it does not loosen the refusal. Both StartAsync (Driver.cs:216, RequireAtStart) and resuming (Driver.cs:873, ConfigLoader.Require) refuse rights on a verifier. So the test pinning the workflow and then resuming would not have got there. Instead the test gives `review` its right in the `Driving` hook, after the start's check and before the loop runs. With no plan, WithinTerritory returns the same workflow, and Work captures it without copying (Driver.cs:233, 893). So the driver really runs a verifier whose Rights are not empty. The test checks that `review` was asked of the provider and that the task reached its gate, so it cannot pass on a task that stopped earlier. It also checks that the only RightsGranted is for `implement`. The comment there states the constraint, as the conventions ask. - Minor, not blocking: `Assert.NotEmpty(steps.Single(s => s.Id == "review").Rights!)` checks the test's own list, not the step the driver ran. If the driver ever copied the steps at the start, the test would pass without testing anything. Checking the step's Rights inside the `review` attempt's provider request, or in the driver's own workflow, would close that gap. - Mock: MockTask.Start now records RightsGranted from Rights.HeldBy, as the driver does. The new `rights` scene (Scenes.cs, MockWorkflows.Research) gives the author the rights web-read (docs.example.com) and search. ServeTests and MockTests list the new scene name. - Looked with view `rights` at /list?at=demo%2F20261125-0858-research%2Fimplement after a build. The implement step's facts row shows RIGHTS 'web-read, search', in line with Model, Role, Write scope and Commit, and nothing is clipped or misaligned. The author mended nothing in src/Salon.UI, which I find reasonable. One possible improvement: the line names the rights by their identifiers and leaves out the web-read hosts (docs.example.com) that the grant holds. That is a judgement call, not a fault. - Plan tick of SAL-PL-18f is right: the test, the scene and the look are all done. - I ran RightsGrantDriverTests and MockTests: all passed. Salon's checks had already passed: build passed, and all 7,083 first-tier tests passed. | 64826 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,083 tests passed

## Tool calls

- implement attempt 1: `build` 1, `look` 6, `test` 2, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 2, `test` 1

## Files reported changed

- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `tests/Salon.Engine.Tests/RightsGrantDriverTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
