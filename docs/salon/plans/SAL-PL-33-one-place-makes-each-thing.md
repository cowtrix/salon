# Dependency injection, and fewer tests on real git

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
  writes to `Console`, and reads the data folder from `SalonHome.Root`. `Program.Self` and
  `HandOver.Run` start another `salon`. `PlanCheck`, `CommitCommand` and `FrictionCommand` are
  static and are passed the source control. `EvalCommand.cs` and `Installer.cs` also start `git`
  themselves. `Program` calls `McpToolServer.StartAsync` in four places.
- **The containers.** `HostApp` (`src/Salon.Host/HostApp.cs`) registers the server's and the
  page's services. `HostApp.Build` and `HostApp.RunAsync` take an `ISourceControl` from the
  caller. Inside, `HostApp` gives `TimeProvider.System` to `UsageFeed` and makes
  `ResourceQueue`s, `OwnerNews`, `PlanMoves` and `PlanRunner` in lambdas. `McpToolServer`
  (`src/Salon.Tools.Mcp/McpToolServer.cs`) builds a second `WebApplication` to serve the agents'
  tools, and registers the HTTP context accessor and the MCP server there.
- **The page asks the container.** 19 components of `src/Salon.UI` have
  `@inject IServiceProvider Services` and call `GetService` for what a server may not have, such
  as `ITaskCommands`, `IFolders`, the further feeds, `IPageClock` and `PageBuild`. Examples are
  `Layout/CommandBar.razor`, `Pages/UsagePage.razor` and `World/WorldColumn.razor`. The tests in
  `tests/Salon.UI.Tests` register these services one by one.
- **Defaults in the engine.** `Driver` requires source control, but falls back to the system clock
  and makes its own `ShellCommandRunner`, `PageLooker` and `SpendingLimit`. `Driver.DataFolder`,
  `Driver.Resources` and `Driver.Driving` are null unless a caller sets them. `StepTools` makes a
  runner and a looker where none is given. `PlanBranches` makes a runner. `ConversationHost`,
  `Driver`, `OwnerNews`, `PlanBranches`, `PlanScheduler`, `ResourceQueue`, `SpendingLimit`,
  `FolderTaskFeed`, `PlanMoves` and `PlanRunner` accept no clock. `PlanLandings`,
  `PlanSummaries` and `PlanCheck` make a `SpendingLimit` where none is given. `DeskFeed`
  (`src/Salon.Host/DeskFeed.cs`) reads `DateTimeOffset.UtcNow`.
- **The engine makes its own collaborators.** `Driver`, `DeskRoom`, `PlanScheduler`,
  `PlanAddressing`, `OwnerNews` and others make `TaskArchive`, `Catalogue`, `PlanBranches` and
  `SpendingLimit` for a repository's folder where they need one. `TaskEvals`
  (`src/Salon.Eval/TaskEvals.cs`) makes a `Driver` and a `TaskArchive`.
- **`salon eval tasks` and git.** `TaskEvals` also starts `git` itself. `LayOut` makes each
  fixture a repository with `git init`, `config`, `add` and `commit`, and `AnswerAsync` checks out
  the task's branch with `git worktree add --detach`. `IRepository.AddWorkingCopy` adds such a
  checkout, and no member of the source control contract makes a repository. Four `process` tests
  of `EvalTasksCommandTests` (`tests/Salon.Host.Tests`) run real git this way, and their fixture's
  checks and known-answer command are `git` commands too.
- **The engine and git.** `Salon.Engine` references no git project, and `Git.cs` is gone.
  `DriverSourceControlSourceTests` and `ProcessSourceTests` scan the engine's source.
- **Tests of the server.** Host tests call `HostApp.Build` with `RealGit.Source`. Their comments
  say that the built server takes no other source control, which is no longer so.
  `SimulatedHost.cs` builds a `FolderTaskFeed` over the simulation, with a clock that holds no
  answer about branches.
- **Tests of the program.** A started `salon` always uses git, and the simulation keeps its
  commits in one process's memory. `TaskLauncher` is given the program it starts, and so is
  `MachineCommands`. `StubSalon` (`tests/StubSalon/Program.cs`) prints its arguments, exits as
  told and can hold a check open.
- **Test repositories and git.** Each `TestRepo` (`tests/Salon.Engine.Tests/TestRepo.cs`), which
  the host tests compile too, starts `git` six times as it is set up: `init`, three `config`,
  `add` and `commit`. `GitSourceControlFixture.MakeRepository`
  (`tests/Salon.Core.Tests/SourceControl`) starts `git` seven times. `GitProcess`
  (`src/Salon.SourceControl.Git/GitProcess.cs`) and both test helpers start `git` by name.
- **Real runs of a server.** `ServeCommandTests` (`tests/Salon.Host.Tests/ServeTests.cs`) starts
  `salon serve` for each thing the class tests of a server. `PageLookerTests`
  (`tests/Salon.Engine.Tests`) has one test that looks at `serve --mock plans` from the built
  `salon.dll`, and starts no git. `MockPageServer` serves the page's script tests the same way.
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
- **An early step for cheaper git.** The person, 2026-12-14, of a test repository that is copied
  and of salon starting git itself: "Yes, add both to SAL-PL-33 as an early step".
- **Choice 35 of SAL-TK-381: Who registers the engine's types.** Option a (cowtrix, 2026-12-14):
  "The engine registers them". Leads to: `Salon.Engine` holds one registration method and gains a
  package reference to the container's abstractions. A program registers only what differs between
  programs (source control, provider, clock, command runner, data folder). Tests use the same list.
  No engine class takes the container.
- **Choice 36 of SAL-TK-381: Which real git runs remain.** Option a (cowtrix, 2026-12-14): "Git's
  own behaviour, kept". Leads to: Real git stays for the contract suite, the git adapter's tests,
  the comparison of the simulation with git, a small end-to-end set, and each test of what only git
  does: its settings, links, pruned commits, merging by lines, branch names that clash by prefix,
  the catalogue under git's reset and clean. A scan holds the number of such classes. The page
  timing test moves to the simulation and no longer compares with its earlier times.
- **Choice 37 of SAL-TK-381: Which real salon runs remain.** Option a (cowtrix, 2026-12-14): "A few
  real runs, on git". Leads to: One real run for each thing only a second process shows: a command
  returns while its task goes on, the task lock and stopping a task across processes, two drivers
  sharing one queue, the server starting and refusing a second one, one whole run from the server to
  a landed task, and the page's script tests (which use no git). Launching and handing over
  elsewhere go to a stand-in program.

## The author's choices

- **Tests move first.** `HostApp.Build` already takes source control, so SAL-PL-33a needs no new
  seam. SAL-PL-33a to SAL-PL-33f make the process tier smaller, and the gate SAL-PL-33g lands
  them before the engine is rearranged.
- **No git process shared between tests.** A shared process was considered and not chosen. Git
  has no general mode that stays running, only single commands that do, such as
  `cat-file --batch`, and each is tied to one repository, while each test has its own.
- **A template for each test process.** Each test project runs as a process of its own, so each
  process makes its own template and none reads another's half-made one. `Installer`,
  `EvalCommand` and `TaskEvals` make few `git` calls and go on starting `git` by name.
- **Factories for what is made per folder.** `TaskArchive`, `Catalogue`, `PlanBranches`,
  `SpendingLimit` and `Driver` each belong to one repository's folder, so a container cannot hold
  one of each. The engine registers a factory class for such a type, and a class that needs one
  names the factory in its constructor.
- **What a class may do without is still said.** A null queue or data folder switches something
  off without a sound. The caller therefore writes the null, and leaving the parameter out does
  not compile.
- **Which clock reads the scan refuses.** The scan refuses `TimeProvider.System` and
  `DateTimeOffset.Now` or `UtcNow`. `Folders.cs`, `GitProcess.cs` and `BrowserProfile.cs` read
  `DateTime.UtcNow` to wait on files in real time, so the scan leaves `DateTime` alone.
- **What holds the counts.** The counting test names the classes, and not only their number, so
  that one class cannot take another's place unseen.
- **`Salon.Core` and the launcher stay as they are.** `Salon.Core` does no I/O and knows no
  container. `Salon.Launcher` only starts the installed `salon`, so a container would add nothing.
  `Salon.Cli` and `Salon.Host` are web builds, and need no new reference for a container.
- **The `git` that reads salon's own source tree stays.** `EvalCommand.Checkout` reads the commit
  of that tree for `salon eval`, and `Installer` reads and archives a commit of the tree for
  `salon install`. The plan changes neither, and adds nothing to the source control contract.
- **Eval fixtures are made behind a seam.** The tests of `salon eval tasks` test what a run saves
  and when a run stops, not git. So SAL-PL-33q puts the making of a fixture's repository behind an
  interface of `Salon.Eval`, which the simulation can serve, and adds the known-answer checkout
  through the contract. Making a repository is not added to the contract, since only
  `salon eval` does so. One test stays on real git, because making a fixture a git repository is
  something only git does.
- **Which tests of a server stay real.** A `ServeCommandTests` test stays real where the test
  needs a second process, a killed process, or a process's own environment. The others can run
  the server inside the test.
- **The made-up page test stays real.** The `PageLookerTests` test shows that `look` can picture
  salon's page as salon's build serves the page, which the project's `look` tool relies on. The
  test starts no git. The options of choice 37 did not name the test.
- **The tests of installing stay real.** `InstallSourceTests`, `InstallTests`,
  `InstallSourceInstalledTests` and `PublishedBuildTests` test what `salon install` makes from a
  commit, so `salon` and git are what those tests test. The options of choice 37 did not name
  installing. The classes are listed by SAL-PL-33f beside the runs that choice 37 names.
- **The tool server keeps its own container.** `McpToolServer` registers only what the MCP
  library needs to serve requests, and makes none of the source control, clock, provider or
  queue. The program's registrations say how the tool server is started.
- **The page takes one class of optional parts.** A Blazor component is given services by
  `@inject`, which fails where a service is not registered. So `Salon.UI` defines one class that
  names everything a server may not have, and each place that registers the page builds the
  class. The components then take the class and not the container, as the request asks.
- **The contract suite stays whole.** The contract suite against git is kept by choice 36, so the
  time of `Salon.Core.Tests` in the process tier is not made smaller by this plan.
- **SAL-PL-31 comes after this plan.** SAL-PL-31a waits on the last gate, SAL-PL-33n. SAL-PL-32
  already waits on SAL-PL-31.
- **The open steps of `test_tiers_plan.md`.** B2 needs no work, since `Git.cs` is gone. The
  engine's half of B3 is done, and SAL-PL-33b does the program's half. SAL-PL-33m does what is
  left of B5. SAL-PL-21 did D1, D5 and most of D2; SAL-PL-33a, SAL-PL-33c, SAL-PL-33d and
  SAL-PL-33e do the rest of D2. D3 asks for no work. D4, a ceiling of threads set by measuring,
  is neither done nor made needless by this plan.

## Open

Nothing.

## Steps

- [x] [[r]] {after SAL-PL-30k; by SAL-TK-383} **Tests start fewer git processes.** In
  `tests/Salon.Engine.Tests/TestRepo.cs`, a test process makes the repository of the default
  configuration once, as a template, and each `TestRepo` of that configuration is a copy of the
  template's folder, so that setting one up starts no `git`. A `TestRepo` that is given its own
  configuration copies a second template, initialised and configured with no commit, writes its
  files and starts `add` and `commit`, so that the repository still has one commit, which holds
  the configuration. A test that needs a further commit makes the commit as now.
  `GitSourceControlFixture.MakeRepository` (`tests/Salon.Core.Tests/SourceControl`) copies a
  template of `init` and the four `config` calls, and starts `add` and `commit` for the files and
  the author that the test gives. `InstallSourceTests` and `RepositoryListTests` copy the
  template of an initialised repository where their repository is a plain one. A template is
  complete before the first copy, is in a folder with a random name, and is written to by no
  test. No copy's configuration names a folder of the template or of another copy,
  `core.hooksPath` included. A copy keeps the read-only mark that git puts on object files, and
  removing a copy or a template clears the mark first. The template is removed when the test
  process ends, as far as it can be.
  `GitProcess` (`src/Salon.SourceControl.Git/GitProcess.cs`) finds the real git program once and
  starts that program. On Windows, the `git.exe` on the path can be Git for Windows' launcher
  (`Git\cmd\git.exe`), which starts `Git\mingw64\bin\git.exe` as a second process. Where the real
  program is not found, `GitProcess` starts `git` from the path as now. The step reads what the
  installed launcher sets for the program that it starts, such as `PATH`, `HOME` and `MSYSTEM`,
  and `GitProcess` sets the same, so that a person's own commits, hooks, signing and credential
  helpers work as before. A test on real git fails where a hook that needs a program the
  launcher puts on `PATH` fails when salon commits. `TestRepo` and `GitSourceControlFixture`
  start the same program, which `Salon.SourceControl.Git` makes visible to
  `Salon.Engine.Tests`, `Salon.Host.Tests` and `Salon.Core.Tests`. If the step finds that the
  launcher starts no second process on the machine, the step says so and leaves `GitProcess` as
  it is. Setting up a `TestRepo` of the default configuration makes 6 `git` calls now, each two
  processes through the launcher, and none afterwards. A `TestRepo` with its own configuration
  makes 2 calls afterwards. The step's account gives the number of git processes that such a
  set-up and a typical engine test, one that runs a `direct` task to its gate, start before and
  after, counted with git's own trace (`GIT_TRACE2`) and with the launcher's processes added.

- [x] [[a]] {after SAL-PL-30k, r; by SAL-TK-387} **Built servers run on the simulation.** In `tests/Salon.Host.Tests`,
  each test that calls `HostApp.Build` over a repository only to have something to serve uses
  `SimulatedTestRepo` and its source control in place of `TestRepo` and `RealGit.Source`. Such
  tests are in `HostTests`, `UsageHostTests`, `FolderHostTests`, `DeskHostBuildTests`,
  `DeskPageTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests` and `PlanMovesHostTests`. A
  test that also starts `salon`, or uses `MachineCommands`, stays as it is. The moved tests keep
  the `process` mark, because a server is still started, and the comments that say the server takes
  no other source control go. Where a test needs the server to see a changed branch at once,
  `src/Salon.Host/HostApp.cs` takes from the caller the clock that `FolderTaskFeed` holds branch
  answers by. The step is correct when no test listed here as moved starts `git`, and each moved
  test still fails for the fault the test caught before. The step's account names each behaviour
  of a built server over a real repository that no test shows any longer.

- [x] [[b]] {after a; by SAL-TK-388; large} **One place puts `salon` together.** A new file in `src/Salon.Cli`
  defines the program's container. The container registers the source control, the clock, the
  data folder, the working folder, the output and error writers, the queue's maker, the provider's
  maker, the tool server's maker and the way `salon` starts another `salon`, which `Program.Self`
  and `HandOver` use now.
  `Program`, `MachineCommands`, `EvalCommand`, `PlanCheck`, `CommitCommand` and `FrictionCommand`
  are given these things in constructors, and `Program.SourceControl` is gone. Static methods of
  `src/Salon.Cli` that only pass source control, a folder or a writer along become methods of such
  a class. No class outside the new file takes `IServiceProvider`. `salon` does what `salon` did
  before, which the existing tests of the program show.

- [ ] [[c]] {after b; large} **Commands run inside the test.** `Salon.Cli` offers a way to run a
  command line in the caller's process with the things that the caller registers, which uses no
  process-wide working folder, console or `SALON_HOME`. Each test of a command that needs no
  second process runs the command that way on the simulation, and in the first tier where the
  test starts nothing. Such tests include those of `salon repos`, the plan commands, `validate`,
  the refusals of usage and the turns of `salon desk` with the fake provider, in
  `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`. In `HandOffTests`, the test of a
  command that drives nothing and the test of where `--wait` is refused run that way too. A server
  can be started that way and stopped by the test, and the tests of `ServeCommandTests` that
  SAL-PL-33d does not keep real run that way. A test
  fails where a command reads the process's working folder or writes to `Console` in place of what
  the command was given. The step's account names each command that no real run covers
  afterwards.
  - [x] [[c.1]] {by SAL-TK-390} **Commands run inside the test.** `Salon.Cli` offers a way to run a command line in the caller's process with the things that the caller registers, which uses no process-wide working folder, console or `SALON_HOME`; a server can be started that way and stopped by the test. The tests of `salon repos`, the refusals of usage and the tests of `ServeCommandTests` that SAL-PL-33d does not keep real run that way on the simulation, in the first tier where the test starts nothing. A test fails where a command reads the process's working folder or writes to `Console` in place of what the command was given.
<<<<<<< e5e0571cb042d8f299934623e0ffc688f4623c8c
  - [ ] [[c.2]] **Plan, validate and desk commands.** Each test of the plan commands, `validate` and the turns of `salon desk` with the fake provider that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, and in `HandOffTests` the test of a command that drives nothing and the test of where `--wait` is refused, runs inside the test on the simulation, in the first tier where it starts nothing. The step's account names each command that no real run covers afterwards.
  - [x] [[c.3]] {by SAL-TK-392} **Every other command's tests.** Each other test of a command that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, runs the command inside the test on the simulation, in the first tier where the test starts nothing. The step's account names each command that no real run covers afterwards.
=======
  - [x] [[c.2]] {by SAL-TK-391} **Plan, validate and desk commands.** Each test of the plan commands, `validate` and the turns of `salon desk` with the fake provider that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, and in `HandOffTests` the test of a command that drives nothing and the test of where `--wait` is refused, runs inside the test on the simulation, in the first tier where it starts nothing. The step's account names each command that no real run covers afterwards.
  - [ ] [[c.3]] **Every other command's tests.** Each other test of a command that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, runs the command inside the test on the simulation, in the first tier where the test starts nothing. The step's account names each command that no real run covers afterwards.
>>>>>>> 27e046eafef469170441f90310f1a4e1a53539fc

- [ ] [[d]] {after c; large} **Launches go to a stand-in.** `StubSalon` (`tests/StubSalon`) can record
  what `StubSalon` was started with, the description file included, and can say that a task is
  being driven. Tests of `TaskLauncher`, `MachineCommands`, the Desk's proposals and approvals, a
  plan's runner and owner, intervening and handing over give the stand-in as the started program,
  and run over the simulation. The tests still start a process, so the tests keep the `process`
  mark. In `HandOffTests`, the test of `--wait` and the test of a refusal before the task is in
  hand move to the stand-in too. Only the test of a command that returns while the command's task
  goes on stays a real run there. The real runs of `salon` that stay, on git where a repository is
  used, are these and no others:
  that test of `HandOffTests`;
  the task lock and stopping a task across processes (`TaskLockTests`, `StopTaskHostTests`), and
  the Desk's turn holding its conversation against another process (`DeskTests`);
  two drivers sharing one queue (`TwoDriverQueueTests`);
  in `ServeCommandTests`, a server that starts outside any repository and serves the page's
  stylesheet, a second server refused while the first runs or starts, a server after a killed one,
  listener settings in the environment, and a source-tree build refused the machine's own data
  folder;
  one whole run from the server to a landed task, which the step writes where no present test
  does so;
  the page's script tests (`MockPageServer`);
  the `PageLookerTests` test of salon's made-up page;
  and the tests of installing (`InstallSourceTests`, `InstallTests`, `InstallSourceInstalledTests`
  and `PublishedBuildTests`).
  Every other test that starts the real `salon` runs the command inside the test, as SAL-PL-33c
  offers, or starts the stand-in. `A_task_outlives_the_process_that_started_it` goes, because the
  test of `HandOffTests` shows the same behaviour. A test fails where the launcher changes the
  description, starts anything for a refused start, or leaves old description folders behind.
  The test of `PlanRunnerTests` for a branch in conflict
  (`The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked`)
  moves to the simulation and the stand-in: the simulation writes the conflict markers that the
  test looks for. The test asserts what the server asks the stand-in to start, then runs that
  command line inside the test, as SAL-PL-33c offers, so that the mend, its merge and its checks
  are still shown. The test then waits on no started `salon`, where a busy machine has outrun the
  one minute of `HeldTask.WaitFor`. The step's account names each behaviour that no real `salon`
  shows any longer, among them how a `salon` told to `--wait` ends when the task that it drives
  escalates, and a second `salon`'s refusal of an invalid workflow, with exit code 1, reaching
  the caller.

- [ ] [[q]] {after d; small} **Eval fixtures run on the simulation.** `Salon.Eval` defines an
  interface that makes a folder of fixture files a repository, and `TaskEvals.LayOut` uses the
  interface. The implementation on git, in `src/Salon.Eval`, keeps the present `git` calls, and
  `salon eval` gives that implementation and its source control to `TaskEvals`
  (`src/Salon.Cli/EvalCommand.cs`). `AnswerAsync` adds the known-answer checkout with
  `IRepository.AddWorkingCopy` and no longer runs `git worktree add`. In
  `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`, the test of a task run to its gate stays on
  real git, in a class of its own. The other three `process` tests make their fixtures in the
  simulation, with checks and known-answer commands that are not `git` commands. A moved test
  still fails for the fault the test caught before, and `salon eval tasks` behaves as before.

- [ ] [[e]] {after q} **Only git's behaviour stays on git.** Each test in `tests/**` that is still
  on real git only to have a repository moves to the simulation. Such tests include those that
  need a real command and no real git, such as `CheckQueueGitTests`, `ToolQueueGitTests` and
  `ToolsGitTests`, which then use `SimulatedTestRepo` with the real command runner.
  `PageTimingTests` moves to the simulation and no longer compares with times taken on git. Real
  git stays for the contract suite, the git adapter's tests, `SimulatedVersusGitTests`,
  `EndToEndOnGitTests`, the real runs of `salon`, the tests of installing that SAL-PL-33d names,
  the one test of `salon eval tasks` that SAL-PL-33q keeps,
  and each test of what only git does: git's
  settings, links, pruned commits, merging by lines, branch names that clash by prefix, and the
  catalogue under git's reset and clean. A moved test still fails for the fault the test caught
  before.

- [ ] [[f]] {after e; small} **The counts are held.** A test in `tests/Salon.Core.Tests`, beside
  `TestTierTests`, reads the source of every test project. The test holds a list of the classes
  that may use real git and a list of the classes that may start the real `salon`, and follows
  helper types as `TestTierTests` does. A class that makes eval fixtures with the implementation
  on git counts as using real git. The list for the real `salon` begins as the classes that
  SAL-PL-33d names. The test fails where a class that is not listed uses one,
  and where a listed class no longer does. `AGENTS.md` says under "What to test" which tests may
  use real git or the real `salon`. `docs/salon/plans/test_tiers_plan.md` records under D2 what
  moved and how many classes each list holds, before SAL-PL-33a and after SAL-PL-33e.

- [ ] [[g]] {after f; gate} **The person sees the faster tests.** The work so far lands. The person
  sees where `salon` is put together, the two lists of classes that still use real git and the
  real `salon`, and can run the process tier to time the tier.

- [ ] [[h]] {after g; large} **The engine registers its types.** `Salon.Engine` defines one
  registration method, and references `Microsoft.Extensions.DependencyInjection.Abstractions`,
  whose version `Directory.Packages.props` holds, for that method alone. The method registers the
  engine's own types, with a factory class for each type that is made for a repository's folder or
  for one run, such as `Driver`, `TaskArchive`, `Catalogue`, `PlanBranches`, `SpendingLimit` and
  `StepTools`. `salon`'s container, the composition of `Salon.Eval`'s runs and the tests'
  composition use the method. Engine and eval classes name the factories that the classes need in
  their constructors, in place of making the objects. No engine class takes `IServiceProvider`.
  The step changes `src/Salon.Engine`, `src/Salon.Eval`, `src/Salon.Cli` and `tests`, and salon
  behaves as before.

- [ ] [[j]] {after h} **The program registers the server.** `HostApp.Build` and `HostApp.RunAsync`
  (`src/Salon.Host/HostApp.cs`) take the program's registrations in place of the source control
  and the other things the program makes, and add the engine's registration method that
  SAL-PL-33h defines. The feeds, `PlanRunner`, `PlanMoves`, `SpendingCommands` and `OwnerNews` get
  what they need from constructors. `salon serve`, `serve --mock` and the tests' servers each
  register their own things. A changed server does what the server did before, which the host
  tests show.

- [ ] [[k]] {after j; large} **Chains of static calls become classes.** Where static methods of
  `src/Salon.Engine` and `src/Salon.Host` pass source control, a clock or a spending limit on to
  one another, the methods become methods of classes that are given those things once. Such
  methods are in `PlanLandings`, `PlanDeclines`, `PlanSummaries`, `PlanBudgets`, `PlanChanges`,
  `PlanApprovals`, `PlanMarksDone`, `PlanTasks`, `PlanAddressing`, `PlanLog`, `PlanNoteFile` and
  `OutsideMet`. The classes are registered by the method that SAL-PL-33h defines. A static method
  that reads nothing but its arguments stays static. Salon behaves as before.

- [ ] [[p]] {after k} **The page names what it needs.** `src/Salon.UI` defines one class whose
  constructor names every service that a server may not have, each as a value that may be null.
  `HostApp` (`src/Salon.Host/HostApp.cs`) registers the class, and `BunitContext` in
  `tests/Salon.UI.Tests` builds the class from what a test registered. Each component that has
  `@inject IServiceProvider Services` takes the class, or injects a service that is always
  registered, in place of the container. No file of `src/Salon.UI` names `IServiceProvider` when
  the step is done. A part of the page that is absent where a server lacks a service stays
  absent, which the page's tests show.

- [ ] [[m]] {after p; large} **What a class needs is required.** No constructor or method in `src`
  falls back where the caller leaves out a clock, a command runner, a provider, source control, a
  queue, a data folder or a spending limit: each is a required parameter, so that leaving one out
  does not compile. A caller that wants no queue or no data folder writes null. `ICommandRunner`
  and `ShellCommandRunner` in `src/Salon.Engine` are made visible to the places that register
  them. A test beside `DriverSourceControlSourceTests` scans the `.cs` and `.razor` files of
  `src`. The test fails where code outside the programs' registrations makes one of these things
  or reads `TimeProvider.System`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow`, and where a
  class or component takes `IServiceProvider`. The files that register services, the simulation,
  the mock and the launcher are excepted only where the test names the file and says why. `AGENTS.md` states both rules under "Invariants", and section 5 of `docs/salon/design.md`
  states both. The step marks B5 of `docs/salon/plans/test_tiers_plan.md` with what now holds.

- [ ] [[n]] {after m; gate} **The person looks it over.** The work so far lands, and the person
  sees where each program is put together and that leaving a dependency out does not compile.
