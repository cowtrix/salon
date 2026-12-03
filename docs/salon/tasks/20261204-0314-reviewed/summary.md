---
task: 20261204-0314-reviewed
address: SAL-TK-155
workflow: reviewed
steps: SAL-PL-11e
stopped: reviewed
started: 2026-12-03T16:14:06Z
ended: 2026-12-03T16:27:47Z
branch: sal/tk-155
base: b541492ff2175f0a3a0e55644209a6614bcf514e
tokens: 42159
budget: 0
---

# Task 20261204-0314-reviewed

## Task

> Build step SAL-PL-11e, "The planner orders and words steps", of `docs/salon/plans/SAL-PL-11-steps-that-collide.md`. The step's line as approved is the whole scope. The words below were approved by the person as written: use them exactly, adding, dropping and rewording nothing.
>
> Why: three steps of a plan that changed the same file had no `after` between them, so salon started them at once and their work conflicted. Neither the planner nor its reviewer is told that such steps start at once. The person also asked that each step be written in whole sentences that name what they are about.
>
> In `src/Salon.Core/Texts/plan.md`, under "## Steps", add these two passages (the plan quotes them as block quotes under "The words"; the `>` marks are the quoting):
>
> > Steps with nothing between them start at once, each on a branch of its own, and neither sees the other's work until it is merged. Where two steps change the same files, put one after the other. Name in each step the files or folders it changes.
>
> > Write each step in whole sentences, each of which stands alone. Name what a sentence is about: never "it", "this", "that" or "the above" for something another sentence said. Name another step only by its full address, such as `SAL-PL-2c`, and a part of the plan by its heading.
>
> In `src/Salon.Core/Texts/review-plan.md`, add these two passages as findings among what the reviewer holds the plan to:
>
> > Two steps with nothing between them that change the same file are a finding. Read the code to tell which files a step changes.
>
> > A step with a sentence that is not whole, or that names its subject only by "it", "this", "that" or "the above", is a finding; so is a step named other than by its full address.
>
> Check that the plan's copy of these words, under "## The words" in the plan's document, matches what you put in. Fit them into each file's present layout (paragraphs or list items as the neighbouring text has them) without changing their words, and read both files as they now stand, since other plans may have changed them. If another line of either file contradicts the new words, say so rather than rewording the approved words.
>
> Tests: `tests/Salon.Core.Tests/PlanWorkflowTests.cs` holds the new words, checked against `StepLibrary.Find("plan")!.Role` and `StepLibrary.Find("review-plan")!.Role` as its other tests do. Existing tests there still pass, as do any elsewhere that hold the whole text of either role.
>
> The step's line, as the user approved it: **The planner orders and words steps.** `plan.md` and `review-plan.md` hold the words under "The words". Changes `src/Salon.Core/Texts/plan.md` and `review-plan.md`. Tests in `PlanWorkflowTests` hold the words.
>
> This is step SAL-PL-11e of the plan in docs/salon/plans/SAL-PL-11-steps-that-collide.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the approved words to `src/Salon.Core/Texts/plan.md` and `src/Salon.Core/Texts/review-plan.md` and ticked step e of the plan. The tests selected by `PlanWorkflowTests` pass: 22 in `Salon.Core.Tests` and 5 in `Salon.Engine.Tests`. I did not run `build` on its own or the rest of the first tier; salon's checks do that next.  **Changes** - **`plan.md`:** under "## Steps", the two passages are two list items after "Where two steps share a thing…" and before the gate line. - **`review-plan.md`:** the two passages are two list items after "Each step names what it comes after…". - **Tests:** I added two tests to `tests/Salon.Core.Tests/PlanWorkflowTests.cs` that hold all four passages. I found no test that holds the whole text of either role as a literal.  The words match the plan's copy under "## The words"; only the line breaks and `>` marks differ.  **Possible tensions with existing lines (I left these unchanged)** - **Step titles:** `plan.md` asks for a bold title of a few words ending in a full stop, such as "Retry after a merge.", and plans also use titles like "Landing.". The new rule asks for whole sentences, and the reviewer now makes any sentence that is not whole a finding. A reviewer could therefore fail a noun-phrase title. The person may want to say whether titles are exempt. - **Letters after `after`:** `plan.md` lets the braces name a step of the same plan by its letter, while the new words say to name another step only by its full address. I read the braces as marks rather than sentences, so I don't think these contradict, but the reviewer's wording ("a step named other than by its full address") doesn't say so. - **"Same files" and "same file":** the planner's passage says "the same files" and the reviewer's says "the same file". They agree in effect. | 26916 | b15924d6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects. The four passages in `src/Salon.Core/Texts/plan.md:24-25` and `src/Salon.Core/Texts/review-plan.md:8-9` match the block quotes under "## The words" in `docs/salon/plans/SAL-PL-11-steps-that-collide.md` (lines 141-156) word for word. Each is a list item, as the text around it is. The new review-plan items sit in the list that line 1 limits the reviewer to, so they are within scope. - The two new tests in `tests/Salon.Core.Tests/PlanWorkflowTests.cs` check all four passages, with ordinal comparison, against `StepLibrary.Find(...)!.Role`, as the file's other tests do. `PlanWorkflowTests` in Salon.Core.Tests (22) and Salon.Engine.Tests (5) pass. No other test holds the whole text of either role. - The tick `- [x] [[e]] {after SAL-PL-8d, SAL-PL-9c; by SAL-TK-155}` is right: the step's line is built in full, and the `by` mark follows step a's. - Not a defect, for the person to weigh: `plan.md:20` lets `after` braces name a step of the same plan by its letter (`{after b}`). The new review-plan finding, "so is a step named other than by its full address", could be read to cover those braces. The approved plan.md passage limits full addresses to the step's text, so I read no contradiction, and I did not ask for the approved words to be changed. | 15243 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,559 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
