---
task: 20261205-0228-reviewed
address: SAL-TK-206
workflow: reviewed
steps: SAL-PL-18c
stopped: reviewed
started: 2026-12-04T15:28:11Z
ended: 2026-12-04T15:41:58Z
branch: sal/tk-206
base: 3a3364b89e4b9a2eefa8f0ec6754241c07ff8791
tokens: 201414
by-model: claude-opus-5-5=27911, claude-sonnet-5-5=145592
budget: 0
---

# Task 20261205-0228-reviewed

## Task

> Build your step as its line says; the line is the requirement, this is where to look. Read in the plan's branch, nothing run. Line numbers are approximate.
>
> - `src/Salon.Core/PlanRun.cs`, `PlanRuns.Refusals` (line 1069): runs `Plans.Check` on every plan the named plan needs, approved ones included, and `Plans.CheckTogether` for problems between plans. It is used by `PlanApprovals.Approve` (`src/Salon.Engine/PlanLog.cs`), `PlanChanges.Read` and `PlanView.OfUnapproved` (`src/Salon.Core/PlanView.cs`).
> - `src/Salon.Cli/PlanCheck.cs`, `Run`: `plans.SelectMany(Plans.Check)` over every plan.
> - The `plans` check: `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs` (line 35) calls `Plans.Report` (`src/Salon.Core/Plans.cs`, line 604) over the plans of a folder, which is often a worktree. Approval is recorded in the plans' logs under the repository's root, not in a worktree.
> - `src/Salon.Engine/CurrentPlans.cs` (new with step b) is the reader of plans where they are current. Its `State` is set only for approved plans that have not ended, so an ended approved plan reads as the checkout's with no state; do not take a null state to mean unapproved. It also reports plans it could not read.
> - `src/Salon.Engine/PlanChanges.cs`, `Read`: the plan being changed is approved, so what it is refused for of its own must be what the change adds, by code and step letter, against the document as it stood before. `src/Salon.Core/TaskPlanChanges.cs` (line 174) already does this comparison for a task. Note that `before` in `Read` is made from the approved steps for the difference shown, while the document as it stood is the branch's `text`; and see how the `written` case, where the document may hold the change already, behaves.
>
> The other refusals of `PlanRuns.Refusals` (no plan, no step left, budget, territory) and problems between plans stay. A plan that is not approved is held to every rule as now.
>
> `docs/salon/design.md` says which rules bind an approved plan. Tests show a plan approved with a now-refused title, a later plan approved after the older one, and a change that adds such a title refused.
>
> The step's line, as the user approved it: **New rules spare approved plans.** `PlanRuns.Refusals`, `salon plan check` and the `plans` check do not refuse an approved plan for a rule of `Plans.Check` about that plan alone. Problems between plans, such as a cycle, are still refused. `PlanChanges.Read` refuses the problems that are new, by code and step letter, against the plan as it stood before the change. The files are `PlanRun.cs`, `Plans.cs`, `PlanCheck.cs`, `PlanChanges.cs` and `design.md`. Tests show a plan approved with a now-refused title, a later plan approved after the older one, and a change that adds such a title refused.
>
> This is step SAL-PL-18c of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-18c: a rule added later to `Plans.Check` no longer refuses an approved plan. The build passes and the test classes I selected all pass, including the six new tests. I didn't run the whole suite or the `process` tier.  ## What changed - **Marking approval:** `PlanDocument` has a new `Approved` flag. `CurrentPlans` sets it from the plans' logs, including for plans that have ended and plans whose branch can't be read. - **Sparing approved plans:** a new `Plans.Binding` returns nothing for an approved plan and the usual `Plans.Check` problems otherwise. `PlanRuns.Refusals`, `salon plan check` and the `plans` check all use it. `Plans.CheckTogether` still applies to every plan, so a cycle between plans is still refused. - **The `plans` check:** it reads plans from the worktree but asks the logs under the repository's root whether each is approved (`CurrentPlans.Marked`). - **Changes to an approved plan:** `PlanChanges.Read` refuses only problems that are new, by code and step letter, against the document on the plan's branch. `TaskPlanChanges` now shares that comparison (`Plans.Brought`). - **Page:** the view of an unapproved plan gets the same behaviour through `CurrentPlans`, with no change in the host. - **Docs and tests:** `design.md` has a new point 12 in section 2, and the tests are in `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`.  ## Behaviour to be aware of - **Cut-off approvals:** if the branch document already holds a change (an approval cut off before it was recorded), nothing counts as new, and the approval is recorded as it stands. - **Same kind of problem on the same step:** because problems are matched by code and step letter, swapping one over-long title for another on the same step is accepted. - **Unreadable logs:** a plan whose log can't be read is treated as not approved, so it is held to every rule. - **All single-plan problems:** approved plans are also spared parse problems such as an unclosed fenced block, because those are part of `Plans.Check`. `salon plan show` still lists them.  I added no package or project references. | 145592 | 3e6a24b8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against the step's line. `PlanRuns.Refusals`, `salon plan check` (`PlanCheck.Run`) and the `plans` check (`Plans.Report`) now go through the new `Plans.Binding`, which holds nothing against a plan marked `Approved`. `Plans.CheckTogether` problems still apply to every plan, and a test shows a cycle is still refused. - Where approval comes from: `CurrentPlans.Read` marks a plan approved from `state.Approved`, which stays true after the plan ends (`ApprovedAt is not null`). So an ended plan's checkout copy counts as approved too, as the brief asked. The `plans` check marks plans from the logs under `repositoryRoot`. Both callers pass `MainRootFolder` there (Driver.cs:1945, PlanBranches.cs:399). A log that cannot be read leaves its plan unmarked, so that plan is held to every rule, which design.md says. - `PlanChanges.Read` marks the changed plan approved and adds `Plans.Brought(Plans.Read(plan, text), after)`. That compares the change against the branch's document as it stood, by code and step letter. The approved steps (`before`) are still used only for the difference shown. In the `written` case the branch document already holds the change, so `Brought` refuses nothing. This is deliberate and documented in design.md. The change was checked when it was proposed. - `TaskPlanChanges` now uses the shared `Plans.Brought` in place of its own inline comparison. Behaviour is unchanged. - Minor, not blocking: `Brought` matches problems by `(Code, Letter)` only. A change could add a second, different problem with the same code to a part of the plan that has no step letter, such as the territory, and it would not be refused. `TaskPlanChanges` already worked this way and the step's line asks for exactly this. - design.md item 12 quotes the person with the date and says which rules bind approved plans. The tests cover the three cases the line asks for: a plan approved with a now-refused title, a later plan approved after the older one, and a change that adds such a title refused. They also cover an ended plan and a plan not approved. Ticking step c is justified. - I ran ApprovedPlanRulesTests and the related plan tests by name and all passed. Salon's own build and test checks passed (7,101 tests). I did not run the process tier. | 55822 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,101 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/TaskPlanChanges.cs`
- `src/Salon.Engine/CurrentPlans.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`
