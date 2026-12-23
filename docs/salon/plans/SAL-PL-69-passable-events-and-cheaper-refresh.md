# Task log reader skips passable events, and the feed reads running tasks' logs cheaply

The person asked for this on 2026-12-23: "Let's do it", of a proposal to mend how task logs are read. A build reads past an event type it does not know only where the event's own line says it may be passed over. The server's refresh stops reading a running task's whole log each time it grows, and stops keeping whole views for a plan's abandoned tasks.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, tests/**, docs/salon/manual/installing.md

## What was checked against `main`

Each of the four points of the request was read against the code on 2026-12-23. All four hold, so none is left out.

- Point 1 holds. `SalonJson.ParseEvent` (`src/Salon.Core/SalonJson.cs`) deserialises `TaskEvent`, which `[JsonPolymorphic]` and the `[JsonDerivedType]` list of `src/Salon.Core/Events.cs` make polymorphic on `type`. A type outside the list throws `JsonException`. `EventStore.Parsed` (`src/Salon.Engine/EventStore.cs`) turns the throw into `EventRead.Problem` and ends the read with the offset left at that line. `EventStore.ReadAll` rethrows it for any line but the last. `EventStore.RepairTail` cuts off a final line without a newline that does not parse, so an unknown type there would be cut off.
- Point 2 holds as the request describes. `FolderTaskFeed.Refresh` (`src/Salon.Host/FolderTaskFeed.cs`) holds `_gate` for the whole read. `FolderTaskFeed.LastTimes` is `internal`, and only tests read it; no log line or page shows it. That a 97 KB task waited on `_gate` is inferred, not profiled.
- Point 3 holds. `UnfinishedTasks.Read` (`src/Salon.Engine/PlanTasks.cs`) calls `PlanTasks.Fold`, which calls `EventStore.ReadFrom(0)`, whenever a log's length differs from the one it kept. `TaskState.Fold` is `events.Aggregate(Initial, (s, e) => s.Apply(e))`, so a state can go on from the events after its offset.
- Point 4 holds. `RepositoryPlans.Waiting` in `FolderTaskFeed.cs` builds a `TaskView` for each task of the plan's state that is neither `Dropped` nor merged, from `ReadFrom(0)` or from a shared view (`TryShare`), and keeps it beside the log's stamp. A given-up or declined task stays in the list until the plan's log drops it. `PlanEscalations.Waiting` builds views the same way.

## What is there already

- `TaskEvent` (`Events.cs`) holds `Seq` and `At`. Each event type is a sealed record with its own members.
- `EventStore.ReadFrom(offset)`, `ReadIdentified` and `Parsed` read a log; `ReadAll` and `RepairTail` are the other two places that parse a line.
- `docs/salon/manual/installing.md` says: "Where the build in use cannot read a task's files, it refuses, names the file and the build that wrote it, and writes nothing."
- Readers of the events that look informational, found by search of `src`:
  - `ProviderVersionReported`: shown by `StepExplanation` and held in `StartRecord.Of`'s test of whether a start reached the provider (`StepSelection.cs`). Nothing else reads it.
  - `ModelsReported`: shown by `TaskView`, `CitedLogs`, `StepExplanation` and `SummaryWriter`.
  - `SessionCompressed`: shown by `TaskView`, `Desk`, `Friction`, `CompressionMeasure` and `SummaryWriter`.
  - `UsageReported`: read for budgets and spending.
  - `TurnModelsReported`, `TurnUsage`, `TurnCompressed`: events of a conversation's log, which `ConversationHost` folds into its state.
- `tests/Salon.Host.Tests/FeedCountsTests.cs` holds the feed's reads by counts over `LargeWorld` and never by a clock. `FeedReads` (`src/Salon.Host/FeedReads.cs`) holds the counts.
- `tests/Salon.Engine.Tests/PartsTests.cs` holds `EventStoreTests`.

## Decided

- **Choice 46 of SAL-TK-729: Unknown event types.** Option a (cowtrix, 2026-12-23): "Event marks itself passable". Leads to: TaskEvent gains a `passable` flag, written to the line only when true. A build that meets an unknown type whose line says passable:true skips that line and reads on; an unknown type without it still ends the read with a Problem that names the type and says a newer build wrote it. Damaged lines stay faults. Builds from this change on read past future passable events; earlier builds are not mended. cowtrix said: "Mark only events that nothing acts on, such as providerVersionReported. Do not mark usageReported or any event that a budget, a limit, a gate, a resume or a decision reads: a build that skipped one could let a task overspend or act wrongly. The plan says how a new event's author decides, and which existing events are marked and why."

- Step `SAL-PL-69a` follows that answer: a line says `"passable":true` of itself; a build skips an unknown type only then.
- "Let's do it", 2026-12-23: the proposal as the request sets it out, in about four tasks and one gate.
- "SAL-PL-67f is reading the installed server's memory until the night of 23 December. Nothing here may need an install before that." (the request, 2026-12-23). No step here needs an install.

## The author's choices

- **Which events are marked.** `providerVersionReported`, `modelsReported` and `sessionCompressed` are marked, and only after step `SAL-PL-69a` has searched `src` for each type's readers and found that each only shows what the event says. Where a reader makes a decision of it, the event is left unmarked and the step says so in its account. `usageReported` is not marked: budgets and spending read it. The conversation events `turnModelsReported`, `turnUsage` and `turnCompressed` are not marked: `ConversationHost` folds them into state. Every other event is left unmarked: gates, stops, limits, waits, resumes, escalations, checks and starts are what a build decides by.
- **The rule for a new event's author.** An event may be marked only where a build that never saw it would show the same task and act in the same way: no budget, limit, gate, wait, resume, check, landing or decision reads it, and no fold of `TaskState` or `TaskView` changes for it. Where the author is unsure, the event is not marked. The rule is written as the doc comment of the mark in `Events.cs` and in `installing.md`.
- **How the mark is carried.** The mark is a member of `TaskEvent` that an event type sets, written to the line as `"passable":true` and left out of every other line. It is not a list of types in the reader: a build that does not know the type cannot hold such a list, so the line must say so of itself.
- **Where the unknown type is skipped.** In `EventStore.Parsed`, `ReadAll` and `RepairTail`, all three of which parse a line, so that a passable line is neither a `Problem` nor cut off. The skipped line's `Seq` is not replayed; nothing counts `Seq` as gapless (step `SAL-PL-69a` checks this by search and says what it found).
- **What stays a fault.** A line that is not JSON, a known type with a damaged member, an unknown type without `"passable":true`, and a line with `"passable":true` that has no `type` are all faults as now. The `Problem` for an unknown type names the type and says a newer build wrote it.
- **Builds already made.** They cannot be mended. A build from before `SAL-PL-69a` still ends a read at the first unknown event, and going back to such a build is still not safe. The plan says so in `installing.md`.
- **Measuring.** An agent has no shell, so the measure is made in two parts: a log line from the server written by `SAL-PL-69b`, and a `human` step in which the person reads it. A timing is never asserted in a test: tests count reads, as `FeedCountsTests` does.
- **Point 3 stands alone.** It follows from the code and not from a measure: a log that grew is read from the offset the last read ended at, not from 0. It does not wait on the measure.
- **Point 4 is planned in full.** Given-up and declined tasks need no whole view in `RepositoryPlans.Waiting`. The other phases wait on the measure, through the choice.
- **Size.** About four tasks (`a`, `b`, `e`, `f`) and one gate.

## Open

- The page plan in `docs/salon/plans/page_review_fixes_plan.md` has no address and is not committed. It changes `FolderTaskFeed.WholeAsync`. Steps `SAL-PL-69b` and `SAL-PL-69f` change `FolderTaskFeed.cs`, and so must wait on that plan's step that changes it. Once the plan has an address, add the wait to the step line of `b` before this plan is approved. `f` waits on `b` through `d` and `c`, and so needs none of its own.
- SAL-PL-66 changes `Driver.cs`, `PlanRechecks.cs`, `PlanMoves.cs` and the CLI's `Program.cs`. No step here changes those files.

## Steps

- [ ] [[a]] {after SAL-PL-67j} **Passable events in the log readers.** In `src/Salon.Core/Events.cs`, `TaskEvent` gains the `passable` member with the rule of the author's choices as its doc comment, and the events chosen under "The author's choices" set it. In `src/Salon.Core/SalonJson.cs` a function tells, from a line, an unknown type that says `passable:true`. `EventStore.Parsed`, `ReadAll` and `RepairTail` in `src/Salon.Engine/EventStore.cs` skip such a line and refuse every other unknown type with a `Problem` that names the type and says a newer build wrote it. A damaged line is still a fault. The step updates `docs/salon/manual/installing.md` with the rule, with what a build before this one does, and with how a new event's author decides. Tests copy those of `EventStoreTests` in `tests/Salon.Engine.Tests/PartsTests.cs`: a passable line of an unknown type is skipped and the lines after it are read, and a later offset resumes past it; an unknown type without the mark ends the read with a `Problem` that names the type; a line of a known type with a damaged member, and a line marked passable that is not JSON, are still faults; an event that is marked is written with `"passable":true`, and one that is not is written without it. The fault a test is to catch is a task whose log holds a newer build's informational event being read to its end by this build, and one that holds a newer build's gate or stop event not being read.
- [ ] [[b]] {small} **Slow refreshes logged with phase times.** In `src/Salon.Host/FolderTaskFeed.cs`, `Refresh` writes one `ILogger` line at Information, with `RefreshTimes` and the count of tasks, where `Total` is over one second. It writes none otherwise. No setting is added. The step does not change what `Refresh` returns or reads. A test over `LargeWorld`, in the style of `FeedCountsTests`, with a stepped `TimeProvider`, holds that a quiet refresh logs nothing; no test asserts a timing.
- [ ] [[c]] {after b; human} **Read the server's slow refresh lines.** The person runs the server of the build with `SAL-PL-69b` on the repository of some 700 tasks for a day of use, and reads the lines `Refresh` wrote, which phase of `RefreshTimes` holds most of `Total`, and how long the longest took.
- [ ] [[d]] {after c; choice} **Which phase of a refresh is the slow one?** The lines read in `SAL-PL-69c` show where a refresh of the repository spends its time.
  - a) Reading logs | `LogRead`, `Kept` or `Build` hold most of `Total`: step `SAL-PL-69f` also keeps each log's offset and reads only what was appended | one change to the feed's per-task read
  - b) Git and plans | `Resolves`, `Open`, `Escalations`, `Unapproved` or `Head` hold most: step `SAL-PL-69f` also asks git once for each plan and not once for each task | one change to the feed's plan read
  - c) No phase is slow | no refresh took over a second: step `SAL-PL-69f` does only what it does for abandoned tasks | nothing to undo
- [ ] [[e]] {small} **Running tasks' logs folded from offset.** In `src/Salon.Engine/PlanTasks.cs`, `UnfinishedTasks` keeps, for each task, the offset its last read ended at beside its state, and on a changed length reads from that offset with `EventStore.ReadFrom` and applies the new events with `TaskState.Apply`. It reads from 0 where the log is shorter than the kept offset, where the read returns a `Problem` (the state kept is the one before it), and where the task was not read before. A finished task is still never read again. `PlanTasks.Fold` is left as it is for its other callers. Tests copy the nearest test of `UnfinishedTasks` in `tests/Salon.Engine.Tests`: a log that grew by one event gives the same state as a whole fold and the second read opens it from its end, held by the bytes read and not by a clock; a log replaced by a shorter one is read again from its start. The fault a test is to catch is a running task shown with an old state after its log was replaced.
- [ ] [[f]] {after d, e} **Plan's abandoned tasks hold no view.** In `src/Salon.Host/FolderTaskFeed.cs`, `RepositoryPlans.Waiting` builds no `TaskView` for a task whose log folds to a finished task that was given up or declined, and `PlanEscalations.Waiting` in `src/Salon.Engine/PlanEscalations.cs` takes the same tasks out of its list. The step also makes the mend that `SAL-PL-69d` chose: where it chose reading logs, the feed's per-task read goes on from the offset kept; where it chose git and plans, git is asked once for each plan. Where it chose that no phase is slow, the step does the first part only. Tests extend `FeedCountsTests` over `LargeWorld` and count: an abandoned task's log is not built into a view, and a task that is still open is. The fault a test is to catch is a plan page that lists an abandoned task's questions as still waiting.
- [ ] [[g]] {after a, f; gate} **Passable events, cheaper refresh land.** A build reads past an unknown event that says it may be passed over and refuses any other, running tasks' logs are read from where the last read ended, and the feed keeps no views for abandoned tasks.
  - Read: account of SAL-PL-69a
  - Read: account of SAL-PL-69e
  - Read: account of SAL-PL-69f
