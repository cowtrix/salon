# SAL-CN-9 Plan's branch

Kind `CN`: a project term with an agreed meaning.

## Definition

A **plan's branch**, `sal/pl-1`, is where an approved plan's tasks are merged. It takes in the
repository's branch as that moves, and a landing (SAL-CN-10) carries it back.

## Taking in

Before the server starts a step, the plan's branch takes in the repository's branch if that
has moved: a merge with nothing checked out, recorded in the plan's log. Every check a task
runs is then run on the commit that left, and no step of the plan starts until they
are recorded; a failure is an escalation about the branch, which only the plan's log shows,
and which ends only when the repository's branch has moved again, is taken in for a step that
would otherwise start or for a landing, and the checks pass, or when a mend of it is merged and
they pass: no other task's checks end it. A
commit on the repository's branch brings nothing about while no step would start and the plan
is at no gate. A plan's branch that is checked out is not moved, and the plan's steps wait.

## Conflicts and mends

A merge that would conflict is not made. The conflict is recorded in the plan's log, the
server starts no step of the plan, and it starts one mend: a `reviewed` task of the plan, for no
step, whose branch begins at a merge of the two with the marks left in the files. Its author
resolves them as changes to files and runs no git, and a mend that leaves a mark escalates.
Once its merge is in the plan's branch the conflict is over and the checks are run, as after
any taking in. The server starts a mend once for a conflict; after that
`salon task <workflow> --mend SAL-PL-1` starts one. It starts none where a file in conflict
is outside the plan's territory or is the plan's document: that merge is made by hand into
the plan's branch, and the server finds it there.
