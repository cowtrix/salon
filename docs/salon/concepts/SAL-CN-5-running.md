# SAL-CN-5 Running

Kind `CN`: a project term with an agreed meaning.

## Definition

**Running** is how many of a repository's tasks may run at once.

## Rules

`salon.json` may set `"running": N`, how many of the repository's tasks run at once: 3 where
nothing is written. A task counts while a process drives it and it waits on no person. One
over the number waits its turn before its next agent step or check, the longest waiting
first, and shows `waiting to start`.
