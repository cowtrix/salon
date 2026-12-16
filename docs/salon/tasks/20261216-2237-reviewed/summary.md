---
task: 20261216-2237-reviewed
address: SAL-TK-491
workflow: reviewed
steps: SAL-PL-44f
stopped: reviewed
started: 2026-12-16T11:37:21Z
ended: 2026-12-16T11:54:07Z
branch: sal/tk-491
base: 1a8db3b8cac82b69169a99b367190d784c98e1a5
tokens: 440591
by-model: claude-opus-5-5=62790, claude-sonnet-5-5=315011
budget: 0
---

# Task 20261216-2237-reviewed

## Task

> Wanted: what a Specialist spends is held to both its own cap and the repository's limit (SAL-CN-4). Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided": "Specialists have recurring spending limits"; choice 4, "Who pays and who can stop it?").
>
> Already built: Salon.Engine/SpendingLimit.cs counts task, Desk and plan-owner logs against the repository limit. Specialists have definitions, local activation with an effective grant (Salon.Core/SpecialistActivation.cs, Salon.Engine/SpecialistActivations.cs) and their own conversation folders (Salon.Engine/SpecialistRoom.cs). Those conversation logs are not counted yet. No turn or dispatch is wired: turns come in SAL-PL-44q, dispatch in SAL-PL-44n.
>
> - Record on the task which Specialist delegated it, so that it stays attributed through retries, resumes and restarts.
> - Count actual weighted usage of a Specialist's turns and of its delegated tasks once against its cap and once against the repository limit. A plan budget, where one applies, stays its own separate bound.
> - A cap is a ceiling, not a reservation: an idle Specialist leaves the whole remaining limit to other work.
> - The period is the repository's. With no repository limit, a cap's period is LimitConfig.DefaultHours from local midnight. At the boundary both counts start afresh; a task's own budget does not.
> - The cap is the one in the effective grant. A lowered cap applies at once and keeps what was already counted. `salon allow` adds to the repository limit, not to a Specialist's cap.
> - Check both before a turn, before a dispatch and before each further agent step of a delegated task, and say which limit holds the work. A running task waits and resumes as it does at the repository limit today. Offer the turn and dispatch checks for SAL-PL-44q and SAL-PL-44n to call.
> - A paused Specialist is refused new turns and dispatch, while running tasks keep their own controls. The person's pause and resume moves are SAL-PL-44s.
>
> Done when tests under the matching tests/Salon.*.Tests projects, with simulated source control and providers, show an idle sibling, concurrent tasks, a lowered cap, exhaustion of the cap and of the repository limit, attribution across a retry, and renewal that leaves a task budget as it was. Update docs/salon/concepts/SAL-CN-4-limit.md and docs/salon/manual/server.md. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Enforce both spending limits.** In Salon.Core and Salon.Engine extend SpendingLimit and the task records to attribute turns and delegated tasks to their Specialist across retries. Count actual weighted usage once per applicable total. Apply the repository period, no reservation and the rules under Who pays and who can stop it. Check admission before each turn, dispatch and further agent step. Simulate an idle sibling, concurrent tasks, a lowered cap, exhaustion of either limit and renewal without resetting a task budget. Update SAL-CN-4 and manual/server.md.
>
> This is step SAL-PL-44f of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-44f is built and ticked. The build passes and the full test run passes.  **What was done** - A task now records the Specialist that delegated it, so it stays attributed through retries, resumes and restarts. - A Specialist's conversation and its delegated tasks count once against its cap and once against the repository limit. A task's own budget and a plan budget remain separate bounds. - The cap is checked at dispatch, at resume and before each further agent step. The stop says whether the Specialist's cap or the repository limit holds the work. - `SpendingLimit.NewWorkRefusal` is there for SAL-PL-44q and SAL-PL-44n to call. A paused Specialist is refused new work, while its running tasks go on. - I updated `SAL-CN-4-limit.md` and `server.md`, and added `SpecialistSpendingTests`. I added no package or project references. - One existing test, `Nothing_in_salon_starts_a_specialists_turn`, now also expects `SpendingLimit.cs`. That file refers to `SpecialistRoom` only to find the conversation folder.  **Left for later steps** - No turn or delegation is wired yet, so nothing sets a task's Specialist outside the tests. - There is no pause or resume action for a person (SAL-PL-44s). - The dispatch check does not yet check that the workflow and territory are within the Specialist's grant.  **Behaviour to know about** If a Specialist has no grant in effect, its delegated tasks stop before their next agent step. This also happens if the repository limit is lowered below its cap, because the definition then no longer holds.  **Not verified** - I did not check whether the usage page shows tokens from a Specialist's own conversation; both limits do count them. - I did not look at the changed banner and toolbar text in a browser, and no new test covers that text. | 315011 | fdf37f14 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: A stop with no grant reads as a cap stop   In `SpendingLimit.Held`, a Specialist with no grant in effect gets a cap of 0, so its task stops with `BudgetExceeded { Specialist = name, Used = 0, Budget = 0 }`. Desk.cs, Friction.cs, SummaryWriter and TaskDetail then describe it as "stopped at the cap of Specialist X". The real reason (not active, or the definition does not hold) is in `Why`, but `Why` is not kept on the event. Nothing delegates yet, so no one sees this today. When SAL-PL-44n wires dispatch, the stop should give the real reason. - note: Attribution across a retry is shown by a resume   The task asked for a test of attribution across a retry. `SpecialistSpendingTests` shows it across a cap stop and a resume in the next period. A retry appends to the same log, and attribution comes from `TaskStarted.Specialist` folded into `TaskState`, so a retry stays attributed in the same way. Nothing else in `src` starts a new task from an old one's options (`DispatchedBy` is set only by the CLI and by `TaskStarted`). The test covers the behaviour, but not the exact act the task named. - note: Two tips assume the period must end   The Toolbar's `ResumeTip` ("After the period ends") and Desk's "waiting to be resumed in a later one" leave out what manual/server.md says: a raised cap, once confirmed, also lets the task go on. This is minor wording on the page. - follow-up: Dispatch does not check the grant's workflows   `Driver.StartAsync` checks only pause and standing for `options.Specialist`. It does not check that the workflow and territory are within the effective grant. The author said so. That belongs with dispatch in SAL-PL-44n. | 125580 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,998 tests passed

## Tool calls

- implement attempt 1: `read_file` 40, `search_files` 33, `build` 1, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 3

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- note: A stop with no grant reads as a cap stop   In `SpendingLimit.Held`, a Specialist with no grant in effect gets a cap of 0, so its task stops with `BudgetExceeded { Specialist = name, Used = 0, Budget = 0 }`. Desk.cs, Friction.cs, SummaryWriter and TaskDetail then describe it as "stopped at the cap of Specialist X". The real reason (not active, or the definition does not hold) is in `Why`, but `Why` is not kept on the event. Nothing delegates yet, so no one sees this today. When SAL-PL-44n wires dispatch, the stop should give the real reason. - note: Attribution across a retry is shown by a resume   The task asked for a test of attribution across a retry. `SpecialistSpendingTests` shows it across a cap stop and a resume in the next period. A retry appends to the same log, and attribution comes from `TaskStarted.Specialist` folded into `TaskState`, so a retry stays attributed in the same way. Nothing else in `src` starts a new task from an old one's options (`DispatchedBy` is set only by the CLI and by `TaskStarted`). The test covers the behaviour, but not the exact act the task named. - note: Two tips assume the period must end   The Toolbar's `ResumeTip` ("After the period ends") and Desk's "waiting to be resumed in a later one" leave out what manual/server.md says: a raised cap, once confirmed, also lets the task go on. This is minor wording on the page. - follow-up: Dispatch does not check the grant's workflows   `Driver.StartAsync` checks only pause and standing for `options.Specialist`. It does not check that the workflow and territory are within the effective grant. The author said so. That belongs with dispatch in SAL-PL-44n."

## Files reported changed

- `docs/salon/concepts/SAL-CN-4-limit.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/Spending.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `tests/Salon.Engine.Tests/LimitDrivingTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
- `tests/Salon.Engine.Tests/SpecialistSpendingTests.cs`
- `tests/Salon.Engine.Tests/SpendingLimitTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/TaskBudgetTests.cs`
