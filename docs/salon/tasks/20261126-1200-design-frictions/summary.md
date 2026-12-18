---
task: 20261126-1200-design-frictions
date: 2026-11-26
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Frictions of 2026-11-26: a waiting task, and a lost selection

The date of each entry is the date of the change that answered it.

## Friction

- **A task that waits could not be acted on.** The person: "Currently "waiting on you" provides
  no actual way to retry, iterate or intervene that I can see". In the same request: "Agents
  should be instructed to name tasks succinctly, and to choose a representative icon".
  Changed 2026-11-26, in
  `docs/salon/plans/done/task_names_and_intervening_plan.md`: a task has a name, and a task
  that waits can be acted on. Escalation and a budget stop became places a task waits, not ways
  it ends. The person's moves, each an event written by the driver: at a gate, send the work
  back to an earlier step with a note (`GateSentBack`); after an escalation, try again, which
  gives every loop its limit once more (`Retried`), or give up (`GivenUp`); after a budget
  stop, raise the budget (`BudgetRaised`) or give up. A note goes into the prompt of the step
  that runs again, fenced as text from outside. A summary of that day's work that quotes the
  complaint: `docs/salon/tasks/20261126-2100-desk-sessions-catalogue/summary.md`.

- **A click on the canvas lost the selection.** The person: "Clicking on the canvas shouldn't
  deselect the current node - that should be done by zooming out, or by a "Close" control".
  Changed 2026-11-26, in `docs/salon/plans/done/bar_and_archive_plan.md`: a press on the empty
  plane selects nothing and clears nothing. Zooming out until the selected thing would fit the
  view twice over steps the selection out to what holds it. The column carries the way down to
  the selection and a Close. Summary of that work:
  `docs/salon/tasks/20261126-1700-bar-and-archive/summary.md`.
