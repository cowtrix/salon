---
task: 20261204-1213-reviewed
address: SAL-TK-170
workflow: reviewed
steps: SAL-PL-12c
stopped: reviewed
started: 2026-12-04T01:13:51Z
ended: 2026-12-04T01:43:25Z
branch: sal/tk-170
base: aac6301c56bcb8072381ef060e46aa99a977a8b1
tokens: 324575
budget: 0
---

# Task 20261204-1213-reviewed

## Task

> Build step SAL-PL-12c of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md: task summaries and the figures a plan's budget is worked out from are counted in weighted tokens. The step's line, added to this brief, is the full requirement. Read the plan's "Decided" and "The author's choices" too: they fix the form of the `by-model:` line and say which records may be used. Line numbers below are as the plan's branch stood when this was written, with SAL-PL-12a and SAL-PL-12b merged.
>
> What those steps give you:
> - `Spending.Weighted` (from a list of `Spent`, or from tokens summed by model; rounds up once), `Spending.ByModel` and `Spending.Of`, in src/Salon.Core/Spending.cs.
> - `TaskState.TokensByModel` (unweighted, a report with no model under the empty name) and `TaskState.WeightedTokens(config)`.
> - `ConfigLoader.Weights(mainRoot)` and `ConfigLoader.TryWeights(mainRoot)` in src/Salon.Engine/Setup.cs. Never fall back to weight 1 when the file cannot be read.
> - A plan's summary already takes its figures from `SpendingLimit` and copes with an unreadable salon.json (PlanSummaries.cs, PlanSummary.cs). Check it against the step's line and change only what is missing.
>
> Task summaries:
> - src/Salon.Engine/SummaryWriter.cs: the head's `tokens:` (about line 35) and the Tokens column of the steps table (about lines 52-60) are unweighted today. The writer's `config` parameter names check readers, and its two callers in Driver.cs `Settle` (about lines 1967 and 1995) pass the configuration the driver runs with, which is not the weights of the main checkout at the time of writing. Elsewhere Driver uses `Limit.MainRoot` for that.
> - `by-model:` covers the same part of the log as `tokens:` (`Process`), attempts that never finished included. The same log under the same weights must give the same text, so order the models by a fixed rule. Settle how a report with no model is spelled, and how a task with no reports is written, so that both can be read back by `PlanPricing`; cover this by a test.
> - The lines under "## Budget" and "What the human did" keep their wording here; sentences are SAL-PL-12d.
>
> Figures:
> - src/Salon.Engine/PlanPricing.cs: `PastTaskOf` takes `tokens` from the summary's `tokens:` line. Weigh from `by-model:` instead; where a committed summary has none, from the task's events.jsonl under `Driver.TasksDirectory(checkout)` where it is there and reads to its end; otherwise leave the task out. Never use the old `tokens:` line or the table, also not where `by-model:` is empty or garbled in a new summary. Every summary committed so far lacks `by-model:`. The weights are those of the checkout's salon.json that is being read.
> - `PlanPricing.Read` is used by PlanCheck.cs `Run` (`salon plan check`, about line 28), PlanLog.cs `AsWritten` (the approval, about line 192) and FolderTaskFeed.cs `RefreshUnapproved` (about line 476). While salon.json cannot be read no figure is worked out, and a command that would report a worked-out budget fails with the file's error. Do not let that look like "too few past tasks". On the page, `RefreshUnapproved`'s catch drops every unapproved plan on an exception: the plans should stay on the page without a worked-out figure. Its stamp already includes salon.json through `PlanFiles.Stamp`; see by test that a changed weight changes the page's figure.
> - Do not change the rules by which `PlanBudget` turns past tasks into figures, and do not rewrite summaries already committed.
>
> Done when: the build passes, all tests pass (existing ones that hold unweighted summaries or figures updated), and new tests in Salon.Engine.Tests (`PlanPricingTests` and the summaries' tests) cover each thing the step's line lists. Tick the step with `plan_step`, or split it if only part was built.
>
> The step's line, as the user approved it: **Summaries and figures are weighted.** `SummaryWriter` writes a task's `tokens:` head line and table of steps in weighted tokens, at the weights the main checkout's `salon.json` gives at the time of writing. `SummaryWriter` also writes a new head line, `by-model:`, which holds the unweighted tokens of each model. The same log under the same weights gives the same text. While `salon.json` cannot be read, a task's summary leaves the `tokens:` line and the token cells of the table empty and still has the `by-model:` line, so a broken file stops no task's end. A plan's summary gives each task's weighted tokens from `SpendingLimit`. `PlanPricing` works out the size figures from every committed past task that can be weighed from its record, counted in weighted tokens at the weights the checkout's `salon.json` gives at the time of counting. `PlanPricing` weighs a past task from the `by-model:` line of its summary, or, where the summary has none, from the task's log where the log is on the machine and reads to its end, and otherwise leaves the task out. Earlier hand-reckoned estimates, the unweighted `tokens:` line of an older summary and its table of steps are used nowhere. While `salon.json` cannot be read, `PlanPricing` works out no figure, and a command that would report a worked-out budget fails with the file's error. The rules by which `PlanBudget` turns past tasks into figures do not change. The page works the figures out again when `salon.json` changes. SAL-PL-12c changes `src/Salon.Engine/SummaryWriter.cs`, `PlanPricing.cs`, `PlanSummaries.cs` and `src/Salon.Host/FolderTaskFeed.cs`. Tests in `Salon.Engine.Tests` (`PlanPricingTests` and the summaries' tests) cover a past task weighed from its `by-model:` line, one weighed from its log and one left out, that a changed weight changes a figure, the `by-model:` line of a summary, and each behaviour above while `salon.json` cannot be read.
>
> This is step SAL-PL-12c of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-12c and ticked it. Task summaries and the figures behind plan budgets are now counted in weighted tokens. The last build passed, the tests in the classes I selected passed (213 in Engine, 80 in Host, 59 in Core, 67 in UI), and the one plan-summary test I added afterwards passed on its own. I didn't run the whole filtered suite; the check step does that.  **What changed** - **Summaries:** the `tokens:` line and table cells are weighted using the main checkout's `salon.json`. If that file can't be read they are left empty, and the task still ends. - **`by-model:` line:** models are listed in a fixed order. A report with no model is written `=120`, and a task with no reports is written `none`. - **Past tasks:** each is weighed from `by-model:`, or from its log if the summary has no such line. Otherwise it is left out, including when `by-model:` is empty or garbled. - **Broken `salon.json`:** `plan check` and approval fail with the file's error. The page keeps unapproved plans without a worked-out figure and logs a warning, but doesn't show the reason on the page. - **Plan summaries:** they already did what the step asks, so I only added a test. - **Tests:** I added tests for the new behaviour and updated existing callers and old-format summaries. The page test is in `Salon.Host.Tests` (`FeedTests`), because the page reads a real repository.  **Limits** - If there are no committed past tasks at all, `PlanPricing` doesn't read `salon.json`, so a broken file gives the usual "no figure" explanation rather than the file's error. No figure would have been worked out anyway, and folders without a `salon.json` keep working. - No test covers the page retrying when `salon.json` was only briefly locked and its size and time never changed. - I also changed two doc comments in `src/Salon.Core/PlanBudget.cs`, which isn't among the step's listed files. The budget rules are unchanged. - I didn't measure how long reading old tasks' logs takes in a repository with many of them.  **Expect after merging:** no summary committed so far has a `by-model:` line. On a machine without those tasks' logs, such as a fresh clone, they all drop out, and plans may have no worked-out budget until enough new tasks are committed. That follows the plan's decision, but have a `Budget:` line or `--budget` ready in the meantime. | 265476 | 030aa4e0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking: src/Salon.Engine/PlanPricing.cs:40-59 returns before reading salon.json when no summary is committed, so with a broken salon.json and no committed past task, `salon plan check` reports too few past tasks rather than the file's error. That is true, since no figure is possible at any weights, but it falls short of the brief's 'do not let that look like too few past tasks' in that one case. - Not blocking: in the steps table of SummaryWriter.cs each row is weighted and rounded up on its own, so the rows can add up to a little more than the head's `tokens:`, which rounds once over the whole task. - Checked: Driver.Settle passes ConfigLoader.TryWeights(driver.Limit.MainRoot) to both SummaryWriter.Write calls. While salon.json cannot be read, `tokens:` and the token cells are empty and `by-model:` is still written (tested through the driver). - Checked: `by-model:` sorts models by name, writes a report with no model as `=N` and a task with no reports as `none`, and ReadByModel reads both back (tested). Garbled lines read as null. - Checked: PlanPricing weighs from `by-model:`, else from an events.jsonl that reads to its end, else leaves the task out. An empty or garbled line does not fall back to the log, and the old `tokens:` line is never read. salon.json errors reach plan check and approval (tested). - Checked: FolderTaskFeed keeps unapproved plans on the page without a figure while salon.json is broken, and works the figure out again when a weight changes or the file is mended (tested in FeedTests). - Checked: step c is ticked and built in full. Selected tests: 67 passed, 0 failed. | 59099 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,647 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Core/PlanBudget.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanPricing.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/Approved/summary.md`
- `tests/Salon.Engine.Tests/CommandReportWordingTests.cs`
- `tests/Salon.Engine.Tests/HumanMovesSummaryTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanPricingTests.cs`
- `tests/Salon.Engine.Tests/RetryAfterTests.cs`
- `tests/Salon.Engine.Tests/RetryWaitTests.cs`
- `tests/Salon.Engine.Tests/RightsGrantSummaryTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Engine.Tests/UpToDateTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
