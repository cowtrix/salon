---
task: 20261214-1840-reviewed
address: SAL-TK-391
workflow: reviewed
steps: SAL-PL-33c.2
stopped: reviewed
started: 2026-12-14T07:40:33Z
ended: 2026-12-14T07:57:57Z
branch: sal/tk-391
base: 0f81531eb235ad5e80a91a58bdce9da3d50b0c37
tokens: 741681
by-model: claude-opus-5-5=178440, claude-sonnet-5-5=384801
budget: 0
---

# Task 20261214-1840-reviewed

## Task

> This is part of step SAL-PL-33c of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Your part's line is added to this brief and says what you are to do.
>
> WHAT IS THERE (SAL-PL-33c.1)
> `Composition.Inside(...)` in src/Salon.Cli/Composition.cs puts `salon` together for a caller that shares its process, and tests/Salon.Host.Tests/InProcessSalon.cs runs a command line that way on a simulated repository, or a server. CommandsKeepToWhatTheyAreGivenTests guards that no command reads the process's folder or writes to Console. ReposCommandTests and ServeCommandTests show the way.
>
> YOURS AND NOT YOURS
> Yours are the tests of the plan commands, of `validate` and of `salon desk` turns, and in HandOffTests the two tests your line names. SAL-PL-33c.3 takes every other command's tests and may run at the same time: leave those alone. SAL-PL-33d in the plan says which real runs stay, and which tests move to a stand-in for launches; do not move either.
>
> WATCH
> - tests/Salon.Engine.Tests cannot reach InProcessSalon today: it is in Host.Tests, and Salon.Cli shows its internals only to Host.Tests. SAL-PL-33c.3 may need the same. If you need it, move InProcessSalon.cs to tests/Salon.Engine.Tests, link it into Host.Tests as SimulatedTestRepo.cs is linked, and add `InternalsVisibleTo Salon.Engine.Tests` to Salon.Cli.csproj, changing no more of it than that needs, so the two merge easily.
> - A command that drives a task hands over to another process unless given `--wait`.
> - TestTierTests decides a test's tier from its source text.
>
> DONE
> The solution builds and the tests pass. Each moved test still fails for the fault it caught before. Your account names each command that no real run covers afterwards.
>
> The part's line: **Plan, validate and desk commands.** Each test of the plan commands, `validate` and the turns of `salon desk` with the fake provider that needs no second process, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`, and in `HandOffTests` the test of a command that drives nothing and the test of where `--wait` is refused, runs inside the test on the simulation, in the first tier where it starts nothing. The step's account names each command that no real run covers afterwards.
>
> This is part SAL-PL-33c.2 of step SAL-PL-33c of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md. The step's line, as the user approved it: **Commands run inside the test.** `Salon.Cli` offers a way to run a command line in the caller's process with the things that the caller registers, which uses no process-wide working folder, console or `SALON_HOME`. Each test of a command that needs no second process runs the command that way on the simulation, and in the first tier where the test starts nothing. Such tests include those of `salon repos`, the plan commands, `validate`, the refusals of usage and the turns of `salon desk` with the fake provider, in `tests/Salon.Host.Tests` and `tests/Salon.Engine.Tests`. In `HandOffTests`, the test of a command that drives nothing and the test of where `--wait` is refused run that way too. A server can be started that way and stopped by the test, and the tests of `ServeCommandTests` that SAL-PL-33d does not keep real run that way. A test fails where a command reads the process's working folder or writes to `Console` in place of what the command was given. The step's account names each command that no real run covers afterwards.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The tests in this part that need no second process now run inside the test on the simulation, in the first tier. I've ticked `SAL-PL-33c.2`.  **What moved** - **Plan commands:** the four `plan check` and `plan approve` tests in `PlanCheckTests` now run whole command lines. - **`validate`:** four tests moved from `SummaryAndCliTests` into the new `ValidateCommandTests`. - **Desk turns:** the tests that need no second process are now in the new `DeskCommandTests`, or unmarked in place in `DeskTurnTests`. - **`HandOffTests`:** the test of a command that drives nothing and the test of where `--wait` is refused are now in a first-tier class, `HandOffInsideTests`. - **Shared setup:** `InProcessSalon.cs` moved to `tests/Salon.Engine.Tests` and is linked into `Host.Tests`. I added `InternalsVisibleTo Salon.Engine.Tests` to `Salon.Cli.csproj` so the `validate` tests can reach it. There are no new package or project references.  **Commands with no real run afterwards** (from searching the tests) - **`salon plan …`:** no test starts the real `salon` with any plan command. They had none before either: the old `PlanCheck` tests called the class directly. - **Commands that drive nothing, handed to another process:** the success case no longer has a real run. That was the `answer` test I moved, which checked that output and a zero exit code come back to the caller. The refusal test still runs this path for real with non-zero exits, and `SAL-PL-33d` moves it to the stand-in. - **Still covered for now:** `validate` (in the install tests), `desk say`, `desk turn` and `answer` still have real runs elsewhere. `SAL-PL-33c.3` and `SAL-PL-33d` may move some of them.  **Checks** - The build passed. - The new and moved test classes passed, as did `TestTierTests`. - I did not run the whole first tier, which the next step does, or any tests marked `process`.  **One thing for `SAL-PL-33d`:** a test in `DeskTurnTests` that runs several `desk say` and `desk turn` processes at once is still a real run. It does need several processes, but the plan's list of real runs to keep does not name it, so that step should decide whether it stays. | 384801 | 775ac199 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking defect found. The validate tests (`ValidateCommandTests`), the desk turns (`DeskCommandTests`, `DeskFailedTurnTests`, `DeskWithoutModelTests`), the `plan check` and `plan approve` tests (`PlanCheckTests`) and the two `HandOffTests` cases (`HandOffInsideTests`) run real command lines inside the test on the simulation, in the first tier. Their assertions are carried over intact. I found no validate test or single-process desk turn still starting the real salon that belongs to SAL-PL-33c.2. - Not blocking, and missing from the step's account: 18 files in `tests/Salon.Engine.Tests` (for example `PlanBudgetTests`, `PlanChangeTests`, `PlanDeclineTests`, `PlanGateMovesTests`, `PlanTerritoryTests`) and `tests/Salon.Host.Tests/FeedTests.cs:501` still call `new PlanCheck(...)` directly instead of running a plan command line. None of the Engine.Tests files I searched is marked `process` or uses real git, so they meet SAL-PL-33c.2's own words: inside the test, on the simulation, first tier. The wording of the parent step SAL-PL-33c, 'runs the command that way', could be read to want a command line. As it stands, I found no test that covers how `src/Salon.Cli/Program.cs:260-279` reads the arguments of most plan commands (show, budget, change, decline, done and others). SAL-PL-33c.3 covers 'every other command', so nothing left in the plan clearly picks this up. - Not blocking, and disclosed by the author: `HandOffInsideTests`' test of a command that drives nothing runs `--detached answer ...`, which is only the side that is handed to. The caller's side, where `TaskLauncher.DetachAsync` relays the output and exit code of a child that succeeded without driving a task, is no longer covered for that case. The plan orders this test moved inside, so the gap follows from the plan. SAL-PL-33d's stand-in tests are the natural place to cover it. - Trivial: `using Salon.Engine;` in `tests/Salon.Engine.Tests/ValidateCommandTests.cs` is redundant inside the namespace `Salon.Engine.Tests`. - Verified: the affected test classes pass (84 passed, 0 failed, 0 skipped), and salon's own build and test checks passed before this step. By reading and searching I confirmed the account's statements that `validate` keeps a real run (`InstallTests.cs:143`) and that no test gives a plan command to a real salon. - Not verified: I ran no process-tier tests. I changed no code to prove that each moved test still fails for the fault it caught before; I judged that by reading. Nothing within the task was left undone by this review. | 356880 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,262 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- No blocking defect found. The validate tests (`ValidateCommandTests`), the desk turns (`DeskCommandTests`, `DeskFailedTurnTests`, `DeskWithoutModelTests`), the `plan check` and `plan approve` tests (`PlanCheckTests`) and the two `HandOffTests` cases (`HandOffInsideTests`) run real command lines inside the test on the simulation, in the first tier. Their assertions are carried over intact. I found no validate test or single-process desk turn still starting the real salon that belongs to SAL-PL-33c.2. - Not blocking, and missing from the step's account: 18 files in `tests/Salon.Engine.Tests` (for example `PlanBudgetTests`, `PlanChangeTests`, `PlanDeclineTests`, `PlanGateMovesTests`, `PlanTerritoryTests`) and `tests/Salon.Host.Tests/FeedTests.cs:501` still call `new PlanCheck(...)` directly instead of running a plan command line. None of the Engine.Tests files I searched is marked `process` or uses real git, so they meet SAL-PL-33c.2's own words: inside the test, on the simulation, first tier. The wording of the parent step SAL-PL-33c, 'runs the command that way', could be read to want a command line. As it stands, I found no test that covers how `src/Salon.Cli/Program.cs:260-279` reads the arguments of most plan commands (show, budget, change, decline, done and others). SAL-PL-33c.3 covers 'every other command', so nothing left in the plan clearly picks this up. - Not blocking, and disclosed by the author: `HandOffInsideTests`' test of a command that drives nothing runs `--detached answer ...`, which is only the side that is handed to. The caller's side, where `TaskLauncher.DetachAsync` relays the output and exit code of a child that succeeded without driving a task, is no longer covered for that case. The plan orders this test moved inside, so the gap follows from the plan. SAL-PL-33d's stand-in tests are the natural place to cover it. - Trivial: `using Salon.Engine;` in `tests/Salon.Engine.Tests/ValidateCommandTests.cs` is redundant inside the namespace `Salon.Engine.Tests`. - Verified: the affected test classes pass (84 passed, 0 failed, 0 skipped), and salon's own build and test checks passed before this step. By reading and searching I confirmed the account's statements that `validate` keeps a real run (`InstallTests.cs:143`) and that no test gives a plan command to a real salon. - Not verified: I ran no process-tier tests. I changed no code to prove that each moved test still fails for the fault it caught before; I judged that by reading. Nothing within the task was left undone by this review."

## Files reported changed

- `src/Salon.Cli/Salon.Cli.csproj`
- `tests/Salon.Engine.Tests/InProcessSalon.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/ValidateCommandTests.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/DeskTurnTests.cs`
- `tests/Salon.Host.Tests/HandOffTests.cs`
- `tests/Salon.Host.Tests/PlanCheckTests.cs`
- `tests/Salon.Host.Tests/Salon.Host.Tests.csproj`
