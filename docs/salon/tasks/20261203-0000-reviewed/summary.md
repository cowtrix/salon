---
task: 20261203-0000-reviewed
address: SAL-TK-111
workflow: reviewed
steps: SAL-PL-7a
stopped: reviewed
started: 2026-12-02T13:00:02Z
ended: 2026-12-02T13:05:08Z
branch: sal/tk-111
base: 7c3a39c06f295d49ae4391e79a1bf678747e82f1
tokens: 44491
budget: 0
---

# Task 20261203-0000-reviewed

## Task

> Change the planner's words so that it asks what is worth asking. The exact new text is in `docs/salon/plans/SAL-PL-7-planner-follow-ups.md` under "The words of the planner"; the person approved it as shown, so copy it word for word. The plan wraps it across lines and quotes it with `>`; in the text files keep each paragraph on one line, as those files do now, with single spaces where the plan wraps, and keep the backticks around `meanwhile`.
>
> All three files are in `src/Salon.Core/Texts/`:
> 1. `plan.md`: replace the whole paragraph under the heading "## What is the person's to decide" with the plan's paragraph (it begins "Ask the person what only they can settle:"). The heading stays.
> 2. `questions.md`: after the sentence "Read the request and the code first, and ask only what neither tells you." add "Ask only where the answer changes the plan and a wrong guess would be costly to undo." In the `{{choose}}` paragraph, replace "Set `meanwhile` where the plan may be written on the elevated option before the person answers." with "Where you elevate an option, set `meanwhile`, unless a plan written on it would be wasted were the person to choose otherwise." Leave the `{{...}}` placeholders and the rest as they are.
> 3. `review-plan.md`: in the bullet beginning "\"Decided\" holds only", keep everything up to and including "a choice that was the person's and was not put to them:" and replace the list after that colon with the plan's words (from "a setting, command or file the plan adds" to "costly to undo.").
>
> Nothing of the replaced wording may remain. Change no other wording (the "The author's choices" bullet in `plan.md` is not among what the plan replaces), do not edit `docs/salon/design.md`, and do not touch the `meanwhile` parameter description in `src/Salon.Tools.Mcp/McpToolServer.cs`, which the plan does not name.
>
> Tests: `tests/Salon.Core.Tests/PlanWorkflowTests.cs` (there is another file of that name in `Salon.Engine.Tests`; the Core one holds these assertions). The test around lines 96-105 asserts the old sentences from `plan.md` and `review-plan.md`; update those assertions to the new words and add ones so that a test finds each of the new texts: the whole `plan.md` paragraph, both `questions.md` sentences, and the new `review-plan.md` list. It is also worth asserting that the replaced sentences are gone. Check how that test file reaches the texts (`StepLibrary.Find(...).Role`, `Texts.Template(...)`) and use whichever actually includes `questions.md`. Search the tests for any other assertion on the old wording.
>
> Done when: the three files carry the words exactly, none of what they replace is left, the tests find each, and the build and tests pass.
>
> The step's line, as the user approved it: The planner asks what is worth asking. `plan.md`, `questions.md` and `review-plan.md` say what "The words of the planner" gives, word for word, and nothing of theirs that it replaces. Tests in `PlanWorkflowTests` find each.
>
> This is step SAL-PL-7a of the plan in docs/salon/plans/SAL-PL-7-planner-follow-ups.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've made the three text changes and updated the tests; the build and the selected tests pass, and step `a` is ticked. I'm writing up the result now.  I replaced the planner's wording in `src/Salon.Core/Texts/` with the approved text from "The words of the planner", one line per paragraph:  - **`plan.md`:** the whole paragraph under "What is the person's to decide" is replaced; the heading stays. - **`questions.md`:** I added the "Ask only where the answer changes the plan…" sentence and replaced the `meanwhile` sentence. The `{{...}}` placeholders are unchanged. - **`review-plan.md`:** the list after "was not put to them:" is replaced.  **Tests:** in `tests/Salon.Core.Tests/PlanWorkflowTests.cs`, the existing test now finds the whole new `plan.md` paragraph and the new `review-plan.md` list, and checks that the replaced phrases are gone. A new test, `A_step_that_may_ask_is_told_to_ask_only_what_is_worth_asking`, reads `Texts.Template("questions")` and does the same for both `questions.md` sentences. My search of `tests/` for the old wording found assertions only in `PlanWorkflowTests.cs`.  **Verification:** `dotnet build` passed. A run selecting `PlanWorkflowTests`, `QuestionRoundTests`, `QuestionToolTests`, `TextsTests` and `PromptBuilderTests` passed (45 in Core, 14 in Engine). I didn't run the full suite; salon's check step does that. How a real planner behaves with the new words isn't tested here.  As instructed, I left `docs/salon/design.md`, the "The author's choices" bullet in `plan.md` and the `meanwhile` parameter description in `McpToolServer.cs` unchanged. I didn't check whether that description or the design still agrees with the new words. | 30645 | 8bd174d3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 13846 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,213 tests passed

## Tool calls

- implement attempt 1: `test` 1, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/questions.md`
- `src/Salon.Core/Texts/review-plan.md`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
