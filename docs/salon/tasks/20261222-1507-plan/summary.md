---
task: 20261222-1507-plan
address: SAL-TK-659
workflow: plan
stopped: gate
started: 2026-12-22T04:08:01Z
ended: 2026-12-22T04:13:50Z
branch: sal/tk-659
base: 79fca27923dedf410cf0598d4918b926b2dad517
tokens: 290022
by-model: claude-opus-5-5=63579, claude-sonnet-5-5=162864
budget: 0
---

# Task 20261222-1507-plan

## Task

> Write a plan that lets one `plan` task rewrite several existing plans in place, so that a task editing more than one plan no longer gets a new plan address.
>
> ## The problem
> A `plan` task may rewrite one existing plan in place, named in `rewrites` (the Desk's `propose_task` in `src/Salon.Tools.Mcp/McpToolServer.cs`, around line 586, and the `--rewrites` option in `src/Salon.Cli/Program.cs` and `TaskLauncher.cs`). If a task has no `rewrites`, `src/Salon.Engine/Driver.cs` (around line 330, `plansAnew`) treats it as writing a new plan and gives it a new PL address. `reshapes` only drives board posts and does not change that.
>
> This went wrong in SAL-TK-653, which had to edit SAL-PL-60 and SAL-PL-61. It could name only one plan in `rewrites`, so it was run with `reshapes` instead. Salon gave it SAL-PL-62, and the planner filled that address with a plan that has one gate and builds nothing (`docs/salon/plans/SAL-PL-62-order-of-the-two-measurement-plans.md`).
>
> ## What the person chose
> `rewrites` takes several plans, for example "SAL-PL-60, SAL-PL-61". A task that rewrites one or more plans gets no new plan address. Each rewritten plan keeps its address, and its ticked steps stay as they are. Keep single-plan rewrites working as they do now.
>
> ## What the plan is to settle
> Read the code before you settle these, and ask the person where the choice is theirs:
> - **What changes about "the plan a task writes".** Today a rewrite ties the task to one plan in several places: the task's start event (`src/Salon.Core/Events.cs`, around lines 153 to 160), `TaskState` (around line 61), `Plans.cs` (around line 291), `PlanTasks.ForRewriting` and `PlanBranches.cs`. Find every place, and settle how each one handles several plans. Task logs already written must still read.
> - **Refusals.** These already apply to one plan: not approved, committed, not finished, and no other unfinished task writes, rewrites or builds a step of it. Settle how they apply to a batch: is the whole batch refused if one plan fails? Settle what the plan check and the landing check run on, and what the task may write: each rewritten plan's document, and whatever its territory takes in today.
> - **Every surface that shows or takes `rewrites`.** This includes the Desk tool and its description, the Desk's text (`src/Salon.Core/Texts/desk-plan-rewrite.md`, `desk.md`), `DeskRoom.cs`, `ForkAnswers.cs`, `MachineCommands.cs`, `DeskFeed.cs`, `IWorldFeed.cs`, `ProposalView.razor`, `BoardPosts.cs`, the CLI help and the manual. Settle whether `reshapes` still needs to name rewritten plans: today the plan in `rewrites` already counts without being named there.
> - **Tests.** Say which tests copy the current single-plan rewrite, and what new tests prove a two-plan rewrite. They should prove that no new address is given and both plans keep their addresses and ticks.
> - **Steps.** Cut the work into tasks that each fit one step, and order steps that share a central file.
>
> ## Order with SAL-PL-58
> SAL-PL-58 (`docs/salon/plans/SAL-PL-58-send-a-desk-draft-with-one-press.md`) is being built on its own branch. It changes `src/Salon.Core/Desk.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, Desk conversation code, the page and `docs/salon/manual/server.md`, which this work also touches. Its landing gate is `SAL-PL-58f`. The first step of this plan that changes code should carry an `after` wait on `SAL-PL-58f`, written with the full address.
>
> ## Not in scope
> Do not change or delete SAL-PL-62 or any other existing plan. The person will deal with SAL-PL-62 separately.
>
> ## Done when
> The plan names every file it changes, its territory covers them, each step fits one task, the code steps wait on `SAL-PL-58f`, and the plan check passes.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan to `docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md`. I did not run `salon plan check`, because I have no shell here. Salon's own check will be the first run.  **The design** - `rewrites` stays one comma-separated string. The CLI flag, `TaskOptions`, the launcher and `TaskProposed.Rewrites` keep their types, so logs and proposals already written read as before. - `WritesPlan` and `RewrittenDocument` on the start event keep holding one plan, the first named (the "lead"). A new `RewrittenPlans` list holds all of them. For old logs it falls back to the one plan. - A batch is refused whole, with the existing per-plan message, before a task folder, a branch or an address exists. A task that rewrites A and B now blocks a later rewrite of B. - The plan check runs on every rewritten plan, with the same refusals as for one plan today. The check at a step and the check at landing share one call site, `Driver.RunCheckAsync`. - What the task may write is not narrowed. The workflow's `docs/salon/plans/**` already covers each document. - Questions the task puts to the person are listed in the lead plan's document only. - `reshapes` need not name rewritten plans, since `Reshaped` already counts `Rewrites`.  **Steps** - `SAL-PL-63a` (waits on `SAL-PL-58f`): the record in `Salon.Core`, meaning `Events.cs`, `TaskState.cs`, `Desk.cs`, `Plans.cs` and `PromptBuilder.cs`. - `SAL-PL-63b`: `Plans.Report` and `CheckRuns` take lists, and the `Driver.cs` check site passes them. - `SAL-PL-63c` (large): the `Driver.cs` start and `PlanTasks.ForRewriting` take the list. Its new tests extend `PlanRewritingTests` with a two-plan rewrite. They check that no new address is given and that both plans keep their addresses and ticks. - `SAL-PL-63d`: `DeskRoom`, the MCP tool description, `desk.md`, `desk-plan-rewrite.md` and the CLI help take the list. Its tests cover `DeskTests` and `ServerTests`. - `SAL-PL-63e` (small): the concepts `SAL-CN-7` and `SAL-CN-14`. - `SAL-PL-63f`: the gate.  The territory lists every file the steps change. I did not touch SAL-PL-62 or any other plan.  **Not verified** - Line numbers in the plan are approximate, from reading the code. - I did not read the bodies of `BoardPosts`, `ForkAnswers` or `DeskFeed`. The plan says they only carry `Reshaped` or the `Rewrites` text, which comes from searching for those names. Step `SAL-PL-63d` should check it. - A search of `docs/salon/manual/` for "rewrit" found no passage on `--rewrites`, so no manual page is in the territory. If `SAL-PL-63e` finds one, it reports what the page should say instead. - No other plan needed a wait added.  I asked the person no questions. | 133747 | d94c42cd |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I fixed the three step titles that the plan check refused. I have no shell, so I did not rerun `salon plan check`. Salon's check is the first run of the shortened titles.  The plan is `docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md`. I changed nothing else in it.  **Titles changed** - `SAL-PL-63a` is now "Task record holds several plans." - `SAL-PL-63d` is now "Desk and CLI take several rewrites." - `SAL-PL-63e` is now "Concepts: a rewrite takes several."  I counted the other titles by hand. `SAL-PL-63c` is about 40 characters. The check's own count for `SAL-PL-63a` left out the final full stop, and `SAL-PL-63c` passed last time. `SAL-PL-63b` and `SAL-PL-63f` are shorter.  **The design** - `rewrites` stays one comma-separated string. The CLI flag, `TaskOptions`, the launcher and `TaskProposed.Rewrites` keep their types, so logs and proposals already written read as before. - `WritesPlan` and `RewrittenDocument` on the start event keep holding one plan, the first named. A new `RewrittenPlans` list holds all of them. For old logs it falls back to the one plan. - A batch is refused whole, with the existing per-plan message, before a task folder, a branch or an address exists. - The plan check runs on every rewritten plan, with the same refusals as for one plan today. The check at a step and the check at landing share one call site, `Driver.RunCheckAsync`. - What the task may write is not narrowed, because `docs/salon/plans/**` already covers each document. - Questions the task puts to the person are listed in the lead plan's document only. - `reshapes` need not name rewritten plans, because `Reshaped` already counts `Rewrites`.  **Steps** - `SAL-PL-63a` waits on `SAL-PL-58f` and changes the record in `Salon.Core`. - `SAL-PL-63b` makes `Plans.Report` and `CheckRuns` take lists. - `SAL-PL-63c` is large. The `Driver.cs` start and `PlanTasks.ForRewriting` take the list. Its new tests extend `PlanRewritingTests` with a two-plan rewrite. They check that no new address is given and that both plans keep their addresses and ticks. - `SAL-PL-63d` makes `DeskRoom`, the MCP tool description, `desk.md`, `desk-plan-rewrite.md` and the CLI help take the list. - `SAL-PL-63e` is small and changes the concepts `SAL-CN-7` and `SAL-CN-14`. - `SAL-PL-63f` is the gate.  **Not verified** - Line numbers in the plan are approximate, from reading the code. - I did not read the bodies of `BoardPosts`, `ForkAnswers` or `DeskFeed`. The plan says they only carry `Reshaped` or the `Rewrites` text, which comes from searching for those names. `SAL-PL-63d` should check it. - A search of `docs/salon/manual/` for "rewrit" found no passage on `--rewrites`, so no manual page is in the territory. If `SAL-PL-63e` finds one, it should report what the page should say. - No other plan needed a wait added. The only wait outside the plan is `SAL-PL-58f`, which already exists.  I asked the person no questions. I did not touch SAL-PL-62 or any other plan. | 29117 | fc68e25a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: SAL-PL-63e's title leaves out what a rewrite takes   "Concepts: a rewrite takes several." does not say several of what. A clearer title in 40 characters: "Concepts: a rewrite names several plans". This is not a cause to fail the plan. - unverified: Bodies of BoardPosts, ForkAnswers and DeskFeed not read   A search of src/ for `Rewrites` finds it only in Desk.cs, DeskRoom.cs, Driver.cs, Program.cs, MachineCommands.cs (which passes `asked.Rewrites` and `asked.Reshaped`), DeskFeed.cs, IWorldFeed.cs and ProposalView.razor. That supports the plan's claim that the rest pass the text or `Reshaped` on unchanged. I did not read BoardPosts.cs or ForkAnswers.cs line by line. | 127158 |  |

## Texts that judged

- review attempt 1: role `645E25950B6D92F7`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 12, `read_file` 21, `plan_note` 1
- plan attempt 2: `search_files` 2, `plan_note` 1
- review attempt 1: `read_file` 8, `search_files` 14

## Loops

- check back to plan, iteration 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: SAL-PL-63e's title leaves out what a rewrite takes   "Concepts: a rewrite takes several." does not say several of what. A clearer title in 40 characters: "Concepts: a rewrite names several plans". This is not a cause to fail the plan. - unverified: Bodies of BoardPosts, ForkAnswers and DeskFeed not read   A search of src/ for `Rewrites` finds it only in Desk.cs, DeskRoom.cs, Driver.cs, Program.cs, MachineCommands.cs (which passes `asked.Rewrites` and `asked.Reshaped`), DeskFeed.cs, IWorldFeed.cs and ProposalView.razor. That supports the plan's claim that the rest pass the text or `Reshaped` on unchanged. I did not read BoardPosts.cs or ForkAnswers.cs line by line."

## Files reported changed

- `docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md`
