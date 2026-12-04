# The machine, a plan's gate, its budget and its steps' titles on the page

Five things the person found on the page, 2026-12-03, after SAL-PL-6 and SAL-PL-7 went
through the resource queue to their gates.

The human, 2026-12-03: "we approved PL-7, but the gate still shows the escalated orange
state". And of SAL-PL-6, approved, taking in and checking again unseen: "SAL-PL-6 is
in fact going back through the gate, which perhaps indicates our visibility here is poor". Of the build that failed with its cause cut off, asked whether the first
errors are kept: "Yes, execute on all 3".

The human, 2026-12-03: "the resource queue did seem to work, and for a brief period I saw
it display in the left panel. But this should be a persistent view that I can see at any
time, and we should use graphical controls like progress bars to indicate values, with the
hard numbers on hover, and status colouring for under strain."

"selecting a gate within a plan does not offer the ability to approve the gate, despite it
being the natural entry point for this control. … we have an "About" section which should
be tooltips on the buttons themselves explaining what happens when you click them. We also
have both a "Reject" and a "Decline..." control, and it is somewhat ambigious what the
distinction there is."

"Steps within plans are labeled a, b, c, etc. but really need a short title (like we create
for tasks) that appends to the letter, so that when we select a step it has a good, one
sentence summary of its role, as well as a slightly longer paragraph."

"the Add Budget widget should be coupled with the current budget usage display, else we
don't have the information needed to add budget - and while inputting a number is a useful
flow, it would be better to have +%10, +%25, etc. buttons to add on from the current value."

Territory: src/**, tests/**

## What is there already

- `MachineBlock.razor` draws the machine in the open sidebar only, and nothing at all while
  `MachineView.Idle`: a line of text, "Using N of M MB, …", and lists of what holds and
  what waits. `MachineFeed.Refresh` reads nothing while the queue file is unchanged and the
  view is idle, so a quiet machine's budget is never read and stays 0.
- `PlanCommands.razor` is drawn only for the plan's node (`WorldColumn.razor`). The
  landing's buttons are Approve, Send back and Reject, explained under a closed "About";
  Decline… sits below, after Add budget.
- Add budget is a number box and a button. The page is not given what a running plan has
  used: `PlanView.Budget` is the document's, for a plan not approved.
  `SpendingLimit.Plan` (Engine) gives `PlanSpent`, which `salon plan show` prints.
- A step's node is labelled with its letter alone (`WorldView`), and the plan's list of
  steps shows the letter and the text cut at 60 characters. `PlanStep` has a letter and a
  text, and no title.
- A task's name is at most 40 characters, one line of plain text (`TaskNames`).

## Decided

- 2026-12-03, the human: a step's title is written first in its text, in bold, ending in
  a full stop. The landing's Reject is shown as Discard…, and the plan's Decline… as End
  plan…, set apart from the landing; the commands keep their names. With the sidebar
  collapsed, two thin bars stay at its foot.
- 2026-12-03, the human: the steps that change the same files come after one another, b
  first, then d, e, i, a and h, and c after b; and the budget is worked out from the steps,
  the hand-reckoned one being dropped.

## The author's choices

- Strain is drawn in two colours. Amber where either bar is at three quarters of the
  budget or more; red where anything waits. The figures are on hover, as a tip.
- A step written without a title shows its first words, cut at 40 characters. The plan
  check does not require a title, so the plans already approved still pass; it refuses one
  that is too long. A part takes a title the same way, and none is asked of it.
- Each tip says what the click does, in a few words. The words are below, for approval
  with the plan.
- The budget, by SAL-PL-8's sizes: a, b, d and e medium, i medium, c and h small, 3,176,000,
  and a sixth more for the owner.

## The words

- Approve: "Lands this work on the repository's branch."
- Send back: "Keeps the work and gives the owner your note."
- Discard…: "Throws away this stretch's work and holds the plan."
- End plan…: "Ends the plan and every task of it still running."
- +10%, +25%, +50%: "Adds N tokens", with N worked out.
- The planner, in `plan.md`, where it says how a step is written: "Begin each step with a
  title of a few words in bold, ending in a full stop, at most 40 characters:
  `**Retry after a merge.**`. The rest of the step says what is built and how it is
  shown to hold."

## Steps

- [x] [[a]] {after e; by SAL-TK-137} **The machine, always shown.** The sidebar shows the machine whenever the
  server has a data folder, idle or not: a bar each for memory and processors, filled to
  what is held of the budget, the figures as a tip, amber at three quarters or more and red
  while anything waits; beneath them what holds and what waits, as now. With the sidebar
  collapsed the two bars stay, thin, at its foot. The feed reads the budget on its first
  look and whenever the budget file changes. A scene of `serve --mock` shows each colour.
  Tests in `Salon.UI.Tests` and `Salon.Host.Tests`.
- [x] [[b]] {by SAL-TK-132} **Steps have titles.** A step or part whose text begins with a bold run ending
  in a full stop has that as its title, without the full stop; `PlanStep` and
  `PlanStepView` carry it. One without has its first words, cut at 40 characters. The plan
  check refuses a title longer than 40 characters, or not on one line, with the reason and
  the right form. The page shows the letter and title wherever it showed the letter alone,
  the plan's list of steps included, and a selected step shows its title as a heading and
  the rest of its text beneath. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
- [x] [[c]] {after b, SAL-PL-7; by SAL-TK-133} **The planner writes titles.** `plan.md` tells the planner to title
  each step, in the words above, and its example steps have titles. `TextsTests` holds the
  words.
- [x] [[d]] {after b; by SAL-TK-134} **The gate decides its landing.** Selecting the step a landing waits at shows
  the landing's moves, as the plan's node does. They are Approve, Send back and Discard…,
  each with its tip from the words above, and Discard… asks to be confirmed as End plan…
  does; the "About" is gone. End plan… is on the plan's node only, apart from the landing.
  Tests in `Salon.UI.Tests`.
- [x] [[e]] {after d; by SAL-TK-136} **Add budget beside what is used.** `PlanView` carries, for a plan that runs,
  what it has used and its budget, from `SpendingLimit.Plan`. The plan's node shows a bar
  of used against budget, the figures as a tip, amber at three quarters and red when used
  up, and beside it +10%, +25% and +50% of the budget, each with its tip, and Other… for a
  number. Tests in `Salon.UI.Tests` and `Salon.Host.Tests`.
- [x] [[h]] {after a; by SAL-TK-140} **An approved landing waits on no one.** A gate whose landing is approved and
  not yet merged, while the server takes in the repository's branch and runs the checks
  again, is drawn as running, not as waiting on the person, and is not counted under
  "Waiting on you"; a landing withdrawn shows as it did before. Tests in `Salon.Core.Tests`.
- [x] [[i]] {after e; by SAL-TK-138} **What a landing is doing.** The plan's log records when checks on the plan's
  branch begin, which, on which commit, and why: a gate reached, a taking in of a commit it
  names, a task's merge. `salon plan show` and the landing on the page then say what is
  under way, as "Checking on 867d777: build passed, process running since 00:46", and each
  time a landing went round again, the commit that sent it: "Started again: main moved
  (fa03c14)." A run whose result was dropped because the branch moved says so. A check
  that fails on the plan's branch keeps, with the end of what it printed, the first errors
  its reader finds (`DotnetBuildReader`, `DotnetTestReader`, where `reads` names one), so a
  crash's cause is not cut off; the owner is told those first. Tests in
  `Salon.Core.Tests`, `Salon.Engine.Tests` and `Salon.UI.Tests`.
- [x] [[f]] {after a, b, c, d, e, h, i; gate} **Landing.** The page as a whole.
- [x] [[g]] {after f; human} **Look at the page.** The person uses each of the five on the
  page with a plan at a gate. The person, 2026-12-04: "9g also seems to be working ok so we
  can check it off."
