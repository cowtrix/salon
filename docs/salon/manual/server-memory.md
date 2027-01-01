# Server memory

This page is for three readings of the running `salon` server on your own machine: one before the install, one ten minutes after start and one after some hours of ordinary use. The first was not taken. The plan they belong to is [SAL-PL-115](../plans/SAL-PL-115-less-memory-conversations-and-workers.md).

The commands below were run against the server on 2027-01-01. Where a counter or profile name turns out different, write it under "Names that turned out different".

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
| `dotnet.gc.heap.total_allocated` | The same. Its rows hold the bytes of each second |
| `dotnet.gc.last_collection.heap.size`, for `gen2` and `loh` | The same |
| `dotnet.gc.last_collection.memory.committed_size` | The same |
| `gc-verbose` | The same |
| "GC Heap Alloc Ignore Free (Coarse Sampling) Stacks" | Not opened: PerfView was not used. See "How these readings were worked out" |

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

Not taken. The server that ran until the install of 2027-01-01 was of `f0503a0b08b6`, which already held what `SAL-PL-115e` landed. No reading here shows what that plan saved.

### Ten minutes after start

| Figure | Value |
|---|---|
| Date | 2027-01-01 22:01 |
| Build's commit | `abe6f0bb01f9` |
| Version | `abe6f0bb01f9` |
| Time since start | 0 h 10 min |
| Allocation rate, MiB per second | 68.9 |
| Generation 2 size, MiB | 430.9 |
| Large object heap size, MiB | 364.7 |
| Committed size, MiB | 859.6 |
| Private memory, private working set, MiB | 703.6 |
| Private memory, private bytes, MiB | 970.7 |

Live heap by type, largest first:

| Type | Live MiB | What holds it |
|---|---:|---|
| `String` | 484.8 | `TaskStates` 393.6; `Heard` 17.5; `RepositoryPlans` 13.9; `KeptAnswers` 12.2 |
| `Byte[]` | 5.2 | Array pools, mostly |
| `WorldNode` | 4.3 | `DeskFeed` |
| `List<String>` | 4.2 | `FolderTaskFeed` 2.5; `TaskStates` 1.1 |
| `String[]` | 3.5 | `TaskStates` 1.7; `FolderTaskFeed` 0.9 |
| `TaskState` | 3.4 | `TaskStates` |
| Immutable dictionary nodes of `String` to `Int64` | 2.4 | `TaskStates` 2.1; `Heard` 0.2 |
| `AttemptView` | 2.1 | `FolderTaskFeed` |
| Immutable dictionary nodes of `String` to `String` | 1.9 | `TaskStates` 1.8; `Heard` 0.1 |
| `CheckResult` | 1.7 | `TaskStates` 1.1; `FolderTaskFeed` 0.6 |

Live heap by capability:

| Capability | Live MiB | Largest types | What holds them | What allocates |
|---|---:|---|---|---|
| tasks | 446.4 | `String` 405.9; `List<String>` 3.5; `TaskState` 3.4 | `TaskStates` 418.5; `FolderTaskFeed` 25.3; `RepositoryTasks` 1.9 | 6.6%: `TaskListing.Take`, `TaskArchive.Files` |
| plans | 30.8 | `String` 25.6; `String[]` 0.6 | `RepositoryPlans` 16.9; `PlanStates` 11.8; `OwnerNews` 0.9 | 53.5%: `OwnerNews.Ended` 17.4%; `RepositoryPlans.Refresh` 9.9%; `PlanScheduler.Wanted` 5.8% |
| conversations | 33.7 | `String` 29.6; `Line` 1.1 | `Heard` 20.0; `DeskFeed` 13.7 | 5.5%: `ProposalWaits.OfPlan` 4.5% |
| Specialists | 3.8 | `String` 3.3 | `SpecialistPictures` 3.2; `SpecialistObservations` 0.6 | 5.1%: `SpecialistPictures.Read` 3.7% |
| page | 13.5 | `String` 5.3; `WorldNode` 4.3 | `DeskFeed` 12.6; `Salon.UI` 0.9 | 7.7%: `DeskFeed.Signature`, `DeskFeed.Entry` |
| other | 32.4 | `String` 15.1; `Byte[]` 5.2 | `KeptAnswers` 12.4; the rest has no listed holder, such as array pools and JSON metadata | 21.7%: `FolderTaskFeed.ReadPauses` 15.1%; `DeskFeed.ReadOwnerNote` 5.5% |
| Whole live heap | 560.6 |  |  |  |

### After some hours of ordinary use

This reading is of the earlier build, `f0503a0b08b6`, taken before the install. So it differs from the one above by build as well as by time.

| Figure | Value |
|---|---|
| Date | 2027-01-01 20:45 |
| Build's commit | `f0503a0b08b6` |
| Version | `f0503a0b08b6` |
| Time since start | 18 h 25 min |
| Allocation rate, MiB per second | 120.5 |
| Generation 2 size, MiB | 558.8 |
| Large object heap size, MiB | 393.8 |
| Committed size, MiB | 1,458.4 |
| Private memory, private working set, MiB | 1,215.7 |
| Private memory, private bytes, MiB | 1,628.0 |

Live heap by type, largest first:

| Type | Live MiB | What holds it |
|---|---:|---|
| `String` | 510.8 | `TaskStates` 395.8; `Heard` 28.0; `KeptAnswers` 20.1; `Salon.UI` 12.5 |
| `WorldNode` | 16.6 | `Salon.UI` 12.4; `DeskFeed` 4.2 |
| `Byte[]` | 10.0 | Array pools, mostly |
| `RenderTreeFrame[]` | 5.4 | `Salon.UI` 3.6 |
| `List<String>` | 4.2 | `FolderTaskFeed` 2.4; `TaskStates` 1.1 |
| `String[]` | 3.7 | `TaskStates` 1.7; `FolderTaskFeed` 0.9 |
| `TaskState` | 3.3 | `TaskStates` |
| `WorldLink` | 2.5 | `Salon.UI` 1.9; `DeskFeed` 0.6 |
| Immutable dictionary nodes of `String` to `Int64` | 2.4 | `TaskStates` 2.2; `Heard` 0.2 |
| `AttemptView` | 2.1 | `FolderTaskFeed` |

Live heap by capability:

| Capability | Live MiB | Largest types | What holds them | What allocates |
|---|---:|---|---|---|
| tasks | 452.4 | `String` 411.5; `List<String>` 3.5; `TaskState` 3.3 | `TaskStates` 420.7; `FolderTaskFeed` 24.9; `RepositoryTasks` 4.9 | 4.8%: `TaskListing.Take`, `TaskArchive.Files` |
| plans | 30.1 | `String` 25.0; `String[]` 0.7 | `RepositoryPlans` 14.3; `PlanStates` 11.8; `FolderTaskFeed` 1.3 | 35.6%: `OwnerNews.Ended` 12.0%; `RepositoryPlans.Refresh` 5.6%; `PlanActivityReading.Tell` 5.0% |
| conversations | 32.8 | `String` 28.8; `Line` 1.0 | `Heard` 31.9; `DeskFeed` 0.9 | 3.7%: `ProposalWaits.OfPlan` 3.1% |
| Specialists | 3.9 | `String` 3.3 | `SpecialistPictures` 3.2; `SpecialistObservations` 0.6 | 3.4%: `SpecialistPictures.Read` 2.5% |
| page | 52.2 | `String` 18.7; `WorldNode` 16.6; `RenderTreeFrame[]` 3.6 | `Salon.UI` 38.4; `DeskFeed` 13.8 | 37.6%: `DeskFeed.TaskOf` 15.6%; `TaskWorldFeed.World` 8.4%; `DeskFeed.RefreshBoards` 4.7% |
| other | 52.3 | `String` 23.5; `Byte[]` 9.9 | `KeptAnswers` 20.8; the rest has no listed holder, such as array pools and JSON metadata | 14.9%: `FolderTaskFeed.ReadPauses` 9.8%; `DeskFeed.ReadOwnerNote` 3.8% |
| Whole live heap | 623.8 |  |  |  |

### How these readings were worked out

A throwaway program read each `heap.gcdump` and `allocations.nettrace`, in place of PerfView.

- Each object counts once, under the nearest listed holder on its shortest path to a root. Another path may exist.
- `Heard` and `KeptAnswers` are counted as holders, though the table above lists the first as data and the second not at all.
- Types of several sizes, which the dump lists apart, are added together.
- The shares under "What allocates" are of sampled allocations over 30 seconds. An allocation counts under the nearest listed type on its stack. What `DeskFeed` allocates counts as page, except `ReadOwnerNote`.

## What the readings show

| | |
|---|---|
| Largest holder | `TaskStates`: 418.5 MiB of 560.6 ten minutes after start, 420.7 of 623.8 after 18 hours |
| Largest allocator | Plans: 53.5% and 35.6% of what was sampled, the most by `OwnerNews.Ended`. In the longer reading the page allocated slightly more, 37.6% |
| What the person chose | |

**The same task states are kept three times.** `RetryWaits`, `LimitResets` and `ForkHolds`, which `PlanRunner` holds for each repository, each make a `TaskStates` of their own. Each copy holds every task of `salon` (1,282) and `project-nova` (223) and takes 139.4 MiB. One shared copy would hold about 279 MiB less, half of the live heap ten minutes after start.

**Most of a copy is the output of checks.** `CheckResult` and what it holds take 86.2 MiB of each copy, about 259 MiB of the three.

**It is there from the start.** `TaskStates` holds as much after ten minutes as after 18 hours, so this memory grows with the number of tasks and not with the time the server runs.
