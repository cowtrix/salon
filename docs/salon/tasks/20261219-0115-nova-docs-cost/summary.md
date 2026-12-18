---
task: none
date: 2026-12-19
by hand: the person and Claude Code, looking into Nova's NOV-TK-22 to NOV-TK-26
---

# Nova's migration steps cost more and wait longer than their work needs

The person: "these smaller points are perhaps worth pursuing before we try to give it more
budget." Then: "Let's pause the docs tasks for nova until we figure out how to perhaps
streamline this" (2026-12-19). Nova's five open tasks, for NOV-PL-3h, 3j and 3v and
NOV-PL-4a and 4c, were stopped by hand after their implement steps, before check and review.

## Friction

**A driver waiting in the resource queue dies when the queue's lock is busy.** NOV-TK-23 and
NOV-TK-24 were waiting for the build check with about seven drivers polling the queue. Each
printed "Another salon is changing the resource queue … Try again." and exited, with no event
written, leaving its task with nothing driving it. `ResourceQueue.ClaimAsync` lets the
exception of `QueueFiles.Hold`, after 8 seconds, end the wait and the driver.
Tracked by: SAL-TK-577 (`20261219-0107-reviewed`).

**A task's check runs where its check's `ignores` covers every path it changed.** Nova's
build and test checks ignore `docs/**`, but salon reads `ignores` only for a plan's branch
(`PlanCarry`, `PlanHolds`). NOV-TK-21, which changed only manual pages, spent 27 minutes on a
full build and test, and NOV-TK-20 12 minutes, in a queue shared with every other task.
Tracked by: SAL-TK-578 (`20261219-0115-reviewed`).

**A migration step makes over a hundred tool calls.** Each implement step of NOV-TK-20 to
NOV-TK-26 made 108 to 126 calls, about 60 of them searches, and used 1.0M to 2.6M input tokens,
66% to 89% of them cached, with 20k to 25k output. Each call sends the conversation again.
`read_file` gives about 16,000 characters a page, so a long plan takes four calls: up to 18
calls a step went on later pages. Review adds about 0.8M on Opus. At this rate NOV-PL-3's 53
steps, as it was approved, would have used about 130M tokens. Nothing told anyone that a
step had cost far more than its size's figure.
Tracked by: SAL-TK-579 (`20261219-0115-reviewed-2`), `read_file` gives a whole file up to a
larger size; SAL-TK-581 (`20261219-0116-plan-2`), which plans a budget for each step from its
size, warned past it and stopped at twice it.

**Nothing pauses a repository's plans or tasks.** Stopping Nova's work meant killing each
driver by hand. A Specialist can be paused, but these tasks were started by the plans' server
scheduling, and the repository's limit would also have stopped Nova's Desk. `salon resume`
continues each task later. Killing them freed start slots, and the server at once started
NOV-PL-4e, 4f and 4j as NOV-TK-27, 28 and 29; the person: "cancelling some processes just
opened space for others to begin" (2026-12-19). Those were killed too, and a limit of one token
was set in Nova's `salon.json` (`3aad268b` in Nova) to hold the rest, NOV-PL-5 among it, at the
cost of Nova's Desk.
Tracked by: SAL-TK-580 (`20261219-0116-plan`), which plans a pause and an abort for a
repository, a plan and a task.
