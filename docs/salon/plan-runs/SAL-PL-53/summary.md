---
plan: SAL-PL-53
outcome: finished
approved: 2026-12-18T15:12:45Z
ended: 2026-12-19T00:01:50Z
branch: sal/pl-53
into: main
base: 97aaf76d6f458bd2bdfab60a473ea2af350614e2
tokens: 1572923
budget: 5221852
---

# Plan SAL-PL-53

Finished: its last gate, f, landed in main.

## Steps

- **a** **Expected cost fixed at task start.** `Salon.Core` defines a task's expected cost from the plan's document, the steps the task builds and the past tasks, using the figures of `PlanBudget`: the step's size figure; the whole step's figure, once, for any parts of one split step; the sum for several steps; none where any built step has no figure, and none for a task that builds no step, such as a mend. The driver in `src/Salon.Engine/` works the expected cost out with `PlanPricing` when a task of an approved plan starts, reading the sizes from the plan's document as the task's base has it, and records it in `TaskStarted`. `TaskState` and `TaskView` carry the expected cost, and `TaskView` says by how much the task's weighted tokens are past it, or nothing. A log without the record has no expected cost, and a later change of past tasks or of the step's size does not move a recorded one. Update SAL-CN-13 with the rules under "The author's choices" for a part, several steps, no figure and a revision. First-tier tests on the simulated repository start plan tasks and check the recorded figure for a sized step, a part, a step with no figure and a mend.
  Size: unmarked. SAL-TK-588 (230,922 weighted tokens): merged.
- **b** **Budget stop at twice the estimate.** A task with an expected cost stops before its next agent step once its weighted tokens reach twice the expected cost, plus what has since been added to that bound. `BudgetExceeded` records that the stop is the step's, and where the `salon.json` budget is reached too the stop is the step's. `BudgetRaised` adds only to the bound the task stopped at, and gives no `salon.json` budget to a task that had none. `TaskView.Budget` and `BudgetStop` give the bound that stopped the task, or else the lowest bound set, so `salon budget`, the toolbar's "Add budget" and "Decline" and the suggested amounts work unchanged; `Driver.RaiseBudgetAsync` refuses an amount that does not clear what is used. The plan's owner is refused `add_budget` for the step's stop, and the stop is no escalation of the plan (`Owner.Escalated`). Every place that names why a task stopped (`Desk`, `Friction`, `SummaryWriter`, the command line) says twice the step's estimate. The plan's and the limit's stops are as before. Update SAL-CN-13, SAL-CN-3 (no `add_budget` and no passing up for this stop) and `docs/salon/manual/commands.md` for `salon budget`. First-tier tests catch: a task that runs on past twice the estimate; an addition that does not let the task go on; an owner that extends the step's stop.
  Size: large. SAL-TK-591 (291,163 weighted tokens): merged.
- **c** **Owner told of a step over estimate.** The plan's owner is told once for each task whose weighted tokens pass the task's expected cost, with the step, what was used, the expected cost and by how much the task is over: at the server's next look while the task runs or waits, and with the task's end where the task ended first. The message asks for nothing and is no escalation. The plan's owner is also told when a task stops at twice the expected cost, that the stop waits on the person and that the owner has no tool to extend it. The change is in `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`, with any new passage written as `src/Salon.Core/` writes the owner's news. Update SAL-CN-12. First-tier tests catch an owner told twice, an owner never told of a task that passed the figure and ended between two looks, and an owner told of a task within its figure.
  Size: small. SAL-TK-595 (171,464 weighted tokens): merged.
- **d** **Task view shows the estimate.** A task past its expected cost says in the head of its detail, above the tabs and never folded, "Over estimate" with the amount over, in the column and on the task page. The task's Budget tab shows the estimate beside the budget. A stop at twice the estimate reads and is moved as a budget stop does today ("Over budget", "Add {amount}", "Other amount", "Decline"), and its command block shows `salon budget`. The stop does not use the word "Paused" or a mark of the plan for pausing and aborting work, which is left to that plan. The change is in `src/Salon.UI/`, from what `TaskView` carries; `src/Salon.Mock/Scenes.cs` gains a scene of a plan with a task over its estimate and a task stopped at twice it. Under "A task's body" in `docs/salon/styles/layout.md`, only the head, the toolbar, the facts and what needs the person stand above the tabs, and "**Budget** is the spend against the task's limit": the step keeps the first rule, with the overrun as part of the head, and changes both lines to say so and to say that the Budget tab also shows the estimate. Update `docs/salon/manual/page.md`, with the new scene. Check the scene with `look`, at full width and at 640 pixels.
  Size: unmarked. SAL-TK-596 (238,476 weighted tokens): merged.
- **e** **Plan view lists steps over estimate.** The plan's view in the column says which steps are over their estimate and by how much: a list headed "Over estimate", one line for each such step with the step's letter, title and amount over, among the figures, directly above where the plan's Budget meter stands (`PlanCommands.razor`), and there also where the plan has no meter. The row of step marks and the plan's state and next step (`PlanDoingLine`) are unchanged. A step that has a view of its own, as a step with several tasks does, says "Over estimate" with the amount above its "Tasks" heading. A step with one task has no view of its own (`docs/salon/styles/layout.md`, "The right-hand column"), so the head of the task's detail, from `SAL-PL-53d`, is where that step's overrun is read. A step's amount is the most that any one of the step's listed tasks is over. The rule of "The right-hand column" that figures and findings come after what waits on the person is kept, the list is never folded, and the step adds the list and the step's line to that part of `layout.md`. `src/Salon.Core/` carries the figures to `PlanView` or `WorldView`; the words are in `src/Salon.UI/`; the scene of `SAL-PL-53d` in `src/Salon.Mock/Scenes.cs` shows the list. Update `docs/salon/manual/page.md`. A first-tier test catches a plan that does not name a step over its estimate, or names a step within it. Check the scene with `look`, at full width and at 640 pixels.
  Size: unmarked. SAL-TK-600 (180,718 weighted tokens): merged.
- **f** **Step budgets land.** The person looks at the new scene's plan, task over estimate and task stopped at twice it, and at what the owner is told.
  Landed 2026-12-19T00:01:50Z.

## Landings

- 2026-12-19T00:01:44Z gate f: approved by cowtrix.
- 2026-12-19T00:01:50Z gate f: landed.

## Carried after taking in

- 2026-12-18T15:21:49Z checks at 98e3f7ad39f0. No check was run there. Carried: 'build' passed at b91ebc8db9a0 (3 paths changed since); 'test' passed at b91ebc8db9a0 (3 paths changed since).
- 2026-12-18T15:40:42Z checks at dbf4ed39252c. No check was run there. Carried: 'build' passed at b91ebc8db9a0 (4 paths changed since); 'test' passed at b91ebc8db9a0 (4 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,572,923 of 5,221,852 weighted tokens used: 1,112,743 by its tasks, 460,180 by its owner's turns.
- Approved with 5,221,852 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-588: refused 3, review finding 1, said 1.
- SAL-TK-591: refused 1, waited 1, review finding 1.
- SAL-TK-595: refused 1, waited 1, review finding 1.
- SAL-TK-596: refused 1, waited 1, review finding 1.
- SAL-TK-600: waited 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-588 implement attempt 1:
  > SimulatedRepository.UncommittedPaths opens every file, so it throws IOException while a driver holds a task.lock; git would not. PlanPricing.Read called mid-start failed, was caught, and every figure read null: about six test runs to find. The simulation skipping files it cannot open, or task.lock as git sees it, would have spared this.
