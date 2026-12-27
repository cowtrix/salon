# Salon's everyday reads: records of ended tasks and done plans

> "Write a small plan for this: when a task ends, salon writes one small structured record of it,
> and everyday reads use that record and never open the task's log."

> "Parsing these should be very quick, the files should be relatively small, with a well defined
> structure to search through. And we should be putting plans in /done/ so they aren't bothered
> with by definition." (27 December 2026)

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.UI/**, tests/Salon.Core.Tests/**, tests/Salon.Engine.Tests/**, tests/Salon.Host.Tests/**, tests/Salon.UI.Tests/**, docs/salon/manual/**, docs/salon/concepts/**, AGENTS.md

Icon: 🗃️

Display title: Records of ended tasks

## What is there already

- `EventStore.Append` (`src/Salon.Engine/EventStore.cs`) writes every line of a task's log, under
  `TaskLock`. `PlanLog.Append` writes every line of a plan run's log, under a lock of its own.
- `FolderTaskFeed` (`src/Salon.Host/FolderTaskFeed.cs`) reads each ended task's log whole when it
  starts, keeps it without transcripts and check output (`TaskView.Stripped`), and reads it all
  again when `salon.json` changes, since `TaskView.Build` applies the weights. `TaskDetail.razor`
  asks `WholeAsync` for the rest when a task is looked at.
- `salon status` (`StatusCommand.ReadHere`) builds a new feed, so it reads every log. The same
  feed reaches further readers of task logs: `UnfinishedTasks`, which folds every log;
  `SpendingLimit.Plan` and `PlanEscalations.Waiting` for the tasks of each approved plan;
  `LandedWork.ReadLogs`, which reads every task and plan log once a wait's commit is not an
  ancestor; `OutsideMet` for a wait on a task; `ProposalWaits` for a failed step's mends; and
  `PlanPricing` for an old summary without tokens.
- Other readers that go over task logs: `DeskRoom.Tasks`, `TaskStates`, `SpecialistEvents`,
  `SpecialistMatters.Waiting`, `SpendingLimit` (logs written in the period),
  `ForkAnswers.StartedTask`, `PlanBudgets` and `PlanTasks.DropEnded`. `FrictionReader` reads all.
  `SpecialistDispatch.Own`, the Specialist's tool `own_tasks`, folds every task's log at each call.
  So does the private `PlanTasks.Unfinished(TaskArchive)`, which `PlanTasks.Building`,
  `PlanTasks.ForRewriting` and `PlanDeclines` call.
- `InsideStep` keeps `salon status`, `plan check` and `plan show` open inside a task's step as
  commands that only read, and refuses `specialist show` and `explain` there because each can write.
- `PlanFiles.Texts` and `PlanFiles.Read` read every document, `done/` and `declined/` among them.
  `CurrentPlans.Read` and the feed's `RepositoryPlans` fold the log of every folder in `plan-runs`.
  `LandedWork` reads every plan log for the commits squashes carried.
- `docs/salon/.gitignore` ignores all of a task folder and a plan run's folder but `summary.md`
  and `outcome.md`.
- `outcome.md` is written only for work approved or rejected, and before the merge, so it cannot
  name the merge commit.
- A build that meets an event it does not know, not marked passable, cannot read that log.
- `tests/Salon.Host.Tests/RoundCost.cs` prints what a round, a refresh and `salon status` cost on a
  made-up repository with 950 ended tasks. The measurement prints nothing of a first read or of
  memory.
- Measured by the person on build 870e94c20c57, 27 December 2026: `salon status` takes about 15 s
  of processor time, about 12 s of it on 998 task logs of 197 MB. 113 plans in `done/` cost about
  0.3 s. The server takes about 20 s to start and holds about 1.1 GB.

## Decided

From the request, 27 December 2026.

- When a task ends, salon writes one small structured record of what lists, `salon status`, the
  Desk, plans and spending need of it: title, address, plan and step, outcome, where it merged,
  tokens used, dates, commit. The readers give the true list.
- Everyday reads, by the server, `status` and the Desk, use the record. The log is opened only when
  somebody looks at that task.
- The record is written once, at the end. The record is no cache, and is not judged fresh by the
  length or time of the log.
- Tasks that ended before get theirs once.
- The same rule for plans: a plan in `done/` is not opened unless something asks for it by name,
  such as a wait on one of its steps.
- Trials are `human` steps after the gate that lands the work.
- Keep the plan small.
- **Choice 175 of SAL-TK-1007: Older builds.** On 27 December 2026 the person took "Accept that one
  case and say so in the manual": older builds go on reading every task; once salon is updated, the
  server is restarted and an older build is not used to take an ended task further, since lists and
  `status` would go on showing that task as ended until a newer build acts on it. This is the one
  exception to the rule that nothing may become stale. The person added: "Also change how the plan
  lands, please. It now lands at one gate after seven large steps in a row, though the gain in salon
  status, about 12 of its 15 seconds, is there after SAL-PL-94c. Use three gates. The first comes
  after SAL-PL-94c, for task records on the page and in salon status. The second comes after
  SAL-PL-94f, for the Desk, the rounds and spending. The third comes after SAL-PL-94h, for done
  plans. Each gate must be safe to land alone: say what still reads logs after it, and that a record
  is right whoever reads it. Put a human timing step after the first gate, on the installed build,
  and let the last timing step cover the rest. Steps g and h save about 0.3 seconds, so the person
  wants to be able to decide at the second gate whether they are still worth building: say so in
  that gate, and hold g until it has landed. A gate asks nothing to be tried." The letters in these
  words are those of the draft the person read. The draft's SAL-PL-94f is now SAL-PL-94h, and the
  draft's steps g and h are now SAL-PL-94k and SAL-PL-94m.

## The author's choices

- **A new file, not a longer `outcome.md`.** The record is `record.json` in the task's folder.
  `outcome.md` is not written for every end, cannot name the merge commit, and a change to it is
  another commit.
- **Not committed.** A task's log is not committed, so a clone that lacks the log lists no task.
  The `.gitignore` rule that hides the log hides the record.
- **Tasks stay where they are.** Committed summaries, plan-run logs and links name the folder.
  With a record, an ended task costs the listing and one small file, so a `done/` folder gains little.
- **What ended means.** Given up, or finished with no merge waiting. A task finished and waiting on
  its merge is still open.
- **How a record stays right.** `EventStore.Append` removes the record before it writes any line,
  and fails where it cannot. A record is written only under the task's lock, through a temporary
  file and a rename. So a crash leaves a whole record or none, and no line can be written between
  the reading and the writing. Nothing compares the record with the log.
- **Right at every landing.** The removal is in the writer of the log, so it holds for every reader
  from the first landing on. A reader not yet changed reads the log, as now. A record holds every
  field of the table below from the first landing. A later step that needs one more field raises the
  record's version, so that the older records count as none and are written again.
  `PlanLog.Append` removes a plan's `record.json` from the first landing too, before any build
  writes one, so that a server still running from an earlier landing cannot leave a later plan
  record stale.
- **A done plan and older builds.** Choice 175 speaks of an ended task. A done plan's record has the
  same exception, for the same reason: a build from before this plan that writes to a done plan's
  log, such as to revert a landing, leaves the record as it was.
- **A missing record.** A record that is missing, cannot be read, or is of another version counts
  as none. The reader reads the log, as now, and writes the record if the lock is free. So the
  tasks that ended before get theirs at the first everyday read, with no command and no second path.
  That read is as slow as today's.
- **No record is written inside a step.** Where `SALON_STEP` is set, salon reads records and writes
  none. So `status`, `plan check` and `plan show` stay commands that only read, and a step's agent
  or check writes nothing into the main checkout's task folders.
- **Tokens are kept unweighted**, report by report with time and model, so that a change of weights
  in `salon.json` or a new spending period reads no log.
- **What is read from the log, once or on demand.** A looked-at task (`task_status`, the page's
  task view, `salon status SAL-TK-7`); the words of a Desk's report of a task that has just ended
  (findings, files); a Specialist's news of lines past the sequence number it has seen; and friction
  (`salon friction`, the Desk's `list_friction`, the friction page), which lists what only logs hold.
- **A done plan has a record too**, `record.json` in its folder of `plan-runs`, so that the page
  draws it as before. A done plan's record is written where the document is in `done/` or
  `declined/` and the plan's log owes nothing, and `PlanLog.Append` removes the record in the same
  way. `declined/` is treated as `done/`.
- **SAL-PL-94c holds more than the list of tasks.** `salon status` reaches the other readers of
  task logs that "What is there already" names, so a change to the feed's list alone would not
  give the first landing its gain.
- **SAL-PL-89q is not built on.** Its task was stopped for this plan.

## What a task's record holds

| Fields | Who needs them |
|---|---|
| Version, task id, address, workflow id | every reader |
| Name, icon, description | lines of `status` and the Desk, the page's lists and task node |
| Plan, plan steps, mends, plan written, plans rewritten | those lines, the list of unfinished tasks of a plan |
| Who dispatched it, Specialist, proposal | the Desk's lines and reports, Specialists' news, caps and `own_tasks`, `ForkAnswers` |
| Outcome, finished, given up and why, escalated step and reason, current step, stops, waits | `status`, the Desk's standing, the plan runner's rounds |
| Branch, base, head, work head, merge (into, commit, problem), tag, summary's commit on main, commits its squashes carried | `status`, `list_tasks` and whether work is in the last commit, `LandedWork`, Specialists' news, the page's merge node |
| Start, last line's time and sequence number, number of lines | order of lists, "Ended since", Specialists' news |
| Budget, each token report, searches | spending limit, caps, what a plan has used and costs, the page's usage |
| Steps and loops of the workflow as far as drawn; each attempt's number, model, start, end, result flag and tokens | the page's graph, progress, the Desk's count of attempts |
| Questions | the page's question lists; moves kept in `replies.jsonl` are still read from it |

The table is where the work starts, not its limit: the test of `SAL-PL-94b` settles the list.

## Steps

- [x] [[a]] {by SAL-TK-1017; small} **RoundCost prints first read and memory.** `tests/Salon.Host.Tests/RoundCost.cs` also prints what the first read of a new `FolderTaskFeed` costs, in elapsed and processor time, and the memory the process holds with that feed after a collection. The measurement goes on not depending on how the product reads, so that the same code gives figures from builds with and without records. The first read is printed twice: before anything else has read the made-up repository, and after its first rounds.
   - Files: `tests/Salon.Host.Tests/RoundCost.cs`
   - Same file: other open plans list the whole folder of the host's tests for tests of their own, and this step changes only what the measurement prints.
- [x] [[b]] {by SAL-TK-1018; large} **Write a record when a task ends.** New `TaskRecord` in `src/Salon.Core` holds the fields of the table above and gives a `TaskView` marked `Stripped`, weighing tokens with the weights of the reader. `TaskRecord` also answers what readers ask of a `TaskState` today: whether the task is finished, ended unmerged or merged, the branch and commit of the merge, and the last sequence number. New `TaskRecords` in `src/Salon.Engine` is the one way to read an ended task: it gives the record, or reads the log, gives the view and writes the record where the task's lock is free. `EventStore.Append` removes `record.json` beside a log before writing, and `PlanLog.Append` does the same beside a plan's log. The section "Project state" of `docs/salon/manual/architecture.md` describes the record, and says that a build from before this plan does not know the record: once salon is updated, the person restarts the server and does not use an older build to take an ended task further, since lists and `status` would go on showing the task as ended until a newer build acts on it. The same section says today that only the driver writes a task's log and records, and that salon does not delete a started task's records. The step rewords both rules: only the driver writes the log, a reader may write `record.json` under the task's lock, salon removes `record.json` before writing a line to the log, and a step can change neither file. The invariant of `AGENTS.md` that only the driver writes under `tasks/` will say that `record.json` is the exception, which any reader of salon may write under the task's lock. `TaskRecords` is given whether it may write records, and the registrations in `Salon.Cli` let it write none where `SALON_STEP` is set. `Driver` writes the record before it lets go of an ended task. Taking the lock to write a record names no driver, and `TaskLock.Take` that meets it tries again instead of refusing the task as busy. `EventStore` lets a test count the task logs opened. A test ends tasks in each way (merged, approved with nothing to merge, rejected at a gate, given up) and compares the view from the record with the view from the whole log: the page's graph, the lines of `status` and of the Desk, and the spending must be the same. The test also shows that a retry or a reopened merge removes the record.
   - Files: `src/Salon.Core/TaskRecord.cs`, `src/Salon.Core/TaskView.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/TaskRecords.cs`, `src/Salon.Engine/EventStore.cs`, `src/Salon.Engine/PlanLog.cs`, `src/Salon.Engine/TaskLock.cs`, `src/Salon.Engine/TaskArchive.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Cli/Composition.cs`, `src/Salon.Engine/EngineServices.cs`, `tests/Salon.Engine.Tests/TaskRecordTests.cs`, `docs/salon/manual/architecture.md`, `AGENTS.md`
   - Same file: other open plans change other behaviour in these files. This step adds the record, its writing and its removal, so the changes are in other members and headings and merge by lines.
- [x] [[c]] {after a, b; by SAL-TK-1023; large} **Page and status read records.** Every reader that `salon status` and the first read of a new `FolderTaskFeed` reach takes an ended task from `TaskRecords` and opens no log of that task. Those readers are `RepositoryTasks` in `FolderTaskFeed.cs`, at its first read and when `salon.json` changes; `UnfinishedTasks`; the sums of `SpendingLimit.Plan`; the task views of `PlanEscalations.Waiting`; `LandedWork.ReadLogs`, which takes a task's squashed commits from the record; `OutsideMet`, for a wait on a task; `ProposalWaits`, for a failed step's mends; and `PlanPricing`, for the tokens of an old summary. The private `PlanTasks.Unfinished(TaskArchive)`, through which `PlanTasks.Building`, `PlanTasks.ForRewriting` and `PlanDeclines` find the unfinished tasks of a plan, takes an ended task from `TaskRecords` too, and a test counts that `PlanTasks.Building` opens no ended task's log and still names an unfinished task that builds a step. Another test runs `salon status` with `SALON_STEP` set over ended tasks that have no records, and finds the overview the same and no `record.json` written. The summary of `StatusCommand`, which says that the command writes nothing, is brought up to date. The printed overview of `salon status` does not change. Anything the page showed of an ended task from the feed, and a record does not hold, comes through `WholeAsync`. Tests modelled on `FinishedCountsTests` and `StatusCommandTests` use a repository whose ended tasks are pointed at by an approved plan, by a wait on a squash-merged task and by a failed step's mend, and count that a new feed and `salon status` open no ended task's log once records are there. The step's account names the readers that still open an ended task's log. The section "How the feed reads" of `docs/salon/manual/server.md` is brought up to date. The paragraph of `docs/salon/manual/architecture.md` that begins "The server's page feed" says today that a change of `salon.json` reads each finished task's log again, and that a plan that needs such a log reads the log itself. The paragraph will say that the feed and a plan's readers take an ended task from the task's record, and read the log when the task is looked at or has no record yet. "Rules" of `docs/salon/concepts/SAL-CN-13-plan-budget.md` says today that a plan's budget is counted from the logs of the plan's tasks. The rule will say that an ended task is counted from the task's record and an open task from the task's log.
   - Files: `src/Salon.Host/**`, `src/Salon.Cli/**`, `src/Salon.Engine/PlanTasks.cs`, `src/Salon.Engine/PlanDeclines.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/DeskRoom.cs`, `tests/Salon.Engine.Tests/RecordPlanTasksTests.cs`, `src/Salon.Engine/TaskStates.cs`, `src/Salon.Engine/SpendingLimit.cs`, `src/Salon.Engine/PlanEscalations.cs`, `src/Salon.Engine/LandedWork.cs`, `src/Salon.Engine/OutsideMet.cs`, `src/Salon.Engine/ProposalWaits.cs`, `src/Salon.Engine/PlanPricing.cs`, `src/Salon.UI/**`, `tests/Salon.Host.Tests/**`, `tests/Salon.Engine.Tests/StatusCommandTests.cs`, `tests/Salon.UI.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/architecture.md`, `docs/salon/concepts/SAL-CN-13-plan-budget.md`
   - Same file: other open plans change other behaviour in these files. This step changes only where an ended task is read from, so the changes merge by lines.
- [x] [[d]] {after c; gate} **Task records reach page and status.** The person merges task records, written when a task ends and read by the page and `salon status`. This landing is safe alone: a new feed and `salon status` open no ended task's log once records are there, as the counting tests of SAL-PL-94c hold. After this landing, ended tasks' logs are still opened by the Desk's lists and reports, by the server's rounds outside the feed's reading (dropping a plan's ended tasks, retry and limit waits, stalled tasks, pauses), by the spending limit and Specialists' caps over a period, by plan budgets, by Specialists' and owners' news, by a Specialist's list of its own tasks, by friction, at a landing, and by whatever asks about one task. Done plans' documents and logs are read as before. A record is right whoever reads it: every build from this landing on removes a task's record before writing a line to the task's log, so a reader not yet changed reads the log, and a changed reader reads a record that still holds. A build from before this plan is the one exception, which the person accepted on 27 December 2026.
   - Read: account of SAL-PL-94c
- [ ] [[e]] {after r; human} **Time status after the first landings.** On your own repository, before you install a build that holds SAL-PL-94r, time `salon status` (elapsed and processor time) and the server's start, and note the server's memory once the server is quiet. Then stop the server and install the build that holds SAL-PL-94r. On the installed build, time `salon status` three times, giving the first figure apart, since the first `status` writes the records again. Then start the server, time its start and note its memory once the server is quiet. Give the figures with both build ids.
- [x] [[q]] {after f; by SAL-TK-1032} **Records are small and read once.** Measured by the person on 27 December 2026 on a full copy of this repository: with records there, `salon status` took 9.7 and 7.0 s at commit 910809fd4dc0, against 14.9 s before and 2.1 s with no task folders. The records came to 29 MB for 1,017 tasks, and one run opened the same record for several readers. First, size: a record leaves out the long words that no list, `status`, line of the Desk or graph shows, among them each attempt's closing words (`Result`) and the text of its report's findings. The description, and any other long text that a list does show, is kept cut to the longest length shown. `TaskView.WithoutLogs` leaves out the same words, so that the view of an ended task is the same from the record and from the log. A looked-at task shows all of these words, its description among them, from its log through `WholeAsync`. The command bar then finds an ended task by the kept part of its description only. `TaskRecord.CurrentVersion` is raised, so that the present records count as none and are written again. Second, repeats: one run of `salon status`, or one refresh of the feed, reads each record at most once and shares it between the feed, `UnfinishedTasks`, `PlanEscalations.Waiting`, `SpendingLimit.Plan`, `LandedWork`, `OutsideMet`, `ProposalWaits` and `PlanPricing`. Within that run or refresh, the check that the tasks folder and the folders above it are no links is made once, and the check of a task's folder and of its `record.json` once for each task. A shared record is not kept for the next refresh, and goes with the stamp of the log taken before the record was read, so that a line written meanwhile is seen at the next refresh. Tests hold this by counts and sizes and never by a clock: one `salon status` over ended tasks that have records, pointed at by an approved plan, a wait and a failed step's mend, opens each record at most once and no ended task's log, and so does one refresh of a new feed; the record of a task with several attempts, long results, long reports and a long description is under 16 KB and does not grow with the length of those words; a record of the version before is written again; and a line written to a log after its record was shared is shown at the next refresh. The comparison test of SAL-PL-94b still holds for the page's graph, the lines of `status` and of the Desk, and the spending. The printed overview of `salon status` does not change. The section "Project state" of `docs/salon/manual/architecture.md` and the section "How the feed reads" of `docs/salon/manual/server.md` say what a record leaves out and that a run or refresh reads each record once.
  - Files: `src/Salon.Core/TaskRecord.cs`, `src/Salon.Core/TaskView.cs`, `src/Salon.Engine/TaskRecords.cs`, `src/Salon.Engine/TaskArchive.cs`, `src/Salon.Engine/PlanTasks.cs`, `src/Salon.Engine/PlanEscalations.cs`, `src/Salon.Engine/SpendingLimit.cs`, `src/Salon.Engine/LandedWork.cs`, `src/Salon.Engine/OutsideMet.cs`, `src/Salon.Engine/ProposalWaits.cs`, `src/Salon.Engine/PlanPricing.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Engine/EngineServices.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.Host/HostApp.cs`, `src/Salon.Cli/StatusCommand.cs`, `src/Salon.UI/Components/TaskDetail.razor`, `tests/Salon.Engine.Tests/TaskRecordTests.cs`, `tests/Salon.Engine.Tests/StatusCommandTests.cs`, `tests/Salon.Host.Tests/FinishedCountsTests.cs`, `tests/Salon.Host.Tests/FinishedTaskFeedTests.cs`, `docs/salon/manual/architecture.md`, `docs/salon/manual/server.md`
  - Same file: other open plans change other behaviour in these files. This step changes only what a record holds and how often it is read, so the changes merge by lines.
- [x] [[r]] {after q; gate} **Desk lists and small records land.** The person merges the Desk's lists read from records, smaller task records, and the sharing of records between the readers of one `salon status` or one refresh. This landing is safe alone: a record is still removed before a line is written to its log, and a record of the version before counts as none, so the log is read and the record written again. The first `salon status` or page read after the update is therefore as slow as the first one after SAL-PL-94d. What still opens ended tasks' logs is as SAL-PL-94d says, but for the Desk's lists, which take ended tasks from their records. A server still running an earlier build writes records of the earlier version, so it is to be restarted once salon is updated.
  - Read: account of SAL-PL-94f
  - Read: account of SAL-PL-94q
- [x] [[f]] {after d; by SAL-TK-1028; large} **The Desk lists from records.** `DeskRoom.Tasks` takes ended tasks from `TaskRecords`. `list_tasks`, the checks for escalations and gates that are due, and whether merged work is in the last commit open no ended task's log. `task_status`, `task_changes` and the report of a task that has just ended read that one task's log. `ForkAnswers.StartedTask` finds a proposal's task by the records. A test counts the logs opened by `list_tasks` and by the checks for what is due. The bullet "The Desk's list" under "How the feed reads" in `docs/salon/manual/server.md` ends "Each task's log is read at each call." The bullet will say that each call reads an ended task's record and an open task's log.
   - Files: `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/ForkAnswers.cs`, `tests/Salon.Engine.Tests/DeskRecordTests.cs`, `docs/salon/manual/server.md`
   - Same file: other open plans add the Desk's tools and replies in these files. This step changes only where the Desk reads an ended task from.
- [ ] [[g]] {after r} **Rounds pass over ended tasks.** `PlanTasks.DropEnded`, `RetryWaits`, `LimitResets`, `StalledTasks`, `PauseMoves` and whatever else a round reads through `TaskStates` judge an ended task by its record. A test counts that the first round of a new process, over ended tasks that have records and with no owner, Specialist or spending limit, opens none of their logs, and that waits on those tasks are answered as before. SAL-PL-94h covers owners, Specialists and the spending limit. The bullet "A plan round's reads" under "How the feed reads" in `docs/salon/manual/server.md` will say that a round judges an ended task by the task's record and does not open the task's log.
  - Files: `src/Salon.Engine/PlanTasks.cs`, `src/Salon.Engine/TaskStates.cs`, `src/Salon.Engine/RetryWaits.cs`, `src/Salon.Engine/LimitResets.cs`, `src/Salon.Engine/StalledTasks.cs`, `src/Salon.Engine/PauseMoves.cs`, `tests/Salon.Engine.Tests/RecordRoundTests.cs`, `docs/salon/manual/server.md`
  - Same file: other open plans change other behaviour in these files. This step changes only how a round reads an ended task.
- [ ] [[h]] {after g; large} **Spending and news from records.** `SpendingLimit.Read`, `Cap` and `EachTask`, `PlanBudgets`, `SpecialistEvents`, `SpecialistMatters.Waiting`, `SpecialistDispatch.Own` and what `OwnerNews` asks of tasks use an ended task's record. A Specialist's news reads a log only where the record's last sequence number is past the one seen. A test counts that a round with owners, a Specialist and a spending limit, and a call of `own_tasks`, open no ended task's log, and that the sums are the same as from the logs. The step's account names every reader that still opens an ended task's log. In `docs/salon/manual/server.md`, the bullet "The Specialists" under "How the feed reads" says today that logs are read from their files at each reading, and that the period's logs are counted. The bullet will say that an ended task is counted from the task's record and only an open task from the task's log. The item "Its own tasks" under "What a Specialist hears" will say that an ended task is told of from the task's record, and that the task's log is read only for lines past the one seen.
  - Files: `src/Salon.Engine/SpendingLimit.cs`, `src/Salon.Engine/PlanBudgets.cs`, `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/SpecialistDispatch.cs`, `src/Salon.Engine/OwnerNews.cs`, `tests/Salon.Engine.Tests/RecordSpendingTests.cs`, `docs/salon/manual/server.md`
  - Same file: other open plans change what a Specialist and an owner are told and how their waits are recorded. This step changes only where their reading takes an ended task from.
- [ ] [[j]] {after h; gate} **Desk, rounds and spending land.** The person merges the reading of records by the Desk, the server's rounds, spending and news. This landing is safe alone: everyday reads open no ended task's log, as the counting tests of SAL-PL-94c, SAL-PL-94f, SAL-PL-94g and SAL-PL-94h hold. Ended tasks' logs are still opened where one task is looked at or acted on, for the words of the Desk's report of a task that has just ended, for a Specialist's news past the sequence number seen, at a landing for the tasks the landing carries, and for friction. Every document in `done/` and `declined/`, and every plan run's log, is still read as before. A record is right whoever reads it, because every build from SAL-PL-94d on removes a task's record before writing to the task's log; a build from before this plan is still the one exception. **Decide here whether records for done plans are still worth building.** Done plans cost about 0.3 of the 15 seconds of `salon status` (measured by the person, 27 December 2026), and a done plan's record has the same older-build exception as a task's. To have the records built, approve this gate. To leave the records of done plans out, before you approve this gate, tell the plan's owner to propose a change that drops SAL-PL-94k, SAL-PL-94m and SAL-PL-94n and makes SAL-PL-94p wait on SAL-PL-94j, and approve that change. SAL-PL-94k does not start while such a change waits.
   - Read: account of SAL-PL-94h
- [ ] [[k]] {after j; large} **Write a record for a done plan.** A `PlanRecord` holds what the feed's `PlanView`, the graph, pricing and `LandedWork` take from an ended plan: address, title, icon, document, branches, steps with their marks and tasks, gates landed, and squashed commits. `PlanLog.Append` removes a plan's `record.json` since SAL-PL-94b. The record is written and read by the rules of a task's record, under the plan log's lock, and is not written where `SALON_STEP` is set. A test compares the view from the record with the view from log and document, and shows that a line in the log or a document moved out of `done/` brings the plan back to being read. The section "Project state" of `docs/salon/manual/architecture.md` describes the record, and says that a build from before this plan that writes to a done plan's log leaves the record as it was.
   - Files: `src/Salon.Core/PlanRecord.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/PlanRecords.cs`, `src/Salon.Engine/PlanLog.cs`, `src/Salon.Cli/Composition.cs`, `src/Salon.Engine/EngineServices.cs`, `tests/Salon.Engine.Tests/PlanRecordTests.cs`, `docs/salon/manual/architecture.md`
   - Same file: other open plans change other behaviour in these files. This step adds a plan's record, so the changes are in other members and headings.
- [ ] [[m]] {after k; large} **Leave done plans unopened.** The feed, the plan runner, `OwnerNews`, `PlanPricing`, `LandedWork` and `CurrentPlans` know a plan in `done/` or `declined/` by its file name and its record. The plan's document and log are read where something asks for the plan by name: a wait on one of its steps, a reference a plan check follows, `salon plan` with its address. Tests count that a new feed, `salon status` and a first round open no log or document of a done plan that has a record. The step's account says what still opens a done plan's document or log. Three bullets under "How the feed reads" in `docs/salon/manual/server.md` are brought up to date. "A first read" says today that the repository is asked for the documents of all approved plans, also those moved into `done/`, and will say that a done plan with a record is not asked about. "A plan round's reads" will say that a round knows a done plan by the plan's record. "Squashes" will say that an ended plan's squashed commits come from the plan's record.
   - Files: `src/Salon.Engine/CurrentPlans.cs`, `src/Salon.Engine/PlanFiles.cs`, `src/Salon.Engine/PlanPricing.cs`, `src/Salon.Engine/LandedWork.cs`, `src/Salon.Engine/PlanScheduler.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/PlanActivityReading.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.Host/PlanRunner.cs`, `tests/Salon.Host.Tests/**`, `tests/Salon.Engine.Tests/PlanRecordReadTests.cs`, `docs/salon/manual/server.md`
   - Same file: other open plans change other behaviour in these files. This step changes only how a done plan is found and read, so the changes merge by lines.
- [ ] [[n]] {after m; gate} **Records of done plans land.** The person merges records of done plans. This landing is safe alone: a new feed, `salon status` and a first round open no document or log of a done plan that has a record, as the counting tests of SAL-PL-94m hold. A done plan's document and log are then read where something asks for the plan by name, and where the plan has no record yet. Everyday reads go on opening no ended task's log. A plan's record is right whoever reads it, because every build from SAL-PL-94d on removes a plan's record before writing to the plan's log; a build from before this plan is the one exception.
   - Read: account of SAL-PL-94m
- [ ] [[p]] {after n; human} **Time status after the last landing.** On your own repository, restart the server on the installed build that holds SAL-PL-94n. Then time `salon status` (elapsed and processor time) twice and give the second figure, since the first `status` may write records. Stop and start the server, time its start and note its memory once the server is quiet. Give the figures with the build id, beside the figures of SAL-PL-94e.
