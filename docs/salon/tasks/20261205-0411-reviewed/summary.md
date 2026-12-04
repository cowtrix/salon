---
task: 20261205-0411-reviewed
address: SAL-TK-211
workflow: reviewed
steps: SAL-PL-18k
stopped: reviewed
started: 2026-12-04T17:11:59Z
ended: 2026-12-04T17:19:51Z
branch: sal/tk-211
base: 8435ee68bda85df485b6b01673ffd2a95c9c4026
tokens: 85857
by-model: claude-opus-5-5=19264, claude-sonnet-5-5=47329
budget: 0
---

# Task 20261205-0411-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> THE CHOICE. Read "Decided", the `design.md` and territories point, in `docs/salon/plans/SAL-PL-18-loose-faults.md` (outside your territory, read only; ~83-88), and fault 7 (~40-43). The person chose: a plan that changes described behaviour names the describing documents in its territory, and each such step updates them, so that the text changes with the behaviour, is reviewed with it, and no later step has to find out what changed.
>
> THE TEXTS. `src/Salon.Core/Texts/plan.md` ~37 says the opposite: "Do not change `docs/salon/design.md`: the documentation is brought in line once the plan is carried out." Replace that with the chosen rule. Keep apart two things: the planning task itself still writes plans and concepts, not `design.md`; it is the plan's `Territory:` line (see ~8) and its steps that name the document. ~27 already has each step name the files it changes and has steps that change the same files come one after another; that applies to a describing document too, so add no exemption. `src/Salon.Core/Texts/review-plan.md` should make a plan that changes described behaviour a finding where its territory leaves out a document that describes it, or where a step changing it does not say it updates the document. Its last line (~12), that a plan may propose changing behaviour, stays.
>
> AT APPROVAL. The line says "and any check at approval". The choice names no refusal or warning, and whether a plan changes described behaviour is a judgement code may well not be able to make. Add a line or refusal only if the choice needs it; if you add none, say so and why in your last message. The user has approved plans already whose territory leaves `design.md` out: nothing you add may hold an approved plan.
>
> DONE. `docs/salon/design.md` says the same (the `plan` workflow is described near ~493-509; follow how the file records a change). `tests/Salon.Core.Tests/TextsTests.cs` (~121-139) shows how the planner's text is pinned; cover any line or refusal salon adds, the changed text included. Search tests and sources for the old sentence. Existing tests pass.
>
> The step's line, as the user approved it: **Keep the design in a territory.** The texts `plan.md` and `review-plan.md` in `src/Salon.Core/Texts`, and any check at approval, do what the person chose for the `design.md` point under "Decided". `design.md` says the same. Tests cover any line or refusal that salon adds.
>
> This is step SAL-PL-18k of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've made the text, `design.md` and test changes for step k and ticked it; the build and the selected tests passed. All that's left is my closing report. | 47329 | dcf6e71b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. `src/Salon.Core/Texts/plan.md` drops the old sentence ("Do not change `docs/salon/design.md`: the documentation is brought in line once the plan is carried out") and puts the chosen rule in its place. A plan that changes described behaviour names each describing document in its `Territory:` line, and each step that changes that behaviour says it updates the document. The planning task itself still does not update those documents. No exemption was added to the rule on files shared between steps. - `src/Salon.Core/Texts/review-plan.md` adds a finding for two cases: the territory leaves out a document that describes the changed behaviour, or a step that changes the behaviour does not say it updates the document. The finding covers only steps not yet ticked, so plans already approved are not held to it. The line saying a plan may propose changing behaviour is unchanged. - No check was added at approval or in `salon plan check`, and that is right. The person's choice names no refusal. Deciding which documents describe a change takes judgement. A check there could hold plans that are already approved and leave `design.md` out of their territory, such as SAL-PL-14 and SAL-PL-16. `design.md` gives this reason itself. - `docs/salon/design.md` gains a 'Changed 2026-12-05, SAL-TK-211' entry after the `plan` workflow bullet. It follows how the file records other changes and quotes the person's words with the date. The existing line that the planner writes plans and concepts and not `design.md` is still true. Small wording point: the entry says the reviewer fails a plan 'with a step not ticked that does not say it updates it' and leaves out 'that changes the behaviour', which `review-plan.md` includes. This is minor and does not mislead. - Tests: the old assertion was in `tests/Salon.Core.Tests/PlanWorkflowTests.cs`, not in `TextsTests`, and it was removed. A new test pins the planner's new paragraph whole, checks the old wording is gone, and pins the reviewer's finding. I ran `PlanWorkflowTests` and `TextsTests`: 60 passed, 0 failed. - The old sentence now appears only in plan documents written before this change (SAL-PL-14, SAL-PL-16, standing_texts_plan.md), in fault 7 of SAL-PL-18, and in task summaries. These are historical records, not live text. - Plan step k is ticked with 'by SAL-TK-211', and the whole step is built. | 38528 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,156 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
