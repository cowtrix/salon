# Conversation logs read by what was added, and leaner workers: less memory for salon

Salon's server, task workers and conversation turns take less memory. Work that is repeated and
copies that are not needed go. The server is then measured, and the person decides whether to go
on. The person's words of 2026-12-31: "lower the memory that salon's long-lived server, its task
workers and its conversation turns take, by removing repeated work and needless copies. Measure
the server before changing it. This is no restructuring and no new cache layer."

Display title: Less memory for salon's server, workers and turns

Icon: 🪶

Specialist: critic

Territory: `src/Salon.Providers.ClaudeCode/**`, `tests/Salon.Providers.ClaudeCode.Tests/**`, `src/Salon.Engine/**`, `src/Salon.Host/DeskFeed.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/server-memory.md`, `docs/salon/README.md`

## What is there already

- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `_written` keeps every text block of the
  session's own agent for the life of the stream, whether or not a verdict is asked for. Only
  `Verdict` reads `_written`. `Verdict` joins the blocks with a blank line, trims, and keeps the
  last `WrittenTail` (8,000) characters. `Assistant` asks for the text of a block up to three
  times. Conversation turns make the stream with `verdict: false`.
- `src/Salon.Engine/EventStore.cs`: `ReadAll` reads the whole log as one string. `ReadAll` counts
  a last line without its newline where that line parses, ignores a last line that does not
  parse, and throws on any other bad line. `HighestSkippedSeq` reads the whole log again.
  `ReadFrom` reads complete lines from an offset, reports a bad line and stops at it, and does
  not say what numbers the passable lines it skipped had.
- `src/Salon.Engine/ConversationHost.cs`: `Append` and `RecordIf` call `ReadAll` and
  `HighestSkippedSeq` under `log.lock`. `SayDrafted` calls `ReadAll` and looks for the draft's
  id. `ConversationState` does not keep draft ids. The static `Read` folds the whole log, and
  many readers in the server, the CLI and the tool rooms of a turn call `Read`.
- `src/Salon.Engine/HeardConversations.cs` keeps a state for each folder, and reads and folds the
  whole log again when the length or the time of the file moves. The class is made four times: in
  `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHoldsFactory`.
- `src/Salon.Engine/TaskStates.cs` already follows task logs with `ReadFrom`.
- `src/Salon.Engine/LogIdentity.cs` gives a hash of a log's first line.
- `docs/salon/manual/worker-memory-baseline.md` records, on a made-up stream, 73.2 MiB private
  unchanged and 39.0 MiB with each block decoded once and text kept only for a verdict.

## Decided

- The request, 2026-12-31: "Land the measured worker mend: decode each block once, and keep text
  only for steps that give a verdict. Use a bounded buffer only if it gives exactly the same last
  characters after joining and trimming, with trailing whitespace, block boundaries and
  subagents' text tested. The verdict's text must not change."
- The request, 2026-12-31: "Make appending to a conversation, and following one, read only what
  was added since the last read. The rules that must hold: another process may append between two
  events; numbers stay unique and above skipped passable lines; a last line cut short or without
  its newline is treated as now; a replaced or shortened log is read again from its start. Prefer
  one incremental reader beside `EventStore.ReadFrom` over separate caches in each caller."
- The request, 2026-12-31, on the measurement: "Take allocation rate, generation 2 size, large
  object heap size, committed size and private memory, then the live heap by type and by what
  holds it. Give exact commands." "Heap dumps stay out of the repository, since they can hold
  private text."
- The request, 2026-12-31: "Report the figures of C by the capability that owns the state or the
  reads (tasks, plans, conversations, Specialists, page), so that the plugins design can use
  them. Do not wait for that design, and build no plugin contract here." C is the measurement.
- The request, 2026-12-31: "Plan no server change beyond B before then." B is the reading of
  conversations by what was added.
- The request, 2026-12-31: "Keep as decided: server garbage collection (choice SAL-PL-67g)."
- The request, 2026-12-31, on the direct UTF-8 write: "Leave out unless the planner finds it is
  cheap and safe".
- **SAL-PL-115h: Stop, or go on.** (cowtrix, 2027-01-01): "Propose a solution to the OwnerNews.Ended
  allocation. The task states are being addressed elsewhere."

## The author's choices

- **One reader for the whole process, behind `ConversationHost.Read`.** `Read` has many callers,
  and passing a reader to each caller would be the restructuring the request rules out. A reader
  shared by the process lets every caller follow, and replaces the four `HeardConversations`,
  each of which can hold its own copy of one conversation. The reader keeps one state for each
  conversation folder it was asked for, and drops the state of a log that is gone. A server then
  keeps the states of the conversations it has read, where the server today also reads some and
  lets them go.
- **How a replaced log is told.** The reader starts again where the file is shorter than what was
  read, where the first line differs (`LogIdentity`), or where the last line read is no longer at
  its place. A log rewritten so that all three still hold is not noticed. Salon only appends to a
  log and repairs its last line.
- **The buffer for a verdict is bounded.** An exact bound exists. The buffer holds the last 8,000
  characters up to the last character that is not whitespace, and beside them the last 8,000
  characters of whitespace that came after. Leading whitespace is dropped. The result equals
  today's join, trim and cut.
- **The direct UTF-8 write is left out.** The baseline shows 39.0 against 39.1 MiB private, so
  the write lowers allocations and not memory. The write also needs a check that an older build
  reads the same records, and that recovery still works.
- **`SpendingLimit` still reads a changed log whole.** `SpendingLimit` needs a log's events and
  not the folded state, and the reader keeps only the state. The measurement shows whether these
  reads matter.
- **One reading before the install.** `SAL-PL-115f` first reads the server as it runs, so that
  the figures have something of the same machine to be compared with.
- **An allocation trace is taken as well.** The choice after the measurement speaks of the
  largest allocator, and the counters give only a rate. A short `gc-verbose` trace gives the
  types and stacks that allocate.
- **The order against SAL-PL-83 and SAL-PL-85.** The steps of both plans that change
  `ConversationHost.cs`, `EventStore.cs` or `ClaudeStream.cs` are ticked. The open steps of both
  plans change no code, so no step here waits on either plan.
- **Other open plans.** Open steps of other plans list files or folders that steps here change,
  most of them by a folder such as `tests/**`. Those steps add other things, and a wait would
  hold the memory work behind long plans. No wait is set, and each step here says in its
  `Same file:` item why it may share the files.

## The commands for the measurement

PowerShell, on the machine that runs the server. Files go to a folder outside the repository.

```powershell
dotnet tool install -g dotnet-counters
dotnet tool install -g dotnet-gcdump
dotnet tool install -g dotnet-trace

$owner = Get-Content "$env:LOCALAPPDATA\salon\serve.owner" | ConvertFrom-Json
$id = $owner.processId
$owner.version
$out = "$env:TEMP\salon-memory\$(Get-Date -Format yyyyMMdd-HHmm)"
New-Item -ItemType Directory -Force $out

dotnet-counters collect --process-id $id --counters System.Runtime --duration 00:01:00 --format csv -o "$out\counters.csv"
Get-Process -Id $id | Select-Object StartTime, PrivateMemorySize64, WorkingSet64
Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$id" | Select-Object WorkingSetPrivate, PrivateBytes
dotnet-trace collect --process-id $id --profile gc-verbose --duration 00:00:00:30 -o "$out\allocations.nettrace"
dotnet-gcdump collect --process-id $id -o "$out\heap.gcdump"
dotnet-gcdump report "$out\heap.gcdump" > "$out\heap-by-type.txt"
```

- The order matters. `dotnet-gcdump` forces a full collection, so the counters come first.
- In `counters.csv`, the allocation rate is `dotnet.gc.heap.total_allocated`. The generation 2
  and large object heap sizes are `dotnet.gc.last_collection.heap.size`, for `gen2` and `loh`.
  The committed size is `dotnet.gc.last_collection.memory.committed_size`.
- What holds a type: open `heap.gcdump` in Visual Studio or PerfView, choose the type, and follow
  its paths to a root.
- What allocates: open `allocations.nettrace` in PerfView, under "GC Heap Alloc Ignore Free
  (Coarse Sampling) Stacks".

## Open

- What the server's memory is made of: short-lived garbage, or state the server keeps.
  `SAL-PL-115f` measures, and `SAL-PL-115h` waits.
- Whether the installed tools name the counters and the profile as above. No agent ran the
  commands. `SAL-PL-115f` shows it, and records the names that were right.

## Steps

- [x] [[a]] {by SAL-TK-1191; small} **Workers keep only a verdict's text.** `ClaudeStream.Assistant` decodes each text block once. A `ClaudeStream` made with `verdict: false` keeps none of the agent's text. A `ClaudeStream` made with `verdict: true` keeps a bounded buffer, as "The author's choices" of this plan describes, and `Verdict` gives exactly the text that `string.Join("\n\n", blocks).Trim()` cut to its last `WrittenTail` characters gives today. A test reads, through an internal member of `ClaudeStream`, that a stream with no verdict holds no characters after text blocks. Tests after `A_fail_verdict_fails_the_step_and_what_the_reviewer_wrote_is_left_for_the_author` in `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs` compare a failed verdict's text with the rule above, for more than 8,000 characters over several blocks, for more than 8,000 characters of trailing whitespace, for whitespace at block boundaries, and for a subagent's text between the agent's own.
  - Files: `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
  - Same file: the open steps of other plans that cover these two files do so by a folder such as `tests/**`, and no such step's line names `ClaudeStream` or its tests. This step changes only how a stream keeps the agent's text, so a merge settles neighbouring edits.
- [x] [[b]] {by SAL-TK-1194; large} **Read conversations by what was added.** A new reader in `src/Salon.Engine/ConversationLogs.cs`, beside `EventStore.ReadFrom` and shared by the process, keeps for each conversation folder the folded `ConversationState`, the offset after the last complete line, the highest number of a skipped passable line and the ids of drafts said. The reader reads only what follows the offset, and starts again from the beginning in the cases "The author's choices" of this plan names. `ConversationHost.Read`, and in `ConversationHost` also `Append`, `SayDrafted`, `RecordIf`, `HoldsDraft` and the reads of a turn, take their state from the reader. `ConversationHost.Read` gives the state folded from complete lines up to any bad line, as today. The reader is safe to call from several threads. An append, under `log.lock`, counts a last line without its newline as `ReadAll` and `HighestSkippedSeq` do today. An append that meets a line the reader cannot read goes on as `ReadAll` decides today. The reader counts the bytes it reads from each log, as `EventStore.LogsOpened` counts openings. Tests in `tests/Salon.Engine.Tests/` count those bytes, never time: one append costs the same with a short log and with a very long one, and a look after one append by another writer reads only the new line and the fixed checks. Further tests hold each rule: another writer appends between two events of a host, two writers at once get unique numbers, a number stays above a skipped passable line, a last line is cut short or lacks its newline, and a log is shortened or is replaced by a longer one. The writer standing for another process writes with `EventStore.Append`, past the reader. The step updates the passage of `docs/salon/manual/server.md` that says each Specialist's conversation is read at every refresh.
  - Files: `src/Salon.Engine/ConversationLogs.cs`, `src/Salon.Engine/EventStore.cs`, `src/Salon.Engine/ConversationHost.cs`, `tests/Salon.Engine.Tests/**`, `docs/salon/manual/server.md`
  - Same file: this step changes how a conversation's log is read, not what the log records or when a turn is given. The open steps of other plans that cover these files add records, tools and queues, and change other passages of `server.md`. The hand-over of `SAL-PL-109a` adds a record and changes when a turn begins a new session, and the reader folds that record as any other. A merge settles neighbouring edits.
- [x] [[c]] {after b, d; by SAL-TK-1203; small} **Drop the copies of conversation states.** `HeardConversations` goes, and `DeskFeed`, `OwnerNews`, `PlanActivityReading` and `ForkHolds` take conversation states from `ConversationHost.Read`, so that the process holds one state for each conversation. `OwnerNewsCountsTests` still bounds what a quiet round of the plan runner reads. What `HeardConversationsTests` holds, that a quiet conversation is not folded again, is held by a test of the reader. The step updates the item "A plan round's reads" of `docs/salon/manual/server.md`, which says that what tells the repository's owners keeps each Specialist's conversation until the conversation's log moves: the passage says instead that what tells the owners takes each Specialist's conversation from the process's one reader, which reads only what was added to the log, whoever wrote it. The step also completes "Which types count under each capability" in `docs/salon/manual/server-memory.md`: the page names the type in `ConversationLogs.cs` that keeps the conversation states, says of `HeardConversations` in the row of `DeskFeed` that only the first build has it, says how an allocation counts where the nearest listed type on its stack is `DeskFeed`, `FolderTaskFeed` or `PlanRunner`, and says that `TaskListing`, which holds state only during a look, counts under tasks.
  - Files: `src/Salon.Engine/HeardConversations.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/PlanActivityReading.cs`, `src/Salon.Engine/ForkHolds.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Host/DeskFeed.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/server-memory.md`
  - Same file: in the source files and tests, this step changes only where these classes take a conversation's state from. The open steps of other plans that name these files do other work there, such as merge queues (`SAL-PL-105a`), sample draws (`SAL-PL-108d`), the Desk's offer of a press (`SAL-PL-103b`) and links on proposals (`SAL-PL-110a`). The other steps cover these files only by a folder. In `docs/salon/manual/server.md` this step changes only the item "A plan round's reads". In `docs/salon/manual/server-memory.md` it changes only the section on which types count, and the open steps of other plans cover that page only by a folder. Whichever lands second keeps the other's lines.
- [x] [[d]] {by SAL-TK-1195; small} **A place for the server's figures.** A new page `docs/salon/manual/server-memory.md`, listed in the table of `docs/salon/README.md` beside `manual/worker-memory-baseline.md`, holds under "How to take a reading" the commands and notes of "The commands for the measurement" of this plan. Under "Readings" the page holds empty tables for a reading before the install, one ten minutes after start and one after some hours of ordinary use. Each reading has places for the date, the build's commit and version, the time since start, the allocation rate, the generation 2 size, the large object heap size, the committed size, private memory, and the live heap by type and by what holds it. Each reading also has a table by capability: tasks, plans, conversations, Specialists, page and other, with live bytes, the largest types, what holds them and what allocates. The page says which types and namespaces count under each capability, as the code names them. The page ends with places for the largest holder, the largest allocator and what the person chose. The page says that dumps and traces stay out of the repository.
  - Files: `docs/salon/manual/server-memory.md`, `docs/salon/README.md`
  - Same file: the page is new, and the open steps of other plans cover the page only by a folder such as `docs/salon/manual/**`. In `docs/salon/README.md` this step adds one row, so a merge settles neighbouring rows.
- [x] [[e]] {after a, c, d; gate} **Leaner reads and workers land.** The person merges the worker mend, the reading of conversations by what was added, and the page that the server's figures go into.
  - Read: account of SAL-PL-115a
  - Read: account of SAL-PL-115b
  - Read: account of SAL-PL-115c
  - Read: `docs/salon/manual/server-memory.md`, "How to take a reading"
- [x] [[f]] {after e; human} **Measure the installed server.** The person follows "How to take a reading" in `docs/salon/manual/server-memory.md`. The first reading is of the server as it runs, before the new build is installed. The person then installs, with `salon install`, a build that holds what `SAL-PL-115e` landed, and restarts the server. The second reading is taken ten minutes after that start, and the third after some hours of ordinary use. The person writes all three into the page under "Readings", with the build of each and the figures by capability, names the largest holder and the largest allocator, and commits the page to the repository's branch. Dumps and traces are not committed.
- [x] [[g]] {after f; gate} **The server's figures are read.** The person reads the three readings and answers what to do next.
  - Read: `docs/salon/manual/server-memory.md`, "Readings"
- [x] [[h]] {at g; choice} **Stop, or go on.** Does the memory work stop here, or take up what the profile names as the largest?
  - a) Stop | No further memory work is planned, and the readings stay as the record | Nothing: the work can be asked for later
  - b) Take up the largest holder | New work is asked for on what holds the most live memory | The planning, until something is built
  - c) Take up the largest allocator | New work is asked for on what allocates the most | The planning, until something is built
- [ ] [[j]] {after h; human} **Act on the choice.** The person writes what `SAL-PL-115h` chose into `docs/salon/manual/server-memory.md`. Where `SAL-PL-115h` chose to take up a holder or an allocator, the person asks salon for that work, and names in the request the readings on the page.
