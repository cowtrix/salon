---
task: 20261216-1659-reviewed
address: SAL-TK-479
workflow: reviewed
stopped: gate
started: 2026-12-16T05:59:13Z
ended: 2026-12-16T06:05:53Z
branch: sal/tk-479
base: a52cdc4886c8fddfb6352bcf0e2ce47e16732556
tokens: 236110
by-model: claude-opus-5-5=54205, claude-sonnet-5-5=127700
budget: 0
---

# Task 20261216-1659-reviewed

## Task

> Fault seen in live use: salon's MCP server (`src/Salon.Tools.Mcp/McpToolServer.cs`, `AddMcpServer()...WithTools<StepToolCalls>()`) advertises every `[McpServerTool]` to every session, but a provider's session is only allowed the names in its own tool list (`--allowedTools` in `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`). Claude Code steps therefore see `list_files`, `read_file`, `search_files` and `edit_file`, which `StepFiles.For` (`src/Salon.Engine/StepFiles.cs`) grants only to providers with `NeedsFileTools` (Codex). An agent that calls one is refused with "requires approval, and this session has no approval surface". One task escalated as "cannot be done" after nine refused `edit_file` calls, without trying its built-in edit tool; other steps wasted calls on `read_file` and `search_files`. A Desk's session is shown the four tools too.
>
> Wanted: a session's tool listing holds only the tools that session is granted, for steps, owner turns and Desk turns, with every provider. A call of a tool that is not granted is answered with a message that says the tool is not offered to this session, if such a call can still reach the server. Codex sessions keep the file tools as now.
>
> Done when tests show that a session without the file tools is not listed them, that a session granted them is listed them, and that every other granted tool is still listed, and the checks pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A session is now listed only the salon tools it's granted, for steps, owner turns and Desk turns, whichever the provider.  **The change** (`src/Salon.Tools.Mcp/McpToolServer.cs`): - The server filters `tools/list` by the session's `Names`, the same list Claude Code gets in `--allowedTools`. Codex sessions granted the file tools still have them. - A call of a tool that isn't granted is answered `The tool <name> is not offered to this session.`, marked as an error. - Such a call no longer reaches the session's tools, so it isn't written to the task's log. Claude Code and Codex should already block it on their side.  **Tests** (`tests/Salon.Tools.Mcp.Tests/ServerTests.cs`): - One new test checks that a session without the file tools isn't listed them, one granted them is, and each gets every other tool it was granted. - A second checks the refusal message, and that the call reaches nothing. - The test stand-in now grants every tool by default, so the existing server tests still call them all.  The build passes. I ran `ServerTests`, the `ClaudeCode` provider tests, and the two end-to-end tests that call tools through the server, and all passed. The server tests are in the `process` tier, so this task's checks won't run them.  I haven't tried it with a live Claude Code or Codex session. No packages or project references were added.  I hit the fault myself in this step: my first two `search_files` calls were refused, and I used the built-in search instead. | 127700 | 02391c6b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Filter uses the same Names every provider is given   `OfferOnlyGranted` in `src/Salon.Tools.Mcp/McpToolServer.cs` filters `tools/list` and refuses `tools/call` by `IStepTools.Names`. That is the list Claude Code gets in `--allowedTools` (`ClaudeCommand.cs:79,107`) and Codex gets in `enabled_tools` (`CodexProvider.cs:163`). It covers steps (`StepTools`, with `StepFiles.Offer` adding the file tools only where files are given), owners (`OwnerTools`) and the Desk (`DeskTools`). So the listing now matches what each session may call, for every provider. - note: New server tests run only in the process tier   `ServerTests` is in the `process` tier, so the task's `test` check did not run the two new tests. I ran `ServerTests` with every tier and all 26 passed. One test checks that a session without the file tools isn't listed them and that a session with them is listed them, alongside the other granted tools. The other checks the refusal message and that `Calls` stays empty. Both expected values come from the task, not the code. - unverified: Not tried with a live Claude Code or Codex session   I didn't see a real Claude Code session drop `list_files`, `read_file`, `search_files` and `edit_file` from its tool list. This review session still shows them, because it runs on the build before this change. | 108410 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2E1912360F13E4E3`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,878 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Filter uses the same Names every provider is given   `OfferOnlyGranted` in `src/Salon.Tools.Mcp/McpToolServer.cs` filters `tools/list` and refuses `tools/call` by `IStepTools.Names`. That is the list Claude Code gets in `--allowedTools` (`ClaudeCommand.cs:79,107`) and Codex gets in `enabled_tools` (`CodexProvider.cs:163`). It covers steps (`StepTools`, with `StepFiles.Offer` adding the file tools only where files are given), owners (`OwnerTools`) and the Desk (`DeskTools`). So the listing now matches what each session may call, for every provider. - note: New server tests run only in the process tier   `ServerTests` is in the `process` tier, so the task's `test` check did not run the two new tests. I ran `ServerTests` with every tier and all 26 passed. One test checks that a session without the file tools isn't listed them and that a session with them is listed them, alongside the other granted tools. The other checks the refusal message and that `Calls` stays empty. Both expected values come from the task, not the code. - unverified: Not tried with a live Claude Code or Codex session   I didn't see a real Claude Code session drop `list_files`, `read_file`, `search_files` and `edit_file` from its tool list. This review session still shows them, because it runs on the build before this change."

## Files reported changed

- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
