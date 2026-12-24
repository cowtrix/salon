---
task: 20261224-1701-reviewed
address: SAL-TK-810
workflow: reviewed
steps: SAL-PL-67h
stopped: reviewed
started: 2026-12-24T06:01:01Z
ended: 2026-12-24T06:05:47Z
branch: sal/tk-810
base: bcc5a1d7bd4032889fcf982c42ce06c80474d750
tokens: 89541
by-model: claude-opus-5-5=17231, claude-sonnet-5-5=55079
budget: 0
---

# Task 20261224-1701-reviewed

## Task

> You chose Server for SAL-PL-67g. So this step changes no project file. `src/Salon.Cli/Salon.Cli.csproj` stays as it is, and so does any other project file. Do not set `ServerGarbageCollection` or `ConcurrentGarbageCollection` anywhere.
>
> The one change is to the section "Sharing the machine" in `docs/salon/manual/architecture.md`. Add a short paragraph that says:
> - salon's server runs with the server garbage collector. The installed `salon.runtimeconfig.json` has `System.GC.Server` true, and that is kept on purpose.
> - the figures that decided it: the readings the person took in step SAL-PL-67f.
>
> Where the figures are:
> - The person took three readings of the installed server with `dotnet-counters`:
>   - ten minutes after start
>   - after at least eight hours
>   - ten minutes after a restart with `DOTNET_gcServer=0`
> - For each reading, the person's note gives the generation 2 size, the committed size and the working set. The note was given when step SAL-PL-67f was marked done, so it is in the plan's log, not in the plan's document: the step-done event of `f` in the log of plan SAL-PL-67, under `docs/salon/plan-runs/SAL-PL-67/` in the repository's main checkout. Look there first. Also look in the plan's summary, if the plan's commands that show a plan's log are within reach of your tools.
> - Quote the three readings as figures, in MB, with their times.
> - Say whether generation 2 grew by more than 100 MB over the eight hours. The plan treats more than that as a sign of a leak, which needs a plan of its own. Only state what the figures show. Do not start such a plan.
>
> If you cannot find the person's note, write no figures of your own and do not estimate. Stop and say plainly in your last message that the readings of SAL-PL-67f could not be read, with where you looked, so that the person can give them.
>
> Keep to the section's style: short sentences, and no new heading unless the section already uses sub-headings.
>
> Done when "Sharing the machine" names the server collector and gives the three readings that decided it, and no project file has changed.
>
> The step's line, as the user approved it: **Set the garbage collector chosen.** Where the choice `SAL-PL-67g` is Workstation, `src/Salon.Cli/Salon.Cli.csproj` sets `ServerGarbageCollection` to false, and the step checks that the built `salon.runtimeconfig.json` says so. Where the choice is Server, no project file changes. In both cases "Sharing the machine" in `docs/salon/manual/architecture.md` says which collector salon runs with, and the figures that decided it.
>
> This is step SAL-PL-67h of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-67g: **Which garbage collector does salon run with?** The readings of `SAL-PL-67f` say how much memory each takes.
>   Answer: option b, "Server"
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: The readings of SAL-PL-67f could not be read, so I wrote no figures. Please give the three readings: generation 2 size, committed size and working set, in MB. They are ten minutes after start, after at least eight hours, and ten minutes after a restart with DOTNET_gcServer=0. Where I looked: (1) `read_log SAL-PL-67`, whole and for step f. It lists checks, tasks and escalations up to 2026-12-24, and has no step-done event for f and no note. (2) `docs/salon/plan-runs/`. It has no SAL-PL-67 folder in this worktree, and no other file there mentions the readings. (3) The plan document: step f is ticked, but it holds no figures. (4) A search of docs/ for dotnet-counters and gcServer found only the plan's own instructions. For the step to go on, either the note must be readable in the plan's log, or the person must give the figures in the task's note. No project file was changed. | 31139 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I added a paragraph to "Sharing the machine" in `docs/salon/manual/architecture.md`. It says salon's server runs with the server garbage collector, and that `System.GC.Server` is true in the installed `salon.runtimeconfig.json` on purpose.  It gives the readings from your note on the two collectors on one build, each ten minutes after a start with no task running. They are means over a minute, in MB, as generation 2, committed and working set:  \| Collector \| Generation 2 \| Committed \| Working set \| Paused \| \|---\|---\|---\|---\|---\| \| Workstation (`DOTNET_gcServer=0`) \| 289 \| 524 \| 662 \| 0.9% \| \| Server \| 250 \| 490 \| 630 \| 0.4% \|  Processor time was alike. The paragraph gives your reason: Workstation saves no memory, and the difference is small enough to be chance. It leaves out the history of the leak and the other two readings.  No project file changed, and I ran no build or tests. I ticked step `SAL-PL-67h`. | 23940 | 7d96d3f0 |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 34462 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `list_files` 2, `search_files` 3, `read_log` 2, `read_file` 1
- implement attempt 2: `search_files` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 2, `search_files` 2

## Escalations

- implement: Cannot be done as asked: The readings of SAL-PL-67f could not be read, so I wrote no figures. Please give the three readings: generation 2 size, committed size and working set, in MB. They are ten minutes after start, after at least eight hours, and ten minutes after a restart with DOTNET_gcServer=0. Where I looked: (1) `read_log SAL-PL-67`, whole and for step f. It lists checks, tasks and escalations up to 2026-12-24, and has no step-done event for f and no note. (2) `docs/salon/plan-runs/`. It has no SAL-PL-67 folder in this worktree, and no other file there mentions the readings. (3) The plan document: step f is ticked, but it holds no figures. (4) A search of docs/ for dotnet-counters and gcServer found only the plan's own instructions. For the step to go on, either the note must be readable in the plan's log, or the person must give the figures in the task's note. No project file was changed.

## What the human did

- after implement escalated, had implement run again: The readings of SAL-PL-67f, taken with dotnet-counters on 24 December 2026 and the night before. In MB: generation 2 size, committed size, working set.  Server collector, the build with a memory leak since mended (122afc55): ten minutes after a start 262, 471, 624; after eight hours 1,150, 1,855, 1,959. Server collector, the build with the leak mended (f9f25635): ten minutes after a start 281, 544, 693; after 3 hours 50 minutes 296, 538, 601. The person chose not to wait for eight hours. The two collectors on one build (80255b9c), each ten minutes after a start with no task running, means over a minute. Workstation (DOTNET_gcServer=0): 289, 524, 662, paused for 0.9% of the time. Server: 250, 490, 630, paused for 0.4%. Processor time was alike.  The person chose Server: Workstation saves no memory, and the difference between the two is small enough to be chance. Write the paragraph of Sharing the machine in docs/salon/manual/architecture.md from the last pair, short and plain: which collector salon runs with, both sets of figures, and why. Leave out the history of the leak. Change no project file.

## Friction

- stopped: implement attempt 1: escalated: "Cannot be done as asked: The readings of SAL-PL-67f could not be read, so I wrote no figures. Please give the three readings: generation 2 size, committed size and working set, in MB. They are ten minutes after start, after at least eight hours, and ten minutes after a restart with DOTNET_gcServer=0. Where I looked: (1) `read_log SAL-PL-67`, whole and for step f. It lists checks, tasks and escalations up to 2026-12-24, and has no step-done event for f and no note. (2) `docs/salon/plan-runs/`. It has no SAL-PL-67 folder in this worktree, and no other file there mentions the readings. (3) The plan document: step f is ticked, but it holds no figures. (4) A search of docs/ for dotnet-counters and gcServer found only the plan's own instructions. For the step to go on, either the note must be readable in the plan's log, or the person must give the figures in the task's note. No project file was changed."
- waited: implement attempt 1: the escalation stood 3 min until it was acted on
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."

## Files reported changed

- `docs/salon/manual/architecture.md`
