---
task: 20261203-2017-reviewed-2
address: SAL-TK-126
workflow: reviewed
steps: SAL-PL-8e
stopped: reviewed
started: 2026-12-03T09:17:29Z
ended: 2026-12-03T09:26:37Z
branch: sal/tk-126
base: 554cff3992dd7a0c5f0aaa451641a0aa52254079
tokens: 135655
budget: 0
---

# Task 20261203-2017-reviewed-2

## Task

> Give each step's size in a plan's summary, beside what its task used. This is step e of plan SAL-PL-8 (docs/salon/plans/SAL-PL-8-budget-from-steps.md), in which salon works a plan's budget out from the sizes of its steps; the summary is where a person sees how a size compared with what was used. Steps a, b and d are merged: `PlanStep.Small`/`Large` and the `StepSize` enum (src/Salon.Core/PlanBudget.cs; unmarked is the size between).
>
> Wanted: under "## Steps" in a plan's summary, each step that a task does shows its size (small, large, or the size between where unmarked) and the tokens used by the task or tasks that built it. Gates, `human`, `plan` and dropped steps carry no size. A part carries none of its own: its step's size is the one it falls under. A step with several tasks shows what each used, and a task whose usage cannot be had is said to be unknown, not given as nought.
>
> Where:
> - src/Salon.Core/PlanSummary.cs: `Write` and `Became`. It takes the plan's document as it stands at the end, or else the steps as approved (`Plans.AsApproved`, which keeps sizes). It promises that the same log, document and spending always give the same text; keep that, passing per-task tokens in as data.
> - src/Salon.Engine/PlanSummaries.cs (and any other caller of `PlanSummary.Write`) supplies them. `SpendingLimit.Plan` in src/Salon.Engine/SpendingLimit.cs sums the tasks' logs; count a task's tokens the same way, so that they agree with the summary's "Budget" section.
>
> Not in this task: working out or using a budget (steps b and c), the planner's prompts (step d).
>
> Done when: tests cover each size, a step with more than one task, a split step, a step with no task, the steps that carry no size, and a task with no usage to be had; the project builds and its tests pass. Write only within `src/**` and `tests/**`, apart from ticking or splitting this task's own step in the plan's document. CLAUDE.md is outside that: leave it as it is.
>
> The step's line, as the user approved it: A plan's summary gives each step's size beside what its task used. Tests.
>
> This is step SAL-PL-8e of the plan in docs/salon/plans/SAL-PL-8-budget-from-steps.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan's summary now gives each step's size beside the tokens its tasks used, and step `SAL-PL-8e` is ticked. The build passes, and so did the tests I ran by name: plan summary, spending limit, gate moves, budget, landing, decline, test tiers, architecture and host source. I did not run the whole first tier, which salon's check runs, or the process tier, since I changed nothing that starts git, salon or a server.  **How a step reads** under "## Steps": ``` - **b** B.   Size: large. TST-TK-2 (tokens unknown): ended unmerged. TST-TK-3 (30,000 tokens): merged. ``` - The size is `small`, `large` or `unmarked`, the word the budget account already uses for the size between. - A step with no task shows its size and "Not done." or "Done…", with no token figure. - Gates, `human`, `plan` and dropped steps show no size and no tokens. - A split step lists its own tasks and its parts' tasks, with tokens. Part lines list their tasks without size or tokens. Before this change, a step built only through its parts did not list those tasks on its own line.  **Code** - `PlanSummary.Write` now takes each task's tokens as a dictionary by task id, so it still gives the same text for the same inputs. A task missing from the dictionary reads "tokens unknown". - The new `SpendingLimit.EachTask` fills the dictionary, counting tokens the same way as `SpendingLimit.Plan`. - `PlanBudget.Name` became `internal` so the summary can use it.  **Where figures can differ** - A log that is missing, or has a line that cannot be read, makes that task "unknown". The "Budget" section still counts whatever can be read of a damaged log, so in that case its total includes tokens that no step shows. - A task that built several steps shows its whole usage under each of them; nothing divides it between them. Adding up the step lines can therefore exceed "by its tasks", and such a figure is not a fair measure of any one step's size. Mends still appear under "Mends" without tokens.  I added no package or project references and left `CLAUDE.md` as it was. | 105562 | 31039011 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. `PlanSummary.Becomes` gives the size only to steps that are not parts, `human` or `plan` steps; gates and dropped steps return earlier. Parts take their step's size: a step lists the tasks of its parts too, and only the step shows their tokens. A task with no usage shows 'tokens unknown', not nought. - `SpendingLimit.EachTask` reads each task's log with the same `Spending.Of` sum that `Plan` uses. It differs in one way: a log that breaks partway is counted in part by `Plan`, but `EachTask` calls the task's usage unknown rather than give a partial figure. That is honest, but in that case the per-task figures will not add up to the 'Budget' section's total. Minor, and no change needed. - `PlanSummary.Write` takes the per-task tokens as data and formats numbers with the invariant culture, so the same inputs still always give the same text. The new test calls it twice with the same inputs and gets the same text. - `PlanBudget.Name` went from private to internal so that it can be reused for the size names. The step size between small and large shows as 'Size: unmarked.', which matches what `PlanBudget` already calls it. - The tests cover small, large and unmarked steps, a step with several tasks (one dropped), a split step, a step with no task, gate/human/plan/dropped steps, a task with unknown usage, sizes taken from the approved steps when there is no document, and `EachTask` with missing, empty and broken logs. The culture-sensitive `:N0` in the test strings is safe because `Directory.Build.props` sets InvariantGlobalization. - The plan document ticks step e (marked as built by SAL-TK-126), and the step is built whole. No other file outside src/** and tests/** changed. Running PlanSummaryTests, SpendingLimitTests and PlanGateMovesTests gave 47 passed. | 30093 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,329 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PlanBudget.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/PlanSummaries.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `tests/Salon.Engine.Tests/PlanGateMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/SpendingLimitTests.cs`
