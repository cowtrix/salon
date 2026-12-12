---
task: 20261211-1604-reviewed
address: SAL-TK-312
workflow: reviewed
steps: SAL-PL-21m.2
stopped: reviewed
started: 2026-12-11T05:04:40Z
ended: 2026-12-11T06:46:58Z
branch: sal/tk-312
base: da93b1dfc010523d089cada14d010f200257cb0c
tokens: 501547
by-model: claude-opus-5-5=99460, claude-sonnet-5-5=302627
budget: 0
---

# Task 20261211-1604-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place and moves those that need git only as a fixture onto the simulated repository (the person: "We can assume that git works as intended"). Read the plan's parts "The author's choices" (on the simulation) and "How a deletion is checked".
>
> Already done (SAL-PL-21m.1, merged): the Desk feed, Desk wake, Desk notes and folder task feed tests of tests/Salon.Host.Tests are on the simulation in the first tier. Follow how it did it, and do not redo them.
>
> Do: move the other host tests that need git only as a fixture to SimulatedTestRepo (tests/Salon.Engine.Tests/SimulatedTestRepo*.cs) and the first tier, with the same assertions. SAL-PL-21j found, by searching source only so check each: FolderTaskFeed, PlanMoves and PlanRunner take an `ISourceControl`; FrictionFeed builds `TaskArchive(path)` with none; likely movable are HeldFeedRepositoryTests, HeldRefreshTests, PlanMovesHostTests, PlanOwnerHostTests, PlanRunnerTests, MachineFeedTests and the Desk turn classes (DeskFailedTurnTests, DeskReportsAtTurnTests, DeskAnswerRaceTests, DeskCorruptConversationTests, DeskWithoutModelTests), and any other with TestRepo you find fits. Tests that start `salon`, a server or a real process, or need a real clock, stay. Where the host cannot be given the simulation, say so in your last message and leave the tests. A seam under src/ may be added where it is small and changes no behaviour; say which. A moved test must not fail on a busy machine: FolderTaskFeed.Refresh waits only SeekPatience for a repository to open, so wait for what you assert. Do not weaken TestTierTests.
>
> Not yours: taking the `process` mark off tests that start nothing and writing the reason comments is SAL-PL-21m.3; HostTests.cs's shared fixture and markup assertions are SAL-PL-21u and r. Leave other test projects, tests/Salon.Eval.Tests and src/Salon.Eval alone.
>
> The machine's queue can make `build` and `test` wait long and a step is stopped at its time limit: work class by class, run them early, and if you cannot finish, split in good time, ticking only what is built and verified.
>
> Done when `build` and `test` pass, every changed `process` or `slow` class has been run through the `test` tool's selection, and your last message gives the report "How a deletion is checked" asks for: tests removed (if any) and merged, counts before and after by tier, the first tier's total and time before and after, and which tests stay on git and why.
>
> The part's line: Move the other host tests that need git only as a fixture to the simulation and the first tier, say where the host cannot be given the simulation, in which case the tests stay, and report as "How a deletion is checked" says.
>
> This is part SAL-PL-21m.2 of step SAL-PL-21m of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Move host tests to the first tier.** Tests of `tests/Salon.Host.Tests` that need git only as a fixture, such as feed tests in `DeskTests` whose subject is a conversation log, move to the simulation and the first tier where the host can be given the simulation; where the host cannot, the step's last message says so and the tests stay. Tests of `tests/Salon.Host.Tests` that start nothing, such as some in `ServeTests`, lose a class's `process` mark. Each class or test of `tests/Salon.Host.Tests` that still uses `TestRepo` has a comment above its `process` mark saying why. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I moved 30 host tests onto `SimulatedTestRepo` and the first tier, and ticked SAL-PL-21m.2. `build` passed, the first tier passed, and the changed `process` classes passed when run by name.  **What moved**  \| Tests moved \| Where they are now \| \|---\|---\| \| 10 machine feed \| `MachineFeedTests` \| \| 9 archive feed \| `FolderTaskFeedArchiveTests` \| \| 2 friction \| `FrictionHostTests` \| \| 1 held workflow feed \| `HeldWorkflowFeedTests` \| \| 2 held refresh \| `HeldRefreshTests` \| \| 4 plan runner \| `PlanRunnerSimulatedTests` \| \| 2 plan owner feed \| `PlanOwnerFeedTests` \|  No tests were removed or merged, and the moved tests keep their names.  - **One assertion is worded differently:** the plan runner test no longer searches `git worktree list` for `plan-`. It now asserts that the simulated repository has no working copies. - **Seam under `src/`:** `PlanRunner` has a new internal `Scheduling` hook, called when it makes a repository's scheduler. Tests use it to answer plan checks without starting a process. The server does not set it, so behaviour is unchanged. - **Test helpers:** a `SimulatedTestRepo` can now be made `beside` another, so one source control opens both. I also added `AnswerChecks` and linked the archives file into the host test project.  **Counts for `Salon.Host.Tests`** (counted by searching the source; `[Fact]` / `[Theory]` / `[InlineData]` rows)  \| Tier \| Before \| After \| \|---\|---\|---\| \| first \| 126 / 13 / 83 \| 156 / 13 / 83 \| \| `process` \| 234 / 22 / 74 \| 204 / 22 / 74 \| \| `slow` \| 21 / 2 / 4 \| 21 / 2 / 4 \| \| `live` \| 0 \| 0 \|  I did not recount the other test projects, as none of their tests changed.  **First tier total:** 7,909 tests after, of which 239 are host tests. Before was 7,879 and 209, worked out by subtracting the 30 moved tests rather than run. After the change, the whole `test` call took 110 s and the host tests 7 s. I did not measure the time before.  **What stays on git, and why** - **Server built:** `HostTests`, `HeldRefreshHostTests`, `HeldFeedRepositoryTests`, `FolderHostTests`, `UsageHostTests`, `ServeTests`, `PageTimingTests`, the desk page and host classes, `PlanMovesHostTests` and the fresh archive command tests. The server cannot be given the simulation. - **`salon` or another process started:** the launcher, task lock, stop, hand-off, intervene, queue, install and repos classes, and the desk command-line and whole-run classes. - **`MachineCommands`:** it takes no source control. This keeps the machine command and machine archive command tests on git, with the two `PlanOwnerHostTests` refusal tests. - **Desk turn classes:** they were listed as likely movable, but they cannot move. Their shared setup is built on real git, and they start `salon` or tasks. - **Real git is the subject:** `FolderTaskFeedGitTests` and the new `MachineFeedGitTests`, which holds two tests about whether a folder counts as a repository. - **Real timer or clock:** one test each in `FeedTests` and `DeskFeedTests`. - **Left for SAL-PL-21m.3:** some tests still marked `process` start nothing, such as the mock test in `PlanMovesHostTests`. | 302627 | 4e8f72c2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The moved tests keep their assertions. The assertion that no `plan-` worktree remains, in `PlanRunnerSimulatedTests`, became `WorkingCopyCount() == 0`, which is the simulation's equivalent and what other simulated plan tests already use. `Recording(null)` became `Refusing`, which refuses each start and records it in the same way. `PlanRunnerSimulatedTests` uses the same plan text and approval as the git fixture. - The src seam is `PlanRunner.Scheduling` (`src/Salon.Host/PlanRunner.cs:82-83,100`). It is an internal, init-only hook that is called once each time a scheduler is made. Its only use is to set `SimulatedChecks` on the scheduler. It is small and changes no behaviour, so it fits what the task allows. - The two `MachineFeedTests` that ask whether the feed's own look takes a folder for a repository moved to `MachineFeedGitTests` (process tier, `tests/Salon.Host.Tests/MachineTests.cs:386-431`). These are a git folder kept elsewhere and a subfolder that is not a repository. The reason for keeping them on git is sound. One of them swapped its own stopwatch loop for `HeldTask.WaitFor`, which has the same 60-second limit, so nothing is lost. - Busy machine: every moved test that counts what the feed found now waits through `Until.True` or `LookFor` instead of trusting a single `Refresh`. The default clock is `NothingHeld`, but `LastTimes` and the wait are measured with `Stopwatch`, so the assertions that depend on time still hold. The `A_missing_repository…ten_seconds` test still passes its own `HandClock`. - These listed classes were left in the process tier, and I agree each one needs the real thing: `PlanMovesHostTests`, the Desk turn classes in `DeskTurnTests.cs`, and the rest of `PlanOwnerHostTests`. They start `salon` through `DeskWorld.Salon`, build the server with `HostApp.Build`, or go through `MachineCommands` and `LaunchRepo`, none of which can be given the simulation. I could not see the implement step's last message, so I cannot confirm that it says this or that it gives the counts and timings report that "How a deletion is checked" asks for. The owner should check it. - No test was removed outright. `TestTierTests` was not touched. Ticking m.2 matches the work done. - Verified: I ran the changed and split classes by name, with 35 passing in 47s. That covers both the process-tier classes (`MachineFeedGitTests`, `HeldRefreshHostTests`, `HeldFeedRepositoryTests`) and the moved first-tier classes (`MachineFeedTests`, `FolderTaskFeedArchiveTests`, `PlanRunnerSimulatedTests`, `PlanOwnerFeedTests`, `HeldWorkflowFeedTests`, `HeldRefreshTests`, `FrictionHostTests`). The process-tier `PlanRunnerTests` and `PlanOwnerHostTests` (the git half of each) were not run here. | 198920 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,909 tests passed

## Tool calls

- implement attempt 1: `test` 6, `report` 1, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Budget

- stopped at the budget of plan SAL-PL-21: 14030134 of 13750000 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit or its plan's budget

## Friction

- stopped: stopped at the budget of plan SAL-PL-21
- waited: the budget stop stood 1 h 23 min until it was acted on
- review finding: review attempt 1: passed with findings: "- No blocking findings. The moved tests keep their assertions. The assertion that no `plan-` worktree remains, in `PlanRunnerSimulatedTests`, became `WorkingCopyCount() == 0`, which is the simulation's equivalent and what other simulated plan tests already use. `Recording(null)` became `Refusing`, which refuses each start and records it in the same way. `PlanRunnerSimulatedTests` uses the same plan text and approval as the git fixture. - The src seam is `PlanRunner.Scheduling` (`src/Salon.Host/PlanRunner.cs:82-83,100`). It is an internal, init-only hook that is called once each time a scheduler is made. Its only use is to set `SimulatedChecks` on the scheduler. It is small and changes no behaviour, so it fits what the task allows. - The two `MachineFeedTests` that ask whether the feed's own look takes a folder for a repository moved to `MachineFeedGitTests` (process tier, `tests/Salon.Host.Tests/MachineTests.cs:386-431`). These are a git folder kept elsewhere and a subfolder that is not a repository. The reason for keeping them on git is sound. One of them swapped its own stopwatch loop for `HeldTask.WaitFor`, which has the same 60-second limit, so nothing is lost. - Busy machine: every moved test that counts what the feed found now waits through `Until.True` or `LookFor` instead of trusting a single `Refresh`. The default clock is `NothingHeld`, but `LastTimes` and the wait are measured with `Stopwatch`, so the assertions that depend on time still hold. The `A_missing_repository…ten_seconds` test still passes its own `HandClock`. - These listed classes were left in the process tier, and I agree each one needs the real thing: `PlanMovesHostTests`, the Desk turn classes in `DeskTurnTests.cs`, and the rest of `PlanOwnerHostTests`. They start `salon` through `DeskWorld.Salon`, build the server with `HostApp.Build`, or go through `MachineCommands` and `LaunchRepo`, none of which can be given the simulation. I could not see the implement step's last message, so I cannot confirm that it says this or that it gives the counts and timings report that "How a deletion is checked" asks for. The owner should check it. - No test was removed outright. `TestTierTests` was not touched. Ticking m.2 matches the work done. - Verified: I ran the changed and split classes by name, with 35 passing in 47s. That covers both the process-tier classes (`MachineFeedGitTests`, `HeldRefreshHostTests`, `HeldFeedRepositoryTests`) and the moved first-tier classes (`MachineFeedTests`, `FolderTaskFeedArchiveTests`, `PlanRunnerSimulatedTests`, `PlanOwnerFeedTests`, `HeldWorkflowFeedTests`, `HeldRefreshTests`, `FrictionHostTests`). The process-tier `PlanRunnerTests` and `PlanOwnerHostTests` (the git half of each) were not run here."

## Files reported changed

- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.Pilot.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/FrictionHostTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/Salon.Host.Tests.csproj`
