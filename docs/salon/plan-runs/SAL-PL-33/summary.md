---
plan: SAL-PL-33
outcome: finished
approved: 2026-12-14T02:47:41Z
ended: 2026-12-14T23:00:10Z
branch: sal/pl-33
into: main
base: 39bc3455ab3285aeec19a4cd10527bd179752c9a
tokens: 13892110
budget: 15000000
---

# Plan SAL-PL-33

Finished: its last gate, n, landed in main.

## Steps

- **r** **Tests start fewer git processes.** In `tests/Salon.Engine.Tests/TestRepo.cs`, a test process makes the repository of the default configuration once, as a template, and each `TestRepo` of that configuration is a copy of the template's folder, so that setting one up starts no `git`. A `TestRepo` that is given its own configuration copies a second template, initialised and configured with no commit, writes its files and starts `add` and `commit`, so that the repository still has one commit, which holds the configuration. A test that needs a further commit makes the commit as now. `GitSourceControlFixture.MakeRepository` (`tests/Salon.Core.Tests/SourceControl`) copies a template of `init` and the four `config` calls, and starts `add` and `commit` for the files and the author that the test gives. `InstallSourceTests` and `RepositoryListTests` copy the template of an initialised repository where their repository is a plain one. A template is complete before the first copy, is in a folder with a random name, and is written to by no test. No copy's configuration names a folder of the template or of another copy, `core.hooksPath` included. A copy keeps the read-only mark that git puts on object files, and removing a copy or a template clears the mark first. The template is removed when the test process ends, as far as it can be. `GitProcess` (`src/Salon.SourceControl.Git/GitProcess.cs`) finds the real git program once and starts that program. On Windows, the `git.exe` on the path can be Git for Windows' launcher (`Git\cmd\git.exe`), which starts `Git\mingw64\bin\git.exe` as a second process. Where the real program is not found, `GitProcess` starts `git` from the path as now. The step reads what the installed launcher sets for the program that it starts, such as `PATH`, `HOME` and `MSYSTEM`, and `GitProcess` sets the same, so that a person's own commits, hooks, signing and credential helpers work as before. A test on real git fails where a hook that needs a program the launcher puts on `PATH` fails when salon commits. `TestRepo` and `GitSourceControlFixture` start the same program, which `Salon.SourceControl.Git` makes visible to `Salon.Engine.Tests`, `Salon.Host.Tests` and `Salon.Core.Tests`. If the step finds that the launcher starts no second process on the machine, the step says so and leaves `GitProcess` as it is. Setting up a `TestRepo` of the default configuration makes 6 `git` calls now, each two processes through the launcher, and none afterwards. A `TestRepo` with its own configuration makes 2 calls afterwards. The step's account gives the number of git processes that such a set-up and a typical engine test, one that runs a `direct` task to its gate, start before and after, counted with git's own trace (`GIT_TRACE2`) and with the launcher's processes added.
  Size: unmarked. SAL-TK-383 (347,771 weighted tokens): merged.
- **a** **Built servers run on the simulation.** In `tests/Salon.Host.Tests`, each test that calls `HostApp.Build` over a repository only to have something to serve uses `SimulatedTestRepo` and its source control in place of `TestRepo` and `RealGit.Source`. Such tests are in `HostTests`, `UsageHostTests`, `FolderHostTests`, `DeskHostBuildTests`, `DeskPageTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests` and `PlanMovesHostTests`. A test that also starts `salon`, or uses `MachineCommands`, stays as it is. The moved tests keep the `process` mark, because a server is still started, and the comments that say the server takes no other source control go. Where a test needs the server to see a changed branch at once, `src/Salon.Host/HostApp.cs` takes from the caller the clock that `FolderTaskFeed` holds branch answers by. The step is correct when no test listed here as moved starts `git`, and each moved test still fails for the fault the test caught before. The step's account names each behaviour of a built server over a real repository that no test shows any longer.
  Size: unmarked. SAL-TK-387 (422,978 weighted tokens): merged.
- **b** **One place puts `salon` together.** A new file in `src/Salon.Cli` defines the program's container. The container registers the source control, the clock, the data folder, the working folder, the output and error writers, the queue's maker, the provider's maker, the tool server's maker and the way `salon` starts another `salon`, which `Program.Self` and `HandOver` use now. `Program`, `MachineCommands`, `EvalCommand`, `PlanCheck`, `CommitCommand` and `FrictionCommand` are given these things in constructors, and `Program.SourceControl` is gone. Static methods of `src/Salon.Cli` that only pass source control, a folder or a writer along become methods of such a class. No class outside the new file takes `IServiceProvider`. `salon` does what `salon` did before, which the existing tests of the program show.
  Size: large. SAL-TK-388 (1,212,811 weighted tokens): merged.
- **c** **Commands run inside the test.** `Salon.Cli` offers a way to run a command line in the caller's process with the things that the caller registers, which uses no process-wide working folder, console or `SALON_HOME`. Each test of a command that needs no second process runs the command that way on the simulation, and in the first tier where the test starts nothing. Such tests include those of `salon repos`, the plan commands, `validate`, the refusals of usage and the turns of `salon desk` with the fake provider, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`. In `HandOffTests`, the test of a command that drives nothing and the test of where `--wait` is refused run that way too. A server can be started that way and stopped by the test, and the tests of `ServeCommandTests` that SAL-PL-33d does not keep real run that way. A test fails where a command reads the process's working folder or writes to `Console` in place of what the command was given. The step's account names each command that no real run covers afterwards.
  Size: large. SAL-TK-390 (1,160,140 weighted tokens): merged. SAL-TK-391 (741,681 weighted tokens): merged. SAL-TK-392 (1,333,295 weighted tokens): merged.
- **c.1** **Commands run inside the test.** `Salon.Cli` offers a way to run a command line in the caller's process with the things that the caller registers, which uses no process-wide working folder, console or `SALON_HOME`; a server can be started that way and stopped by the test. The tests of `salon repos`, the refusals of usage and the tests of `ServeCommandTests` that SAL-PL-33d does not keep real run that way on the simulation, in the first tier where the test starts nothing. A test fails where a command reads the process's working folder or writes to `Console` in place of what the command was given.
  Done, and by no task of the plan.
- **c.2** **Plan, validate and desk commands.** Each test of the plan commands, `validate` and the turns of `salon desk` with the fake provider that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, and in `HandOffTests` the test of a command that drives nothing and the test of where `--wait` is refused, runs inside the test on the simulation, in the first tier where it starts nothing. The step's account names each command that no real run covers afterwards.
  SAL-TK-391: merged.
- **c.3** **Every other command's tests.** Each other test of a command that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, runs the command inside the test on the simulation, in the first tier where the test starts nothing. The step's account names each command that no real run covers afterwards.
  SAL-TK-392: merged.
- **d** **Launches go to a stand-in.** `StubSalon` (`tests/StubSalon`) can record what `StubSalon` was started with, the description file included, and can say that a task is being driven. Tests of `TaskLauncher`, `MachineCommands`, the Desk's proposals and approvals, a plan's runner and owner, intervening and handing over give the stand-in as the started program, and run over the simulation. The tests still start a process, so the tests keep the `process` mark. In `HandOffTests`, the test of `--wait` and the test of a refusal before the task is in hand move to the stand-in too. Only the test of a command that returns while the command's task goes on stays a real run there. The real runs of `salon` that stay, on git where a repository is used, are these and no others: that test of `HandOffTests`; the task lock and stopping a task across processes (`TaskLockTests`, `StopTaskHostTests`), and the Desk's turn holding its conversation against another process (`DeskTests`); two drivers sharing one queue (`TwoDriverQueueTests`); in `ServeCommandTests`, a server that starts outside any repository and serves the page's stylesheet, a second server refused while the first runs or starts, a server after a killed one, listener settings in the environment, and a source-tree build refused the machine's own data folder; one whole run from the server to a landed task, which the step writes where no present test does so; the page's script tests (`MockPageServer`); the `PageLookerTests` test of salon's made-up page; and the tests of installing (`InstallSourceTests`, `InstallTests`, `InstallSourceInstalledTests` and `PublishedBuildTests`). Every other test that starts the real `salon` runs the command inside the test, as SAL-PL-33c offers, or starts the stand-in. `A_task_outlives_the_process_that_started_it` goes, because the test of `HandOffTests` shows the same behaviour. A test fails where the launcher changes the description, starts anything for a refused start, or leaves old description folders behind. The test of `PlanRunnerTests` for a branch in conflict (`The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked`) moves to the simulation and the stand-in: the simulation writes the conflict markers that the test looks for. The test asserts what the server asks the stand-in to start, then runs that command line inside the test, as SAL-PL-33c offers, so that the mend, its merge and its checks are still shown. The test then waits on no started `salon`, where a busy machine has outrun the one minute of `HeldTask.WaitFor`. The step's account names each behaviour that no real `salon` shows any longer, among them how a `salon` told to `--wait` ends when the task that it drives escalates, and a second `salon`'s refusal of an invalid workflow, with exit code 1, reaching the caller.
  Size: large. SAL-TK-394 (1,582,171 weighted tokens): merged.
- **q** **Eval fixtures run on the simulation.** `Salon.Eval` defines an interface that makes a folder of fixture files a repository, and `TaskEvals.LayOut` uses the interface. The implementation on git, in `src/Salon.Eval`, keeps the present `git` calls, and `salon eval` gives that implementation and its source control to `TaskEvals` (`src/Salon.Cli/EvalCommand.cs`). `AnswerAsync` adds the known-answer checkout with `IRepository.AddWorkingCopy` and no longer runs `git worktree add`. In `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`, the test of a task run to its gate stays on real git, in a class of its own. The other three `process` tests make their fixtures in the simulation, with checks and known-answer commands that are not `git` commands. A moved test still fails for the fault the test caught before, and `salon eval tasks` behaves as before.
  Size: small. SAL-TK-395 (272,051 weighted tokens): merged.
- **e** **Only git's behaviour stays on git.** Each test in `tests/**` that is still on real git only to have a repository moves to the simulation. Such tests include those that need a real command and no real git, such as `CheckQueueGitTests`, `ToolQueueGitTests` and `ToolsGitTests`, which then use `SimulatedTestRepo` with the real command runner. `PageTimingTests` moves to the simulation and no longer compares with times taken on git. Real git stays for the contract suite, the git adapter's tests, `SimulatedVersusGitTests`, `EndToEndOnGitTests`, the real runs of `salon`, the tests of installing that SAL-PL-33d names, the one test of `salon eval tasks` that SAL-PL-33q keeps, and each test of what only git does: git's settings, links, pruned commits, merging by lines, branch names that clash by prefix, and the catalogue under git's reset and clean. A moved test still fails for the fault the test caught before.
  Size: unmarked. SAL-TK-396 (758,495 weighted tokens): merged.
- **f** **The counts are held.** A test in `tests/Salon.Core.Tests`, beside `TestTierTests`, reads the source of every test project. The test holds a list of the classes that may use real git and a list of the classes that may start the real `salon`, and follows helper types as `TestTierTests` does. A class that makes eval fixtures with the implementation on git counts as using real git. The list for the real `salon` begins as the classes that SAL-PL-33d names. The test fails where a class that is not listed uses one, and where a listed class no longer does. `AGENTS.md` says under "What to test" which tests may use real git or the real `salon`. `docs/salon/plans/test_tiers_plan.md` records under D2 what moved and how many classes each list holds, before SAL-PL-33a and after SAL-PL-33e.
  Size: small. SAL-TK-397 (604,944 weighted tokens): merged.
- **g** **The person sees the faster tests.** The work so far lands. The person sees where `salon` is put together, the two lists of classes that still use real git and the real `salon`, and can run the process tier to time the tier.
  Landed 2026-12-14T12:46:41Z.
- **h** **The engine registers its types.** `Salon.Engine` defines one registration method, and references `Microsoft.Extensions.DependencyInjection.Abstractions`, whose version `Directory.Packages.props` holds, for that method alone. The method registers the engine's own types, with a factory class for each type that is made for a repository's folder or for one run, such as `Driver`, `TaskArchive`, `Catalogue`, `PlanBranches`, `SpendingLimit` and `StepTools`. `salon`'s container, the composition of `Salon.Eval`'s runs and the tests' composition use the method. Engine and eval classes name the factories that the classes need in their constructors, in place of making the objects. No engine class takes `IServiceProvider`. The step changes `src/Salon.Engine`, `src/Salon.Eval`, `src/Salon.Cli` and `tests`, and salon behaves as before.
  Size: large. SAL-TK-398 (1,067,037 weighted tokens): merged.
- **j** **The program registers the server.** `HostApp.Build` and `HostApp.RunAsync` (`src/Salon.Host/HostApp.cs`) take the program's registrations in place of the source control and the other things the program makes, and add the engine's registration method that SAL-PL-33h defines. The feeds, `PlanRunner`, `PlanMoves`, `SpendingCommands` and `OwnerNews` get what they need from constructors. `salon serve`, `serve --mock` and the tests' servers each register their own things. A changed server does what the server did before, which the host tests show.
  Size: unmarked. SAL-TK-399 (651,405 weighted tokens): merged.
- **k** **Chains of static calls become classes.** Where static methods of `src/Salon.Engine` and `src/Salon.Host` pass source control, a clock or a spending limit on to one another, the methods become methods of classes that are given those things once. Such methods are in `PlanLandings`, `PlanDeclines`, `PlanSummaries`, `PlanBudgets`, `PlanChanges`, `PlanApprovals`, `PlanMarksDone`, `PlanTasks`, `PlanAddressing`, `PlanLog`, `PlanNoteFile` and `OutsideMet`. The classes are registered by the method that SAL-PL-33h defines. A static method that reads nothing but its arguments stays static. Salon behaves as before.
  Size: large. SAL-TK-401 (1,316,733 weighted tokens): merged.
- **p** **The page names what it needs.** `src/Salon.UI` defines one class whose constructor names every service that a server may not have, each as a value that may be null. `HostApp` (`src/Salon.Host/HostApp.cs`) registers the class, and `BunitContext` in `tests/Salon.UI.Tests` builds the class from what a test registered. Each component that has `@inject IServiceProvider Services` takes the class, or injects a service that is always registered, in place of the container. No file of `src/Salon.UI` names `IServiceProvider` when the step is done. A part of the page that is absent where a server lacks a service stays absent, which the page's tests show.
  Size: unmarked. SAL-TK-402 (271,008 weighted tokens): merged.
- **m** **What a class needs is required.** No constructor or method in `src` falls back where the caller leaves out a clock, a command runner, a provider, source control, a queue, a data folder or a spending limit: each is a required parameter, so that leaving one out does not compile. A caller that wants no queue or no data folder writes null. `ICommandRunner` and `ShellCommandRunner` in `src/Salon.Engine` are made visible to the places that register them. A test beside `DriverSourceControlSourceTests` scans the `.cs` and `.razor` files of `src`. The test fails where code outside the programs' registrations makes one of these things or reads `TimeProvider.System`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow`, and where a class or component takes `IServiceProvider`. The files that register services, the simulation, the mock and the launcher are excepted only where the test names the file and says why. `AGENTS.md` states both rules under "Invariants", and section 5 of `docs/salon/design.md` states both. The step marks B5 of `docs/salon/plans/test_tiers_plan.md` with what now holds.
  Size: large. SAL-TK-403 (1,476,681 weighted tokens): merged.
- **n** **The person looks it over.** The work so far lands, and the person sees where each program is put together and that leaving a dependency out does not compile.
  Landed 2026-12-14T23:00:10Z.

## Mends

- SAL-TK-393: merged.

## Landings

- 2026-12-14T12:46:34Z gate g: approved by cowtrix.
- 2026-12-14T12:46:41Z gate g: landed.
- 2026-12-14T23:00:02Z gate n: approved by cowtrix.
- 2026-12-14T23:00:10Z gate n: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

13,892,110 of 15,000,000 weighted tokens used: 13,351,846 by its tasks, 540,264 by its owner's turns.
- Approved with 11,000,000 weighted tokens by cowtrix.
- 4,000,000 weighted tokens added by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Cli/PlanCheck.cs, src/Salon.Cli/Program.cs, tests/Salon.Engine.Tests/CheckTurnTests.cs.
- The budget was added to.

By task, as each task's log shows it:

- SAL-TK-383: refused 1, broke off 1, review finding 1.
- SAL-TK-387: review finding 1.
- SAL-TK-388: nothing new 1, review finding 1.
- SAL-TK-390: refused 2, nothing new 1, review finding 1.
- SAL-TK-391: review finding 1.
- SAL-TK-392: nothing new 1, review finding 2.
- SAL-TK-393: review finding 1.
- SAL-TK-394: refused 1, nothing new 2, review finding 1.
- SAL-TK-395: review finding 1.
- SAL-TK-396: review finding 1.
- SAL-TK-397: review finding 1.
- SAL-TK-398: review finding 1.
- SAL-TK-399: waited 1, review finding 1.
- SAL-TK-401: refused 3, review finding 1.
- SAL-TK-402: review finding 1.
- SAL-TK-403: refused 1, went round 2, nothing new 2, review finding 1.
