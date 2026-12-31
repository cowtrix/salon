---
task: 20261231-1110-reviewed
address: SAL-TK-1195
workflow: reviewed
steps: SAL-PL-115d
stopped: reviewed
started: 2026-12-31T00:10:09Z
ended: 2026-12-31T00:16:00Z
branch: sal/tk-1195
base: 2bfc7589ad28021de97bc2021fc46e3553e88411
tokens: 464246
by-model: claude-opus-5-6=123086, claude-sonnet-5-6=218074
budget: 0
---

# Task 20261231-1110-reviewed

## Task

> Write a page that one person follows on their own machine to take three readings of the running server and write them down. The page changes no code. The tables stay empty: put in no figures, not even made-up examples.
>
> Start here
> - The plan's document, `docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md`: "The commands for the measurement" holds the commands and notes the page takes. "Decided" holds what the person asked of the measurement. "Open" says what nobody has tried.
> - `docs/salon/manual/worker-memory-baseline.md`: the nearest page, for its tone, its tables, and its wording on what the figures mean. "What survived a collection" says that a heap dump forces a full collection, can pause the process, and may drop events of a large heap on .NET 10, so its sizes are estimates. That holds for the server's dump too.
> - `docs/salon/README.md`: the table row for `manual/worker-memory-baseline.md`. Add the new row beside it in the same form.
>
> How to take a reading
> - Carry the commands over as the plan has them, in the same order. No agent has run them against the server. Say so on the page, and give a place to record any counter or profile name that turned out different.
> - `src/Salon.Cli/ServerLock.cs` writes `serve.owner`, with `processId`, `version` and `startedAt`. I have checked that the plan's commands read the names it writes.
> - Say in which unit each figure is to be written, so that the three readings can be compared.
> - Dumps and traces can hold private text. They go to a folder outside the repository and are never committed.
>
> Which types count under each capability
> - Namespaces alone do not tell capabilities apart. `Salon.Core`, `Salon.Engine` and `Salon.Host` are flat and hold types of every capability. Only `Salon.UI` and the namespaces under it belong to the page. So list types by name, and use a namespace only where it does settle it.
> - Read the code for the types, and name only those you have found there. These classes keep state between uses, or did when this brief was written, and are a start:
>   - tasks: `TaskListing`, `TaskArchive`, `TaskStates`, `LandedPieces`, `LandedWork`
>   - plans: `PlanStates`, `PlanTasks`, `PlanScheduler`, `PlanHolds`, `PlanActivityReading`
>   - conversations: `ConversationState`, `HeardConversations`
>   - Specialists: `SpecialistObservations`, `SpecialistPictures`, `SampleDraws`
>   - feeds in `src/Salon.Host/`: `FolderTaskFeed`, `DeskFeed`, `PlanRunner`. Each holds state of more than one capability, so say how it is divided.
> - Strings, byte arrays and collections belong to no capability by their type. Say that they count under whatever holds them, found by following paths to a root, and under "other" where that is not settled. Say that live bytes are counted once, so that the capabilities add up to the whole.
> - Two builds are measured. In the build that runs before the install, `HeardConversations` keeps conversation states. In the build this plan lands, a reader in `src/Salon.Engine/ConversationLogs.cs` keeps them, and `HeardConversations` is gone. Other steps of this plan do that work, and neither change may be on your branch yet. Name both on the page, each with the reading it applies to, and do not link to the new file.
>
> Readings
> - Give the three readings the same tables in the same order, so that they can be read side by side. Keep the heading "Readings" and the heading "How to take a reading" in exactly those words: two gates of the plan quote them.
> - The last part has empty places for the largest holder, the largest allocator and what the person chose. It says nothing of which choice is better.
>
> The step's line, as the user approved it: **A place for the server's figures.** A new page `docs/salon/manual/server-memory.md`, listed in the table of `docs/salon/README.md` beside `manual/worker-memory-baseline.md`, holds under "How to take a reading" the commands and notes of "The commands for the measurement" of this plan. Under "Readings" the page holds empty tables for a reading before the install, one ten minutes after start and one after some hours of ordinary use. Each reading has places for the date, the build's commit and version, the time since start, the allocation rate, the generation 2 size, the large object heap size, the committed size, private memory, and the live heap by type and by what holds it. Each reading also has a table by capability: tasks, plans, conversations, Specialists, page and other, with live bytes, the largest types, what holds them and what allocates. The page says which types and namespaces count under each capability, as the code names them. The page ends with places for the largest holder, the largest allocator and what the person chose. The page says that dumps and traces stay out of the repository.
>
> This is step SAL-PL-115d of the plan in docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I wrote `docs/salon/manual/server-memory.md`, added its row to the table in `docs/salon/README.md`, and ticked `SAL-PL-115d`. No code changed. I ran no build or tests, since this is documentation only; the check step runs them.  **What the page holds:** - **How to take a reading:** the plan's commands in the same order, its notes, a unit for each figure, and a table for counter or profile names that turn out different. - **Which types count under each capability:** types listed by name, how `FolderTaskFeed`, `DeskFeed` and `PlanRunner` are divided, and where `HeardConversations` and the `ConversationLogs.cs` reader apply. - **Readings:** three identical sets of empty tables, then empty places for the largest holder, the largest allocator and your choice.  **Two places where the code differs from your list of classes:** - `PlanHolds.cs` has no `PlanHolds` class, so the page names `KeptMerges`, which is in that file. - `PlanTasks` keeps no state, so the page names `UnfinishedTasks` from the same file.  **Not verified:** - **Commands:** no agent has run them against the server, so the counter, profile and PerfView view names are still the plan's. I also don't know whether the allocation-rate rows in `counters.csv` are per interval or a running total, so the page says how to average either. - **Capability lists:** they come from reading the code, not from a heap dump. Some placements are my judgement, such as `ForkHolds` under conversations, `FrictionMemory` under tasks and `BuildWork` under plans. So is the rule that an allocation counts under the nearest listed type on its stack. - **The new reader:** `ConversationLogs.cs` isn't on this branch, so the page gives its file but no type name. | 218074 | fe8e2797 |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Measurement commands never run on the server   The command block in `docs/salon/manual/server-memory.md` matches the plan's block line for line, and `processId` and `version` are names `ServerLock.Announce` writes. No tool here can run the commands. In `SAL-PL-115f` the person runs the block in PowerShell. Expected: `counters.csv`, `allocations.nettrace`, `heap.gcdump` and `heap-by-type.txt` in `%TEMP%\salon-memory\<time>`, and `counters.csv` holding `dotnet.gc.heap.total_allocated`, `dotnet.gc.last_collection.heap.size` for `gen2` and `loh`, and `dotnet.gc.last_collection.memory.committed_size`. The PerfView view name is also untested. A name that differs goes in the table "Names that turned out different". - unverified: The second build's conversation reader is unnamed   `src/Salon.Engine/ConversationLogs.cs` is not on this branch, so the page names the reader by its file and gives no type name. Once `SAL-PL-115b` has landed, check which type in that file keeps the states: that is the name the person will see in the heap dump of the second and third readings. - follow-up: Allocation rule leaves the three feeds undecided   The page says an allocation counts under "the nearest listed type on its stack". Where that type is `DeskFeed`, `FolderTaskFeed` or `PlanRunner` itself, no single capability follows, because the feed table divides them by what a field holds and a stack shows methods. One sentence would settle it, for example: count such an allocation by the field the method fills, and under "other" where that is not clear. - follow-up: `TaskListing` itself is not on the tasks row   The brief named `TaskListing`, and the page lists only `TaskListing.WholeFolders`. That is right for state kept between uses: `TaskListing` clears itself when a look closes. A dump or trace taken during a look can still show `TaskListing` with its shared `TaskRecord`s, and the page does not say where it counts. Adding it to the tasks row, as held only during a look, would cover that. The author's result does not mention this difference from the brief. | 246172 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 36, `list_files` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 14, `search_files` 22, `list_files` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- refused: review attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- review finding: review attempt 1: passed with findings: "- unverified: Measurement commands never run on the server   The command block in `docs/salon/manual/server-memory.md` matches the plan's block line for line, and `processId` and `version` are names `ServerLock.Announce` writes. No tool here can run the commands. In `SAL-PL-115f` the person runs the block in PowerShell. Expected: `counters.csv`, `allocations.nettrace`, `heap.gcdump` and `heap-by-type.txt` in `%TEMP%\salon-memory\<time>`, and `counters.csv` holding `dotnet.gc.heap.total_allocated`, `dotnet.gc.last_collection.heap.size` for `gen2` and `loh`, and `dotnet.gc.last_collection.memory.committed_size`. The PerfView view name is also untested. A name that differs goes in the table "Names that turned out different". - unverified: The second build's conversation reader is unnamed   `src/Salon.Engine/ConversationLogs.cs` is not on this branch, so the page names the reader by its file and gives no type name. Once `SAL-PL-115b` has landed, check which type in that file keeps the states: that is the name the person will see in the heap dump of the second and third readings. - follow-up: Allocation rule leaves the three feeds undecided   The page says an allocation counts under "the nearest listed type on its stack". Where that type is `DeskFeed`, `FolderTaskFeed` or `PlanRunner` itself, no single capability follows, because the feed table divides them by what a field holds and a stack shows methods. One sentence would settle it, for example: count such an allocation by the field the method fills, and under "other" where that is not clear. - follow-up: `TaskListing` itself is not on the tasks row   The brief named `TaskListing`, and the page lists only `TaskListing.WholeFolders`. That is right for state kept between uses: `TaskListing` clears itself when a look closes. A dump or trace taken during a look can still show `TaskListing` with its shared `TaskRecord`s, and the page does not say where it counts. Adding it to the tasks row, as held only during a look, would cover that. The author's result does not mention this difference from the brief."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/manual/server-memory.md`
