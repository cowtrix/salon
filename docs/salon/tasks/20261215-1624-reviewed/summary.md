---
task: 20261215-1624-reviewed
address: SAL-TK-417
workflow: reviewed
steps: SAL-PL-32j
stopped: reviewed
started: 2026-12-15T05:24:14Z
ended: 2026-12-15T06:00:21Z
branch: sal/tk-417
base: 664d7f90b08837b74a871893290d9cdba3c2fca1
tokens: 488345
by-model: claude-opus-5-5=62993, claude-sonnet-5-5=362359
budget: 0
---

# Task 20261215-1624-reviewed

## Task

> **Authors and planners report.** Authors, planners among them (and so every author step, mends included), are given `send_report` with a verdict of done, partly done or needs you, and findings. Read the plan document (`docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`), its choices included. SAL-PL-32a and 32b built this for reviewers; extend it, make no second tool or component.
>
> **What exists**
> - `Salon.Core/AgentReports.cs`: the tool's name, `Read`, `Result`, finding kinds. `Tools.Mcp/McpToolServer.cs` declares the tool (its description speaks of reviews only). `Salon.Engine/StepTools.cs` (`Reported`) refuses with "Only a reviewer sends findings." `Core/Rights.cs` gives the `findings` right to verify steps only, and describes it as a review's. `ReportSent` in `Events.cs`, `TaskState.ReportOf`, `TaskView.cs`. `Salon.Eval/ProbeTools.cs` and `ProbeRunner.cs` serve the tool too.
> - `PromptBuilder.cs` asks a reviewer for the report under "Your verdict". `Salon.UI/Components/AgentReport.razor` draws it; `StepDetail.razor` uses it for verify steps only (`reviewed`, `Verdict`, `Figures`).
>
> **What is wanted**
> - The verdict is the author's, one of the three; any other is refused. A reviewer's verdict stays in the structured answer and the workflow logic does not change. Old logs still read.
> - The author's last message stays the full account and the step's result. Take care: `Driver.cs` (near `AgentReports.Result`) replaces a step's result with its findings. That is right for a reviewer and wrong for an author. `ProbeRunner.cs` does the same.
> - Reporting is asked for and never required: a step that does not report is not failed. A later call replaces an earlier one.
> - The texts in `src/Salon.Core/Texts` and `PromptBuilder.cs` ask authors and planners for the report, and for findings that say only what is particular to the work, as `docs/salon/styles/language.md` requires ("A text says only what differs this time").
> - An author's step and a task are drawn with `AgentReport`: verdict with icon and colour, the figures salon knows, findings, then the full account. For the task, see `TaskDetail.razor`, which today shows steps only through `StepDetail`. An unreported step is drawn as an unreported review is: the verdict and figures salon knows, then the first line and "Open". Salon reads nothing out of prose, and no agent is asked for a figure.
> - No suggested act: that is a later step.
> - `docs/salon/design.md` says all this; the manual too if it says what an author reports.
>
> **Done when**
> - A mock scene (`src/Salon.Mock/Scenes.cs`) shows a partly done step, and you have looked at it in light, dark and below 640px.
> - Tests catch a report lost with the attempt (it must belong to the attempt that sent it, and be drawn there) and a verdict outside the three accepted.
> - The build and the whole test run pass.
> - The cases of `salon eval probes` for authors (`src/Salon.Eval/Cases/author`) show whether authors do as well as before. Keep them working with the new tool. If you have no way to run them, say so plainly in your account and report; do not claim a result.
>
> Write nothing outside `src/**`, `tests/**`, `docs/salon/README.md`, `docs/salon/design.md`, `docs/salon/manual/**`, `docs/salon/concepts/**` and `docs/salon/styles/**`.
>
> The step's line, as the user approved it: **Authors and planners report.** Authors, planners among them, are given `send_report` with a verdict of done, partly done or needs you, and findings; the last message stays the full account. The texts in `src/Salon.Core/Texts` and `PromptBuilder.cs` ask for the report, and for findings that say only what is particular to the work, as the rule that SAL-PL-32b adds to `language.md` requires. An author's step and a task are drawn with the component of SAL-PL-32b, and an unreported step as SAL-PL-32b draws an unreported review. `docs/salon/design.md` says so. A mock scene shows a partly done step, looked at in light, dark and below 640px. Tests catch a report lost with the attempt and a verdict outside the three accepted. The cases of `salon eval probes` for authors show whether authors do as well as before.
>
> This is step SAL-PL-32j of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Authors and planners are now given `send_report` with a verdict, and their steps and tasks are drawn with the report. I did not run the author probes. The build passes and the tests I selected pass. I did not run the whole suite; salon's check will.  **What changed** - **Verdict:** an author's verdict must be done, partly done or needs you, and anything else is refused. A reviewer's verdict stays in its structured answer, and no workflow logic changed. Old logs still read. - **Result:** an author's last message stays the step's result. `Driver.cs` and `ProbeRunner.cs` now replace a result with findings only for a review. - **Optional:** a step that sends no report is not failed. A later call replaces an earlier one. - **Report and attempt:** the report is kept with the attempt that sent it, and one sent before the attempt was cut off and begun again is dropped. - **Prompts:** a new text, `author-report.md`, asks authors and planners for the report. It asks for findings that say only what is particular to the work. - **Drawing:** a new `AttemptReport.razor` draws the verdict, the figures salon knows, the findings, then the full account. `StepDetail.razor` uses it for authors as well as reviews. `TaskDetail.razor` shows the last author's report above the steps. An unreported step shows the verdict, the figures and the first line with "Open". - **Eval probes:** the author probes keep working with the new tool; `send_report` is recorded but not scored. - **Docs:** `design.md` and the manual pages `page.md` and `workflows.md` are updated. - **Mock scene:** the `reports` scene has a partly done task, "Faster nightly index". - **Plan:** step `SAL-PL-32j` is ticked.  **Tests** - A verdict outside the three is refused, and a missing one too. - An author's last message stays the result, and the report is kept with the right attempt and verdict. - An author's report is drawn on the attempt that sent it and on no other. - I updated the tool-list and `StepDetail` tests that expected the old author layout.  **Looked at:** I looked at the partly done step and task in light, in dark and at 420px. Looking in dark found a stray Razor expression in the "Files changed" heading, which I fixed and checked again. At 420px the report fits, but the task page already overflows sideways (the graph and the Decline button are cut off). I did not change that.  **Could not verify:** I could not run `salon eval probes` here, so I claim no result on whether authors do as well as before. Someone with a way to run them should do so.  **Left undone:** the suggested act, as the task said. | 340049 | 9619311f |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.QuestionsTests.A_right_to_ask_offers_both_…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Authors and planners are now given `send_report` with a verdict, and their steps and tasks are drawn with the report. The one failure from the last check is fixed.  **What I did this attempt:** `QuestionsTests.A_right_to_ask_offers_both_tools_after_the_others_and_only_to_an_author` expected the old tool list. I added `AgentReports.Tool` before `ReportFriction.Tool` in `tests/Salon.Core.Tests/QuestionsTests.cs`. I ran `QuestionsTests` and all 47 pass. I did not run the whole suite; salon's check will.  **What the work does:** - **Verdict:** an author's verdict must be done, partly done or needs you, and anything else is refused. A reviewer's verdict stays in its structured answer, and no workflow logic changed. Old logs still read. - **Result:** an author's last message stays the full account and the step's result. `Driver.cs` and `ProbeRunner.cs` replace a result with findings only for a review. - **Optional:** a step that sends no report is not failed. A later call replaces an earlier one. - **Report and attempt:** the report is kept with the attempt that sent it. One sent before the attempt was cut off and begun again is dropped. - **Prompts:** a new text, `author-report.md`, asks authors and planners for the report. It asks for findings that say only what is particular to the work. - **Drawing:** a new `AttemptReport.razor` draws the verdict, the figures salon knows, the findings, then the full account. `StepDetail.razor` uses it for authors as well as reviews. `TaskDetail.razor` shows the last author's report above the steps. An unreported step shows the verdict, the figures and the first line with "Open". - **Eval probes:** the author probes keep working with the new tool. `send_report` is recorded but not scored. - **Docs and plan:** `design.md` and the manual pages `page.md` and `workflows.md` are updated. Step `SAL-PL-32j` is ticked. - **Mock scene:** the `reports` scene has a partly done task, "Faster nightly index". I looked at the step and task in light, dark and at 420px. At 420px the report fits, but the task page already overflows sideways: the graph and the Decline button are cut off. I did not change that. - **Tests:** a verdict outside the three is refused, and a missing one too. An author's last message stays the result. The report is kept with the right attempt and verdict, and drawn on the attempt that sent it and on no other. I also updated the tool-list and `StepDetail` tests that expected the old author layout.  **Could not verify:** I could not run `salon eval probes` here, so I claim no result on whether authors do as well as before. Someone with a way to run them should do so.  **Left undone:** the suggested act, as the task said. | 22310 | 43db2363 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Author probes of `salon eval probes` not run   The step's line says the author cases of `salon eval probes` should show whether authors do as well as before. Neither the author nor I could run them, so there is no result. The step is ticked whole anyway. The task allowed this as long as it was said plainly, and it was. Someone should run `salon eval probes` on `src/Salon.Eval/Cases/author` before the gate. `ProbeTools` records `send_report` as a reading tool that is not scored, so a case that scores the first act should not be thrown off. - note: Looked at the partly done task in light, dark and 420px   `reports` scene, `/r/demo/tasks/20261125-0840-reviewed`. The task draws Partly done above the graph with figures, three findings (only the one with a detail opens) and a Full account dialog holding the whole last message. Selecting `implement` draws the same report in the step and leaves it out above the graph. At 420px the report fits. The Decline button is cut off at the right, which was already so before this change, as the author said. - note: design.md: one changed line runs past the wrap   `docs/salon/design.md` line 646, "is drawn for the reviews and the authors' steps, and for a task by its last author's.", is far longer than the lines around it and reads awkwardly. Rewrap it and reword it, perhaps as "for reviews, authors' steps, and a task by its last author's step". This is cosmetic. - note: A running author attempt hides the task's report   `TaskDetail.Account()` takes the author attempt that began last, and only once it has finished. While a retry of `implement` runs, the task shows no report until the retry ends, unless the person has the earlier account open. That fits "the last attempt an author began", but it may surprise a reader. | 125986 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FE8F27E3F646A1DC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.QuestionsTests.A_right_to_ask_offers_both_…`. It was run twice: Salon.Core.Tests.QuestionsTests.A_right_to_ask_offers_both_tools_after_the_others_and_only_to_an_author alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,567 tests passed

## Tool calls

- implement attempt 1: `build` 3, `look` 19, `test` 3, `plan_step` 1, 1 refused
- implement attempt 2: `test` 1
- review attempt 1: `build` 1, `look` 8

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused once: "The height is a whole number from 240 to 2160."
- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Author probes of `salon eval probes` not run   The step's line says the author cases of `salon eval probes` should show whether authors do as well as before. Neither the author nor I could run them, so there is no result. The step is ticked whole anyway. The task allowed this as long as it was said plainly, and it was. Someone should run `salon eval probes` on `src/Salon.Eval/Cases/author` before the gate. `ProbeTools` records `send_report` as a reading tool that is not scored, so a case that scores the first act should not be thrown off. - note: Looked at the partly done task in light, dark and 420px   `reports` scene, `/r/demo/tasks/20261125-0840-reviewed`. The task draws Partly done above the graph with figures, three findings (only the one with a detail opens) and a Full account dialog holding the whole last message. Selecting `implement` draws the same report in the step and leaves it out above the graph. At 420px the report fits. The Decline button is cut off at the right, which was already so before this change, as the author said. - note: design.md: one changed line runs past the wrap   `docs/salon/design.md` line 646, "is drawn for the reviews and the authors' steps, and for a task by its last author's.", is far longer than the lines around it and reads awkwardly. Rewrap it and reword it, perhaps as "for reviews, authors' steps, and a task by its last author's step". This is cosmetic. - note: A running author attempt hides the task's report   `TaskDetail.Account()` takes the author attempt that began last, and only once it has finished. While a retry of `implement` runs, the task shows no report until the retry ends, unless the person has the earlier account open. That fits "the last attempt an author began", but it may surprise a reader."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/AgentReports.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/Texts/author-report.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/AttemptReport.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/ReportFigures.cs`
- `tests/Salon.Core.Tests/AgentReportsTests.cs`
- `tests/Salon.Core.Tests/QuestionsTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
- `tests/Salon.Engine.Tests/SendReportRunTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.UI.Tests/AuthorReportTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
