# SAL-CN-13 Plan budget

Kind `CN`: a project term with an agreed meaning.

## Definition

A plan's **budget** is the tokens its tasks and its owner's turns may use together.

## Rules

A plan's budget is what its tasks and its owner's turns may use together, in tokens,
counted from their logs for as long as the plan runs. A task of the plan still has the
budget `salon.json` gives a task, where it gives one. Once the plan's is used up, each of
its tasks stops before its next agent step and shows that it stopped at its plan's budget,
the server starts no step of the plan, and the owner is told. `salon plan show` says what
is used, and `salon plan budget` adds to it; a task that stopped for it is then resumed
with `salon resume`, which is refused until the plan has more. The owner's turns are
counted against the repository's limit too, and are refused at that limit, not at the
plan's budget. A task started by a build from before plans had budgets does not stop at
its plan's.

## A task's expected cost

A task of an approved plan has an **expected cost** in weighted tokens, worked out as it
starts and recorded in its log. It is the figure for the size of its step, as the plan's
budget takes it from past tasks, without the owner's share. The size is read from the
plan's document as the task's base has it. Nothing works the figure out again: later
tasks, or a change of the step's size, leave it as it is. Nothing warns or stops at it.

- A task that builds parts of a split step is expected to cost the whole step's figure,
  once however many parts it builds. A task that splits its step while it runs keeps the
  figure it started with.
- A task that builds several steps is expected to cost their figures summed, a split step
  counted once.
- Where any step a task builds has no figure, the task has no expected cost. So it is too
  where what past tasks used cannot be read, and in a log that records none.
- The mend that follows a merged task or a landing sent back builds no step and has no
  expected cost, because the plan's log does not tie a mend to one task.
- A review that fails inside a task, and a retry, are the same task and count against its
  one figure. A step started again with `salon task --steps` is a new task with a figure of
  its own.
- A task that builds steps of a plan that is not approved has no expected cost.
