---
task: 20261201-0246-reviewed
address: SAL-TK-94
workflow: reviewed
steps: SAL-PL-2b
stopped: reviewed
started: 2026-11-30T15:46:00Z
ended: 2026-11-30T16:00:24Z
branch: sal/tk-94
base: 4434cfe00e8b0ed9c29280af82a7a24f5cfa9854
tokens: 314624
budget: 0
---

# Task 20261201-0246-reviewed

## Task

> Why: everything the user decides about a plan is a `salon plan` command today. The page shows a plan and offers nothing. A later step (c) draws the moves in the right-hand column using the interface you define here; draw no UI in this step.
>
> Where (check against the branch you start from):
> - `src/Salon.Cli/PlanCheck.cs`: `Decide` (approve), `Revise`, `Reject`, `Change` (approve/reject a numbered change), `Budget`, `DeclineAsync`. It shows how each engine call is made and what is printed. `src/Salon.Cli/Program.cs` shows the arguments, e.g. `SpendingLimit.Of(folder, SalonHome.Root)` and `EndTaskAsync`.
> - Engine: `PlanLandings` (Open, Approve, Revise, Reject), `PlanChanges` (Approve, Reject), `PlanBudgets` (Raise, Stopped), `PlanDeclines` (Decline), and after a decline `PlanTasks.DropEnded` and `PlanSummaries.Declined`, in `src/Salon.Engine`.
> - `src/Salon.UI/ITaskCommands.cs`: `CommandOutcome` and the pattern of default methods that refuse.
> - `src/Salon.Host/HostApp.cs` registers the services for the real and the shown-only apps; `src/Salon.Host/SpendingCommands.cs` is a commands interface implemented in the host. `src/Salon.Cli/MachineCommands.cs` implements `ITaskCommands` and `IPlanCommands`. `src/Salon.Mock/MockWorld.cs` is the mock host.
>
> What is wanted:
> 1. Define `IPlanMoves` in `Salon.UI`: what a page may ask to have done to a plan. The moves are: approve the landing that waits; send it back with a note; reject it; approve the change that waits; reject it; add to the budget; and decline the plan. Each gives a `CommandOutcome`. A repository is named by its key, as in `ITaskCommands`. `RepositoryPlan` in `Salon.Core` is the existing pair of a repository and its plan: define no other.
> 2. `Salon.Host` implements it with the same engine code the commands use, so the page and the command cannot differ. Where the command does more than one engine call (decline: end each task still under way, then drop the ended ones and write the summary; approve: the spending argument and the held / not-yet-merged results), the sequence must be shared or matched exactly. `Salon.Host` cannot call into `Salon.Cli`, so move shared logic to where both can use it, or hand the host what it needs (ending a task is done today by the CLI's `abandon`).
> 3. The outcome tells the user what happened in a short message: refusals from the engine (nothing waits, a change number that does not wait, tokens not more than none, plan not approved or ended, unlisted repository, and so on) come back as `Done: false` with the reason, not as exceptions. An approval that is recorded but not merged, and a decline that leaves tasks not ended, must say so truthfully.
> 4. The mock and test hosts refuse each move.
> 5. Register it in `HostApp` where the real server offers commands, so a page can get it from services.
>
> Bounds: a page does nothing itself, it asks through the `Salon.UI` interface. `Salon.Core` does no I/O; `Salon.Core` and `Salon.Engine` name nothing of Claude Code.
>
> Done when: tests cover each move succeeding and each refusal, including the mock's refusals, and all tests pass. Existing plan tests show how to set up a plan; a test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
>
> The step's line, as the user approved it: This step defines `IPlanMoves` in `Salon.UI`, what a page may ask to have done to a plan: approve, send back with a note or reject the landing that waits, approve or reject the change that waits, add to the budget, and decline, each giving a `CommandOutcome`; `Salon.Host` implements it with the engine code the `salon plan` commands use, the mock and test hosts refuse each, and tests cover each move and each refusal.
>
> This is step SAL-PL-2b of the plan in docs/salon/plans/SAL-PL-2-a-plan-on-the-page-may-be-acted-on.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `IPlanMoves` is in place with all seven moves, and a page can get it from services. No UI was drawn. The default test run passes (5,472 tests), as do the process-tier classes I selected for the host, launcher, CLI and plan code. I didn't run every process, slow or live test in the repository.  - **Interface:** `IPlanMoves` is in `Salon.UI`. Each move returns a `CommandOutcome`, and refuses by default, which is what the mock and the test hosts do. - **Host:** `PlanMoves` calls the same engine code as the `salon plan` commands. Engine refusals come back as `Done: false` with the reason. - **Approve:** if the approval is recorded but the landing is held, the result is `Done: false` and says why. If it is only waiting for the server to merge it, the result is `Done: true` and says it isn't merged yet. - **Decline:** the command and the page now share one sequence, `PlanDeclines.DeclineAndEndAsync`. If any task is left running, the result is `Done: false` and names it. - **Ending tasks:** the host ends them through a new `IPlanTaskEnding` interface, which `MachineCommands` implements by running `salon abandon`. I kept it out of `IPlanCommands` because an existing test fixes that interface's methods, so that nothing a plan owner can reach makes the user's decisions. - **One engine change:** `PlanBudgets.Raise` now refuses zero or fewer tokens itself. - **One limit:** ending a task waits up to a minute for `abandon` to finish. After that the task is reported as not ended, even if it ends later, and declining again finishes the job. | 255349 | e6a716b8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - `IPlanMoves` (src/Salon.UI/IPlanMoves.cs) has all seven moves. Each takes a repository key and returns a `CommandOutcome`, and each refuses by default. No pair type is added beside `RepositoryPlan`. - `PlanMoves` (src/Salon.Host/PlanMoves.cs) makes the same engine calls, with the same messages, as `PlanCheck.Decide`, `Revise`, `Reject`, `Change` and `Budget`. On the server, spending goes through `SpendingLimit.Of(folder, desks)` with `desks = SalonHome.Root`, which is what the CLI passes. An approval that is held comes back as `Done: false` and says it was 'Approved, and not merged'. An approval that is waiting on the server is done, and says it is not merged yet. - The decline sequence is now shared in `PlanDeclines.DeclineAndEndAsync`, which both the CLI and the host use. It ends each task, then drops the ended ones and writes the summary only when every task ended. If any task is left, the host gives `Done: false` with 'Not ended: …'. To end tasks, the host uses `IPlanTaskEnding`. `MachineCommands` implements it with `TaskLauncher.EndAsync`, which runs `abandon` and accepts the same exit codes as the CLI's `EndTaskAsync` (Ok, Escalated, BudgetExceeded). - Engine refusals and unexpected errors come back as `Done: false` with the reason, and are never thrown. The same goes for an unlisted repository and an address that is not a plan. The engine now refuses tokens ≤ 0 too, so the page cannot get past the check the CLI does when it parses the number. - In `HostApp`, the real server registers `PlanMoves` when there are commands. Commands that cannot end tasks get `NoPlanMoves`. On the shown-only app, the mock is registered as `IPlanMoves`, and `MockWorld` refuses through the default methods. - The tests cover each move succeeding and each refusal, including the mock and a test host refusing every move. The tests that start a process carry `[Trait("Tier", "process")]`. I ran PlanMovesTests and PlanMovesHostTests: they pass. - Nit: `HostApp.cs:104` has no space after `?` (`?new PlanMoves`). | 59275 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 3, `test` 4
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Engine/PlanBudgets.cs`
- `src/Salon.Engine/PlanDeclines.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/IPlanTaskEnding.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/IPlanMoves.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
