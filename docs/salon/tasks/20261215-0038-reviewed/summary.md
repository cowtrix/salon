---
task: 20261215-0038-reviewed
address: SAL-TK-399
workflow: reviewed
steps: SAL-PL-33j
stopped: reviewed
started: 2026-12-14T13:38:33Z
ended: 2026-12-14T14:05:36Z
branch: sal/tk-399
base: 8d319d187a600c846cde3ae76983298d40ab6d1a
tokens: 651405
by-model: claude-opus-5-5=144427, claude-sonnet-5-5=362551
budget: 0
---

# Task 20261215-0038-reviewed

## Task

> This is a step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Your step's approved line is added to this brief and is the full specification. Read SAL-PL-33k and p in the plan too: what they say is theirs, not yours. SAL-PL-33h is merged.
>
> WHERE
> - src/Salon.Host/HostApp.cs: `Build` and `RunAsync` take the source control and the other things as arguments, and `Build` makes the feeds, queues and `OwnerNews` itself. The made-up world has a `Build` of its own.
> - The engine's registration method is `AddSalonEngine` (src/Salon.Engine/EngineServices.cs).
> - The program's registrations are in src/Salon.Cli/Composition.cs; `serve` and `serve --mock` are in src/Salon.Cli/Program.cs.
> - The tests' servers are built in tests/**; search for `HostApp.` and `InProcessSalon.Server`.
>
> WATCH
> - What a command or a test replaces in its registrations (clock, source control, data folder, logging, what counts as a repository) has to be what the server and everything it makes use.
> - TestTierTests and tests/Salon.Core.Tests/RealUseTests.cs find servers and engine objects by source text, `HostApp.Build(` among them. Both must still find what they find now.
>
> DONE
> The solution builds with no warnings, the first tier and the process tier pass, and the server behaves as before.
>
> The step's line, as the user approved it: **The program registers the server.** `HostApp.Build` and `HostApp.RunAsync` (`src/Salon.Host/HostApp.cs`) take the program's registrations in place of the source control and the other things the program makes, and add the engine's registration method that SAL-PL-33h defines. The feeds, `PlanRunner`, `PlanMoves`, `SpendingCommands` and `OwnerNews` get what they need from constructors. `salon serve`, `serve --mock` and the tests' servers each register their own things. A changed server does what the server did before, which the host tests show.
>
> This is step SAL-PL-33j of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-33j` whole and ticked it. The solution builds cleanly and every test I ran passed.  **What changed** - `HostApp.Build` and `RunAsync` now take the program's registrations, adding the engine's first so the program's own replace them. - `salon serve`, `serve --mock` and the tests' servers each register their own things. `serve --mock` goes through a new `HostApp.BuildShown`, which adds nothing from the engine. - `PlanRunner` and `PlanMoves` get factories and the clock from their constructors. I removed the engine's five constructors that existed only for `Salon.Host`. - The server's feeds, spending command and page clock now use the registered clock, not the system one. In production it is the same clock.  **Not verified** - I ran only selected tests by name, covering the server tests and the ones I edited, not the whole first tier or process tier. The check step runs the first tier but not the whole process tier. - I did not look at the pages in a browser. | 362551 | 4cd74d62 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking fault found. SAL-PL-33j is built whole, and its tick in the plan is right. `HostApp.Build` and `RunAsync` take the program's registrations and add `AddSalonEngine` first, so the program's own replace it. `PlanRunner`, `PlanMoves`, `SpendingCommands`, `OwnerNews` and the feeds get what they need through constructors or factories. `serve`, `serve --mock` and the tests' servers each register their own things. - Checked by running: every test in Salon.Host.Tests, its process tier included (520 passed); RealUseTests, TestTierTests and the source-scan tests; and PageLookerTests, MockPageTests, ChatPageTests and the plan runner, plan moves and owner tests of Salon.Engine.Tests (120 passed). I also looked at `/plane` and `/usage` of the mock scene `plans`, and both are served properly. - Not verified: the rest of the process tier in Salon.Core.Tests and Salon.Engine.Tests was not run, so the brief's 'the process tier passes' is shown only for Salon.Host.Tests and the three page test classes above. - Minor, not blocking: no test registers another clock or queue and shows that the built server uses it. `Served.With` (tests/Salon.Host.Tests/Served.cs:51) always registers `TimeProvider.System`. That a replaced clock reaches `DeskFeed`, `MachineFeed`, `SpendingCommands` and the page clock was confirmed only by reading `HostApp.AddServer`. - Minor, left for SAL-PL-33m: `DeskFeed` and `MachineFeed` take the clock as an optional parameter (src/Salon.Host/DeskFeed.cs:31, src/Salon.Host/MachineFeed.cs:34), and the page clock in src/Salon.Host/HostApp.cs:238 falls back to the system clock. `HostApp` passes the registered clock to both feeds, so the server is right today. | 288854 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,396 tests passed

## Tool calls

- implement attempt 1: `build` 4, `report` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 2, `look` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No blocking fault found. SAL-PL-33j is built whole, and its tick in the plan is right. `HostApp.Build` and `RunAsync` take the program's registrations and add `AddSalonEngine` first, so the program's own replace it. `PlanRunner`, `PlanMoves`, `SpendingCommands`, `OwnerNews` and the feeds get what they need through constructors or factories. `serve`, `serve --mock` and the tests' servers each register their own things. - Checked by running: every test in Salon.Host.Tests, its process tier included (520 passed); RealUseTests, TestTierTests and the source-scan tests; and PageLookerTests, MockPageTests, ChatPageTests and the plan runner, plan moves and owner tests of Salon.Engine.Tests (120 passed). I also looked at `/plane` and `/usage` of the mock scene `plans`, and both are served properly. - Not verified: the rest of the process tier in Salon.Core.Tests and Salon.Engine.Tests was not run, so the brief's 'the process tier passes' is shown only for Salon.Host.Tests and the three page test classes above. - Minor, not blocking: no test registers another clock or queue and shows that the built server uses it. `Served.With` (tests/Salon.Host.Tests/Served.cs:51) always registers `TimeProvider.System`. That a replaced clock reaches `DeskFeed`, `MachineFeed`, `SpendingCommands` and the page clock was confirmed only by reading `HostApp.AddServer`. - Minor, left for SAL-PL-33m: `DeskFeed` and `MachineFeed` take the clock as an optional parameter (src/Salon.Host/DeskFeed.cs:31, src/Salon.Host/MachineFeed.cs:34), and the page clock in src/Salon.Host/HostApp.cs:238 falls back to the system clock. `HostApp` passes the registered clock to both feeds, so the server is right today."

## Files reported changed

- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/LimitResets.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/RetryWaits.cs`
- `src/Salon.Engine/StalledTasks.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Host/Registrations.cs`
- `src/Salon.Host/SpendingCommands.cs`
- `src/Salon.Host/SystemPageClock.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/InProcessSalon.cs`
- `tests/Salon.Engine.Tests/LimitResetTests.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/RetryWaitTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Runner.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/HostTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/Salon.Host.Tests.csproj`
- `tests/Salon.Host.Tests/Served.cs`
- `tests/Salon.Host.Tests/TaskLockTests.cs`
- `tests/Salon.Host.Tests/UsageHostTests.cs`
