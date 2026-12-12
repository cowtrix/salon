---
task: 20261211-1748-reviewed
address: SAL-TK-313
workflow: reviewed
steps: SAL-PL-21m.3
stopped: reviewed
started: 2026-12-11T06:48:36Z
ended: 2026-12-11T07:38:11Z
branch: sal/tk-313
base: d5af872b938a4d6621aa3b9436db2caba60053e9
tokens: 452421
by-model: claude-opus-5-5=68577, claude-sonnet-5-5=315267
budget: 0
---

# Task 20261211-1748-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place and moves those that need git only as a fixture onto the simulated repository. Read the plan's parts "The author's choices" (on "says why") and "How a deletion is checked".
>
> Already done (SAL-PL-21m.1 and m.2, merged): the host tests that need git only as a fixture are on the simulation. Their reports say where the host could not be given the simulation; use them, and do not redo the moves.
>
> Do, in tests/Salon.Host.Tests:
> 1. Take the `process` mark off classes (or tests) that start nothing, such as some in ServeTests, so they run in the first tier. Check what each really starts (git, `salon`, a server, a command), not only what its name suggests; where only some tests of a class start something, mark those and not the class. TestTierTests (tests/Salon.Core.Tests) must still pass and must not be weakened.
> 2. Above the `process` mark of each class or test that still uses TestRepo, write a comment saying why it needs git (or why it stays: for example it starts `salon`, or the host cannot be given the simulation there). The comment goes directly above the mark, with the reason true for that class or test. SAL-PL-21v will later hold this by a scan.
> Change no assertion. Leave HostTests.cs's shared fixture and markup assertions to SAL-PL-21u and r (but it does get its reason comment). Leave other test projects, tests/Salon.Eval.Tests and src/Salon.Eval alone.
>
> The machine's queue can make `build` and `test` wait long and a step is stopped at its time limit: run them early.
>
> Done when `build` and `test` pass, every changed class still marked `process` or `slow` has been run through the `test` tool's selection, and your last message gives the report "How a deletion is checked" asks for: tests removed (none expected) and merged, counts before and after by tier, the first tier's total and time, and which classes stay on git and why.
>
> The part's line: Take the `process` mark off the host tests that start nothing, say why above the `process` mark of each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo`, and report as "How a deletion is checked" says.
>
> This is part SAL-PL-21m.3 of step SAL-PL-21m of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Move host tests to the first tier.** Tests of `tests/Salon.Host.Tests` that need git only as a fixture, such as feed tests in `DeskTests` whose subject is a conversation log, move to the simulation and the first tier where the host can be given the simulation; where the host cannot, the step's last message says so and the tests stay. Tests of `tests/Salon.Host.Tests` that start nothing, such as some in `ServeTests`, lose a class's `process` mark. Each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I did both parts of `SAL-PL-21m.3`: 13 test cases that start nothing now run in the first tier, and every `process`-marked host class or test that uses `TestRepo` has a comment above the mark saying why. The build, the first tier and all the changed `process` classes pass. I ticked the step, which also ticks step m.  **What moved to the first tier** (no assertion changed): - **From `ServeCommandTests`:** 6 tests, now in `ServeWithNothingStartedTests`. - **From `MachineCommandsTests`:** 3 tests and 1 theory with 3 rows, now in `MachineCommandsRefusalTests`. - **In `PlanMovesHostTests`:** `The_mock_refuses_each_move`. The `process` mark is now on the other two tests, not the class.  **Two choices to check:** - **New classes instead of per-test marks:** for serve and machine commands, the shared members of the old classes start processes, so `TestTierTests` would reject the whole class without its mark. - **New `DataFolder` base for `TestHome`:** it holds the temporary data folder without the code that starts a server. The two server-lock tests and the relative-path theory use it. `TestTierTests` is unchanged and passes.  **Tests removed:** none. **Tests merged:** none.  **Counts for `Salon.Host.Tests`** (`[Fact]` / `[Theory]` / `[InlineData]`). The "before" figures are from the m.2 report, and "after" is those figures adjusted by the moves:  \| Tier \| Before \| After \| \|---\|---\|---\| \| first \| 156 / 13 / 83 \| 166 / 14 / 86 \| \| `process` \| 204 / 22 / 74 \| 194 / 21 / 71 \| \| `slow` \| 21 / 2 / 4 \| 21 / 2 / 4 \| \| `live` \| 0 \| 0 \|  **First tier:** 7,922 tests passed (was 7,909), 252 of them in the host project (was 239). The whole call took 102 s (about 110 s before). The host tests took 20 s against 7 s before; that is one run on a shared machine, and I did not find out why.  **`process` classes:** all 28 changed classes passed. Two larger selections hit the 10-minute limit on a tool call, so I re-ran the unfinished classes in smaller groups.  **What stays on git, and why:** - **The built server takes no other source control:** `HostTests`, `FolderHostTests`, `UsageHostTests`, `DeskPageTests`, `DeskHostBuildTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests`, fresh archive commands, and one test in `PlanMovesHostTests`. - **The machine commands take no other source control:** `MachineCommandsTests`, both archive command classes, `DeskMachineCommandsTests`, `DeskCorruptConversationTests`, `DeskAnswerRaceTests`, `PlanOwnerHostTests`, `PlanRunnerTests`. - **They start `salon`, which is given git:** the serve, repos, launcher, intervene, task lock, stop, hand-off, two-driver queue and desk (CLI, turn and whole-run) classes, and the other marked test in `PlanMovesHostTests`. - **They need git itself:** `FolderTaskFeedGitTests` (commits git has pruned) and `MachineFeedGitTests` (whether the feed takes a folder for a repository). `PageTimingTests` times the feed over a real repository, to compare with earlier times taken on git. - **They wait on a real timer:** one test each in `FeedTests` and `DeskTests`.  `InstallTests` and `PublishedBuildTests` also use `TestRepo` but are marked `slow`, not `process`, so they got no comment. | 315267 | 6368280e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Item 1 is done right. Six tests that start nothing left `ServeCommandTests` for a new unmarked class, `ServeWithNothingStartedTests`. They cover the mock arguments, `MockApp`, the assembly references, the two `ServerLock` tests and `IsMachineFolder`. Four refusal tests left `MachineCommandsTests` for a new unmarked class, `MachineCommandsRefusalTests`. `PlanMovesHostTests` lost its class mark; each of its two tests that build the host or start `salon` now carries its own mark. Their assertions are unchanged. I read every test still in `ServeCommandTests` and `MachineCommandsTests`: each starts `salon` or creates a git repository through `TestRepo`/`LaunchRepo`, so their marks stay correctly. `MachineCommands.AddRepositoryAsync` refuses a path that is not whole before it reaches git, so the moved refusal tests really start nothing. - `TestHome` is split so the moved tests can use a plain `DataFolder` (path, list, owner file, dispose) without the server-starting helpers. `TestTierTests` is unchanged. I ran it together with the two new classes and `PlanMovesHostTests.The_mock_refuses_each_move`, and all 17 tests passed. - One small point, not a fault. `MachineCommandsRefusalTests` builds `MachineCommands` with the arguments `[]` rather than `[HeldTask.Cli]`. If a refusal ever stopped happening, the test would start a bare `dotnet` rather than `salon`. `TestTierTests` would not notice, because it does not scan `MachineCommands` for starting processes. The assertions would still fail in that case, so the test keeps its value. - Item 2 is done. Every class or test in `tests/Salon.Host.Tests` that still uses `TestRepo` under a `process` mark now has a comment directly above the mark. Some carried one already: `DeskHostBuildTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests`, `MachineFeedGitTests` and `FolderTaskFeedGitTests`. The reasons I checked hold. `HostApp.Build` takes an `IRepositorySource` and no source control. The launcher, the desk and the `task` tests start `salon`. Classes with a `process` mark but no comment either do not use `TestRepo` or are marked `slow` rather than `process`; those are `EvalTasksCommandTests`, `InstallSourceTests`, `LauncherTests`, `InstalledSalon` and `PublishedBuildTests`. - No assertion was changed or dropped: the moved tests are word-for-word copies apart from the class and `For`/`DataFolder` fixture they sit in. No other test project and nothing in Eval was touched. In the plan, m.3 is ticked, and m is ticked because m.1 to m.3 are all built. - Not verified: I could not see the author's last message, so I cannot confirm that its report of counts, time and classes staying on git matches what 'How a deletion is checked' asks for. I did not run the `process`-tier classes. Their changes in this diff are comments, plus tests removed from `ServeCommandTests` and `MachineCommandsTests` that I checked by reading. | 137154 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,922 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 10, `plan_step` 1, 1 refused
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 29 were given."
- broke off: implement attempt 1: `test` was stopped at a call's time
- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- Item 1 is done right. Six tests that start nothing left `ServeCommandTests` for a new unmarked class, `ServeWithNothingStartedTests`. They cover the mock arguments, `MockApp`, the assembly references, the two `ServerLock` tests and `IsMachineFolder`. Four refusal tests left `MachineCommandsTests` for a new unmarked class, `MachineCommandsRefusalTests`. `PlanMovesHostTests` lost its class mark; each of its two tests that build the host or start `salon` now carries its own mark. Their assertions are unchanged. I read every test still in `ServeCommandTests` and `MachineCommandsTests`: each starts `salon` or creates a git repository through `TestRepo`/`LaunchRepo`, so their marks stay correctly. `MachineCommands.AddRepositoryAsync` refuses a path that is not whole before it reaches git, so the moved refusal tests really start nothing. - `TestHome` is split so the moved tests can use a plain `DataFolder` (path, list, owner file, dispose) without the server-starting helpers. `TestTierTests` is unchanged. I ran it together with the two new classes and `PlanMovesHostTests.The_mock_refuses_each_move`, and all 17 tests passed. - One small point, not a fault. `MachineCommandsRefusalTests` builds `MachineCommands` with the arguments `[]` rather than `[HeldTask.Cli]`. If a refusal ever stopped happening, the test would start a bare `dotnet` rather than `salon`. `TestTierTests` would not notice, because it does not scan `MachineCommands` for starting processes. The assertions would still fail in that case, so the test keeps its value. - Item 2 is done. Every class or test in `tests/Salon.Host.Tests` that still uses `TestRepo` under a `process` mark now has a comment directly above the mark. Some carried one already: `DeskHostBuildTests`, `HeldFeedRepositoryTests`, `HeldRefreshHostTests`, `MachineFeedGitTests` and `FolderTaskFeedGitTests`. The reasons I checked hold. `HostApp.Build` takes an `IRepositorySource` and no source control. The launcher, the desk and the `task` tests start `salon`. Classes with a `process` mark but no comment either do not use `TestRepo` or are marked `slow` rather than `process`; those are `EvalTasksCommandTests`, `InstallSourceTests`, `LauncherTests`, `InstalledSalon` and `PublishedBuildTests`. - No assertion was changed or dropped: the moved tests are word-for-word copies apart from the class and `For`/`DataFolder` fixture they sit in. No other test project and nothing in Eval was touched. In the plan, m.3 is ticked, and m is ticked because m.1 to m.3 are all built. - Not verified: I could not see the author's last message, so I cannot confirm that its report of counts, time and classes staying on git matches what 'How a deletion is checked' asks for. I did not run the `process`-tier classes. Their changes in this diff are comments, plus tests removed from `ServeCommandTests` and `MachineCommandsTests` that I checked by reading."

## Files reported changed

- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/DeskTurnTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/HandOffTests.cs`
- `tests/Salon.Host.Tests/HostTests.cs`
- `tests/Salon.Host.Tests/InterveneLauncherTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PageTimingTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/ReposCommandTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.Host.Tests/StopTaskHostTests.cs`
- `tests/Salon.Host.Tests/TaskLauncherTests.cs`
- `tests/Salon.Host.Tests/TaskLockTests.cs`
- `tests/Salon.Host.Tests/TestHome.cs`
- `tests/Salon.Host.Tests/TwoDriverQueueTests.cs`
- `tests/Salon.Host.Tests/UsageHostTests.cs`
