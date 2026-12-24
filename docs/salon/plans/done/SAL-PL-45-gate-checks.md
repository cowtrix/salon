# A gate's checks drawn like a task's checks

## Goal

While a plan's checks run, the person sees which ran, which runs and which are left, at the
same level of detail as a task's step that runs checks. A gate whose landing is being checked
shows as under way. A landing that cannot be merged says why, and what clears it.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Cli/PlanCheck.cs, src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.Core.Tests/**, tests/Salon.Engine.Tests/**, tests/Salon.UI.Tests/**, docs/salon/concepts/SAL-CN-10-gate.md, docs/salon/manual/page.md, docs/salon/manual/commands.md, docs/salon/design.md

## What is there already

- **The record.** `ChecksBegun` (`Salon.Core/PlanChecks.cs`) is written for each check run on
  the plan's branch: the checks in order, those passed, whether the next waits its turn, why
  (a landing, a merge, a taking in), the gate and the commit. `BranchChecked` and
  `LandingChecked` (`PlanRun.cs`) record the end: the checks passed, those carried, the one
  that failed with its output, report and errors, and a rerun. No exit code or duration is
  recorded for each check.
- **The plan's line.** `PlanDoing` gives one line, drawn by `Components/PlanDoingLine.razor`:
  "Checking the landing at <gate>", the check that runs and for how long, and what is next.
- **A task's checks.** `Components/StepDetail.razor`'s Checks section shows each check by
  name: one waiting its turn with its place, and each that ran with its verdict, exit code,
  time, how much slower than usual, its report or output opened where it failed, and a rerun.
- **The gate's state.** `PlanView.StateOf` makes a gate Running only once its landing is
  approved. While the landing's checks run, before it is shown, the gate is Ready or Waiting,
  on the plane, in the list and in the column.
- **A refused merge.** Where the repository's branch is checked out, `PlanLandings.Land`
  merges in that folder. Git refuses where the folder's uncommitted changes touch what the
  landing changes. `Land` gives the refusal to the one call that approved and records nothing,
  and the scheduler does not try again, as neither the branch nor the log moved. The plan then
  reads "Landing at <gate> approved, not merged".
- **`salon plan show`** (`Salon.Cli/PlanCheck.cs`) prints the gate's line, the landing's diff
  and the decide commands.
- **Scenes.** `slow-check` has a task's checks; `gate-asks` a plan at its gate.

## Decided

The person, 2026-12-16: "there isn't a lot of visibility into what the gate is doing (e.g.
running checks)". Of the one line: "it is neither structured nor detailed enough. We should
see a similar level of detail as a task section that runs checks." And: "The gate also doesn't
show as "in progress" on the plan view". `tasks/20261216-1200-design-frictions/summary.md`, "A gate's work is out of sight".

Of SAL-PL-40e's landing, held 40 minutes by an uncommitted change in the person's folder, the
person, 2026-12-16: "We should note this wasn't clear to the user". `tasks/20261216-1200-design-frictions/summary.md`, on an approved
landing that stood still.

## The author's choices

- A plan's checks are drawn from the parts of a task's Checks section, not a copy of them.
- All of a plan's runs of checks are shown, of a landing, after a merge and after a taking
  in. The gate shows its landing's; the plan shows the latest run of any kind.
- A gate whose landing is being checked is Running, and becomes AtGate when it is shown.
  A landing whose checks failed is shown as it is now, as an escalation.
- Where the plan's log lacks what the section shows, such as a check's exit code and time,
  the engine records it. Older logs without it still read.
- A refused merge is a stop for the person, not a wait, and is recorded in the plan's log.
- SAL-PL-45a waits for SAL-PL-44w, the last gate of SAL-PL-44, which changes Salon.Core and
  Salon.Engine as this plan does. The person, 2026-12-16: "Make SAL-PL-45 wait for SAL-PL-44
  to land". SAL-PL-45c also waits for SAL-PL-43d, as SAL-PL-41, 42 and 43 change the page's
  stylesheet one after another.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Tests of the plan's state and of what the log
records run on the simulated repository, in the first tier. Page steps build before using
`look`, with a scene for each state, light and dark, at 1280 × 720 and 390 × 844. In each
account give the scene, steps, result and any view not looked at.

## Open

None.

## Steps

- [x] [[a]] {after SAL-PL-44w; by SAL-TK-514; small} **A gate being checked is under way.** In
  Salon.Core/PlanView.cs, a gate whose landing's checks run, or wait their turn, is Running
  until the landing is shown or its checks fail. Test a gate from reached, through checking,
  to shown, to approved, and one whose landing's checks fail. Update SAL-CN-10.
- [x] [[b]] {after a; by SAL-TK-515} **What each of a plan's checks did.** In Salon.Core, give the
  page and `salon plan show` one structured view of a plan's latest run of checks: why it
  runs, the gate, the commit, and each check in order as passed, failed, carried, running,
  waiting its turn or still to run, with its time, and its output, report and rerun where it
  has them. Where the log lacks a check's exit code or time, record it in Salon.Engine when
  the check ends; older logs read without it. Test a landing's run part way, one that failed,
  one with a carried check, a rerun, and a log written before this step.
- [x] [[c]] {after b, SAL-PL-43d; by SAL-TK-517} **The gate draws its checks.** In Components/ and
  wwwroot/salon.css, draw the view of SAL-PL-45b as a Checks section on a plan and on its gate,
  made from the parts of StepDetail's Checks section. Show the check that runs with how long it
  has run, the ones left, and a failed one opened. Keep `PlanDoingLine` as the one line above.
  Add a scene of a landing part way through its checks, and one whose landing failed a check.
  Update the page manual's scenes.
- [x] [[d]] {after b; by SAL-TK-518; small} **`salon plan show` lists the checks.** In Salon.Cli/PlanCheck.cs,
  list the checks of the plan's latest run, one a line, with their state and time, and say
  where to read a failed one's output. Update commands.md.
- [x] [[f]] {after d; by SAL-TK-521} **A refused landing says why.** In Salon.Engine/PlanLandings.cs and
  Salon.Core, record in the plan's log a merge of an approved landing that is refused: what
  refused it, in a line, and the files of the folder's changes that stand in its way. The
  plan's state shows it as a stop for the person, saying what clears it, on the page and in
  `salon plan show`. Salon tries the merge again when the folder no longer holds those
  changes, and the stop clears once the merge is made. Test, on the simulated repository, a
  landing refused by an uncommitted change, then made once the change is gone. Update SAL-CN-10.
- [x] [[e]] {after c, d, f; gate} **Gate checks shown.** The person watches a landing being
  checked on the page and with `salon plan show`, and says whether it reads as well as a
  task's checks, and reads a landing refused by an uncommitted change.
  - Read: account of SAL-PL-45a
  - Read: account of SAL-PL-45b
  - Read: account of SAL-PL-45c
  - Read: account of SAL-PL-45d
  - Read: account of SAL-PL-45f
