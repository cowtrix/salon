---
task: 20261129-2046-reviewed
address: SAL-TK-61
workflow: reviewed
stopped: gate
started: 2026-11-29T09:46:01Z
ended: 2026-11-29T09:54:22Z
branch: sal/tk-61
base: 0273b7bf253804c06788ce14a8b3e044c061efed
tokens: 1418014
budget: 0
---

# Task 20261129-2046-reviewed

## Task

> Build step H2 of section H of docs/salon/plans/desk_and_dogfooding_plan.md (read that section first): a read-only Desk tool `repository_state` that tells the Desk the state of source control, so it need not ask the user whether work is committed. H1 is merged: `IRepository.UncommittedPaths()` lists the main checkout's uncommitted paths, sorted. N2 is merged: `note` is the latest Desk tool and shows every place a Desk tool is added (follow it, including how tests and the tool server were changed).
>
> Do:
> 1. In src/Salon.Core/Desk.cs add `RepositoryState = "repository_state"` beside the other tool names and to `Desk.Tools`. It takes no arguments. Add the pure formatting of its answer to Desk.cs (no I/O in Salon.Core): the branch checked out (or that HEAD is detached); the last commit by short hash, subject and when it was made; the uncommitted paths, at most a stated limit (say 50) with 'and N more' for the rest, or 'The working folder has no uncommitted changes.'; and, if IRepository already offers a way to know that the checkout is in the middle of a merge or similar, that. Read IRepository (src/Salon.SourceControl.Abstractions/ISourceControl.cs): use only members that exist (CheckedOutBranch, Head, Describe, UncommittedPaths, ...). If there is no member for 'in the middle of something', leave that out and say so in your account; do not widen the contract in this task.
> 2. In src/Salon.Engine/DeskRoom.cs add a case in DeskTools.Carry that opens the repository through the source control the room already holds (see the constructor and TaskArchive), reads those members, and answers with that text. Wrong arguments get 'That is not how this tool is called.', like the others. A source control failure is a refusal that says what failed, not an exception. It runs no command of the Desk's choosing and changes nothing. If the room was made without a source control, say how the other tools get theirs and do the same.
> 3. In src/Salon.Tools.Mcp/McpToolServer.cs add a `[McpServerTool(Name = Desk.RepositoryState)]` method like the others, described 'For a repository's Desk' and 'Refused from anything else', saying what it tells and that a task starts from the last commit.
> 4. Do NOT edit the standing text's rules about what the Desk can tell (the words 'cannot tell which files those are' stay until H4), unless an existing test that requires every tool in Desk.Tools to be mentioned forces the smallest sentence; if so, say so. Do not touch task views (H3), docs, CLAUDE.md or Salon.slnx.
>
> Tests: the answer's text for a clean folder, uncommitted files, more than the limit, detached HEAD (use the simulation, SimulatedTestRepo and its scenario members, as neighbouring Desk tests do); a source control failure is a refusal; the call is recorded as a TurnToolCall; a non-Desk caller of the tool server is refused. Update every test that lists the Desk's tools by name: `DeskTests`, `DeskGateTests`, `DeskRoomTests` and the tool server's `ServerTests`. The last three may be in the process tier, which the `test` check skips: find them and run them by selection (test tool `select`), and say in your account what you ran.
>
> Done when `dotnet build` and the tests pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `repository_state` is built as asked, and it leaves out the commit time. `dotnet build` passes with 0 warnings. The selected tests I ran all pass. I did not run the whole suite.  **What changed** - **`Desk.cs`:** I added `RepositoryState` to `Desk.Tools`, a `PathsLimit` of 50 and the pure `RepositoryStateText(...)`. It prints the branch (or "HEAD is detached"), the last commit's short hash and subject, and what the checkout is in the middle of when there is something. It then lists the uncommitted paths with "and N more" after 50, or says "The working folder has no uncommitted changes." - **`DeskRoom.cs`:** `DeskTools.Carry` has a `State()` case. It uses the room's own source control, now kept in a field that falls back to the default as `TaskArchive` does. It reads `CheckedOutBranch`, `Head`, `Describe`, `UnderWay` and `UncommittedPaths`. Any argument gets "That is not how this tool is called." A `SourceControlException` becomes a refusal that says what failed. It changes nothing. - **`McpToolServer.cs`:** a `[McpServerTool(Name = Desk.RepositoryState)]` method. Its description says it is "For a repository's Desk", "Refused from anything else", and that a task starts from the last commit.  **Left out** - **Commit time:** you asked for "when it was made", but `CommitInfo` (parents, author, subject) has no date and `IRepository` has no way to get one. I left it out rather than widen the contract. - **In the middle of something:** `IRepository.UnderWay()` already exists, so that part is in. - **Fresh repository with no commit:** `Head()` throws there, so the Desk gets a refusal saying what failed instead of an answer.  **Standing text** - `DeskStandingTests` requires every tool in `Desk.Tools` to be named in the standing text. I added one line to the tools list: "`repository_state` tells you the branch checked out, the last commit and which paths are not committed." - I did not touch the "cannot tell which files those are" rule; that stays for H4.  **Tests** - **New file:** `DeskRepositoryStateToolTests.cs` covers a clean folder, uncommitted files, more than 50 files, a detached HEAD with a merge under way, a source control failure as a refusal, a step's tools refusing the tool, wrong arguments, and the call recorded as a `TurnToolCall` with nothing changed. - **Tool lists updated:** `DeskStandingTests` (in `DeskTests.cs`), `DeskGateTests`, `DeskRoomReadingTests` (in `DeskRoomTests.cs`) and the tool server's `ServerTests`, including a check on the new tool's description. - **Ran by selection:**   - `DeskStandingTests`, `DeskRoomReadingTests`, `DeskGateTests`, `DeskProposalTests`, `DeskReportingTests`, `DeskRepositoryStateToolTests`, `DeskNoteToolTests` and `DeskNoteCopyTests`: 22 passed in Core and 83 in Engine.   - `ServerTests` and `TestTierTests`: 21 in the tool server and 3 in Core passed. | 1115738 (1015138 cached) | 9238669c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is correct and complete. I ran these test classes by selection: DeskRepositoryStateToolTests, DeskStandingTests, DeskGateTests, DeskRoomReadingTests, ServerTests and DeskNoteToolTests. All passed: Core 22, Engine 34, Tools.Mcp 21. The build and the first-tier test check also passed (exit 0). - src/Salon.Core/Desk.cs: `RepositoryState` is in `Desk.Tools`, and `RepositoryStateText` is pure (no I/O). It covers a detached HEAD, the limit of 50 paths with 'and N more' for the rest, the clean-folder sentence, and what the checkout is in the middle of. That last part uses `IRepository.UnderWay()`, which already exists, so the contract was not widened. - The answer does not say when the last commit was made. That is right: `CommitInfo` has only Parents, Author and Subject, and no member of IRepository gives a commit's date. The account should say this. - src/Salon.Core/Desk.cs standing text: one tool line was added. This was needed, because DeskTests.cs:144 requires every tool in `Desk.Tools` to appear in backticks in the standing text. The line 'cannot tell which files those are' was not touched. - src/Salon.Engine/DeskRoom.cs: the room now keeps its source control, falling back to `SourceRepositories.Default()` as TaskArchive and Catalogue do. Wrong arguments are refused with 'That is not how this tool is called.' A `SourceControlException` becomes a refusal that says what failed. Nothing is written. - Minor: `Head()` throws when the repository has no commit yet, so the tool then refuses instead of answering 'There is no commit yet.' That text in `RepositoryStateText` can never be shown. The refusal still says what failed, so this is acceptable. - Tests: clean folder, uncommitted files, more paths than the limit, detached HEAD with a merge under way, a source control failure, the call recorded as a TurnToolCall, and arguments refused are all covered. The non-Desk refusal is tested through StepTools rather than the tool server itself, but N2 tested `note` the same way. All four tests that list the tools by name were updated (DeskTests, DeskGateTests, DeskRoomTests, ServerTests). ServerTests also checks that the new tool takes no parameters and that its description says 'Refused from anything else' and mentions the last commit. | 302276 (258558 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskGateTests.cs`
- `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
