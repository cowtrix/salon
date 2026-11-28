---
task: 20261128-2330-planning-step-plan
date: 2026-11-28
stage: 0, the process by hand
description: Where salon falls short of building itself, and a plan for a planning step that asks the user its questions one at a time
plans: docs/salon/plans/planning_step_plan.md, docs/salon/plans/scopes_plan.md
shape: one author (Fable); a reader (Opus), read-only, twice
stopped: the plan is written and read cold twice; nothing is built
---

# A plan for a planning step that asks

## Why

The human: "Let's consider the current capabilities of `salon`, and specifically where it
falls short in our ability to dogfood it to build itself." Then, of the Desk's last
proposal, which put three blocking questions in one message: "The planning step would
optimally ask and discuss each open question one-by-one in the chat with the user, and
once that clarification was complete, finish writing the plan doc."

## What was found

Read from section 14 of the design, the open steps of every plan, the summaries of the
tasks so far and the Desk's conversation. Twenty-two addressed tasks since 2026-11-27.
Salon runs one well-specified plan step; what surrounds the step is done by hand.

- Cutting a plan into steps, writing each task's description, verifying, ticking and the
  Friction section are outside salon.
- Tasks fight over the machine. The resource queue is built through section A and used by
  nothing.
- Tasks are kept apart by sentences in their descriptions.
- A step's agent cannot ask. A plan's open points are settled by whoever builds the step,
  or put to the user as a block.
- A mend arrives one task late, since a task stays on its build.
- No limit is set, and no task has had a budget.
- About fifteen plans wait on one human step each.
- An author of a change to the page cannot see it.

## What was written

- `planning_step_plan.md`: a step that stops for the user and goes on, `ask` and `choose`
  for it, the task as what is talked to, a `plan` step and workflow, and what the Desk does
  with a finished plan. 26 steps.
- `scopes_plan.md`: the human's sentence that a Specialist is a planning agent, under
  Decided, and one open point.

## Decided by the human

- The discussion of a plan's questions is in the task, not with the Desk, which is kept
  the top-level orchestrator of its scope.
- A Specialist is a planning agent that proposes work as the Desk does and outlasts one
  planning session. The author's reading of it was confirmed on 2026-11-29.

## Checks

- No build or test was run: no code changed, and a task (SAL-TK-22) was building.
- Opus read the plan twice against the code at 282a024. First read: 28 findings, five
  high. Second read, of the mended plan: 13, two high. All are folded in. The mends to the
  second read have not been read.
- The author checked four of the first read's findings against the code and the logs
  before folding them in, and took the rest from the reader's file and line.

## Left

- A third read of the plan, or a decision that two are enough.
- Question 2 of the plan (approving a plan approves the plan only) rests on the rule
  already decided for the Desk; the human did not speak to it.
- The other shortfalls above have no plan from this work. The resource queue's section C
  waits on its (e), (f) and (g), which is the first use this plan names.

## Friction

- **The plan was written the way it says plans should not be.** Its first draft was
  whole before either question was put, and the second question was answered by the
  author from the first answer. One question at a time is hard to keep to when the next
  one seems to follow.
- **The answer to the first question was already in another plan.** "Specialist" is
  decided in `scopes_plan.md`. The author recorded a reading that left it open, then found
  the plan by searching for the word. A search for the terms of an answer should come
  before a reading of it.
- **Both reads found what the author could not see from the proposal's side.** The design
  read well and failed against the driver: every way in removes worktrees, and the state
  has no turns. Giving the reader named cases to walk through found more than asking for
  faults.
- **Each read finds more, again.** 28, then 13 of a smaller kind. The line was drawn after
  two.
- **A script written inline lost its quoting**, as noted before. Written as a file it ran.
- **The Desk's conversation is the only record of its proposals**, and it is in the
  machine's data folder. Finding what it had proposed meant reading its log by hand.
