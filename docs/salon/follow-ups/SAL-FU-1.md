# SAL-FU-1 Check that the server keeps one copy of task states, without check output

Follows: SAL-TK-1292
Commits: 504b0e0f04f53208af66cf83e0f67feeb0c6577e
Due after days: 1

## What to try or measure

One day or more after this change is installed, at your convenience, take the reading "Ten minutes after start" as docs/salon/manual/server-memory.md describes it. Look at the TaskStates instances and what they hold.

## How to tell good from bad

Good: the dump shows one large TaskStates for each repository (small ones beside it are expected), and TaskStates holds about 50 to 60 MiB in all, where it held 418.5 (one copy of 139.4 less its 86.2 of checks). Bad: a second TaskStates of like size for a repository, or CheckResult still among the largest holders of strings under it.

## Marks
