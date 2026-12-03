---
plan: SAL-PL-9
outcome: finished
approved: 2026-12-03T13:00:32Z
ended: 2026-12-03T15:54:45Z
branch: sal/pl-9
into: main
base: aae5ca7e7d06213fad6ebd6aeb7a7d73a8f67402
tokens: 1778184
budget: 3109875
---

# Plan SAL-PL-9

Finished: its last gate, f, landed in main.

## Steps

- **a** **The machine, always shown.** The sidebar shows the machine whenever the server has a data folder, idle or not: a bar each for memory and processors, filled to what is held of the budget, the figures as a tip, amber at three quarters or more and red while anything waits; beneath them what holds and what waits, as now. With the sidebar collapsed the two bars stay, thin, at its foot. The feed reads the budget on its first look and whenever the budget file changes. A scene of `serve --mock` shows each colour. Tests in `Salon.UI.Tests` and `Salon.Host.Tests`.
  Size: unmarked. SAL-TK-137 (155,646 tokens): merged.
- **b** **Steps have titles.** A step or part whose text begins with a bold run ending in a full stop has that as its title, without the full stop; `PlanStep` and `PlanStepView` carry it. One without has its first words, cut at 40 characters. The plan check refuses a title longer than 40 characters, or not on one line, with the reason and the right form. The page shows the letter and title wherever it showed the letter alone, the plan's list of steps included, and a selected step shows its title as a heading and the rest of its text beneath. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
  Size: unmarked. SAL-TK-132 (323,173 tokens): merged.
- **c** **The planner writes titles.** `plan.md` tells the planner to title each step, in the words above, and its example steps have titles. `TextsTests` holds the words.
  Size: unmarked. SAL-TK-133 (39,484 tokens): merged.
- **d** **The gate decides its landing.** Selecting the step a landing waits at shows the landing's moves, as the plan's node does. They are Approve, Send back and Discard…, each with its tip from the words above, and Discard… asks to be confirmed as End plan… does; the "About" is gone. End plan… is on the plan's node only, apart from the landing. Tests in `Salon.UI.Tests`.
  Size: unmarked. SAL-TK-134 (144,122 tokens): merged.
- **e** **Add budget beside what is used.** `PlanView` carries, for a plan that runs, what it has used and its budget, from `SpendingLimit.Plan`. The plan's node shows a bar of used against budget, the figures as a tip, amber at three quarters and red when used up, and beside it +10%, +25% and +50% of the budget, each with its tip, and Other… for a number. Tests in `Salon.UI.Tests` and `Salon.Host.Tests`.
  Size: unmarked. SAL-TK-136 (226,143 tokens): merged.
- **h** **An approved landing waits on no one.** A gate whose landing is approved and not yet merged, while the server takes in the repository's branch and runs the checks again, is drawn as running, not as waiting on the person, and is not counted under "Waiting on you"; a landing withdrawn shows as it did before. Tests in `Salon.Core.Tests`.
  Size: unmarked. SAL-TK-140 (124,771 tokens): merged.
- **i** **What a landing is doing.** The plan's log records when checks on the plan's branch begin, which, on which commit, and why: a gate reached, a taking in of a commit it names, a task's merge. `salon plan show` and the landing on the page then say what is under way, as "Checking on 867d777: build passed, process running since 00:46", and each time a landing went round again, the commit that sent it: "Started again: main moved (fa03c14)." A run whose result was dropped because the branch moved says so. A check that fails on the plan's branch keeps, with the end of what it printed, the first errors its reader finds (`DotnetBuildReader`, `DotnetTestReader`, where `reads` names one), so a crash's cause is not cut off; the owner is told those first. Tests in `Salon.Core.Tests`, `Salon.Engine.Tests` and `Salon.UI.Tests`.
  Size: unmarked. SAL-TK-138 (446,313 tokens): merged.
- **f** **Landing.** The page as a whole.
  Landed 2026-12-03T15:54:45Z.
- **g** **Look at the page.** The person uses each of the five on the page with a plan at a gate.
  Not done.

## Mends

- SAL-TK-150: merged.

## Landings

- 2026-12-03T15:54:42Z gate f: approved by cowtrix.
- 2026-12-03T15:54:45Z gate f: landed.

## Carried after taking in

- 2026-12-03T14:23:06Z checks at 9b51afa44b7c. No check was run there. Carried: 'build' passed at 8609d8537e42 (3 paths changed since); 'test' passed at 8609d8537e42 (3 paths changed since).
- 2026-12-03T14:35:22Z checks at 54d94036bb6d. No check was run there. Carried: 'build' passed at 8609d8537e42 (7 paths changed since); 'test' passed at 8609d8537e42 (7 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,778,184 of 3,109,875 tokens used: 1,511,726 by its tasks, 266,458 by its owner's turns.
- Approved with 3,109,875 by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 36a00c2e418a to 8609d8537e42.
- The checks for the landing at gate f were stopped: the branch moved from 8609d8537e42 to 9b51afa44b7c.
- The checks for the landing at gate f were stopped: the branch moved from 9b51afa44b7c to 54d94036bb6d.
- The check 'process' failed for the landing at gate f.
