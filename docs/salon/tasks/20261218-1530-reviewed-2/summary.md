---
task: 20261218-1530-reviewed-2
address: SAL-TK-545
workflow: reviewed
steps: SAL-PL-48f
stopped: reviewed
started: 2026-12-18T04:30:39Z
ended: 2026-12-18T04:41:19Z
branch: sal/tk-545
base: ad9ad99346a5627383acd3f5811f444a6f638924
tokens: 149352
by-model: claude-opus-5-5=33472, claude-sonnet-5-5=82408
budget: 0
---

# Task 20261218-1530-reviewed-2

## Task

> Let `test` take up to 60 selected names, and say the limit up front. Agents have been refused for selecting 22 to 50 names; the code states no reason for the current limit of 20, and the tool never tells the limit beforehand.
>
> - `src/Salon.Core/ToolCommands.cs`: `MostNames` (about line 123) is 60.
> - `ToolCommands.Plan` (about line 317 to 335): refuse a selection whose finished command line is over 8000 characters, saying to select fewer names or whole classes. A Windows command line holds 8191 characters. A whole-suite call with no selection is not affected.
> - The `select` parameter's description of `test` in `src/Salon.Tools.Mcp/McpToolServer.cs` (about line 172) states the limit of names.
> - The `test` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` (about line 505) states it too.
>
> `MostNames` is also used in `src/Salon.Engine/StepTools.cs` (about lines 815 and 1325) to cut what is logged of a call; check that this still reads well at 60.
>
> Tests (see `tests/Salon.Core.Tests/ToolCommandTests.cs`): a selection within 60 names whose command line is too long to run is refused; 60 names of ordinary length are accepted and 61 refused. Update any existing test or text in `docs/salon/manual/` or `docs/salon/design.md` that states a limit of 20.
>
> The step's line, as the user approved it: **`test` takes 60 names and says so.** `ToolCommands.MostNames` in `src/Salon.Core/ToolCommands.cs` is 60. `ToolCommands.Plan` refuses a selection whose command line is over 8000 characters, saying to select fewer names or whole classes. The `select` description in `src/Salon.Tools.Mcp/McpToolServer.cs` and the `test` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` state the limit of names. A test catches a selection within 60 names whose command line is too long to run.
>
> This is step SAL-PL-48f of the plan in docs/salon/plans/SAL-PL-48-quieter-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `test` now takes up to 60 selected names, and SAL-PL-48f is ticked. The build passed, and the first-tier tests matching the classes I selected passed.  **What changed** - `MostNames` is 60. - `ToolCommands.Plan` refuses a selection whose finished command line is over 8000 characters, and says to select fewer names or whole classes. A call with no selection is not affected. - The `select` description of `test` and the `test` line of a step's prompt now state the limit. - `tests/Salon.Core.Tests/ToolCommandTests.cs` now expects 60 names to be accepted and 61 refused. A new test checks that 60 very long names are refused. - No text in `docs/salon/manual/` or `docs/salon/design.md` states a limit of 20, so I changed neither.  **What the higher limit does to the logs** `src/Salon.Engine/StepTools.cs` keeps `MostNames + 1` arguments of a logged call, now 61 instead of 21. I left it that way. - A refused selection can now put about 12,000 characters of names in the task's log, and in the quote of a repeated-call friction item. - A `delete` of up to 50 paths is now logged whole, where it used to be cut at 21.  **Not verified:** I did not run the process-tier tests. The change does not alter what starts git, salon or a server. | 82408 | 58b10a95 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Change matches the step and the task   `MostNames` is 60 (`src/Salon.Core/ToolCommands.cs:123`). `Plan` checks the finished command line against `LongestCommandLine` (8000) after quoting, and refuses with "Select fewer names, or whole classes." A call with no selection returns earlier and is not affected. The prompt's `test` line uses `ToolCommands.MostNames`, and the MCP `select` description states 60. The new test (60 names of 200 characters each) would fail without the length check, because those names would otherwise give a command line. The existing test now accepts 60 names and refuses 61. Ticking SAL-PL-48f matches what was built. No text in docs/salon/manual or docs/salon/design.md stated 20. I ran ToolCommandTests, PromptBuilderTests and McpToolServerTests: 59 passed. - follow-up: MCP select description hard-codes 60   `src/Salon.Tools.Mcp/McpToolServer.cs:172` writes "at most 60" as a literal. An attribute's argument cannot interpolate the int `ToolCommands.MostNames`, so this text will not follow the constant if it changes. A `const string` beside `MostNames`, or a test that compares the two, would keep them in step. - note: Logged arguments now kept up to 61   `StepTools.cs:815` and `:1325` keep `MostNames + 1` arguments, now 61. Each argument is cut to 200 characters, so one logged call is bounded at about 12k characters. The author reported this. It reads acceptably, but a separate log bound may be worth having if logs grow. | 66944 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,522 tests passed

## Tool calls

- implement attempt 1: `search_files` 17, `read_file` 9, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 5, `test` 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Change matches the step and the task   `MostNames` is 60 (`src/Salon.Core/ToolCommands.cs:123`). `Plan` checks the finished command line against `LongestCommandLine` (8000) after quoting, and refuses with "Select fewer names, or whole classes." A call with no selection returns earlier and is not affected. The prompt's `test` line uses `ToolCommands.MostNames`, and the MCP `select` description states 60. The new test (60 names of 200 characters each) would fail without the length check, because those names would otherwise give a command line. The existing test now accepts 60 names and refuses 61. Ticking SAL-PL-48f matches what was built. No text in docs/salon/manual or docs/salon/design.md stated 20. I ran ToolCommandTests, PromptBuilderTests and McpToolServerTests: 59 passed. - follow-up: MCP select description hard-codes 60   `src/Salon.Tools.Mcp/McpToolServer.cs:172` writes "at most 60" as a literal. An attribute's argument cannot interpolate the int `ToolCommands.MostNames`, so this text will not follow the constant if it changes. A `const string` beside `MostNames`, or a test that compares the two, would keep them in step. - note: Logged arguments now kept up to 61   `StepTools.cs:815` and `:1325` keep `MostNames + 1` arguments, now 61. Each argument is cut to 200 characters, so one logged call is bounded at about 12k characters. The author reported this. It reads acceptably, but a separate log bound may be worth having if logs grow."

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/ToolCommandTests.cs`
