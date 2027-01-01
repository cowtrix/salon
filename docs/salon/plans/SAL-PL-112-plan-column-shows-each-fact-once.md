# The plan's column lists steps by gate and shows each fact once

A plan's view in the right-hand column is to decide by and to follow. Each fact stands once, in the
same place in every state where it applies. The person, 2026-12-29: "Side-by-side view in a pending
plan approval is uselessly complicated and unreadable, and the post-approval view just shows the
steps in serial order. Both are not particularly valuable."

Territory: src/**, tests/**, docs/salon/styles/layout.md, docs/salon/manual/page.md, docs/salon/concepts/**

Display title: Plan column with steps by gate

Icon: 📋

Specialist: friction

## What is there already

- `PlanCommands.razor` (`src/Salon.UI/Components`) draws a plan's column from the toolbar down:
  holds, the answer to a move, steps landed and failed, the approval section, a landing, checks,
  "Over estimate" and the Budget meter. `WorldColumn.razor` (`src/Salon.UI/World`) then draws the
  steps as a row of letters, `StepMarks`, with each title and wait only in a tip.
- The approval section lists Territory, Budget, "Worked out", "Side by side" and a fold "How it is
  worked out" that bears the worked total again.
- "Side by side" is `PlanSideBySide.Lines` (`src/Salon.Core`), one line for each step a task does.
  `salon plan check` and `salon plan approve` print the same lines (`WriteSideBySide` in
  `src/Salon.Cli/PlanCheck.cs`).
- `PlanChoices.CheckSharedFiles` refuses two steps that list one path with neither after the other
  and no `Same file:` item. It reports on the plan of the higher number and never on an approved
  one. So a draft approved while a plan of a higher number runs is refused nothing for a path they
  share.
- `PlanDocument.GateCarrying` (`src/Salon.Core/Plans.cs`) gives the gate whose landing carries a
  step. `PlanStepView` (`src/Salon.Core/PlanView.cs`) does not hold that gate, and holds the waits
  on steps only: a wait on a task or a whole plan is dropped.
- "Landed, waiting on you" and "Failed" in `PlanCommands.razor` list steps by letter and title.
  "Left to do" and "Kept", for a plan out of budget, list counts and letters. "Over estimate" lists
  letter, title and amount.
- The meter shows used and limit only in its tip and spoken label, and only while the plan runs.
- `ApprovePlanAsync` (`src/Salon.Host/PlanMoves.cs`) answers with the facts Steps, Budget and
  Branch and the details Territory and Budget calculation. The answer stays with the plan.
- `PlanView` carries a territory only for a plan not approved, and no branch. `PlanState.Territory`
  holds the approved one, and `Address.Branch` gives the branch's name.
- A task's tokens and budget stand in `TaskFacts.razor` under "Usage" and in the Budget tab
  (`BudgetPanel.razor`). `WorldColumn.razor` draws `TaskFacts` in a merge's column too, which has no
  tabs. The Desk's latest commit stands under Status and first under Commits.

## Decided

- The person, 2026-12-29: "Budget view in plan is just title and progress bar, with no figures.
  Budget is for some reason shown above, as is a steps count. A piece of data should be shown once,
  with a consistent home for it in the layout."
- The request, 2026-12-30: "What waits on the person comes first and is never folded behind
  figures."
- The request, 2026-12-30: "State is told by words and icon as well as colour, and all of it can be
  reached by keyboard and read by a screen reader. Exact token figures stay reachable."
- **Choice 130 of SAL-TK-1153: How the column shows the steps.** The person, 2026-12-30, took
  option a, "List grouped by gate": "Every step as a row (letter, title, state with icon, what it
  waits on), in order of work, grouped under the gate that lands it. Rows that wait on the same
  things can run together. A landed group folds to one line."

## The author's choices

- **What is needed from "Side by side".** Only a clash over files that the plan does not account
  for, which approval refuses and the column says in words. The refusal is mended to cover a draft
  approved beside a running plan of a higher number, and the list leaves the page.
- **The command line loses the list too.** It is as long there. The person asked for it on
  2026-12-03, after two steps of different plans changed one file and needed a mend (SAL-PL-11);
  the refusal now meets that need. No code reads the lines.
- **Two gates.** The list's removal waits on nothing and lands at a gate of its own. The budget and
  the steps wait for SAL-PL-111, which changes what a landed plan shows.
- **The budget's place** is one block above the steps and below what waits, checks and "Over
  estimate". Before approval it gives the budget to be approved, with its working folded. After, it
  gives used, limit and left with the bar. A finished or declined plan shows none, as now: nothing
  is decided from it.
- **Territory and branch** stand directly under the budget. The branch shows from approval on. The
  territory is a fold, open before approval, when it is part of what is approved, and closed after.
- **The list of steps** stands where the row of letters stands now. A group is headed by its gate
  alone, since the rows beneath say what the gate lands. A choice is not a row, as it is not a mark
  now, and a split step's parts stay in the step's own view.
- **Above the list a step is named by its letter alone,** so that its title stands once. A step
  that waits on the person or has failed is a button with its letter above the figures, so that
  what waits still comes first. An "Over estimate" line gives a letter and an amount. "Left to do"
  and "Kept" give counts, since the list shows which steps are done.
- **The answer to an approval** keeps its verdict, warnings and next step. Its facts and details
  have a home in the column or are of use only before approval. The command line's message keeps
  them, since a terminal has no column.
- **A task's tokens and budget** have their home in the Budget tab, which also splits them by step
  and model. A merge's column gets no Budget tab and loses the figure: the merge's task holds it, one
  selection away. **The Desk's latest commit** has its home in the Commits tab.
- **The other columns.** No figure was found twice in a repository's column, or in a Specialist's
  Status and Listeners tabs.
- **What may stand twice:** a figure that says why work stopped, a count on a tab, a letter that
  points at a step's row, and a tip or spoken label that repeats what is drawn.

## Steps

- [x] [[a]] {by SAL-TK-1161} **File clash refused; side by side goes.** In `PlanChoices.CheckSharedFiles`
  (`src/Salon.Core/PlanChoices.cs`), a clash between a step of a plan not approved and a step of an
  approved plan is reported on the unapproved one, whatever the numbers of the two. Two approved
  plans are still refused nothing. `PlanSideBySide.Lines` is removed, keeping `Ended`, with
  `PlanView.SideBySide`, its comparison in `src/Salon.Host/FolderTaskFeed.cs`, the "Side by side"
  entry and `.plan-beside` style of `PlanCommands.razor`, and `WriteSideBySide` in
  `src/Salon.Cli/PlanCheck.cs`; the message there about an unread plan stops naming "side by side".
  The step changes the description of `SharedFile` in `docs/salon/concepts/SAL-CN-7-plan.md`. In
  `tests/Salon.Core.Tests/PlanTests.cs`, `An_approved_plans_step_is_compared_with_and_never_refused`
  asserts the gap: its name stays true, and a new test catches a draft that is approved beside a
  running plan of a higher number with a path they share and no `Same file:` item. The tests of the
  lines are removed.
  - Files: `src/Salon.Core/PlanChoices.cs`, `src/Salon.Core/PlanSideBySide.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/concepts/SAL-CN-7-plan.md`
  - Same file: open steps of other plans edit other parts of these files; a conflict is merged by hand.
- [x] [[b]] {after a; gate} **Land the removal of side by side.** Judge from the account whether a
  draft plan that would clash with a running plan over a file is refused, and whether the long list
  is gone from the column and the command line.
  - Read: account of SAL-PL-112a
- [x] [[c]] {after b, SAL-PL-111c; by SAL-TK-1261; large} **Budget, territory, branch shown once.** In
  `PlanCommands.razor`, the budget is drawn in one block in one place, as "The author's choices"
  says, with figures in view through `TokenCount`, which keeps exact figures reachable. Before
  approval the budget is the document's where the document names one, else the worked total; the
  fold shows `PlanBudget.Account()` without its closing "Budget:" line, and where the document
  names the figure the fold is called "What its steps come to". The line that no budget is worked
  out stays. Territory and branch are drawn under the budget. `PlanView.Of` sets `Territory` from
  `PlanState.Territory`, and `Same` in `FolderTaskFeed.cs` compares it. `ApprovePlanAsync` in
  `src/Salon.Host/PlanMoves.cs`, and the like in `src/Salon.Mock/MockWorld.cs`, give no facts and
  no details; warnings, next step and the answers to landings, marks and changes stay. "Tokens"
  leaves `TaskFacts.razor`, and "Usage" where nothing is left under "Usage". Every task view that
  has tabs keeps the figure in the Budget tab. A merge's column, which `WorldColumn.razor` draws with
  `TaskFacts` and no tabs, loses the figure and gains no Budget tab: the Budget tab of the merge's
  task holds the figure. "Latest commit" leaves the Desk's Status in `WorldColumn.razor`. In
  `docs/salon/styles/layout.md`, "The right-hand column", the step adds the rule that a fact is
  shown once and has one home, names the home of a plan's budget, territory and branch and what may
  stand twice, and changes the lines on the Budget meter and on a move's answer to agree. The lines
  there that start "A task's facts are one line below the toolbar" and "Status holds what the Desk
  is doing" stay true. `docs/salon/manual/page.md` says the same as `layout.md`, and changes two
  more passages: the Status of "A Desk's column" no longer gives the counts "with the latest
  commit", and the facts that "The column leads with the person" lists as "repository, timing and
  usage" have a usage group only for a task that sent a search. Scenes in `src/Salon.Mock/Scenes.cs` show a
  plan not approved, just approved, running, out of budget, at a gate and landed; the author looks
  at them in light and dark, at desk width and 390 pixels. Tests in
  `tests/Salon.UI.Tests/PlanColumnTests.cs` catch a budget or a count of steps shown twice after an
  approval and a budget with no figure in view.
  - Files: `src/Salon.Core/PlanView.cs`, `src/Salon.UI/**`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: open steps of other plans edit other parts of these files; a conflict is merged by hand.
- [x] [[d]] {after c; by SAL-TK-1265; large} **Steps listed by gate.** In `WorldColumn.razor`, a list replaces the
  row of letters `StepMarks`, in the same place in every state of a plan. Each row is a button that
  selects its step, and holds the letter, the whole title, the state in words with an icon, and
  every wait the document gives, as "after b, c"; a wait on a choice reads "choice m". The state is
  that of the step's node in `WorldView`, so that waiting on you, next, waiting inside, stalled,
  paused and held by a gate read as on the plane. A `human` step says "yours" before its turn too,
  and a step that spends says "spends". Rows are grouped under the gate that lands them, headed
  "Lands at gate d", the gate's own row among them. `PlanView.Of` gives each `PlanStepView` that
  gate from `PlanDocument.GateCarrying` and the waits on tasks and whole plans, and
  `PlanStepView.Same` compares both. No row stands above a row of its group that it waits on, and
  rows otherwise keep the document's order. A step that no gate carries stands in a group "After
  gate d", below the last gate that the step waits on, or in a last group where it waits on none. A
  group whose gate has landed is one fold, left open where a row of it waits on the person or has
  failed. In `PlanCommands.razor`, "Landed, waiting on you" and "Failed" name each step by its
  letter as a button that selects the step, for a plan that runs as for a landed one, as far as
  SAL-PL-111 leaves them; "Left to do" and "Kept" give counts alone; "Over estimate" gives letter
  and amount without the title. In `docs/salon/styles/layout.md`, "The right-hand column", the list
  becomes the home of a plan's steps and "Over estimate" the home of its overruns, and the line on
  "Over estimate" changes to agree. `docs/salon/manual/page.md` says the same, in place of its
  lines on the row of marks. Scenes show a plan of 3 steps and one of 20 with two gates or more;
  the author looks at them in light and dark, at desk width, widened and 390 pixels. Tests copy
  `A_plans_steps_are_marks_named_by_letter_and_state_and_a_choice_is_not_one_of_them` in
  `tests/Salon.UI.Tests/PlanColumnTests.cs`, and catch a step missing from the list, a title or
  state only in a tip, a step under a gate that does not land it, and a waiting row hidden in a
  fold. `ColumnOrder.Figures` in `ColumnOrderTests.cs` and the other tests that read `.step-marks`
  read the list.
  - Files: `src/Salon.Core/PlanView.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: open steps of other plans edit other parts of these files; a conflict is merged by hand.
- [x] [[g]] {after d; by SAL-TK-1271; small} **Steps' total beside a named budget.** In `PlanCommands.razor`, where a plan not approved names its own budget and a total is worked out from its steps, the fold "What its steps come to" gives that total, the owner's share included, in view in its summary, so that the person need not add two lines to compare it with the budget asked. Where the budget is the worked total itself, the fold does not repeat it, as now. No move's answer gives details any more, so `PlanResult.Details` and `PlanDetail` are removed from `src/Salon.UI/ITaskCommands.cs`, with the fold that draws them in `PlanAnswer.razor` and its styles in `salon.css`; facts, warnings and the next step stay. `docs/salon/manual/page.md` loses its sentence on when a detail is open, and it and `docs/salon/styles/layout.md` say that the fold gives the steps' total beside a budget the document names. Tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` catch the total missing beside a named budget and the total shown twice where it is the budget.
  - Files: `src/Salon.UI/Components/PlanCommands.razor`, `src/Salon.UI/Components/PlanAnswer.razor`, `src/Salon.UI/ITaskCommands.cs`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/PlanColumnTests.cs`, `tests/Salon.Host.Tests/PlanResultTests.cs`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: open steps of other plans edit other parts of these files; a conflict is merged by hand.
- [x] [[e]] {after d, g; gate} **Land the step list and single budget.** Judge from the three accounts whether every step is in the list with its title and state, whether each fact of a plan and a task has one home, whether a budget the document names stands beside what its steps come to, and whether the author looked at the column at desk width and on a phone.
  - Read: account of SAL-PL-112c
  - Read: account of SAL-PL-112d
  - Read: account of SAL-PL-112g
- [ ] [[f]] {after e; human} **Read three plans in the column.** On the installed build, open on the
  computer and on a phone a plan that waits for approval, a running plan and a plan at a gate. Say
  whether the steps and the order of work can be read, and name any fact that stands twice.

## Open

- What a landed plan's column shows of its open `human` steps once SAL-PL-111b is built.
  SAL-PL-112c and SAL-PL-112d read this from the code, and both wait on SAL-PL-111c.
