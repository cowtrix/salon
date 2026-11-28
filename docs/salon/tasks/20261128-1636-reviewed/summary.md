---
task: 20261128-1636-reviewed
address: SAL-TK-16
workflow: reviewed
stopped: gate
started: 2026-11-28T05:36:32Z
ended: 2026-11-28T06:08:55Z
branch: sal/tk-16
base: d9f4d08d3b126fd8b77e16212d2a586d73cb503a
tokens: 2562274
budget: 0
---

# Task 20261128-1636-reviewed

## Task

> Build step B4 of docs/salon/plans/command_reports_plan.md. Read that whole plan first (especially "Where the report goes", Open, and B4), then the merged code: src/Salon.Core/CommandReport.cs, ReportText.cs (full and one-line renderings, bounded), SalonConfig.cs (`ReaderOf`), TaskView.cs (`CallReport`). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not touch the page, the mock world, WorldView or any Plane/UI file: other tasks are working there.
>
> Wanted. An agent's own call to `build` or `test` returns the report in place of the whole log, and the agent can ask for more.
> 1. In src/Salon.Engine/StepTools.cs `CallAsync` (~98-173) and `Describe` (~207-220), a completed call whose check has a reader (`config.ReaderOf(tool)`, the tool's name being the check's) and whose output the reader turns into a report returns: the exit-code and duration head it returns now, any "left these files changed" note as now, then the full rendering of the report (`ReportText`) in place of `result.Output`. Where there is no reader or no report, it returns the whole output exactly as now. A call that timed out or was stopped, or whose report is broken off with no reason, returns the report if there is one and also the tail of the output (use the same clip as PromptBuilder.CheckOutputLimit or the Clip helper), so the agent is never given less than it can use.
> 2. The agent can ask for more about one failed test. Add a tool of its own, `report` (a constant like ToolCommands.Build, in Salon.Core), as the plan leans: asking never runs anything. It takes the name of a failed test (and optionally which earlier call, by its number in this attempt, defaulting to the latest `build` or `test` call that has a report) and returns that test's whole message, its whole trace and what it wrote to output, read from the recorded output of that call; it can also return the tail of that call's log when asked (an argument such as `log`), which is the way to see the log of a run that has no report or broke off. A test name that is not in the report gets a clear refusal listing a few names that are. The tool is available to a step exactly when `build` or `test` is (ToolCommands.Available and StepTools.Names), and is refused like any other if the step has no such call yet ("no build or test call has been made in this attempt that has a report"). It never runs a command and is not held to the step's write scope or the queue of resources.
> 3. Make the deep text come from one place: add to the reader types, or to ReportText, whatever is needed so that the failed test's full message, trace and output can be read from the recorded output (the report keeps only the first repository frame, so the reader or a sibling function has to be asked again for one test). Keep the readers pure and unchanged in what they return for a report.
> 4. Expose the tool: src/Salon.Tools.Mcp/McpToolServer.cs (the `[McpServerTool]` methods ~104-135, with a clear Description and parameter descriptions), and wherever tool names are listed or allowed for the Claude Code provider (search for the existing `build`/`test` tool names in src/Salon.Providers.* and src/Salon.Engine/Driver.cs ~772-808). Update the agent's prompt text for tools in src/Salon.Core/PromptBuilder.cs `Tools` (~115-137): say that `build` and `test` return a report where one can be made, and that `report` gives one failed test's whole message, trace and output. A step with no `build`/`test` gets the prompt it gets now.
> 5. Every call is still recorded as now: ToolCallStarted/Finished carry the whole output exactly as before (do not shorten what is recorded; the report is derived). A `report` call is recorded as a salon tool call, appears in the task's transcript as the others do, and does not count as one that changed files.
>
> Tests: tests/Salon.Engine.Tests (StepTools, as the existing tool-call tests): a `test` call whose output has a failed test returns the report not the log; a call with no reader returns the whole output as before; a timed-out call returns what it should; `report` with a name returns the full message, trace and output; with an unknown name it refuses and lists names; with `log` it returns the tail; before any call it is refused; it is only offered when build or test is. tests/Salon.Tools.Mcp tests (if any exist, else the nearest) for the tool's registration; tests/Salon.Core.Tests for the deep-reading function and the prompt text. Keep existing assertions unchanged except where a returned string must now include the report.
>
> Done when build and the whole test suite pass. In your summary, say what the agent sees for each of: a failing test, a build with errors, a run broken off, output no reader knows, and a `report` call.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step B4 is built and the build is clean, but I did not get a pass on the whole suite. A full `test` run went over the tool's 300-second silence limit twice and was aborted both times. The Engine tests are slow here, each driver test taking 10–25 seconds. So I ran the affected classes in batches instead, and every one of them passed.  **What ran and passed** - `ReportToolTests` (my 10 new Engine tests) - `ToolsTests` (28) - `NamingTests`, `PromptTests`, `TaskNamesTests` (20) - `ToolCommandTests` and the new `FailureDetailTests` (Core) - `ServerTests` (20, including a new registration test for `report`)  I did not run the rest of the Host, UI and Claude provider tests as a whole.  **Changes** - **Deep reading:** `FailedTestDetail` and `IFailureDetailReader` are in `CommandReport.cs`. `DotnetTestReader.ReadFailure(output, name)` returns one test's whole message, trace and output, and what `Read` returns for a report is unchanged. `ReportText.Detail` and `ReportText.DetailOf` render it, with each part cut at 6,000 characters. - **`report` tool:** `ToolCommands.Report` is added to `Available` whenever `build` or `test` is. `StepTools` keeps each carried-out `build` or `test` call, numbered from 1, and answers `report` from those without running anything. A `report` call is recorded as `ToolCallStarted`/`ToolCallFinished` with no changed paths. - **`report` arguments:** the MCP tool takes optional `test`, `call` and `log`. These reach `StepTools` as `select` = `[test, call, "true"\|""]`. - **MCP and prompt:** `McpToolServer.cs` has the new tool with descriptions, and the `build` and `test` descriptions mention the report. `PromptBuilder.Tools` says `build` and `test` return a report and describes `report`. A step with no `build` or `test` gets the prompt it got before. The Claude provider builds its allowed-tools list from `Names`, so it needed no change. - **Existing assertions changed:** tool-name lists in `ToolsTests`, `NamingTests`, `ToolCommandTests` and `ServerTests` now include `report`, as that tool is now offered.  **What the agent sees** - **A failing test:** the usual head (`test exited with code N after S seconds.`), any "left these files changed" note, then the full report with the failed test names, messages and first repository frame. It ends with "This is call N. Ask `report` for one failed test's whole message, trace and output, or for the tail of the log." The log is not returned. - **A build with errors:** the same head and note, then the report's list of errors and warnings with file, line, code and message, followed by the same "This is call N" line. I only covered the test reader in tests. The build path is the same code, and I did not write a build-error test. - **A run broken off:** this applies to calls that timed out or were stopped, and to completed ones whose report has no reason. The head is as now, then the report, then "The end of the log:" with the last 4,000 characters (`PromptBuilder.CheckOutputLimit`). A completed run broken off with a reason gets the report without the tail; it can ask `report` with `log` for the log. A timed-out run only has a report when its partial output reads as broken off; otherwise it gets the whole output as before. - **Output no reader knows, or no reader configured:** the head, any note, and the whole output, exactly as before. - **A `report` call:**   - With a failed test name, it gets `From call N (tool).` and the test's whole message, trace and output.   - A name matches exactly, ignoring case, or by a part that matches only one test.   - A name not in the report is refused, with up to five names that are.   - With `log` true it gets the tail of the chosen call's log; without `call` it uses the latest call, whether or not that call has a report.   - Before any call, or when no call has a report, it is refused with "No build or test call has been made in this attempt that has a report." | 2312987 (2159540 cached) | adbd6c57 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - StepTools.CallAsync (src/Salon.Engine/StepTools.cs:171-174) works out the report with ReportOf. This uses the same rule as TaskView.CallReport: a completed call is read with its check's reader, and a timed-out or stopped call keeps a report only when the reader says the run was broken off. Describe keeps the head line and the 'left these files changed' note unchanged. It puts ReportText.Full plus the call number in place of the output, and adds Clip.Tail(output, PromptBuilder.CheckOutputLimit) when the call timed out, was stopped, or broke off with no reason. When there is no report it returns the whole output exactly as before. ToolCallFinished still records result.Output whole. - The `report` tool (StepTools.Report) runs nothing and skips the write-scope check. It is recorded as a ToolCallStarted/Finished pair with no ChangedPaths, which TaskView shows like any other salon tool call. Before any call it is refused with the wording the task asked for. An unknown name is refused with up to five failed-test names listed. `log` returns the tail. The call number is optional and defaults to the latest call that has a report. - ToolCommands.Available adds `report` only when build or test is available. StepTools.Names, Driver's offered tools and ClaudeCommand's --allowedTools all come from that list, so the Claude Code provider allows it with no other change. When the step lacks the tool, a call falls through to ToolCommands.Plan, which refuses it as an unknown tool. - The deep reading comes from one place: IFailureDetailReader / FailedTestDetail is in CommandReport.cs, DotnetTestReader.ReadFailure is pure and catches exceptions, and ReportText.DetailOf and Detail produce the bounded text. DotnetTestReader.Read is unchanged, and a test checks that. - McpToolServer registers `report` with a description and parameter descriptions (test, call, log, all optional). PromptBuilder describes both the report and the tool. A step with no build or test gets the same prompt as before. Tests cover every case the task listed. Existing assertions changed only for the tool-name lists. | 249287 (203312 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 9

## Files reported changed

- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/DotnetTestReader.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/FailureDetailTests.cs`
- `tests/Salon.Core.Tests/ToolCommandTests.cs`
- `tests/Salon.Engine.Tests/NamingTests.cs`
- `tests/Salon.Engine.Tests/ReportToolTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
