---
task: 20261204-2347-reviewed
address: SAL-TK-196
workflow: reviewed
steps: SAL-PL-15c
stopped: reviewed
started: 2026-12-04T12:47:29Z
ended: 2026-12-04T13:08:32Z
branch: sal/tk-196
base: c8161355291df1c1289f689b1f6da1115a6d472d
tokens: 443305
by-model: claude-opus-5-5=57902, claude-sonnet-5-5=327501
budget: 0
---

# Task 20261204-2347-reviewed

## Task

> Build step SAL-PL-15c of `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`: agents can report friction. Read the plan whole first, above all "Decided", "The author's choices" and "The words". Already built: `src/Salon.Core/Friction.cs` (items and kinds), the `## Friction` section of `src/Salon.Engine/SummaryWriter.cs`, `src/Salon.Engine/FrictionText.cs` and `FrictionReader.cs`, the command in `src/Salon.Cli/FrictionCommand.cs`, and per-task counts in `src/Salon.Core/PlanSummary.cs`.
>
> 1. A tool `report_friction`, taking one text. It is a right held by every authoring and reviewing step, and by no other: add it in `src/Salon.Core/Rights.cs` (`All`, `Held`, `ToolsOf`), declare it in `src/Salon.Tools.Mcp/McpToolServer.cs`, carry it out in `src/Salon.Engine/StepTools.cs`. `describe_change` shows how a tool of this sort is wired, but it is an author's only: reviewers get this one too, so check that nothing on the way (the adapter's list of allowed tools, a reviewer's read-only treatment, the listing of tools in the prompt) keeps it from them. Plan owners' turns and the Desk's turns are not given it.
>
> 2. `StepTools` records a new event with step, attempt and text (register it in `src/Salon.Core/Events.cs`; it must go on being read once logged, and existing logs must still read). It refuses an empty text, one over 600 characters, and a third call in an attempt. See that the count of calls holds for an attempt that is resumed. Nothing fails, is sent back or is asked again because a step did not call it.
>
> 3. `PromptBuilder` (`src/Salon.Core/PromptBuilder.cs`) gives a step that is offered the tool this paragraph, word for word, from a new file in `src/Salon.Core/Texts`:
>
> > If something that is not part of your task cost you real work, such as a tool you could not work out, a refusal that did not say what to do, or a fact about the project you had to dig for, call `report_friction` once, saying what it was, what it cost and what would have spared it. Most steps have nothing of the kind: then do not call it, and do not say that there was nothing.
>
> 4. `Friction` lists each report as a new kind `said`, with step and attempt, the agent's text whole and kept as a quotation. The task summary quotes them under `## Friction` apart from what salon counted, each with its step and attempt: an agent's words never read as salon's account (design section 8). Check what the other users of the items do with the new kind (the `salon friction` command, the reader, the plan summary's counts) so that none breaks or shows the text unquoted.
>
> Do not build the plan summary's quoting of what agents said: that is part d.2, which follows this step. Nor the Desk's tool (step e) or the page (step f).
>
> Tests cover who is offered the tool (and who is not), each refusal, the prompt and the summary. Build and tests pass. Tick or split the step with `plan_step` according to what you built.
>
> The step's line, as the user approved it: **Agents can report friction.** A tool `report_friction`, taking one text, is a right held by every authoring and reviewing step; `PromptBuilder` gives such a step the paragraph under "The words" from a new file in `src/Salon.Core/Texts`; `StepTools` records a new event with step, attempt and text, and refuses an empty text, one over 600 characters and a third call in an attempt; no step fails, is sent back or is asked again for not calling it; `Friction` lists each as kind `said`, and the task summary quotes them under `## Friction` apart from what salon counted; tests cover who is offered the tool, each refusal, the prompt and the summary.
>
> This is step SAL-PL-15c of the plan in docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-15c, so agents can now report friction, and I ticked the step. The build passed. The selected tests passed in the Core, Engine, Tools.Mcp and Host projects (2,543 tests, 0 failed). I didn't run the whole suite or the provider and UI test projects.  **What changed** - **Who gets the tool:** `report_friction` is a new right held by every authoring and reviewing step. Check steps, gates, plan owners' turns and the Desk don't get it. A docs reviewer, which had no salon tools before, now has this one. - **Prompt:** a step offered the tool gets your paragraph word for word, from `src/Salon.Core/Texts/report-friction.md`, under "What got in your way". - **Refusals:** an empty text, one over 600 characters and a third report in an attempt are refused. The count holds when an attempt is resumed, and a later attempt starts again at zero. - **Log:** each report is a new `frictionReported` event, so existing logs are unaffected. - **Summary:** `Friction` lists each report as kind `said`. In the task summary they sit after what salon counted, under "Said by agents, in their own words", each quoted whole with its step and attempt. - **Other readers:** `salon friction` shows a report on one line as a quotation, and the plan summary only counts them. I didn't build the quoting from part d.2, the Desk's tool (e) or the page (f). - **Docs and tests:** I updated `docs/salon/design.md`, added tests for the new behaviour, and updated existing tests that listed exact sets of tools.  **One reading of the step:** a refused call doesn't count towards the limit, so an agent whose text was too long can shorten it and still make two reports.  **Not verified:** no live agent has called the tool; the run tests use the fake provider. | 260877 | a0cb25ab |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Engine.Tests.DeskRepositoryStateToolTests.A_steps_too…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-15c is built. This attempt fixed the two tests that failed the last check. The build passes, and the test classes I selected pass, including the two that failed. I did not rerun the whole suite; salon's check does that.  **What was wrong:** every reviewing step now gets `report_friction`, so building its tools reads the step's working copy. `DeskRepositoryStateToolTests.A_steps_tools_refuse_it` and `DeskNoteToolTests.A_steps_tools_refuse_note_and_keep_nothing` passed a folder that was not a working copy. It had only worked because that step had no tools. Both tests now add a real working copy; I changed no product code for this.  **What the task does:** - **The tool:** authoring and reviewing steps are offered `report_friction`. - **Refusals:** it refuses an empty text, a text over 600 characters and a third call in an attempt. The count carries over when an attempt is resumed. - **Record and prompt:** each report is logged as a `frictionReported` event, and the prompt of a step offered the tool carries the paragraph from `src/Salon.Core/Texts/report-friction.md`. - **Friction and summary:** reports are listed as kind `said`. The task summary quotes them under `## Friction`, apart from what salon counted, each with its step and attempt.  The plan already shows step c ticked for this task, so I did not call `plan_step` again. The plan summary's quoting of what agents said (d.2), the Desk's tool (e) and the page (f) are not built. | 66624 | aa244461 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. All four parts of SAL-PL-15c are built, and ticking step c whole is right. The quoting in the plan summary (d.2), the Desk's tool (e) and the page (f) were left out, as the task said. - Who gets the tool: `Rights.Held` gives the `friction` right to Author and Verify steps only (`src/Salon.Core/Rights.cs:233`). The Claude Code adapter allows exactly the names in `request.Tools`, and that list now goes to reviewers too (`DocsWorkflowTests` shows a reviewer with no checks getting `["report_friction"]`). `Owner.Tools` and `Desk.Tools` are fixed lists and do not include it. `RightsTests` goes through every built-in workflow and checks that only authoring and reviewing steps get it. - Refusals and the event: `StepTools.FrictionSaid` refuses an empty text, one over 600 characters and a third report in an attempt; a refused call does not count towards the limit. `FrictionReported` is registered as `frictionReported` and survives a write and read back (tested). The count for an attempt is rebuilt from the log in `TaskState.FrictionReports` and passed to `StepTools` by the Driver, so a resumed attempt keeps its count (tested). A step that never calls the tool is not failed, sent back or asked again (tested). - Prompt: the paragraph in `Texts/report-friction.md` matches the plan's "The words" exactly. It appears under its own heading only when the tool is offered, and the tool is left out of the list of tools that run things. - Summary: `SummaryWriter.FrictionLines` puts what agents said after what salon counted, under "Said by agents, in their own words:". Each report is quoted whole with its step and attempt, as `> ` lines, so a line starting `##` inside a report cannot become a heading. The other users of the items are safe with the new kind. `salon friction` and `FrictionText.Line` show the text in quotation marks and do not shorten it. The plan summary's counts show `said N`, with no text. - The Desk tests were changed because a reviewing step now always has a tool, so `StepTools` now reads the ignored files of its working copy. They now pass a real simulated working copy. This is a fair change to the test setup, not a weakening. - Minor, not blocking: in `docs/salon/design.md` near line 1774, the edited paragraph in section 14 leaves one line of about 170 characters where the rest of the file wraps at about 100. - Minor, not blocking: no test checks directly that plan owners' turns and the Desk's turns lack the tool. It is kept out only because their fixed `Owner.Tools` and `Desk.Tools` lists do not name it. - Checked: I ran ReportFrictionRunTests, ReportFrictionTests, FrictionSummaryTests, RightsTests, ServerTests and the two Desk tool tests, and all passed. I did not run the full first tier; salon's own `test` check passed with 7,015 tests. | 115804 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Engine.Tests.DeskRepositoryStateToolTests.A_steps_too…` and 1 more. It was run twice: Salon.Engine.Tests.DeskRepositoryStateToolTests.A_steps_tools_refuse_it, Salon.Engine.Tests.DeskNoteToolTests.A_steps_tools_refuse_note_and_keep_nothing alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,015 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `report` 1, `plan_step` 1, 1 refused
- implement attempt 2: `build` 1, `test` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ReportFriction.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/report-friction.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/QuestionsTests.cs`
- `tests/Salon.Core.Tests/ReportFrictionTests.cs`
- `tests/Salon.Engine.Tests/DeskNoteToolTests.cs`
- `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/FrictionSummaryTests.cs`
- `tests/Salon.Engine.Tests/NamingTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/ReportFrictionRunTests.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
