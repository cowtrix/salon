# SAL-CN-13 Plan budget

Kind `CN`: a project term with an agreed meaning.

## Definition

A plan's **budget** is the tokens its tasks and its owner's turns may use together.

## Rules

A plan's budget is what its tasks and its owner's turns may use together, in tokens,
counted for as long as the plan runs: an ended task from the task's record, and an open task
from the task's log, as are the owner's turns from theirs. A task of the plan still has the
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
tasks, or a change of the step's size, leave it as it is. The task stops at twice it, as
below.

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

## The stop at twice the expected cost

A task with an expected cost stops before its next agent step once its weighted tokens
reach twice that figure. This is its step's bound, and it stands beside the budget
`salon.json` gives the task, where it gives one. Only the person adds to it: the plan's
owner cannot, and the stop is not passed up, as [SAL-CN-3](SAL-CN-3-escalation.md) says.
A task with no expected cost, or one of nothing, has no such bound.

- The person may also add before a stop, at any time while the task is open. The task
  then goes on as it was: the bound changes and nothing else does.
- The two bounds are added to apart. An addition goes to the bound the task stopped at, or
  before a stop to the one it shows, the lower of the two, and to no other: raising the step's gives a task with no `salon.json` budget none, and raising
  the `salon.json` budget leaves the step's bound where it was.
- Where both are reached, the stop is the step's. Once that is added to, the task stops at
  the `salon.json` budget if that is still reached.
- A task shows the bound that stopped it, and otherwise the lowest one set. The amount
  suggested is that bound again, or what clears what is used, whichever is more, and an
  addition that does not clear what is used is refused.
- The stops at a plan's budget and at the repository's limit are apart from both.
