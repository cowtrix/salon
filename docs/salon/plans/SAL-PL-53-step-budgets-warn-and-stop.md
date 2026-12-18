# Plan tasks get a budget from their step's size: warn past it, stop at twice it

The person (2026-12-19): "we estimate the budget per step in a plan, by it's size. We should warn
when a step goes above that budget, and pause when it goes 2x over budget to wait for user
confirmation (with similar budget extension widget/ux flow)".

Display title: Step budgets

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/styles/layout.md

## What is there already

- `PlanBudget` (`src/Salon.Core/PlanBudget.cs`) gives each `StepSize` a `SizeFigure` in weighted
  tokens from `PastTask`s, and no figure (`FigureRule.None`) where there is no past task to take
  one from. A part has no size, and a split step is summed once, by its own size.
- `PlanPricing.Read` (`src/Salon.Engine/PlanPricing.cs`) reads the plans and the committed past
  tasks of the main checkout, weighed under its `salon.json`.
- The driver writes `TaskStarted` (`src/Salon.Core/Events.cs`) with the task's `Plan`, `Steps` and
  `Budget` (`salon.json`'s, or `--budget`). Nothing of the step's figure is recorded.
- `Planner.OverBudget` (`src/Salon.Core/Planner.cs`) stops a task before an agent step once
  `WeightedTokens` reaches `Budget`, and the driver appends `BudgetExceeded`. `BudgetRaised` adds
  to `Budget` in `TaskState`. `Driver.RaiseBudgetAsync` (`salon budget`, and the page) refuses a
  plan's or a limit's stop.
- On the page such a stop is `Stands.OverBudget` (`src/Salon.UI/Acts.cs`): "Add {amount}", "Other
  amount" and "Decline". `Toolbar.razor` offers the budget again, or what clears what is used.
- `Owner.Escalated` (`src/Salon.Core/Owner.cs`) makes a task stopped at a budget of its own an
  escalation of its plan, and `OwnerRoom` lets the owner's `add_budget` extend such a task from
  what the plan has left.
- `WaitRule.Task` counts a task stopped for budget as waiting on the person, and its plan and step
  show "waiting inside".

## Decided

- The person (2026-12-19): "we estimate the budget per step in a plan, by it's size. We should warn
  when a step goes above that budget, and pause when it goes 2x over budget to wait for user
  confirmation (with similar budget extension widget/ux flow)".
- The request (2026-12-19): "A plan's task has its step's figure as its expected cost, fixed when
  the task starts."
- The request (2026-12-19): "Past that figure, salon warns: the task's page and the plan's show the
  step is over its figure and by how much, and the plan's owner is told once. The work goes on."
- The request (2026-12-19): "At twice the figure, the task stops before its next agent step and
  waits for the person, as at a task budget today, and the person is offered the same budget flow:
  add an amount (with a suggested one), another amount, or Decline. The plan's owner is told.
  `salon budget` works for it."
- The request (2026-12-19): "A step split into parts, a task a revision sends back, and a step whose
  size has no figure yet (no past tasks) each have a sensible rule; say it."
- The request (2026-12-19): "Both counts are in weighted tokens, as the plan's budget is."
- The request (2026-12-19): "A stop at twice the figure is a budget stop as today, not that plan's
  pause", of the plan being drawn up for pausing and aborting work.

## The author's choices

- **Only a task of an approved plan has an expected cost.** A `--builds` task is a task of no plan.
- **The figure is that of the size alone**, without the owner's share, which pays the owner's
  turns. `PlanBudget` gives the figure even where it refuses a whole plan's budget.
- **A part.** A task that builds parts of a split step is expected to cost the whole step's figure,
  once however many parts it builds. Each part's task runs a whole workflow with its own review,
  and the figures are taken from whole tasks, so a share of the figure would warn on nearly every
  part. A task that splits its step while it runs keeps the figure it started with.
- **Several steps.** A task that builds several steps is expected to cost their figures summed.
- **No figure.** Where any step a task builds has no figure, the task has no expected cost: no
  warning and no stop beyond those of today.
- **A revision.** The mend that follows a merged task or a landing sent back builds no step, so it
  has no expected cost. The plan's log does not tie a mend to one task sent back. A review that
  fails inside a task, and a retry, are the same task and count against its one figure. A step
  started again with `salon task --steps` is a new task with a figure of its own.
- **Two bounds, raised apart.** A task's `salon.json` budget stays a bound of its own. An addition
  raises only the bound the task stopped at, so what the owner adds to a `salon.json` budget never
  moves the bound that waits for the person. Where both are reached, the stop is the step's.
- **The person alone extends a stop at twice the figure.** The request says the task "waits for the
  person", so the owner is told and has no `add_budget` for it, and the stop does not go up through
  owner and Desk: it waits on the person from the start. A stop at a `salon.json` budget still goes
  to the owner first, who may extend it, as today.
- **The suggested amount** follows today's rule, applied to the bound the task stopped at: that
  bound again, or what clears what is used, whichever is more.
- **No setting.** The factor of two is fixed; the request names no other.
- **On the page** the expected cost is called "estimate", the person's word, and the stop keeps the
  words of a budget stop, "Over budget". `salon plan show` is not changed: the request names pages.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-588} **Expected cost fixed at task start.** `Salon.Core` defines a task's expected cost from the plan's document, the steps the task builds and the past tasks, using the figures of `PlanBudget`: the step's size figure; the whole step's figure, once, for any parts of one split step; the sum for several steps; none where any built step has no figure, and none for a task that builds no step, such as a mend. The driver in `src/Salon.Engine/` works the expected cost out with `PlanPricing` when a task of an approved plan starts, reading the sizes from the plan's document as the task's base has it, and records it in `TaskStarted`. `TaskState` and `TaskView` carry the expected cost, and `TaskView` says by how much the task's weighted tokens are past it, or nothing. A log without the record has no expected cost, and a later change of past tasks or of the step's size does not move a recorded one. Update SAL-CN-13 with the rules under "The author's choices" for a part, several steps, no figure and a revision. First-tier tests on the simulated repository start plan tasks and check the recorded figure for a sized step, a part, a step with no figure and a mend.
- [x] [[b]] {after a; by SAL-TK-591; large} **Budget stop at twice the estimate.** A task with an expected cost stops before its next agent step once its weighted tokens reach twice the expected cost, plus what has since been added to that bound. `BudgetExceeded` records that the stop is the step's, and where the `salon.json` budget is reached too the stop is the step's. `BudgetRaised` adds only to the bound the task stopped at, and gives no `salon.json` budget to a task that had none. `TaskView.Budget` and `BudgetStop` give the bound that stopped the task, or else the lowest bound set, so `salon budget`, the toolbar's "Add budget" and "Decline" and the suggested amounts work unchanged; `Driver.RaiseBudgetAsync` refuses an amount that does not clear what is used. The plan's owner is refused `add_budget` for the step's stop, and the stop is no escalation of the plan (`Owner.Escalated`). Every place that names why a task stopped (`Desk`, `Friction`, `SummaryWriter`, the command line) says twice the step's estimate. The plan's and the limit's stops are as before. Update SAL-CN-13, SAL-CN-3 (no `add_budget` and no passing up for this stop) and `docs/salon/manual/commands.md` for `salon budget`. First-tier tests catch: a task that runs on past twice the estimate; an addition that does not let the task go on; an owner that extends the step's stop.
<<<<<<< ae4a00dfe12a60dc169858914a37eb7dc29f4470
- [ ] [[c]] {after b; small} **Owner told of a step over estimate.** The plan's owner is told once for each task whose weighted tokens pass the task's expected cost, with the step, what was used, the expected cost and by how much the task is over: at the server's next look while the task runs or waits, and with the task's end where the task ended first. The message asks for nothing and is no escalation. The plan's owner is also told when a task stops at twice the expected cost, that the stop waits on the person and that the owner has no tool to extend it. The change is in `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`, with any new passage written as `src/Salon.Core/` writes the owner's news. Update SAL-CN-12. First-tier tests catch an owner told twice, an owner never told of a task that passed the figure and ended between two looks, and an owner told of a task within its figure.
- [x] [[d]] {after b; by SAL-TK-596} **Task view shows the estimate.** A task past its expected cost says in the head of its detail, above the tabs and never folded, "Over estimate" with the amount over, in the column and on the task page. The task's Budget tab shows the estimate beside the budget. A stop at twice the estimate reads and is moved as a budget stop does today ("Over budget", "Add {amount}", "Other amount", "Decline"), and its command block shows `salon budget`. The stop does not use the word "Paused" or a mark of the plan for pausing and aborting work, which is left to that plan. The change is in `src/Salon.UI/`, from what `TaskView` carries; `src/Salon.Mock/Scenes.cs` gains a scene of a plan with a task over its estimate and a task stopped at twice it. Under "A task's body" in `docs/salon/styles/layout.md`, only the head, the toolbar, the facts and what needs the person stand above the tabs, and "**Budget** is the spend against the task's limit": the step keeps the first rule, with the overrun as part of the head, and changes both lines to say so and to say that the Budget tab also shows the estimate. Update `docs/salon/manual/page.md`, with the new scene. Check the scene with `look`, at full width and at 640 pixels.
=======
- [x] [[c]] {after b; by SAL-TK-595; small} **Owner told of a step over estimate.** The plan's owner is told once for each task whose weighted tokens pass the task's expected cost, with the step, what was used, the expected cost and by how much the task is over: at the server's next look while the task runs or waits, and with the task's end where the task ended first. The message asks for nothing and is no escalation. The plan's owner is also told when a task stops at twice the expected cost, that the stop waits on the person and that the owner has no tool to extend it. The change is in `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`, with any new passage written as `src/Salon.Core/` writes the owner's news. Update SAL-CN-12. First-tier tests catch an owner told twice, an owner never told of a task that passed the figure and ended between two looks, and an owner told of a task within its figure.
- [ ] [[d]] {after b} **Task view shows the estimate.** A task past its expected cost says in the head of its detail, above the tabs and never folded, "Over estimate" with the amount over, in the column and on the task page. The task's Budget tab shows the estimate beside the budget. A stop at twice the estimate reads and is moved as a budget stop does today ("Over budget", "Add {amount}", "Other amount", "Decline"), and its command block shows `salon budget`. The stop does not use the word "Paused" or a mark of the plan for pausing and aborting work, which is left to that plan. The change is in `src/Salon.UI/`, from what `TaskView` carries; `src/Salon.Mock/Scenes.cs` gains a scene of a plan with a task over its estimate and a task stopped at twice it. Under "A task's body" in `docs/salon/styles/layout.md`, only the head, the toolbar, the facts and what needs the person stand above the tabs, and "**Budget** is the spend against the task's limit": the step keeps the first rule, with the overrun as part of the head, and changes both lines to say so and to say that the Budget tab also shows the estimate. Update `docs/salon/manual/page.md`, with the new scene. Check the scene with `look`, at full width and at 640 pixels.
>>>>>>> fe9e6a19a606ebdb03ae694a7df6376d9c2d86c7
- [ ] [[e]] {after d} **Plan view lists steps over estimate.** The plan's view in the column says which steps are over their estimate and by how much: a list headed "Over estimate", one line for each such step with the step's letter, title and amount over, among the figures, directly above where the plan's Budget meter stands (`PlanCommands.razor`), and there also where the plan has no meter. The row of step marks and the plan's state and next step (`PlanDoingLine`) are unchanged. A step that has a view of its own, as a step with several tasks does, says "Over estimate" with the amount above its "Tasks" heading. A step with one task has no view of its own (`docs/salon/styles/layout.md`, "The right-hand column"), so the head of the task's detail, from `SAL-PL-53d`, is where that step's overrun is read. A step's amount is the most that any one of the step's listed tasks is over. The rule of "The right-hand column" that figures and findings come after what waits on the person is kept, the list is never folded, and the step adds the list and the step's line to that part of `layout.md`. `src/Salon.Core/` carries the figures to `PlanView` or `WorldView`; the words are in `src/Salon.UI/`; the scene of `SAL-PL-53d` in `src/Salon.Mock/Scenes.cs` shows the list. Update `docs/salon/manual/page.md`. A first-tier test catches a plan that does not name a step over its estimate, or names a step within it. Check the scene with `look`, at full width and at 640 pixels.
- [ ] [[f]] {after c, e; gate} **Step budgets land.** The person looks at the new scene's plan, task over estimate and task stopped at twice it, and at what the owner is told.
  - Read: account of SAL-PL-53c
  - Read: account of SAL-PL-53d
  - Read: account of SAL-PL-53e
