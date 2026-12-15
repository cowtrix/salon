---
plan: SAL-PL-31
outcome: landed
approved: 2026-12-14T06:33:32Z
ended: 2026-12-15T01:37:09Z
branch: sal/pl-31
into: main
base: 78d70de425569fffbf4041dd040d9c7973bc3063
tokens: 3457986
budget: 9155995
---

# Plan SAL-PL-31

Landed: its last gate, j, landed in main. At that landing these waited on the person to be marked done: SAL-PL-31k.

## Steps

- **a** **Selections stay in the first tier.** `ToolCommand` in `src/Salon.Core/ToolCommands.cs` defines `within`, a filter for `test` that holds `{selection}` once and otherwise only the characters `join` may hold. Where `within` is set, a selection is put inside `within` before salon quotes the whole. The `test` tool gains `everyTier`, which leaves `within` out, in `StepTools.cs`, `McpToolServer.cs` and the tool's text in `PromptBuilder.cs`. The answer to a selected run without `everyTier` says that the filter applied, so that a process test which did not run is not taken as passed. `CheckReruns` always runs failed tests with every tier. A project without `within` behaves as today. Section 5 of `docs/salon/design.md` says all this. Tests catch a selected name that pulls in another tier, and a rerun of a process test that is filtered to nothing.
  Size: unmarked. SAL-TK-404 (343,657 weighted tokens): merged.
- **b** **Stopped test calls say what finished.** A `build` or `test` call stopped at its time ends with a footer that says what had finished. `CheckOutput.Stopped` in `src/Salon.Core/CheckOutput.cs` writes such a footer for a check today, but the footer names only the projects that gave a result: the footer has no failed tests and no counts. The step adds to the footer each finished project's counts and each failed test's name, up to a bound that says how many names were left out. `StoppedRun`, `CheckOutput.StopOf` and `DotnetTestReader.cs` read the new lines into the report. In `StepTools.cs`, a `build` or `test` call keeps the whole output, as a check does, reads what finished from the whole output, and only then cuts the middle out with `CutText` of `ToolProcess.cs` and appends the footer. A failed test whose message was cut out is still listed by name. A project whose runner has no reader gets the start and end of the output, as today. `docs/salon/manual/workflows.md`, section "Check reports", says this. A test catches a finished project or a failed test that is lost because a lot of output followed its lines.
  Size: unmarked. SAL-TK-405 (635,915 weighted tokens): merged.
- **c** **The queue's estimate is true or absent.** In `ResourceQueue.cs` and `QueueForecast.cs`, a held claim that has outrun its expected time has an unknown time left, not zero. A forecast that would admit a waiter now, while the queue does not admit the waiter because of the machine's free memory, is no estimate. Section 11 of `docs/salon/design.md` and SAL-CN-6 say when no time is given. Tests catch both cases that today answer "under a minute".
  Size: small. SAL-TK-406 (221,266 weighted tokens): merged.
- **d** **Waiting stops the step's clock.** `StepRequest` in `IAgentProvider.cs` gains a way to ask how long the step has waited in the queue. `ClaudeCodeProvider` moves its deadline on by that time, and the fake provider honours the same. `StepTools` counts the time during which a call waits, overlapping waits once. `Driver.StepTime` no longer adds `LongestWait`, so a step has `StepTimeoutMinutes`. The prompt's "Time" section in `PromptBuilder.cs` says that waits in the queue are not counted, and so does what the Desk is told in the template `src/Salon.Core/Texts/desk-conditions.md`, which has to pass the rules of `TextRulesTests`. SAL-CN-6 and section 11 of `docs/salon/design.md` replace the extra half hour with this rule. Tests catch a step stopped for time it spent waiting, and a step that gets extra time without having waited.
  Size: unmarked. SAL-TK-407 (636,690 weighted tokens): merged.
- **e** **Keep check times and tell of slowdowns.** A new store in `src/Salon.Engine`, in the machine's data folder, keeps for each check of a repository the duration of each passed whole run, the duration of each test project where the reader gives one, and the share of the processors that other work took. A run is compared and counted only as "The author's choices" sets out; a changed check command starts the history anew. Where the other work's share cannot be read, the run is left out. A run that is slower is recorded on the task's `CheckResult`, and the Desk's `task_status` says the check, the slower projects, the time taken and the usual time. Section 8 of `docs/salon/design.md` says this. Tests, with stand-in machine readings, catch a busy run reported as a slowdown and a real slowdown that is not reported.
  Size: unmarked. SAL-TK-408 (401,564 weighted tokens): merged.
- **f** **Show a slow check on the task's page.** Where SAL-PL-31e has recorded a check as slower, the task's page in `src/Salon.UI` shows one line beside that check with the time taken and the usual time. A check that is not slower adds no words to the page. The step updates the text of section 5 of `docs/salon/design.md` ("Built 2026-11-28") that says what the page shows of a check.
  Size: small. SAL-TK-409 (148,215 weighted tokens): merged.
- **g** **Name the base's failures as the base's.** When a task's check has failed, salon runs the same check in a temporary worktree at the commit of the base branch that the task's branch last took in. The base's run waits in the machine's queue like any check, and its failures are kept for that commit for one hour, for other tasks to use. A base result older than one hour is run again, because an outside advisory can appear on an unchanged commit. Failures are matched by the failed test's name, or by the build error's code, file and message without the line number. Where every failure of the task is also the base's, `Planner` escalates at once without a turn of a loop, the reason names the base commit, and a retry runs the check again. Where only some are the base's, the task goes back as today and the base's failures are named as such. A check with no named failures, or whose base run faults or cannot start, is handled as today. The step changes `src/Salon.Core`, `src/Salon.Engine` and, where a worktree at the base commit needs it, `src/Salon.SourceControl.*`. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say this. Tests on the simulated repository catch a task charged for the base's failure, and a task's own failure excused as the base's.
  Size: large. SAL-TK-410 (324,332 weighted tokens): merged.
- **h** **Let a step read a cited log.** A new tool `read_log` takes the address or id of one task or plan run. Salon offers `read_log` to an author or a reviewer whose task description cites a task or plan. `read_log` refuses any log that the task description does not cite, any path, and any linked file. `read_log` reads only from the main checkout of the step's own repository. The answer of `read_log` holds step starts and ends with their results, tool calls with how long each call took, waits in the queue, check results with their output, and escalation reasons. The answer holds no conversation text and nothing from the provider's raw stream. One call of `read_log` gives at most 20,000 characters, and the agent can ask for the next part or for one step only. The answer is marked as data and not instructions. The tool's text tells the agent to copy no secret into a committed file. The step changes `Rights.cs`, `StepTools.cs`, `McpToolServer.cs`, `PromptBuilder.cs`, `Driver.cs` and a new reader in `src/Salon.Engine`. The step states these bounds in section 5 of `docs/salon/design.md`, and states there that an agent can read a secret which a check printed. The step also changes rules 2 and 3 under "Rules" in section 8 of `docs/salon/design.md`. Rule 2 today says that no agent reads another step's folder unless the workflow names the artifact as input. The changed rules say that `read_log` gives an author or a reviewer the log events of a cited task or plan run, and that a step's worktree still holds no `tasks/`. Tests catch a log that was not cited being given, and an answer over the limit.
  Size: unmarked. SAL-TK-411 (486,619 weighted tokens): merged.
- **j** **The person accepts the plan's work.** The person decides whether to accept each of the four points that follow. The person accepts that a selection of tests will stay in the first tier only after the person has added `tools.test.within` to `salon.json` (SAL-PL-31k). The person accepts that a task whose base fails now stops and waits for the person or the plan's owner, who fixes the base and retries the task. The person accepts the slowdown figures: salon calls a check slower when the check took more than one and a half times the usual time and at least 30 seconds longer, and salon counts only runs where other work took at most a quarter of the processors. The person accepts that an author or a reviewer can read the log of a task or plan run that the agent's task cites, including what checks printed, so that the agent can read a secret which a check printed, and the secret can reach the model's provider.
  Landed 2026-12-15T01:37:09Z.
- **k** **Add the tier filter to salon.json.** Once salon is running with this plan's code, the person adds to `tools.test` in `docs/salon/salon.json` the line `"within": "({selection})&Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"`, and commits it. A `test` call that selects a process test then runs no test without `everyTier`.
  Not done.

## Landings

- 2026-12-15T01:37:03Z gate j: approved by cowtrix.
- 2026-12-15T01:37:09Z gate j: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

3,457,986 of 9,155,995 weighted tokens used: 3,198,258 by its tasks, 259,728 by its owner's turns.
- Approved with 9,155,995 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-404: review finding 1.
- SAL-TK-405: review finding 1.
- SAL-TK-406: review finding 1.
- SAL-TK-407: refused 1, review finding 1.
- SAL-TK-408: nothing new 2, review finding 1.
- SAL-TK-409: review finding 1.
- SAL-TK-410: review finding 1.
- SAL-TK-411: review finding 1.
