# SAL-CN-9 Plan's branch

Kind `CN`: a project term with an agreed meaning.

## Definition

A **plan's branch**, `sal/pl-1`, is where an approved plan's tasks are merged. It takes in the
repository's branch as that moves, and a landing (SAL-CN-10) carries it back.

A landing squashes the stretch, so the repository's branch has none of the plan branch's
commits behind it, and the landing ends with a **join** on the plan's branch: a commit with the
files of the squash, whose parents are the stretch landed and then the squash. The plan's
branch thus keeps its whole history and holds the repository's branch, and a task started from
it before the gate merges without conflicting with the plan's own work. The stretch is tagged
`salon/landed/sal/pl-1`, a later gate's `-2`, `-3` and so on. With `"landAs": "merge"` the
landing is merged, both branches stand at one commit, and no join or tag is made.

## Taking in

Before the server starts a step, the plan's branch takes in the repository's branch if that
has moved and the taking in is due (SAL-CN-8): a merge with nothing checked out, recorded in
the plan's log. Every check a task runs is then run on the commit that left, save one that is
carried or skipped (SAL-CN-10). Those checks hold no step: steps start while they run. They do hold a gate, whose landing's checks wait for
them.

A failure is an escalation about the branch, which only the plan's log shows, and no step
starts while it stands. It ends only when the repository's branch has moved again, is taken in
for a step that would otherwise start or for a landing, and the checks pass, or when a mend of
it is merged and they pass: no other task's checks end it. While checks of a later commit are
owed, it has the repository's branch taken in again only for a landing. A pass that a task's run
had at the commit counts for the taking in (SAL-CN-10), and a check that failed there is run
again.

A commit on the repository's branch brings nothing about while no step would start and the plan
is at no gate. A plan's branch that is checked out is not moved, and a step or landing that
needs the taking in waits. So does one while a task has a place in the merge queue of the plan's
branch (SAL-CN-20): the head merges against the branch as it stands.

## Conflicts and mends

### A task's own conflict

A task of a plan whose work, about to end approved, conflicts with the plan's branch resolves
that itself: salon merges the branch into the task's with the marks left, writes the plan's
document with the task's ticks and splits made again, and the author the last step loops back
to runs again, followed by the steps after it. A task does this at most twice. It escalates
instead where it has done so twice, where its workflow's last step has no loop to an author,
where that author may not write a file in conflict, or where the document cannot be written.
The task looks for the conflict only at the head of the merge queue of the plan's branch, and
keeps the place until it has merged (SAL-CN-20), so no other task or taking in moves the branch
under it.

Where the plan's document is all that conflicts, and salon can write it with the ticks and
splits of both sides, salon makes the merge itself. No author, check or review runs again, it
does not count towards the two, and it needs no loop to an author. This holds before the task
ends and again as salon merges the ended task. Where salon cannot write the document, the
task escalates, or its merge is held.

Where both sides moved the pointer of an opted-in submodule, salon merges the library's two
commits itself, three ways with the merge base's pointer as their base (`workflows.md`, "Git
submodules"). So a task of no plan that changed a library resolves a conflict in this
repository's files like any other. What salon cannot merge is the person's: a conflict inside
the library, and a pointer of another submodule that git cannot merge. The task, of a plan or
of none, then escalates before anything is merged and before any author runs. The escalation
names each submodule and its two commits, and then says how to merge by hand, record the merge
and retry the task. For an opted-in submodule it names the listed library to merge in and asks
for no push.

A task of no plan resolves its conflict with the repository's branch in the same way, without
the plan's document. It looks for the conflict only at the head of that branch's merge queue,
and keeps the place until it has merged (SAL-CN-20). An escalation withdraws its approval and
gives the place up.

At a reached gate, and for an approved landing, the plan's branch likewise takes in the
repository's branch only while the plan is the head of the queue of the repository's branch.

### The plan's branch and the repository's

A merge that would conflict is not made. The conflict is recorded in the plan's log, the
server starts no step of the plan, and it starts one mend: a `reviewed` task of the plan, for no
step, whose branch begins at a merge of the two with the marks left in the files. Its author
resolves them as changes to files and runs no git, and a mend that leaves a mark escalates.
Once its merge is in the plan's branch the conflict is over and the checks are run, as after
any taking in; a pass of a check at that commit serves the merge and the taking in. The mend
merges in turn, as any task of the plan does (SAL-CN-20). The server starts a mend once for a
conflict; after that `salon task <workflow> --mend SAL-PL-1` starts one. It starts none where a
file in conflict is outside the plan's territory or is the plan's document: that merge is made by
hand into the plan's branch, and the server finds it there.

The server's mend waits for a free place among the running tasks
([SAL-CN-5](SAL-CN-5-running.md), which says when one starts past the limit), for a pause to end
and for a fork to be answered. While it is only still to start, nobody is asked to act on the
conflict: the plan's owner is not told of it and it is no escalation
([SAL-CN-3](SAL-CN-3-escalation.md)), also as the repository's branch moves on. The page and
`salon plan show` still say that the branches conflict. Where salon tried to start the mend
and the start failed, the conflict is an escalation: the owner is told why, once however the
repository's branch moves, and may ask for a mend, and the server tries its own again.
A task's check that fails on the plan's branch keeps every step of the plan from starting, and
may keep the server from starting its mend. While such a failure stands, the conflict is told
and is an escalation, and the owner may ask for a mend of it.

While a [fork holds](../manual/server.md#the-desk) the whole plan, the server starts no mend of
it, nor one that the plan's owner asks for; the owner's ask stays asked, and the mend starts once
no fork holds the plan. A fork that holds one step holds no mend.

A conflict that has a submodule's pointer among its files is made by hand too, wherever the
submodule lies. The plan's log records each such pointer with its commit on the two branches,
neither the server, the owner nor `--mend` starts a mend, and the plan's escalation says which
commits to merge in the library: in the listed one for an opted-in submodule, whose pointers
conflict only where the library's files do, and else in the library's repository. It says too that the merge by hand is of the
repository's branch into the plan's branch, in one merge commit: the other way round would land
the plan's work without its gate. A conflict that git resolves by itself, a pointer's too, is
no conflict here.

At a gate, a conflict is looked for and mended only at the head of the merge queue (SAL-CN-20).
One found after the landing was approved keeps the approval until its mend ends.
