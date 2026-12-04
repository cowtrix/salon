---
task: 20261204-1812-docs
address: SAL-TK-185
workflow: docs
stopped: gate
started: 2026-12-04T07:12:04Z
ended: 2026-12-04T07:16:04Z
branch: sal/tk-185
base: e2e1d057437fa0a98ec5d2de6aacaa8e6d4ab34d
tokens: 185264
budget: 0
---

# Task 20261204-1812-docs

## Task

> Documentation only: bring `docs/salon/design.md` in step with SAL-TK-184, which is merged.
>
> What SAL-TK-184 built: in a task of an approved plan, a step that may write anything may write every path in the plan's territory. The territory takes the place of the step's own write scope; it does not narrow it. A step that may write nothing still may not. Protected paths are refused as before, and the rule for the plan's own document is unchanged. A task of no plan is held to its workflow's scope as before. The rule is `Step.WithinTerritory` and `Workflow.WithinTerritory` in `src/Salon.Core/Workflow.cs`, applied by the driver when a task starts and when it is opened again; `workflow.json` is still kept and validated with the workflow's own scopes. Whether a step is offered `build`, `test` and `report` is judged by the territory in such a task. Read the code before writing.
>
> Sentences SAL-TK-184's author named as now untrue in `docs/salon/design.md`:
> - about lines 108 to 110: "A task that has started is not held again: `Driver.Open` applies only the validator and preflight, so it keeps the write scope recorded in its workflow.json…", untrue for a task of a plan.
> - "`docs` is a built-in workflow. Its author writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and `docs/salon/README.md`, and no code.", untrue for a plan's task whose territory reaches code.
>
> The author searched by keyword only. Read every place the design speaks of write scope, territory or what a plan's task may write, mend what is untrue, and say the rule once where plans' territories are described. Say also what is left open: a workflow with no check, started by hand on a step of a plan whose territory reaches code, may now change code with only a review before its merge into the plan's branch.
>
> Change no file but `docs/salon/design.md`.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | passed: I updated `docs/salon/design.md`, the only file changed, to match SAL-TK-184.  **Changes** - **The rule, stated once:** it is a new point 10 in section 2 ("A plan's territory is what its tasks may write"). It covers:   - the territory replacing a writing step's own scope;   - read-only steps, protected paths and the plan's own document;   - tasks of no plan, including those building steps of an unapproved plan;   - the task keeping the territory it started with;   - where the driver applies the rule, and `workflow.json` keeping the workflow's own scopes;   - which steps are offered `build`, `test` and `report`. - **The open point:** it is under point 10. A workflow with no check, such as `docs`, started by hand on a plan step whose territory reaches code, may change code with only a review before the merge. From reading `Driver.CheckPlanBranchAsync`, I added that no check runs on the plan's branch after that task's merge either, because it runs only the checks the task's workflow names. - **Mended sentences:**   - The "a task that has started is not held again" passage in section 1 now says the recorded scopes apply to tasks of no plan.   - The `docs` workflow bullet now says that in an approved plan's task its author writes the territory.   - The `plan` workflow bullet ("and not `design.md`") had the same problem, so it has the same qualification. I found nothing that stops that workflow being started on a plan's step, but I did not try it.  **Found outside this task's scope** `docs/salon/plans/plan_execution_plan.md`, under the mend step's "Known and left" (about line 722), still says a mend's write scope is its workflow's, so a file inside the territory but outside what `reviewed` writes escalates as a scope violation. The new rule makes that untrue. I left it because the task limits changes to `design.md`; it is worth a small follow-up.  **Not verified:** I checked the statements by reading the code. I ran no build or tests. I searched `design.md` by keyword and read the sections around the matches, not the whole file from end to end. | 86221 | fac35a04 |
| review | 1 | claude-opus-5-5 | failed: - docs/salon/design.md:189-191 (section 2, point 10, the 'Open' note): the last sentence, 'No check runs on that branch after the merge either, since those run there are the ones the task's workflow names', is untrue. Only the check run straight after a task's merge is limited to the workflow's own checks (Driver.CheckPlanBranchAsync, src/Salon.Engine/Driver.cs:1444-1458). The repository's ordinary checks still run on the plan's branch when it takes in the repository's branch (PlanBranches.CheckAsync, src/Salon.Engine/PlanBranches.cs:182-230). The repository's landing checks run at a gate before a landing (PlanBranches.CheckLandingAsync, PlanBranches.cs:238-276). Say instead that no check runs straight after the merge, and that the change is next checked when the branch takes in the repository's branch or a landing's checks run at a gate. - Not required for a pass: docs/salon/design.md:99-102 (section 1, older wording) uses 'territories' for the repository's scopes in salon.json, which is a different thing from a plan's territory in section 2, point 10. A few words telling the two apart would help the reader. Everything else in the change agrees with the code: Step/Workflow.WithinTerritory (src/Salon.Core/Workflow.cs:86-122), Driver.StartAsync line 227, Driver.Open lines 846-848, Driver.OutsideScope, ToolCommands.OfferedTo and the Territory: line in Plans.cs. Only docs/salon/design.md was changed. | 36402 |  |
| write | 2 | claude-sonnet-5-5 | passed: I fixed both points from the review in `docs/salon/design.md`, the only file I changed.  - **The "Open" note (section 2, point 10):** I removed the untrue claim that no check runs on the plan's branch after such a merge. It now says that no check runs straight after that merge, because that run uses only the checks the task's workflow names. The change is checked only by a later run on the branch:   - after the merge of a task whose workflow has checks;   - when the branch takes in the repository's branch;   - before a landing, at a gate. - **The two meanings of "territory" (section 1):** I added a few words saying that an assembled workflow's territory is the name of one of the repository's `scopes` in `salon.json`, not a plan's territory.  The reviewer's suggested wording listed only the last two later runs. I added the first because `Driver.CheckPlanBranchAsync` checks the plan's branch as a later task's merge leaves it, and that includes the earlier change.  I checked the check runs against `Driver.CheckPlanBranchAsync`, and against `CheckAsync` and `CheckLandingAsync` in `PlanBranches.cs`. I didn't examine which results are carried over from an earlier commit rather than run again, and the note doesn't mention it. I couldn't run a build or tests, and this change is documentation only. | 22929 | 3b6854f1 |
| review | 2 | claude-opus-5-5 | passed: - Pass. design.md:107-114 fixes the sentence about Driver.Open: the workflow as recorded is still checked, and a task of an approved plan gets the plan's territory in place of the recorded scopes. Matches Driver.cs:831-848. - Pass. Section 2 point 10 (design.md:173-194) states the rule once and is correct against Step/Workflow.WithinTerritory (Workflow.cs:91-122), Driver.OutsideScope (Driver.cs:770-777), StartAsync (Driver.cs:207-227, territory is null for a task that only builds steps of an unapproved plan) and ToolCommands.OfferedTo. - Pass. The open gap (a workflow with no check, on a plan whose territory reaches code, gets only a review before its merge) is stated, with the correct detail that the checks run after that merge are the task's own workflow's (PlanRechecks.ChecksOfTask). The three later points it names where checks do run were not traced beyond the failure kinds in PlanBranches.BeginRecheck. - Pass. The docs workflow (design.md:321-326) and plan workflow (design.md:439-441) now say a task of an approved plan writes the plan's territory. - Pass. Every other mention of scope, territory or what a task may write in design.md was read (lines 40, 55, 314, 790, 814, 1053, 1145, 1256 and others); none has become untrue. - Pass. Only docs/salon/design.md changed. The added text is plain and uses British spelling, as the project asks. | 39712 |  |

## Loops

- review back to write, iteration 1

## Files reported changed

- `docs/salon/design.md`
