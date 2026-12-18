---
task: 20261127-1200-design-frictions
date: 2026-11-27
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Frictions of 2026-11-27: two chats, a step that passed with nothing done, and a task a Desk could not open

The date of each entry is the date of the change that answered it.

## Friction

- **The page had two chats.** The person: "We've ended up with 2 chats, the sidebar and the top
  bar. We should consolidate, perhaps into the top bar". Changed 2026-11-27: the bar is the one
  place a message is written. Focus in it drops a panel that holds the conversation with the
  listener and the commands that apply, as buttons. The panel is not modal and can be pinned.
  The column holds detail and a way to the bar, and no conversation. Related summary:
  `docs/salon/tasks/20261127-0100-one-chat/summary.md`.

- **A step that could not do its work passed.** What happened: a task was given a workflow that
  could not write where its work lay; its agent said so, and its step passed. Changed
  2026-11-27, in `docs/salon/plans/done/cannot_do_plan.md`: a step can fail without an error,
  an agent can refuse, and a running task can be stopped.
  - An author step with a write scope that ends well and changes nothing has failed, unless a
    step of the task has already changed files: then it passes and the next step runs.
  - An author's agent is given a tool, `cannot_do`, for work that cannot be done as asked. The
    step finishes failed and blocked (`StepFinished.Blocked`), nothing it wrote is kept, and a
    blocked step escalates at once: no loop runs it again.
  - `decline` also ends a task that is running. The process driving it is ended with what it
    started, and the log records an escalation ("Stopped while it ran") and the giving up.
  - The Desk is told where each workflow writes and what a blocked task means. It learns of an
    escalation at its next turn, as before.

  Related summary: `docs/salon/tasks/20261127-1200-cannot-do/summary.md`.

- **A Desk could not open a task it had dispatched.** What happened: a Desk was told of a task
  it dispatched and could not open it, because the task was archived. Changed 2026-11-27: a
  Desk's list of tasks leaves archived ones out and says how many, and `task_status` opens one
  by its id and says it is archived.
