---
task: 20261216-1200-design-frictions
date: 2026-12-16
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Frictions of 2026-12-16: a gate and a landing that could not be seen, and a page hard to read

## Friction

- **A gate's work is out of sight.** 2026-12-16.

  What happened: once a plan reaches a gate, salon checks the landing before the person can
  decide it, and that can take minutes. The person, 2026-12-16: "there isn't a lot of
  visibility into what the gate is doing (e.g. running checks)".

  The page says it in one line (`PlanDoingLine`): "Checking the landing at <gate>", the check
  that runs and for how long, and what is next. The person saw it, 2026-12-16: "it is neither
  structured nor detailed enough. We should see a similar level of detail as a task section
  that runs checks."

  A task's step shows its checks as a section (`StepDetail`'s Checks): each check by name, one
  waiting its turn with its place, each that ran with its verdict, exit code, time and how much
  slower than usual, its report or output opened where it failed, and a rerun shown as such.

  Nor does the plan's view show the gate as under way. The person, 2026-12-16: "The gate also
  doesn't show as "in progress" on the plan view". `PlanView.StateOf` makes a gate Running only
  once its landing is approved; while the landing's checks run, before it is shown, the gate
  falls through to Ready or Waiting.

  Proposal: a plan's checks, of a landing, after a merge or after taking in, are drawn the same
  way, from the same parts. The gate shows the checks of its landing as that section, those
  that ran, the one that runs and those still to run, and stays the place to read them once
  they end. `salon plan show` lists them as plainly. A gate whose landing is being checked is
  Running, on the plane, in the list and in the column.

- **An approved landing stood still, and said nothing why.** 2026-12-16, at SAL-PL-40e.

  What happened: the person approved the landing at 21:13. Forty minutes later the plan still
  read "Landing at e approved, not merged", and the person asked whether salon was stuck. The
  person, 2026-12-16: "We should note this wasn't clear to the user".

  The repository's branch was checked out in the person's own folder, so `PlanLandings.Land`
  merges there. That folder held an uncommitted change to `docs/salon/design.md`, which the
  landing also changes, and git refused the merge. `Land` gave that refusal to the one call
  that approved, and recorded nothing in the plan's log. Nothing tried the merge again: the
  scheduler looks at a plan when its branch or log moves, and neither did. The plan's status
  and `salon plan show` said only that the landing waits. With the change set aside, approving
  again landed it at 22:03.

  Proposal: a landing that cannot be merged says so where the plan's state is shown, as a stop
  that is the person's to clear, not a wait: what refused it, in a line, the files where that
  is the cause, and what clears it, such as committing or setting aside those changes. The
  plan's log records it, so the page and `salon plan show` say the same. Salon tries the merge
  again when the folder's changes are gone, and the stop clears once the merge goes through.

- **A pending item at the bottom of a conversation was easy to miss.** What happened: in the
  bar's chat, the conversation read bottom-up, and the person found a pending item at the very
  bottom easy to miss. Changed 2026-12-16: the box is at the top of the bar's panel; open items
  are first, above the messages, newest first, then the rest, newest first. An item answered or
  ended goes back to its place in time order. Summary of that work:
  `docs/salon/tasks/20261216-1309-assembled/summary.md`.

- **A title and its address were drawn twice.** What happened, at SAL-PL-39: the column's
  heading was "SAL-PL-39 Left bar and inspector: resource popup, transcript view, files tree,
  role titles, commit history", with SAL-PL-39 drawn again beside it. The person, 2026-12-16:
  "We especially want to avoid "agent writing", a distinctive style of UX that agentic
  development can produce that sounds unhuman, overcomplicated, and difficult to parse."
  Changed 2026-12-16, in SAL-PL-40d: titles name changes, states describe current work, and
  explanations open on request. The bar's prompt became "Message…", with `/` shown apart as a
  key. After the change the heading is "Left bar and inspector: resource popup, transcript
  view, files tree, role titles, commit history", with SAL-PL-39 once beside it, and its state
  in a field of its own. That plan's document has no `Display title:` line (the optional short
  title a plan may give), so the page's title is still the whole heading: the rule was not yet
  met for that plan. Summary of the work: `docs/salon/tasks/20261216-1912-reviewed/summary.md`.

- **A task's facts and a single control took the room of the inspector.** The person,
  2026-12-16, of the inspector: "This should be prominent, towards the top, and should
  expand/collapse between a 1-line summary and an expanded details", and "We dedicate entire
  rows of layout to things like "Open at full width", which should be an icon button in our
  toolbar." Changed 2026-12-16, in SAL-PL-40f: a task's facts are one line below the toolbar,
  and opening at full width is an icon in it. The line shows actual values, workflow, branch
  and start time, not a label such as "Details". Decisions and errors are not folded into it. A
  plan step with one task no longer stands above the task's title: its state and brief are in
  the breadcrumbs. Summary of the work:
  `docs/salon/tasks/20261216-1924-reviewed/summary.md`.

- **A plan's move was answered in one large message.** The person, 2026-12-16: "We show a
  large, green, unstructured message when we select a plan that talks about a bunch of stuff.
  This should be structured, and below the toolbar." Changed 2026-12-16, in SAL-PL-40g: a
  plan's move is answered in parts, below the toolbar. The move gives the page a verdict, facts,
  warnings and folded details beside its message, which stays as it was for the command line
  and older readers. The page never reads the message for them. Warnings and what to do next
  are not folded, and an approval that waits for its merge is not called a landing. Summary of
  the work: `docs/salon/tasks/20261216-1946-reviewed/summary.md`.
