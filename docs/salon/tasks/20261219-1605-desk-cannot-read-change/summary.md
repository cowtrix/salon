---
task: none
date: 2026-12-19
by: hand
---

# The Desk could not read a change it was asked to weigh

Asked to note it (2026-12-19): the Desk's note on SAL-PL-52's budget escalation said

> Change 6: the owner says it adds two more tasks and would bring the total to about 4,000,000.
> I couldn't find its text in the plan, so I can't say whether it's worth it. Unless it fixes
> something that makes pause or abort unsafe, I'd land this first and do change 6 separately.

## What happened

SAL-PL-52 ran over its budget at about 15:50. Its owner passed the escalation up, naming
change 6 as a reason to raise the budget to 4,000,000. Change 6 was proposed at 04:15 and waits
on the person. Its text, why and difference are in the plan run's log
(`docs/salon/plan-runs/SAL-PL-52/events.jsonl`, `changeProposed`, change 6), not in the plan,
which holds only what has been approved.

Change 6 takes the place of change 5. It adds SAL-PL-52m (`salon status` tells what a pause
holds) and SAL-PL-52n (abort tells of all it could not end: a process left running, a damaged
record of an earlier abort, a task whose log cannot be read). SAL-PL-52n is exactly the case
the Desk set aside: something that makes abort unsafe. Its advice to land first was given
without the text that would have changed it.

## Friction

- **The Desk cannot read a plan's proposed change.** An escalation that names a pending change
  reaches the Desk with the owner's words alone. The Desk looked in the plan and found nothing,
  since a proposed change lives only in the plan run's log. It then advised on a guess, and the
  guess ran against what the change does. The Desk should be able to read a plan's pending
  changes (text, why, difference, budget), and an escalation that names one should carry it.
  Tracked by SAL-TK-618 (`20261219-1607-reviewed`).
