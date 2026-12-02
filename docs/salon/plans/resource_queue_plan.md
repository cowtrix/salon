# A queue for the machine's memory and processors

## Why

Salon runs several tasks at once, and each runs `dotnet build` and `dotnet test` in a
worktree of its own. A build or a test run takes a large share of a small machine's memory
and processors, and nothing keeps two of them apart. The user: tool usage creates significant
memory or CPU load on a limited machine, so agents fight over RAM to build or test. The user's
wish is that each tool call claims workload budget before it runs, releases it when it ends, and
queues for availability when the machine has not got it.

## Decided

- The user: each tool call should claim and then release workload budget, and queue for the
  availability of those resources. That is the whole of what is decided.

- The user, 2026-12-01: "Static claims seem like the wrong tool for this - a command's
  resource footprint is both demonstrated, and changing over time." A claim is to come from
  what the command was measured to take. "Measured claims" below has the shape, and section
  F the steps; the user: "Yes, this is worth folding into the plan."

- The user, 2026-12-02, on Open (l): a kind of call that has never been measured claims a third
  of the budget until its first run is measured. "I think option A, but with a 1/3rd estimate as
  a bit safer."

- The user, 2026-12-02, on Open (m): the estimate is the largest of the last N measured peaks
  plus a margin, admitted against free memory less a reserve; five runs, a quarter and a tenth
  of the machine's memory to begin, provisional until a day of real tasks is measured.

- The user, 2026-12-02, on Open (n): processors are measured and queued on too, a run's being
  its processor time over how long it took.

- The user, 2026-12-02, on Open (o): what an admitted command has yet to take is its estimate
  less what it holds now, read live from its named job; a job that cannot be read counts its
  whole estimate.

- The user, 2026-12-02, on processors in F4: no machine reading says how many processors are
  free, so what a command uses now cannot be taken from one. Processors are admitted against the
  budget's processors less the estimates of the claims held; only memory is read live. Chosen
  from three put: this, the machine's idle share sampled live, or the tighter of both.

- The user, 2026-12-02, on Open (e): "let's keep the agents place in the queue as much as we can,
  and give feedback/place in queue/eta to them if possible." A call that waits long is answered
  with its place and an estimate, and its place is kept for its next call (C3.2 and C3.3).

- The user, 2026-12-02, on Open (f): "as you lean is fine." A step's time is its own and a longest
  wait (C3.1).

- The user, 2026-12-02, on Open (b), (c) and (h), each as the author leant: the queue stays a file
  any salon process changes, with no service; model turns claim nothing; a command that starts
  others is claimed and measured as a whole, by its job, until its shell exits.

The shape below was the author's proposal; what was built is under Steps, and each point under
Open is settled.

## What the code shows

Each item was read from the code. Where the task's description was not borne out, the item says so.

- **Every task is its own process, and the host runs several.** `TaskLock` holds
  `task.lock` in the task's folder, one driver per task (`src/Salon.Engine/TaskLock.cs`), and
  `TaskLauncher` starts the driver process (`src/Salon.Cli/TaskLauncher.cs:170-188`). A queue
  that only lived in one process would see one task. It has to work across processes, and
  across the host being stopped and started.
- **Checks run through `Driver.RunChecks`.** Before C4: `src/Salon.Engine/Driver.cs:731-737` looped over
  the step's checks and called `Processes.RunShell(config.Checks[name], worktree)`. `Processes`
  is in `src/Salon.Engine/Git.cs:10`, not a file of its own. Two things about it were not what the
  description implied: it was **synchronous** (`Process.Start`, `ReadToEnd`, `WaitForExit`,
  `Git.cs:81-90`), and it had **no timeout and nothing to stop it**. Only an agent's call had
  a time limit. So a wait before a check could not simply be added to `RunChecks` as it was: the
  method was not async and had no token. Now (C4, built outside a salon task): `RunChecks`
  (`Driver.cs:738`) is async and takes the task's token, runs each check through
  `ToolProcess.RunShellAsync` with a timeout of `SalonConfig.CheckTimeoutOrDefault` (the key
  `checkTimeoutMinutes`, default 60; `Driver.CheckTimeout` shortens it for tests), records a check that
  timed out as exit code -1 with a note in its output, passes `int.MaxValue` as the output limit so a
  check's output is still not clipped (a tool call's is, at `ToolProcess.OutputLimit`), and claims
  before it runs when the check declares `claims` and the driver has a queue. `Processes.RunShell`
  still exists (`Git.cs:32`); nothing in `src` calls it now.
- **An agent's `build` or `test` runs through `ToolProcess.RunShellAsync`**
  (`src/Salon.Engine/StepTools.cs:214`, `src/Salon.Engine/ToolProcess.cs:24`). Its clock starts
  at `Stopwatch.StartNew()` inside that method and `deadline.CancelAfter(timeout)` is set there,
  so a claim taken *before* the call to it is outside the tool's own timeout. The timeout is
  `SalonConfig.ToolTimeoutMinutes` (`src/Salon.Core/SalonConfig.cs:55`, default 10), turned into a
  `TimeSpan` at `Driver.cs:816`.
- **A call is serial within a task.** `StepTools` takes a semaphore (`_turn`) for each call, and
  `DisposeAsync` waits for it. A wait for resources inside a call therefore has to end when the
  call is stopped (`stop.Token`), or the step cannot close. Between tasks, calls are
  not serial; that is what the queue is for.
- **The step's own timeout and the provider's tool timeout still run while a call waits.**
  `StepRequest.Timeout` is `StepTimeoutMinutes` (default 30) for the whole provider step
  (`Driver.cs:808`), and the Claude Code adapter sets `MCP_TOOL_TIMEOUT` to the tool timeout plus
  one minute (`src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs:75-76`,
  `ClaudeCommand.ToolTimeoutMargin`). The description said the wait should not count against
  the tool's or the step's timeout. For the tool's own timeout it need not (see above). For the
  other two it would, as the code is: a call queued for longer than about 11 minutes is given
  up on by Claude Code, whatever salon does, and a step that waits long loses that time from its
  30 minutes. This is a point the plan has to settle (Open, and step C3).
- **Cross-process locks are files held with `FileShare.None`**, of two kinds. One is held
  for as long as the process lives and lets go when it ends: `TaskLock`, `ServerLock`
  (`src/Salon.Cli/ServerLock.cs:36`), `Installer` (`install.lock`). The other is held for a moment
  around a read and a rewrite of a small file, with a retry: `Catalogue.cs:204`,
  `ArchivedTasks.cs:109`, `RepositoryList.cs:203` (each waits up to ten seconds, `LockWait`),
  `ConversationHost.cs:228` (ten seconds, `LogWait`) and `SpendingLimit.cs:112-114`
  (`allowed.json.lock`, **five** seconds). The description named three; there are eight. The
  queue's file is of the second kind. The retries are not all alike, so step A2 names its own
  wait and does not borrow "the" retry of the others.
- **A process can be told apart from a recycled id.** Before A3: `TaskLock.Driver` (public)
  read the written process id and start time from `task.owner`, and treated the owner as gone
  when the process had exited or its start time differed by a second or more, with a private
  `StartOf`. Now (A3, built) that check is `ProcessIdentity.IsAlive` and `ProcessIdentity.StartOf`
  in `src/Salon.Engine/ProcessIdentity.cs`, and `TaskLock.Driver` reads `task.owner` and
  calls it (`TaskLock.cs`, about line 79); the queue calls it too.
- **The machine's data folder is `SalonHome.Root`** (`src/Salon.Cli/SalonHome.cs:19`):
  `SALON_HOME`, else `salon` under the local application data folder. `archived.json`,
  `allowed.json` and the repository list are in it. `Salon.Engine` is not given it directly. The
  CLI passes it in, as in `NewDriver`, which sets `Limit = SpendingLimit.Of(..., SalonHome.Root)`
  (`src/Salon.Cli/Program.cs:319-324`). `Driver` itself defaults to a limit that knows no data folder
  (`Driver.cs:94`). The queue is handed in the same way (C6, built): `NewDriver` sets
  `Resources = NewQueue(SalonHome.Root)`, and a `Driver` made without it has `Resources` null and
  does not queue.
- **`salon.json` already gives a check as a string or as `{ run, reads }`.**
  Before B: `SalonJson.cs:172-195` read the object form and refused any key but `run` and `reads`;
  `SalonConfig.Checks` held the command lines and `CheckReaders` the readers; `SalonJson.cs:217-222`
  wrote the object form back. Now (B1 to B3, built) `CheckForms` in `SalonJson.cs` also accepts
  `claims`, and `SalonConfig.CheckClaims` holds them by check name. The agents' tools are
  `tools.build` and `tools.test` (`ToolCommands.cs`, `ToolsConfig`), each with a command or, when left
  out, the check of the same name (`ToolCommands.Command`), and now each with `claims`, or, when left
  out, those of the check of the same name (`ToolCommands.Claims`).
- **Nothing limits parallel work.** There is no cap on tasks running and nothing in
  `Driver.cs` that runs steps in parallel within a task (no `Task.Run`, `WhenAll` or `Parallel`).
  `SAL-PL-5-ideation-and-suggestions.md` open point 6 asks how many tasks may run at once, and leans to
  a limit per repository in `salon.json`.
- **A call's record had no waiting state.** Before D1: `ToolCallStarted` is appended before the command
  runs and before the claim is waited for (still so: `StepTools.cs:212`), and `ToolCallView.State`
  was `running`, `refused`, `interrupted` or the end of the call, with no `queued` state, so a call that
  waited read as running. Now (D1, built) a call that waits is followed by `ResourceQueued` and
  `ResourceGranted`, and `ToolCallView.State` can be `queued` (`src/Salon.Core/TaskView.cs`).
  D2 to D4 are built in part; see Status.
- **Children end with the process only on Windows.** `ChildProcesses.EndWithThisProcess` is
  called when a driver is made (`Program.cs:313`), but it returns at once unless the system is
  Windows (`src/Salon.Cli/ChildProcesses.cs:18-23`); there it puts the driver in a job object
  that ends its members when the driver ends. On Linux and macOS a killed driver leaves its
  `dotnet build` or `dotnet test` running. A claim tied to the driver's process alone would then
  be dropped while the command still holds the memory. So the claim must also name the command's
  own process (see Crash safety and Open (k)).

## Proposed shape

**A claim.** Before a heavy command starts, its caller claims named resources: memory in
megabytes and a count of processors. The command runs when the claim fits. The claim is released
when the process ends, whether it exited, timed out or was stopped, and also if starting it threw.
A claim is a value held in a `using`, so release is one place.

**The numbers.**

- `salon.json` gives a cost to a check and to an agent's tool. A check already may be
  `{ "run", "reads" }`; it gains `claims`:

  ```json
  "checks": {
    "build": { "run": "dotnet build", "claims": { "memoryMb": 2048, "cpus": 2 } },
    "test":  { "run": "dotnet test",  "reads": "dotnet-test", "claims": { "memoryMb": 4096, "cpus": 4 } }
  }
  ```

  An agent's `build` or `test` call uses the claims of the check of the same name (the tool
  already falls back to that check's command), unless `tools.<name>.claims` is given. A check or tool
  with none claims nothing and runs at once, as now.
- **The machine's budget is kept in the machine's data folder**, in one file beside
  `archived.json` and the repository list. It defaults to a share of the memory and processors the
  machine reports (the author proposes three quarters of each) and the user may set it. One budget
  for the whole machine, not one per repository.

**The queue.** Strict first in, first out to begin. State is one small file in the data folder
under a short lock of the second kind above. It holds the claims now held (owner, task, step,
process id, process start time, size, when) and the waiters in order, each with the same. A waiter
asks again at a short interval, and takes its claim when it is first in line and it fits.

**Crash safety.**

- A claim names its owner's process id and start time (the driver). Once the command has
  started, the claim is also given the command's own process id and start time. A waiter is dropped
  by any reader when its owner is gone. A **held** claim is dropped only when its owner is gone
  **and** its command, if one was recorded, is gone too, by the check `TaskLock.Driver` uses. This is
  because only on Windows does a killed driver take its commands with it
  (`ChildProcesses.cs:18-23`); elsewhere the command goes on using memory after its driver dies, and
  the claim must stay until it ends. Between the grant and the command's start only the owner is
  recorded, which is covered by the owner being alive.
- A claim larger than the whole budget is **refused with a clear message**, never queued: the
  call returns "this command claims 6144 MB and the machine's budget is 4096 MB; change `claims`
  or the budget". The author prefers refusing to clamping, because a clamped claim hides that the
  numbers disagree; it is Open.
- A waiter that is cancelled leaves the line at once; one whose process dies is dropped by
  the next reader.

**Waiting is visible, and is not a failure.**

- The wait is recorded in the task's log as events (a call queued; a claim granted), so the task's view can
  say "waiting for resources, 2nd in line" and show how long. `ToolCallView` gains a `queued` state, and
  a check step shows the same.
- The wait does not count against the tool's timeout, which begins when the command does (this
  holds already, as above). It must not count against the step's timeout either, and that needs a
  change in how the step's timeout is kept; see Open (f).

**Declared costs only at first.** Nothing is measured. Superseded on 2026-12-01: a claim comes
from what the command was measured to take. "Measured claims" below has the shape.

## Alternatives considered

- **A fixed limit on tasks running at once** (`SAL-PL-5-ideation-and-suggestions.md` open point 6).
  It is simple and it helps. It is not enough: a task spends most of its time in model turns
  that cost the machine almost nothing, so a limit low enough to keep two builds apart idles the
  rest; and one high enough to keep the machine busy still lets three tasks build together. It
  counts tasks, not load. It stays worth doing on its own account (it also bounds model spend), and
  this plan does not stand in its way.
- **Limiting parallelism inside the tool**, such as `dotnet test`, MSBuild's `-maxcpucount` or
  `--maxcpucount`, or the test runner's own parallelism settings. It bounds one process's
  processors and says nothing of memory used by several; two tasks each at `-maxcpucount:2` are
  still two builds together. It is also per toolchain and set in each project's command, where
  this plan wants one answer in salon. It can be used beside the queue: a claim of `cpus: 2` is
  honest only if the command is told to use two.
- **Letting the operating system's pressure decide** (paging, the OOM killer, the scheduler). It
  is what happens now, and it is the problem: the damage is a swap storm that slows everything,
  or a process killed at random. (SAL-TK-4's check failed on a crashed UI test process,
  `command_reports_plan.md`; nothing in the code or that plan says memory was the cause, so it is not
  offered as evidence.) It also gives no order and nothing to show.
- **A grant service in the host**: kept as Open (b), not rejected.
- **Measuring the machine's free memory before starting a command.** It is racy: two commands
  that both see enough start together, and a build's use grows after it starts. Declared claims
  count what is promised, not what is free at one moment.

## What this does not do

- It does not claim for model turns or for the provider's own process (Open (c)).
- It does not measure what a command used, nor stop one that uses more than it claimed.
- It does not limit the number of tasks running, which is
  `SAL-PL-5-ideation-and-suggestions.md` open point 6.
- It does not queue commands salon runs itself that are not checks or an agent's `build` or
  `test`: git, the installer, the server.
- It does not change what a command is or how it is run, only when it starts.
- It does not touch `docs/salon/design.md`; what that file will need is below.

## What design.md will need

When this is built, `design.md` needs: a decision recording the claims, the one machine budget and
where it is kept; a line in the section on tools and checks that a check or tool may declare
claims and that a command may wait before it begins; a line in the section on the page for the
waiting state; and the points under Open that were settled, moved from open to decided. Editing it is
not part of this plan's drafting, and is step E1.

## Open

Each has the author's leaning, then the alternatives.

- **(a) Which resources count first.** *Settled in the built code (A1, A6), 2026-11-28:* memory
  and processors only. `ResourceNames` has `memoryMb` and `cpus`; a claim and a budget are
  maps by name (`ResourceBudget`), so a name could be added, but a claim for a name the
  budget does not hold is refused (`ResourceBudget.Refusal`), and the budget file refuses a
  name that is not a resource (`MachineBudget`). Exclusive resources are not built (S2).
  The author's original leaning, and the alternative: The author leans to memory and processors only. The
  alternative is also named exclusive resources: a port, a single test host, the git index. A
  named resource needs an owner for each name and a way to say that a command holds it, and the
  code shows no collision of this kind yet. A claim is written as a map, so a name could be added
  without changing the file.
- **(b) Who owns the budget.** *Settled in the built code (A2), 2026-11-28:* a file in the
  data folder (`resource-queue.json`, under `resource-queue.lock`) that any process can use, in
  `ResourceQueue.cs`; there is no grant service. Confirmed by the user, 2026-12-02. The author leans to a lock file any driver can use, because it is
  the same device as the existing files, needs no server, and survives a host restart (a driver
  that runs while the host is stopped can still queue). The alternative is a grant service in the
  host: better ordering and a live view, but drivers would need the host to be up, or a fallback,
  and a task started with `salon task` with no server (`CLAUDE.md`) would not queue.
- **(c) Whether turns count.** *Decided by the user, 2026-12-02: turns claim nothing.* The author leans to leave model turns out: they cost the machine
  little and their cost is the spending limit's concern. The alternative is a small claim for each
  provider process. Adding it later is a new claim by a new caller.
- **(d) Strict first in, first out, or bounded jumping.** *Settled in the built code (A1), 2026-11-28,
  as strict:* `ResourceBudget.Admitted` stops at the first waiter that does not fit, and
  `Strict_order_keeps_a_small_claim_behind_a_large_one` shows it. One difference from "strict":
  a waiter that could never fit (larger than the whole budget) is passed over so that it does
  not hold the line for ever; `ResourceQueue.ClaimAsync` refuses such a claim before it
  joins, so this applies to a file written by hand. Bounded jumping is not built (S3).
  The author leans to strict. A small
  claim jumping past a large one can starve it. The alternative is a small claim may pass a large
  waiter that has been waiting less than a set time. Strict can leave memory idle while a large claim waits for
  the machine to drain; that is the price.
- **(e) Whether the agent is told its call is queued.** *Decided by the user, 2026-12-02 (see
  Decided): told, with its place and an estimate, and its place kept; C3.2 and C3.3.* The author leans to tell it, by what
  the call returns, since the call may take longer than the agent expects. Today a call is one
  request that answers when the command ends, and the agent cannot be told earlier. The
  alternative is to say nothing, which risks the agent's own retry on a call that seems to hang.
  The real limit is `MCP_TOOL_TIMEOUT` (`ClaudeCodeProvider.cs:75-76`): Claude Code gives up on a
  call after the tool timeout plus a minute, queued or not. So either a queued call that would
  pass that is answered at that point with "still queued, call again" (and keeps its place), or
  the margin is made to include a longest wait.
- **(f) The step's timeout.** *Decided by the user, 2026-12-02, as the author leant: a longest wait
  added to the step's timeout; C3.1.* `StepRequest.Timeout` is a wall clock over the whole provider step,
  and the provider stops the step at it. Not counting a wait needs the timeout to be extended by
  the time waited, which needs a way for the step to tell the provider, or for salon to hold the
  clock itself. The author leans to a longest wait (so no wait is unbounded) added to the step's
  timeout, as the cheapest honest course; the alternative is a pausable timeout in
  `Salon.Providers.Abstractions`, which changes the provider interface.
- **(g) Checks have no timeout and no stop.** *Decided as built (C4), outside a salon task:* checks run
  through the async path (`ToolProcess.RunShellAsync`) with a timeout, `checkTimeoutMinutes` (default 60);
  a check that times out is recorded as exit code -1, and stopping the task kills a running check and
  ends a queued one without starting it (`Driver.cs:738`, `CheckQueueTests`). This was the author's
  leaning below. Before C4: `Processes.RunShell` cannot be cancelled, so a check
  that waits for a claim cannot be given up when the task is abandoned, except by ending the
  process, which `abandon` already does. The author leans to make the check run through the async
  path that tools use (`ToolProcess`), which also gives it a timeout. That changes what a hung
  check does today (it hangs forever), and is a decision of its own. The alternative is to wait
  synchronously in `RunChecks` and to leave checks as they are.
- **(h) What a claim is of the commands that start others.** *Partly in the built code (A4a),
  2026-11-28:* a claim can record one command process (`ResourceClaim.Attach`), and is kept
  while that process lives. Update 2026-11-29: `StepTools` and `Driver.RunChecks` now pass
  `held.Attach` to `ToolProcess.RunShellAsync`, which calls it with the shell's process, so the claim
  is of the shell. Decided by the user, 2026-12-02: the whole command. `dotnet test` starts a host per project,
  and `cmd.exe` is the process salon sees. The claim is of the whole command, held until the
  shell exits, which `Kill(entireProcessTree: true)` in `ToolProcess` already treats as the unit.
  The author leans to this. The alternative, per child, is not something salon can see.
- **(i) The unit of the numbers.** *Settled in the built code (A1, A6), 2026-11-28:* whole
  numbers. Amounts are `int` in `ResourceBudget`, and the budget file refuses an amount that is
  not a whole number above zero (`MachineBudget`). A claim's amounts in `salon.json` are B1's.
  Memory in whole megabytes and processors as
  whole counts. A fractional processor claim would let more small commands run; the author
  leans to whole numbers for being easy to read in `salon.json`.
- **(j) A claim on a machine with no way to read its size.** *Settled in the built code (A6),
  2026-11-28, as the author leaned:* `MachineBudget.Read` takes
  `GC.GetGCMemoryInfo().TotalAvailableMemoryBytes` and `Environment.ProcessorCount` as they come,
  three quarters of each and at least 1, and `budget.json` in the data folder overrides either.
  `GC.GetGCMemoryInfo().TotalAvailableMemoryBytes`
  and `Environment.ProcessorCount` give figures, but a container may report the host's. The author
  leans to take them as they come, and to let the budget file override them.
- **(k) Commands orphaned by a killed driver off Windows.** *Settled in the built code (A2, A4a),
  2026-11-28, as the author leaned:* a held claim is kept while its owner or its recorded
  command lives (`ResourceQueue.Wanted`), and is dropped when both are gone; a waiter is
  dropped when its owner is. `A_held_claim_outlives_a_killed_owner_while_its_command_runs_and_is_dropped_when_the_command_ends`
  shows it. Update 2026-11-29: a tool call and a check now record their command on the claim (C1, C4). The author leans to key a held claim
  to the command's process as well as the driver's (Crash safety), so the claim outlives a killed
  driver for as long as the command runs. The alternatives: give the command its own process
  group or session so that it can be ended with the driver (a change to how `ToolProcess` and
  `Processes` start commands, and to `ChildProcesses`), or accept that the claim is dropped with
  the driver and the memory is briefly over-promised. The first leaves an orphan running, as now;
  it only stops the queue from granting its memory away.

## Measured claims (2026-12-01; the author's, settled with the user 2026-12-02)

What stands today, read from the code and the repository:

- A command claims only what `salon.json` declares for it. Salon's own `salon.json` declares
  nothing, so on this repository the queue admits every command at once.
- The budget is three quarters of the machine's whole memory, or what `budget.json` says. It
  does not see what anything outside salon holds.
- Nothing measures what a command took.

The shape:

- **Every command is measured.** When a build, a test run, a look or a check ends, the peak
  memory and the processor time of everything it started are recorded with it. On Windows a
  job object gives both; elsewhere the command's process tree is sampled.
- **The claim is an estimate from recent runs.** The machine keeps the last few peaks of each
  kind of call in each repository. A call claims the largest of them and a margin. A
  selected test run is a kind apart from a whole one.
- **A call is admitted against what is free now.** It starts when its estimate fits in the
  machine's free memory, less a reserve, less what the claims already admitted have not yet
  taken up. The last is why the queue's file stays: two builds that begin together see the
  same free memory.
- **A declared claim stands in place of the estimate.** It is for a command with no history
  and for one the user wants held down. `budget.json` still caps the whole.
- **Memory and processors both decide.** Superseded on 2026-12-02, Open (n): a run's processors
  are its processor time over how long it took, estimated as memory is and admitted against the
  machine's processor count. On this repository a slowed command is not harmless: tests miss
  their timings under load, and steps and calls have time limits.

One measurement, 2026-12-01, by hand: `dotnet test -m:1 --filter "Tier=process"` on this
repository, 1,083 tests, 44 minutes, on a machine of 31.7 GB with 10.8 GB free at the
start. Sampled every three seconds, everything it started held 1.9 GB at most, as a sum
of working sets, and free memory never fell below 9.2 GB. So one run of the tier, a
project at a time, does not press this machine. The run the machine stopped for low
memory on 2026-12-01 was started without `-m:1`, and what else the machine held then was
not recorded: its cause is not known.

Settled with the user:

- **(l) A call with no history.** Settled 2026-12-02: a fixed default claim of a third of the
  budget, used until the first run is measured. The user: "I think option A, but with a 1/3rd
  estimate as a bit safer."
- **(m) How many runs, what margin, what reserve.** Form settled 2026-12-02: a claim is the
  largest of the last N measured peaks plus a margin, admitted against free memory less a
  reserve. The numbers are provisional, to be looked at again once a day of real tasks has been
  measured: the last five runs, a quarter over the largest, a reserve of a tenth of the
  machine's memory. The user: "Agreed, settle the form and keep those numbers provisional".
- **(n) Processors.** Settled 2026-12-02: measured too. A run's processors are its processor
  time over how long it took, estimated as memory is and admitted against the machine's
  processor count. Being an average, it lets two runs share processors that each takes all of
  for a moment. The user: "Option B, measured processors too".
- **(o) What an admitted command has yet to take.** Settled 2026-12-02: its estimate less what
  it holds now, read live by whoever decides. On Windows the command's job object is given a
  name, so another driver can open it and read its present memory and processor use. A job
  that cannot be read counts its whole estimate, as does every command off Windows until
  something measures there. The user: "Option A, read live".

## Status

Built and verified: A (checked against the code 2026-11-28), B1 to B3, C1, C2, C4, C5, C6, C7, D1,
D3 and D4 (read against the code and tests 2026-11-29 by a reader other than their authors). A check
or tool takes `claims`, a tool call and a check each claim before they run and release when they end,
a driver started by `salon` is given the queue, two real driver processes were shown to take turns,
the log records a wait and the view folds it, a mock scene (`queue`) shows a task waiting behind two
others, and the host reads the queue file, read-only, for a machine block in the sidebar.

Built but not ticked:

- D2. A step on the task's page says "waiting for resources" with its place and how long, as
  waiting and not failed or running, and `WorldView` does not fail a step for a wait. But what is
  held by whom (task and size) is shown only by the machine block in the sidebar (D4), not in the
  task's own page; see under D2.

Built and verified 2026-12-02: C3, as C3.1 to C3.4. A call that waits five minutes is answered with
its place and its likely turn, its place kept; a step's time leaves half an hour for waits. B4 and
E1 to E3 are built and verified the same day: `validate` warns of a claim the budget could never
grant, the documents say what was built, and every open point is settled. Not built: the Stretch.
D2 waits for the user's choice; D5 and F8 need the user.

Switched on by F5 (2026-12-02): every build, test and look call and every check claims, the
estimate from its kind's recent runs where `salon.json` declares nothing, and this repository's
declares nothing. F1 to F7 are built and verified; F8 needs the user.

The check path (C4, C5 for checks, and the check timeout) was built outside a salon task, so no task
record describes it. It was verified here by a reader of the code and the tests, and the tests were
not run by that reader.

## Order of work

Done: SAL-TK-9, SAL-TK-10, SAL-TK-13 and SAL-TK-14 are merged, and section A is built on
them. A edited `src/Salon.Engine/TaskLock.cs` (A3) and added `ResourceBudget.cs`,
`ResourceQueue.cs`, `MachineBudget.cs` and `ProcessIdentity.cs`. B1 to B3, C1, C2, C4 to C7 and
D1, D3 and D4 are built after that.

Still waiting:

- **D2** waits for the task's page to show what is held by whom, or for the step to be cut to what
  the page shows.
- **D5** needs the user.
- **F8** needs the user: two real tasks testing at once, on an installed build of F5 or later.

## Steps

### A. The budget and its claims

- [x] **A1** A `ResourceBudget` in `Salon.Core`, with no I/O: a size (memory in MB, processors),
      a claim as a map of name to amount, and a pure function from the budget, the claims held and the
      waiters in order to who may start now (first in line, and fits). Unit tests: it fits, it does
      not, strict order keeps a small claim behind a large one, a claim larger than the whole budget
      is refused with a message naming both numbers.
      `src/Salon.Core/ResourceBudget.cs` (`Fits`, `Admitted`, `Refusal`; `ResourceNames`);
      `tests/Salon.Core.Tests/ResourceBudgetTests.cs`, including
      `A_claim_larger_than_the_whole_budget_is_refused_with_both_numbers` and
      `Strict_order_keeps_a_small_claim_behind_a_large_one`. Beyond the step: a waiter that could
      never fit is passed over by `Admitted` (see Open (d)).
- [x] **A2** `ResourceQueue` in `Salon.Engine`, kept in a file in the data folder beside
      `archived.json`, written under a short `FileShare.None` lock with a retry whose length is a
      named constant of its own (the existing small files wait five or ten seconds, so it does not
      borrow one) and replaced by write and move. It holds claims (owner, task, step, process id,
      process start time, size, time) and waiters in order. `Claim` waits, returns a disposable, and
      `Dispose` releases and is safe to call twice. A file that cannot be understood raises a
      message that names it, as `ArchivedTasks` does.
      `src/Salon.Engine/ResourceQueue.cs`: the file is `resource-queue.json` under
      `resource-queue.lock`, `ResourceQueue.LockWait` (8 seconds) and `LockRetry` are its own,
      the write is a temporary file and `File.Move`, `QueueEntry` holds the fields named,
      `ResourceClaim.Dispose` is safe twice, and `ResourceQueueException` names the file.
      Differences of name only: the method is `ClaimAsync` (taking a `ResourceRequest` and a
      token), and the queue is given its `ResourceBudget` when made. Tests:
      `tests/Salon.Engine.Tests/ResourceQueueTests.cs` (held at once and let go twice, waits
      behind the one in the way, small behind large, a file that cannot be understood, no file
      until something is claimed).
- [x] **A3** The check of process id plus start time (the liveness part of `TaskLock.Driver` and
      `StartOf`) is moved out of `TaskLock` to a type both use; `TaskLock` still reads `task.owner`
      itself and its own tests are unchanged and passing. A test of the new type covers an
      exited process, a live one, and an id with a different start time.
      `src/Salon.Engine/ProcessIdentity.cs` (`IsAlive`, `StartOf`), used by `TaskLock.cs`
      (`Take`, `Driver`) and `ResourceQueue.cs`; `TaskLock` still reads and writes `task.owner`.
      `ProcessIdentityTests` in `ResourceQueueTests.cs` covers an exited process, a live one, a
      different start time, and an id no process has. `tests/Salon.Host.Tests/TaskLockTests.cs`
      is the lock's own; this edit did not run it and did not compare it with its earlier
      form, so "unchanged and passing" is for the checks to show.
- [x] **A4** Crash cleanup, tested with real processes: a child process claims and is killed
      and the next claim in line is granted; a child waits and is killed and is dropped from the
      line; a claim naming a process id that is now another process (a different start time) is dropped.
      `A_claimer_that_is_killed_hands_its_place_to_the_next_in_line`,
      `A_waiter_that_is_killed_leaves_the_line` and
      `A_claim_whose_process_id_is_now_another_process_is_dropped`, with the child process in
      `tests/QueueProbe` (`Program.cs`) started by `QueueProbes` in `ResourceQueueTests.cs`.
- [x] **A4a** Orphaned commands (Open (k)): the claim takes the command's process id and start
      time once it has started (`Attach`). Tested with real processes: a driver process is killed while
      its command lives, and the claim is kept until the command ends (on Windows the job object ends
      the command with the driver, so the test there shows the claim dropped at once; the test
      states which it expects by platform); a claim whose command and owner are both gone is dropped.
      `ResourceClaim.Attach` and `ResourceQueue.Wanted`. Tests:
      `A_held_claim_outlives_a_killed_owner_while_its_command_runs_and_is_dropped_when_the_command_ends`
      (the driver is not in a job, so the claim stays on every platform),
      `A_driver_in_a_job_object_takes_its_command_with_it_on_windows_and_not_elsewhere` (expects
      the claim dropped on Windows, kept elsewhere), `A_claim_with_no_command_recorded_is_dropped_when_its_owner_is_gone`
      and `Attach_is_ignored_once_the_claim_is_let_go`. Nothing in salon yet calls `Attach` with
      a real command: that is C1. (Now done: `StepTools` and `Driver.RunChecks` pass `held.Attach`.)
- [x] **A5** Real processes in contention: two child processes each claim more than half of the
      budget and each holds for a time; the intervals in which they hold never overlap, and the
      first to ask holds first. A waiter cancelled by its token leaves the line.
      `Two_processes_that_each_claim_more_than_half_hold_in_turn_and_the_first_to_ask_holds_first`
      and `A_waiter_cancelled_by_its_token_leaves_the_line`.
- [x] **A6** The budget's size is read from the budget file in the data folder, else is three quarters
      of the memory and processors the machine reports. A test gives a file that overrides each, and
      one that is malformed and is refused with a message.
      `src/Salon.Engine/MachineBudget.cs`: the file is `budget.json` with `memoryMb` and `cpus`,
      each a whole number above zero; a key that is neither is refused. `MachineBudgetTests` in
      `ResourceQueueTests.cs` (override of each, a file giving more than the machine reports,
      malformed files refused with a message naming the file). Nothing yet reads the budget
      for a real queue: no caller outside the tests (C6). (Now done: `Program.NewQueue` reads it.)

### B. Costs in `salon.json`

- [x] **B1** A check takes `claims` in its object form; `SalonJson` refuses a name that is not
      known, a negative or non-integer amount, and any other key still. `SalonConfig` holds them by
      check. A check given as a plain string means what it does today (nothing claimed).
      `SalonJson.CheckForms` and `ReadClaims` (`src/Salon.Core/SalonJson.cs`) refuse an unknown
      resource name, a negative, a fractional, a non-number, a value over `int.MaxValue`, and any key
      but `run`, `reads`, `claims`; `SalonConfig.CheckClaims` holds them by check name.
      `tests/Salon.Core.Tests/ClaimsConfigTests.cs`: `A_check_claim_that_is_wrong_is_refused_naming_the_check_and_the_key`,
      `A_check_object_still_refuses_other_keys`, `A_plain_string_claims_nothing`. Beyond the step: `{}` and
      zero are allowed.
- [x] **B2** `tools.build` and `tools.test` take `claims`; a tool without its own uses its check's;
      `ToolCommands` gives what a call would claim. A test covers each fall-back.
      `ToolCommand.Claims` (`src/Salon.Core/ToolCommands.cs`) and `ToolCommands.Claims`: the tool's own,
      else the check's, else nothing (and nothing for `report`). `ClaimsConfigTests`:
      `A_tool_with_claims_uses_them_over_the_checks`, `A_tool_without_claims_uses_those_of_the_check_of_its_name`,
      `A_tool_with_no_claims_anywhere_claims_nothing`; a wrong tool claim is refused naming `tools.build`.
- [x] **B3** The config is written back in the form it was given, with `claims` kept (as
      `SalonJson` does for `reads`), tested by a round trip.
      `SalonJson.Serialize(SalonConfig)` writes the object form for a check with readers or claims, and a
      tool's `claims` is written by its own property. `ClaimsConfigTests.Claims_are_kept_when_the_configuration_is_written_back`
      (round trip, and a plain string stays a string) and
      `A_config_with_no_claims_is_written_as_it_was_before_claims_existed`.
- [x] **B4** `Preflight` or `validate` reports a claim larger than the machine's budget as a warning
      that names the check, so that it is seen before a task is started.
      Built 2026-12-02 in cca722b. `salon validate` and `salon task` both print, to standard error,
      one warning for each claim of a check, or of a tool's own (`build`, `test`, `look`), larger than
      the budget, naming it and carrying `ResourceBudget.Refusal`'s message (`Program.cs`,
      `WarnOfClaims`; `ClaimWarnings.cs`). `validate` still passes. Tests: `ClaimWarningsTests` and
      `CliTests.Validate_warns_of_a_claim_the_machines_budget_could_never_grant_and_still_passes`.
      `Preflight` does not report it, and nothing shows it on the page. A measured estimate is capped
      at the budget, so only a declared claim is warned of. None is given outside a repository, with
      no data folder, or where the budget cannot be read. Checked against the code by a reader other
      than the author (Sonnet), read-only, 2026-12-02.

### C. Using the queue

- [x] **C1** `StepTools.CallAsync` claims before `ToolProcess.RunShellAsync` and releases in a
      `finally`, so the claim ends when the process ends, whether it exited, timed out or
      was stopped, and records the command's process on the claim (A4a) once it has started. The wait takes `stop.Token`, so `DisposeAsync` is not held by a queued call.
      Tested with a fake queue: released on exit, timeout, stop and a throw.
      `src/Salon.Engine/StepTools.cs:196-250`: `ClaimAsync(..., stop.Token)`, then `RunShellAsync(...,
      held.Attach)`, `Dispose` as soon as the command has ended and again in the `finally`; a stop while
      queued is caught and logged as stopped. `tests/Salon.Engine.Tests/ToolQueueTests.cs`:
      `A_claim_is_taken_for_the_command_attached_and_released_after_a_normal_exit`, `The_claim_is_released_after_a_timeout`,
      `The_claim_is_released_after_a_stop`, `The_claim_is_released_when_telling_the_queue_of_the_command_throws`,
      `The_claim_is_released_when_starting_the_command_throws`,
      `Stopping_a_step_while_a_call_is_queued_ends_the_wait_and_dispose_completes`,
      `A_second_call_waits_while_the_first_holds_and_starts_when_it_is_released`. These are
      `Tier=process` tests.
- [x] **C2** The tool's timeout begins when the command does: a test with a queue that grants
      after a delay longer than the timeout shows the call is not timed out in the wait.
      `ToolProcess.RunShellAsync` starts its clock and `CancelAfter` inside, after the claim;
      `ToolQueueTests.The_tool_timeout_does_not_run_while_the_call_waits` (grant after 1.5 s, timeout 1 s,
      the call completes).
- [x] **C3** The step's timeout does not run out in a wait, as decided in Open (f), tested with the
      fake provider; and a queued call that would pass `MCP_TOOL_TIMEOUT` is answered as decided in
      Open (e) and keeps its place.
  - [x] **C3.1** A step whose driver has a queue and that is offered `build`, `test` or `look` is
        given its own time and `ResourceQueue.LongestWait`, 30 minutes, for the waits of its calls.
        A step with nothing to wait for keeps its own time. Tested with the fake provider, by the
        request's timeout.
  - [x] **C3.2** A call that has waited `ResourceQueue.CallWait`, 5 minutes, without its claim is
        answered that it still waits: its place, how many wait, how long it has waited, and that
        calling the tool again keeps its place. It is recorded as ended `waiting`, and the page shows
        it so. The place stays in the line for the step: the next call of the same kind of command
        (`CommandKinds`) goes on waiting in it, with a `ResourceQueued` of its own. A place granted
        while no call waits on it is held 2 minutes for the call, then let go. Every place is let go
        when the step ends. The harness is told to wait on a call for the tool's time, the call's
        wait and its margin, so a call that is granted late still has its whole time to run.
  - [x] **C3.3** The answer says about how long until the claim is likely granted, where every
        claim held and waiting ahead has a measured run: each queue entry carries how long its
        command is expected to take (the longest of its kind's recent runs), and `QueueForecast`
        in `Salon.Core` plays the line forward against the budget. Where an entry ahead has none,
        the answer gives no estimate.
  - [x] **C3.4** `CLAUDE.md` and `design.md` "Sharing the machine" say that a long wait is answered
        and its place kept, and that a step's time does not count a wait up to the longest.
  Built 2026-12-02 in 9d0e86c, 3b3e33f, aa162b9, fdd57c5 and c39d399; checked against the code by a
  reader other than the author (Sonnet), read-only, the same day: all four done. Mended after that
  reading: a call that takes a place already granted is not shown waiting. `StepTime` lengthens a
  step for `build`, `test` and `look` only, which are the only commands that claim. The forecast
  goes by the budget alone, not by the machine's free memory, so it is "about". The process tier
  passed at fdd57c5.
- [x] **C4** `Driver.RunChecks` claims for each check before it runs, as decided in Open (g), and
      releases when it ends; a check with no claim runs at once. A test shows a second driver's
      check waits for the first's.
      Built outside a salon task; verified by reading. `Driver.cs:738-796`: a check with `claims`
      and a queue is claimed with the task's token, run with `RunShellAsync(..., held.Attach, int.MaxValue)`
      and released in a `finally`; with no claim or no queue the queue is not touched. A timeout is
      exit code -1 with "[The check was stopped after N minutes.]"; stopping the task kills a running check
      and throws, so no `CheckResult` or `StepFinished` is written and the claim is released; a queued
      check ends without starting. Output is not clipped (`int.MaxValue`). `CheckQueueTests`:
      `A_check_claims_attaches_and_releases_after_it_exits`, `A_check_with_no_claim_does_not_touch_the_queue`,
      `A_check_past_its_timeout_is_recorded_as_minus_one_with_the_reason_and_releases`,
      `Stopping_the_task_ends_a_running_check_as_interrupted_and_releases`,
      `Stopping_the_task_ends_a_queued_check_without_starting_it`, `A_check_keeps_all_its_output_and_a_tool_call_clips_it`,
      and for the second driver `A_second_check_waits_for_the_first_to_release` (fake queue) and
      `Two_drivers_sharing_the_queue_file_run_whole_budget_checks_one_after_the_other` (two drivers in one
      process over one real queue file). The timeout's setting is in
      `tests/Salon.Core.Tests/CheckTimeoutConfigTests.cs`.
- [x] **C5** A claim larger than the whole budget fails the call or the check with the message
      from A1 and not a wait, in a test of each.
      Both halves are done and tested. Tool call: `StepTools.cs:196-201` refuses before it logs a start or
      queues, with `ResourceBudget.Refusal`'s message; `ToolQueueTests.A_claim_larger_than_the_budget_is_refused_with_both_numbers_and_not_queued`.
      Check: `Driver.cs:748-752` records the same message as the check's output with exit code -1, and the
      task escalates; `CheckQueueTests.A_claim_larger_than_the_budget_fails_the_check_at_once_with_both_numbers`.
      Both tests use a fake queue with its own budget.
- [x] **C6** A driver made without a data folder (`Driver`'s default) does not queue, and the
      existing driver tests pass unchanged. `Program.NewDriver` hands the queue in beside `Limit`.
      `Driver.Resources` is null unless set (`Driver.cs:101`), and a null queue means no claim in
      `StepTools` and `RunChecks`: `ToolQueueTests.A_driver_with_no_queue_runs_a_claiming_call_at_once` (also
      asserts a new `Driver`'s `Resources` is null) and `CheckQueueTests.A_driver_with_no_queue_runs_a_claiming_check_at_once`.
      `Program.NewDriver` (`Program.cs:319-324`) sets `Resources = NewQueue(SalonHome.Root)` beside `Limit`;
      `ResourceQueueWiringTests` covers `NewQueue`, not `NewDriver` itself. "Existing driver tests pass
      unchanged" is for the test run to show; it was not run or compared here.
- [x] **C7** Two real driver processes on a throwaway repository, each running a check that claims
      the whole budget, run one after the other, not together.
      `tests/Salon.Host.Tests/TwoDriverQueueTests.cs`, `Two_driver_processes_with_whole_budget_checks_run_them_one_after_the_other`
      (`Tier=process`): two `TestRepo`s, each given a `build` check that claims the whole budget
      (`budget.json` of 500 MB and 2 processors, claim of 500 and 2), and two `dotnet <Salon.Cli> task direct
      --provider fake` processes started with the same `SALON_HOME`, so one queue file. The check appends
      `start`, waits about two seconds and appends `end` to one shared file; the test asserts the lines
      are `start, end, start, end` (no overlap), that each wait was at least 1.5 s, that both exit 0 and
      that each task has one passing `build` result. The tests were not run by the reader. Beyond the
      step: it does not assert which task went first.
      `CheckQueueTests.Two_drivers_sharing_the_queue_file_run_whole_budget_checks_one_after_the_other` (two
      drivers in one process) is a lesser test beside it.

### D. The view and the page

- [x] **D1** The log records that a call or a check queued and when its claim was granted;
      old logs fold unchanged. `TaskView` folds them into a `queued` state on `ToolCallView` and on a
      check, with its place and how long it has waited.
      `ResourceQueued` (place, total, claim; `Call` or `Check`) and `ResourceGranted` (`WaitedMs`) in
      `src/Salon.Core/Events.cs`. Both claim sites append them from the callback of
      `IResourceQueue.ClaimAsync(..., queued)`: `StepTools.cs:220-238` and `Driver.RunChecks`
      (`Driver.cs:794-812`). `ResourceQueue.ClaimAsync` (`ResourceQueue.cs:87-147`) calls the callback
      once, the first time the caller is found waiting, never when granted at the first try, so
      nothing is recorded then. `TaskView` (`TaskView.cs:286-318`) sets `ToolCallView.State = queued` with
      `Wait` (`QueueWait`: place, total, since) and `AttemptView.QueuedCheck` (`QueuedCheck`), and a grant,
      a result, the end of the attempt or an escalation clears them. Tests:
      `tests/Salon.Core.Tests/ResourceQueuedViewTests.cs` (queued call and check, granted, ended while
      queued, no queue events, an old log folds the same, JSON round trip);
      `ToolQueueTests.A_call_that_waits_records_its_place_and_then_the_grant_with_the_wait`,
      `A_call_that_does_not_wait_records_neither_event`, `A_cancelled_waiting_call_records_no_grant`,
      `The_real_queue_tells_the_first_time_a_caller_is_found_waiting_and_never_when_granted_at_once`;
      `CheckQueueTests.A_check_that_waits_records_its_place_and_then_the_grant_with_the_wait`,
      `A_check_that_does_not_wait_records_neither_event`, `A_cancelled_waiting_check_records_no_grant`.
      Differences: the place is the one seen at the first look and is not updated as the line moves, so the
      page's "place in line" is the place when the wait began; the wait's length is shown from `Since`.
- [ ] **D2** The task's page shows "waiting for resources" with the place in line and what is
      held by whom (task and size), and shows it as waiting, not as failed or running. A step's
      status in `WorldView` is not failed because of a wait.
      Not ticked: partly done. Done: `StepDetail.razor` shows a queued call (`li.salon-tool.queued.waiting`,
      "⏳ Waiting for resources, 2nd in line of 4, 40 s", from `CallState` and `WaitText`) and a queued check
      (`p.check.queued.waiting`, `role="status"`), neither with the `failed` or `running` class;
      `WorldNode.WaitingFor` ("waiting for resources", `WorldView.cs:270`) is set only on a step that is still
      `Running`, so the step's state stays `Running` and is not failed or waiting on the user, and
      `WorldSession.SpokenName` adds ", waiting for resources". Tests: `tests/Salon.UI.Tests/QueuedStepDetailTests.cs`
      (place, total and time; marked waiting and never failed or running; time as of the render; granted
      reads running; a queued check; an old task renders as before; the spoken name) and
      `tests/Salon.Core.Tests/QueuedWorldViewTests.cs` (a queued check or call is waiting and still running,
      a grant or the end clears it). Not done: `StepDetail.razor` shows nothing of what is held by whom.
      That is shown only by the machine block (`MachineBlock.razor`, D4), which is in the sidebar of every
      page (`Sidebar.razor`, `MainLayout.razor`), is hidden when the sidebar is collapsed, and is
      not part of the task's page or of a step. It shows holders and waiters by task and size
      for the machine, not for one task's wait. Either the task's page shows it, or the step is cut to what
      the page shows.
- [x] **D3** A mock scene (`serve --mock <scene>`) has a task that waits behind two others.
      `src/Salon.Mock/Scenes.cs:81,154-176`: the scene `queue` has three tasks of one repository, two with
      a `build` check holding the machine and the third with a check queued at place 3 of 3, granted
      when the first ends, then finished; `MockTask.Queue` and `Grant` append real `ResourceQueued`
      and `ResourceGranted` events, and `MockMachineFeed` (`Program.MockApp`, `Program.cs:202`) gives
      the sidebar's machine block two held and one waiting, from `MockWorld`. Tests:
      `tests/Salon.UI.Tests/QueueSceneTests.cs` (the scene is listed and the others unchanged; the third is
      queued at the third place; it reads waiting for resources in the world; it is granted and finishes;
      the machine shows two held and one waiting with sizes and names; the block renders). Not in this
      repository's `CLAUDE.md`, whose scene list lacks `queue`; that file is not for this plan to edit.
- [x] **D4** The host reads the queue file for a view of the machine: what is held, by which
      task, what waits. It is read-only and tolerates a missing file.
      `src/Salon.Host/MachineFeed.cs` (a `BackgroundService`, registered as `IMachineFeed` in
      `HostApp.cs:81`) reads `budget.json` through `MachineBudget.Read` and the queue through
      `ResourceQueue.Read` every second, names each entry's task from `ITaskFeed`, and builds a
      `MachineView` (`src/Salon.UI/IMachineFeed.cs`: totals, used, `Claims`, `Waiters`, `Problem`).
      It never writes: `ResourceQueue.Read` and `Stamp` take no lock and open the file `FileShare.ReadWrite`,
      `Clean` drops dead processes from the returned view only, and the only writer, `Change`, is called by
      `ClaimAsync` and `Release`; `MachineBudget` only reads. A missing file is an empty view
      (`ReadState` returns empty on not found; the view is `Idle`). A file that cannot be understood becomes
      the view's `Problem`. `MachineBlock.razor` (shown by `Sidebar.razor` when not collapsed) lists
      Holding and Waiting with task, step, size and since. Tests: `tests/Salon.Host.Tests/MachineFeedTests.cs`
      (`A_missing_file_is_an_idle_queue`, `An_empty_queue_is_idle`, `Claims_and_waiters_show_in_order_with_names_and_sizes`,
      `A_file_that_cannot_be_understood_is_a_problem_naming_it`, `A_claim_whose_process_has_gone_is_not_held`,
      `The_view_changes_when_the_file_changes`, `The_running_feed_notices_a_change_by_itself`,
      `Reading_writes_nothing`, which compares the bytes, write time and folder entries) and
      `tests/Salon.UI.Tests/MachineBlockTests.cs`.
- [ ] **D5** (human) With two real tasks building at once on a small machine, the page shows one
      holding and one waiting, and the second starts when the first's build ends.

### E. Documents

- [x] **E1** `design.md` records the decision and the settled open points, as under "What
      design.md will need".
- [x] **E2** `CLAUDE.md` describes where the budget is kept, how a claim is come by, and that a
      command may wait. `salon.json` of this repository declares no claims: they are measured
      (section F).
- [x] **E3** This plan's open points are each answered, or moved to Stretch, before the plan is
      moved to `plans/done/`.
  E1 to E3 built 2026-12-02: `design.md` §3 "What it shows", §5 "Tools salon gives agents" and §11
  "Sharing the machine" (e903538 and earlier); `CLAUDE.md`'s paragraph on claims (49a19e7, 587130e,
  fdd57c5), whose numbers match the code; this repository's `salon.json` declares no claims. Open
  (b), (c) and (h) were decided by the user the same day, and every other point is settled or in
  Stretch. Checked against the code by a reader other than the author (Sonnet), read-only, the same
  day.

### F. Measured claims

- [x] **F1** `ToolProcess.RunShellAsync` gives the peak memory and the processor time of
      everything the command started. `ToolCallFinished` and a check's record carry them.
      Process-tier test with a command that takes a known amount in a child of its own.
      Built 2026-12-02. On Windows `CommandMeasure` (`src/Salon.Engine/CommandMeasure.cs`) puts the
      command in a job object of its own as soon as it starts, nested in the driver's, and reads the
      job's peak committed memory and its user and kernel time when the command ends;
      `ToolProcessResult.Usage` carries them. `ToolCallFinished` and `CheckResult` record
      `PeakMemoryMb` and `ProcessorMs`, null where nothing was measured. Tests:
      `ToolProcessTests.A_command_is_measured_with_what_a_process_it_started_took_on_windows_and_not_elsewhere`
      (a child of the shell commits 300 MB), and in `CommandRunnerSeamTests` a check's record and
      an agent's call carrying what the runner measured. Left: nothing is measured off Windows; a
      process the command starts before it is put in the job is not counted; the checks run on a
      plan's branch are measured but have no record to carry it; `look` is not measured; a job the
      system refuses leaves the call unmeasured, which its record does not tell from one off Windows.
      Checked against the code by Sonnet, read-only, 2026-12-02; its run of the two test classes passed.
- [x] **F2** In `Salon.Core`, with no I/O: the estimate for a kind of call, of memory and of
      processors, from its recent runs, as settled in Open (l), (m) and (n): a third of the
      budget with no run measured, else the largest of the last five and a quarter. A run's
      processors are its processor time over its duration. A declared claim is used in its
      place. Tests.
      Built 2026-12-02. `ClaimEstimate.Of` and `MeasuredRun` (`src/Salon.Core/ClaimEstimate.cs`),
      rounded up, runs taken oldest first; a declared claim, even an empty one, is returned as given.
      Beyond the step: an estimate is capped at the budget, so a command once measured above it is
      not refused for ever. A run measured at no processor time claims no processors.
      `tests/Salon.Core.Tests/ClaimEstimateTests.cs`. Checked against the code by Sonnet, read-only,
      2026-12-02; its run of the tests passed.
- [x] **F3** The machine keeps the recent runs of each kind of call in each repository, their
      peak memory and processors, in the data folder under the queue's lock: `build`, `test`
      whole, `test` selected, `look`, and each check by name. Tests, with two processes writing at once.
      Built 2026-12-02. `CommandRuns` (`src/Salon.Engine/CommandRuns.cs`) keeps the last five runs of
      each kind in `command-runs.json`, keyed by `Driver.RepositoryKey` and by `CommandKinds`
      (`src/Salon.Core/ClaimEstimate.cs`). A run is kept as processor time and duration, from which
      `MeasuredRun.Processors` is taken. The queue's lock and its write are moved, unchanged, into
      `QueueFiles`, which both use. Tests: `tests/Salon.Engine.Tests/CommandRunsTests.cs`, the two
      writers being `QueueProbe`'s `record` mode. Nothing outside the tests records a run yet: that is
      F5. Checked against the code by Sonnet, read-only, 2026-12-02; its run of the tests passed.
- [x] **F4** The memory a claim is admitted against is what the machine has free, less the
      reserve (a tenth of its memory), less what admitted claims have yet to take up, and never
      above `budget.json`; the processors, the budget's less the estimates of the claims held
      (Decided, 2026-12-02). What a claim has yet to take is its estimate less what its command holds now,
      read live from the command's job, which is given a name for it (Open (o)); a job that
      cannot be read counts its whole estimate.
      The arithmetic is in `Salon.Core` and tested there; the readings are `Salon.Engine`'s.
      Built 2026-12-02. `ResourceBudget.Admitted(held, waiters, memory)` with `HeldClaim` and
      `MemoryReading` (`src/Salon.Core/ResourceBudget.cs`); `IMachineReadings` and
      `MachineReadings.Live` (`src/Salon.Engine/MachineReadings.cs`: free memory from the system on
      Windows and from `/proc/meminfo` on Linux); a command's job is named `CommandMeasure.NameFor`
      its claim's id, and `CommandMeasure.HoldsMb` sums the committed memory of the job's processes.
      The queue is given readings by `Program.NewQueue` and by the server's plan checks; a queue
      given none admits by the budget alone, as before. Beyond the step: with nothing held, the first
      waiter is not kept by free memory, which salon cannot wait to be given back. Left: a `look`
      call's job is not named, so it counts its whole estimate. Tests: `ResourceBudgetTests`,
      `ResourceQueueTests` (a stand-in machine, and the live reading) and
      `ToolProcessTests.A_command_in_a_named_job_is_read_by_that_name_while_it_runs_on_windows_and_not_elsewhere`.
      Checked against the code by Sonnet, read-only, 2026-12-02; its run of the tests passed.
- [x] **F5** `StepTools` and `Driver.RunChecks` claim the estimate where nothing is declared,
      and record the peak when the command ends. Tests with a queue that starts nothing, and
      one with two real drivers whose second command waits for the first's memory.
      Built 2026-12-02. `MeasuredClaims` (`src/Salon.Engine/MeasuredClaims.cs`) gives the claim,
      declared or estimated from `ResourceQueue.Runs`, and records a command that ran to its end
      and was measured; runs that cannot be read are as none, and a failed record is let go.
      `ToolCommands.DeclaredClaims` tells a claim not declared from `claims: {}`, which claims
      nothing. `CheckRuns.RunAsync` gives its callbacks the claim made, so the log records the
      estimate; the checks on a plan's branch estimate and record as a task's do. Tests:
      `CheckQueueTests` and `ToolQueueTests` (a third of the budget with nothing kept, the estimate
      and a run recorded with one kept, `{}` claiming nothing), `LookToolTests`, and
      `TwoDriverQueueTests.Two_driver_processes_whose_checks_claim_nothing_declared_wait_for_each_others_measured_memory`.
      Left: a `look` call is not measured, so it always claims a third of the budget.
      Checked against the code by Sonnet, read-only, 2026-12-02.
- [x] **F6** The host's view of the machine gives, for each claim held, the estimate and
      what the command holds now. Test.
      Built 2026-12-02. `MachineEntry.HoldsMb` (`src/Salon.UI/IMachineFeed.cs`), read by
      `MachineFeed` through `MachineReadings.Live` for each claim held; the machine block shows
      "700 of 2048 MB", with the tip "Held now, of the claim". Tests: `MachineFeedTests` and
      `MachineBlockTests`. A look's job is not named, so a held look shows no reading. Checked
      against the code by Sonnet, read-only, 2026-12-02.
- [x] **F7** `CLAUDE.md` and `design.md` say how a claim is come by.
      Built 2026-12-02: a paragraph in `CLAUDE.md` after `running`, and "Sharing the machine" in
      `design.md` section 11, saying too that a look and every command off Windows are not
      measured. Checked against the code by Sonnet, read-only, 2026-12-02, after a first reading
      found look described as measured.
- [ ] **F8** (human, spends) Two real tasks on this repository test at once with no claim
      declared, and one waits for the other.

### Stretch

- [x] **S1** Calibration. Taken into section F on 2026-12-01: the measurement is the claim,
      not a suggestion.
- [ ] **S2** Named exclusive resources (Open (a)).
- [ ] **S3** Bounded jumping of small claims (Open (d)).
- [ ] **S4** A limit on tasks running at once (`SAL-PL-5-ideation-and-suggestions.md` open point 6),
      beside the queue.
