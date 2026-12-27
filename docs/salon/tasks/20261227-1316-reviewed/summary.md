---
task: 20261227-1316-reviewed
address: SAL-TK-1006
workflow: reviewed
steps: SAL-PL-89q
stopped: escalated
started: 2026-12-27T02:16:38Z
ended: 2026-12-27T02:29:35Z
branch: sal/tk-1006
base: 661eebe3a0df9c77d6ade8169d08aeb5c0a7986e
tokens: 0
by-model: none
budget: 0
---

# Task 20261227-1316-reviewed

## Task

> The person answered SAL-PL-89p with **c, only read less**. So: no new file on disk, no route to the server, and no `TaskSummaries`. What the step's line says of the server's view and of summaries on disk does not apply.
>
> ## The rule above the gain
>
> Nothing may become stale. A change made by another process, by git or by hand is seen as soon as it is now, and a crash leaves nothing wrong. Where a saving conflicts with this, drop the saving and say so in your account.
>
> ## What was measured
>
> The person measured `salon status` on the installed build `870e94c20c57`, with four tasks running:
>
> - It takes 15 to 17 seconds, down from about 25.
> - It uses about as much processor time as wall time (16.5 s of 15.3 s), so it computes on one thread and hardly waits.
> - Reading all 998 task logs from disk, 197 MB, takes 0.2 s in a plain script. So the likely cost is decoding them. Nobody has profiled it.
> - The 40 newest logs hold 8 MB.
>
> ## First: which ended tasks' logs are needed whole
>
> Before you change anything, establish which ended tasks' logs `status` still needs whole and for what, such as for the spending of open plans. Confirm too that decoding is the cost. `FolderTaskFeed.LastTimes` splits a refresh into phases (`LogRead`, `Build`, `Escalations`, `Unapproved`), and `FolderTaskFeed.Reads` counts log opens.
>
> From reading the code, not from running it, one new feed can decode the same ended task's log up to three times. Check each place:
>
> 1. `RepositoryTasks.Read` in `src/Salon.Host/FolderTaskFeed.cs` reads every task's log whole, archived tasks too, and builds its view. Only then does it strip an ended task with `WithoutLogs`.
> 2. `RepositoryPlans.RefreshUnapproved`, same file, calls `UnfinishedTasks.Read` in `src/Salon.Engine/PlanTasks.cs`. In a new process that folds every log again, to find the unfinished tasks.
> 3. `RepositoryPlans.ReadEscalations`, same file, calls `SpendingLimit.Plan` in `src/Salon.Engine/SpendingLimit.cs`, which reads the log of every task of the plan, merged ones too. `With` shows `Spent` only where `plan.Runs`, but `Owner.Escalations` (`src/Salon.Core/Owner.cs`) also takes it, for a budget used up. Find out for which plans that count can change what `status` prints. A plan with a budget still to watch needs its count exact.
>
> Also establish what these need of ended tasks:
>
> - `ReadPauses` in `FolderTaskFeed.cs`, which takes the `Specialist` names from all views.
> - `WorldView.Of`, as `StatusCommand.ReadHere` calls it.
> - `StatusCommand.One` and `OneProposal`, which must still find and print an old or archived ended task by its address or id.
> - `--since`, which can reach back years and then prints old tasks.
>
> ## Where to start
>
> - `StatusCommand.ReadHere`, `Overview` and `Ended` in `src/Salon.Cli/StatusCommand.cs`: what is printed, and what counts as ended there.
> - `TaskState.Apply` and `TaskState.EndedUnmerged` in `src/Salon.Core/TaskState.cs`: which events end a task, and which can follow and undo that.
> - `EventStore.ReadFrom` and its `Parsed` in `src/Salon.Engine/EventStore.cs`: each line is decoded in full, and each event is then checked by reflection. Nothing there reads less than a whole log yet.
>
> The server and the page use the same feed. What they show stays as it is, so the shorter reading is one that `status` asks for, or one that changes no view.
>
> ## Traps
>
> - There are two meanings of ended. `Ended` in `StatusCommand` counts a tagged task, and a finished one whose merge does not wait. `Ended` in `RepositoryTasks` counts merged, given up or declined. A finished task whose merge waits is listed by `status`, however old it is.
> - `TaskFinished` is not the last word. `MergeReopened` sets `Finished` back to false, and `Retried`, `BudgetRaised` and `ProviderLimitResumed` take back `GivenUp`. Merge records, a tag, a summary or an outcome can follow an end.
> - The words of these events can also stand inside other lines, such as an agent's output. Judge an event by its type, not by text found in a line.
> - The log's last write time is not `LastEventAt`: a copied or restored file has another time. Decide what is printed under "Ended since" by the event's own time.
> - A task with a complete line that cannot be read has a `Problem` today, and `status` lists it, however old. A final line cut short is ignored. A line of an unknown type is skipped only where it says `passable`. The printed overview has to stay the same in these cases. If some kind of damage can be found only by decoding a whole log, do not settle that silently: say in your account exactly which kind and what `status` then prints.
> - When in doubt whether a task has ended, read its log whole.
> - Add no git call that grows with ended tasks or plans.
> - `LandedWork.cs` reads its squashes through the listing that a look keeps (`TaskListing`). If you touch code that finds a branch's tip by itself and keeps an answer for good, that listing must be dropped first.
>
> Work of SAL-PR-79 may have merged since the plan was written. Look in the git history of `src/Salon.Engine/PlanChanges.cs` and `tests/Salon.Engine.Tests/StatusCommandTests.cs` before you change code near it.
>
> ## Tests
>
> - Copy the fixture of `tests/Salon.Engine.Tests/StatusCommandTests.cs`: its `Task(id, hoursAgo, events)` writes a log, and its `Status(args)` runs the command in process at a fixed time.
> - For how counts over ended tasks are held, see `tests/Salon.Host.Tests/FinishedCountsTests.cs`, first test, and `LargeWorld.AddEnded`.
> - `FeedReads` is internal to `Salon.Host`, whose internals `Salon.Engine.Tests` does not see. It does see those of `Salon.Engine`. `LandedWork.Stamps(checkout)` is a count kept there for each checkout, so tests that run side by side do not mix.
> - Hold the gain by counting logs, never by a clock. Count every place that decodes a log, not only the first.
> - Of the cases the step's line names, a server that is absent holds by itself with this answer: `status` asks no server. See that a test runs it so.
> - Cover also: a finished task reopened by another process, a finished task whose merge waits, an old log with an unreadable line, an old ended task asked for by its address, `--since` far back, and an open plan whose spending comes from merged tasks.
> - See each new test fail without your change.
>
> In `docs/salon/manual/server.md`, "How the feed reads", say what `status` reads whole and what it does not. "A finished task" and the last item of that section speak of who reads a task's log; correct them where your change makes them untrue.
>
> ## Your account
>
> - How many logs, and how many megabytes, `status` decodes before and after. Count a log decoded twice as two. Say what you measured on: this repository's own logs if you can reach them without changing anything, otherwise the test repository, named as such.
> - Which ended tasks' logs are still read whole, and for what.
> - Where the time went, as you found it, and whether decoding was the cost.
> - Any saving you dropped for the rule above.
>
> The step's line, as the user approved it: **Make `salon status` faster.** Build what the answer to SAL-PL-89p picked, starting from `StatusCommand.ReadHere` in `src/Salon.Cli/StatusCommand.cs`. SAL-PL-89w has cut the git calls for plans' documents, and this step adds none that grow with ended plans or tasks. For the server's view: a server that is absent, of another build or silent past a short bound gives the present reading. For summaries on disk: a new class `TaskSummaries` in `src/Salon.Engine/TaskSummaries.cs` reads and writes the file, since `Salon.Host` writes no file (`HostSourceTests`). `FolderTaskFeed` makes a `TaskSummaries` from the data folder that the feed is already given, so the server and `status` share the code. `TaskSummaries` writes as `ArchivedTasks` does, to a new file that replaces the old one. Each entry is keyed by the log's length, last write time and the build, and an unreadable or half-written file is ignored. For reading less: a task that the overview does not print is known to have ended without its whole log being read, by a way that the step finds first in `TaskState` and `EventStore`, and an unfinished task is listed however old its log is. Whatever is built, the printed overview stays as it is. Tests in a new file count logs read whole over ended tasks and catch: an overview that differs from a fresh reading after another process wrote to a log; an old or half-written answer believed after a crash; an old task that waits at a gate and is left out; and `status` failing where no server runs.
>
> This is step SAL-PL-89q of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-89p: **How status gets faster.** On the made-up repository, 27 December 2026, `salon status` started 418 git processes before the gains and 418 after the first gains, and took 41 and 58 seconds on a busy machine. The task of SAL-PL-89w reported 14 git processes after its work, which SAL-PL-89x lands. This choice is therefore about the task logs that status reads. Once you have installed the build that SAL-PL-89x landed and timed `salon status` with it, how should `salon status` be made faster still?
>   Answer: option c, "Only read less"
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | failed: Declined while it was paused, by cowtrix. | 0 |  |

## Stopped attempts

- implement attempt 1: no later attempt came

## Tool calls

- implement attempt 1: `read_file` 37, `search_files` 31, 2 refused

## Session compressions

- implement attempt 1: 1

## Escalations

- implement: Declined while it was paused, by cowtrix.

## What the human did

- declined the task: Replaced by finished-task records, SAL-PR-114: ended tasks are to leave a small record, so status need not work out which logs to skip.

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- stopped: implement attempt 1: escalated: "Declined while it was paused, by cowtrix."
- waited: implement attempt 1: the escalation stood under a minute until it was acted on

## Files reported changed

- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/EventStore.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
