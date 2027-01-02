# SAL-CN-5 Running

Kind `CN`: a project term with an agreed meaning.

## Definition

**Running** is how many of a repository's tasks may run at once.

## Rules

`salon.json` may set `"running": N`, how many of the repository's tasks run at once: 3 where
nothing is written. A task counts while a process drives it and it waits on no person. One
over the number waits its turn before its next agent step or check, the longest waiting
first, and shows `waiting: a place to start`.

A task that waits for its place to merge (SAL-CN-20) counts neither as running nor as waiting
to start. The mend of a plan's conflict at the head of a merge queue starts past the limit, held
back neither by the server's room nor by its own driver. The mend of the task at the head of a merge queue waits for no turn, also where a
new process drives it, so more than `N` tasks can run while it does.
