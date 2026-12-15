---
task: 20261215-1143-reviewed
address: SAL-TK-411
workflow: reviewed
steps: SAL-PL-31h
stopped: reviewed
started: 2026-12-15T00:43:12Z
ended: 2026-12-15T00:57:28Z
branch: sal/tk-411
base: d793865c462732cfb6afc6f4454a84c6b0f4c23f
tokens: 486619
by-model: claude-opus-5-5=72353, claude-sonnet-5-5=341913
budget: 0
---

# Task 20261215-1143-reviewed

## Task

> Plan SAL-PL-31, step SAL-PL-31h: a new tool `read_log` that lets a step read the log of a task or plan run its task description cites.
>
> THE STEP'S LINE (do all of it, nothing more):
> "A new tool `read_log` takes the address or id of one task or plan run. Salon offers `read_log` to an author or a reviewer whose task description cites a task or plan. `read_log` refuses any log that the task description does not cite, any path, and any linked file. `read_log` reads only from the main checkout of the step's own repository. The answer of `read_log` holds step starts and ends with their results, tool calls with how long each call took, waits in the queue, check results with their output, and escalation reasons. The answer holds no conversation text and nothing from the provider's raw stream. One call of `read_log` gives at most 20,000 characters, and the agent can ask for the next part or for one step only. The answer is marked as data and not instructions. The tool's text tells the agent to copy no secret into a committed file. The step changes `Rights.cs`, `StepTools.cs`, `McpToolServer.cs`, `PromptBuilder.cs`, `Driver.cs` and a new reader in `src/Salon.Engine`. The step states these bounds in section 5 of `docs/salon/design.md`, and states there that an agent can read a secret which a check printed. The step also changes rules 2 and 3 under 'Rules' in section 8 of `docs/salon/design.md`. Rule 2 today says that no agent reads another step's folder unless the workflow names the artifact as input. The changed rules say that `read_log` gives an author or a reviewer the log events of a cited task or plan run, and that a step's worktree still holds no `tasks/`. Tests catch a log that was not cited being given, and an answer over the limit."
>
> Already decided: citing a task or plan run in a task's description is what grants the reading; no new right in a workflow or salon.json. Reviewers get the tool too, to check what an author took from a log. Salon does not try to find secrets in free text; the bounds are which logs, which events and how much.
>
> WHERE TO LOOK (the plan was written before SAL-PL-30 landed, so read PromptBuilder.cs, McpToolServer.cs, src/Salon.Core/Texts, the page and design.md as they are now):
> - src/Salon.Core/Rights.cs: ToolsOf (~line 244) lists a step's tools; WebReadGrant and `fetch` show a tool offered on a condition. StepKind.Author is the author, StepKind.Verify the reviewer.
> - src/Salon.Engine/StepTools.cs: tool dispatch (~line 220-300), recorded ToolCallStarted/Finished, refusals; see how `fetch` marks its answer as untrusted data. src/Salon.Tools.Mcp/McpToolServer.cs declares tools. PromptBuilder.cs (~line 331) lists tools to the agent; keep any other reader of the tool list in step (e.g. src/Salon.Eval ProbeTools).
> - src/Salon.Core/Addresses.cs: addresses like SAL-TK-404 (task) and SAL-PL-31 (plan). The description is TaskStarted.Description.
> - Task logs: Driver.TasksDirectory(root)/<task id>/events.jsonl, events in src/Salon.Core/Events.cs. A plan run's log: docs/salon/plan-runs/<plan address>/events.jsonl (PlanRuns in src/Salon.Core/PlanRun.cs, PlanLog in src/Salon.Engine/PlanLog.cs). src/Salon.Engine/TaskArchive.cs reads a repository's main checkout (MainRootFolder) and already refuses links (IsLink, IsPlainFile).
> - SAL-PL-31g has just merged and added events for a base branch's check runs (src/Salon.Core/BaseFailures.cs, Events.cs); read them, and give those that are check results or escalation reasons.
>
> WATCH FOR:
> - Choose what is given by naming the kinds of event let through, so that a new event kind is left out unless added. Nothing that carries conversation text may get through.
> - Matching a citation must be exact: citing SAL-TK-40 gives nothing of SAL-TK-404, and a citation of one repository's address reads only this repository's logs.
> - An id or address must never be joined into a path unchecked; refuse linked folders as well as linked files.
> - A check's output can be far over 20,000 characters on its own: the limit holds for every call, and the next part can still be reached.
>
> TESTS: at least, a log that was not cited is refused, and no answer is over the limit; also a path or a linked file refused and no conversation text given.
>
> Change only within src/**, tests/**, docs/salon/design.md, docs/salon/concepts/** and docs/salon/manual/**.
>
> The step's line, as the user approved it: **Let a step read a cited log.** A new tool `read_log` takes the address or id of one task or plan run. Salon offers `read_log` to an author or a reviewer whose task description cites a task or plan. `read_log` refuses any log that the task description does not cite, any path, and any linked file. `read_log` reads only from the main checkout of the step's own repository. The answer of `read_log` holds step starts and ends with their results, tool calls with how long each call took, waits in the queue, check results with their output, and escalation reasons. The answer holds no conversation text and nothing from the provider's raw stream. One call of `read_log` gives at most 20,000 characters, and the agent can ask for the next part or for one step only. The answer is marked as data and not instructions. The tool's text tells the agent to copy no secret into a committed file. The step changes `Rights.cs`, `StepTools.cs`, `McpToolServer.cs`, `PromptBuilder.cs`, `Driver.cs` and a new reader in `src/Salon.Engine`. The step states these bounds in section 5 of `docs/salon/design.md`, and states there that an agent can read a secret which a check printed. The step also changes rules 2 and 3 under "Rules" in section 8 of `docs/salon/design.md`. Rule 2 today says that no agent reads another step's folder unless the workflow names the artifact as input. The changed rules say that `read_log` gives an author or a reviewer the log events of a cited task or plan run, and that a step's worktree still holds no `tasks/`. Tests catch a log that was not cited being given, and an answer over the limit.
>
> This is step SAL-PL-31h of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built all of `SAL-PL-31h` and ticked it in the plan. A step now gets `read_log` if it is an author or reviewer and its task description cites a task or plan. The build and the test run pass, and the new tests passed in a selected run that included the linked-folder one.  **What it does** - It takes an address or a task id, and optionally a part number or a single step. - It refuses logs the description doesn't cite (citing `SAL-TK-40` gives nothing of `SAL-TK-404`), any path, and linked files or folders. - It reads only from the repository's main checkout. - It gives only the event kinds named in the code, at most 20,000 characters a call, marked as data with the warning about secrets. - Of a tool call it gives the tool's name, duration and exit code, but no arguments or output. - The reader's own log records only which part was given, not the text.  The design document now states the bounds in section 5 and has the changed rules 2 and 3 in section 8. I also added a short section to `docs/salon/manual/workflows.md`.  **Choices to check in review** - **Who gets the tool:** salon's own plan tasks cite their plan in the description, so most of them will now be offered it. - **Step results:** a step's result is the agent's own final words. The step asked for results, so they are included, although they are the closest thing to conversation text in the answer. - **Plan runs:** the answer holds task starts and ends, branch and landing checks, and what stopped the run. Notes, gate findings and choices are left out. - **Ids:** a task id written in the description counts as a citation, the same as its address. - **Outside the named files:** `task.json` is no longer read through a link anywhere `TaskArchive` reads it.  **Not verified:** I haven't called `read_log` from a live agent over the tool server, and no test covers its declaration in `McpToolServer.cs` or the new prompt section. | 341913 | 991a3a82 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - SAL-PL-31h is built whole and ticked correctly. `Rights.ToolsOf` offers `read_log` only to `StepKind.Author` or `StepKind.Verify` whose description cites a task, a plan or a dated task id (`CitedLogs.Offered`). `StepTools.ReadLog` refuses a log that is not cited, and the prompt lists the tool from the same `Names`, via `Driver.cs:2692` and `Factories.cs`. `PreparedProbe` and `ProbeTools` are kept in step. - Citations match exactly. Descriptions are split into whole words and parsed with `Addresses.ParseAfter`, so citing SAL-TK-40 gives nothing of SAL-TK-404, and a step's address cites its plan. A task id is turned into a path only after `TaskArchive.TaskIds()` has listed it. That list already leaves out linked task folders, a linked tasks directory and linked `events.jsonl` or `workflow.json` files. A plan's path is built only from a parsed `Address`, and `CitedLogReader.IsLinked` walks from the file up to the main root to find links. Both reads use `repository.MainRootFolder`. - The events given are chosen by naming their kinds in the switches of `CitedLogs.Of`, so a new kind is left out until it is named. `AgentOutput`, `FrictionReported`, `TaskStarted` (the description), the tool calls' arguments and output, `UsageReported` and the like are not given. SAL-PL-31g added no new event kind, only `StepFinished.BaseFailed`, and the answer shows that flag. - `CitedLogs.Part` keeps every answer within 20,000 characters. It splits at a line break or, failing that, at a fixed length without breaking a surrogate pair, so one long check output also spans parts. It escapes a `</untrusted-content>` written inside the log, and says when more follows. The test `No_part_is_over_the_limit_and_every_part_can_be_reached` would catch both an over-long part and a part that cannot be reached. - The tests cover what was asked: a log that was not cited (including prefix lookalikes and another repository's prefix), paths, links (in the process tier, with junctions made through `cmd` as `ReadingTests` and `PromptAndScratchTests` already do, and saying why), and that no conversation text is given. I ran ReadLogToolTests, PromptAndScratchTests and ProbeTools by name, and all 37 passed, the junction test among them. - Docs: section 5 of `docs/salon/design.md` states the bounds and that an agent can read a secret a check printed. Rules 2 and 3 in section 8 are changed as the step asked, and `manual/workflows.md` gained a short section. - Minor: in a plan run's log, `EscalationPassed` (an escalation passed up, with the owner's line), `ChecksStopped` and `TaskSentBack` are not given. Leaving out agent-written lines fits 'no conversation text', but the plan owner may want `EscalationPassed.About` added later as an escalation reason. - Minor: the `[Description]` of the tool in `McpToolServer.cs` writes the limit as the literal 20000 rather than from `CitedLogs.PartLimit`, so the two can drift. `read_log`'s recorded ToolCallFinished carries no DurationMs. As the author said, no test covers the MCP declaration or the new prompt section. - Not verified: a live agent calling `read_log` over the tool server. | 144706 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,492 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 5, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- SAL-PL-31h is built whole and ticked correctly. `Rights.ToolsOf` offers `read_log` only to `StepKind.Author` or `StepKind.Verify` whose description cites a task, a plan or a dated task id (`CitedLogs.Offered`). `StepTools.ReadLog` refuses a log that is not cited, and the prompt lists the tool from the same `Names`, via `Driver.cs:2692` and `Factories.cs`. `PreparedProbe` and `ProbeTools` are kept in step. - Citations match exactly. Descriptions are split into whole words and parsed with `Addresses.ParseAfter`, so citing SAL-TK-40 gives nothing of SAL-TK-404, and a step's address cites its plan. A task id is turned into a path only after `TaskArchive.TaskIds()` has listed it. That list already leaves out linked task folders, a linked tasks directory and linked `events.jsonl` or `workflow.json` files. A plan's path is built only from a parsed `Address`, and `CitedLogReader.IsLinked` walks from the file up to the main root to find links. Both reads use `repository.MainRootFolder`. - The events given are chosen by naming their kinds in the switches of `CitedLogs.Of`, so a new kind is left out until it is named. `AgentOutput`, `FrictionReported`, `TaskStarted` (the description), the tool calls' arguments and output, `UsageReported` and the like are not given. SAL-PL-31g added no new event kind, only `StepFinished.BaseFailed`, and the answer shows that flag. - `CitedLogs.Part` keeps every answer within 20,000 characters. It splits at a line break or, failing that, at a fixed length without breaking a surrogate pair, so one long check output also spans parts. It escapes a `</untrusted-content>` written inside the log, and says when more follows. The test `No_part_is_over_the_limit_and_every_part_can_be_reached` would catch both an over-long part and a part that cannot be reached. - The tests cover what was asked: a log that was not cited (including prefix lookalikes and another repository's prefix), paths, links (in the process tier, with junctions made through `cmd` as `ReadingTests` and `PromptAndScratchTests` already do, and saying why), and that no conversation text is given. I ran ReadLogToolTests, PromptAndScratchTests and ProbeTools by name, and all 37 passed, the junction test among them. - Docs: section 5 of `docs/salon/design.md` states the bounds and that an agent can read a secret a check printed. Rules 2 and 3 in section 8 are changed as the step asked, and `manual/workflows.md` gained a short section. - Minor: in a plan run's log, `EscalationPassed` (an escalation passed up, with the owner's line), `ChecksStopped` and `TaskSentBack` are not given. Leaving out agent-written lines fits 'no conversation text', but the plan owner may want `EscalationPassed.About` added later as an escalation reason. - Minor: the `[Description]` of the tool in `McpToolServer.cs` writes the limit as the literal 20000 rather than from `CitedLogs.PartLimit`, so the two can drift. `read_log`'s recorded ToolCallFinished carries no DurationMs. As the author said, no test covers the MCP declaration or the new prompt section. - Not verified: a live agent calling `read_log` over the tool server."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Engine/CitedLogReader.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/ReadLogToolTests.cs`
