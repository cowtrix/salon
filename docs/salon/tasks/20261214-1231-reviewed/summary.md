---
task: 20261214-1231-reviewed
address: SAL-TK-382
workflow: reviewed
steps: SAL-PL-30j
stopped: reviewed
started: 2026-12-14T01:31:52Z
ended: 2026-12-14T01:54:52Z
branch: sal/tk-382
base: ca3e2785cedee80f964034fe89f0de8bf65173c5
tokens: 550371
by-model: claude-opus-5-5=182373, claude-sonnet-5-5=185625
budget: 0
---

# Task 20261214-1231-reviewed

## Task

> Teach the agent texts to plan with choices: do what the step's line says. Read the plan first, `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md` ("Decided", "What the check proves", "The author's choices"). Every other step before the last gate is merged, so write of what the code now does.
>
> Take the forms of the lines from the code, not from memory of the plan: `src/Salon.Core/PlanChoices.cs` (choice lines, options, `Why:`, `Does:`, `unawaited`, and what is refused) and `src/Salon.Core/GateLines.cs` (the three `Read:` forms); SAL-CN-7, SAL-CN-8 and SAL-CN-10 in `docs/salon/concepts` describe them. An agent that reads only `plan.md` must be able to write lines that `salon plan check` accepts.
>
> In `src/Salon.Core/Texts/`, look beyond the four files the line names: among others `owner-tool-show-at-gate.md` and `owner-tool-brief.md` (new or changed by this plan), `desk*.md`, `mend-landing.md` and `step-place-*.md` speak of gates or plans. Change only those that tell an agent how a plan is written, or what a brief may say. The repository's branch has changed `plan.md` and `review-plan.md` since this plan was written: keep what they say now about questions.
>
> `review-plan.md` gets only what code cannot find, so repeat nothing that `salon plan check` refuses. In `docs/salon/design.md`, update the two bullets of section 3 that the line names.
>
> Done when the changed texts pass `TextRulesTests` and follow `docs/salon/styles/language.md`, no new test is added, and the build and tests pass.
>
> The step's line, as the user approved it: **The texts plan with choices.** `plan.md`, `owner.md`, `owner-tool-propose-change.md`, `review-plan.md` and any other text in `src/Salon.Core/Texts/` that tells an agent how a plan is written say: a gate's line never sends the person elsewhere to read or to tick; what is to be read is a `Read:` line, a decision is a choice line, and steps of other plans done by the plan are a choice of ticks, in the forms SAL-PL-30a defines. `plan.md` says that a plan holds a choice only where work must come before the answer, that every other question is asked while planning, and that every step whose work depends on a choice waits on the choice. The owner's brief gives no answer of a choice that the step does not wait on. `review-plan.md` gives a plan's reviewer only what code cannot find: a step that would be built differently by another answer and does not wait on the choice, a choice marked `unawaited` that a step depends on, and a choice whose answer the person could have given while the plan was written. The step updates the bullets of section 3 of `docs/salon/design.md` on the `plan` workflow and on SAL-TK-211. The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No new test.
>
> This is step SAL-PL-30j of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The agent texts for `SAL-PL-30j` are written and the step is ticked. The build passes, and so do the tests I ran by name (`TextRulesTests`, `TextsTests`, `PlanWorkflowTests` and the tests matching `Owner`). I did not run the whole suite; salon's check does that. No test was added.  **What changed** (in `src/Salon.Core/Texts/` unless noted): - **`plan.md`** has two new sections. They say that a gate never sends the person elsewhere, give the `Read:` forms, and explain how to write a choice line and a choice of ticks. They also say when a plan may hold a choice and that dependent steps wait on it. - **`owner.md` and `owner-tool-propose-change.md`** carry the gate rule and the line forms. The tool text also warns that a replaced step loses the lines beneath it unless they are repeated. - **`owner-tool-brief.md`** says a brief gives no answer of a choice the step does not wait on. - **`review-plan.md`** has four new points: a gate line that sends the person elsewhere, plus the three cases code cannot find. I also added that a choice line, and a step waiting on it, is not a missing answer. Without that, the existing rule would have failed every plan that holds a choice. - **`docs/salon/design.md`** section 3 is updated in both bullets. The step's line did not say what the SAL-TK-211 bullet should say. I added what the plan reviewer now judges about gates and choices, so please check that reads as intended.  **Left unchanged:** `owner-tool-show-at-gate.md` covers what the owner adds at a gate, not how a plan is written, and it already gives the forms. The `desk*`, `mend*` and `step-place*` texts do not tell an agent how to write a plan.  **Not verified:** I checked the forms against the parsing code, but did not run `salon plan check` on a plan written from the new `plan.md`.  **Outside this step:** `docs/salon/concepts/SAL-CN-10-gate.md` still says "The page does not yet show or take answers." `SAL-PL-30e` has built that, so the sentence should be removed. | 145083 | 9bf7df10 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - `src/Salon.Core/Texts/plan.md:29` still defines the mark `human` as "for work that the person is to do or decide". The new section at line 52 says that what the person is to decide is a choice line. The two contradict each other. A planner can follow line 29 and write a decision as a `human` step, which `salon plan check` does not refuse, so the decision never becomes a choice. Correct line 29 so that `human` is for work that the person is to do, and a decision is a choice. - `src/Salon.Core/Texts/plan.md:68-70` does not say that a choice takes none of a step's marks. It says only that a choice has no size and no parts, and that the braces contain `choice` and one of `after` or `at`. `Plans.CheckChoices` (`src/Salon.Core/PlanChoices.cs:179`) also refuses `human`, `spends`, `gate` and `plan` on a choice. Because line 29 gives `human` to what the person decides, `{after c; human; choice}` is a likely thing to write, and it is refused. The task asks that an agent that reads only `plan.md` can write lines that the check accepts. Say that the only other mark a choice may have is `unawaited` (or `dropped`). - `src/Salon.Core/Texts/plan.md:66`, "A plan holds a choice only where work must come before the answer", breaks rule 4 of part 3 of `docs/salon/styles/language.md`: use "hold" only for a gate, and otherwise say "contains". `TextRulesTests` does not catch this, but the task is done only when the texts follow `language.md`. The word in the literal form `added lines holding` is correct and must stay. - `src/Salon.Core/Texts/plan.md:70`, "In the braces, write `choice`, and write one of `after` or `at`", joins two instructions with "and". Rule 8 of part 3 of `docs/salon/styles/language.md` forbids this. Make it two sentences. - For information, not a reason for the failure: I compared the `Read:`, option, `Why:` and `Does:` forms in `plan.md` and `owner-tool-propose-change.md` with `PlanChoices.cs`, `GateLines.cs` and `PlanChanges.cs`, and they match. The additions to `review-plan.md`, `owner.md`, `owner-tool-brief.md` and both bullets of section 3 of `design.md` say what the step asks. `TextRulesTests` and `TextsTests` pass (42 tests). I did not run `salon plan check` on a plan written from the new text, because I have no shell. - For information, outside this step's line: `docs/salon/concepts/SAL-CN-10-gate.md:47` still says that the page does not yet show or take answers, as the author reported. SAL-PL-30e built that, so the sentence is out of date. | 225812 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The review's four findings on `plan.md` are fixed, the build and selected tests pass, and I'm now writing the final report.  `SAL-PL-30j` is done and ticked: the agent texts now say how to plan with choices. After the last changes, the build passes and so do the tests I ran by name (`TextRulesTests`, `TextsTests`, `PlanWorkflowTests` and those matching `Owner`). I did not run the whole suite, which salon's check does. No test was added.  **What changed** (in `src/Salon.Core/Texts/` unless noted): - **`plan.md`** has two new sections:   - A gate never sends the person elsewhere, with the `Read:` forms.   - How to write a choice line and a choice of ticks, when a plan may contain a choice, and that dependent steps wait on it. - **`owner.md` and `owner-tool-propose-change.md`** carry the gate rule and the line forms. The tool text also warns that a replaced step loses the lines beneath it unless they are repeated. - **`owner-tool-brief.md`** says a brief gives no answer of a choice the step does not wait on. - **`review-plan.md`** has four new points: a gate line that sends the person elsewhere, plus the three cases code cannot find. It also says that a choice line, and a step waiting on it, is not a missing answer. Without that, the existing rule would fail every plan that contains a choice. - **`docs/salon/design.md`** section 3 is updated in both bullets. The step's line did not say what the SAL-TK-211 bullet should say, so I added what the plan reviewer now judges about gates and choices.  **Fixed after review, all in `plan.md`:** - `human` is now only for work the person is to do, and a decision is a choice line. - The only other marks a choice may have are `unawaited` and `dropped`; the marks it refuses are named. - "holds a choice" is now "contains a choice". - The instruction about the braces is now two sentences.  **Left unchanged:** `owner-tool-show-at-gate.md` covers what the owner adds at a gate, not how a plan is written, and it already gives the forms. The `desk*`, `mend*` and `step-place*` texts do not tell an agent how to write a plan.  **Not verified:** I checked the line forms against the parsing code, but did not run `salon plan check` on a plan written from the new `plan.md`.  **Outside this step:** `docs/salon/concepts/SAL-CN-10-gate.md` (lines 47–48) still says "The page does not yet show or take answers." The review notes that `SAL-PL-30e` has built this, so the sentence should be removed. | 40542 | b00ec81f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - All four findings of the last review are mended in `src/Salon.Core/Texts/plan.md`. Line 29 gives `human` only to work that the person is to do, and says that a decision is a choice line. Line 72 names the marks that a choice may have and the marks that a choice refuses, as `Plans.CheckChoices` does. Line 66 says "contains" instead of "holds". Lines 70 and 71 are two separate instructions. - I read the whole change and found no fault that blocks it. The forms of the `Read:`, option, `Why:`, `Does:`, `after`, `at` and `unawaited` lines match `PlanChoices.cs`, `GateLines.cs` and the reading of marks in `Plans.cs`. `review-plan.md`, `owner.md`, `owner-tool-propose-change.md`, `owner-tool-brief.md` and the two bullets of section 3 of `docs/salon/design.md` say what the step's line asks. The tick of `SAL-PL-30j` is right: the step is built whole. No test was added, as asked. - `TextRulesTests` and `TextsTests` pass (42 tests, run by me). Salon's own checks report that the build and 7,199 tests pass. - Not verified: I did not run `salon plan check` on a plan written from the new `plan.md`, because I have no shell. I compared the forms with the parsing code by reading. - For information, outside this step's line and not a reason to fail: `docs/salon/concepts/SAL-CN-10-gate.md:47-48` still says "The page does not yet show or take answers." `SAL-PL-30e` is ticked as having built that, so the sentence is out of date and should be removed before the plan lands. The author reported the sentence and left it. The file was within what the author could write. | 138934 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `237001AAD9568A9E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,199 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,199 tests passed

## Tool calls

- implement attempt 1: `test` 2, `build` 1, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `test` 1, `build` 1
- review attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 40542 weighted tokens
- review finding: review attempt 2: passed with findings: "- All four findings of the last review are mended in `src/Salon.Core/Texts/plan.md`. Line 29 gives `human` only to work that the person is to do, and says that a decision is a choice line. Line 72 names the marks that a choice may have and the marks that a choice refuses, as `Plans.CheckChoices` does. Line 66 says "contains" instead of "holds". Lines 70 and 71 are two separate instructions. - I read the whole change and found no fault that blocks it. The forms of the `Read:`, option, `Why:`, `Does:`, `after`, `at` and `unawaited` lines match `PlanChoices.cs`, `GateLines.cs` and the reading of marks in `Plans.cs`. `review-plan.md`, `owner.md`, `owner-tool-propose-change.md`, `owner-tool-brief.md` and the two bullets of section 3 of `docs/salon/design.md` say what the step's line asks. The tick of `SAL-PL-30j` is right: the step is built whole. No test was added, as asked. - `TextRulesTests` and `TextsTests` pass (42 tests, run by me). Salon's own checks report that the build and 7,199 tests pass. - Not verified: I did not run `salon plan check` on a plan written from the new `plan.md`, because I have no shell. I compared the forms with the parsing code by reading. - For information, outside this step's line and not a reason to fail: `docs/salon/concepts/SAL-CN-10-gate.md:47-48` still says "The page does not yet show or take answers." `SAL-PL-30e` is ticked as having built that, so the sentence is out of date and should be removed before the plan lands. The author reported the sentence and left it. The file was within what the author could write."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Texts/owner-tool-brief.md`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
