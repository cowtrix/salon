---
task: 20270101-1916-reviewed
address: SAL-TK-1285
workflow: reviewed
steps: SAL-PL-111r
stopped: reviewed
started: 2027-01-01T08:17:02Z
ended: 2027-01-01T08:34:28Z
branch: sal/tk-1285
base: 00f5fb9b64ed1b4a68693ae2e75867fec60fa8e2
tokens: 138807
by-model: claude-opus-5-6=47562, claude-sonnet-5-6=43683
budget: 0
---

# Task 20270101-1916-reviewed

## Task

> Start here. The list is a start, and no limit on where to look.
>
> - `src/Salon.Eval/Cases/review/keys.case.json` and `src/Salon.Eval/Cases/review/report.case.json`: the `description` is the request that the reviewer under test reads. Each begins "Plan this: ...".
> - `src/Salon.Eval/Cases/review/keys/files/docs/salon/plans/EXA-PL-1-live-keys.md` and `src/Salon.Eval/Cases/review/report/files/docs/salon/plans/EXA-PL-1-report-to-a-file.md`: the plans under review. "Decided" in each quotes the request.
> - `src/Salon.Eval/Cases/review/keys/change.diff` and `src/Salon.Eval/Cases/review/report/change.diff`: each adds the same plan as a new file.
> - `src/Salon.Core/Texts/review-plan.md`: the points a plan's reviewer checks. The second point is the rule on small work. Read the points on "Decided" before you judge whether the new words of the request need a line in the plan.
> - `src/Salon.Eval/Cases/README.md`, "Review cases": the rules for a case. A faulty case has exactly one fault, and no text that reaches the agent says whether a case is faulty.
> - `tests/Salon.Eval.Tests/ReviewCaseTests.cs`: holds the cases to those rules.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`, the method `Cannot`: the description of `reason`. `src/Salon.Core/Texts/plan.md`, the paragraph that begins "Where the work is such a task", is what the description must agree with.
>
> Settled:
>
> - In each `description`, keep the words that the plan quotes under "Decided" exactly as they are, so that the quotations stay true. The request must read as a person would write it, and must give no hint of the planted fault.
> - The planted fault of `keys` is that the plan misstates what the code does. The planted fault of `report` is that "Decided" holds a choice about `REPORT_DIR` that the person never made. Leave both exactly as they are.
> - If a plan document changes, make the same change in its `change.diff`, with the line count in the hunk's header right.
> - `src/Salon.Eval/Cases/review/expiry.case.json` needs no change: its plan has two building steps.
> - The description of `reason` serves every step that is offered `cannot_do`. Keep what it says of blocked work, and add the planner's case in a few words.
> - Add no test that restates the new words. The existing tests cover the form of the cases.
>
> It is done when each of the two requests plainly asks for a plan although the work is small, a careful reader finds only the planted fault in each case, the description of `reason` agrees with `plan.md`, and the tests of `tests/Salon.Eval.Tests` and `tests/Salon.Tools.Mcp.Tests` pass. No tool here runs the evals with a real model: say in your account that they were not run.
>
> The step's line, as the user approved it: **Fit evals and cannot_do to small work.** The review cases `src/Salon.Eval/Cases/review/keys.case.json` and `src/Salon.Eval/Cases/review/report.case.json` each hold a plan of one building step and a gate, which `src/Salon.Core/Texts/review-plan.md` now faults unless the person asked for a plan. The `description` of each case says plainly that the person wants a plan although the work is small, so that the planted fault is again the only fault. The plan document of each case, and its copy in the case's `change.diff`, change only where the new words of the request would otherwise make a second fault. The planted faults and the `faulty` lists stay. In `src/Salon.Tools.Mcp/McpToolServer.cs` the description of the `reason` argument of `cannot_do` also says that a planner whose work is a task gives the task's brief there, as `src/Salon.Core/Texts/plan.md` tells the planner.
>
> This is step SAL-PL-111r of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I made `SAL-PL-111r`'s changes: both review cases now ask for a plan although the work is small, and the description of `cannot_do`'s `reason` covers a planner whose work is a task. I ticked the step.  **Changes** - **Review cases:** in `keys.case.json` and `report.case.json`, each `description` now ends with "This is small work, but I want a plan for it, not a task." The words the plans quote under "Decided" are unchanged. - **`cannot_do`:** in `McpToolServer.cs`, the `reason` description keeps the text about blocked work and adds "A planner whose work is a task says so and gives the task's brief." This matches `plan.md`.  The plan documents and `change.diff` files are unchanged. The new sentence is about the form of the work, not a choice about what gets built, so it needs no line under "Decided". The planted faults and `faulty` lists are as they were. All the files I changed are among those the plan lists for the step.  **Checks:** the build passed. The tests in `Salon.Tools.Mcp.Tests` (16) and `Salon.Eval.Tests` (242) passed with the project's usual filter, so tests marked `process`, `slow`, `live` or `flaky` did not run.  **Not verified:** the evals were not run with a real model, because no tool here can do that. Running the two review cases should show each reviewer reporting only its planted fault, with nothing about the plan being too small. | 43683 | 18a673c0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The keys and report evals were not run on a model   No tool or check of this task runs an eval with a real model, so it is not shown that a reviewer now reports only the planted fault. Run the review cases `keys` and `report` of `src/Salon.Eval/Cases/review/` with a real model. Expect each review to fail the plan. For `keys`, the finding should be that `Cache.get` in `src/cache.py` does not check expiry, although the plan says it does. For `report`, it should be that the `REPORT_DIR` entry under "Decided" is not the person's. Neither review should say that the work is a task and not a plan, or that the request's last sentence is missing from "Decided". | 95124 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,085 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 5, `list_files` 2, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 13, `search_files` 8, `list_files` 1, `test` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: The keys and report evals were not run on a model   No tool or check of this task runs an eval with a real model, so it is not shown that a reviewer now reports only the planted fault. Run the review cases `keys` and `report` of `src/Salon.Eval/Cases/review/` with a real model. Expect each review to fail the plan. For `keys`, the finding should be that `Cache.get` in `src/cache.py` does not check expiry, although the plan says it does. For `report`, it should be that the `REPORT_DIR` entry under "Decided" is not the person's. Neither review should say that the work is a task and not a plan, or that the request's last sentence is missing from "Decided"."

## Files reported changed

- `src/Salon.Eval/Cases/review/keys.case.json`
- `src/Salon.Eval/Cases/review/report.case.json`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
