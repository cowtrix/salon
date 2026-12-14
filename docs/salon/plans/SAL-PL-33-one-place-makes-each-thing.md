# One place makes each thing

Salon's programs are put together in one place each, from a service container, and the tests stop
starting git and `salon` where that is not what they test. The person, 2026-12-14: "we should
absolutely seek to use real git in our testing as little as possible (we see demonstrably that it
is too high a load on this machine)". Of `Program.SourceControl`, the same day: "this should really
be a seam for dependency injection, not a hardcoded thing. The existence of this pattern at all
makes me think that we have not taken dependency injection seriously enough in our architecture."

On 2026-12-14 the process tier took 12 min 29 s for Core's 79 tests and 24 min 46 s for the
engine's 402, before the host tests; it took 8 min 25 s on 2026-11-29. Starting a program stalled
by 0.6 s or more about four times in ten that day. So the measure of this plan is the number of
programs the tests start, and not minutes alone.

Territory: src/**, tests/**, Directory.Packages.props, AGENTS.md, docs/salon/design.md, docs/salon/plans/test_tiers_plan.md

## What is there already

- **The command line.** `Program` (`src/Salon.Cli/Program.cs`) matches its arguments by hand. It
  holds `Program.SourceControl`, a static `GitSourceControl`, which `MachineCommands.cs` and
  `EvalCommand.cs` also read. It takes the working folder from `Directory.GetCurrentDirectory()`,
  writes to `Console`, and reads the data folder from `SalonHome.Root`. `PlanCheck`,
  `CommitCommand` and `FrictionCommand` are static and are passed the source control.
  `EvalCommand.cs` also starts `git` itself.
- **The one container.** `HostApp` (`src/Salon.Host/HostApp.cs`) is the only code that registers
  services. `HostApp.Build` and `HostApp.RunAsync` take an `ISourceControl` from the caller.
  Inside, `HostApp` gives `TimeProvider.System` to `UsageFeed` and makes `ResourceQueue`s in
  lambdas.
- **Defaults in the engine.** `Driver` requires source control, but falls back to the system clock
  and makes its own `ShellCommandRunner`, `PageLooker` and `SpendingLimit`. `StepTools` makes a
  runner and a looker where none is given. `PlanBranches` makes a runner. `ConversationHost`,
  `Driver`, `OwnerNews`, `PlanBranches`, `PlanScheduler`, `ResourceQueue`, `SpendingLimit`,
  `FolderTaskFeed`, `PlanMoves` and `PlanRunner` accept no clock. `PlanDeclines`, `PlanLandings`,
  `PlanSummaries` and `PlanCheck` make a `SpendingLimit` where none is given.
- **The engine and git.** `Salon.Engine` references no git project, and `Git.cs` is gone.
  `DriverSourceControlSourceTests` and `ProcessSourceTests` scan the engine's source.
- **Tests of the server.** Host tests call `HostApp.Build` with `RealGit.Source`. Their comments
  say that the built server takes no other source control, which is no longer so.
  `SimulatedHost.cs` builds a `FolderTaskFeed` over the simulation, with a clock that holds no
  answer about branches.
- **Tests of the program.** A started `salon` always uses git, and the simulation keeps its
  commits in one process's memory. `TaskLauncher` is given the program it starts. `StubSalon`
  prints its arguments, exits as told and can hold a check open.
- **Tiers.** `TestTierTests` fails a test with no `Tier` that reaches `Process.Start`,
  `HostApp.Build`, `new TaskLauncher` and the like. A server built in a test stays in the
  `process` tier.

## Decided

- **Real git as little as possible.** The person, 2026-12-14: "we should absolutely seek to use
  real git in our testing as little as possible".
- **A seam, not a hard-coded thing.** The person, 2026-12-14, of `Program.SourceControl`: "this
  should really be a seam for dependency injection, not a hardcoded thing."
- **A service container.** The person, 2026-12-14: "This sounds like a "service container" type
  pattern. Worth doing asap, as it will unblock a lot of future development."
- **One place for each program.** The request of 2026-12-14: one place in each program makes the
  source control, command runner, clock, provider, queue and the like, and registers them in a
  container. "Nothing else makes one." A class names what it needs in its constructor and never
  takes the container.
- **No silent defaults.** The request of 2026-12-14: what a class needs is required, a scan of the
  source holds both rules, and `AGENTS.md` and `docs/salon/design.md` state them.
- **Classes where a chain gets shorter.** The request of 2026-12-14: what is passed from static
  method to static method becomes classes given their dependencies once; pure functions stay
  static.
- **The counts are held.** The request of 2026-12-14: a test holds how many tests, or classes, may
  use real git and real `salon`, and a behaviour that loses its real run is said in the step.
- **Small steps.** The request of 2026-12-14: each step leaves salon building, its tests passing
  and its behaviour unchanged. `Driver.cs` is not split beyond what its dependencies need.

## The author's choices

- **Servers move first.** `HostApp.Build` already takes source control, so SAL-PL-33a needs no
  new seam and makes the process tier smaller at once.
- **`Salon.Core` stays as it is.** `Salon.Core` does no I/O and knows no container. `Salon.Cli`
  is a web program, so `Salon.Cli` needs no new reference for a container.
- **SAL-PL-31 comes after this plan.** SAL-PL-31a now waits on SAL-PL-33e. SAL-PL-32 already
  waits on SAL-PL-31.
- **The open steps of `test_tiers_plan.md`.** B2 is already done, since `Git.cs` is gone. B3's
  engine half is done, and SAL-PL-33b does the program's half. SAL-PL-33d does B5. SAL-PL-21 did
  D1, D5 and most of D2; SAL-PL-33a and SAL-PL-33c do the rest of D2. D3 asks for no work. D4, a
  ceiling of threads set by measuring, is not part of this plan.

## Open

**Choice 35 of SAL-TK-381: Who registers the engine's types.** Either `Salon.Engine` registers its
own types, or each program does. The steps that register the engine's types, such as
`PageLooker` and `SpendingLimit`, require those types of their users and turn chains of static
methods into classes wait for this answer, and are not written yet.

**Choice 36 of SAL-TK-381: Which real git runs remain.** The step that holds the number of tests
on real git, and the moving of the engine's tests that are still on git, wait for this answer, and
are not written yet.

**Choice 37 of SAL-TK-381: Which real salon runs remain.** The steps that move launching and
handing over to a stand-in, and that hold the number of real runs, wait for this answer, and are
not written yet.

## Steps

- [ ] [[a]] {after SAL-PL-30k} **Built servers run on the simulation.** In `tests/Salon.Host.Tests`,
  each test that calls `HostApp.Build` over a repository only to have something to serve uses
  `SimulatedTestRepo` and its source control in place of `TestRepo` and `RealGit.Source`. Such
  tests are in `HostTests`, `UsageHostTests`, `FolderHostTests`, `DeskHostBuildTests`,
  `DeskPageTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests` and `PlanMovesHostTests`. A
  test that also starts `salon`, or uses `MachineCommands`, stays as it is. The tests keep the
  `process` mark, because a server is still started, and the comments that say the server takes
  no other source control go. Where a test needs the server to see a changed branch at once,
  `src/Salon.Host/HostApp.cs` takes from the caller the clock that `FolderTaskFeed` holds branch
  answers by. The step is correct when no test listed here as moved starts `git`, and each moved
  test still fails for the fault the test caught before.

- [ ] [[b]] {after a; large} **One place puts `salon` together.** A new file in `src/Salon.Cli`
  defines the program's container. The container registers the source control, the clock, the
  data folder, the working folder, the output and error writers and the provider's maker.
  `Program`, `MachineCommands`, `EvalCommand`, `PlanCheck`, `CommitCommand` and `FrictionCommand`
  are given these things in constructors, and `Program.SourceControl` is gone. Static methods
  that only pass source control, folder or writer along become methods of such a class. No class
  outside the new file takes `IServiceProvider`. `salon` does what it did before, which the
  existing tests of the program show.

- [ ] [[c]] {after b; large} **Commands that start nothing run in a test.** `Salon.Cli` offers a
  way to run a command line in the caller's process with a container that the caller gives, which
  uses no process-wide working folder, console or `SALON_HOME`. The tests of commands that start
  no process, such as those of `salon repos`, the plan commands, `validate` and the refusals of
  usage, run that way on the simulation in the first tier. The tests are in
  `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`. A command that no real run covers
  afterwards is named in the step's account. A test fails where a command reads the process's
  working folder or writes to `Console` in place of what the command was given. The step notes
  under D2 of `docs/salon/plans/test_tiers_plan.md` what moved.

- [ ] [[d]] {after c; large} **What a class needs is required.** No constructor or method in
  `src` falls back where the caller leaves out a clock, a command runner, a provider or source
  control: each is a required parameter, so that leaving one out does not compile. The single
  place of each program makes them, and `ICommandRunner` and `ShellCommandRunner` in
  `src/Salon.Engine` are made visible to those places. A test beside
  `DriverSourceControlSourceTests` scans `src` and fails where code outside those places makes one
  of these things or reads `TimeProvider.System`, and where a class takes `IServiceProvider`. The
  simulation, the mock and the launcher are excepted only where the test names the file and says
  why. `AGENTS.md` states both rules under "Invariants", and section 5 of `docs/salon/design.md`
  states both. The step marks B5 of `docs/salon/plans/test_tiers_plan.md` with what now holds.

- [ ] [[e]] {after d; gate} **The person looks it over.** The work so far lands, and the person
  sees where each program is put together and which tests still start a program.
