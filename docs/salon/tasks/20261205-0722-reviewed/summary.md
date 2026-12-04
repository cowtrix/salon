---
task: 20261205-0722-reviewed
address: SAL-TK-219
workflow: reviewed
steps: SAL-PL-18x
stopped: reviewed
started: 2026-12-04T20:22:42Z
ended: 2026-12-04T20:35:38Z
branch: sal/tk-219
base: 9267bc448c41af2d12a5af564ebda2950a802f2a
tokens: 230763
by-model: claude-opus-5-5=35819, claude-sonnet-5-5=159125
budget: 0
---

# Task 20261205-0722-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> ## What there is
> - The change of SAL-TK-184 that the line starts from appears to be in the branch: `Step.WithinTerritory` (`src/Salon.Core/Workflow.cs` ~86-93) and `Workflow.WithinTerritory` (~117-122) are there. A step that may write anything gets the whole territory; one that may write nothing stays so.
> - `src/Salon.Core/Validator.cs`: `Validate` (~27-128); `NoCheckBeforeVerify` (~86-91) judges the workflow's own scopes; `IsDocumentationScope` (~135-141); violation codes at ~9-20.
> - `Driver.StartAsync` (`src/Salon.Engine/Driver.cs` ~203-236) finds the plan (`PlanTasks.ForMend` for a mend, `PlanTasks.ForStart` for steps; `Builds` on an unapproved plan leaves `plan` null), calls `ConfigLoader.RequireAtStart(workflow, config, inPlan)`, drops the user's last gate, and only then applies the territory.
> - `ConfigLoader.RequireAtStart` (`Setup.cs` ~83-102) is for starting only and is given no territory. `Require` (~104-128) is also used when a task is opened again (`Driver.cs` ~893), so a rule put there would refuse a task already started. The line forbids that.
> - `workflow.json` is kept and validated with the workflow's own scopes (see the comment on `Workflow.WithinTerritory`). Keep that.
> - Assembled workflows are held by `Assembly.Hold` (`src/Salon.Core/Assembly.cs` ~75-80), which validates without a plan. They reach `RequireAtStart` like any other.
>
> ## Cases to get right
> - Judge by the territory the task would get, per author that may write (its own write scope is not empty), and per later Verify step that verifies it: a Check step between the two. Any Check step counts, as in the validator's rule.
> - That means the built-in `plan` workflow passes on any territory, as it has a `plans` check. Leave that as it is, and mention it in your last message.
> - A mend task is a plan's task too.
> - A plan with no territory, or an empty one: see what `WithinTerritory` gives then, and do not refuse an author that may write nothing.
> - The refusal says what is wrong and the right form, as the line puts it. The scheduler starts steps with `reviewed` by default (`PlanScheduler.cs` ~34); check what a person starting a task, and anything that proposes or starts one for a plan's step, is shown when it is refused. The start must leave nothing behind: refuse before an address is minted or a task folder made.
> - Existing tests that start a plan's task with a workflow without a check on a code territory will now be refused; change the test's setup, not the rule.
>
> ## Design and tests
> - `docs/salon/design.md` ~175-192, under point 10: the "Open:" item there is this gap. Replace it with what a plan's task is refused for.
> - Tests as the line lists them: `docs` on a step of a plan whose territory reaches code is refused with that message; `reviewed` there, and `docs` on a plan of documents only, start. Cover also that a task outside a plan is judged as before, that an assembled workflow without a check is refused there, and that a task already started goes on.
>
> In your last message, say what you chose where this leaves it open, and whether anything outside your territory should change.
>
> DONE: build and tests pass and what the line says holds. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Check what a plan's task may write.** The gap named by the author of SAL-TK-184 (merged into main at e2e1d05), by which a plan's task may write the whole of its plan's territory (`Step.WithinTerritory` in `src/Salon.Core/Workflow.cs`): the validator asks for a check by the workflow's own scopes, so a workflow with no check, such as `docs`, started by hand on a step of a plan whose territory reaches code, may change code with only a review before its merge into the plan's branch, and no check runs straight after that merge. The person, 2026-12-04: "Make the CLAUDE.md edit and add the gap to SAL-PL-18". Wanted: a plan's task is refused at start where its territory reaches past documentation (as `Validator.IsDocumentationScope` judges it), an author of its workflow may write files, and no check runs between that author and its review. This holds for a built-in, a repository's and an assembled workflow alike. The refusal says what is wrong and the right form: a check step between the author and its review, or a workflow that has one, such as `reviewed`. A plan whose territory is documentation only still takes `docs`, a task outside a plan is judged as before, and a task already started is not refused when it goes on. The work starts from e2e1d05 or later, which the plan's branch must hold first. Files: `Validator.cs` and `Workflow.cs` in `src/Salon.Core`, `Setup.cs` and `Driver.cs` in `src/Salon.Engine`, as needed. `design.md` says what a plan's task is refused for. Tests: `docs` on a step of a plan whose territory reaches code is refused with that message; `reviewed` there, and `docs` on a plan of documents only, start.
>
> This is step SAL-PL-18x of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan's task, including a mend, is now refused at start when its territory reaches past documentation, an author may write files, and no check runs between that author and its review. I ticked `SAL-PL-18x`.  ## What changed - **The rule:** `Validator.ValidateWithinTerritory` (new code `SAL013`) judges each author's scope as the task would run it. Each later Verify step that verifies that author needs a Check step between the two. - **Where it applies:** only `ConfigLoader.RequireAtStart` runs it. It now takes the plan's territory (null outside a plan) in place of `inPlan`. The refusal comes before an address is minted or a task folder made. `Require`, used when a task is opened again, doesn't run it, so a task already started goes on. - **The message:** "No Check step runs between 'write' and the Verify step 'review', and in this task 'write' may write the plan's territory, which reaches past documentation. Put a check step between the author and its review, or use a workflow that has one, such as 'reviewed'." - **`design.md`:** the "Open:" item under point 10 now says what a plan's task is refused for.  ## Choices where the line left it open - **Any Check step counts**, so the built-in `plan` workflow passes on any territory, because it has a `plans` check. I left that as it is. In practice a code-territory task run with `plan` could change code with only the plan documents checked. - **Nothing to write:** an empty territory leaves no author able to write, so nothing is refused. The same holds for an author whose own write scope is empty. - **Who sees the refusal:** the scheduler and owners start steps and mends with `reviewed`, which passes. The Desk can't propose tasks for an approved plan's steps. So in practice it reaches someone running `salon task --steps` or `--mend`, who gets the message above after the usual "Workflow 'docs' breaks 1 rule(s): SAL013" opening. I changed nothing in the CLI or the page, and did not run the command by hand.  ## Tests - I added `PlanTerritoryCheckTests` in the engine tests. It covers:   - `docs` refused on a code territory, for a step and for a mend;   - `reviewed` starting there, and `docs` starting on a documents-only plan;   - a task outside a plan;   - an assembled workflow without a check;   - a task already started going on. This one imitates such a task by rewriting the territory in its event log. - I added two rule tests to `PlanTaskRulesTests`. - One existing test in `PlanConflictTests` ran an unchecked workflow on a code territory. I changed its setup to a documents-only territory. - The build passes. The tests I selected by name (plan, owner, escalation, validator, docs, assembled, architecture and tier tests, among others) all passed. I did not run the whole suite.  Nothing outside the territory needs to change. | 159125 | 14e30a12 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against the line. `Validator.ValidateWithinTerritory` (src/Salon.Core/Validator.cs) judges each author as `Workflow.WithinTerritory` gives it. An author whose scope is empty after that is never refused, and that covers an empty plan territory. An author whose scope reaches past documentation is refused unless some Check step (any Check step counts) runs between it and each Verify step that verifies it. The violation is SAL013, and its message gives the right form: a check step between the author and its review, or a workflow that has one, such as 'reviewed'. - The rule is applied only in `ConfigLoader.RequireAtStart` (src/Salon.Engine/Setup.cs), which is given `plan?.State.Territory` from `Driver.StartAsync`. It runs before any address is minted or task folder made, for a step's task and a mend alike. `Require`, which is used when a task is opened again (Driver.cs ~893), is unchanged, so a task already started goes on. A task outside a plan gets a null territory and is judged as before. An assembled workflow goes through the same path. - `workflow.json` is still kept and validated with the workflow's own scopes, as before. - Tests cover each case the line and brief list: `docs` refused on a code territory (exact message, nothing left behind: no task folder, no catalogue, no plan-log task), a mend refused, `reviewed` starts, `docs` starts on a plan of documents only, a task outside a plan, an assembled workflow refused, and a task already started that goes on. Core unit tests cover empty, documents-only and mixed territories and a read-only author. One existing test (`PlanConflictTests`) had its setup changed to a documents-only territory rather than the rule weakened, as the brief asked. I ran PlanTerritoryCheckTests, PlanTaskRulesTests and PlanConflictTests by name: 39 passed. The check's whole first tier passed: 7,240 tests. - `design.md` replaces the 'Open:' item with what a plan's task is refused for. It notes that `plan` passes on any territory because of its `plans` check, as the brief asked. The plan's step x is ticked, and it is built whole. - Minor, not blocking: the CLI shows the refusal through the existing WorkflowInvalid path (Program.cs:211). The scheduler always starts plan steps and mends with `reviewed` (PlanScheduler.cs:34), which passes. I did not run the process-tier tests. A brief grep found none that starts a plan's task with a workflow that has no check. | 71638 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,240 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Validator.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Setup.cs`
- `tests/Salon.Core.Tests/PlanTaskRulesTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryCheckTests.cs`
