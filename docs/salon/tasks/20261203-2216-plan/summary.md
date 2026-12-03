---
task: 20261203-2216-plan
address: SAL-TK-130
workflow: plan
stopped: gate
started: 2026-12-03T11:16:35Z
ended: 2026-12-03T11:29:13Z
branch: sal/tk-130
base: d940eb9907cc66e76f3fd5e099dd0dbd1dd6477c
tokens: 543966
budget: 0
---

# Task 20261203-2216-plan

## Task

> Write a plan that counts a plan's budget, a task's budget, and the figures salon works out a plan's budget from, in weighted tokens, as the repository's limit already counts.
>
> The human, 2026-12-03, on learning that only the limit is weighted: "This pretty much invalidates all of our budget measuring at this point I think - we should ignore previous estimates e.g. regarding step token cost etc". Then: "Yes, start it through the planner once SAL-PL-8 lands".
>
> What is there now:
>
> - `salon.json` gives each model a weight (`"models"`, `SalonConfig.WeightOf`). In this repository the cheap model weighs 0.05, the strong 1 and the verifier 2.
> - `SpendingLimit` weighs each spend by its model for the repository's limit, and nowhere else. `SpendingLimit.Plan`, `SpendingLimit.EachTask` and the size figures SAL-PL-8 added (`PlanPricing`, `PlanBudget`) sum raw tokens. So does `TaskState.TokensUsed`, which a task's own budget is held against.
> - Each spend in a task's log and an owner's log says which model made it, so a weighted count can be read from every log already written.
> - The Desk's `add_plan_budget` is bounded by what the repository has left of its limit, which is weighted, while the plan's budget is not.
>
> What the plan is to settle with the person, where the code does not:
>
> - Whether one unit, weighted tokens, is used throughout: `Budget:` lines, `--budget`, `salon budget`, `salon plan budget`, the owner's and the Desk's tools, `salon plan show`, the summaries and the page.
> - Whether past spends are weighed at the weights `salon.json` gives now, or at those of their time, which the logs do not hold.
> - What becomes of the budgets of plans already approved and running when the unit changes.
>
> Read the code before you say what it does. Name for each step the files it changes, and order steps that change the same files. Mind what else is under way: SAL-PL-10 (approved, running) and SAL-PL-9 and SAL-PL-11 (not approved); where a step changes the same files as a step of those, put it after that step.
>
> The territory is `src/**, tests/**`. The budget is worked out from the steps' sizes, as SAL-PL-8 does: write no `Budget:` line.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I've written the SAL-PL-12 plan, fixed its step ordering against SAL-PL-9, 10 and 11, and updated the owner's note. I'm now reporting the result.  **What I did** - I wrote `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md` and changed no code. It has no `Budget:` line. - Its steps are:  \| Step \| What it does \| Size \| \|---\|---\|---\| \| a \| Weights a plan's budget \| unmarked \| \| b \| Weights a task's budget \| large \| \| c \| Weights summaries and the figures budgets are worked out from \| unmarked \| \| d \| Makes salon say "weighted tokens" \| small \| \| e \| Shows weighted budgets on the page \| small \| \| f \| Gate: landing \| none \|  - **Waiting:** step a shares files with steps of SAL-PL-9, 10 and 11, so it comes after them, and the whole plan waits with it. - **Past figures:** task summaries would gain a `by-model:` line. An older summary is weighed from its task's log if that is on the machine; otherwise the task is left out of the figures.  **Left open for you**  The plan is written on option a of each choice. None had been answered when I wrote it.  \| Choice \| Question \| Option a \| \|---\|---\|---\| \| 57 \| Is weighted the only unit shown beside a budget? \| Yes, one unit throughout \| \| 58 \| Which weights apply to past spends? \| Those `salon.json` gives now \| \| 59 \| What happens to budgets already set? \| The number stands and is read as weighted, so some plans or tasks may stop until you add to them \| \| 60 \| Which past tasks give the figures? \| Every committed task that can be weighed \|  - **Budgets already set:** weighted counts will usually be higher here. SAL-TK-129 goes from 49,945 to 67,539. The budgets of SAL-PL-9, 10 and 11, and this plan's own if approved before the change is installed, were reckoned unweighted and may run short.  **Not verified** - I couldn't run `salon plan check`, a build or tests; the check is the next step. - Not every step of SAL-PL-9, 10 and 11 names its files, so some of the ordering rests on what their wording implies. SAL-PL-9 and SAL-PL-11 are not approved, so if either changes, the ordering needs another look. - The lists of files for each step come from reading and searching the code. A build may show other callers that need changing. | 211188 | b80a16fc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - "The author's choices" takes behaviour away without putting it to the person: "Where `salon.json` cannot be read ... a running task or plan is not stopped for its budget" (and again in steps a, b and c). Today a task's budget does not depend on the configuration at all: `Planner.cs:98` compares `TaskState.TokensUsed` with `Budget`. A plan's budget doesn't depend on it either: `SpendingLimit.Plan` takes no `SalonConfig`. So the plan drops budget enforcement whenever the configuration is broken. Weighing at 1, as `SalonConfig.WeightOf` already does for an unknown model, is another way. This is the person's choice. Put it to them, or record it under "Open". - "The author's choices" adds a `by-model:` head line to every task's committed `summary.md`. It also makes the summary's `tokens:` line and its table of steps weighted at the weights in force when the summary is written. Today `SummaryWriter.cs:35` and `:58` write unweighted tokens. That is a file format the plan adds to records that are committed and kept for good, so a wrong choice is costly to undo. It also sits awkwardly with Choice 58a ("Nothing new is recorded"): every summary would hold a figure frozen at the weights of its writing. The plan does not put either the new line or the change in the meaning of `tokens:` to the person. Put both to the person, or record them under "Open". - Step SAL-PL-12a's size is not borne out against the plan's other steps. It is left unmarked (the middle size), but it changes 12 files across `Salon.Core`, `Salon.Engine`, `Salon.Cli` and `Salon.Host`. It also replaces `SpendingLimit`'s remembered totals with per-model counts that are weighed on each read, makes the page read a plan's escalations again when `salon.json` changes, and handles an unreadable configuration in each file. Step b, marked `large`, changes about as many files with no larger change. Either a is `large` too, or the plan should say why it is the middle size. | 55638 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I made the three fixes the review asked for in `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md`. I changed no code.  ## Review points 1. **Unreadable `salon.json`:** this is no longer one of my own choices. I put it to you as **choice 132** and listed it under "Open". I also added that neither a task's nor a plan's budget depends on that file today. The plan is written on option a: no budget is held while the file can't be read, as with the repository's limit. This does mean running work could spend past its budget while the file is broken. The other options are to count every model at weight 1, or to pause spending until the file reads again. 2. **The `by-model:` line and weighted `tokens:` in `summary.md`:** both are now **choice 133**, also under "Open". The plan is written on option a: add the line, and make `tokens:` and the table of steps weighted at the weights in force when the summary is written. Summaries are committed and kept, so this is costly to undo. 3. **Size of step a:** it is now marked `large`, like step b, and the line explaining the sizes says why.  ## Other changes - Step c now says summaries are weighted using the main checkout's `salon.json`, and that the same log under the same weights gives the same text. - I added one choice of my own: a summary written while `salon.json` can't be read leaves its weighted token figures empty but still records `by-model:`. It assumes option a on both 132 and 133. - I rewrote the note for the plan's owner.  ## Still waiting on you Choices **57, 58, 59, 60, 132 and 133** have no answer yet. Each is under "Open" with the option the plan assumes and the steps it holds up. Approving the plan does not answer them, and this was my last round of questions. If you choose differently on any, the affected steps need changing before they are started.  ## Not verified I had no way to build or run anything, including `salon plan check`; salon runs that next. | 55323 | 30f4459a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - SAL-PL-12d is marked `small`, but its text doesn't support that compared with the plan's other steps. It names 19 files across Salon.Core, Salon.Engine, Salon.Cli and Salon.Tools.Mcp: CLI usage and refusals, `PlanBudget.Account`, summaries, the owner's and the Desk's texts, and four tool descriptions. It also brings 'tests that hold those sentences' in line across the test projects. SAL-PL-12c is left unmarked (the middle size) and changes four files. On its own text, 12d is at least the middle size, so it should be unmarked rather than `small`, or split. - SAL-PL-12a leaves out `src/Salon.Host/PlanMoves.cs`. The step says each listed file is changed 'where each must handle the unread configuration'. `PlanMoves.cs:90` calls `SpendingLimit.Plan` for the page's plan-budget move, so under Choice 132 a, which the plan is written on, that caller must also handle an unreadable `salon.json`. The task asked the plan to name every file each step changes. | 64253 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed both points from the review in `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md` and replaced the owner's note. I couldn't run `salon plan check` or build or test anything.  **The two review points** - **SAL-PL-12d** is no longer marked `small`, so it takes the middle size. I updated the note on sizes to match. - **SAL-PL-12a** now lists `src/Salon.Host/PlanMoves.cs`. After it records added tokens, `AddPlanBudgetAsync` must say they were added and give the `salon.json` error. The same file is also listed in 12d, because it holds sentences that report tokens.  **Related gaps found while tracing callers** - A plan's last landing and its decline write a summary that counts what the plan used, so an unreadable `salon.json` could have broken both. I chose that they still go through, with the usage shown as unknown. 12a now lists `PlanSummary.cs` for this. - I removed `PlanBudgets.cs` and `PlanChanges.cs` from 12a, since neither counts what a plan has used. Both stay in 12d for their wording. - 12b now lists `src/Salon.Host/FolderTaskFeed.cs`. It reads a task's configuration only once, so a changed weight would not have shown on the page. - 12a and 12b now say what each caller does while `salon.json` can't be read, and 12e says the page then draws no used figure or meter.  **Still undecided:** choices 57, 58, 59, 60, 132 and 133 have no answer. They are listed under "Open", and the plan is written on option a of each. Approving the plan takes it as written, so please check them first. Choice 133, what a task's committed summary records, is the one that would be costly to undo.  **Worth knowing before approval:** under choice 59 a, with this repository's weights, reviewed work usually counts higher than it does today. A plan or task that is already running, including this one's own budget, could stop once the change lands. | 100923 | 601c747e |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - Minor, not enough to fail: under 'What is there already', `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md:55-56` says the spending page shows 'Input, Output, Tokens and Weighted'. The columns in `src/Salon.UI/Pages/UsagePage.razor:95-96,155` are Weight, In, Out and Weighted, and Tokens appears only in the table by day. The point the plan relies on holds: the page already shows both weighted and unweighted counts. - Checked against the code, and true: `SalonConfig.WeightOf` (heaviest weight, else 1); `Spending.Of` and `Spent.Tokens`; `SpendingLimit.Read` weighs while `Plan`, `EachTask` and the remembered `Used` do not; `TaskState.TokensUsed` and `Planner`'s stop; the refusal in `Driver.RaiseBudgetAsync`; `OwnerRoom`'s `add_budget` refusing by the recorded `BudgetStop`; `Driver.LimitNow` applying no limit when `salon.json` fails to load; `SummaryWriter`'s unweighted `tokens:` line and steps table; `PlanSummary`'s 'tokens unknown'; `PlanPricing` reading `tokens` from `summary.md`; `FolderTaskFeed` keeping `task.Config ??= LoadConfig()`; `PlanMoves.AddPlanBudgetAsync` recording first and then reporting the error. - 'Decided' quotes only the request and the person's words, with dates. All six questions (57, 58, 59, 60, 132, 133) are under 'Open', each with the option the plan is written on and the steps it holds up. The SAL-PL-8 rules the plan keeps are dated 2026-12-03 in SAL-PL-8 itself. - Ordering is sound. Each step names its files and the steps it comes after. Overlaps with SAL-PL-9, 10 and 11 are ordered directly or through other steps: `TaskState.cs` after SAL-PL-11a, `Driver.cs` after 11c and 11d, `PlanCheck.cs` and `PlanCommands.razor` after 11f, `Owner.cs` and `OwnerNews.cs` after 11b, `PlanSummary.cs` after SAL-PL-10c. Steps of this plan that change the same files come one after another. - The sizes fit the text: a and b large, c and d at the middle size, e small since step b already does the build-driven changes in the UI. Could not verify: which exact files the SAL-PL-9 steps will change, since those steps name none. | 56641 |  |

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 2
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Files reported changed

- `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md`
