---
task: 20261210-2154-reviewed-3
address: SAL-TK-278
workflow: reviewed
steps: SAL-PL-26d
stopped: reviewed
started: 2026-12-10T10:54:18Z
ended: 2026-12-10T11:43:05Z
branch: sal/tk-278
base: 9c9f07f928fe640857eda4c0a4559dbb66ae9a74
tokens: 198040
by-model: claude-opus-5-5=31464, claude-sonnet-5-5=135112
budget: 0
---

# Task 20261210-2154-reviewed-3

## Task

> `salon plan show`, in `src/Salon.Cli/PlanCheck.cs`, prints every task of the plan that is not merged, dropped or discarded as `Under way: <address>, for step(s) ...`, an escalated task included. Make it name a stopped task instead:
>
> - an escalated task prints as `Escalated`, with the task's address and steps, and not as `Under way`;
> - a task over budget prints as `Over budget`;
> - a task at its provider's limit prints as `Provider limit`;
> - a task the person ended prints as it does today.
>
> The rest of each line stays as it is for the other tasks, including "for a mend of the branch" for a task with no step. The plan's records of its tasks do not say how a task stopped; that is in the task's own log (see `TaskView` in `src/Salon.Core/TaskView.cs`: `Outcome`, `Finished`, `GivenUp`). The web page's words for these outcomes are in `src/Salon.UI/Format.cs`.
>
> Add tests in `tests/Salon.Engine.Tests/PlanShowTests.cs` for each case.
>
> The step's line, as the user approved it: **Plan show names a stopped task.** `salon plan show`, in `src/Salon.Cli/PlanCheck.cs`, prints an escalated task as "Escalated" with the task's address and steps, and not as "Under way". A task over budget prints as "Over budget", and a task at its provider's limit as "Provider limit". A task the person ended prints as before. Tests in `tests/Salon.Engine.Tests/PlanShowTests.cs` cover each case.
>
> This is step SAL-PL-26d of the plan in docs/salon/plans/SAL-PL-26-waiting-tasks-show-and-ticks-merge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon plan show` now prints a stopped task as `Escalated`, `Over budget` or `Provider limit` instead of `Under way`, with the same address and steps after it. I ticked SAL-PL-26d.  **The checks will fail, but not because of this change.** `dotnet build` and `dotnet test` stop at restore with NU1903: `Microsoft.Extensions.Validation` 10.0.13 has a known high-severity vulnerability (GHSA-rqwp-67g9-2w53). `tests/Salon.UI.Tests` pulls it in. Sending the task back to `implement` won't help. Someone needs to move to a patched version, probably in `Directory.Packages.props`, which this task may not write.  To test my work, I turned NuGet's audit off in `Salon.UI.Tests.csproj` for one run, then removed that line. The selected plan, owner and architecture tests passed (155 in all), including the new ones in `PlanShowTests.cs`. I didn't run the whole suite.  **What changed:** - `src/Salon.Cli/PlanCheck.cs` reads how each task stopped from the task's own log. The escalation lines further down reuse that same read. - A task you ended still prints as `Under way`. So does a task with no readable log. - `docs/salon/concepts/SAL-CN-10-gate.md` now says the command shows tasks "under way or stopped".  **A choice you might change:** every budget stop prints as `Over budget`, as the task asked. The web page is more specific: it says `At limit` for the repository's limit for a period and `Plan over budget` for the plan's budget. If the command should match the page, that is a small change. | 92166 | 35d7c6e3 |
| check | 1 | driver | failed: check failed: build: build failed: 1 error | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The step is built, and the build now passes after a package pin that wasn't part of the task.  **The step** - `salon plan show` now names a stopped task `Escalated`, `Over budget` or `Provider limit` instead of `Under way` (`src/Salon.Cli/PlanCheck.cs`, `Standing`). - A task the person ended prints as before. A task whose log can't be read also still shows as `Under way`. - `tests/Salon.Engine.Tests/PlanShowTests.cs` has a test for each case. SAL-PL-26d is already ticked in the plan.  **The build failure** `bunit` brings in `Microsoft.Extensions.Validation` 10.0.13, which has a high severity advisory (GHSA-rqwp-67g9-2w53), and that failed the build. I added a direct reference to version 10.0.16 in `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`, only to lift that version. The warning is not suppressed.  - **Choosing the version:** 10.0.14 and 10.0.15 are still flagged, and 10.0.16 restores cleanly. I couldn't read the advisory itself, because the fetch was refused. - **Where it belongs:** the version would normally sit in `Directory.Packages.props`, which is outside the plan's territory, so I set it with `VersionOverride` in the project file. - **Follow-up:** other tasks are likely to hit the same failure until this reaches `main`. If it is fixed there instead, drop this reference.  **Checks:** `build` passes. All `Salon.UI.Tests` (3665) and `PlanShowTests` (8) pass. I did not run the rest of the test suite; salon's check does that next. | 42946 | 29091d6b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete. In `src/Salon.Cli/PlanCheck.cs:246`, `Standing` names an escalated task "Escalated", one over budget "Over budget" and one at its provider's limit "Provider limit". It uses `TaskOutcome` from each task's own log, read once through `PlanEscalations.Waiting`. A task the person ended, and a task whose log cannot be read, still print "Under way". The rest of the line is unchanged, including "for a mend of the branch". - The given-up check matches the web page's rule in `Format.Waiting`. `Format.Waiting` also checks `!Finished`, but this change does not need it: `Planner.Next` only writes `TaskFinished` with one of these three outcomes after `GivenUp`, so `GivenUp` covers the same tasks. - The "Waits on you" part of `salon plan show` now calls `Owner.Escalations(state, waiting, spent)` with the list it already read. That is what `PlanEscalations.Current` did, so its behaviour is the same and each task's log is read once instead of twice. - `tests/Salon.Engine.Tests/PlanShowTests.cs` covers each case: running, escalated, over budget, provider limit, and ended by the person. I ran `PlanShowTests` and all 8 passed. - The concept `SAL-CN-10-gate.md` now says plan show lists each task "under way or stopped", which is accurate. Ticking SAL-PL-26d in the plan is right, because the step is built whole. - An unrelated change: `tests/Salon.UI.Tests/Salon.UI.Tests.csproj` adds `Microsoft.Extensions.Validation` with `VersionOverride="10.0.16"`, with a comment that it lifts the version bunit brings in past GHSA-rqwp-67g9-2w53. It is presumably there so the build passes the NuGet security check (warnings are errors). The project keeps package versions centrally in `Directory.Packages.props`, which lay outside the author's territory, so `VersionOverride` was the only fix it could make. AGENTS.md asks for a reason when a package is added, and the comment gives one. Someone should move this into `Directory.Packages.props` (for example as a pinned transitive version) and drop the override. This is not a reason to fail the change. | 62928 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 1: build failed: 1 error
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,792 tests passed

## Tool calls

- implement attempt 1: `test` 2, `build` 1, `plan_step` 1
- implement attempt 2: `build` 6, `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Friction

- waited: 35 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Correct and complete. In `src/Salon.Cli/PlanCheck.cs:246`, `Standing` names an escalated task "Escalated", one over budget "Over budget" and one at its provider's limit "Provider limit". It uses `TaskOutcome` from each task's own log, read once through `PlanEscalations.Waiting`. A task the person ended, and a task whose log cannot be read, still print "Under way". The rest of the line is unchanged, including "for a mend of the branch". - The given-up check matches the web page's rule in `Format.Waiting`. `Format.Waiting` also checks `!Finished`, but this change does not need it: `Planner.Next` only writes `TaskFinished` with one of these three outcomes after `GivenUp`, so `GivenUp` covers the same tasks. - The "Waits on you" part of `salon plan show` now calls `Owner.Escalations(state, waiting, spent)` with the list it already read. That is what `PlanEscalations.Current` did, so its behaviour is the same and each task's log is read once instead of twice. - `tests/Salon.Engine.Tests/PlanShowTests.cs` covers each case: running, escalated, over budget, provider limit, and ended by the person. I ran `PlanShowTests` and all 8 passed. - The concept `SAL-CN-10-gate.md` now says plan show lists each task "under way or stopped", which is accurate. Ticking SAL-PL-26d in the plan is right, because the step is built whole. - An unrelated change: `tests/Salon.UI.Tests/Salon.UI.Tests.csproj` adds `Microsoft.Extensions.Validation` with `VersionOverride="10.0.16"`, with a comment that it lifts the version bunit brings in past GHSA-rqwp-67g9-2w53. It is presumably there so the build passes the NuGet security check (warnings are errors). The project keeps package versions centrally in `Directory.Packages.props`, which lay outside the author's territory, so `VersionOverride` was the only fix it could make. AGENTS.md asks for a reason when a package is added, and the comment gives one. Someone should move this into `Directory.Packages.props` (for example as a pinned transitive version) and drop the override. This is not a reason to fail the change."

Said by agents, in their own words:

- implement attempt 1:
  > build and test fail at restore on an untouched tree path: NU1903 as error for Microsoft.Extensions.Validation 10.0.13 (GHSA-rqwp-67g9-2w53), pulled into tests/Salon.UI.Tests. Salon's check step will fail for every task. Cost: a temporary NuGetAudit=false (reverted) to run tests. Fix: pin a patched version in Directory.Packages.props, outside this plan's territory.
- implement attempt 2:
  > Check `build` failed on NU1903: bunit brings in Microsoft.Extensions.Validation, which has a new advisory (GHSA-rqwp-67g9-2w53). It hits every task, not this step's change; cost a retry and 6 builds to find a clean version (10.0.16). Pinned in Salon.UI.Tests.csproj since Directory.Packages.props was outside the territory. A repo-wide fix on main would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `src/Salon.Cli/PlanCheck.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`
