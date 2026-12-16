---
task: 20261216-1228-reviewed
address: SAL-TK-466
workflow: reviewed
steps: SAL-PL-39c
stopped: reviewed
started: 2026-12-16T01:28:57Z
ended: 2026-12-16T01:37:14Z
branch: sal/tk-466
base: 364bcc5fad992b1c14e6d829a1407e28d5eadff1
tokens: 202493
by-model: claude-opus-5-5=36953, claude-sonnet-5-5=128587
budget: 0
---

# Task 20261216-1228-reviewed

## Task

> Give a step a one-word title that the page shows in place of its long role text. The agent still receives the role text.
>
> The titles, by library step: `implement` and `implement-contained` Implementer; `write` Writer; `review`, `review-docs` and `review-plan` Reviewer; `confirm` Verifier; `plan` Planner; `check` and `approve` none.
>
> Code:
> - `src/Salon.Core/Workflow.cs`: `Title` on `Step`, beside `Role`; JSON name `title`. `src/Salon.Core/StepLibrary.cs`: `Title` on `LibraryStep`.
> - `src/Salon.Core/SalonJson.cs`: a workflow's `step` may give `title`; where it names a library step and sets none, the library's title is filled in, as `role` is (about lines 125-133). `Title` stays out of the null check on a step's fields (about line 57), so a step with no title is allowed. Make sure an explicit `"title": null` does not break the validator or the page. An assembled step may not give its own title (`AssembledStepGives` already refuses unknown keys), and gets the library's.
> - `src/Salon.Core/Validator.cs`: refuse a title with white space in it, naming the step.
> - `src/Salon.Core/PromptBuilder.cs` is unchanged: it reads `Role` only.
> - `src/Salon.UI/Components/StepDetail.razor` (about line 21): show the title where it shows `Role`, with `LongText` of the role behind it. A step with no title shows the step kind's label (`Format.Label(Step.Step.Kind)`) and still offers its role as now. This covers hand-written steps and tasks that started before this change.
> - Read the built-in workflows under `src/Salon.Engine/Templates/` to see that each library step gets its title. Do not write `docs/salon/workflows/**`.
> - The steps in `src/Salon.Mock/Scenes.cs` are written by hand and name no library step. Give titles to some of the `plans` scene's steps (and leave some without), so that both forms can be looked at.
>
> Docs: `docs/salon/manual/workflows.md` (the `title` field), `docs/salon/design.md` where it describes a step's fields, and any concept under `docs/salon/concepts/` that lists them.
>
> Tests (first tier) catch: a workflow whose `step` names a library step and shows no title on the page; a title of two words accepted; a hand-written step with no title that loses its role on the page; a changed agent prompt (the prompt of a step holds its role text and not its title).
>
> Then build, and use `look` on the `plans` scene at a step's detail. Say in your account what you saw.
>
> The step's line, as the user approved it: **Role titles as a `Title` field.** `src/Salon.Core/Workflow.cs` defines `Title` on `Step` and `src/Salon.Core/StepLibrary.cs` on `LibraryStep`, with Implementer for `implement` and `implement-contained`, Writer for `write`, Reviewer for `review`, `review-docs` and `review-plan`, Verifier for `confirm`, Planner for `plan`, and none for `check` and `approve`. `src/Salon.Core/SalonJson.cs` reads `title` from a workflow's `step` and fills it from the library where the step names one and sets none, as it fills `role`. `src/Salon.Core/Validator.cs` refuses a title with white space in it, naming the step. `PromptBuilder.cs` is unchanged: the agent still receives `Role`. `src/Salon.UI/Components/StepDetail.razor` shows the title where it showed `Role`, with `LongText` of the role behind it, and the step kind's label where there is no title. The built-in workflows under `src/Salon.Engine/Templates/` are read to see that each library step gets its title; `docs/salon/workflows/**` is not written. The step updates `docs/salon/manual/workflows.md` (the `title` field) and `docs/salon/design.md` where it describes a step's fields, and any concept that lists a step's fields. Looked at with `look` in the `plans` scene. Tests catch a workflow whose `step` names a library step and shows no title on the page, a title with two words accepted, a hand-written step with no title that loses its role on the page, and an agent's prompt that changed (the prompt of a step holds its role text and not its title).
>
> This is step SAL-PL-39c of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A step can now have a one-word title, and the step detail on the page shows it in place of the long role text. The role opens from it, and agents' prompts are unchanged. I ticked SAL-PL-39c.  **What changed** - `Step` and `LibraryStep` have a `Title`, set for each library step as you listed. `check` and `approve` have none. - A workflow file's `step` may give `title`. Otherwise a step naming a library step gets the library's title. An explicit `"title": null` means no title and passes the validator. - The validator refuses a title with white space in it and names the step. Assembled steps still cannot give their own title. - In `StepDetail.razor`, a titled step shows the title as a button that opens the role. An untitled step shows its kind label, then the role as before. - All the built-in workflows name library steps, so each agent step gets its title. I did not write `docs/salon/workflows/**`. - In the `plans` scene, the two tasks under the running plan now have a titled `implement` step and an untitled `review` step. - I documented `title` in `docs/salon/manual/workflows.md` and `docs/salon/design.md`. No concept lists a step's fields, so none changed.  **Checks** - The build passes, and the selected first-tier tests pass. I did not run the process tier. - I added tests for the title on the page, two-word titles, a null title and the prompt. I updated the existing untitled-step test in `PageTests.cs`. - I added no package or project references.  **What I saw with `look`** (list skin, `plans` scene, task "Upload progress") - `implement` showed "Implementer" under Role as a small button. Clicking it opened a "Role" dialog reading "Implement the task." - `review`, which has no title, showed "Review" under Role with "Review the change." beneath it. | 128587 | 48518dfe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Every part of SAL-PL-39c is built and covered by tests   `Title` is on `Step` (left out of the JSON when null) and on `LibraryStep`, with the titles as listed and none for `check` and `approve`. `SalonJson.TakeFromLibrary` fills in the title when the step has no `title` key. An explicit `"title": null` stays null, and a test shows the validator accepts it. `Title` is left out of the null check. An assembled step that gives `title` is still refused by `AssembledStepGives`. The validator names the step when a title has white space in it. `PromptBuilder` is unchanged. `StepDetail.razor` shows the title as the `ClosedLabel` of `LongText`; an untitled step shows `Format.Label(Kind)` and then the role as before. No built-in template under `src/Salon.Engine/Templates/` sets `role` or `kind`, so every library step gets its title. No concept lists a step's fields. The four requested tests are present: a page test that parses a library step and checks the title and dialog, a theory with a space and a tab, the updated untitled-step page test, and a prompt test. - note: Small doc comment left stale on ParseAssembled   In `SalonJson.cs`, the comment on `ParseAssembled` (line 36) still says an assembled step "gives no kind or role". It now also gives no title. The behaviour is right, so this does not block. - unverified: Couldn't reach the step detail with look   After building, I looked at `plans` at DEM-PL-2 and saw the plan with its running steps. My click to open a task's step was refused because the selector was wrong, so I did not see the step detail myself. What the author saw (Implementer as a button that opens the role, Review with its role beneath) agrees with the bUnit tests. | 73906 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,775 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `look` 6, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 2

## Friction

- refused: implement attempt 1: `look` refused once: "Give a view: the name of what the project is to serve."
- review finding: review attempt 1: passed with findings: "- note: Every part of SAL-PL-39c is built and covered by tests   `Title` is on `Step` (left out of the JSON when null) and on `LibraryStep`, with the titles as listed and none for `check` and `approve`. `SalonJson.TakeFromLibrary` fills in the title when the step has no `title` key. An explicit `"title": null` stays null, and a test shows the validator accepts it. `Title` is left out of the null check. An assembled step that gives `title` is still refused by `AssembledStepGives`. The validator names the step when a title has white space in it. `PromptBuilder` is unchanged. `StepDetail.razor` shows the title as the `ClosedLabel` of `LongText`; an untitled step shows `Format.Label(Kind)` and then the role as before. No built-in template under `src/Salon.Engine/Templates/` sets `role` or `kind`, so every library step gets its title. No concept lists a step's fields. The four requested tests are present: a page test that parses a library step and checks the title and dialog, a theory with a space and a tab, the updated untitled-step page test, and a prompt test. - note: Small doc comment left stale on ParseAssembled   In `SalonJson.cs`, the comment on `ParseAssembled` (line 36) still says an assembled step "gives no kind or role". It now also gives no title. The behaviour is right, so this does not block. - unverified: Couldn't reach the step detail with look   After building, I looked at `plans` at DEM-PL-2 and saw the plan with its running steps. My click to open a task's step was refused because the selector was wrong, so I did not see the step detail myself. What the author saw (Implementer as a button that opens the role, Review with its role beneath) agrees with the bUnit tests."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/StepLibrary.cs`
- `src/Salon.Core/Validator.cs`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Core.Tests/StepLibraryTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
