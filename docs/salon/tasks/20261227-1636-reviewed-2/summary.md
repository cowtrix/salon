---
task: 20261227-1636-reviewed-2
address: SAL-TK-1022
workflow: reviewed
steps: SAL-PL-92h
stopped: reviewed
started: 2026-12-27T05:36:19Z
ended: 2026-12-27T06:07:42Z
branch: sal/tk-1022
base: cf8dee0448db0a71b253a70d088b34f5117e6e4c
tokens: 594158
by-model: claude-opus-5-6=133041, claude-sonnet-5-6=328076
budget: 0
---

# Task 20261227-1636-reviewed-2

## Task

> Source control already does the move: `IRepository.MoveSubmodule` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs` answers the old and new id, whether the move goes forward, back or aside, and the subjects, or throws `SourceControlException` with nothing changed. The main checkout already follows a landed pointer. Do not change `GitSourceControl.cs`: another task is changing it now.
>
> Read "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-92-git-submodules.md` first. They settle the tool's name, the scope rule and who pushes.
>
> **The tool** (`src/Salon.Engine/StepTools.cs`)
> - Copy `Delete`: the check of `Names`, `Refuse`, `ToolCallStarted`, `Finished`. `CallAsync` dispatches to it. `_submodules` holds the submodules of this worktree.
> - The path judged is the submodule's own (`Modules/X`), through `_outsideScope`, which wraps `WriteDecision.Outside`. A scope of `Modules/X/**` does not cover it, and that is wanted.
> - `InSubmodule` refuses every path in a submodule for the other tools. The new tool must not run into it, and the others must keep it. Its message, and the same words in `Taken`, are the refusal to reword.
> - Call `Wrote` for the submodule's path after a move, as the other writing tools do. `FileMark.Of` gives null for a folder, so by reading, a later command does not count as having changed the pointer. Confirm it by a test: after a move, run a command that also writes a file into the submodule's folder, and the task still commits the new pointer.
>
> **The files a step reads** (`src/Salon.Engine/StepFiles.Edit.cs`)
> - `Written` and `Deleted` handle one file. Add a member beside them for a folder. `_texts`, `_large`, `_unread` and `_cut` in `StepFiles.cs` can each hold entries under the path, and `Deleted` shows how the size budget `_left` is given back. `Collect` walks a folder.
>
> **Who is offered it**
> - `Rights.ToolsOf` (`src/Salon.Core/Rights.cs`, `case Write:`) knows nothing of submodules. Give it an optional parameter that is false by default, so that the exact lists in `QuestionsTests`, `RightsTests` and `ToolsTests` stay true unchanged.
> - `ToolsToday.Of` in `src/Salon.Core/ToolAccount.cs` calls `ToolsOf` from a task's records, which do not say whether the repository has a submodule. For a step that may write, the tool belongs under `Undecided` there, not `Eligible`.
>
> **Texts**
> - The prompt's section is made in `src/Salon.Core/PromptBuilder.cs` (`Texts.Fill("submodules", …)`) from `src/Salon.Core/Texts/submodules.md`. A reviewer gets the same section without the tool, so only a step that is offered `move_submodule` may be told to call it.
> - `Desk.RepositoryStateText` is called only by `DeskRoom.State()` in `src/Salon.Engine/DeskRoom.cs`. No member lists all submodules of a commit. Take the paths from `.gitmodules` at the head with `ReadFileAt` and confirm them with `SubmodulesAt`. A repository without that file should cost no more than finding that out.
> - `docs/salon/manual/workflows.md`, "Git submodules": the last paragraph, "A task cannot change a submodule", is the one to change. The paragraph on what the main checkout does stays. `docs/salon/manual/server.md`: "Rights".
>
> **The server** (`src/Salon.Tools.Mcp/McpToolServer.cs`)
> - `NameTask` shows how a tool with two strings passes them on.
>
> **Tests**
> - `tests/Salon.Engine.Tests/SubmoduleTests.cs` has `AddSubmodules`, `_library` and the provider `Hands`, which makes tool calls and drops their answers. To test a read after a move you need the answer kept.
> - The submodule there has the library as its remote, so commit to the library and fetch in the main checkout's `Modules/X` before a move, or the move is refused.
> - `An_agent_is_told_of_the_submodules_and_cannot_write_into_one` asserts words that you may reword. Change those assertions with the words, and keep what the test catches.
> - This class is in the `process` tier, which no check of this task runs. Run `SubmoduleTests` with the `test` tool and `everyTier` true, and say in your account that you did and what it answered. The person reads that account before this lands.
>
> The step's line, as the user approved it: **Tool that moves a submodule pointer.** A tool `move_submodule` with `path` and `commit` is defined in `Salon.Core` beside `DeleteFiles.cs`, served by `McpToolServer.cs` and carried out by `StepTools.cs` with the move of `SAL-PL-92f`. The tool is offered to a step that holds the `write` right, in a repository with a submodule. The tool refuses a path that the step may not write, by the rule that judges a changed file (`WriteDecision.Outside`), and passes on each refusal of the move; a refused call changes nothing. The answer and the log give the old id, the new id and the commits' subjects. After a move, the copy of the files that `read_file`, `search_files` and `list_files` answer from (`StepFiles`, taken as the attempt began) drops what it held under the path and takes the submodule's new files. The step's prompt, in the template that `SAL-PL-92b` defines, and the refusal of a write into a submodule that `SAL-PL-92b` defines, say that the library is changed in the library's own repository and the pointer is moved with `move_submodule`. The Desk's answer on the repository's state (`Desk.RepositoryStateText`) names each submodule and says that a change to a library is a task in the library's repository, then a task here that moves the pointer. A repository without submodules gets the tools and texts it gets today. `workflows.md` describes the whole route: the library's task, the person's push and fetch, the pointer task and its write scope. `server.md`, "Rights", says that the `write` right also gives `move_submodule` in a repository with a submodule, and what the tool refuses. The tests in `SubmoduleTests` run the driver on real git and catch: a check that builds against the old library after a move; a file read after a move that shows the old library; a landed task that left the pointer where it was; a move outside the write scope accepted. `ServerTests` in `tests/Salon.Tools.Mcp.Tests/`, whose `EveryTool` lists the server's tools by hand, gains `move_submodule` and a call that catches `path` or `commit` not reaching the tool.
>
> This is step SAL-PL-92h of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `move_submodule` is built as `SAL-PL-92h` describes, and I ticked that step in the plan. The build passes.  **What changed** - **Tool:** a step with the `write` right gets `move_submodule` (`path`, `commit`) in a repository with a submodule. It refuses a path the step may not write, and passes on each refusal from source control. The answer and log give the old id, the new id and up to 20 commit subjects. - **Files after a move:** `read_file`, `search_files` and `list_files` answer from the new commit's files. - **Texts:** the prompt, the refusals for writing into a submodule, and the Desk's repository state now say how to change a library. A reviewer's prompt doesn't mention the tool. - **Manual:** `workflows.md` describes the whole route, and `server.md` adds the tool under "Rights". - **Unchanged:** `GitSourceControl.cs` and `Driver.cs` needed no change. There is no new package or project reference.  **Tests** - **`SubmoduleTests`:** I ran them with the `test` tool and `everyTier` true, because no check of this task runs that tier. I ran them together with `ServerTests` and `StepToolAccountTests`, and all passed (41 in the MCP project, 13 in Engine, 7 in Host, none failed or skipped). - **What the new tests cover:**   - A moved pointer is read, built and landed with the newer library. A command that writes into the submodule's folder afterwards doesn't stop the new pointer being committed.   - A move outside the write scope is refused, including with a scope of `Modules/X/**`.   - The Desk is told of each submodule. - **Other tests:** a filtered run of the rights, tools, text-rule, prompt, Desk and architecture tests also passed. It left out the slower tiers, and I didn't run the whole suite.  **A file the plan doesn't list:** `tests/Salon.Engine.Tests/StepToolAccountTests.cs`. Task records don't say whether the repository had a submodule, so a writing step now lists `move_submodule` as undecided. That test expected nothing undecided.  **Not verified:** no real model has called the tool, and the new tests ran on Windows only.  **Worth knowing** - The built-in `direct`, `light` and `reviewed` workflows write only `src/**` and `tests/**`. A pointer task for a submodule elsewhere, such as `Modules/X`, needs a scope that names it, or the tool refuses. - The description of the `write` right still doesn't mention `move_submodule`. I left it so repositories without submodules see the same text as before. | 328076 | 5a1d38ca |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A move to the present commit is told as a move   `StepTools.MovePointer` with the commit that the pointer already names answers "Moved the pointer of 'Modules/X' forward, from A to A.", as `GitRepository.MoveSubmodule` counts no commits on either side and calls that Forward. Nothing is committed, so an author that was given a stale `origin/main` (the fetch was forgotten) may read this as success. An answer that says the pointer is already at that commit would point to the missing fetch. Found by reading; no test covers it. - follow-up: repository_state's description omits submodules   The description of `repository_state` in `src/Salon.Tools.Mcp/McpToolServer.cs` lists what the answer holds and does not name the submodules that the answer now gives. The text is the same for every repository, and the step asks that one without submodules keep the texts it has, so leaving it is defensible. The same holds for the words of the `write` right in `Rights.cs`, which the author named. - unverified: The move is proven on Windows only, with no real agent   I ran `SubmoduleTests`, `ServerTests` and `StepToolAccountTests` with `everyTier` true on Windows: 61 passed, none failed or skipped. The shell branch of the build command in `A_moved_pointer_is_read_built_and_landed_with_the_newer_library` has not run on Linux or macOS, and no real model has called `move_submodule`. To check: run `dotnet test -m:1 --filter "FullyQualifiedName~SubmoduleTests"` on Linux and expect all to pass. `SAL-PL-92m` is the trial with a real agent. | 266082 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5E01B9C828036F5D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,826 tests passed

## Tool calls

- implement attempt 1: `read_file` 48, `search_files` 51, `list_files` 2, `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 15, `test` 2, `search_files` 15, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: A move to the present commit is told as a move   `StepTools.MovePointer` with the commit that the pointer already names answers "Moved the pointer of 'Modules/X' forward, from A to A.", as `GitRepository.MoveSubmodule` counts no commits on either side and calls that Forward. Nothing is committed, so an author that was given a stale `origin/main` (the fetch was forgotten) may read this as success. An answer that says the pointer is already at that commit would point to the missing fetch. Found by reading; no test covers it. - follow-up: repository_state's description omits submodules   The description of `repository_state` in `src/Salon.Tools.Mcp/McpToolServer.cs` lists what the answer holds and does not name the submodules that the answer now gives. The text is the same for every repository, and the step asks that one without submodules keep the texts it has, so leaving it is defensible. The same holds for the words of the `write` right in `Rights.cs`, which the author named. - unverified: The move is proven on Windows only, with no real agent   I ran `SubmoduleTests`, `ServerTests` and `StepToolAccountTests` with `everyTier` true on Windows: 61 passed, none failed or skipped. The shell branch of the build command in `A_moved_pointer_is_read_built_and_landed_with_the_newer_library` has not run on Linux or macOS, and no real model has called `move_submodule`. To check: run `dotnet test -m:1 --filter "FullyQualifiedName~SubmoduleTests"` on Linux and expect all to pass. `SAL-PL-92m` is the trial with a real agent."

## Files reported changed

- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/MoveSubmodule.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/Texts/submodules.md`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/StepFiles.Edit.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
