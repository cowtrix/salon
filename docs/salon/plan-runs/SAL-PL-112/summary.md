---
plan: SAL-PL-112
outcome: landed
approved: 2026-12-30T09:32:00Z
ended: 2027-01-01T07:18:50Z
branch: sal/pl-112
into: main
base: df5c738db95fa62119edaff9c3b5d9c9d88c8308
tokens: 5280476
budget: 6143160
---

# Plan SAL-PL-112

Landed: its last gate, e, landed in main. At that landing these waited on the person to be marked done: SAL-PL-112f.

## Steps

- **a** **File clash refused; side by side goes.** In `PlanChoices.CheckSharedFiles` (`src/Salon.Core/PlanChoices.cs`), a clash between a step of a plan not approved and a step of an approved plan is reported on the unapproved one, whatever the numbers of the two. Two approved plans are still refused nothing. `PlanSideBySide.Lines` is removed, keeping `Ended`, with `PlanView.SideBySide`, its comparison in `src/Salon.Host/FolderTaskFeed.cs`, the "Side by side" entry and `.plan-beside` style of `PlanCommands.razor`, and `WriteSideBySide` in `src/Salon.Cli/PlanCheck.cs`; the message there about an unread plan stops naming "side by side". The step changes the description of `SharedFile` in `docs/salon/concepts/SAL-CN-7-plan.md`. In `tests/Salon.Core.Tests/PlanTests.cs`, `An_approved_plans_step_is_compared_with_and_never_refused` asserts the gap: its name stays true, and a new test catches a draft that is approved beside a running plan of a higher number with a path they share and no `Same file:` item. The tests of the lines are removed.
  Size: unmarked. SAL-TK-1161 (657,572 weighted tokens): merged.
- **b** **Land the removal of side by side.** Judge from the account whether a draft plan that would clash with a running plan over a file is refused, and whether the long list is gone from the column and the command line.
  Landed 2026-12-31T05:59:57Z.
- **c** **Budget, territory, branch shown once.** In `PlanCommands.razor`, the budget is drawn in one block in one place, as "The author's choices" says, with figures in view through `TokenCount`, which keeps exact figures reachable. Before approval the budget is the document's where the document names one, else the worked total; the fold shows `PlanBudget.Account()` without its closing "Budget:" line, and where the document names the figure the fold is called "What its steps come to". The line that no budget is worked out stays. Territory and branch are drawn under the budget. `PlanView.Of` sets `Territory` from `PlanState.Territory`, and `Same` in `FolderTaskFeed.cs` compares it. `ApprovePlanAsync` in `src/Salon.Host/PlanMoves.cs`, and the like in `src/Salon.Mock/MockWorld.cs`, give no facts and no details; warnings, next step and the answers to landings, marks and changes stay. "Tokens" leaves `TaskFacts.razor`, and "Usage" where nothing is left under "Usage". Every task view that has tabs keeps the figure in the Budget tab. A merge's column, which `WorldColumn.razor` draws with `TaskFacts` and no tabs, loses the figure and gains no Budget tab: the Budget tab of the merge's task holds the figure. "Latest commit" leaves the Desk's Status in `WorldColumn.razor`. In `docs/salon/styles/layout.md`, "The right-hand column", the step adds the rule that a fact is shown once and has one home, names the home of a plan's budget, territory and branch and what may stand twice, and changes the lines on the Budget meter and on a move's answer to agree. The lines there that start "A task's facts are one line below the toolbar" and "Status holds what the Desk is doing" stay true. `docs/salon/manual/page.md` says the same as `layout.md`, and changes two more passages: the Status of "A Desk's column" no longer gives the counts "with the latest commit", and the facts that "The column leads with the person" lists as "repository, timing and usage" have a usage group only for a task that sent a search. Scenes in `src/Salon.Mock/Scenes.cs` show a plan not approved, just approved, running, out of budget, at a gate and landed; the author looks at them in light and dark, at desk width and 390 pixels. Tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` catch a budget or a count of steps shown twice after an approval and a budget with no figure in view.
  Size: large. SAL-TK-1261 (1,099,424 weighted tokens): merged.
- **d** **Steps listed by gate.** In `WorldColumn.razor`, a list replaces the row of letters `StepMarks`, in the same place in every state of a plan. Each row is a button that selects its step, and holds the letter, the whole title, the state in words with an icon, and every wait the document gives, as "after b, c"; a wait on a choice reads "choice m". The state is that of the step's node in `WorldView`, so that waiting on you, next, waiting inside, stalled, paused and held by a gate read as on the plane. A `human` step says "yours" before its turn too, and a step that spends says "spends". Rows are grouped under the gate that lands them, headed "Lands at gate d", the gate's own row among them. `PlanView.Of` gives each `PlanStepView` that gate from `PlanDocument.GateCarrying` and the waits on tasks and whole plans, and `PlanStepView.Same` compares both. No row stands above a row of its group that it waits on, and rows otherwise keep the document's order. A step that no gate carries stands in a group "After gate d", below the last gate that the step waits on, or in a last group where it waits on none. A group whose gate has landed is one fold, left open where a row of it waits on the person or has failed. In `PlanCommands.razor`, "Landed, waiting on you" and "Failed" name each step by its letter as a button that selects the step, for a plan that runs as for a landed one, as far as SAL-PL-111 leaves them; "Left to do" and "Kept" give counts alone; "Over estimate" gives letter and amount without the title. In `docs/salon/styles/layout.md`, "The right-hand column", the list becomes the home of a plan's steps and "Over estimate" the home of its overruns, and the line on "Over estimate" changes to agree. `docs/salon/manual/page.md` says the same, in place of its lines on the row of marks. Scenes show a plan of 3 steps and one of 20 with two gates or more; the author looks at them in light and dark, at desk width, widened and 390 pixels. Tests copy `A_plans_steps_are_marks_named_by_letter_and_state_and_a_choice_is_not_one_of_them` in `tests/Salon.UI.Tests/PlanColumnTests.cs`, and catch a step missing from the list, a title or state only in a tip, a step under a gate that does not land it, and a waiting row hidden in a fold. `ColumnOrder.Figures` in `ColumnOrderTests.cs` and the other tests that read `.step-marks` read the list.
  Size: large. SAL-TK-1265 (1,585,431 weighted tokens): merged.
- **g** **Steps' total beside a named budget.** In `PlanCommands.razor`, where a plan not approved names its own budget and a total is worked out from its steps, the fold "What its steps come to" gives that total, the owner's share included, in view in its summary, so that the person need not add two lines to compare it with the budget asked. Where the budget is the worked total itself, the fold does not repeat it, as now. No move's answer gives details any more, so `PlanResult.Details` and `PlanDetail` are removed from `src/Salon.UI/ITaskCommands.cs`, with the fold that draws them in `PlanAnswer.razor` and its styles in `salon.css`; facts, warnings and the next step stay. `docs/salon/manual/page.md` loses its sentence on when a detail is open, and it and `docs/salon/styles/layout.md` say that the fold gives the steps' total beside a budget the document names. Tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` catch the total missing beside a named budget and the total shown twice where it is the budget.
  Size: small. SAL-TK-1271 (279,050 weighted tokens): merged.
- **e** **Land the step list and single budget.** Judge from the three accounts whether every step is in the list with its title and state, whether each fact of a plan and a task has one home, whether a budget the document names stands beside what its steps come to, and whether the author looked at the column at desk width and on a phone.
  Landed 2027-01-01T07:18:50Z.
- **f** **Read three plans in the column.** On the installed build, open on the computer and on a phone a plan that waits for approval, a running plan and a plan at a gate. Say whether the steps and the order of work can be read, and name any fact that stands twice.
  Not done.

## Mends

- SAL-TK-1214: merged.
- SAL-TK-1275: merged.

## Landings

- 2026-12-30T15:21:46Z gate b: checks at 2a4be8a07706. Carried, not run there: 'build' passed at 2a4be8a07706 (0 paths changed since); 'test' passed at 2a4be8a07706 (0 paths changed since).
- 2026-12-31T02:43:36Z gate b: approved by cowtrix.
- 2026-12-31T05:59:06Z gate b: checks at 62badb433dab. No check was run there. Carried: 'build' passed at 62badb433dab (0 paths changed since); 'test' passed at 62badb433dab (0 paths changed since).
- 2026-12-31T05:59:57Z gate b: landed.
- 2027-01-01T05:14:16Z gate e: checks at 22ef5e257163. The advisory check 'process' timed out, which did not hold the gate. Carried, not run there: 'build' passed at 22ef5e257163 (0 paths changed since); 'test' passed at 22ef5e257163 (0 paths changed since).
- 2027-01-01T07:13:23Z gate e: approved by cowtrix.
- 2027-01-01T07:17:13Z gate e: checks at cfe08bbe6706. No check was run there. Carried: 'build' passed at cfe08bbe6706 (0 paths changed since); 'test' passed at cfe08bbe6706 (0 paths changed since).
- 2027-01-01T07:18:50Z gate e: landed.

## Carried or skipped after taking in

- 2027-01-01T01:37:18Z checks at d9b917424e7a. No check was run there. Skipped: 'build' (nothing it reads changed); 'test' (nothing it reads changed).

## Carried after a task's merge

- 2026-12-30T13:20:37Z checks of task 20261230-2058-reviewed's merge at f5deb0740e35. No check was run there. Carried: 'build' passed at 819d772780b7 in task 20261230-2058-reviewed's check step (2 paths changed since); 'test' passed at 819d772780b7 in task 20261230-2058-reviewed's check step (2 paths changed since).
- 2026-12-31T05:53:47Z checks of task 20261231-1643-reviewed's merge at 62badb433dab. No check was run there. Carried: 'build' passed at 8f7b0644656d in task 20261231-1643-reviewed's check step (2 paths changed since); 'test' passed at 8f7b0644656d in task 20261231-1643-reviewed's check step (2 paths changed since).
- 2027-01-01T02:39:17Z checks of task 20270101-1240-reviewed-2's merge at 3b02fda3e3b3. No check was run there. Carried: 'build' passed at fb96aacdaf29 in task 20270101-1240-reviewed-2's check step (2 paths changed since); 'test' passed at fb96aacdaf29 in task 20270101-1240-reviewed-2's check step (2 paths changed since).
- 2027-01-01T03:52:01Z checks of task 20270101-1343-reviewed's merge at 97e7bb4b08d7. No check was run there. Carried: 'build' passed at 55cd3adf38ae in task 20270101-1343-reviewed's check step (3 paths changed since); 'test' passed at 55cd3adf38ae in task 20270101-1343-reviewed's check step (3 paths changed since).
- 2027-01-01T04:08:03Z checks of task 20270101-1452-reviewed's merge at ba3033e93f6e. No check was run there. Carried: 'build' passed at 0d43cf5afe10 in task 20270101-1452-reviewed's check step (2 paths changed since); 'test' passed at 0d43cf5afe10 in task 20270101-1452-reviewed's check step (2 paths changed since).

## Changes

- 2027-01-01T02:39:55Z change 1 proposed: Where a plan names its own budget, you would have to add two figures to compare it with what its steps come to. One small step shows that total and removes the answer's details, which nothing uses now.
  - Added: - [ ] [[g]] {after d; small} **Steps' total beside a named budget.** In `PlanCommands.razor`, where a plan not approved names its own budget and a total is worked out from its steps, the fold "What its steps come to" gives that total, the owner's share included, in view in its summary, so that the person need not add two lines to compare it with the budget asked. Where the budget is the worked total itself, the fold does not repeat it, as now. No move's answer gives details any more, so `PlanResult.Details` and `PlanDetail` are removed from `src/Salon.UI/ITaskCommands.cs`, with the fold that draws them in `PlanAnswer.razor` and its styles in `salon.css`; facts, warnings and the next step stay. `docs/salon/manual/page.md` loses its sentence on when a detail is open, and it and `docs/salon/styles/layout.md` say that the fold gives the steps' total beside a budget the document names. Tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` catch the total missing beside a named budget and the total shown twice where it is the budget. - Files: `src/Salon.UI/Components/PlanCommands.razor`, `src/Salon.UI/Components/PlanAnswer.razor`, `src/Salon.UI/ITaskCommands.cs`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/PlanColumnTests.cs`, `tests/Salon.Host.Tests/PlanResultTests.cs`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md` - Same file: open steps of other plans edit other parts of these files; a conflict is merged by hand.
  - Changed e, which was: - [ ] [[e]] {after d; gate} **Land the step list and single budget.** Judge from the two accounts whether every step is in the list with its title and state, whether each fact of a plan and a task has one home, and whether the author looked at the column at desk width and on a phone. - Read: account of SAL-PL-112c - Read: account of SAL-PL-112d
  - and would be: - [ ] [[e]] {after d, g; gate} **Land the step list and single budget.** Judge from the three accounts whether every step is in the list with its title and state, whether each fact of a plan and a task has one home, whether a budget the document names stands beside what its steps come to, and whether the author looked at the column at desk width and on a phone. - Read: account of SAL-PL-112c - Read: account of SAL-PL-112d - Read: account of SAL-PL-112g
- 2027-01-01T03:26:39Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

5,280,476 of 6,143,160 weighted tokens used: 3,946,386 by its tasks, 1,334,090 by its owner's turns.
- Approved with 6,143,160 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 90165fcaa9b6 to 18753e1b51c3.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 00d6f7e52c67 to 10fcf753e332.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 10fcf753e332 to a506414603c3.
- main conflicted with the plan's branch in src/Salon.Core/PlanChoices.cs.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- The advisory check 'process' timed out for the landing at gate e, which did not hold the gate.

By task, as each task's log shows it:

- SAL-TK-1161: waited 1, review finding 1.
- SAL-TK-1214: none.
- SAL-TK-1261: refused 3, waited 1, review finding 1, compressed 1.
- SAL-TK-1265: refused 2, waited 1, review finding 1, compressed 1.
- SAL-TK-1271: none.
- SAL-TK-1275: none.
