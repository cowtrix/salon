---
task: 20261219-0339-reviewed
address: SAL-TK-594
workflow: reviewed
steps: SAL-PL-51g
stopped: reviewed
started: 2026-12-18T16:39:12Z
ended: 2026-12-18T17:08:42Z
branch: sal/tk-594
base: 7705c4c63afac6282b36a7a607fd387c1b6e5f57
tokens: 312969
by-model: claude-opus-5-5=57226, claude-sonnet-5-5=198517
budget: 0
---

# Task 20261219-0339-reviewed

## Task

> Give the authoring steps of tasks the project board: posts in each attempt's prompt, and the three board tools. Reviewing steps get neither. Read `docs/salon/concepts/SAL-CN-14-board.md` first.
>
> What exists:
> - `src/Salon.Core/Board.cs` has `BoardAgent.TaskStep(taskId, stepId)`. Its `Lasts` is false, so no mark is kept for a step and every active post by others is unread to it.
> - `src/Salon.Engine/ProjectBoard.cs` holds the board (`Active`, `Unread`, `Post`, `Withdraw`).
> - `src/Salon.Core/BoardTelling.cs` (`Turn`, `Board`, `Standing`, `Tagged`, paging of `read_board`) formats posts for an agent.
> - `src/Salon.Engine/RoomBoard.cs` carries out `post`, `read_board` and `withdraw_post` for the lasting agents, with the three-posts-a-turn limit. Reuse what you can rather than writing a second copy.
> - A step's prompt is built for each attempt by `src/Salon.Core/PromptBuilder.cs`, called from `src/Salon.Engine/Driver.cs`. See around line 2903, where `planNotes` is given only when `PlanNotes.OfferedTo(step)`. That is a model for an "authoring steps only" rule.
> - `src/Salon.Core/Rights.cs` says which of salon's tools a step is offered. `src/Salon.Engine/StepTools.cs` carries them out, and `src/Salon.Tools.Mcp/McpToolServer.cs` declares them.
> - `Driver.DataFolder` and the repository give you the board.
>
> What is wanted:
> - Each attempt of an authoring step (every step that is not a review, planners included) has in its prompt the repository's active posts by others. They are shown as untrusted words under each author's name: at most 10 posts and 4,000 characters, with a count of the rest and a pointer to `read_board`. Posts come first that tag this step's task, name the task in `Tasks`, or name the plan the task builds (or rewrites/reshapes) in `Plans`, or tag that plan's owner. After those, newest first. Nothing is marked; each attempt is given them afresh. With no active posts, nothing is added.
> - An authoring step is offered `post`, `read_board` and `withdraw_post`, with the same arguments and answers as the lasting agents' tools. A post by a step has `BoardAgent.TaskStep(taskId, stepId)` as author. A later attempt of the same step may withdraw that post, because the author is the same. A fourth `post` in one attempt is refused; count per attempt, and start again at the next attempt.
> - A reviewing step is given no post in its prompt and offered none of the three tools. Make this hold in `Rights.cs`/`StepTools.cs` itself, so that no configuration or right in `salon.json` can offer them to a reviewer. A board tool called by a reviewer anyway is refused.
> - A board that cannot be read or written stops no step. The prompt simply goes without posts, and the tool answers with the failure.
> - Posting wakes no one and starts nothing.
> - Tell authoring steps about the board in the text salon gives them (`src/Salon.Core/Texts/`): what the board is for, that posts are no evidence and carry no authority, and that a question needing an answer is escalated, not posted.
>
> Tests (in `tests/`) that catch:
> - a reviewer given a post in its prompt;
> - a reviewer offered a board tool, or a board tool call by a reviewer that is carried out;
> - a post by one task's author that another task's author is not given in its next attempt's prompt;
> - the step's own task or plan not put first;
> - a fourth post in one attempt accepted;
> - a later attempt that cannot withdraw its step's post;
> - an unreadable board stopping a step.
>
> Docs:
> - update SAL-CN-14 (steps read and post; reviewers never);
> - update `docs/salon/manual/server.md`;
> - update the intention "Agents tell each other what others need to know" in `docs/salon/design.md` to say the board now does this.
>
> Touch only `src/Salon.Core/`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/StepTools.cs` (and `RoomBoard.cs` only to share its tool handling), `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/`.
>
> Done when the build and the repository's checks pass and the tests above pass.
>
> The step's line, as the user approved it: **Board for authoring task steps.** The prompt of each attempt of an authoring step holds the repository's active posts, as untrusted words under each author's name: at most 10 posts and 4,000 characters, posts that name the step's task or the plan the task builds first, with a count of the rest. An authoring step is offered `post`, `read_board` and `withdraw_post`, which `SAL-PL-51c` defines. A post by a step is under the task's id and the step's id, and a later attempt of the same step may withdraw the post. A fourth post in one attempt is refused. A reviewing step is given no post and offered none of the three tools. A board that cannot be read stops no step. Tests catch a reviewer that is given a post or offered a board tool, and a post by one task's author that another task's author is not given. The step updates SAL-CN-14, `docs/salon/manual/server.md` and the intention in `docs/salon/design.md`. Changes `src/Salon.Core/`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Tools.Mcp/`, `tests/` and `docs/salon/`.
>
> This is step SAL-PL-51g of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The authoring steps of tasks now have the project board, and reviewing steps get neither posts nor tools. The build passed and the full first-tier test run passed; afterwards I only edited docs and re-ran the text rules and new board tests. I ticked `SAL-PL-51g`.  **What a step gets** - Each attempt's prompt holds the active posts by others, at most 10 posts and 4,000 characters, with a count of the rest. Posts that name the step's task or plan come first, then the newest. - It is offered `post`, `read_board` and `withdraw_post`, with at most 3 posts per attempt. The count comes from the task's log, so resuming an attempt does not reset it. - A new template, `Texts/step-board.md`, tells it what the board is for. It says posts are not evidence and that questions needing an answer are escalated. - A board that cannot be read stops no step: the prompt goes without posts and the tool answers with the failure.  **How it is built** - A new `board` right in `Rights.cs` is held by authoring steps only, and `salon.json` cannot grant it. `StepTools.cs` also refuses a board call from any non-author. - The tool handling in `RoomBoard.cs` is now a shared `BoardCalls` class, used by both the lasting agents and steps. - To stay out of `Factories.cs`, which the task did not list, `Driver.cs` gives `StepTools` its board through a property after creating it. - Authoring steps are offered the tools even where the repository is not on the machine's list. A call then says there is nowhere to keep a board, as `plan_note` does.  **Tests and docs** - New tests are in `StepBoardTests.cs` and `StepBoardPromptTests.cs`. Several existing tests that list a step's exact tools now include the three board tools. - I updated SAL-CN-14, `manual/server.md` and the intention in `design.md`. The intention said a reviewer shares no board "until its verdict is filed"; it now says a reviewer never does, matching the concept.  **Not verified:** no real agent has used these tools. The step tests use the fake provider, and the server test for the shared tool handling covers only the lasting agents. | 198517 | 122100a2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: StepTools takes its board by settable properties   `Driver.cs` sets `tools.Board` and `tools.Posted` after it builds `StepTools`, so the class runs with no board until something sets one. AGENTS.md says what a class needs is required. The author did this to stay out of `Factories.cs`, which the task did not list. A later change could pass the `StepBoard` (or null) and the count already posted into the constructor through the factory. - unverified: No real agent has called the board tools as a step   The step tests drive the tools through the fake provider and `StepTools`. The MCP path is generic (`Call` hands the tool to `IStepTools`), but no test sends `post` through the MCP server for a step, and no Claude Code run was made. | 114452 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,704 tests passed

## Tool calls

- implement attempt 1: `read_file` 26, `search_files` 32, `list_files` 2, `build` 2, `test` 5, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 6, `search_files` 4, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 9 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 1: passed with findings: "- follow-up: StepTools takes its board by settable properties   `Driver.cs` sets `tools.Board` and `tools.Posted` after it builds `StepTools`, so the class runs with no board until something sets one. AGENTS.md says what a class needs is required. The author did this to stay out of `Factories.cs`, which the task did not list. A later change could pass the `StepBoard` (or null) and the count already posted into the constructor through the factory. - unverified: No real agent has called the board tools as a step   The step tests drive the tools through the fake provider and `StepTools`. The MCP path is generic (`Call` hands the tool to `IStepTools`), but no test sends `post` through the MCP server for a step, and no Claude Code run was made."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/design.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/BoardTelling.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/step-board.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/RoomBoard.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/QuestionsTests.cs`
- `tests/Salon.Core.Tests/StepBoardPromptTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
- `tests/Salon.Engine.Tests/StepBoardTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
