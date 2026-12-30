# The server reads a log again only when it has moved

Work done by hand on 2026-12-31, with the person.

## Why

Microsoft Defender used one to six cores while salon ran. The server itself read about 145 MB/s and made about
63,000 other file calls a second, with nothing changing. A ten-second trace of it (build `53b5f2a6d60d`) put most of
its work in `EventStore.ReadFrom`, called for logs already read.

## What was done

- **`OwnerNews.PassSpecialistTasks`** read and folded every task's whole log at every round, over 1,400 logs and 300 MB
  in two repositories, to find the few tasks a Specialist commissioned. A task found to be no such matter is now left
  until its log's size or time moves. One that could not be read is tried again.
- **`OwnerNews.PassSpecialistGaps`** read the Desk's whole conversation, 6 MB here, once for each gap ever passed up. It
  now reads it when it has moved.
- **`DeskFeed`** folded every Desk's, Specialist's and plan owner's conversation twice a second. It keeps each until its
  log moves. `HeardConversations`, taken out of `OwnerNews`, does this for both.
- **`SpecialistPictures`** read every log of the spending period again for each Specialist. It now counts by a limit
  that remembers, and `SpendingLimit.Remembers` holds for a cap and the repository's limit as it did for a plan.
- **`ForkHolds` and `PlanActivityReading`** keep the conversations they read in the same way.
- **`FolderTaskFeed` looks at ended tasks every 5 seconds**, not twice a second, on its timer: their folders, their logs,
  and whether each folder still holds its two files. A reading asked for, as after an act on the page, looks at all.
  `docs/salon/manual/server.md` says so.
- **The first tier passed**, 12,887 tests, four of them new. The process tier was not run.

## Measured

The feed alone, on its timer for 20 seconds over the two real repositories (1,387 tasks, 131 plans), writing nothing:

| | Build `53b5f2a6d60d` | This work |
|---|---|---|
| File calls that are neither reads nor writes, a second | 45,855 | 16,856 |
| Read, MB a second | 16.1 | 3.1 |
| Of one core | 35% | 16% |

Defender used 13% of one core with salon stopped. The whole server was not measured after the change, nor was Defender.
It was not yet installed when this was written.

## Not done

- **The feed still starts `git` again and again with nothing changed.** It is most of what the trace shows is left.
- **The server did not have `SALON_WORKTREES`.** It was started from a terminal opened before the variable was set, so
  its worktrees stayed on `C:`. Nothing in salon shows which folder a running server uses.

## Friction

- **Nothing shows what an idle server costs.** It grew with the number of tasks kept, and was found only through the
  antivirus.
- **The remedy was already there beside the fault.** `OwnerNews` had a reader that keeps a conversation until it moves,
  and the pass over gaps did not use it.
