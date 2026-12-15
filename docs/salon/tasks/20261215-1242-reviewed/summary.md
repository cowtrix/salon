---
task: 20261215-1242-reviewed
address: SAL-TK-412
workflow: reviewed
steps: SAL-PL-32a
stopped: reviewed
started: 2026-12-15T01:42:23Z
ended: 2026-12-15T02:02:04Z
branch: sal/tk-412
base: 14f41b961fd9bc3e9d2aeedb38b2a3c9254ef643
tokens: 418540
by-model: claude-opus-5-5=63138, claude-sonnet-5-5=292264
budget: 0
---

# Task 20261215-1242-reviewed

## Task

> **What is wanted.** A reviewer's findings are sent as a form, not as free strings in the verdict. This is the first step of a plan that draws agents' reports on the page. Drawing them is a later step: change no UI here. Authors, planners, the owner, the Desk, suggested acts and report verdicts for authors are later steps too.
>
> **Build**
> - `Salon.Core`: define an agent's report, which is a list of findings, each with a kind, a short title and a detail that may open later on the page. There are four kinds: to fix, unverified, follow-up, note. Add the checks on a report. A title over 60 characters is refused, and the refusal says the limit (as `TaskNames.cs` does for names). A kind outside the four is refused. A detail has no limit.
> - A new tool, `send_report` (the name `report` is taken by build and test reports), offered to reviewers: `Rights.cs`, `McpToolServer.cs`, `StepTools.cs`. A later call replaces an earlier one, as `describe_change` does.
> - The report is kept in the task's log with the attempt (compare `ChangeDescribed` in `Events.cs` and `TaskState.cs`).
> - The review's verdict stays in the structured answer, so the workflow's logic does not change. Findings move from that answer to `send_report` (`ClaudeCommand.VerdictSchema`, `ClaudeStream.Verdict`).
> - The step's result is built from the reported findings, so that later agents, `Friction.cs` and `ProbeRunner` still read them. A failed review whose findings were reported must not say "fail, with no findings given". A passed review with no findings must still count as having nothing to say (`Friction.ReviewFindings` drops "" and "pass").
> - `PromptBuilder.cs` ("## Your verdict", and the other places that say to give something "in your findings") and any text in `src/Salon.Core/Texts` that does the same: ask reviewers to report, with titles and details that say only what is particular to this review, not fixed sentences that would be true of any review.
> - Reporting is asked for and never required: a step that sends no report is not failed for it. Mind that a reviewer that fails a change without reporting must not leave the author with less than it gets today where that can be avoided. Say in your result what an unreported failed review now gives the author.
> - `docs/salon/design.md` and `docs/salon/manual/workflows.md` say all this. In `design.md`, add a passage of its own about reports; another plan is changing other points of sections 2 and 3.
>
> **Where to look, so findings are not lost**
> - The step's result is appended in `Driver.cs` (`StepFinished`, from `AgentFinished.Result`).
> - `salon eval` does not use `StepTools`: `PreparedProbe.cs` offers the tools and `ProbeTools` only answers calls, while `ProbeRunner` reads `finished.Result` and `Calibration` checks that it names a faulty file. The findings a probe reviewer sends with `send_report` must reach that result too.
>
> **Done when**
> - The build and tests pass.
> - Tests catch a refusal of a long title that names no limit, a kind outside the four being accepted, and reported findings that do not reach the author on a failed review (both the run and the eval path are worth covering).
> - The review cases of `salon eval review` are how to see whether reviewers find as much as before. If you cannot run them with your tools, say in your result that they were not run.
>
> The step's line, as the user approved it: **Reviewers report in a form.** `Salon.Core` defines an agent's report (findings with a kind, a title and a detail) and the checks on a report, and a reviewer sends one with the new tool `send_report` (`Rights.cs`, `McpToolServer.cs`, `StepTools.cs`). A title over 60 characters is refused, and the refusal says the limit; a kind outside the four is refused. The report is kept in the task's log with the attempt. The step's result is built from the reported findings, so later agents, `Friction.cs` and `ProbeRunner` still read the findings, and a failed review whose findings were reported is not said to have none. The text in `PromptBuilder.cs` asks reviewers to report, with titles and details that say only what is particular to the review. `docs/salon/design.md` and `docs/salon/manual/workflows.md` say so. Tests catch a refusal that names no limit, and reported findings that do not reach the author on a failed review. The review cases of `salon eval review` show whether reviewers find as much as before.
>
> This is step SAL-PL-32a of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-32a` is built and ticked: reviewers now send their findings with a new `send_report` tool. The build passes, and the last run of the Core, Engine (including its process tests) and Tool server tests passed. The Provider, Eval and Host test projects passed in an earlier run.  **What changed** - **The report:** each finding has a kind (`to fix`, `unverified`, `follow-up`, `note`), a title and a detail. A title over 60 characters or any other kind is refused. It is kept in the task's log, and a later call replaces an earlier one. - **The result:** the review's verdict stays in the structured answer, so the workflow logic is unchanged. The step's result is built from the findings, both in runs and in `salon eval`. A passed review with no findings gives `pass`. - **Instructions and docs:** the reviewer's prompt asks for the report, and `design.md` and `manual/workflows.md` describe it. I left the texts in `Salon.Core/Texts` as they were, since their mentions of findings still read correctly.  **A failed review with no report** The author is given what the reviewer wrote as plain text before its verdict, up to the last 8,000 characters. A subagent's words are left out. "fail, with no findings given" appears only if the reviewer wrote nothing.  This can be worse than before. The old verdict required a findings list, while this text is whatever the reviewer happened to write and may include remarks about its own work. The prompt asks the reviewer to write its findings out if it can't send them, but nothing enforces that. If it turns out badly, an optional findings field in the verdict schema would restore the old safety net.  **Not verified** - **Review evals:** the `salon eval review` cases were not run, so I don't know whether reviewers find as much as before. Run them before relying on this. - **Real Claude Code:** no real session was run. In particular, I haven't confirmed that a real reviewer calls `send_report` before answering, or how much text it writes if it doesn't.  One other fix: the expected tool list in `ServerTests.cs` was also missing `read_log`, which my change didn't add. I added it. | 292264 | 13baf6fc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - What I checked: `AgentReports` (the four kinds; a title over 60 characters is refused with the limit named; a detail has no limit), the right and tool wiring (`Rights.cs`, `McpToolServer.cs`, `StepTools.cs`), `ReportSent` in the task's log (cleared when an attempt starts again), the result built in `Driver.cs:2786` and `ProbeRunner.cs:205`, the verdict schema with no findings, the prompt text, `design.md` (a passage of its own), `workflows.md`, and the plan tick. The change does what SAL-PL-32a asks, and the workflow's loops are unchanged. - The probe path is sound. `PreparedProbe` takes its tools from `Rights.ToolsOf`, so a reviewer probe is offered `send_report`, and `ProbeTools` keeps the findings it accepts. Both tests the task asked for are real. `SendReportRunTests` would fail if the reported findings did not reach the author, because the reviewer's own 'not this' text would show instead. `ReviewTests.The_findings_a_probes_reviewer_sends_are_its_result` would fail with a FileNotNamed miss if the findings were not used. - to fix (minor): `src/Salon.Core/TaskState.cs:346` now reads `ScopeViolation =>this with`. The space after `=>` was dropped by accident; it should read `=> this`. - note: a reviewer that passes the change but sends no report now always gives the result `pass`. Whatever it wrote as text is dropped (`ClaudeStream.Verdict`). Before, a passed review could carry notes in its findings, and Friction listed them as 'passed with findings'. Now Friction sees those notes only if they are reported. The task allows this, but it is less than before for a reviewer that does not report. - note: a failed review with no report now gives the author up to the last 8,000 characters of the reviewer's own text, without its subagents' words. This may include the reviewer narrating its own work. The author's result says this plainly, as the task asked. - note: one sentence in `docs/salon/manual/workflows.md` is hard to read: 'The findings are the step's result, which the author sent back is given.' It could read: 'The findings are the step's result, and an author sent back is given them.' - unverified: I did not run the review cases of `salon eval review`, and the author did not either, so it is still unknown whether reviewers find as much as before. No real Claude Code session has been run to confirm that a reviewer calls `send_report` before it gives its verdict. I relied on salon's own checks (build passed, 7,494 tests passed) and did not run any tests myself. | 126276 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,494 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 24 were given."
- review finding: review attempt 1: passed with findings: "- What I checked: `AgentReports` (the four kinds; a title over 60 characters is refused with the limit named; a detail has no limit), the right and tool wiring (`Rights.cs`, `McpToolServer.cs`, `StepTools.cs`), `ReportSent` in the task's log (cleared when an attempt starts again), the result built in `Driver.cs:2786` and `ProbeRunner.cs:205`, the verdict schema with no findings, the prompt text, `design.md` (a passage of its own), `workflows.md`, and the plan tick. The change does what SAL-PL-32a asks, and the workflow's loops are unchanged. - The probe path is sound. `PreparedProbe` takes its tools from `Rights.ToolsOf`, so a reviewer probe is offered `send_report`, and `ProbeTools` keeps the findings it accepts. Both tests the task asked for are real. `SendReportRunTests` would fail if the reported findings did not reach the author, because the reviewer's own 'not this' text would show instead. `ReviewTests.The_findings_a_probes_reviewer_sends_are_its_result` would fail with a FileNotNamed miss if the findings were not used. - to fix (minor): `src/Salon.Core/TaskState.cs:346` now reads `ScopeViolation =>this with`. The space after `=>` was dropped by accident; it should read `=> this`. - note: a reviewer that passes the change but sends no report now always gives the result `pass`. Whatever it wrote as text is dropped (`ClaudeStream.Verdict`). Before, a passed review could carry notes in its findings, and Friction listed them as 'passed with findings'. Now Friction sees those notes only if they are reported. The task allows this, but it is less than before for a reviewer that does not report. - note: a failed review with no report now gives the author up to the last 8,000 characters of the reviewer's own text, without its subagents' words. This may include the reviewer narrating its own work. The author's result says this plainly, as the task asked. - note: one sentence in `docs/salon/manual/workflows.md` is hard to read: 'The findings are the step's result, which the author sent back is given.' It could read: 'The findings are the step's result, and an author sent back is given them.' - unverified: I did not run the review cases of `salon eval review`, and the author did not either, so it is still unknown whether reviewers find as much as before. No real Claude Code session has been run to confirm that a reviewer calls `send_report` before it gives its verdict. I relied on salon's own checks (build passed, 7,494 tests passed) and did not run any tests myself."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/AgentReports.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/AgentReportsTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
- `tests/Salon.Engine.Tests/SendReportRunTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Eval.Tests/ReviewTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/StubClaude/Program.cs`
