# An installed build, and runs driven from the page

Status: draft, 2026-11-25. Not yet read cold by a verifier. Nothing is built. Starts after
`agent_tools_plan.md` is finished.

## Goal

Salon's own work goes through an installed copy of salon, started and decided from the page.
This is stage 2 of the bootstrap ladder (`design.md` section 14) and the first two steps of
the build order in section 11, "Installing and updating".

When this plan is done:

- `salon install` puts a build of a chosen commit into its own version folder and makes it
  current. Running salon no longer needs the source tree or a build of it.
- Two processes cannot drive the same run.
- A run can be started, and a gate decided, from the page. The run carries on if the page,
  or the server behind it, is closed.

## Not in this plan

- Starting at logon, the tray icon and notifications.
- A service that watches several repositories. `salon serve` still serves the repository it
  is started in.
- The update flow: restart on a new version, the health check, going back.
- Stopping a running step or run from the page. Decided in `design.md` section 14 that it
  asks first; it needs a channel to the run's process that is not designed.
- Resuming a paused run on a newer version than the one that started it. A run here stays on
  its own version, which is kept.

## Current state

- Salon is run with `dotnet run --project src/Salon.Cli`, from the working tree. A run on
  salon's own repository therefore executes the code being edited, which section 14 forbids.
- `dotnet publish` does not carry the page's stylesheet and script: the server takes them
  from the build output through static web assets.
- A running `salon serve` holds the build output open, so the tree cannot be built.
- `salon run` drives a run in the foreground and ends with it. `salon decide` and
  `salon resume` each build a driver for the run from `run.json`. Nothing stops two of them
  working on one run at once.
- The page is read-only. A gate shows the `salon decide` command to type.
- `run.json` records the provider and its options, not the version of salon.

## Design

### Versions

- Data lives under the user's local application data folder, in `salon/`:
  `versions/<version>/` holds one published build each, and `current` is a one-line file
  naming the version in use.
- A version is named by the commit it was built from: the short hash, with `-dirty` never
  allowed. `salon install` refuses a tree with uncommitted changes.
- `salon install [<commit>]` (default `HEAD`): checks the commit out to a temporary worktree,
  publishes `Salon.Cli` from it into `versions/<version>/`, runs the installed
  `salon validate direct` and a request to an installed `salon serve` as a check, and only
  then writes `current`. A version folder that already exists is left alone and made current.
- The published build carries the page's assets, and a test proves it by serving the
  stylesheet from a published copy.
- A small launcher on the user's path, `salon`, starts `versions/<current>/salon` with the
  same arguments. It is installed once and changes rarely. Open question 1.
- `run.json` gains `version`. `decide` and `resume` for a run are carried out by that
  version when it is installed, and refuse with a clear message when it is not.

### One driver per run

- A driver takes `run.lock` in the run folder before it reads the log, and holds it until it
  returns. The lock is an open file handle that excludes others, with the process id and
  start time written in it for the message.
- A second driver is refused: "run X is being driven by process N since T".
- A lock left by a process that has died is released by the operating system with the
  handle, so there is nothing stale to clear. The plan verifies this on Windows.

### Runs from the page

- The server starts a run by launching the installed `salon run` as a detached process, with
  its output going to `run.out` in the run folder. It decides a gate by launching
  `salon decide`. It never drives a run itself.
- **Starting a run** from the page: a form with the task, the workflow (built-in names and
  files under `docs/salon/workflows/`), and the budget. The run id is chosen by the server so
  the page can go to the run at once.
- **Deciding a gate**: approve and reject, with a reason. Reject asks first, with the run and
  step named, since it ends the run. Approve does not ask.
- A command that fails to start, or is refused by the lock, shows its message on the page.
- **Safety.** These are the first requests that change anything. They are accepted only from
  the server's own pages (the existing origin rule), only as POST, and only with the
  antiforgery token Blazor already issues. The task text and reason are passed as arguments
  or a file, never through a shell. The workflow is chosen from a list the server made, not a
  path from the page.
- `IRunFeed` stays read-only. A second interface, `IRunCommands`, carries start and decide;
  `Salon.UI` depends on it and `Salon.Host` implements it by launching the CLI.
- The provider for a run started from the page comes from `salon.json` (`provider`, default
  `claude-code`). Open question 2.

## Steps

A step is ticked only after a fresh-context verifier on a different model has checked it.

### A. Installed build

- [ ] A1. A published `Salon.Cli` serves the page with its stylesheet and script. A test
      publishes to a temporary folder and requests both from it.
- [ ] A2. `salon install` builds a version folder from a commit and writes `current` only
      after its checks pass. Tests: a clean tree installs; a dirty tree is refused; a commit
      that does not build leaves `current` as it was; installing an existing version only
      moves the pointer.
- [ ] A3. The launcher starts the current version with its arguments and exit code passed
      through, and says what to do when nothing is installed.
- [ ] A4. `run.json` records the version. `decide` and `resume` from another version hand
      over to the run's own version when installed and refuse when it is not.
- [ ] A5. `CLAUDE.md` says how salon is installed and that salon's own runs use the
      installed build.

### B. One driver per run

- [ ] B1. `run`, `resume` and `decide` take the run's lock. A second process is refused with
      the holder named, and changes nothing. Tests start two real processes.
- [ ] B2. A lock held by a process that was killed does not block the next driver. A test
      kills the holder.
- [ ] B3. The monitor shows whether a run that is not finished has a driver.

### C. From the page

- [ ] C1. `IRunCommands` exists; the host implements it by launching the installed CLI
      detached. A run started this way outlives the server: a test starts one, stops the
      server, and finds the run finished.
- [ ] C2. The start form. Tests: a run starts and the page goes to it; a blank task is
      refused; a failure to start shows its message.
- [ ] C3. Approve and reject on a gate. Reject asks first. Tests: each decision reaches the
      log; a decision on a run someone else is driving shows the lock's message.
- [ ] C4. The safety rules hold, each with a test over HTTP: another origin, a missing
      antiforgery token, a workflow not on the list, a task with shell characters arriving
      unchanged in the log.
- [ ] C5. One real run on salon's own repository, started and approved from the page, on an
      installed build.

## Open questions

Discussed one at a time. Each answer is written under its question, with the date.

1. **The launcher.** Proposed: a small native-looking `salon` on the path that only reads
   `current` and starts that version. The alternative is `dotnet tool install`, which is
   simpler to publish and gives no side-by-side versions. Blocks: A3. Status: open.
2. **Which provider a run from the page uses.** Proposed: a `provider` setting in
   `salon.json`. Blocks: C2. Status: open.
3. **Whether approve should also ask first.** Proposed: no; it is the common action and the
   merge that follows is still the human's. Blocks: C3. Status: open.
