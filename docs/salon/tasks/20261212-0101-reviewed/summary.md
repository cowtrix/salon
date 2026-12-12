---
task: 20261212-0101-reviewed
address: SAL-TK-334
workflow: reviewed
steps: SAL-PL-28a
stopped: reviewed
started: 2026-12-11T14:01:30Z
ended: 2026-12-11T14:19:24Z
branch: sal/tk-334
base: 54b0fb6c15a089f40a996c98513b4da45a225d59
tokens: 145114
by-model: claude-opus-5-5=20600, claude-sonnet-5-5=103914
budget: 0
---

# Task 20261212-0101-reviewed

## Task

> This is step a of plan SAL-PL-28 (`docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`): a reviewer is to see what the author says it did.
>
> Today `PromptBuilder.Build` (`src/Salon.Core/PromptBuilder.cs`) ends a prompt with "## Result of step `x`" only for the steps named in `step.Inputs` (the loop near the end of `Build`, over `state.Results`). The `review` step of `reviewed.json`, `docs.json` and `plan.json` (`src/Salon.Engine/Templates/`) names the author's step in `Verifies` and has no `Inputs`, and so does a Verify step of an assembled workflow whose document names no inputs (`src/Salon.Core/Assembly.cs`). So the reviewer never sees the author's account.
>
> Wanted:
> - Every Verify step is also given the result of each step in its `Verifies` that has one in `state.Results`, in the same fenced form, beside its `Inputs`. No result appears twice, also where a step is in both lists. A step that is not a Verify step is unchanged.
> - Make this in `PromptBuilder` only. Do not add `inputs` to the templates or to `Assembly.Build`: the rule in one place also reaches `plan.json`, repositories' own workflows and the stored workflows of tasks under way. The review cases under `src/Salon.Eval/Cases/review/` that hold no `results` must stay valid.
> - Tests in `tests/Salon.Core.Tests/PromptTests.cs` find the author's last result in the reviewer's prompt for the `reviewed`, `docs` and `plan` workflows and for an assembled workflow whose Verify step names no `inputs`. Cover too that a result named in both lists appears once.
> - `docs/salon/manual/workflows.md` (it says near "A failed check is told" what a reviewer is told of checks, and nothing of accounts) and "A step's prompt" in `docs/salon/design.md` say that a reviewer is given the result of each step it verifies.
>
> Out of scope, as later steps of the plan do them: giving an author its last account, showing earlier reviews, and the file of changes since the last review. No new event.
>
> Done when the project builds, the tests pass and both documents say what a reviewer is given.
>
> The step's line, as the user approved it: **A reviewer gets the author's account.** In `src/Salon.Core/PromptBuilder.cs`, every Verify step is given the result of each step it verifies that has one, beside the results of its `inputs`, and no result twice. Tests in `tests/Salon.Core.Tests/PromptTests.cs` find the author's last result in the reviewer's prompt for the `reviewed`, `docs` and `plan` workflows and for an assembled workflow whose Verify step names no `inputs`. `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` say what a reviewer is given.
>
> This is step SAL-PL-28a of the plan in docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A reviewer is now given the author's account: every Verify step gets the result of each step it verifies, beside its `inputs`, with no result twice. The project builds, and the tests I selected by name pass (Core, Eval and Engine). I did not run the whole first tier or the process tier.  - **The fix:** it is only in `src/Salon.Core/PromptBuilder.cs`. A step that is not a Verify step is unchanged, and no template, `Assembly.Build` or event changed. - **Documents:** `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` now say what a reviewer is given. SAL-PL-28a is ticked in the plan. - **New tests:** `PromptTests` covers the `reviewed`, `docs`, `plan` and assembled workflows, and a result named in both lists. They read the built-in templates from `src/Salon.Engine/Templates/`, so I added no project reference. - **Changed tests:**   - The test that a result is shown only as an input now uses an author step, since a reviewer no longer needs the input.   - The exact-prompt test for a reviewer no longer includes a finished author, so it still covers only the diff, checks and verdict.   - `ReviewCaseTests.A_case_of_a_plan_review_is_given_the_prompt_of_a_real_one` now gives the case the same result its scripted author says.  **For the plan's owner:** the review eval cases that hold no `results` are still valid, but their prompts now lack the author's account that a real review gets. The evals therefore don't yet measure how a reviewer uses it. Adding `results` to those cases would close the gap, but it changes their marks and so affects the pinned baseline, so I left them alone. | 73811 | cee32e6a |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Engine.Tests.PromptAndScratchTests.The_reviewer_is_gi…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A reviewer is now given the result of each step it verifies, alongside that step's `inputs`, with no result shown twice. The build passes, and so do the tests I ran by name (the prompt, driver, review case and `PromptAndScratchTests` classes). I didn't run the whole suite.  **What the last check failed on:** `PromptAndScratchTests` still asserted that the reviewer is *not* given the author's account, which is the behaviour this step changes. I removed that line and renamed the test to `The_reviewer_is_given_the_description_and_the_check_results`.  **What the change covers:** - **Code:** the rule is in `src/Salon.Core/PromptBuilder.cs` only. Templates and `Assembly.Build` are unchanged. - **Tests:** `PromptTests.cs` checks the `reviewed`, `docs`, `plan` and assembled workflows, and that a result in both lists appears once. - **Documents:** `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` say what a reviewer is given.  Step a of the plan was already ticked, so there was nothing more to mark. | 30103 | c8eddcf2 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No faults found. `src/Salon.Core/PromptBuilder.cs:312`: a Verify step now gets the results of its `Inputs` and its `Verifies` merged with `Union`, so no result appears twice. Each is shown only if `state.Results` holds it, in the same fenced form as before. A step that is not a Verify step still gets only its `Inputs`. The templates and `Assembly.Build` are not changed, and no review case under `src/Salon.Eval/Cases/review/` is changed. - `tests/Salon.Core.Tests/PromptTests.cs`: the theory covers the `reviewed`, `docs` and `plan` workflows and an assembled workflow with no `inputs`. It first checks the reviewer has no `Inputs`, then checks the author's last account (attempt 2) ends the prompt and the first account does not appear. It would fail without the change. The test that a result named in both lists appears once would fail if the two lists were simply joined. Reading the templates from disk by finding `Salon.slnx` follows what other tests in that project already do (`AgentsFileTests`, `TestTierTests`). - Changes to existing tests are justified. The exact-prompt verifier test dropped its `implement` result, because that result would now be added to the prompt. The engine test dropped its old assertion that the reviewer is not given the author's account. The plan-review eval test now gives both the real run and the probe the same author result, so their prompts still match. - The added text in `docs/salon/manual/workflows.md` (after the lines on checks) and item 9 of "A step's prompt" in `docs/salon/design.md` both say a reviewer is given the result of each step it verifies, once. Step a is ticked in the plan's document, and the whole step is built. - I did not run the tests myself. I relied on salon's checks: the build passed and 7,848 tests passed. | 41200 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Engine.Tests.PromptAndScratchTests.The_reviewer_is_gi…` and 1 more. It was run twice: Salon.Engine.Tests.PromptAndScratchTests.The_reviewer_is_given_the_description_and_the_check_results_but_not_the_authors_account alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,848 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1
- implement attempt 2: `build` 1, `test` 1, 1 refused

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 2: `plan_step` refused once: "Step a is ticked already."
- review finding: review attempt 1: passed with findings: "- No faults found. `src/Salon.Core/PromptBuilder.cs:312`: a Verify step now gets the results of its `Inputs` and its `Verifies` merged with `Union`, so no result appears twice. Each is shown only if `state.Results` holds it, in the same fenced form as before. A step that is not a Verify step still gets only its `Inputs`. The templates and `Assembly.Build` are not changed, and no review case under `src/Salon.Eval/Cases/review/` is changed. - `tests/Salon.Core.Tests/PromptTests.cs`: the theory covers the `reviewed`, `docs` and `plan` workflows and an assembled workflow with no `inputs`. It first checks the reviewer has no `Inputs`, then checks the author's last account (attempt 2) ends the prompt and the first account does not appear. It would fail without the change. The test that a result named in both lists appears once would fail if the two lists were simply joined. Reading the templates from disk by finding `Salon.slnx` follows what other tests in that project already do (`AgentsFileTests`, `TestTierTests`). - Changes to existing tests are justified. The exact-prompt verifier test dropped its `implement` result, because that result would now be added to the prompt. The engine test dropped its old assertion that the reviewer is not given the author's account. The plan-review eval test now gives both the real run and the probe the same author result, so their prompts still match. - The added text in `docs/salon/manual/workflows.md` (after the lines on checks) and item 9 of "A step's prompt" in `docs/salon/design.md` both say a reviewer is given the result of each step it verifies, once. Step a is ticked in the plan's document, and the whole step is built. - I did not run the tests myself. I relied on salon's checks: the build passed and 7,848 tests passed."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
- `tests/Salon.Eval.Tests/ReviewCaseTests.cs`
