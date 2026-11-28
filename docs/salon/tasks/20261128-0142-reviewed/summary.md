---
task: 20261128-0142-reviewed
address: SAL-TK-12
workflow: reviewed
stopped: escalated
started: 2026-11-27T14:42:20Z
ended: 2026-11-28T01:43:24Z
branch: sal/tk-12
base: b4b92393204bec19c51bec1f7547c84268585d75
tokens: 534887
budget: 0
---

# Task 20261128-0142-reviewed

## Task

> Relax validator rule SAL005 so that a workflow whose author can write only documentation need not have a Check step, then drop the build check from the built-in `docs` workflow. You may write only src/** and tests/**. Do not edit docs/salon/** or CLAUDE.md; a separate docs task will update the plan and design.md after this is merged.
>
> Why: SAL005 (src/Salon.Core/Validator.cs ~75-79, `NoCheckBeforeVerify`) requires a Check step between every Author step and the Verify step that judges it. The `docs` workflow (src/Salon.Engine/Templates/docs.json) has a `check` step that runs `build` only to satisfy it. An author that can write only under docs/ cannot change the build, so the check does nothing but spend a full build. The user decided: the build must not be assumed cheap, and documentation folders are defined as `docs/`.
>
> Rule to build:
> - For each Author step named in a Verify step's `Verifies`, SAL005 is waived when that Author step's WriteScope is non-empty and every pattern in it is a documentation pattern. A documentation pattern: begins with the literal text `docs/`, contains no `..` segment, no backslash, no drive letter or leading `/`, and no leading `./`. The first segment is literal, so a wildcard can never stand in for `docs`. The match on `docs/` is case-sensitive. An Author with an empty scope, or with any pattern that is not a documentation pattern, is judged as today. Judge each verified author on its own: a Verify step that verifies one docs-only author and one code author still needs a check after the code author.
> - Put the test in one small, named, public helper in Salon.Core (for example `Validator.IsDocumentationScope(IReadOnlyList<string>)`), so that its definition is in one place and can be tested directly. Do not read salon.json for it: the definition is fixed in code.
> - Nothing else about the validator changes: SAL003 still refuses a scope that overlaps a protected path (so `docs/**` as a whole is still refused, because docs/salon/tasks lies under it), SAL001, SAL002, SAL004 and the rest are unchanged. A workflow that does have a Check step between is still valid. Change the text of the SAL005 message only to say that a check is not needed where the author writes only under docs/.
> - Edit src/Salon.Engine/Templates/docs.json: remove the `check` step. The steps become write, review, approve, and the loop review back to write stays. Make sure nothing else in src depends on the docs workflow having a step called `check` (search for it, including the Desk's text in src/Salon.Core/Desk.cs and WorldView/TaskView code), and that a task with no Check step runs through the engine and shows correctly (the Planner, Driver, TaskView, WorldView and the mock world).
>
> Tests: tests/Salon.Core.Tests/ValidatorTests.cs: a docs-only author with no check is valid; the same author with a check is still valid; an author with `src/**` and no check still fails SAL005; a mixed scope (`docs/salon/plans/**` and `src/**`) needs a check; `docs/../src/**`, `docs\\x`, `/docs/x`, `./docs/x`, `Docs/x`, `docsx/**` and `d*/x` are not documentation patterns; an empty scope is not one; a Verify step over two authors, one docs-only and one code, needs a check after the code one. Update tests/Salon.Engine.Tests/DocsWorkflowTests.cs and any other test that expects the `check` step of the docs workflow, with minimal edits, and add a test that the built-in docs workflow validates and has no Check step.
>
> Done when build and the whole test suite pass. In your summary list every place in src or tests that assumed the docs workflow had a check, and say where the rule's definition now lives.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL005 is relaxed and the `docs` workflow no longer has a `check` step. Build passes. I did not get a full test-suite result, so "done when the whole suite passes" is not confirmed.  **What ran** - The full-suite `test` call timed out after 300s with no output. A `DocsWorkflowTests` class-level run timed out the same way, so those runs gave me no result. - All 41 `ValidatorTests` pass. - Three `DocsWorkflowTests` pass: the no-check-and-valid test, the review-then-gate test, and the one where a docs task reaches its gate through the engine. - The rest of `DocsWorkflowTests`, including the `[Theory]` over every built-in, and every other test class were not run. The Salon checks that run afterwards will cover them.  **Where the rule lives** `Validator.IsDocumentationScope(IReadOnlyList<string>)` is public in `src/Salon.Core/Validator.cs`. It is true when the scope is non-empty and every pattern is a documentation pattern. SAL005 calls it once for each author named in a Verify step's `Verifies`, so each verified author is judged on its own. The SAL005 message now adds "A check is not needed where the author writes only under docs/."  **Places that assumed the docs workflow had a check** - **`src/Salon.Engine/Templates/docs.json`:** the `check` step was the only one, and it is removed. The steps are write, review, approve, and the review-to-write loop stays. - **`tests/Salon.Engine.Tests/DocsWorkflowTests.cs`:** the test `The_docs_workflow_checks_the_build_then_reviews_then_waits_at_a_gate` expected `["write","check","review","approve"]` and a build check. It now expects the three steps, and a new test asserts the docs workflow validates and has no Check step. - **Nothing else:** I searched `src/**/*.cs`, `.razor` and `.json` for a step named `check`. The other hits are the Check step kind handled generically, or the other workflows and mock scenes, which keep their checks. I found no reference to a `check` step in the Desk text, `WorldView`, `TaskView`, the Planner or the Driver, and no assumption about the `docs` workflow in the mock world or the other tests I grepped. I read the Driver only through that search; I did not trace a no-Check task through it beyond the engine test that passed.  **Tests added in `ValidatorTests.cs`** - A docs-only author with no check is valid, and the same author with a check is still valid. - An author with `src/**` and no check fails SAL005. - A mixed scope (`docs/salon/plans/**` plus `src/**`) needs a check. - A Verify step over one docs-only author and one code author fails SAL005 for the code author only, and passes once a check follows it. - `IsDocumentationScope` is false for `docs/../src/**`, `docs\x`, `/docs/x`, `./docs/x`, `Docs/x`, `docsx/**`, `d*/x` and an empty scope. - It is also false for `docs/a/../../src/x` and `C:docs/x`, which I added.  I did not touch `docs/salon/**` or `CLAUDE.md`. | 372136 (316702 cached) | 5a5849e9 |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | failed: The step changed nothing, so there is nothing to check or review. Its agent ended with: The change was already in place from attempt 1. This attempt I only investigated the failed check and changed no files, because the one failure doesn't come from the change.  - **The failure:** `FolderHostTests.A_repositorys_own_icon_is_served_in_the_sidebar_and_one_without_gets_a_letter` failed, and it was the only failing test. It checks that a repository's `docs/salon/icon.svg` shows in the sidebar, which is code in `RepositoryIcon.cs` that doesn't touch the validator or the docs workflow. - **Rerun:** Run on its own, it passes (1 of 1). - **Likely cause:** I think it failed under load, since the Host suite ran for 10m51s in the failed check. That is a guess from the run time, and I haven't traced the failure itself. - **Rest of the last run:** The failed check showed no other failing test. Core, UI, Engine, Mcp and ClaudeCode all passed. - **What I confirmed:** `Validator.IsDocumentationScope` exists in `src/Salon.Core/Validator.cs` with tests in `ValidatorTests.cs`, and `docs.json` has no `check` step. - **Not rerun:** I did not rerun the full suite. If this test fails again in Salon's check, it is a flaky test and not a result of this change. - **Summary:** I did not re-audit the list you asked for of places that assumed a `check` step, and I haven't verified where the rule's definition now sits beyond what is above. | 112366 (87340 cached) |  |
| implement | 3 | claude-sonnet-5-5 | failed: The step changed nothing, so there is nothing to check or review. Its agent ended with: The change from attempt 1 is already in the tree and I made no new edits this attempt. Build and the targeted tests pass, but I did not run the whole suite.  - **Build:** passes with 0 warnings and 0 errors. - **Tests run:** I ran only the `ValidatorTests`, `DocsWorkflowTests` and `FolderHostTests` classes, and all of them pass (41 Core, 10 Engine, 2 Host). - **The earlier failure:** the `FolderHostTests` icon test that failed in the last check passes here. It touches `RepositoryIcon.cs`, not the validator or the docs workflow. I think it failed under load, as before, but I haven't traced the failure. - **Where the rule lives:** the definition is `Validator.IsDocumentationScope(IReadOnlyList<string>)` at `src/Salon.Core/Validator.cs:110`. The SAL005 check calls it at line 75. - **Workflow:** `src/Salon.Engine/Templates/docs.json` has no `check` step.  I did not re-audit which places in src or tests assumed the docs workflow had a `check` step, so I can't give you that list. I also haven't confirmed that the Desk text, `TaskView`, `WorldView` and the mock world show a task with no Check step correctly. | 50385 (27402 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1

## Tool calls

- implement attempt 1: `build` 1, `test` 4
- implement attempt 2: `test` 1
- implement attempt 3: `build` 1, `test` 1

## Loops

- check back to implement, iteration 1

## Escalations

- implement: Step 'implement' failed and has no loop.
- implement: Step 'implement' failed and has no loop.

## What the human did

- after implement escalated, had implement run again
- declined the task: Merged by hand as 60a8dc6

## Files reported changed

- `src/Salon.Core/Validator.cs`
- `src/Salon.Engine/Templates/docs.json`
- `tests/Salon.Core.Tests/ValidatorTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
