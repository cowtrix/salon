---
task: 20261215-1200-design-frictions
date: 2026-12-15
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Friction of 2026-12-15: a finished plan waits on a command

## Friction

- **A finished plan waits on a command.** 2026-12-15, at SAL-PL-31.

  What happened: the plan's last step, SAL-PL-31k, was a human step after the last gate. Once
  `salon plan done SAL-PL-31k` ticked it, every step was done, yet the plan's document stayed
  among the active plans until someone ran `salon plan finish SAL-PL-31`. The person,
  2026-12-15: "really this should just be what a plan does at the end of its task completion".

  Proposal: a plan with an address finishes itself. When its last step is ticked or dropped,
  after it has landed, salon moves its document to `plans/done/` and commits the move, as
  `salon plan finish` does now. `salon plan finish` stays for plans with no address and for a
  finish that could not be made at once.
