# Server memory

This page takes three readings of the running `salon` server on your own machine and keeps them: one before the install, one ten minutes after start and one after some hours of ordinary use. The plan they belong to is [SAL-PL-115](../plans/SAL-PL-115-less-memory-conversations-and-workers.md).

No agent has run the commands below against the server. Where a counter or profile name turns out different, write it under "Names that turned out different".

Heap dumps and traces can hold private text. The commands write them to a folder outside the repository. Leave them there and never commit them.

## How to take a reading

Run the commands in PowerShell, on the machine that runs the server. Keep the order. The three `dotnet tool install` lines are needed only once.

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

Notes:

- The order matters. `dotnet-gcdump` forces a full collection, so the counters come first.
- The heap dump can pause the server, and on .NET 10 it may drop events of a large heap. Treat its sizes as estimates.
- In `counters.csv`, the allocation rate is `dotnet.gc.heap.total_allocated`. The generation 2 and large object heap sizes are `dotnet.gc.last_collection.heap.size`, for `gen2` and `loh`. The committed size is `dotnet.gc.last_collection.memory.committed_size`.
- What holds a type: open `heap.gcdump` in Visual Studio or PerfView, choose the type, and follow its paths to a root.
- What allocates: open `allocations.nettrace` in PerfView, under "GC Heap Alloc Ignore Free (Coarse Sampling) Stacks".

### Units

Write every reading in the same units, so that the three can be compared. MiB is 1,048,576 bytes. The commands give memory in bytes.

| Figure | How to write it |
|---|---|
| Date | Year-month-day and local time the reading began |
| Build's commit | The commit the running build was made from. `$owner.version` prints it for an installed build. For `dev`, write `dev` and the commit of the source tree it was built from |
| Version | What `$owner.version` prints |
| Time since start | Hours and minutes from `StartTime` to the reading |
| Allocation rate | MiB per second, averaged over the minute of counters. See in the file what the rows hold. For bytes of each interval, add them and divide by the seconds they cover. For a running total, take the last less the first and divide by the seconds between them |
| Generation 2 size | MiB, from the last row for `gen2` |
| Large object heap size | MiB, from the last row for `loh` |
| Committed size | MiB, from the last row |
| Private memory, private working set | MiB, from `WorkingSetPrivate`: the pages in RAM that only this process uses |
| Private memory, private bytes | MiB, from `PrivateBytes` |
| Live heap | MiB of the objects' own sizes, from `heap-by-type.txt` or the opened dump |

### Names that turned out different

| Name on this page | Name found |
|---|---|
| `dotnet.gc.heap.total_allocated` | |
| `dotnet.gc.last_collection.heap.size`, for `gen2` and `loh` | |
| `dotnet.gc.last_collection.memory.committed_size` | |
| `gc-verbose` | |
| "GC Heap Alloc Ignore Free (Coarse Sampling) Stacks" | |

### Which types count under each capability

A capability is what owns the state or does the reading: tasks, plans, conversations, Specialists or the page. Everything else is "other". `Salon.Core`, `Salon.Engine` and `Salon.Host` each hold types of every capability, so the types are listed by name. Only `Salon.UI` and the namespaces under it belong to one capability, the page.

| Capability | Types that keep state | Types of the data they keep |
|---|---|---|
| tasks | `Salon.Engine`: `TaskListing`, `TaskListing.WholeFolders`, `TaskArchive`, `TaskStates`, `LandedWork`, `LandedPieces`, `RetryWaits`, `LimitResets`, `FrictionMemory` | `TaskInfo`, `TaskRecord`, `TaskState`, `TaskView`, `StepView`, `AttemptView`, `TaskEvent`, `LandedPiece` |
| plans | `Salon.Engine`: `PlanStates`, `PlanScheduler`, `UnfinishedTasks`, `KeptMerges`, `PlanActivityReading`, `OwnerNews`, `PauseChecks`, `BuildWork` | `PlanEvent`, `PlanState`, `PlanView`, `PlanStepView`, `PlanDocument`, `PlanStep`, `RepositoryPlan` |
| conversations | `Salon.Engine`: `HeardConversations` in the first build only; `ConversationLogs`, with its `Followed` and `Kept`, in the second; `ForkHolds`, `ProposalWaits`, `ForkNews`, `DraftClosings` | `Heard`, `ConversationState`, `Line`, `ActOutcome`, `Proposal`, `Fork`, `Draft` |
| Specialists | `Salon.Engine`: `SpecialistObservations`, `SpecialistPictures`, `SampleDraws` | `SpecialistObservation`, `ObservedSpecialist`, `SpecialistSet`, `SpecialistDefinition`, `SpecialistPicture` |
| page | The types of `Salon.UI` and the namespaces under it | `WorldView`, `WorldNode` |
| other | `Salon.Engine`: `RepositoryReader`, `CommitAnswers` | Strings, byte arrays and collections whose holder is not settled |

The data types are in `Salon.Core`, except `LandedPiece`, `SpecialistObservation`, `ObservedSpecialist` and `Heard`, which are in `Salon.Engine`.

`TaskListing` holds state only while a look is open, and counts under tasks. Its `WholeFolders` outlives the look.

`SpendingLimit` in `Salon.Engine` is made by several holders. Count each one, with what it remembers, under the capability of the type that holds it.

Three feeds in `Salon.Host` hold state of more than one capability. Divide each by what a field holds:

| Feed | What it holds | Capability |
|---|---|---|
| `FolderTaskFeed` | `RepositoryTasks` and `Followed`, with their `TaskEvent` lists | tasks |
| `FolderTaskFeed` | `RepositoryPlans` and its `Read`, with their `PlanState`, `PlanDocument` and the `TaskView`s of plan tasks | plans |
| `FolderTaskFeed` | `Watched` and `Snapshot` | by what each member holds, as above; `RepositoryView` is page |
| `DeskFeed` | The conversation states of the Desk, plan owners and Specialists; `HeardConversations`, which only the first build has | conversations |
| `DeskFeed` | `SpecialistReading` and `SpecialistPicture` | Specialists |
| `DeskFeed` | `WorldView`, its `History` of commits, and the types of `Salon.UI`, such as `BoardDetail` and `EscalationWidget`; each board's `BoardReading`, with its `StandingPost`s, their `BoardPost`s, its `BoardReceipts` and their `BoardTurn`s; `DeskFeed.Receipted`, which indexes those turns | page |
| `PlanRunner` | `PlanScheduler`, `PlanStates`, `OwnerNews`, `PauseChecks` | plans |
| `PlanRunner` | `RetryWaits`, `LimitResets` | tasks |
| `PlanRunner` | `SpecialistTurnDue` | Specialists |
| `PlanRunner` | `ProposalWaits`, `ForkNews`, `DraftClosings`, `ForkHolds` | conversations |

The same data type can be held by two capabilities. `TaskEvent`, for one, is also the type of conversation events. The nearest listed holder on the path to a root decides, not the type.

Strings, byte arrays and collections belong to no capability by their type. Count them under whatever holds them, found by following their paths to a root, and under "other" where that does not settle it. An object that a listed type holds, and that is not listed itself, counts the same way.

Count live bytes once. Each object's own size goes under one capability, so that the capabilities add up to the whole. Do not add retained sizes: they include what others hold too. Where two capabilities hold one object, pick one and say so in "What holds them".

An allocation counts under the capability of the nearest listed type on its stack, and under "other" where there is none. Where that type is one of the three feeds, count the allocation by what the method fills, following the feed table, and under "other" where that is not clear.

The two builds keep conversation states in different places:

- The reading before the install is of the build then running. There `HeardConversations` keeps conversation states.
- The readings ten minutes after start and after some hours are of the build this plan lands. There the static class `ConversationLogs`, in `src/Salon.Engine/ConversationLogs.cs`, keeps them, and `HeardConversations` is gone. In a heap dump each state is in a `Heard`, held by the private nested types `ConversationLogs.Followed` and `ConversationLogs.Kept`.

## Readings

### Before the install

| Figure | Value |
|---|---|
| Date | |
| Build's commit | |
| Version | |
| Time since start | |
| Allocation rate, MiB per second | |
| Generation 2 size, MiB | |
| Large object heap size, MiB | |
| Committed size, MiB | |
| Private memory, private working set, MiB | |
| Private memory, private bytes, MiB | |

Live heap by type, largest first:

| Type | Live MiB | What holds it |
|---|---:|---|
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |

Live heap by capability:

| Capability | Live MiB | Largest types | What holds them | What allocates |
|---|---:|---|---|---|
| tasks | | | | |
| plans | | | | |
| conversations | | | | |
| Specialists | | | | |
| page | | | | |
| other | | | | |
| Whole live heap | | | | |

### Ten minutes after start

| Figure | Value |
|---|---|
| Date | |
| Build's commit | |
| Version | |
| Time since start | |
| Allocation rate, MiB per second | |
| Generation 2 size, MiB | |
| Large object heap size, MiB | |
| Committed size, MiB | |
| Private memory, private working set, MiB | |
| Private memory, private bytes, MiB | |

Live heap by type, largest first:

| Type | Live MiB | What holds it |
|---|---:|---|
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |

Live heap by capability:

| Capability | Live MiB | Largest types | What holds them | What allocates |
|---|---:|---|---|---|
| tasks | | | | |
| plans | | | | |
| conversations | | | | |
| Specialists | | | | |
| page | | | | |
| other | | | | |
| Whole live heap | | | | |

### After some hours of ordinary use

| Figure | Value |
|---|---|
| Date | |
| Build's commit | |
| Version | |
| Time since start | |
| Allocation rate, MiB per second | |
| Generation 2 size, MiB | |
| Large object heap size, MiB | |
| Committed size, MiB | |
| Private memory, private working set, MiB | |
| Private memory, private bytes, MiB | |

Live heap by type, largest first:

| Type | Live MiB | What holds it |
|---|---:|---|
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |
| | | |

Live heap by capability:

| Capability | Live MiB | Largest types | What holds them | What allocates |
|---|---:|---|---|---|
| tasks | | | | |
| plans | | | | |
| conversations | | | | |
| Specialists | | | | |
| page | | | | |
| other | | | | |
| Whole live heap | | | | |

## What the readings show

| | |
|---|---|
| Largest holder | |
| Largest allocator | |
| What the person chose | |
