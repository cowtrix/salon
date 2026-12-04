---
plan: SAL-PL-11
outcome: finished
approved: 2026-12-03T13:14:39Z
ended: 2026-12-03T23:03:10Z
branch: sal/pl-11
into: main
base: aae5ca7e7d06213fad6ebd6aeb7a7d73a8f67402
tokens: 1358319
budget: 3900000
---

# Plan SAL-PL-11

Finished: its last gate, g, landed in main.

## Steps

- **a** **The reviewer judges what is now asked.** `TaskState` keeps every note a task was retried with, with its date, for the life of the task. `PromptBuilder` shows them to each Verify step, and to each later attempt of the author they were first given to, saying that they may withdraw or correct what the task asked and that a plan's step line as approved still stands. For a task that has a territory, a Verify step is also told the paths the author could write, not to fail the change for leaving out what lay outside them, and to say so in its findings. Changes `src/Salon.Core/TaskState.cs` and `src/Salon.Core/PromptBuilder.cs`. Tests in `Salon.Core.Tests`: a note outlives the author's attempt and a loop back, reaches the reviewer, and a task of no plan is told of no territory.
  Size: unmarked. SAL-TK-135 (138,162 tokens): merged.
- **b** **The owner is told the territory.** What the owner is told of a ready step (`Owner.ReadyText`) lists the plan's territory, and the description of `brief` says that a brief asks for no change outside it and that such a change is to be passed up. No brief is refused for its paths. Changes `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests`.
  Size: unmarked. SAL-TK-153 (123,919 tokens): merged.
- **c** **A task resolves its own conflict.** Where a task of a plan would end approved and its work conflicts with the plan's branch, salon begins the merge of that branch into the task's with the marks left, records it in the task's log with the commit that is its base from then on and the marked files, and runs again the author that the last step's loop goes back to, told which files to resolve and not to run git; the checks and review follow as before, with the loops counted from nothing. The author is told what `step-conflict.md` holds and the reviewer what `review-conflict.md` holds, both under "The words". `Driver.MarksLeft` holds these files as it does a mend's. A conflict in the plan's document is written by salon, as the plan's branch has it with the task's ticks and splits made again. The task escalates as now, saying which, where a conflicted file is one the author may not write, the document cannot be so written, the workflow's last step has no loop to an author, git cannot say, or it has done this twice. Changes `src/Salon.Core/Events.cs`, `TaskState.cs`, `TaskPlanChanges.cs`, `PromptBuilder.cs`, new `step-conflict.md` and `review-conflict.md` in `src/Salon.Core/Texts/`, and `src/Salon.Engine/Driver.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests`: two tasks that change the same lines both merge; adjacent ticks in the document; a mark left; each way it escalates; what the author and the reviewer are told.
  Size: unmarked. SAL-TK-154 (357,421 tokens): merged.
- **d** **A merge by hand is recorded.** `salon update` records as brought up to date a task whose branch is at one merge commit whose first parent is the task's head and whose second is a commit that the plan's branch, or for a task of no plan the repository's, holds and the task did not, whatever its message and author; the second parent is the base from then on. It is held, with the reason, where a file the two conflicted in still has a mark, and for anything else the branch was moved to, saying the form it takes; a task with no work yet whose branch is at a commit that branch holds is recorded as now. The escalation of a task whose work conflicts says that it may be merged by hand on the task's branch and recorded with `salon update`, then retried. Changes `src/Salon.Engine/Driver.cs`. Tests in `Salon.Engine.Tests`.
  Size: unmarked. SAL-TK-158 (154,008 tokens): merged.
- **e** **The planner orders and words steps.** `plan.md` and `review-plan.md` hold the words under "The words". Changes `src/Salon.Core/Texts/plan.md` and `review-plan.md`. Tests in `PlanWorkflowTests` hold the words.
  Size: unmarked. SAL-TK-155 (42,159 tokens): merged.
- **f** **The approval says what runs side by side.** `Salon.Core` works out, for a plan, the pairs of steps and parts that a task does, unticked and not dropped, where neither comes after the other, directly or through others, a part also coming after what its step does. `salon plan check` says them for each plan not approved that has any, a line for each step naming those it may run beside, and `salon plan approve` says the same of the plan it approves. `PlanView.OfUnapproved` carries the same lines, and the page shows them under "Side by side" beside the plan's territory and budget, above its Approve, and nothing where there are none. Nothing is refused for it. The same lines also name each step or part of another plan that is approved and not ended, unticked on that plan's branch and not dropped, where neither step comes after the other, directly or through others, so a plan approved beside a running plan is shown what it may run beside. Changes a new file in `src/Salon.Core/`, `src/Salon.Core/PlanView.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.UI/Components/PlanCommands.razor`. Tests in `Salon.Core.Tests`, `Salon.Host.Tests`, `Salon.UI.Tests` and beside the tests of `PlanCheck`, one of which names a step of another, running plan.
  Size: unmarked. SAL-TK-156 (301,547 tokens): merged.
- **g** **Landing.** What the plan built lands.
  Landed 2026-12-03T23:03:10Z.

## Landings

- 2026-12-03T23:03:05Z gate g: approved by cowtrix.
- 2026-12-03T23:03:10Z gate g: landed.

## Carried after taking in

- 2026-12-03T15:58:57Z checks at b541492ff217. No check was run there. Carried: 'build' passed at 3d484309a167 (4 paths changed since); 'test' passed at 3d484309a167 (4 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,358,319 of 3,900,000 tokens used: 1,117,216 by its tasks, 241,103 by its owner's turns.
- Approved with 3,900,000 by cowtrix.

## Friction

None the plan's log has.
