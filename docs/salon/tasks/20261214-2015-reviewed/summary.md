---
task: 20261214-2015-reviewed
address: SAL-TK-395
workflow: reviewed
steps: SAL-PL-33q
stopped: reviewed
started: 2026-12-14T09:15:11Z
ended: 2026-12-14T09:24:19Z
branch: sal/tk-395
base: b74fd6a768dd456a0301d9b222a8cd37989acd3f
tokens: 272051
by-model: claude-opus-5-5=79968, claude-sonnet-5-5=112115
budget: 0
---

# Task 20261214-2015-reviewed

## Task

> This is a step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Your step's approved line is added to this brief and is the full specification.
>
> WHERE
> - src/Salon.Eval/TaskEvals.cs: `LayOut` makes the fixture a repository by calling git itself, and `AnswerAsync` runs `git worktree add`. `TaskSettings` is what `TaskEvals` is given, source control included.
> - src/Salon.Cli/EvalCommand.cs makes the `TaskSettings`.
> - tests/Salon.Host.Tests/EvalTasksCommandTests.cs holds the tests. EvalCommandTests.cs, beside it, already uses `SimulatedSourceControl.Create`.
>
> WATCH
> - `IRepository.AddWorkingCopy` takes a commit, and `AnswerAsync` has the task's branch. The check must still see what the task's branch holds.
> - The fixture today sets its own user, `core.autocrlf` and no signing. The git implementation keeps those.
> - The simulation's state lives in one process's memory, so a `git` command in a fixture's checks or in a case's `run` cannot see it.
> - TestTierTests decides a test's tier from its source text; a test that still starts a process keeps the `process` mark.
>
> DONE
> The solution builds and the tests pass. `salon eval tasks` behaves as before, and each moved test still fails for the fault it caught.
>
> The step's line, as the user approved it: **Eval fixtures run on the simulation.** `Salon.Eval` defines an interface that makes a folder of fixture files a repository, and `TaskEvals.LayOut` uses the interface. The implementation on git, in `src/Salon.Eval`, keeps the present `git` calls, and `salon eval` gives that implementation and its source control to `TaskEvals` (`src/Salon.Cli/EvalCommand.cs`). `AnswerAsync` adds the known-answer checkout with `IRepository.AddWorkingCopy` and no longer runs `git worktree add`. In `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`, the test of a task run to its gate stays on real git, in a class of its own. The other three `process` tests make their fixtures in the simulation, with checks and known-answer commands that are not `git` commands. A moved test still fails for the fault the test caught before, and `salon eval tasks` behaves as before.
>
> This is step SAL-PL-33q of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've built SAL-PL-33q and ticked it: the eval fixtures now run on the simulation. The build passes, and the tests I selected by name pass, including the `process` ones among them.  **Changes** - **New interface:** `IFixtureRepositories` in `src/Salon.Eval/FixtureRepositories.cs` makes a fixture folder a repository. `GitFixtureRepositories` keeps the same `git` calls as before. - **Wiring:** `TaskSettings` now requires `Fixtures`. `salon eval` passes it from `EvalWorld.Fixtures`, which defaults to git. - **Known-answer check:** `AnswerAsync` now uses `IRepository.AddWorkingCopy` on the head of the task's branch, instead of `git worktree add`. - **Tests:**   - The run to a gate stays on real git, in `EvalTasksOnGitCommandTests`.   - The other three use the simulation, with `exit 0` as the check and `findstr` (or `grep` off Windows) as the known-answer command.   - The two blocked-task tests lost their `process` mark, so they are now in the first tier.   - The cap test still starts processes and keeps the mark. It now also asserts that both runs pass, so a broken simulated known-answer check can't go unnoticed.  No package or project reference was added. `docs/salon/design.md` still describes the behaviour correctly, so I left it alone.  **Not verified** - That the two newly unmarked tests start no process comes from reading the code: their agent gives no work, so no check or known-answer command runs. I didn't observe it at run time. - I didn't break the code on purpose to watch the moved tests fail. Their original assertions are unchanged. - The `grep` branch for non-Windows machines hasn't been run. - I didn't run `salon eval tasks` against a real provider. | 112115 | f667f855 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault found: SAL-PL-33q is built whole, and its tick in the plan is right. `GitFixtureRepositories` (src/Salon.Eval/FixtureRepositories.cs) makes the same seven git calls, in the same order, as `LayOut` made before. `TaskSettings.Fixtures` is required. `salon eval` passes the git implementation beside its own source control (src/Salon.Cli/EvalCommand.cs). - `AnswerAsync` (src/Salon.Eval/TaskEvals.cs:253) resolves the task's branch to its head commit and gives that to `AddWorkingCopy`, so the check still sees what the task's branch holds. On git this is still a detached `worktree add`. The test on real git asserts that the known answer passes. - The moved tests keep their assertions. `No_task_is_started_past_the_cap…` now also asserts that both runs pass, which needs the simulated checkout to hold the agent's file. `A_task_whose_agent_gives_no_answer_is_blocked` asserts only `Blocked`, which a task that broke for another reason also gives. It was as weak before this change. `No_further_task_is_started_at_the_providers_limit` uses the same set-up and requires the provider-limit exit code, so a broken simulated fixture would show there. - I ran `EvalTasksCommandTests`, `EvalTasksOnGitCommandTests`, `TaskCaseTests`, `TestTierTests` and `EvalCommandTests` by name, `process` tests included. All passed. That the two tests without a mark start no process I checked only by reading: they end before any check or known-answer command, and `TestTierTests` accepts them. - Not verified: `salon eval tasks` against a real provider, the `grep` known-answer command used off Windows, and the moved tests failing on a fault put in on purpose, since I may not change files. | 159936 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,333 tests passed

## Tool calls

- implement attempt 1: `test` 1, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- No fault found: SAL-PL-33q is built whole, and its tick in the plan is right. `GitFixtureRepositories` (src/Salon.Eval/FixtureRepositories.cs) makes the same seven git calls, in the same order, as `LayOut` made before. `TaskSettings.Fixtures` is required. `salon eval` passes the git implementation beside its own source control (src/Salon.Cli/EvalCommand.cs). - `AnswerAsync` (src/Salon.Eval/TaskEvals.cs:253) resolves the task's branch to its head commit and gives that to `AddWorkingCopy`, so the check still sees what the task's branch holds. On git this is still a detached `worktree add`. The test on real git asserts that the known answer passes. - The moved tests keep their assertions. `No_task_is_started_past_the_cap…` now also asserts that both runs pass, which needs the simulated checkout to hold the agent's file. `A_task_whose_agent_gives_no_answer_is_blocked` asserts only `Blocked`, which a task that broke for another reason also gives. It was as weak before this change. `No_further_task_is_started_at_the_providers_limit` uses the same set-up and requires the provider-limit exit code, so a broken simulated fixture would show there. - I ran `EvalTasksCommandTests`, `EvalTasksOnGitCommandTests`, `TaskCaseTests`, `TestTierTests` and `EvalCommandTests` by name, `process` tests included. All passed. That the two tests without a mark start no process I checked only by reading: they end before any check or known-answer command, and `TestTierTests` accepts them. - Not verified: `salon eval tasks` against a real provider, the `grep` known-answer command used off Windows, and the moved tests failing on a fault put in on purpose, since I may not change files."

## Files reported changed

- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Eval/FixtureRepositories.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `tests/Salon.Eval.Tests/TaskCaseTests.cs`
- `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`
