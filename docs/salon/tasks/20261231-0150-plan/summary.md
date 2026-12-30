---
task: 20261231-0150-plan
address: SAL-TK-1175
workflow: plan
stopped: gate
started: 2026-12-30T14:50:48Z
ended: 2026-12-30T15:51:46Z
branch: sal/tk-1175
base: ed8e9699d8f8aed3ea35ab70fe9e22754c0a79ca
tokens: 1058483
by-model: claude-opus-5-6=278210, claude-sonnet-5-6=502063
budget: 0
---

# Task 20261231-0150-plan

## Task

> Aim: lower the memory that salon's long-lived server, its task workers and its conversation turns take, by removing repeated work and needless copies. Measure the server before changing it. This is no restructuring and no new cache layer.
>
> What is known
> - `docs/salon/manual/worker-memory-baseline.md` (2026-12-28): the server held 888 MiB private, with a managed heap of 498 MiB taken without a forced collection. It was never profiled. Six workers held 965 MiB together. In the two workers sampled, live objects were 9 and 15 MiB, so most of their heap was garbage.
> - `docs/salon/tasks/20261227-1606-reviewed/summary.md` (SAL-TK-1017): after a full collection, a process holding a fresh `FolderTaskFeed` over a made-up repository of 1,000 tasks had a managed heap of 33.5 MiB. `FolderTaskFeed` already lets go of ended tasks' events. This suggests, and does not prove, that most of the real server's heap is short-lived garbage and not state it keeps.
> - `docs/salon/manual/plugins/design.md`: the server allocated about 361 MiB a second on 27 December, before SAL-TK-1051. No later figure is recorded.
>
> What was found by reading the code (not run)
> 1. `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `_written` keeps every text block of the agent for the whole step. Only `Verdict` reads it, and it keeps only the last `WrittenTail` characters. Steps that give no verdict keep it for nothing. `Assistant` also decodes each text block up to three times. The baseline measured the mend on a made-up stream of 200 messages of 64 KiB: 73.2 to 39.0 MiB private. It was never landed.
> 2. `src/Salon.Engine/ConversationHost.cs`, `Append`: for each event of a turn (text, tool call, usage) it calls `EventStore.ReadAll` and then `EventStore.HighestSkippedSeq`. Each reads the whole log as one string and splits it into lines. The cost of an event therefore grows with the life of the conversation, and Desk, owner and Specialist conversations are long-lived. This runs in the turn's own process.
> 3. `src/Salon.Engine/HeardConversations.cs`: when a log's stamp moves, the whole conversation is read and folded again, so in the server every append can cost a full read at the next look. Other readers call `ConversationHost.Read` directly.
> 4. `EventStore.Append` makes a JSON string, a copy with the newline and then a byte array. The baseline's direct UTF-8 write cut allocations from 227.6 to 153.7 MiB with little change in private memory.
>
> Wanted, in this order
> A. Land the measured worker mend: decode each block once, and keep text only for steps that give a verdict. Use a bounded buffer only if it gives exactly the same last characters after joining and trimming, with trailing whitespace, block boundaries and subagents' text tested. The verdict's text must not change.
> B. Make appending to a conversation, and following one, read only what was added since the last read. The rules that must hold: another process may append between two events; numbers stay unique and above skipped passable lines; a last line cut short or without its newline is treated as now; a replaced or shortened log is read again from its start. Prefer one incremental reader beside `EventStore.ReadFrom` over separate caches in each caller.
> C. A step done by the person: measure the installed server after A and B are installed, ten minutes after start and again after some hours of ordinary use. Take allocation rate, generation 2 size, large object heap size, committed size and private memory, then the live heap by type and by what holds it. Give exact commands. The step must provide a place to record the figures in the repository, because the readings of SAL-PL-67f were lost to later steps. Heap dumps stay out of the repository, since they can hold private text.
> D. A choice for the person after C: stop, or take up what the profile names as the largest holder or allocator. Plan no server change beyond B before then.
>
> Leave out unless the planner finds it is cheap and safe: the direct UTF-8 write. It needs a check that an older build reads the same records and that recovery after an interrupted write still works.
>
> Keep as decided: server garbage collection (choice SAL-PL-67g).
>
> Report the figures of C by the capability that owns the state or the reads (tasks, plans, conversations, Specialists, page), so that the plugins design can use them. Do not wait for that design, and build no plugin contract here.
>
> Check for overlap: SAL-PL-83 names `ConversationHost.cs`, `EventStore.cs` or `ClaudeStream.cs` in its document, and SAL-PL-85 does too. Order the steps against them where they touch the same members.
>
> Done when
> - A step with no verdict keeps none of the agent's text, and verdict results are the same as before, by test.
> - A test that counts bytes or lines read, never time, shows that appending one event to a conversation costs the same with a short log and a very long one, and that following a conversation after one append reads only the new part.
> - Tests hold each rule in B, including two writers.
> - The server's figures are written in the repository beside the baseline, with the build they were taken on, and the person has decided D.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: critic

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan for `SAL-TK-1175` as `SAL-PL-115`, in `docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md`. No code changed.  **The steps**  \| Step \| What it does \| \|---\|---\| \| a \| Workers decode each text block once, and keep text only for a verdict, in a buffer that gives the same last 8,000 characters as today. \| \| b \| One reader, shared by the whole process, reads only what was added to a conversation log. \| \| c \| Removes the four separate copies of conversation states. \| \| d \| Adds `docs/salon/manual/server-memory.md`, with the commands and empty tables for the figures. \| \| e \| Gate: a to d land. \| \| f–g \| You measure the installed server, and the figures are read at a gate. \| \| h, j \| You choose to stop, or take up the largest holder or allocator, then act on that choice. \|  **Choices I made that you might want to change**  - **One shared reader:** it sits behind `ConversationHost.Read`, so existing callers follow logs without being edited. The server may then keep some conversation states it lets go of today. - **Direct UTF-8 write:** left out. The baseline shows it cuts allocations but hardly changes private memory. - **Extra measurements:** step f also reads the server before the new build is installed, and records an allocation trace so the largest allocator can be named. - **Spending counts:** they still re-read a changed log whole, because they need the events and the reader keeps only the state.  **Not verified**  - I did not run the measurement commands. The counter names and trace profile come from my knowledge of the tools, so step f is where they get checked. - I did not run `salon plan check` on the document; the next step does that. - I did not measure how much memory the extra kept states take. Step f's figures will show it under conversations. | 290627 | 51486ee2 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan for `SAL-TK-1175` as `SAL-PL-115`, in `docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md`. No code changed.  **The steps**  \| Step \| What it does \| \|---\|---\| \| a \| Workers decode each text block once, and keep text only for a verdict, in a buffer that gives the same last 8,000 characters as today. \| \| b \| One reader, shared by the whole process, reads only what was added to a conversation log. \| \| c \| Removes the four separate copies of conversation states. \| \| d \| Adds `docs/salon/manual/server-memory.md`, with the commands and empty tables for the figures. \| \| e \| Gate: a to d land. \| \| f–g \| You measure the installed server, and the figures are read at a gate. \| \| h, j \| You choose to stop, or take up the largest holder or allocator, then act on that choice. \|  **This attempt**  The plan check refused the first version because steps a to d list files or folders that open steps of other plans also list. Each of the four steps now has a `Same file:` note saying why the files can be shared, rather than waiting on those plans. Most of the shared entries are whole folders such as `tests/**`, and waiting would hold the memory work behind long plans.  **Choices I made that you might want to change**  - **One shared reader:** it sits behind `ConversationHost.Read`, so existing callers follow logs without being edited. The server may then keep some conversation states it lets go of today. - **Direct UTF-8 write:** left out. The baseline shows it cuts allocations but hardly changes private memory. - **Extra measurements:** step f also reads the server before the new build is installed, and records an allocation trace so the largest allocator can be named. - **Spending counts:** they still re-read a changed log whole, because they need the events and the reader keeps only the state.  **Not verified**  - **Plan check:** I couldn't run it; the next step does. The last check output was cut in the middle, so I only saw some of what it refused. - **Steps added to running plans:** the check named `SAL-PL-109f` on `OwnerNews.cs`, which isn't in that plan's document here. My `Same file:` notes are based on the plan documents only, so look at that step against `SAL-PL-115c` before approving. - **Measurement commands:** I haven't run them. The counter names and trace profile come from my knowledge of the tools, so step f is where they get checked. - **Extra memory held:** I haven't measured what the extra kept conversation states take. Step f's figures will show it under conversations. | 133799 | 4d7e9ead |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-115c leaves a server.md passage false   `docs/salon/manual/server.md`, in the item "A plan round's reads" (about lines 1551 to 1554), says of what tells the repository's owners, which is `OwnerNews`: "What tells them also keeps each Specialist's conversation, to say once what became of its requests, until that conversation's log moves in the same way, whoever wrote to it." That describes the `HeardConversations` field `_heard` of `src/Salon.Engine/OwnerNews.cs`, which keeps a state until the log's length or last write time moves and then folds the whole log again.      `SAL-PL-115b` makes a moved log cost only its added part. `SAL-PL-115c` removes `HeardConversations`, so `OwnerNews` keeps no conversation and the process's one reader does. The passage is then wrong on both points. `SAL-PL-115b` names only the other passage, "Each Specialist's conversation is read at every refresh" (about line 1651). `SAL-PL-115c` names no document, and its `Files:` item leaves out `server.md`.      Mend: have `SAL-PL-115c` say that it updates this passage of "A plan round's reads", and add `docs/salon/manual/server.md` to its `Files:` item, with its `Same file:` item covering that file. `SAL-PL-115c` already comes after `SAL-PL-115b`, so the two steps may both change `server.md`. - to fix: SAL-PL-115f names a gate without its address   The text of `SAL-PL-115f` says "The person then installs the build that holds this plan's first gate with `salon install`". That names another step by description and not by its full address. Write `SAL-PL-115e`, for example: "The person then installs, with `salon install`, a build that holds what `SAL-PL-115e` landed, and restarts the server." - unverified: The measurement commands were not run   No tool here can run the commands under "The commands for the measurement". By reading, `serve.owner` is in `%LOCALAPPDATA%\salon` and holds `processId` and `version` in camel case, so the lines that find the server match `src/Salon.Cli/ServerLock.cs` and `SalonHome.cs`. The person is to run the block once against the server at the start of `SAL-PL-115f`. Expect `counters.csv` to hold `dotnet.gc.heap.total_allocated`, `dotnet.gc.last_collection.heap.size` for `gen2` and `loh`, and `dotnet.gc.last_collection.memory.committed_size`, and expect the trace, the heap dump and `heap-by-type.txt` to be written. - unverified: SAL-PL-109f is not in this checkout   The author says that the plan check named `SAL-PL-109f` on `src/Salon.Engine/OwnerNews.cs`. The document of `SAL-PL-109` here ends its open steps before a step `f`, so whether that step meets `SAL-PL-115c` in `OwnerNews.cs` could not be read. Before approving, the person is to open `SAL-PL-109f` on the page and see that it does not change how `OwnerNews` reads or keeps conversations. If it does, `SAL-PL-115c` needs a wait on it. | 329332 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I wrote the plan for `SAL-TK-1175` as `SAL-PL-115`, in `docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md`. No code changed.  **The steps**  \| Step \| What it does \| \|---\|---\| \| `SAL-PL-115a` \| Workers decode each text block once. They keep text only for a verdict, in a bounded buffer that gives the same last 8,000 characters as today. \| \| `SAL-PL-115b` \| One reader, shared by the whole process, reads only what was added to a conversation log. \| \| `SAL-PL-115c` \| Removes the four separate copies of conversation states. \| \| `SAL-PL-115d` \| Adds `docs/salon/manual/server-memory.md`, with the commands and empty tables for the figures. \| \| `SAL-PL-115e` \| Gate: steps a to d land. \| \| `SAL-PL-115f`, `115g` \| The person measures the installed server, and reads the figures at a gate. \| \| `SAL-PL-115h`, `115j` \| The person chooses to stop, or to take up the largest holder or allocator, then acts on that choice. \|  **The review's two points, both mended** - `SAL-PL-115c` now updates the "A plan round's reads" passage of `server.md`, which its change would have made false. `server.md` is in its `Files:` list, and its `Same file:` note covers it. - `SAL-PL-115f` now names the gate it installs as `SAL-PL-115e`.  **Choices I made that you might want to change** - **One shared reader:** it sits behind `ConversationHost.Read`, so existing callers follow logs without being edited. The server may then keep some conversation states it lets go of today. - **Direct UTF-8 write:** left out. The baseline shows it cuts allocations but hardly changes private memory. - **Extra measurements:** `SAL-PL-115f` also reads the server before the new build is installed, and records an allocation trace so the largest allocator can be named. - **Spending counts:** they still re-read a changed log whole, because they need the events and the reader keeps only the state. - **Other open plans:** some of their open steps list the same files or folders. The steps here say why they can share them instead of waiting.  **Not verified** - **`SAL-PL-109f`:** an earlier plan check named it on `OwnerNews.cs`, but the `SAL-PL-109` document here has no step f. Before approving, open it on the page and see whether it changes how `OwnerNews` reads or keeps conversations. If it does, `SAL-PL-115c` needs to wait on it. - **Measurement commands:** I haven't run them. The counter names and trace profile come from my knowledge of the tools, so `SAL-PL-115f` is where they get checked. - **Plan check:** I couldn't run it on these edits; the workflow's `check` step does. - **Extra memory held:** nothing has measured what the extra kept conversation states take. The figures from `SAL-PL-115f` will show it under conversations. | 77637 | fd15ea7a |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Commands of SAL-PL-115f are still not run   No tool here can run the block under "The commands for the measurement". By reading, `serve.owner` holds the process id and version that the first lines use (`src/Salon.Cli/ServerLock.cs`). At the first reading of `SAL-PL-115f`, the person is to run the block against the server as it stands. Expect `counters.csv` to hold `dotnet.gc.heap.total_allocated`, `dotnet.gc.last_collection.heap.size` for `gen2` and `loh`, and `dotnet.gc.last_collection.memory.committed_size`. Expect `allocations.nettrace`, `heap.gcdump` and `heap-by-type.txt` to be written. Where a name differs, the page `docs/salon/manual/server-memory.md` is to record the right one, as the plan's "Open" says. - unverified: SAL-PL-109f cannot be read in this checkout   The author reports that an earlier plan check named `SAL-PL-109f` on `src/Salon.Engine/OwnerNews.cs`. The document of SAL-PL-109 here has steps a to e only, so whether that step meets `SAL-PL-115c` could not be read. Before approving, the person is to open `SAL-PL-109f` on the page. Expect it not to change how `OwnerNews` reads or keeps conversations. If it does, `SAL-PL-115c` needs `SAL-PL-109f` in its braces. | 227088 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_board` 1, `list_files` 4, `read_file` 35, `search_files` 63, `plan_note` 1
- plan attempt 2: `list_files` 2, `read_file` 9, `search_files` 21, `plan_note` 1
- review attempt 1: `read_file` 18, `search_files` 22
- plan attempt 3: `list_files` 3, `search_files` 13, `read_file` 6, `read_board` 1, `plan_note` 1
- review attempt 2: `read_file` 12, `search_files` 18

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- waited: 46 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Commands of SAL-PL-115f are still not run   No tool here can run the block under "The commands for the measurement". By reading, `serve.owner` holds the process id and version that the first lines use (`src/Salon.Cli/ServerLock.cs`). At the first reading of `SAL-PL-115f`, the person is to run the block against the server as it stands. Expect `counters.csv` to hold `dotnet.gc.heap.total_allocated`, `dotnet.gc.last_collection.heap.size` for `gen2` and `loh`, and `dotnet.gc.last_collection.memory.committed_size`. Expect `allocations.nettrace`, `heap.gcdump` and `heap-by-type.txt` to be written. Where a name differs, the page `docs/salon/manual/server-memory.md` is to record the right one, as the plan's "Open" says. - unverified: SAL-PL-109f cannot be read in this checkout   The author reports that an earlier plan check named `SAL-PL-109f` on `src/Salon.Engine/OwnerNews.cs`. The document of SAL-PL-109 here has steps a to e only, so whether that step meets `SAL-PL-115c` could not be read. Before approving, the person is to open `SAL-PL-109f` on the page. Expect it not to change how `OwnerNews` reads or keeps conversations. If it does, `SAL-PL-115c` needs `SAL-PL-109f` in its braces."

## Files reported changed

- `docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md`
