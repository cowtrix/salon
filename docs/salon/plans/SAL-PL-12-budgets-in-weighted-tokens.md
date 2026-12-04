# Budgets counted in weighted tokens

Only a repository's limit weighs a token by the model that used it. A plan's budget, a task's
budget and the figures salon works a plan's budget out from count every model's tokens alike,
so a budget says little about cost, and the Desk's `add_plan_budget` is bounded by a limit in
another unit. This plan counts all of them in weighted tokens.

The human, 2026-12-03, on learning that only the limit is weighted: "This pretty much
invalidates all of our budget measuring at this point I think - we should ignore previous
estimates e.g. regarding step token cost etc". Then: "Yes, start it through the planner once
SAL-PL-8 lands".

Territory: src/**, tests/**

## What is there already

- `salon.json` may give each model a weight. `SalonConfig.WeightOf` takes a model's concrete
  name and gives the heaviest weight of the role levels that name it, else 1. In this
  repository the cheap model weighs 0.05, the strong 1 and the verifier 2.
- `Spending.Of` (`Salon.Core`) reads every report of tokens from the log of a task or a
  conversation as a `Spent`, with the model of the step's attempt or of the turn. The model is
  empty where the log does not name it. `Spent.Tokens` is tokens in not read from the cache,
  plus tokens out.
- `SpendingLimit.Read` sums `Spent.Tokens` times `WeightOf` over the period.
  `SpendingLimit.Plan` and `SpendingLimit.EachTask` sum `Spent.Tokens` alone.
  `SpendingLimit.Remembers` keeps each log's total, and reads the log again only when its size
  or last write changes. `FolderTaskFeed` keeps what waits of a plan until a log of the plan,
  or the plan, changes.
- `TaskState.TokensUsed` sums unweighted tokens. `Planner` stops a task whose `TokensUsed` has
  reached its `Budget`, and `Driver.RaiseBudgetAsync` refuses an addition that leaves the
  budget at or under it. `TaskView.TokensUsed` is the same figure. `TaskView.TokensByModel`
  and each attempt's in and out are unweighted. The owner's `add_budget` (`OwnerRoom`) asks
  for more than the task was over by when it stopped, as the log's `BudgetExceeded` recorded.
- `Driver` reads the repository's limit from the main checkout's `salon.json`, and applies no
  limit while that cannot be read. Neither `Planner`'s check of a task's budget nor
  `SpendingLimit.Plan` takes a configuration. A task's log holds its own models, and no
  weights.
- `SummaryWriter` writes a task's summary with `tokens:` and `budget:` in its head and a table
  of steps with a model and unweighted tokens for each finished attempt. `PlanSummary` writes
  what `SpendingLimit` gives, and says `tokens unknown` for a task it gives nothing for. A
  plan's last landing and its decline write that summary through `PlanSummaries`.
- `FolderTaskFeed` builds each task's `TaskView` with the `salon.json` it read for that task,
  and does not read it again once it has one. `PlanMoves.AddPlanBudgetAsync` (`Salon.Host`)
  records the tokens, then counts what the plan has used, and where that fails says the tokens
  were added and gives the error.
- `PlanPricing.Read` takes each past task's `tokens` from its committed `summary.md`.
  `PlanBudget` takes a figure for each size from those and adds a sixth for the owner.
- A task's `events.jsonl` is not committed (`docs/salon/.gitignore`); its summary is.
- `Usage` (`Salon.UI`) already weighs each spend for the page of spending, which shows Input,
  Output, Tokens and Weighted.
- `DeskRoom.AddPlanBudget` refuses more than the repository has left of its limit, which is
  weighted, while the plan's budget it adds to is not.

## Decided

- 2026-12-03, the request: "Write a plan that counts a plan's budget, a task's budget, and the
  figures salon works out a plan's budget from, in weighted tokens, as the repository's limit
  already counts."
- 2026-12-03, the human: "This pretty much invalidates all of our budget measuring at this
  point I think - we should ignore previous estimates e.g. regarding step token cost etc".
- 2026-12-03, the request: "where a step changes the same files as a step of those, put it
  after that step", of SAL-PL-10, SAL-PL-9 and SAL-PL-11.
- 2026-12-03, the request: "The budget is worked out from the steps' sizes, as SAL-PL-8 does:
  write no `Budget:` line."
- 2026-12-03, the human, asked whether weighted tokens are the only unit shown beside a
  budget, took option a: "One unit. Every budget given, held or reported is weighted.
  Sentences say "weighted tokens"; the page's short labels stay as they are. Unweighted
  counts remain only where no budget is compared: a step attempt's in and out, the usage
  page's Input, Output and Tokens columns, session size and compressAt."
- 2026-12-03, the human, asked whether past spends are weighed at the weights `salon.json`
  gives when they are counted or at those of their own time, took option a: "At the weights
  salon.json gives now. Nothing new is recorded in a log."
- 2026-12-03, the human, asked what becomes of the budgets of plans already approved and
  running, and of tasks with a budget, took option a: "The number stands and is read as
  weighted tokens, as is what was already used. A plan or task that is thereby used up stops,
  and you add to it."
- 2026-12-03, the human, asked which past tasks give the size figures, took option a: "Every
  committed past task that can be weighed from its record (its new summary line, else its log
  on this machine), counted again in weighted tokens. Earlier hand-reckoned estimates and
  unweighted figures are used nowhere."
- 2026-12-03, the human, asked what happens to task and plan budgets while the main
  checkout's `salon.json` cannot be read, took option a: "No budget is held: a running task or
  plan is not stopped for its budget until the file reads again, and a command that reports a
  budget fails with the file's error."
- 2026-12-03, the human, asked what a task's committed `summary.md` records, took option a:
  "`tokens:` and the table of steps become weighted at the weights of the writing, and a new
  head line, `by-model:`, holds the unweighted tokens of each model."

## The author's choices

- A weighted count of several reports is the sum of each report's tokens times its model's
  weight, rounded up once, to a whole token. Cached tokens still count for nothing.
- The weights are those of the main checkout's `salon.json`, by the model's concrete name, as
  the limit takes them, and not by the models a task's log holds. A model no role level names
  now, or a report with no model, counts for 1, as in `SalonConfig.WeightOf`.
- The `by-model:` head line of a summary is written as
  `by-model: claude-opus-5-5=17594, claude-sonnet-5-5=32351`.
- A summary written while `salon.json` cannot be read leaves its `tokens:` line and the token
  cells of its table empty, and still has its `by-model:` line, which needs no weight. A plan's
  summary written then leaves its `tokens:` line empty and says what the plan and each task used
  is unknown. A broken file thereby stops no task's end, landing or decline.
- A summary without a `by-model:` line is weighed from the task's log where the log is on the machine
  and reads to its end. Otherwise the task counts for no figure. Its unweighted `tokens:` line
  is never used, and its table of steps is not parsed, since the table leaves out attempts
  that never finished.
- Summaries already committed are not rewritten, and what a log's `BudgetExceeded` recorded is
  shown as it was recorded.
- The rules of SAL-PL-8 for the figures stand: the quarters of past `reviewed` tasks, ten
  sized tasks, and a sixth for the owner. They are ratios and ranks, which hold in any unit,
  and the human decided them on 2026-12-03.
- A `Budget:` line, `--budget`, `salon.json`'s `budget` and a proposal's budget keep their
  form. Only what their number counts changes.
- `compressAt`, the size of a session or context, and the usage page's columns are sizes or
  records, not budgets, and stay unweighted. The usage page's limit and Weighted column are
  weighted already.
- A budget in a plan's document that is not yet approved is read as weighted tokens, as a
  budget already set is.
- SAL-PL-12a and SAL-PL-12b are large, since each changes how a budget is counted and held
  across a dozen files or so in several projects. SAL-PL-12c is unmarked. SAL-PL-12d is
  unmarked, since its changes are words, but in some twenty files and the tests that hold
  them. SAL-PL-12e is small.

## Open

Nothing.

## Steps

- [x] [[a]] {after SAL-PL-9a, SAL-PL-9e, SAL-PL-9i, SAL-PL-10c, SAL-PL-10g, SAL-PL-11b, SAL-PL-11d, SAL-PL-11f; by SAL-TK-163; large}
  **A plan's budget is weighted.** `Salon.Core` defines, in `Spending.cs`, the weighted count of
  a list of `Spent` under a `SalonConfig`. The weighted count is the sum of each report's tokens
  times its model's weight, rounded up once to a whole token, and cached tokens count for
  nothing. `SpendingLimit.Plan` and `SpendingLimit.EachTask` give the weighted count, with the
  weights the main checkout's `salon.json` gives at the time of counting, for past spends as for
  new ones, and nothing new is recorded in a log. A plan's budget keeps its number, which is read
  as weighted tokens, as is what the plan has already used, and a plan that is thereby used up
  stops until budget is added. `PlanSpent` is therefore weighted wherever a plan is held to its
  budget, stopped, topped up or reported, and `DeskRoom.AddPlanBudget` compares weighted tokens
  with the weighted remainder of the repository's limit. A `SpendingLimit` that remembers logs
  keeps unweighted tokens by model and weighs them on each read. The page reads a plan's
  escalations again when `salon.json` changes. While the main checkout's `salon.json` cannot be
  read, `PlanScheduler`, `Driver`, `OwnerNews` and the page stop nothing and raise no escalation
  for a plan's budget. In that state `add_budget`, `add_plan_budget` and `salon plan show` fail
  with the file's error, and `salon plan budget` and `PlanMoves.AddPlanBudgetAsync` say that the
  tokens were added and give the file's error. A plan's summary written in that state leaves its
  `tokens:` line empty and says that what the plan and each task used is unknown, so a broken
  file stops no landing or decline. SAL-PL-12a changes `src/Salon.Core/Spending.cs`,
  `PlanSummary.cs`, `src/Salon.Engine/SpendingLimit.cs`, `Driver.cs`, `PlanScheduler.cs`,
  `DeskRoom.cs`, `OwnerRoom.cs`, `OwnerNews.cs`, `PlanSummaries.cs`,
  `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/FolderTaskFeed.cs` and `PlanMoves.cs`. Tests in
  `Salon.Core.Tests`, `Salon.Engine.Tests` (`SpendingLimitTests`,
  `SpendingLimitSimulatedTests`, `PlanBudgetTests`) and `Salon.Host.Tests` cover that a
  verifier's tokens count double and a cheap model's a twentieth, that a changed weight changes
  a remembered plan's count, that a plan stops at its budget in weighted tokens, and each
  behaviour above while `salon.json` cannot be read.
- [x] [[b]] {after a; by SAL-TK-167; large}
  **A task's budget is weighted.** `TaskState` keeps a task's unweighted tokens by model and
  gives the task's weighted use in place of `TokensUsed`, using the weighted count that
  SAL-PL-12a defines. `Planner` and `Driver` hold a task's budget against the weighted use under
  the weights the main checkout's `salon.json` gives at the time of counting. A task's budget
  keeps its number, which is read as weighted tokens, as is what the task has already used, and a
  task that is thereby used up stops until budget is added. `Driver.RaiseBudgetAsync` and the
  owner's `add_budget` refuse an addition that does not cover what the task has used when the
  addition is asked for, whatever the log's `BudgetExceeded` recorded. `TaskView` gives the
  weighted use of the task, of each model and of each step, beside the unweighted in and out of
  each attempt. Every builder of a view that reports use passes the configuration, among them
  `OwnerRoom`, `PlanEscalations`, `DeskRoom` and the Desk's task status. `FolderTaskFeed` builds
  the page's views again when the main checkout's `salon.json` changes. While that file cannot be
  read, a view gives no weighted use, `Planner` stops no task for its budget, `salon budget` and
  `add_budget` fail with the file's error, and the Desk's task status and the page give no used
  figure. SAL-PL-12b changes `src/Salon.Core/TaskState.cs`, `Planner.cs`, `TaskView.cs`,
  `Desk.cs`, `src/Salon.Engine/Driver.cs`, `OwnerRoom.cs`, `PlanEscalations.cs`, `DeskRoom.cs`,
  `src/Salon.Host/FolderTaskFeed.cs`, and the uses of `TokensUsed` in `src/Salon.UI/` and
  `src/Salon.Mock/` as far as the build needs. Tests in `Salon.Core.Tests`,
  `Salon.Engine.Tests` and `Salon.Host.Tests` cover that a task stops at its budget in weighted
  tokens, that a task whose steps run on two models counts each at its weight, that a log
  already written counts weighted, that a changed weight changes a task's view, each refusal of
  too small an addition, and each behaviour above while `salon.json` cannot be read.
- [x] [[c]] {after b; by SAL-TK-170}
  **Summaries and figures are weighted.** `SummaryWriter` writes a task's `tokens:` head line and
  table of steps in weighted tokens, at the weights the main checkout's `salon.json` gives at the
  time of writing. `SummaryWriter` also writes a new head line, `by-model:`, which holds the
  unweighted tokens of each model. The same log under the same weights gives the same text. While
  `salon.json` cannot be read, a task's summary leaves the `tokens:` line and the token cells of
  the table empty and still has the `by-model:` line, so a broken file stops no task's end. A
  plan's summary gives each task's weighted tokens from `SpendingLimit`. `PlanPricing` works out
  the size figures from every committed past task that can be weighed from its record, counted
  in weighted tokens at the weights the checkout's `salon.json` gives at the time of counting.
  `PlanPricing` weighs a past task from the `by-model:` line of its summary, or, where the
  summary has none, from the task's log where the log is on the machine and reads to its end,
  and otherwise leaves the task out. Earlier hand-reckoned estimates, the unweighted `tokens:`
  line of an older summary and its table of steps are used nowhere. While `salon.json` cannot be
  read, `PlanPricing` works out no figure, and a command that would report a worked-out budget
  fails with the file's error. The rules by which `PlanBudget` turns past tasks into figures do
  not change. The page works the figures out again when `salon.json` changes. SAL-PL-12c changes
  `src/Salon.Engine/SummaryWriter.cs`, `PlanPricing.cs`, `PlanSummaries.cs` and
  `src/Salon.Host/FolderTaskFeed.cs`. Tests in `Salon.Engine.Tests` (`PlanPricingTests` and the
  summaries' tests) cover a past task weighed from its `by-model:` line, one weighed from its log
  and one left out, that a changed weight changes a figure, the `by-model:` line of a summary,
  and each behaviour above while `salon.json` cannot be read.
- [x] [[d]] {after c, SAL-PL-9b, SAL-PL-9h; by SAL-TK-174}
  **Salon says the unit.** Weighted tokens are the only unit of every budget given, held or
  reported, and every sentence salon writes or tells that gives or asks for such a number says
  "weighted tokens". Such sentences are in the usage and refusals of `salon task`,
  `salon start`, `salon budget`, `salon allow`, `salon plan approve`, `salon plan budget` and
  `salon plan show`, in the account of a worked-out budget (`PlanBudget.Account`), in the refusal
  of a `Budget:` line, in the summaries of tasks and plans, in what the owner and the Desk are
  told, and in the descriptions of `add_budget`, `add_plan_budget`, `propose_change` and
  `propose_task`. A `Budget:` line, `--budget`, `salon.json`'s `budget` and a proposal's budget
  keep their form. A `BudgetExceeded` already in a log is shown with the figures it recorded.
  A step attempt's in and out, the sizes of sessions and contexts, and `compressAt` stay
  unweighted and are still said as tokens. SAL-PL-12d changes `src/Salon.Core/PlanBudget.cs`,
  `PlanSummary.cs`, `Plans.cs`, `PlanRun.cs`, `Owner.cs`, `Escalations.cs`, `Desk.cs`,
  `src/Salon.Engine/Driver.cs`, `SpendingLimit.cs`, `DeskRoom.cs`, `OwnerRoom.cs`,
  `OwnerNews.cs`, `PlanBudgets.cs`, `PlanChanges.cs`, `PlanLog.cs`, `SummaryWriter.cs`,
  `src/Salon.Cli/PlanCheck.cs`, `Program.cs`, `TaskLauncher.cs`, `src/Salon.Host/PlanMoves.cs`
  and `src/Salon.Tools.Mcp/McpToolServer.cs`, in each only where the file holds such a sentence.
  Tests that hold those sentences expect the new words.
- [x] [[e]] {after b, SAL-PL-9b, SAL-PL-9d; by SAL-TK-171; small}
  **The page shows weighted budgets.** In `BudgetPanel`, a task's tokens used and budget, the
  budget meter, the per-model table and the total column of the per-step table are weighted, and
  the per-step in and out columns are unweighted. A plan's used and budget are weighted on the
  page. The usage page's Input, Output and Tokens columns stay unweighted. The page's short
  labels stay as they are, and a tip of a few words says "Weighted tokens" where a budget is
  shown or typed. Where there is no weighted use to show, the page draws no used figure and no
  meter. The scenes of `serve --mock` build with weighted use. SAL-PL-12e changes
  `src/Salon.UI/Components/BudgetPanel.razor`, `TaskDetail.razor`, `InterveneCommands.razor`,
  `PlanCommands.razor`, `StartTask.razor`, `src/Salon.UI/World/Widgets/ProposalView.razor` and
  `src/Salon.Mock/`. Tests in `Salon.UI.Tests` cover the panel of a task that ran on two models,
  the panel where there is no weighted use, and the tip.
- [x] [[f]] {after a, b, c, d, e; gate}
  **Landing.** The work of SAL-PL-12a, SAL-PL-12b, SAL-PL-12c, SAL-PL-12d and SAL-PL-12e lands,
  and the person looks at it.
