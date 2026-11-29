# An installed build, and tasks driven from the page

Status: in progress, 2026-11-25. Read cold once (Opus, 10 findings: buildable with changes)
and revised from it; the revision has not been read cold. Sections A and B are verified: A1, A5 and B0 to B3 by
Sonnet, A2, A3 and A4 by Opus (A2 and A4 at the third round, the first two finding tests
missing more than faults). C1, C2, C3 and C6 are verified by Opus, C4 and C5
by Sonnet at a second round. Every step but C7 is ticked. C7 is the human's.

## Goal

Salon's own work goes through an installed copy of salon, started and decided from the page.
This is stage 2 of the bootstrap ladder (`design.md` section 14) and the first two steps of
the build order in section 11, "Installing and updating".

When this plan is done:

- `salon install` puts a build of a chosen commit into its own version folder and makes it
  current. Running salon no longer needs the source tree or a build of it.
- Two processes cannot drive the same task.
- A task can be started, and a gate decided, from the page. The task carries on if the page,
  or the server behind it, is closed.

## Not in this plan

- Starting at logon, the tray icon and notifications.
- A service that watches several repositories. `salon serve` still serves the repository it
  is started in.
- The update flow: restart on a new version, the health check, going back.
- Stopping a running step or task from the page. Decided in `design.md` section 14 that it
  asks first; it needs a channel to the task's process that is not designed.
- Resuming a paused task on a newer version than the one that started it. A task here stays on
  its own version, which is kept.
- Removing old versions.

## Current state

- Salon is run with `dotnet run --project src/Salon.Cli`, from the working tree. A task on
  salon's own repository therefore executes the code being edited, which section 14 forbids.
- A published `Salon.Cli` cannot serve at all. `dotnet publish src/Salon.Cli` produces no
  `wwwroot` and no static assets manifest, and `salon serve` from it exits with code 4
  ("The static resources manifest file ... was not found"). Publishing `Salon.Host` does
  produce both, and copying them beside the published CLI makes it serve the stylesheet and
  the Blazor script (observed in the cold read).
- A running `salon serve` holds the build output open, so the tree cannot be built.
- `salon task` drives a task in the foreground and ends with it. `salon resume` and
  `salon decide` each build a driver from `task.json`, and `decide` goes on to drive the rest
  of the task, so it can last as long as `task` does. Nothing stops two of them working on one
  task at once.
- `StartAsync` refuses a task whose folder exists and deletes the folder when starting fails.
  `TaskOptions.TaskId` exists; `salon task` has no flag for it.
- The page is read-only and is Interactive Server throughout: every action is a handler on
  the SignalR circuit, not an HTTP request of its own. What protects it is the origin rule on
  `/_blazor` and host filtering. A request with no `Origin` header is let through.
- A gate shows the `salon decide` command to type.
- `task.json` records the provider and its options, not the version of salon.
- The fake provider cannot be made to wait, so no test can hold a driver in the middle of a
  step.

## Design

### Versions

- **Where.** Data lives in `salon/` under the user's local application data folder:
  `versions/<version>/` holds one published build each, and `current` is a one-line file
  naming the version in use. `SALON_HOME` names another folder, for tests. Checks and tools
  do not inherit `SALON_` variables, so the server passes it on by hand to what it launches.
- **A version's name** is the first 12 characters of the commit hash, a fixed length so the
  same commit always gets the same name.
- **A build knows its version.** `salon install` passes it to the publish, which embeds it in
  the assembly. A build from the source tree is version `dev`.
- **`salon install [<commit>]`** (default `HEAD`):
  1. Takes `install.lock` in the data folder, so two installs do not overlap.
  2. If `versions/<version>/` exists with its `complete` marker, only moves `current`.
  3. Otherwise exports the commit with `git archive` to a temporary folder (no worktree is
     registered), publishes `Salon.Cli` from it into `versions/.staging-<random>/`, and
     checks the staged build: `salon validate direct`, and a request to `salon serve` for
     the page, the stylesheet and the script.
  4. Writes `complete` last, renames the staging folder to `versions/<version>/`, then
     replaces `current` through a temporary file and a move.
  5. Removes the export and any staging folder, whatever happened.
- Uncommitted changes are never installed, since the build comes from the commit. Installing
  `HEAD` from a tree with uncommitted changes says so in one line and carries on.
- **Publishing carries the page's assets.** `Salon.Cli` is a web SDK project, so its publish
  includes `wwwroot` and a list of the page's files named for the executable. The host uses
  its own list when a build output has one and the executable's otherwise.
- **The launcher**, `salon` on the user's path, reads `current` (sharing the file with a
  writer) and starts `versions/<current>/salon` with the same arguments. Open question 1.
- **A task stays on its version.** `task.json` gains `version`.
  - `decide` and `resume` read `task.json` before taking the lock. When the task's version is
    another installed one, they start that version with the same arguments, wait for it, and
    pass on its output and exit code. When it is not installed, they refuse and name it.
  - A task with no version, or version `dev`, is driven by whichever build is asked.
  - A `dev` build never hands over: it is the source tree at work.

### One driver per task

- **The lock.** A driver holds `task.lock` in the task folder open, shared with nobody, from
  before it reads the log until it returns. The operating system releases it when the
  process ends, however it ends (observed on Windows in the cold read).
- **The owner file.** Nobody else can read a file held that way, so after taking the lock the
  driver writes its process id and start time to `task.owner`, which anyone may read. The
  refusal message and the monitor both use it: "task X is being driven by process N since T".
  The monitor never opens `task.lock`. A task has a driver when the process in `task.owner` is
  alive with that start time.
- **Starting a task** changes order: create the folder, take the lock, then write. A task
  exists when its `workflow.json` does, not when its folder does. When starting fails, the
  lock is released before the folder is removed.
- **A driver's children die with it.** On Windows `task`, `resume` and `decide` put
  themselves in a job object that ends its processes when the driver ends, so a killed
  driver does not leave an agent editing a worktree. Elsewhere this is a known limit.

### Tasks from the page

- **The server never drives a task.** It starts its own build again as a process, by path and
  with an argument list, never through the launcher or a shell. A decision on a task of
  another build is handed on by that process, as for a command typed in a terminal (A4).
- **Detached.** `salon --detached task|resume|decide ...` is for a caller that will not wait.
  The caller gives it pipes, never its own handles, and no window. Once it holds the lock
  and the task can be read, it prints one line, `driving <task id>`, and from then on writes
  its output to `driver.out` in the task folder, appending under a header with the time and
  command. It does not touch the pipes again. The caller waits up to a minute for that line
  or for the process to end, then lets go. If the process ended first, its error output is
  the message shown on the page.
- **`salon start <workflow> --description ...`** does from a terminal what the page's form does, and
  returns once the task is under way.
- On Windows a process started with pipes of its own still inherits the starter's own input
  and output handles unless they are marked otherwise, and a reader of the starter's output
  would then wait for the task. The starter marks them before it starts anything. A test
  found this.
- `driver.out` is written by the driving process while it holds the lock, so the rule that
  only the driver writes under `tasks/` holds. A driver that is refused writes nothing there.
- **Starting a task**: a form with the description, the workflow and the budget.
  - The workflow is chosen from a list the server made: the built-in names, and files under
    `docs/salon/workflows/` passed on as full paths.
  - The description goes in a file in a temporary folder the server owns (`--description-file`, added if
    absent), not on the command line, and is removed once the task has started.
  - The task chooses its id as before and gives it in the `driving` line; the page goes to
    the task when that arrives, and the host reads the task folders again first so the task is
    there to show. `salon task --task-id` exists for tests and scripts.
- **Deciding a gate**: approve and reject, with a reason. Reject asks first, with the task and
  step named, since it ends the task. Approve does not ask. Open question 3.
- **How the requests arrive.** Start and decide are handlers on the page's circuit that call
  `ITaskCommands`. There are no new HTTP endpoints, and antiforgery tokens play no part: the
  circuit is protected by the origin rule that already exists and is already tested.
- **Who can reach them.** Any program on the machine that sends no `Origin` header can open
  a circuit, including one run by another user of the machine. Until now that exposed
  reading. With this plan it lets them start tasks and approve gates as the owner. Salon
  assumes a machine with one user, where such a program could do the same without salon
  (open question 4).
- `ITaskFeed` stays read-only. `ITaskCommands` carries start and decide; `Salon.UI` depends on
  it. `Salon.Host` still writes no file and starts no process, as its source test demands:
  the implementation that launches the CLI lives in `Salon.Cli` and is handed to the host.
- The provider for a task started from the page comes from `salon.json`: `provider`
  (default `claude-code`) and `providerOptions`, a map handed to it as options, such as
  `claude-path`. Open question 2.
- A host given no commands shows the pages as before, with the commands to type.

## Steps

A step is ticked only after a fresh-context verifier on a different model has checked it.
Tests that publish do so from an exported copy with its own output folders, never from the
tree the tests are running in. They take about a minute each and carry the trait
`Speed=slow`, so `dotnet test --filter "Speed!=slow"` leaves them out.

### A. Installed build

- [x] A1. A published `Salon.Cli` serves the page, its stylesheet and the Blazor script. A
      test publishes an exported copy to a temporary folder and requests all three.
- [x] A2. `salon install` as designed. Tests, all under a `SALON_HOME` of their own: a commit
      installs and becomes current; a commit that does not build leaves `current` and
      `versions/` as they were; a version folder without `complete` is rebuilt; installing an
      existing version only moves the pointer; a second install at the same time waits or is
      refused; nothing is left registered in the repository's `.git`.
- [x] A3. The launcher starts the current version, passes arguments through unchanged
      (quotes, `%`, `^`), passes the exit code back, leaves Ctrl+C to the child, and says what
      to do when nothing is installed.
- [x] A4. A build knows its version; `task.json` records it. `decide` and `resume` hand over
      to the task's version, refuse when it is not installed, and do neither for a task with no
      version, a `dev` task, or from a `dev` build. One test each.
- [x] A5. `CLAUDE.md` says how salon is installed and that salon's own tasks use the
      installed build.

### B. One driver per task

- [x] B0. A task can be held in the middle of a step by a test: a check command that waits
      for a file to appear.
- [x] B1. `task`, `resume` and `decide` take the lock and write `task.owner`. A second process
      is refused with the holder named, and changes nothing. A task whose start fails leaves
      no folder. Tests start two real processes.
- [x] B2. A lock held by a process that was killed does not block the next driver, and on
      Windows the killed driver's child process is gone. A test kills the holder and resumes.
- [x] B3. The monitor shows whether a task that is not finished has a driver, from
      `task.owner`, with the value supplied by the host.

### C. From the page

- [x] C1. `salon task` takes `--task-id` and `--description-file`. A driver started with `--detached`
      prints `driving <id>` once it holds the lock and writes to `driver.out` from then on.
- [x] C2. `ITaskCommands` and its implementation in `Salon.Cli`: this build is started again by
      path, the `driving` line or the failure message comes back, a workflow not on the list is
      refused, and a description with quotes and shell characters arrives unchanged in the log.
- [x] C3. A task started this way outlives its starter. A test runs `salon start` as its own
      process, which ends while the task is held in mid-step; the task is then released and
      reaches its gate. (No test presses the page's button in a real server and then kills
      the server: the server starts tasks through the same code, and a button over the
      page's connection cannot be pressed without a browser.)
- [x] C4. The start form, tested with a stand-in for `ITaskCommands`: a task starts and the
      page goes to it; a blank description is refused; a failure to start shows its message.
- [x] C5. Approve and reject on a gate, tested the same way: reject asks first; each decision
      is passed on once; a refusal by the lock shows its message. One test through the real
      host implementation for each decision reaching the log.
- [x] C6. `design.md` states that salon assumes a machine with one user, and what another
      program on the machine can do through the page.
- [ ] C7. One real task on salon's own repository, started and approved from the page, on an
      installed build. Done by the human; it spends real tokens.

## Known limits

- A detached decision handed to an installed build from before `--detached` existed fails
  with that build's usage text. No such build exists yet.
- A process that hands a task over waits for the other build until the task ends, holding
  nothing.
- A starter that is killed, or that gives up after a minute, leaves the description in a folder of
  its own in the temporary folder, readable by the owner. A later start removes those more
  than an hour old.
- `driver.out` records each command line, with the reason given for a decision.
- `SalonConfig.Provider` in `Salon.Core` defaults to the name `claude-code`. It is a name in
  a setting, not a reference to the provider.
- An address in a settings file beside the executable reaches Kestrel's list of addresses,
  though the app's own settings hold none. Kestrel sets it aside and the server still
  listens on this machine only, which is checked after it starts. Found while verifying A1;
  it is so for a build output too and is older than this plan. The cause is not found.
- A server that is itself inside a job object which ends its processes on close (some tool
  harnesses do this) takes its tasks with it.
- Locks and the death of a driver's children are checked on Windows only.
- A terminal that was open before the launcher was put on the path does not see it.
- The launcher is installed when `bin` has none and is not replaced after that. To replace
  it, delete `bin` and install again, through `dotnet run --project src/Salon.Cli -- install`
  or a version's own executable, since `salon` is gone meanwhile. While `bin` is missing,
  an install of a version that is already built still exports the commit, to build the
  launcher.
- No test sends Ctrl+C to the launcher. The verifier of A3 sent one by hand: the version
  handled it and the launcher returned its exit code.
- An install that is killed leaves its staging folder and its export, both in the data
  folder. The next install clears them. On Windows the build and the server it started end
  with it.
- Where the system does not say when a process started, a driver is recognised by its
  process id alone.
- A second driver that arrives in the moment between the first taking the lock and writing
  its name is told "another process" after half a second of looking.
- The install tests share one installed build, so one real failure can show as several.
- A relative `SALON_HOME` is taken from the folder a command runs in.
- On Linux and macOS nothing here has been run. The line printed for the path lasts for one
  shell, and a signal sent to the launcher alone does not reach the version it started.

## Open questions

Discussed one at a time. Each answer is written under its question, with the date.

1. **The launcher.** Proposed: a small .NET executable that reads `current`, starts that
   version, leaves Ctrl+C to it and returns its exit code. `salon install` puts it in
   `salon/bin` and prints the line that adds that folder to the path. The alternatives: a
   `.cmd` file, which is a shell, alters `%` and `^` in a description and asks "Terminate batch
   job?" on Ctrl+C; or `dotnet tool install`, which is simpler and gives no side-by-side
   versions. Blocks: A3.
   Status: **answered 2026-11-25.** A small .NET executable, as proposed.
2. **Which provider a task from the page uses.** Proposed: a `provider` setting in
   `salon.json`. Blocks: C2.
   Status: **answered 2026-11-25.** A `provider` setting in `salon.json`, as proposed.
3. **Whether approve should also ask first.** Proposed: no; it is the common action and the
   merge that follows is still the human's. Blocks: C5.
   Status: **answered 2026-11-25.** No; only reject asks.
4. **Other programs and users on the machine.** Proposed: `salon serve` makes a secret when
   it starts, puts it in the address it prints, keeps it in a cookie, and refuses a circuit
   without it. The alternative is to state that salon assumes a machine with one user and
   leave it. Blocks: C6.
   Status: **answered 2026-11-25.** Salon assumes a machine with one user. Nothing is built;
   the assumption is written into `design.md`.
