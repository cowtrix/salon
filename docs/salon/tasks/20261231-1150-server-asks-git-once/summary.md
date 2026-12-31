# The server asks git, and the machine, only what has changed

Work done by hand on 2026-12-31, after `20261231-0112-server-reads-logs-once`.

## Why

With build `61dbbab6b605` installed and tasks running, Microsoft Defender still used about 1.9 cores and the server 2.7.
The server read 41 MB/s and made 31,600 other file calls a second. A 12-second trace showed it waiting on `git` for
about 10 of the 12 seconds, and asking for the memory of commands over and over. Later, with five more salon
processes up, each of the five used about half a core.

## What was done

- **The git adapter keeps what git said** of where a repository is, its HEAD and its branches (`KeptAnswers`), while the
  files that decide it have not moved. Where one was written in the last second, or refs are kept some other way, git is
  asked each time. A failure is never kept.
- **`CommandMeasure.HoldsMb`** listed every process of the machine for each process of each running command. Each task
  waiting for its turn did so up to ten times a second. It now asks of the one process.
- **`TaskStates`** opened every task's log at each round, for three passes. It now opens one only when it has moved.
- **`SpecialistPictures`** read each Specialist's whole conversation at every look, since sampling landed. It keeps it
  until it moves.
- **`PlanNoteFile`** no longer tries to open notes that are not there.
- **The feed looks at the task logs of plans that do not run every 5 seconds.** `docs/salon/manual/server.md` says so.

## Measured

The feed alone, 20 seconds over the two real repositories, before the last item above: git starts a second went from 5.8
to none. The server and Defender were not measured with this work, which was not installed when this was written.

## Checks

The first tier passed, 13,069 tests; the Host tests were run again after the last change. The git adapter's process
tests, the contract suite with them, and those of `ToolProcess` and `PageLooker` passed. The rest of the process tier
was not run.

## Not done

- **A cold start is slow on a busy machine**: about five minutes for the feed alone, before and after this work. It asks
  git of one commit at a time whether another lies behind it.
- **Checks and builds of running tasks** give Defender work of their own, which this does not change.

## Friction

- **Each part looked cheap where it was written.** Its cost came from how often it was asked, and by how many.
