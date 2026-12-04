---
task: 20261204-1822-reviewed
address: SAL-TK-186
workflow: reviewed
steps: SAL-PL-13c
stopped: reviewed
started: 2026-12-04T07:22:11Z
ended: 2026-12-04T07:36:12Z
branch: sal/tk-186
base: 8968b383089ec921cd1e24883d1c76f78c87bff7
tokens: 239182
budget: 0
---

# Task 20261204-1822-reviewed

## Task

> Plan: docs/salon/plans/SAL-PL-13-structured-commit-messages.md. Read "Decided", "The author's choices" and "The words". The step's line, given with this, says what is refused and what is tested; follow it. The tool's wording, exactly:
>
> `describe_change(text)`: Says what your change does, for its commit message. At most 100 words of plain text. Call it before you end; a later call replaces an earlier one.
>
> What the branch holds now
> - Typed commit messages are in (steps a and b). CommitMessage (src/Salon.SourceControl.Abstractions/CommitMessage.cs) has Body, and Check refuses a body over CommitMessage.BodyWordLimit words (split on any whitespace, after line endings are normalised) or with a line beginning `Salon-`. The renderer places the body before the trailers.
> - In src/Salon.Engine/Driver.cs, AuthorMessage(step, attempt, suffix) builds the message of an author's commit; both CommitAll calls use it (a succeeded attempt, and one stopped at its time). Both are the attempt's commit.
>
> How the existing tools are wired; follow the same path
> - name_task is a good model: its name and refusals in a Salon.Core file (TaskNames.cs); a right and the tool name in Rights.cs (Held, ToolsOf); the step's instructions in PromptBuilder.cs (it has a section per tool, and excludes those tools from the general list passed to Tools(...) near line 265) or a text under Salon.Core/Texts; an event in Events.cs (TaskNamed) applied in TaskState.cs; the dispatch and refusal in StepTools.cs; the MCP declaration in McpToolServer.cs.
> - Every step of an author kind is offered it, whatever it may write. A call from any other step is refused.
>
> To get right
> - Salon.Core cannot reference the source control contract (the contract references Core). So the tool's rules are stated in Core, and must count words and read lines the same way as CommitMessage's check: text the tool takes must never make the commit fail. Cover the edges in a test (exactly 100 and 101 words, `\r` line endings, a `Salon-` line after the first).
> - The event records the step and the attempt. Only text said by the attempt being committed becomes its Body: a retried attempt starts with none. A later call in the same attempt replaces the earlier one. The text is read from the task's recorded events, so a resumed task keeps it.
> - Existing tests that list a step's rights, tools or prompt text will need the new tool added.
>
> Not this step: `salon commit` (SAL-PL-13d), AGENTS.md.
>
> Done when the project builds and the tests pass.
>
> The step's line, as the user approved it: **Authors say what they changed.** Every step whose kind is an author's is given the tool `describe_change`, worded as under "The words", and told in the step's instructions to call the tool before ending. A call is refused where the text is empty or over 100 words, or holds a line beginning `Salon-`, and from any step that is not an author's. The text is recorded as an event of the task, kept for the attempt that said the text, and passed as `Body` of the attempt's commit, a field SAL-PL-13a defines. A later call replaces an earlier call. With no call the commit has no body. Files: a new file in `Salon.Core` for the tool, `Rights.cs`, `Events.cs`, `TaskState.cs`, `PromptBuilder.cs` or the text it reads, `StepTools.cs`, `Driver.cs`, `McpToolServer.cs`. Tests cover the tool's refusals, the body in the commit of a run with the fake provider, a retried attempt that does not take the earlier attempt's text, and a resumed task that keeps the text.
>
> This is step SAL-PL-13c of the plan in docs/salon/plans/SAL-PL-13-structured-commit-messages.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-13c`: every author step is now offered `describe_change`, and what it says becomes the body of that attempt's commit. I ticked step c in the plan. The project builds, and the test classes I selected passed with no failures. After that test run I only added missing spaces in some test files, then rebuilt.  ## What changed - **The rules:** the new `src/Salon.Core/DescribeChange.cs` states what is refused. It tidies line endings the same way the commit message check does, so text the tool takes shouldn't make the commit fail. Tests cover exactly 100 and 101 words, `\r` line endings and a `Salon-` line after the first. - **Who gets the tool:** a new `describe` right gives it to every author step, whatever it may write. The step's instructions tell it to call the tool before ending, and the tool is declared to MCP with your wording. - **Keeping the text:** a new `changeDescribed` event records the step, attempt and text. A later call replaces an earlier one, and only the committing attempt's text becomes the `Body`. - **Tests:** new tests cover the refusals, the commit body in a run with the fake provider, a retried attempt and a resumed task. I updated the existing lists of rights and tools to include the new one.  ## Worth checking in review - **Two extra refusals:** the tool also refuses text over 2,000 characters, and control characters other than newline and tab. The commit message is passed to git on its command line, so a NUL or a huge "word" could break the commit while staying under 100 words. - **Resumed attempts:** an interrupted attempt is run again under the same attempt number. It therefore keeps the text recorded before the interruption, even though its work is redone, unless it calls the tool again.  ## Not done or not verified - `salon commit` (`SAL-PL-13d`) and `AGENTS.md` were outside this step. - The new tests check the commit body against the simulated source control only, not a real git commit. - I didn't run the whole test suite. - I added no packages or project references. | 205213 | 02ddab04 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against SAL-PL-13c. `DescribeChange` in Salon.Core sets the tool's rules. It normalises the text the same way as `CommitMessage.BodyText` (line endings made `\n`, blank lines trimmed before, space trimmed after) and counts words and reads lines as `CheckBody` does. So text the tool takes cannot make the commit fail, and `DescribeChangeTests` checks every taken text against `CommitMessage.Check`. The edges asked for are tested: exactly 100 words, 101 words, `\r` and `\r\n` line endings, and a `Salon-` line after the first. - Wiring follows the `name_task` path. `Rights.Describe` is held by every author step (Held, ToolsOf). The prompt has its own section telling the agent to call the tool before ending, and the tool is kept out of the general tools list. `ChangeDescribed` records the step and the attempt and is applied in `TaskState`, keyed by step. `ChangeOf(step, attempt)` returns only that attempt's text, so a retried attempt starts with none. `StepTools` refuses a call from a step not offered the tool. The MCP description matches "The words" word for word, and a test checks it. - `Driver.AuthorMessage` passes `State.ChangeOf(step.Id, attempt)` as `Body`. It serves both commits of an attempt: the one that succeeded and the one stopped at its time. `DescribeChangeRunTests` uses the fake provider to test that the last text becomes the body, that no call gives no body, that refused texts are not kept, that a reviewer's call is refused and the reviewer is not offered the tool, that a retried attempt does not take the earlier attempt's text, and that a resumed task keeps the text, resumed after the provider and after the commit. - Minor, not a fault: `DescribeChange.Refusal` adds two refusals the step's line does not list, control characters other than tab and newline, and text over 2,000 characters. Both are defensible: the Git adapter passes the message on the command line with `-m`/`--message`, so they follow the brief's rule that text the tool takes must never make the commit fail. - Existing tests that list rights, tools or the MCP tool names were updated for the new tool. The plan's step c is ticked, and the change builds it whole. AGENTS.md and `salon commit` were rightly left out: they are not this step's work. | 33969 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,760 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 1, `plan_step` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Core/DescribeChange.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DescribeChangeTests.cs`
- `tests/Salon.Core.Tests/QuestionsTests.cs`
- `tests/Salon.Engine.Tests/DescribeChangeRunTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/NamingTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
