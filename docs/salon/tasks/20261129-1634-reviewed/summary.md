---
task: 20261129-1634-reviewed
address: SAL-TK-48
workflow: reviewed
stopped: gate
started: 2026-11-29T05:34:25Z
ended: 2026-11-29T05:49:13Z
branch: sal/tk-48
base: 05d1e986ee5603fa4f74e128690d87dbfa713e3a
tokens: 1431490
budget: 0
---

# Task 20261129-1634-reviewed

## Task

> Close the gaps that stop a `Driver` from running over the in-memory source control, and un-skip the tests that show it. Read tests/Salon.Engine.Tests/SimulatedTestRepo.cs, SimulatedTestRepoDriverTests.cs (five tests carry `Skip = "..."` naming these gaps) and the merged Driver (src/Salon.Engine/Driver.cs: it holds `ISourceControl`/`IRepository` since the Driver-on-the-contract task; read how it is given and kept). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md, salon.json or Salon.slnx, and do not tick steps. Do not edit src/Salon.Engine/StepTools.cs, ToolProcess.cs or CommandRunner.cs, Git.cs, or anything about the command runner or the resource queue, and no csproj.
>
> The gaps, found by the previous task (verify each by reading, they are line numbers of a recent commit): a Driver over `SimulatedTestRepo` fails at `StartAsync` with `GitException` ("not inside a git repository") because the classes it builds are not given its source control and default to git:
> 1. src/Salon.Engine/Driver.cs ~198: `new Catalogue(_repo.RootFolder, prefix).Mint(Addresses.Task, new TaskArchive(_repo.RootFolder).HighestAddress(...))`. Catalogue and TaskArchive take an optional `ISourceControl? sourceControl = null` (added by the four-classes task); give them the Driver's.
> 2. src/Salon.Engine/Driver.cs ~96: `Limit = new SpendingLimit(_repo.RootFolder, _time)`: `SpendingLimit` takes `sourceControl` too (see its constructor); give it the Driver's. The `Limit` that `Program.NewDriver` sets from `SpendingLimit.Of(..., SalonHome.Root)` is the CLI's and is out of this task.
> 3. src/Salon.Engine/DeskRoom.cs ~26: `_archive = new TaskArchive(repositoryRoot)`: give `DeskRoom` an optional trailing `ISourceControl? sourceControl = null` and hand it to its `TaskArchive`; every existing caller (src/Salon.Cli, src/Salon.Host, the tests) must compile and behave as now with no edit.
> 4. The previous task listed `Engine.Git.Discard` (Driver.cs ~761) as a gap. It is not one: `Git.Discard` and `Git.DeleteDirectory` only delete folders, they start no git. Do not change them; say so in your account.
> 5. Any other place a Driver run over the simulation reaches git: find it by running the un-skipped tests (below), and fix it where it is in Driver.cs, Catalogue.cs, TaskArchive.cs, SpendingLimit.cs, RepositoryList.cs or DeskRoom.cs by giving the class the source control it already has. Where the cause is anywhere else (Git.cs, StepTools.cs, ToolProcess.cs, the command runner, Host, Cli), do not fix it: record file and line in your account and leave the test that needs it skipped with its reason.
>
> Then, in tests/Salon.Engine.Tests/SimulatedTestRepoDriverTests.cs, remove the `Skip` from the four tests that run a Driver (a passing task, a failing check that escalates, approved and merged, rejected and tagged) and from the timing comparison against `TestRepo`, as each now passes; do not weaken an assertion to make one pass. A test that still cannot pass keeps its skip with the new, exact reason. The checks of these tests start real shell commands (the command runner exists, but these tests do not give it a table yet): if you can, give the Driver in these tests the `TableCommandRunner` (tests/Salon.Engine.Tests/TableCommandRunner.cs, `Driver.Runner`; see tests/Salon.Engine.Tests/CommandRunnerSeamTests.cs for how it is given) answering the default config's two check command lines, so that they start no process at all; then the tests that no longer start any process may drop `[Trait("Tier", "process")]`: tests/Salon.Core.Tests/TestTierTests.cs scans for it and follows helper types, so run it, and drop the trait only where the scan passes, and say which classes became untiered. If the scan cannot be satisfied, leave the trait.
>
> Time: a step is stopped after 30 minutes and keeps nothing, and one call of a tool within it 10. The repository's `test` check runs only untiered tests (it will run any test you made untiered). Run the process-tier classes that exercise Catalogue, TaskArchive, SpendingLimit, DeskRoom and Driver yourself with the `test` tool and `select` (search tests/ for them: names such as CatalogueTests, CatalogueMarkTests, AddressEngineTests, ArchiveTests, DeskRoomTests, LimitDrivingTests, DriverTests) and say what they reported. Report the timing of a Driver test over `SimulatedTestRepo` and over `TestRepo` for the same case, which the un-skipped comparison test gives.
>
> Done when build and the whole default test run pass, and the process-tier tests you ran pass. In your account list each construction site you changed, each further gap found with file and line, which tests were un-skipped and which are still skipped and why, which became untiered, and the timings.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Driver now runs over `SimulatedTestRepo`, and all five previously skipped tests pass with no skips left. Build passes with no warnings. The default test run passes: Core 1230, Engine 258, Host 46, UI 2871, ClaudeCode 64. `TestTierTests` passes.  **Construction sites changed** - `Driver.cs` (constructor): the Driver now keeps the `ISourceControl` it was given in a new `_sourceControl` field. `SpendingLimit` gets it as `sourceControl:`, which closes gap 2. - `Driver.cs` (`StartAsync`): `Catalogue` and `TaskArchive` get `_sourceControl`, which closes gap 1. - `DeskRoom.cs`: new optional trailing `ISourceControl? sourceControl = null`, handed to its `TaskArchive`. No existing caller needed an edit. This closes gap 3.  **Further gap found and fixed (gap 5)** - `Driver.cs`, in `MergeBack`: it passed the literal `"HEAD"` to `Repo.IsAncestor` and `Repo.Conflicts`. The simulation answers "There is no commit 'HEAD'", so the approved-and-merged test failed. Both calls now use `Repo.Head()`. - Still in `Git.cs`, which I did not touch: `Git.cs:253` (`IsAncestor(commit, "HEAD")`), `:136` (`symbolic-ref ... HEAD`), and `:352` and `:360` (`rev-parse HEAD`). None of them blocked these tests.  **Gap 4:** `Git.Discard` and `Git.DeleteDirectory` only delete folders and start no git, so I left them alone.  **Tests** - Un-skipped: passing task, failing check that escalates, approved and merged, rejected and tagged, and the timing comparison. The four Driver tests are in `SimulatedTestRepoDriverTests`. The comparison is in `SimulatedVersusGitTests`. Still skipped: none, and no assertion was weakened. - Command runner: the four Driver tests set `driver.Commands` to a `TableCommandRunner`. It answers `echo ok` and `PassingTest`; the failing-check test answers `FailingCheck` with exit 7 and "boom". The runner property is `Commands`, not `Runner`. - Untiered: `SimulatedTestRepoDriverTests` no longer carries `[Trait("Tier", "process")]`. - New process-tier class: the three tests that use the git-based `TestRepo` moved to `SimulatedVersusGitTests`, which keeps the trait. They are the config comparison, the repository comparison and the timing comparison. Moving them was needed because the scan marks a whole class that names `TestRepo`. - The simulation side of the timing test uses the table runner. The git side still starts git and shell commands.  **Process-tier run (all passed):** 270 tests across `CatalogueTests`, `CatalogueMarkTests`, `CatalogueSimulatedTests`, `ArchivedTasksTests`, `TaskAddressStartTests`, `DeskRoomReadingTests`, `DeskRoomWritesTests`, `DeskProposalTests`, `DriverTests`, `LimitDrivingTests`, `DeskAddressTests` and the two Simulated classes. That run took 5m 36s.  **Timings:** I could not get exact numbers. The `test` tool does not show test console output, so the "git: X ms, simulation: Y ms" line never reached me. The whole comparison test took 4 s, both Drivers together. The simulation side is the faster one because it starts no git and no shell, but I have no measured split. | 1173952 (1009878 cached) | 9247b4d7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Construction sites changed as asked. In src/Salon.Engine/Driver.cs:94 `SpendingLimit` now gets the Driver's source control. At Driver.cs:200 `Catalogue` and `TaskArchive` get the stored `_sourceControl`. In src/Salon.Engine/DeskRoom.cs:21 `DeskRoom` takes a trailing optional `ISourceControl? sourceControl = null` and passes it to its `TaskArchive`, so existing callers compile without changes. `Git.Discard` is left alone. - One more gap was found and fixed inside Driver.cs, which the task allows. `MergeBack` (Driver.cs:696 and 704) passed the literal "HEAD" to `IsAncestor` and `Conflicts`. The simulated repository resolves "HEAD" only in `ResolveCommit` (src/Salon.SourceControl.Simulated/SimulatedRepository.cs:113), not in those two methods. The fix uses `Repo.Head()`, which gives the same answer under git (`rev-parse HEAD^{commit}`). MergeBackTests and MergeSafetyTests still pass over git. - Tests: the four Driver tests in SimulatedTestRepoDriverTests are un-skipped. Each now gets a `TableCommandRunner` through `Driver.Commands` for the `echo ok` and PassingTest/FailingCheck command lines, so no process starts. The class's `[Trait("Tier","process")]` was dropped, and TestTierTests passes. No assertion was weakened, and `Assert.True(decided.Merge.Done)` was added. The two git-comparison tests and the timing comparison were moved, un-skipped, into a new class SimulatedVersusGitTests, which keeps the process tier because its git side starts processes. That is a reasonable split. - Minor: in the passing case the table answers `pass` to the test check whatever is in src/ok.txt, so that check no longer looks at file content. The test still asserts the branch content directly, so nothing is lost. - What I ran: SimulatedVersusGitTests, SimulatedTestRepoDriverTests, MergeBackTests, MergeSafetyTests, CatalogueTests, LimitDrivingTests and TestTierTests gave Engine 110 passed and Core 3 passed (no DeskRoomTests class matched). DriverTests, ArchiveTests, AddressEngineTests and CatalogueMarkTests gave Engine 83, Host 9 and UI 30 passed, none failed. The given build and test checks exited 0. | 257538 (210922 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 6, `report` 1, 1 refused
- review attempt 1: `test` 2

## Files reported changed

- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepoDriverTests.cs`
- `tests/Salon.Engine.Tests/SimulatedVersusGitTests.cs`
