---
task: 20261217-0125-reviewed
address: SAL-TK-500
workflow: reviewed
steps: SAL-PL-44n
stopped: reviewed
started: 2026-12-16T14:25:53Z
ended: 2026-12-16T14:41:44Z
branch: sal/tk-500
base: 41aa0cde5efc7164c0775d5c318104f907b09c46
tokens: 468052
by-model: claude-opus-5-5=61500, claude-sonnet-5-5=345052
budget: 0
---

# Task 20261217-0125-reviewed

## Task

> Wanted: a Specialist can start a task on its own within its grant, and one dispatch yields exactly one task however it is repeated or interrupted. Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided": "Dispatch is independent"; choice 2; "Open", on recovery).
>
> Already built: activation and effective grant, a Specialist's room and tools (Salon.Engine/SpecialistRoom.cs, Salon.Core/SpecialistAgent.cs; today only `note` and `listeners`), spending bounds with a dispatch check (SAL-PL-44f), concept address requests at task start (SAL-PL-44k) and the effective write authority of a delegated task (SAL-PL-44m).
>
> - Give the Specialist a tool to start a task with a description and a permitted workflow, with no approval asked to start it. Use the existing task starts, and attribute the task to the Specialist. It can follow the outcomes of its own tasks.
> - Record the dispatch identity durably before launching. After an interrupted start, reconcile against the task log before trying again. The plan's "Open" asks first how the installed command resumes an unfinished start from the same task id: check that in the code, and demonstrate the recovery, as automatic turns (SAL-PL-44q) depend on it.
> - At dispatch, refuse unless the Specialist is active and not paused, both spending limits allow it, and the effective grant allows the workflow, territory and rights. A refusal says why and starts nothing, and spends no address.
> - A delegated task never lands without a person's approval, whatever its workflow says. A Specialist has no tool that approves a gate or a landing, or answers for the person, and is refused if it tries.
> - Overlap between siblings blocks nothing and gives no priority: existing task and plan mechanisms handle conflicts.
> - Wire no automatic turns (SAL-PL-44q) and no page.
>
> Done when tests under the matching tests/Salon.*.Tests projects, with stand-ins, show one task after a repeated call and after an interrupted start, overlapping siblings following normal conflict handling, no task for a forbidden workflow, refusal at a limit and when paused or inactive, and landing held for the person. Update docs/salon/manual/commands.md and docs/salon/manual/server.md. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Dispatch authorised tasks once.** In Salon.Engine, Salon.Cli and Salon.Tools.Mcp expose independent dispatch to Specialists. Use existing task starts and record the dispatch identity before launching. Reconcile interrupted starts against the task log. Enforce local state, both spending limits and effective grants. Require human approval of landing and deny Specialist approval tools. With stand-ins show one task after a repeated call or interrupted start, overlapping siblings following normal conflict handling, and no task for a forbidden workflow. Update manual/commands.md and manual/server.md.
>
> This is step SAL-PL-44n of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A Specialist can now start a task within its grant and follow it, and a repeated or interrupted dispatch leaves exactly one task. Nothing calls these tools in the installed program yet, because Specialists take no turns until SAL-PL-44q. I ticked SAL-PL-44n.  **What changed** - **Tools:** `start_task` takes a key, a description and a workflow, and asks nobody's approval. `own_tasks` lists the Specialist's own tasks and where each stands. - **One dispatch, one task:** salon writes the key and the task id to `dispatches.jsonl` in the Specialist's machine folder before launching anything. - **Recovery:** if the task log never recorded the start, the same id starts again. If it did and nothing is driving the unfinished task, salon resumes it. - **Command line:** `salon task` takes `--specialist` and `--new-address`, and `TaskLauncher.Specialists` starts or resumes dispatched tasks in their own process. - **Refusals:** a paused or inactive Specialist, a spending limit or a forbidden workflow says why and makes no task. - **Texts and manuals:** I updated the Specialist's standing text, `commands.md` and `server.md`. No concept documents changed, and no packages or project references were added.  **On the plan's open question:** before this change, a start cut off before it was recorded could not be repeated or resumed under the same id. For `--specialist` starts only, it now begins over.  **Landing:** I added no new rule. Salon already refuses a workflow that doesn't end at a person's gate, and a Specialist has no tool that approves or answers.  **Tests:** the new dispatch tests and the related Specialist, authority, text-rule and task tests I selected passed. I didn't run the whole suite, and the project's filter leaves out process and slow tests.  **Not verified:** the new command-line flags, the launcher path and the two MCP methods were built but never run.  **Left for SAL-PL-44q** - It needs to pass `TaskLauncher.Specialists` into the Specialist's room. - Recovery only happens when the same key is dispatched again, so a cut-off turn has to repeat its keys.  A start that crashes after creating its branch leaves that branch behind and uses up its task number; the retry gets a new one. | 345052 | 78c44d4c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Refusals and the gate rule are reused, not new   The pause, activation, grant and both spending checks already sat in `Driver.StartAsync` (SAL-PL-44f, SAL-PL-44m). They run before any folder is made or any address is minted, so a refused dispatch only leaves a line in `dispatches.jsonl`. A later dispatch with the same key and a corrected brief rewrites that line under the same task id. A dispatch carries no `--steps`, so `WithoutLastUsersGate` never applies. The task is held at its last gate, as the tests show for `direct`. - note: A start cut off after branching uses up a TK number   When a start is cut off between `CreateBranch` and `TaskStarted`, the retry deletes the start files (`Driver.CutOffStart`) and mints a new TK address. The first branch is left behind. The concept address is kept because its claim is tied to the task id. `commands.md` documents this. There is still one task under one id, so the task is met, but the orphaned branch and the skipped number may be worth cleaning up later. - note: Synopses differ on whether --task-id is optional   `commands.md` writes `--specialist <name> --task-id <id>`, while the usage text in `Program.cs` writes `[--task-id <id>]`. This is a small inconsistency in the documentation. - unverified: The installed CLI path and MCP methods were not run   I ran no process-tier test, and none was added. `TaskLauncher.Specialists`, the `--specialist`/`--new-address` flags and the two MCP methods compile, and their code reads correctly, but nothing has run them. Nothing calls them until SAL-PL-44q, which must pass `TaskLauncher.Specialists` into `SpecialistRoomFactory.For`. - follow-up: SAL-PL-44q must repeat keys to recover   Recovery only happens when the same key is dispatched again. An automatic turn that was cut off has to repeat its dispatch keys, or the half-started task stays unfinished. | 123000 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,074 tests passed

## Tool calls

- implement attempt 1: `read_file` 48, `search_files` 45, `build` 2, `test` 5, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 8, `search_files` 3

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "This file has 1 part(s)."
- review finding: review attempt 1: passed with findings: "- note: Refusals and the gate rule are reused, not new   The pause, activation, grant and both spending checks already sat in `Driver.StartAsync` (SAL-PL-44f, SAL-PL-44m). They run before any folder is made or any address is minted, so a refused dispatch only leaves a line in `dispatches.jsonl`. A later dispatch with the same key and a corrected brief rewrites that line under the same task id. A dispatch carries no `--steps`, so `WithoutLastUsersGate` never applies. The task is held at its last gate, as the tests show for `direct`. - note: A start cut off after branching uses up a TK number   When a start is cut off between `CreateBranch` and `TaskStarted`, the retry deletes the start files (`Driver.CutOffStart`) and mints a new TK address. The first branch is left behind. The concept address is kept because its claim is tied to the task id. `commands.md` documents this. There is still one task under one id, so the task is met, but the orphaned branch and the skipped number may be worth cleaning up later. - note: Synopses differ on whether --task-id is optional   `commands.md` writes `--specialist <name> --task-id <id>`, while the usage text in `Program.cs` writes `[--task-id <id>]`. This is a small inconsistency in the documentation. - unverified: The installed CLI path and MCP methods were not run   I ran no process-tier test, and none was added. `TaskLauncher.Specialists`, the `--specialist`/`--new-address` flags and the two MCP methods compile, and their code reads correctly, but nothing has run them. Nothing calls them until SAL-PL-44q, which must pass `TaskLauncher.Specialists` into `SpecialistRoomFactory.For`. - follow-up: SAL-PL-44q must repeat keys to recover   Recovery only happens when the same key is dispatched again. An automatic turn that was cut off has to repeat its dispatch keys, or the half-started task stays unfinished."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
