# Task worker memory baseline

On 2026-12-28, six running task processes used **965 MiB of private RAM** between them.
In a separate experiment, a worker that received 12.5 MiB of text used **73 MiB**.
Keeping a copy of the text only for steps that give a verdict brought that down to
**39 MiB**. The experiment explains one way memory grows. How much it saves over a
whole task is still open.

The experiments ran in separate builds. They changed neither the installed workers
nor the server. All figures below are in MiB unless stated otherwise.

## Running processes

Windows' private working set counts pages in RAM exclusive to that process. It leaves
out shared pages. The figures exclude the programs the providers started, git and
checks. The machine ran two installed builds, `a4ffb85c4796` and `bc7a1798d5e3`.

| Process | Count | Private RAM |
|---|---:|---:|
| Launcher | 1 | 4 |
| Server | 1 | 888 |
| Task workers | 6 | 965 |
| Decision worker | 1 | 205 |
| Total | 9 | 2,062 |

The six workers ranged from 104 to 241 MiB, averaging 161 MiB. Their ages and work
differed. No separate process driving a plan was measured.

### What survived a collection

`dotnet-counters` sampled two of those workers. GC commitment is memory the runtime
has committed for its heaps. Heap size before collection can include objects no
longer needed. Neither figure should be added to private RAM.

| Measure | Worker A | Worker B |
|---|---:|---:|
| Private RAM in the earlier sample | 241 | 104 |
| GC commitment before collection | 226.1 | 84.8 |
| Managed heap before collection | 152.3 | 29.3 |
| Live objects in the heap snapshot | 8.8 | 15.0 |
| Private RAM in a later sample | 78.7 | 55.1 |

`dotnet-gcdump collect` forces a full collection and can pause the worker. Both
workers continued to run between samples. The fall in private RAM cannot all be
attributed to the collection. The tool also warned that .NET 10 could drop events
when recording a large heap. Treat snapshot sizes as estimates.

The server had 834 MiB committed to its GC heaps and a managed heap of 498 MiB
in a separate sample. No collection was forced on the server.

## Comparing workers

The benchmark used a Windows Release build of `97f046cf7095` targeting .NET 10.
Each run started a fresh repository and a fresh `salon task docs --wait` process.
The write step used a real git worktree, MCP server and Claude Code adapter.
`--claude-path` selected a local stand-in. It read the prompt, wrote one assistant
text block per line of JSON and waited. Each block held the stated number of ASCII
characters. No model ran.

For each case, wait until the task log has all the output, wait another two seconds
and read `WorkingSetPrivate` for the worker's process id. A startup hook sampled
the managed heap, cumulative allocations and collection counts every 250 ms.
Use the last sample before stopping the worker. Take heap snapshots on separate
runs so the forced collection does not affect the comparison.

### Garbage collection

The first comparison changed `System.GC.Server` in the benchmark runtime configuration
and checked `GCSettings.IsServerGC` inside each worker. Each cell is the median private
RAM of three runs.

| Output while the step was open | Server GC | Workstation GC |
|---|---:|---:|
| 1 message of 1 KiB | 30.7 | 36.8 |
| 500 messages of 1 KiB | 39.4 | 44.7 |
| 200 messages of 64 KiB | 71.7 | 88.3 |

Server GC used less private RAM in all three cases. The first row measures a worker
waiting for more output early in a task. It gives no upper bound for an older worker.

### Keeping and recording output

The second comparison repeated the 200 large messages with server GC. It included
fresh runs of the unchanged build. Allocations count all managed bytes allocated
since startup, including those already reclaimed. Gen 2 counts full collections.

| Build | Private RAM | Managed heap | Allocations | Gen 2 |
|---|---:|---:|---:|---:|
| Unchanged | 73.2 | 40.9 | 257.2 | 33 |
| Decode once and keep text only for verdicts | 39.0 | 6.9 | 227.6 | 48 |
| Same adapter with `DOTNET_GCConserveMemory=9` | 41.3 | 12.7 | 210.3 | 34 |
| Same adapter with direct UTF-8 logging and ordinary GC settings | 39.1 | 7.3 | 153.7 | 28 |

Figures are medians of three runs. One private RAM reading was missing for the
unchanged build, so its figure uses the two valid readings. All 2,400 logged text
blocks matched the input. Some runs overlapped, so timings are unsuitable for
comparing speed.

In [ClaudeStream.cs](../../../src/Salon.Providers.ClaudeCode/ClaudeStream.cs),
`Assistant` decoded a text block up to three times and kept the agent's own text
in `_written`. Only `Verdict` read that list. The experimental adapter decoded each
block once, still emitted every text event and added the agent's own text to the
list only for a verdict.

In separate snapshots, the unchanged worker held 33.0 MiB of live objects, including
200 large strings totalling 25.0 MiB. The changed worker held 6.2 MiB and none of
those large strings. This was a writing step. Verification steps still kept their
full text in the experiment.

The adapter alone increased the number of full collections. The last experiment
also changed [EventStore.cs](../../../src/Salon.Engine/EventStore.cs) to serialise
each event straight to UTF-8 and write the newline separately. This avoided the JSON
string and its copy with a newline. It reduced allocations and full collections
with little further change in private RAM.

## What to check next

- Keep server GC for the next comparison. Replay a long task through several steps
  and sample private RAM during output and while waiting. Compare with the running
  workers above before estimating savings across concurrent tasks.
- For verification, check whether a bounded buffer can preserve the last 8,000
  characters after joining and trimming the agent's own text. Include trailing
  whitespace, block boundaries and text from subagents.
- Before changing the log writer, check that another build reads the same records
  and that recovery still works after an interrupted write, including a missing newline.
- Profile the server separately. The worker experiments say little about what the
  server keeps between page refreshes.
