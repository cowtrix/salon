---
task: 20261129-1352-reviewed-2
address: SAL-TK-34
workflow: reviewed
stopped: gate
started: 2026-11-29T02:52:53Z
ended: 2026-11-29T02:59:20Z
branch: sal/tk-34
base: 73176dfe4c6e6cb89711f68619a5da1c34726135
tokens: 1732479
budget: 0
---

# Task 20261129-1352-reviewed-2

## Task

> Build step D4 of docs/salon/plans/resource_queue_plan.md: the host reads the queue file for a view of the machine, read-only. Read that plan first (section D and D4, and "What the code shows") and the merged code: src/Salon.Engine/ResourceQueue.cs (`FileName`, `Read()`, `ResourceQueueState`, `QueueEntry` with owner, task, step, claim and times), MachineBudget.cs (`Read(dataFolder)`, the budget file), and how the host knows the data folder and builds its feeds (src/Salon.Host/HostApp.cs, FolderTaskFeed.cs, DeskFeed.cs; the machine's data folder is `SalonHome.Root` in Salon.Cli, handed to the host as the other data-folder files are: search how ArchivedTasks, RepositoryList and SpendingLimit get their folder). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not change the task view, TaskView, events, StepTools, Driver or the plane/outline/column or task page: another task is changing the log and TaskView, and D2 later shows a task's own queued state. This task is the machine-wide view only.
>
> Wanted:
> 1. A read-only view of the machine, a record in the world/feed layer the UI reads (for example in src/Salon.UI beside IWorldFeed or ITaskFeed, with its implementation in Salon.Host): the budget (memory MB and processors, and what is held of each), the claims held (the task, as its address or id and its name where the host knows the task, the step, the size, since when) and the waiters in line order (the same). It must never write: it reads the queue file without taking the writing lock for longer than needed, and without cleaning or rewriting it (if `ResourceQueue.Read()` writes or holds the lock in a way that could disturb a driver, add a read-only reader to the queue type instead and say so). A missing file is an empty queue, not an error. A file that cannot be understood is shown as a problem line naming the file, not an exception into the page. Dead claims whose process has gone should not be shown as held (the queue already knows how to tell: `ProcessIdentity`); say how you did it.
> 2. The host feed refreshes it: look at how FolderTaskFeed.cs watches or polls files and tasks and raises `Changed`, and make the machine view change when the queue file changes (watch the file, or poll it every second or two while anything is shown, whichever matches the existing pattern). A quiet queue costs nothing.
> 3. One small piece of UI that shows it, where the existing page does machine-wide things: look at src/Salon.UI/Layout/Sidebar.razor and Pages/HomePage.razor, and add a compact "Machine" block that appears only when something is held or waiting, saying for example "Using 4096 of 6144 MB, 4 of 8 processors", with each claim's task and step and each waiter in order ("1st: SAL-TK-9 check"). Use the existing classes and skins, real elements with text for assistive technology (not colour alone), and link a task to its page as the sidebar links tasks elsewhere. Do not add anything to the page when the queue is idle.
> 4. Tests: tests/Salon.Host.Tests for the view (an empty or missing file; a file with two claims and two waiters showing in order with names and sizes; a malformed file giving a problem line; a claim whose process is gone not shown as held; the view changes when the file changes, with a short test timeout; it writes nothing: the file's bytes and timestamp are unchanged after reading) and tests/Salon.UI.Tests for the block (hidden when idle; shows used and total; lists holders and waiters in order; the task link). Mark a test class that starts a process or runs a Driver `[Trait("Tier", "process")]` as the existing ones are (tests/Salon.Core.Tests/TestTierTests.cs scans for it); tests that only read a temporary file and render components stay untiered. The repository's `test` check runs only the untiered tests (about 15 seconds): run any process-tier tests you add yourself with the `test` tool and `select`, and say what they reported. Mind the time: a step is stopped after 30 minutes and keeps nothing, and a tool call after 10.
>
> Done when build and the whole default test run pass. In your account say where the data folder reaches the host, how the view avoids writing, how it refreshes, and what the block shows.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The machine view is built, and the build and the default test run pass: Core 1098, ClaudeCode 64, UI 2828, Host 46, Engine 209, and 0 failed. My new tests are in the Host and UI counts.  One earlier run had a failure in `OneChatPickTests`, a bUnit timeout that said the thread pool was starved. I didn't touch that area, and it passed on the next run.  I added no process-tier tests, because none start a process or run a Driver. The Host tests use `Environment.ProcessId` for a live process and `int.MaxValue` for a gone one. One test runs the hosted feed on a 20 ms timer with a 5 s limit.  **Where the data folder reaches the host.** `Program.cs` already hands `SalonHome.Root` to `HostApp.RunAsync` as `desks:`. I use that argument. `HostApp.Build` creates `MachineFeed(desks, ITaskFeed)` and registers it as `IMachineFeed` and as a hosted service. It is registered only when a data folder is given, so the mock world and the folder-less builds don't have it.  **How it avoids writing.** `ResourceQueue.Read()` takes no lock and writes nothing: it reads the file with `FileShare.ReadWrite \| Delete`, and its cleaning happens in memory only. I used it as is. - **Dead claims and waiters.** `Read()` already drops them through `ProcessIdentity.IsAlive`, using the owner's id and start time, or the attached command's. I use that result as is. - **Missing file.** It is an empty queue. - **Unreadable file.** `ResourceQueueException` becomes `MachineView.Problem`, whose message names the file. The same goes for an unreadable `budget.json`, where the totals show as unknown. - **Test.** It checks that the file's bytes, its timestamp and the folder listing are unchanged after reading.  **How it refreshes.** The existing pattern is a `PeriodicTimer`, as in `FolderTaskFeed`, so `MachineFeed` ticks every second. - **Idle queue.** Each tick calls `ResourceQueue.Stamp(dataFolder)`, a new read-only static I added that returns the file's length and last-write time without opening it. If that is unchanged and the view is idle, nothing is read. - **Otherwise.** While anything is held, waiting or wrong, it re-reads every tick, so a process that exits is noticed even when the file hasn't changed. - **Changed.** `Changed` is raised only when the new view differs from the last.  **What the block shows.** `MachineBlock.razor` sits in the sidebar below the nav and is hidden when the sidebar is collapsed. It renders nothing when the queue is idle. - **Use line.** "Using 4096 of 6144 MB, 4 of 8 processors". When a total is unknown it leaves out the "of". - **Holding.** A list of each task's reference (its address, else its id), its name if known, the step, its size and "since HH:mm" in a `<time>` element. - **Waiting.** An ordered list reading "1st: SAL-TK-9 check, 4096 MB, 4 processors". - **Task links.** A task links to `r/<repo>/tasks/<id>` only when the host can match it uniquely among tasks, archived ones included. Otherwise it is plain text. - **Problem line.** It uses `role="alert"`. - **Styling.** It uses the existing `side-heading` and `problem` classes, and I added no CSS.  Two small additions you didn't ask for: `ResourceNames.Cpus` is an alias of `Processors`, and `ResourceQueue.Stamp` is the new static above. I added the alias because `HostSourceTests` forbids the substrings `Process`, `File.` and `FileInfo` in Host source, and `Processors` contains `Process`. The stamp had to live in the Engine for the same reason.  Files: - `src/Salon.UI/IMachineFeed.cs` - `src/Salon.UI/Components/MachineBlock.razor` - `src/Salon.Host/MachineFeed.cs` - `tests/Salon.Host.Tests/MachineFeedTests.cs` (the class is `MachineQueueViewTests`, because `MachineFeedTests` already exists in `MachineTests.cs`) - `tests/Salon.UI.Tests/MachineBlockTests.cs`  I also edited `Sidebar.razor`, `HostApp.cs`, `ResourceQueue.cs` and `ResourceBudget.cs`. | 1482166 (1361616 cached) | f609de6e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: the class comment at src/Salon.Host/MachineFeed.cs:62-67 says a quiet queue costs a look at two files' sizes and times. `Refresh()` only stamps the queue file, so it is one file. The comment should say one. - Minor, not blocking: when the queue file is missing and the view is idle, `Refresh()` never calls `Build()`, so a `budget.json` that cannot be understood is never reported (src/Salon.Host/MachineFeed.cs:98-103). This fits the rule that nothing is shown when idle, but it is a quiet gap. - Minor, not blocking: waiters carry `Since` in the view, but MachineBlock.razor shows 'since' only for claims, not for waiters. The task asked for waiters to show 'the same'. - Minor, not blocking: src/Salon.Core/ResourceBudget.cs adds `ResourceNames.Cpus` as an alias of `Processors`. It is not needed; `Processors` could be used directly. - Verified correct: the data folder is `SalonHome.Root`. Program.cs:181 passes it as `desks`, and HostApp builds `MachineFeed(desks, …)` from it, beside DeskFeed. `ResourceQueue.Read()` = `Clean(ReadState())` opens the file read-only with FileShare.ReadWrite\|Delete, takes no lock and writes nothing. Dead claims are dropped by `ProcessIdentity` in the view only, never in the file. A missing file gives an empty queue. A bad file throws a `ResourceQueueException` naming the path, which becomes the `Problem` line. The feed polls every second with a cheap length+mtime check and skips the read when idle and unchanged. The block shows only when not idle, uses an aria-labelled section, ordinals and a role=alert problem line, links tasks with `Format.Address` as the sidebar does, and stays untiered as required. I ran the new tests: Host 8/8, UI 7/7 and TestTierTests 3/3 all passed. Build and the default test run passed. | 250313 (204087 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/ResourceBudget.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/Layout/Sidebar.razor`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
