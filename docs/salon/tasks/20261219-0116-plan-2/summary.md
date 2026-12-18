---
task: 20261219-0116-plan-2
address: SAL-TK-581
workflow: plan
stopped: gate
started: 2026-12-18T14:16:27Z
ended: 2026-12-18T15:09:33Z
branch: sal/tk-581
base: c533be1424d6d0e0732499fde71cf0398834ce14
tokens: 433237
by-model: claude-opus-5-5=94198, claude-sonnet-5-5=244841
budget: 0
---

# Task 20261219-0116-plan-2

## Task

> Plan a budget for each step of a plan, from its size: warn past it, stop at twice it for the person
>
> The person (2026-12-19): "we estimate the budget per step in a plan, by it's size. We should warn when a step goes above that budget, and pause when it goes 2x over budget to wait for user confirmation (with similar budget extension widget/ux flow)".
>
> What exists: a plan's step is `small`, the size between, or `large` (SAL-CN-7). `PlanBudget` (src/Salon.Core/PlanBudget.cs) gives each size a figure in weighted tokens from past tasks of that size, and sums them over the steps still to do as the plan's budget (SAL-CN-13). A task may have a budget of its own from `salon.json`; at it the task stops before its next agent step, and the page offers "Add budget" (manual/page.md) and the command line `salon budget <task-id> <tokens>`. A plan out of budget offers an amount the same way. Nothing ties a plan's task to the figure for its step's size: Nova's migration steps each used 1.0M to 2.6M input tokens on implement alone (docs/salon/tasks/20261219-0115-nova-docs-cost/summary.md) and nothing said a step had run past what it was expected to cost.
>
> What is wanted:
> - A plan's task has its step's figure as its expected cost, fixed when the task starts.
> - Past that figure, salon warns: the task's page and the plan's show the step is over its figure and by how much, and the plan's owner is told once. The work goes on.
> - At twice the figure, the task stops before its next agent step and waits for the person, as at a task budget today, and the person is offered the same budget flow: add an amount (with a suggested one), another amount, or Decline. The plan's owner is told. `salon budget` works for it.
> - A step split into parts, a task a revision sends back, and a step whose size has no figure yet (no past tasks) each have a sensible rule; say it.
> - Both counts are in weighted tokens, as the plan's budget is.
>
> Read before planning: SAL-CN-7, SAL-CN-8 plan step, SAL-CN-12 plan owner, SAL-CN-13 plan budget, SAL-CN-4 limit, src/Salon.Core/PlanBudget.cs, manual/page.md (the "Add budget" flows for a task and a plan) and styles/layout.md.
>
> Related: another plan is being drawn up at the same time for pausing and aborting any branch of the work (repository, plan, task). A stop at twice the figure is a budget stop as today, not that plan's pause; if the two should share a look or a word on the page, say so in a step and leave the rest to that plan.
>
> Plan rules: change SAL-CN-13 (or add a concept) in the plan. At most 23 steps and choices together. Steps that change the same files are ordered with `after`. Tests trust git and run on the simulated repository on the first tier.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote plan `SAL-PL-53` in `docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md`. I changed no code and asked you no questions.  **The steps** - `SAL-PL-53a`: each plan task records its expected cost, taken from its step's size, when it starts. - `SAL-PL-53b`: the task stops at twice that cost. "Add budget", "Decline" and `salon budget` work as they do today. - `SAL-PL-53c`: the plan's owner is told once when a task goes over, and again when one stops. - `SAL-PL-53d`: the task and plan pages show how far over estimate a step is. - `SAL-PL-53e`: a gate for you to look at the result.  **Rules I chose that you may want to change** - **Part of a split step:** each part's task gets the whole step's figure. Sharing the figure among the parts would warn on almost every part, because each runs its own review. - **Task building several steps:** it gets the sum of their figures. - **No figure for a size:** there is no warning and no new stop. The same applies if any one of several steps has no figure. - **Sent-back work:** the fix task that follows builds no step, so it has no expected cost. Review loops and retries inside one task count against that task's figure. - **Who can extend the stop:** only you. The plan's owner is told but cannot add budget, and the stop doesn't pass through the owner or the Desk first. - **Existing task budgets:** a `salon.json` budget stays a separate limit, and adding to one does not raise the other.  The plan says the concept and manual documents, including SAL-CN-13, are updated by the steps that change the behaviour.  **Not checked** - I could not run `salon plan check`; salon runs it next. - I did not find the pause/abort plan in my copy of the project. `SAL-PL-53d` only says this stop keeps "Over budget" and does not use "Paused". The two plans will probably edit some of the same page files. | 150918 | 483bbc10 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Decided quotes the request's words as the person's   Under "Decided", five entries begin `The person (2026-12-19): "…"` and quote sentences that the person never said. The first five come from the request's "What is wanted" list, and the sixth ("A stop at twice the figure is a budget stop as today, not that plan's pause") comes from its "Related" paragraph. The Desk wrote those sentences. The person's only words are the quote under the plan's title. Their content belongs under "Decided", because it is what the request says, but the attribution is false. Name those sentences as the request's (for example "The request (2026-12-19): …"), and keep "The person (2026-12-19)" only for the person's own quote. - to fix: SAL-PL-53d names no place in the plan's view   SAL-PL-53d says "The plan, and the step's own view, show each step over its estimate and by how much", but does not say where in the plan's view this appears: the step list, the figures, the fields for state and next step (`PlanDoingLine`), or somewhere else. It also cites no rule of `docs/salon/styles/layout.md` for that place. The task's part is placed and cited: the head, which layout.md line 110 allows above the tabs, and the Budget tab, whose rule at line 123 the step changes. Name the part of the plan's view where an overrun is drawn, and the layout.md rule for that part. Note that layout.md line 76 says a plan step with one task has no view of its own, so say what "the step's own view" means for such a step. - to fix: SAL-PL-53d is larger than its unmarked size   SAL-PL-53d draws the overrun in the task's head in the column and on the task page, in the Budget tab, in the plan's view and in the step's view. It also carries the figures through `PlanView`/`WorldView`, adds a mock scene with two states, and rewrites a rule of layout.md and page.md. On top of that it is checked with `look` at two widths. That reaches further than SAL-PL-53b, which is marked `large`, and further than SAL-PL-53a, which is unmarked. Mark SAL-PL-53d `large`, or split the plan's view from the task's view. - follow-up: Owner cannot extend a twice-the-estimate stop   Under "The author's choices", the plan says the person alone extends this stop, and that the stop is no escalation of the plan. The request supports this ("waits for the person… The plan's owner is told"). But the request's "as at a task budget today" would, in a plan, pass through the owner first (`Owner.Escalated` in `src/Salon.Core/Owner.cs:76`). At the gate the person may want to confirm that taking `add_budget` away from the owner for this stop is meant. | 117942 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I fixed the three review points in `docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md`. I changed no code and asked you no questions.  **What changed** - **Attribution:** under "Decided", the six sentences from the task's wording are now "The request (2026-12-19)". Only your own quote is "The person", and I added it there too. - **Where the plan's view shows an overrun:** it's now its own step, `SAL-PL-53f`. An "Over estimate" list sits directly above the plan's budget meter, never folded. A step with several tasks shows the amount in its own view. A step with one task has no view of its own, so you read the overrun in the task's head. - **Step size:** splitting out `SAL-PL-53f` leaves `SAL-PL-53d` covering only the task's view. - **Extending the stop:** the plan now says this differs from today, where the plan's owner may extend a `salon.json` budget stop.  **The steps** - `SAL-PL-53a`: each plan task records its expected cost, taken from its step's size, when it starts. - `SAL-PL-53b`: the task stops at twice that cost. "Add budget", "Decline" and `salon budget` work as they do today. - `SAL-PL-53c`: the plan's owner is told once when a task goes over, and again when one stops. - `SAL-PL-53d`: the task's view shows how far over estimate it is. - `SAL-PL-53f`: the plan's view lists the steps over estimate. - `SAL-PL-53e`: a gate for you to look at the result.  **Rules I chose that you may want to change** - **Part of a split step:** each part's task gets the whole step's figure. Sharing it among the parts would warn on almost every part, because each runs its own review. - **Task building several steps:** it gets the sum of their figures. - **No figure for a size:** there is no warning and no new stop. The same applies if any one of several steps has no figure. - **Sent-back work:** the fix task that follows builds no step, so it has no expected cost. Review loops and retries inside one task count against that task's figure. - **Who can extend the stop:** only you. The plan's owner is told but cannot add budget. Please confirm you want this when you approve. - **Existing task budgets:** a `salon.json` budget stays a separate limit, and adding to one does not raise the other.  SAL-CN-13 and the other concept and manual documents are updated by the steps that change the behaviour.  **Not checked** - I could not run `salon plan check`; salon runs it next. - I did not find the pause and abort plan in my copy of the project. The two plans will probably edit some of the same page files. | 67449 | deaad6b6 |
| check | 2 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I wrote the plan `SAL-PL-53` in `docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md`. I changed no code and asked you no questions.  The last plan check refused it because one step was lettered out of order. The plan's view step is now `SAL-PL-53e` and the gate is `SAL-PL-53f`, with the references to them updated.  **The steps** - `SAL-PL-53a`: each plan task records its expected cost when it starts, taken from its step's size. - `SAL-PL-53b`: the task stops at twice that cost. "Add budget", "Decline" and `salon budget` work as they do today. - `SAL-PL-53c`: the plan's owner is told once when a task goes over, and is also told when one stops. - `SAL-PL-53d`: the task's view shows how far over estimate it is. - `SAL-PL-53e`: the plan's view lists the steps over estimate. - `SAL-PL-53f`: a gate where you look at the result.  **Rules I chose, which you may want to change when you approve** - **Part of a split step:** each part's task gets the whole step's figure. Sharing it among the parts would warn on almost every part, because each runs its own review. - **Task building several steps:** it gets the sum of their figures. - **No figure for a size:** there is no warning and no new stop. The same applies if any one of several steps has no figure. - **Sent-back work:** the fix task that follows builds no step, so it has no expected cost. Review loops and retries inside one task count against that task's figure. - **Who can extend the stop:** only you. The plan's owner is told but cannot add budget. This differs from a `salon.json` budget stop today, which the owner may extend. - **Existing task budgets:** a `salon.json` budget stays a separate limit, and adding to one does not raise the other.  The steps that change the behaviour also update `SAL-CN-13` and the other concept and manual documents.  **Not checked** - I could not run `salon plan check` on the relettered plan; salon runs it next. - I did not find the pause and abort plan in my copy of the project. The two plans will probably edit some of the same page files. | 26474 | 9dd32780 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Owner cannot extend a twice-the-estimate stop   Under "The author's choices", only the person may extend a stop at twice the estimate. The owner has no `add_budget` for it, and the stop is no escalation (`Owner.Escalated`, src/Salon.Core/Owner.cs:76). The request supports this ("waits for the person… The plan's owner is told"). But at a task budget today, a plan's stop goes to the owner first. At the gate, the person may want to confirm that leaving the owner out is what they meant. | 70454 |  |

## Texts that judged

- review attempt 2: role `4B38BB727C16A85D`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 1
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 24, `list_files` 1, `search_files` 25, `plan_note` 1
- review attempt 1: `read_file` 9, `search_files` 12, `list_files` 1, 1 refused
- plan attempt 2: `list_files` 2, `read_file` 5, `search_files` 6, `plan_note` 1
- plan attempt 3: `list_files` 1, `read_file` 1, `search_files` 1, `plan_note` 1
- review attempt 2: `read_file` 3, `search_files` 7

## Loops

- review back to plan, iteration 1
- check back to plan, iteration 1

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: Owner cannot extend a twice-the-estimate stop   Under "The author's choices", only the person may extend a stop at twice the estimate. The owner has no `add_budget` for it, and the stop is no escalation (`Owner.Escalated`, src/Salon.Core/Owner.cs:76). The request supports this ("waits for the person… The plan's owner is told"). But at a task budget today, a plan's stop goes to the owner first. At the gate, the person may want to confirm that leaving the owner out is what they meant."

## Files reported changed

- `docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md`
