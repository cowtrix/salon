---
task: 20261218-1530-reviewed
address: SAL-TK-544
workflow: reviewed
steps: SAL-PL-48b
stopped: reviewed
started: 2026-12-18T04:30:36Z
ended: 2026-12-18T04:37:59Z
branch: sal/tk-544
base: ad9ad99346a5627383acd3f5811f444a6f638924
tokens: 139391
by-model: claude-opus-5-5=33451, claude-sonnet-5-5=72489
budget: 0
---

# Task 20261218-1530-reviewed

## Task

> Make `went round` one friction item for each task instead of one for each step. One loop makes the author, check and review steps go round together, and three items say the same thing.
>
> In `src/Salon.Core/Friction.cs`, method `WentRound` (about line 275): keep the way attempts are counted. For the steps that reached `RoundsAttempt` (4) counted attempts, yield a single item, and none where no step did:
> - `StepId` and `Attempt` are null, as for any item of the task as a whole.
> - `Count` is the largest count of counted attempts among those steps.
> - `What` names each such step in backticks with the step's count of attempts, in the order in which the steps reached their 4th. A step that goes round alone is still named. Like other `What` text, it holds no free text from the log.
> - `TokensByModel` sums, by model, the tokens of each such step from that step's own 4th counted attempt on.
> - The item is placed (sequence and time) at the first of those 4th attempts in the log.
>
> Correct the doc comments on `FrictionItem.StepId` and `FrictionItem.Count` (about lines 28 and 48) to match.
>
> `FrictionText.Line`, `FrictionItems.razor` and `PlanSummary` were checked when the plan was written and already handle a null step; they need no change.
>
> Tests in `tests/Salon.Core.Tests/FrictionTests.cs` (the existing `went round` tests are about lines 115 to 140): add one that gives a loop of an author, a check and a review step and finds one item with the tokens of all, and update those that expect the old item.
>
> Update the `went round` row of the table under "Friction in the summary" in `docs/salon/design.md` (about line 1749).
>
> The step's line, as the user approved it: **One `went round` item for each task.** In `src/Salon.Core/Friction.cs`, a task with steps that reached 4 counted attempts has one `went round` item, not one for each step. The item's `StepId` and `Attempt` are null, as for any item of the task as a whole. The item's `Count` is the largest count of counted attempts among those steps. The item's `What` names each such step in backticks with the step's count of attempts, in the order in which the steps reached their 4th. The item's `TokensByModel` sums, by model, the tokens of each such step from the step's 4th counted attempt on. The item is placed, with its time, at the first 4th attempt in the log. `FrictionText.Line`, `FrictionItems.razor` and `PlanSummary` need no change for a null step, as "What is there already" says. SAL-PL-48b corrects the comments on `FrictionItem.StepId` and `FrictionItem.Count`. A test in `tests/Salon.Core.Tests/FrictionTests.cs` gives a loop of an author, a check and a review and finds one item with the tokens of all. SAL-PL-48b updates the `went round` row of `docs/salon/design.md`.
>
> This is step SAL-PL-48b of the plan in docs/salon/plans/SAL-PL-48-quieter-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task now gets one `went round` friction item in place of one for each step that reached 4 counted attempts. I ticked `SAL-PL-48b`.  **What changed** - **The item** (`src/Salon.Core/Friction.cs`, `WentRound`): attempts are counted as before. It has no step or attempt, and its count is the largest among the steps that went round. Its tokens are summed by model from each step's own 4th counted attempt, and it sits at the first of those 4th attempts in the log. - **Its wording:** for example, "attempts reached by loops, send-backs and retries: `implement` 5, `check` 4, `review` 4". It no longer says which attempt number was the 4th. - **Comments and docs:** I corrected the comments on `FrictionItem.StepId` and `FrictionItem.Count`, and rewrote the `went round` row in `docs/salon/design.md`. - **Tests** (`FrictionTests.cs`): I added one for a loop of author, check and review steps, and updated the existing 4th-attempt test.  **Checks** I ran a selection of friction, summary and Desk test classes with the usual first-tier filter: 80 passed and none failed. The full build and test run is left to the `check` step. | 72489 | 70b4a12b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Item matches each point of SAL-PL-48b   `Friction.WentRound` (src/Salon.Core/Friction.cs:303-320) counts attempts as before. It yields one item only where a step reached 4 counted attempts. StepId and Attempt are null, and Count is the largest count. What names each step in backticks with its count, ordered by the Seq of its 4th counted attempt, and uses step ids only, with no free text from the log. TokensByModel sums by model from each step's own 4th attempt. The item is placed at rounds[0].Reached, the earliest 4th. The comments on StepId and Count and the design.md row now say the same. `FrictionText.Line` already leaves out the step and attempt where StepId is null, as the plan said. The tick of SAL-PL-48b covers the whole step. - note: New test would fail under the old code   `Steps_that_go_round_together_are_one_item_with_the_tokens_of_all` runs a loop of implement, check and review. Under the old code it finds three items, so `Assert.Single` fails. The expected values come from the task: the count 5, the order of the steps, the tokens 40+50+400 from each step's 4th attempt on, and the time of the first 4th attempt. The check step reports no tokens, so 'the tokens of all' covers implement and review. The `What` regex checks the order that was asked for, not the whole wording. | 66902 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,522 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 6, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 3

## Friction

- review finding: review attempt 1: passed with findings: "- note: Item matches each point of SAL-PL-48b   `Friction.WentRound` (src/Salon.Core/Friction.cs:303-320) counts attempts as before. It yields one item only where a step reached 4 counted attempts. StepId and Attempt are null, and Count is the largest count. What names each step in backticks with its count, ordered by the Seq of its 4th counted attempt, and uses step ids only, with no free text from the log. TokensByModel sums by model from each step's own 4th attempt. The item is placed at rounds[0].Reached, the earliest 4th. The comments on StepId and Count and the design.md row now say the same. `FrictionText.Line` already leaves out the step and attempt where StepId is null, as the plan said. The tick of SAL-PL-48b covers the whole step. - note: New test would fail under the old code   `Steps_that_go_round_together_are_one_item_with_the_tokens_of_all` runs a loop of implement, check and review. Under the old code it finds three items, so `Assert.Single` fails. The expected values come from the task: the count 5, the order of the steps, the tokens 40+50+400 from each step's 4th attempt on, and the time of the first 4th attempt. The check step reports no tokens, so 'the tokens of all' covers implement and review. The `What` regex checks the order that was asked for, not the whole wording."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Friction.cs`
- `tests/Salon.Core.Tests/FrictionTests.cs`
