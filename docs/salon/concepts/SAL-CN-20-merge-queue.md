# SAL-CN-20 Merge queue

Kind `CN`: a project term with an agreed meaning.

## Definition

A **merge queue** orders the merges into one branch of one repository on this machine. Its
first holder is the **head**, and only the head merges.

## Rules

A task holds a place, under its id, for the branch its merge goes to, from being about to end
approved until it has merged: a task of no plan for the branch the repository is on, and a task of
a plan, a mend among them, for its plan's branch. `salon merge` takes a place too. A plan's task
never asks for the repository's branch in its own name, so a landing that waits at its head for
its mend cannot block that mend. A mend of a plan's conflict waits for the plan's branch while its
plan keeps the place it holds for the repository's.

A command that works for a queue's head is taken before the other waiters in the machine's queue
of claims; SAL-CN-6, "Heads go first", says which commands those are.

While a task has a place for a plan's branch, nothing is taken into that branch, for a step or for
a gate, and a taking in takes no place itself. It is put off to a later look: a step that would
start only after it waits, and one that may start on the branch as it stands still starts
(SAL-CN-8). A place whose process has gone puts nothing off, and a queue that cannot be read does.

The first place in a queue is the head. It stays the head until it is given up or its process has
gone, and no other displaces it. Behind it, in the queue of the repository's branch, stand the
approved landings with a mend begun and not merged, then the other approved landings and the
tasks, then the plans whose gate is not approved, first come, first served within each. So a
landing whose mend was stopped is next once it takes a place again, though no place is kept for it
meanwhile, and a gate can take longer to be shown. A waiting place whose landing is approved
while it is held, or whose mend merges, moves to the end of the other approved work. One whose
approval is withdrawn while it is held, and that still wants a place, moves to the back. At the
head none of these changes moves the place. A place says of its approval and its mend what the
plan's log says as it is asked for, and an approval the server's look has not yet read does not
lose the plan its place. A queue kept in another order is put right at the next join. The queue of
a plan's branch holds tasks alone and is first come, first served.

A plan, under its address, holds a place for its repository's branch when it reaches a gate and
again when the landing is approved, until the gate is shown or the landing has merged, save that
advisory checks (SAL-CN-10) hold no place. A gate not approved takes none where every check of
its landing that is not advisory has, at the tip of the plan's branch, passed in the run, been
kept, been carried or been skipped, whether the run is still to begin, under way or cut off; nor
does a gate held for its owner's turn. Such a landing's checks run though the plan is not at the
head, and the gate is shown once the run ends and its owner has had its turn. No other reason to
hold no place lets a run start. Nothing is taken into the plan's branch under such a run. Where
the repository's branch has moved and no check of the landing has begun at the tip, the plan takes
its place and takes the branch in first. A commit on the plan's branch, by a task's merge or by
hand, ends this, and the gate takes a place again. An advisory check run off the head asks for the
machine and for its turn as no head's command.

Otherwise a plan behind the head has nothing taken in, no mend started and no landing checks run;
taking in for a step takes no place for the repository's branch. A conflict found at the head after the approval does not withdraw it: once the mend has merged into the
plan's branch and the landing's checks pass, the landing is merged with no second gate. A mend
that escalates or is declined, or checks that fail, withdraw it. The checks a landing at the
head runs are those any landing runs (SAL-CN-10). The mend at the head starts also where the
limit of `running` is reached.

A plan gives its place up once its gate is shown or its landing merged, and where it cannot go
on: a failed check, a mend stopped at a question, a budget, the provider's limit, a pause or an
escalation, a mend whose own merge is held, a landing the checkout refuses, a plan's branch set
back from the gate shown, or a fork that holds it, which also keeps an approved landing from being
merged. It gives the place up too while a proposed change that alters the gate waits on the person,
and while checks of a task's merge wait for a task that a pause or a fork holds; checks held that
salon can run keep the place. A plan whose branch is checked out and behind the repository's
gives its place up too, with or without a conflict recorded, unless a mend of it is at work. It
takes a place again, at the end of its group, once the branch is let go, and keeps an approval that
still fits its commit.

Checks of a plan's branch or of its landing that could not be run are left for five minutes. While
they are left the plan gives its place up, unless a mend of its branch is at work. It takes a
place again, at the end of its group, when they are to be tried again. An approval stands meanwhile. Checks
that ran and failed are no such case. The server keeps what could not be run in memory, so after a
restart it tries the checks once more.

A landing refused for uncommitted files or a checked-out branch is tried again once those are
gone, and any other refusal once a branch moves or some minutes have passed. A run of checks
under way on its plan's branch is salon at work and keeps the place, save a landing's of which
only advisory checks are left. Under a pause an approved
landing that needs neither a mend nor checks still merges; any other lets the place go, keeps the
approval and takes a place again after Resume. An approval given from a command names a running
server as the place's process, and where none runs holds nobody up. A server's first round claims
the places of its repository's work, in their order, before anything else asks for the branch.

A task behind the head takes nothing in and mends nothing; its driver waits, holding no
resource, and its log says that it waits to merge and into which branch. It counts neither as
running nor as waiting to start (SAL-CN-5). A task alone in its queue goes straight on.

A conflict is looked for only at the head, so it is mended against a branch that no queued task
is about to change, and a plan's branch against one that no taking in moves. The head keeps its place through the mend and its checks, which wait for no
turn under `running`. Where the branch moves under the head, as by a commit made by hand, the
head takes it in again and, where that conflicts, mends again. A mend cut off while the task's
approval stands takes a place again, and runs nothing until the task is the head. Once the task
escalates, that approval is withdrawn and it holds no place until it is about to end again.

A task gives its place up once it has merged and whenever it stops: at a gate, an escalation, a
question, a budget, the provider's limit, a pause or a merge that is held, or as it is declined
or its driver ends. A plan's task gives it up before the checks of its plan's branch run, so the
next does not wait for them. A merge held for another reason than a conflict takes no place: for
a task of no plan a reason of the checkout, such as a merge of its own under way; for a plan's
task a plan that is not approved, is declined or rejected or no longer has the task, or its
branch checked out; for either, a delegated task that may not land. A task that already waits
stays in its queue, and finds at the head that its merge is held. Where the person switches
branch, a waiting task of no plan queues for the new one. A queue that cannot be read or written
makes no task the head.

A pause (SAL-CN-15) does not end the wait, and `salon resume` of a waiting task lifts its own
pause. At the head, a paused task that needs no mend still merges. One that conflicts records
the conflict, stops before the mend's first step and gives up its place. A fork that holds the
task ends the wait, also one put as the turn comes: the task is paused for the fork, or, where
it had ended, its merge is held.
