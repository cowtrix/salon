---
plan: SAL-PL-67
outcome: finished
approved: 2026-12-22T14:54:15Z
ended: 2026-12-24T07:34:15Z
branch: sal/pl-67
into: main
base: 499b4bddb2aae2a5dc60b889f90c88d68a7db0f1
tokens: 2664264
budget: 7593474
---

# Plan SAL-PL-67

Finished: its last gate, l, landed in main.

## Steps

- **a** **Short commands first in the queue.** A new `src/Salon.Core/QueueOrder.cs` orders waiters by the rule under "The author's choices", from when each asked and how long its command is expected to run, with ties in the order asked. `ResourceQueue.ClaimAsync`, `ResourceQueue.Read` and `QueueForecast` use the one order, so that the place an agent is told, the time it is told and the page's list agree with who starts next. The summaries in `ResourceQueue.cs` and `ResourceBudget.cs` no longer say first in, first out of the whole queue. Tests in the first tier, in `tests/Salon.Core.Tests/` and `tests/Salon.Engine.Tests/ResourceQueueTests.cs`: a short command starts before a long one that asked a minute earlier; a short command that asked ten minutes after a long one starts after the long one; a command never measured is not passed for longer than ten minutes; the first in the order that does not fit holds the rest. Updates `docs/salon/concepts/SAL-CN-6-claim.md` and "Sharing the machine" in `docs/salon/manual/architecture.md`.
  Size: unmarked. SAL-TK-691 (160,280 weighted tokens): merged.
- **b** **Plan logs read only when changed.** In `src/Salon.Host/FolderTaskFeed.cs`, `RepositoryPlans.Refresh` compares a plan log's stamp before it opens the log, and uses the state and identity kept from the last reading where the stamp is the same. A log whose plan is not approved is kept in the same way and is not opened again until its stamp moves. What a refresh looks at with no log moved (the branch's tip, checks under way, escalations, what is unmet) is looked at as before. A test in `tests/Salon.Host.Tests/`, through the counts of `FeedReads`, holds that a refresh with nothing changed opens no plan log, and that an event added to a log is shown at the next refresh.
  Size: small. SAL-TK-714 (105,331 weighted tokens): merged.
- **c** **Page asks for a whole task when opened.** `src/Salon.UI/ITaskFeed.cs` gains a call that gives one task with its transcripts and check output, apart from the lists' `TaskView`. The step finds every reader of `AttemptView.Transcript`, `AttemptView.CheckReports` and a check's output in `src/Salon.UI`, `src/Salon.Core/WorldView.cs` and `src/Salon.Host`. `StepDetail.razor`, `AttemptReport.razor` and any other view of one task's steps take the whole task from the new call. What the lists and `ReportFigures` show of a task's latest tests is kept as a field of the `TaskView`, so that no list needs a transcript. The feed answers the new call from what it holds, so nothing yet leaves memory. The mock world answers the call too. Tests in the first tier hold that an opened task shows the same transcript, checks and figures as before.
  Size: large. SAL-TK-716 (257,301 weighted tokens): merged.
- **d** **Finished tasks let go of their logs.** In `src/Salon.Host/FolderTaskFeed.cs`, a task that is merged, given up or declined, and that no process drives, keeps its `TaskView` without transcripts and check output, and keeps no events. The call that `SAL-PL-67c` adds reads such a task's log again, and the feed holds the last few tasks so read. A task whose log moves again, as after a retry, is read whole and followed as any other. A change of `salon.json` that has the views built again reads each such log in turn and holds no more than one of them at a time. `TryShare` answers that it holds no events for such a task, and its caller reads the log. Tests in the first tier, in `tests/Salon.Host.Tests/`: a merged task opened after a refresh shows its transcript; a given up task that is retried shows its new events; a changed model weight reaches the figures of a merged task; a refresh with nothing changed opens no finished task's log to read its events. The step's last message gives the server's generation 2 size on this repository's logs before and after, or says that it was not measured. Updates `docs/salon/manual/architecture.md`.
  Size: large. SAL-TK-718 (443,710 weighted tokens): merged.
- **e** **Shorter waits and a smaller server.** The queue starts short commands first within ten minutes, and the server no longer holds the logs of finished tasks.
  Landed 2026-12-23T01:21:15Z.
- **f** **Measure the installed server.** Install the landed build with `salon install`, and install the reader with `dotnet tool install -g dotnet-counters`. The server's process id is in `serve.owner` in salon's data folder. Read the server with `dotnet-counters collect --process-id <id> --counters System.Runtime --duration 00:01:00 --format csv`, ten minutes after the server starts and again after at least eight hours. Then stop the server, start it with the environment variable `DOTNET_gcServer` set to `0`, and read it after ten minutes. The note given to `salon plan done` holds, for each of the three readings, the generation 2 size, the committed size and the process's working set. A generation 2 size that grew by more than 100 MB over the eight hours is a sign of a leak, and calls for a plan of its own that starts from a heap dump.
  Done, and by no task of the plan.
- **h** **Set the garbage collector chosen.** Where the choice `SAL-PL-67g` is Workstation, `src/Salon.Cli/Salon.Cli.csproj` sets `ServerGarbageCollection` to false, and the step checks that the built `salon.runtimeconfig.json` says so. Where the choice is Server, no project file changes. In both cases "Sharing the machine" in `docs/salon/manual/architecture.md` says which collector salon runs with, and the figures that decided it.
  Size: small. SAL-TK-810 (89,541 weighted tokens): merged.
- **i** **Selected checks measured on their own.** In `src/Salon.Core/ClaimEstimate.cs`, `CommandKinds.Check` tells a check of selected tests from the whole check, as `CommandKinds.Tool` does. `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs` claims, forecasts and records a selected run under its own kind. Until a selected run of that check has been measured, the claim and the expected time are those of the whole check, never the third of the budget that an unmeasured command claims, because a third of the memory would hold the line for long. `CheckTiming` goes on recording whole runs only. Tests in the first tier, in `tests/Salon.Engine.Tests/CheckQueueTests.cs`: a selected run once measured claims what selected runs took; one never measured claims as the whole check; a selected run does not change what the whole check claims. Updates `docs/salon/concepts/SAL-CN-6-claim.md`.
  Size: unmarked. SAL-TK-741 (83,187 weighted tokens): merged.
- **j** **Record what each wait was for.** `ResourceBudget.Admitted` says which resource the first waiter in the order lacks: memory within the budget, memory the machine has free, or processors. `QueuePlace` carries the answer, and `ResourceGranted` in `src/Salon.Core/Events.cs` records how much of the wait went by with the line held by each. A check of a plan's branch, for a landing, a taking in or a task's merge, records in the plan's log how long it waited and for what, beside the time the check took, and the time given as the check's own no longer includes the wait. Such a check asks the queue under the step name `branch check` and no longer as `plan`, in `PlanBranches.cs` and in `Driver.RunCheckAsync`. A log written before the change reads as before. Tests in the first tier, on `SimulatedTestRepo` where a repository is needed: a wait for the machine's free memory is told from a wait for processors; a plan's log says how long a branch check waited; a branch check that did not wait records no wait.
  Size: large. SAL-TK-744 (249,705 weighted tokens): merged.
- **k** **Machine panel says what is short.** `src/Salon.UI/IMachineFeed.cs` and `src/Salon.Host/MachineFeed.cs` give the resource that the first in line lacks, and `src/Salon.UI/Components/MachineBlock.razor` marks that resource's meter while anything waits, with a tip of a few words. An entry for a branch check reads "Branch check" where a task's entry gives its step. The step keeps to `docs/salon/styles/layout.md` and adds no sentence to the panel. The `queue` scene of `src/Salon.Mock/Scenes.cs` shows a line held by memory and a branch check in it. Updates `docs/salon/manual/page.md`.
  Size: unmarked. SAL-TK-753 (155,501 weighted tokens): merged.
- **l** **Waits say what they were for.** Every wait in the queue is recorded with what it waited for, branch checks are named as such, and salon runs with the garbage collector chosen.
  Landed 2026-12-24T07:34:15Z.

## Mends

- SAL-TK-809: merged.
- SAL-TK-812: merged.

## Landings

- 2026-12-23T01:21:08Z gate e: approved by cowtrix.
- 2026-12-23T01:21:15Z gate e: landed.
- 2026-12-24T05:53:40Z choice g answered by cowtrix: option b, "Server"
- 2026-12-24T06:06:10Z gate l: checks at c07accc01ddb. No check was run there. Carried: 'build' passed at bcc5a1d7bd40 (4 paths changed since); 'test' passed at bcc5a1d7bd40 (4 paths changed since).
- 2026-12-24T06:53:44Z gate l: choice m answered by cowtrix: option b, "Use a calm colour"
- 2026-12-24T06:53:45Z gate l: sent back by cowtrix: The records of what each wait was for, the branch check, the marked meter and the manual are right: keep them. Two small changes, for this mend and not for a new step. 1. The meter that holds the line is marked in the colour of a failure: --failed, on .machine-meter.holds-line in src/Salon.UI/wwwroot/salon.css. The manual says a wait for the machine is not a failure. Mark it in a calm colour the page already uses for waiting, in light and dark, and keep the bold label and the outline so that it does not rest on colour alone. Look at the scene queue in both. 2. In the scene queue, the branch check that waits is named SAL-PL-3 (src/Salon.Mock/MockWorld.cs). The plans of the made-up world are DEM-PL-n: name it so.
- 2026-12-24T07:34:09Z gate l: approved by cowtrix.
- 2026-12-24T07:34:15Z gate l: landed.

## Carried after taking in

- 2026-12-22T15:37:47Z checks at 076b09185245. No check was run there. Carried: 'build' passed at b0d779b70678 (3 paths changed since); 'test' passed at b0d779b70678 (3 paths changed since).
- 2026-12-23T11:27:21Z checks at 9c577a5911a6. No check was run there. Carried: 'build' passed at 35978113921b (5 paths changed since); 'test' passed at 35978113921b (5 paths changed since).

## Carried after a task's merge

- 2026-12-24T05:57:47Z checks of task 20261224-1653-reviewed's merge at bcc5a1d7bd40. No check was run there. Carried: 'build' passed at fb39fbef72f3 in task 20261224-1653-reviewed's check step (2 paths changed since); 'test' passed at fb39fbef72f3 in task 20261224-1653-reviewed's check step (2 paths changed since).
- 2026-12-24T06:06:00Z checks of task 20261224-1701-reviewed's merge at c07accc01ddb. No check was run there. Carried: 'build' passed at bcc5a1d7bd40 (4 paths changed since); 'test' passed at bcc5a1d7bd40 (4 paths changed since).
- 2026-12-24T07:03:02Z checks of task 20261224-1754-reviewed's merge at 2a2d1698b144. No check was run there. Carried: 'build' passed at 9f20f4239739 in task 20261224-1754-reviewed's check step (2 paths changed since); 'test' passed at 9f20f4239739 in task 20261224-1754-reviewed's check step (2 paths changed since).

## Escalations

- Task `SAL-TK-810` (Document server GC choice): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: The readings of SAL-PL-67f could not be read, so I wrote no figures. Please give the three readings: generation 2 size, committed size and working set, in MB. They are ten minutes after start, after at least eight hours, and ten minutes after a restart with DOTNET_gcServer=…" It changed no files. It used 31139 weighted tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "Neither the task nor I can find the person's readings from SAL-PL-67f; they are not on the plan's branch, and the task could not reach the plan's log. Step h has to quote them. They are the generation 2 size, committed size and working set, in MB, for three readings: 10 minutes after start, after 8 hours or more, and 10 minutes after a restart with DOTNET_gcServer=0. With those figures given as the retry's note, the task can write the paragraph; it changes no project file, because the choice was Server."
  The Desk passed it up, saying: "Only you have the nine figures from SAL-PL-67f. Gate f recorded your choice (Server) but not the readings, so no task can read them. Fill in the draft note SAL-PR-40 and send it as the retry. The cause lies outside this plan: a human gate records a choice but has no place for measurements, so a later step that quotes them can't find them."

## Budget

2,664,264 of 7,593,474 weighted tokens used: 1,678,616 by its tasks, 985,648 by its owner's turns.
- Approved with 7,593,474 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Engine/Driver.cs, src/Salon.Engine/PlanBranches.cs.
- The landing at gate l was sent back.

By task, as each task's log shows it:

- SAL-TK-691: refused 2, review finding 1.
- SAL-TK-714: refused 1, review finding 1.
- SAL-TK-716: refused 2, review finding 1.
- SAL-TK-718: refused 2, review finding 1.
- SAL-TK-741: review finding 1.
- SAL-TK-744: review finding 1.
- SAL-TK-753: refused 3, waited 1, review finding 1.
- SAL-TK-809: refused 1.
- SAL-TK-810: refused 1, waited 1, stopped 1.
- SAL-TK-812: refused 1.
