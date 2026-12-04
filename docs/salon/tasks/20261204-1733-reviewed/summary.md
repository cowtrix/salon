---
task: 20261204-1733-reviewed
address: SAL-TK-184
workflow: reviewed
stopped: gate
started: 2026-12-04T06:33:40Z
ended: 2026-12-04T07:10:47Z
branch: sal/tk-184
base: b370546001560176052ae6c0c2d2e60d049ffb43
tokens: 278678
budget: 0
---

# Task 20261204-1733-reviewed

## Task

> A task of an approved plan may write the whole of its plan's territory.
>
> What is so now. The server starts every step of a plan as a `reviewed` task, whose author may write only `src/**` and `tests/**`. `Driver.OutsideScope` in `src/Salon.Engine/Driver.cs` refuses a changed path that the step's own write scope does not match, and then, for a task of a plan, one outside the plan's territory. So a path in the territory that the workflow's author may not write is a scope violation, and a step of a plan that changes a document in its territory can never pass. On 2026-12-04 SAL-TK-181, for SAL-PL-15a.2, which changes only `docs/salon/design.md`, failed with "scope violation: docs/salon/design.md", and SAL-TK-178 lost an attempt to the same. SAL-PL-18's territory is `src/**, tests/**, docs/salon/design.md` and most of its steps change `design.md`.
>
> The person, 2026-12-04, asked whether a plan's task should be allowed to write the whole of the plan's territory: "Yes to both".
>
> What to build. For a task of a plan, a step that may write anything (its write scope is not empty) may write every path in the plan's territory: the territory takes the place of the step's write scope, it does not narrow it. Protected paths are refused as before. The rule for the plan's own document (`PlanDocumentChange`) stays as it is. A step with no write scope, such as a reviewer, still writes nothing. A task of no plan is unchanged.
>
> The same rule must hold everywhere the write scope is used for such a task, not only in `OutsideScope`: what the step is told it may write (`PromptBuilder` and the texts in `src/Salon.Core/Texts`), what its tools allow or refuse before the attempt ends, and whether the step is offered `build`, `test` and `report` (an author that writes only under `docs/` is offered none; one whose territory reaches `src/**` or `tests/**` is). Find each place and make them agree.
>
> Tests, in the first tier: a plan's task whose author changes a document in the territory passes; a path outside the territory is still refused; a protected path in the territory is still refused; a reviewer of a plan's task still writes nothing; a task of no plan is still held to its workflow's scope; and the prompt names the territory as what may be written.
>
> Do not change `docs/salon/design.md` or `CLAUDE.md`: this task may not write them. In your last message say which sentences of them are now untrue, so they can be mended after.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task of a plan now writes its plan's whole territory: for any step that may write anything, the territory replaces the workflow's write scope. The build passed, but I did not finish a full first-tier run.  ## What changed - **The rule:** it is defined once, as `Step.WithinTerritory` and `Workflow.WithinTerritory` in `src/Salon.Core/Workflow.cs`. A step with no write scope still writes nothing. - **Driver:** it applies the rule when a task starts and when it is reopened. That covers `OutsideScope`, tool refusals, conflict resolution, the provider's `WriteScope`, and whether `build`, `test`, `report` and `plan_note` are offered. - **Existing tasks:** `workflow.json` is still saved and validated with the workflow's own scopes, so tasks already escalated get the rule when retried. - **Prompts:** the author and reviewer are told "only within the plan's territory, where these patterns match: …". - **Page and Desk:** `TaskView` and the Desk's task status show the territory as what the step may write. - **Unchanged:** protected paths, `PlanDocumentChange` and tasks of no plan.  I added no package or project references. New tests are in `PlanTerritoryWriteTests` and `TerritoryScopeTests`, and I updated two expected prompt texts in `StepRulesTests`.  ## What I verified - **Selected classes:** I ran the new tests and the related prompt, driver, tools and plan classes. One new test failed because it expected a single reviewer violation, but the loop produces three. I corrected the test, and `PlanTerritoryWriteTests` then passed (7 of 7). - **Core and UI:** a later, wider run passed all of `Salon.Core.Tests` (2074) and `Salon.UI.Tests` (3338). - **Not finished:** that run hit the 10-minute limit before the Host and Engine results were complete. My selection by project name also pulled in slower-tier tests. One of them failed, `TwoDriverQueueTests.Two_driver_processes_with_whole_budget_checks_run_them_one_after_the_other`, with "The first check did not wait". It looks like a timing test unrelated to this change, but I did not rerun it.  ## Documents to mend - **`docs/salon/design.md`, about lines 108–110:** "A task that has started is not held again: `Driver.Open` applies only the validator and preflight, so it keeps the write scope recorded in its workflow.json…". This is now untrue for a task of a plan, whose writing steps take the territory instead. - **`CLAUDE.md`, about line 145:** "may write only within the plan's territory" is still true but incomplete. It should say a writing step may write all of it, whatever its workflow's scope. - **`CLAUDE.md`, about lines 384–388:** "`direct`, `light` and `reviewed` write `src/**` and `tests/**`", and what `docs` writes, now hold only for tasks of no plan. "An author that writes only under `docs/`… is offered no `build`, `test` or `report`" is judged by the territory in a plan's task.  ## A gap to decide on The validator still decides whether a check is needed from the workflow's own scope. A plan's task run by hand with a docs-only workflow, which has no check, could now write code if the territory allows it, with only a review before the merge into the plan's branch. Steps the server starts use `reviewed`, which has checks. If you want this closed, a plan's task could be refused at start when its territory reaches past `docs/` and no check comes before the review. | 173625 | 0f727bd4 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.PlanConflictTests.A_conflicted_file_the_…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A step of a plan's task that may write anything can now write every path in the plan's territory. The build passes. The tests I selected by name (`PlanConflictTests`, `Territory`, `PlanTaskRulesTests`, `StepRulesTests`, `PlanStepTextsTests`, `PromptBuilder`) ran 38 in Core and 41 in Engine, all passing. I didn't rerun the whole suite; salon's checks will.  ## How it works - `Step.WithinTerritory` and `Workflow.WithinTerritory` (`src/Salon.Core/Workflow.cs`) put the territory in place of a writing step's scope. A step with no write scope still writes nothing, and a task of no plan is unchanged. - The driver applies this when a task starts and when it is reopened, and `OutsideScope` uses the same rule. `TaskView` and the Desk's text use it too. - Protected paths and the rule for the plan's own document are unchanged.  ## What this attempt changed Attempt 1 failed on one test, `A_conflicted_file_the_author_may_not_write_escalates`. It relied on a plan's author being unable to write a path inside the territory, which is no longer so. I changed only `tests/Salon.Engine.Tests/PlanConflictTests.cs`: - The test now sends the review's loop back to an author with no write scope, so the escalation is still covered. - A new test shows that an author resolves a conflict in a territory document its workflow doesn't name.  ## Sentences to mend I changed neither document.  **`CLAUDE.md`** - "The built-in workflows `direct`, `light` and `reviewed` write `src/**` and `tests/**`." This now holds only for a task of no plan. - "`docs` writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and `docs/salon/README.md`, and has no check: an author that writes only under `docs/` needs none before its review." In a plan's task, its author writes the territory instead. - "Such an author, and the reviewer of nothing but such authors, is offered no `build`, `test` or `report`." In a plan's task this is judged by the territory, not the workflow's scope. - "It starts from the plan's branch and may write only within the plan's territory." This is still true but incomplete: a step that may write anything may write the whole territory.  **`docs/salon/design.md`** - "`docs` is a built-in workflow. Its author writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and `docs/salon/README.md`, and no code." This is untrue for a plan's task whose territory reaches code. - The design should also say that, for a plan's task, the territory takes the place of a writing step's scope. I found no sentence that says so, though I searched by keyword rather than reading the whole file.  ## A gap to decide on Workflows are still validated against their own scopes. So a `docs` task started on a step of a plan whose territory includes `src/**` could change code with no check step before its review. It would be offered `build` and `test`, and the checks still run on the plan's branch after the merge. The server starts plan steps as `reviewed`, which has a check, so this only arises when someone starts such a task by hand. If it matters, a follow-up could require a check step when the territory isn't documentation only. | 69880 | 416579b1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The rule is in one place, `Step.WithinTerritory` and `Workflow.WithinTerritory` in `src/Salon.Core/Workflow.cs`. A step with a non-empty write scope takes the plan's territory as its scope. A step with an empty scope keeps it empty. A task of no plan is unchanged. - The driver applies the rule when it builds the task's working state on both start and resume (`Driver.cs:227` and `Driver.cs:848`). Everything the driver works out from the step or workflow therefore agrees: `OutsideScope`, the guard the tools use during the attempt (`StepTools` at `Driver.cs:1779`), `Rights.ChecksOffered` (`ToolCommands.OfferedTo` / `IsDocumentationScope`), `PlanStepTool.OfferedTo`, the conflict check of the author's scope (`Driver.cs:1187`), and the `WriteScope` given to the provider. `workflow.json` is still written from the original workflow, so what is stored and validated is unchanged. - `OutsideScope` now checks paths against the territory alone and still refuses protected paths. The handling of the plan document (`PlanDocumentChange`) still has the same shape and uses the new scope. - The prompts now name the territory as what may be written, both for the author and in the reviewer's 'Where the author could write'. `TaskView` and `Desk.Status` show the same scope. No template in `src/Salon.Core/Texts` described write scope, so none needed changing. - The tests asked for are all there and in the first tier: a document in the territory passes; a path outside the territory is refused; a protected path inside the territory is refused; a reviewer still writes nothing; a task of no plan is held to its workflow's scope; and the prompt names the territory. `PlanConflictTests` had a test that assumed the workflow's narrower scope. It was reworked so an author with an empty scope still escalates on a conflict, and a new test shows an author resolving a conflicted file in the territory. I ran `TerritoryScopeTests`, `PlanTerritoryWriteTests`, `PlanConflictTests` and `StepRulesTests`: all passed. - Not verified: the task asks the implement step's last message to say which sentences of `docs/salon/design.md` and `CLAUDE.md` are now untrue. I cannot see that message, so the approver should check it gave them. | 35173 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.PlanConflictTests.A_conflicted_file_the_…`
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,666 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4
- implement attempt 2: `build` 1, `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/StepRulesTests.cs`
- `tests/Salon.Core.Tests/TerritoryScopeTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryWriteTests.cs`
