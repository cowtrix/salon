# SAL-CN-8 Plan step

Kind `CN`: a project term with an agreed meaning.

## Definition

A **plan step** is one line of a plan: a checkbox with a label and marks, `SAL-PL-1a`, which a
task builds or a person does. Its form is in SAL-CN-7.

A **choice** is written in a plan as a step is and is not one: no task does it, it is not the
user's step to mark, and it has no size or parts. A step may wait on it, and one whose words
name it must. The check refuses that, and the rest of what SAL-CN-7 lists under Choices. A
step that waits on a choice, directly or through other steps, is not ready until the choice is
answered, `salon task --steps` is refused for it, and its task is told that answer (SAL-CN-7).

A step may come after another step of its plan only once: it is not written `after` a step that
it already reaches through another step it comes after. The check refuses the second wait, the
redundant one (SAL-CN-7).

A step of a plan that is not approved, or of a file written by hand, may also be ticked by another
plan's choice of ticks: the user picks it, and that plan's landing ticks it (SAL-CN-10).

## Tasks of a plan

A task of a plan is started with `salon task <workflow> --steps SAL-PL-1b`, and only for an
approved plan. It starts from the plan's branch and may write only within the plan's territory. A step of it
that may write anything may write the whole territory, whatever its workflow's own scope; a
step that may write nothing still may not, and protected paths are refused as before.
Its workflow runs without the gate at its end, so it must have a review of its own (SAL011,
SAL012). When the review passes, the task's own process merges its branch into the plan's
branch, in turn with the plan's other tasks (SAL-CN-20), ticks there the task's steps it neither ticked nor split, with `by`, and runs the
workflow's checks on that branch; a failure is recorded in the plan's log as an escalation
about the branch. Nothing is checked out, and the repository's branch does not move.

Where work about to end approved conflicts with the plan's branch, looked for at the head of its
merge queue (SAL-CN-20), salon merges that branch into the task's with the marks left and has an
author run again, or makes the merge itself where only the plan's document conflicts. The task
escalates only where that cannot be done (SAL-CN-9).

The server starts ready steps within its limits. A mend of a conflict at the head of a merge
queue starts also where the limit of `running` is reached (SAL-CN-5, SAL-CN-20).

Under a built-in workflow that checks `build` and `test`, a task of an approved plan runs every
ordinary check of the repository in their place, on its work and then on the plan's branch, a
mend's task as a step's ([workflows](../manual/workflows.md#workflows)). A `landing: true` check
is not ordinary and runs only at a landing.

A task takes the plan's territory as it stands each time it is continued, wider or narrower, and
records it in its log as `TerritoryTaken`. A change approved while an attempt runs applies from
the next continue. A path already written that is now outside is not rolled back: it meets
the refusal at the next write check and at review. A plan's task whose territory reaches
past `docs/` and whose workflow has no check between an author and its review is refused
when it starts (SAL013, [workflows](../manual/workflows.md#workflows)). A `human` step is work
that the user does, a trial of landed work included (SAL-CN-10, Rules). One after the last
gate that nothing waits on is a follow-up, which the landing hands to a record and ticks: the
tick does not say that the user did it (SAL-CN-7). Any other is marked
done with `salon plan done`, or recorded as failed with `salon plan fail`; one that failed
may be given up with `salon plan drop`, and once a failure is mended it is the person's to
mark either way again (SAL-CN-7).

A task of a plan that a Specialist delegated is the exception: the plan's territory does not
replace its steps' scopes and only narrows them, with the Specialist's grant (SAL-CN-2). It
takes the plan's territory at each continue too.

A task may build steps of a plan with an address that is not approved: `salon task
<workflow> --builds SAL-PL-3c`, or the `builds` of a Desk proposal. It is a task of no plan,
merged as any other, and ticks its steps itself. A step that another unfinished task or an
open or waiting proposal builds is refused, and so is a step of an approved plan.

## How the server starts steps

The server starts a plan's steps by itself. A step is ready when it was approved, is
unticked, no task has begun on it, and every step it comes after is ticked on the plan's
branch; a step after a task waits until that task's merge is in the plan's branch, one
after a gate until that landing is merged, and one after another plan's step, or after a
whole plan, until the landing that carries the step, or the plan's last, is merged and its
own plan's branch has taken that in. A step of another plan that was ticked when that plan
was approved is met once that plan is approved, its own plan's branch taking in the commit
that plan was approved at.

The plan's branch takes the repository's branch in before a step starts (SAL-CN-9) only where
that is due. It is not due for `takeInIntervalMinutes`, 240 unless `salon.json` says otherwise,
from the latest of the plan's approval, its last landing and its last taking in; 0 leaves no
such time. Nor is it due while the checks of a taking in are owed, as moving the branch would
stop their run. It is due all the same where only the repository's branch holds what the step
comes after. What a ticked `human` step before it, or a part of one, comes after counts too, as
such a step can be marked done while only the repository's branch holds that (SAL-CN-7).

While a task has a place in the merge queue of the plan's branch (SAL-CN-20), a taking in that is
due is put off. A ready step that would start only after it waits, and one that may start on the
branch as it stands still starts.

The server looks every five seconds and starts a `reviewed` task for each ready step, its
description the step's line and a sentence naming the step and the plan, as far as
`running` leaves room, once the plan's owner has had its turn on the step (below). It starts a step once: a step whose task was declined or ended
unmerged is started again only with `salon task --steps`. Nothing is started while the
plan's branch has an escalation from a task's merge or a taking in, and a start that fails is
tried again after five minutes.
A step that a [fork holds](../manual/server.md#the-desk) is not started, and takes none of the
room `running` leaves; it starts once no fork holds it.
`human`, `gate` and `plan` steps are not started.

## Kept in step with the code

An author whose task builds steps of a plan is offered `plan_step`, by which it keeps the
plan in step with the code. `tick` ticks one of the task's steps or parts, with `by`. `split`
writes one as parts, each with its text, whether it is built and what it comes after, and
ticks those built. It acts on no other step and rewords nothing. Salon writes the change
into the plan's document in the step's worktree, so the reviewer holds it to the code and
the user sees it at the gate. A task's change to its plan's document is kept only where it
is such ticks and splits; any other is refused. A split needs no approval, and the plan's
owner is told of it. The server starts a part left as it starts a step, and never starts a
split step whole.

A part's number may change. Two tasks that split at the same time can number a new part
alike, as each sees only its own copy of the document. Where another part on the plan's branch
has taken the number, salon writes the task's part under a new one when it brings the task's
work and that branch together, and an `after` the task wrote that named the old number names
the new one.
