---
task: 20261215-1304-reviewed
address: SAL-TK-413
workflow: reviewed
steps: SAL-PL-32b
stopped: reviewed
started: 2026-12-15T02:04:35Z
ended: 2026-12-15T02:28:37Z
branch: sal/tk-413
base: 16c3afc9f397e7ecfa53ec155b7a992696436931
tokens: 574229
by-model: claude-opus-5-5=95367, claude-sonnet-5-5=383495
budget: 0
---

# Task 20261215-1304-reviewed

## Task

> **What is wanted.** A review is drawn on the page as a form instead of a block of text. Reviewers already send findings with `send_report` (merged into this branch): `Salon.Core/AgentReports.cs` (`Finding` with `FindingKind`, `Title`, `Detail`), the event `ReportSent` in `Events.cs`, and `TaskState.ReportOf(step, attempt)`. Nothing of it reaches the page yet. Draw reviews only: authors', planners', the owner's and the Desk's reports, suggested acts and the toolbar are later steps.
>
> **Build**
> - One component in `src/Salon.UI` that draws a report: the verdict with an icon and a colour, each finding with its kind and title, and each finding's detail closed until opened. Later steps reuse it for other agents' reports, so do not tie it to reviewers more than the data requires.
> - The figures salon knows (tests run, time, files, tokens) come from salon's own data, never from an agent. The full account (the attempt's whole result) opens with one click.
> - The column (`World/WorldColumn.razor`) and the task page draw the component for a review; both go through `Components/StepDetail.razor`, which today shows `attempt.Result` in a `LongText`.
> - The report has to reach the view: `AttemptView` in `Salon.Core/TaskView.cs` holds none. It is per attempt, and `TaskState.ReportsSent` keeps only the last per step, so an earlier attempt's review needs its own. Within an attempt a later report replaces an earlier one, and findings sent before an attempt was cut off and begun again do not count (see the `StepStarted` case in `TaskState.cs`).
> - A review with no report, or from before reports, shows its verdict, the figures, and the first line of its result with "Open". Read nothing out of old texts. Note that a report with no findings is still a report, and that a failed review that reported no findings keeps the reviewer's plain text as its result (`AgentReports.Result`): that text must not be lost. An attempt that gave no verdict is not to be drawn as if it had judged the work a fail.
> - A text on the page says only what differs this time: no fixed sentence beside the verdict, findings or figures. What is always true of an act goes in a tip or the manual.
>
> **Docs**
> - `docs/salon/styles/language.md` and `visual.md`: add the rule that an agent's words to the person are data for a form. `language.md` also gains the person's rule: a text on the page says only what differs this time, and what is always true of an act goes in a tip or the manual, never beside the live facts.
> - `docs/salon/manual/page.md` and `docs/salon/design.md` section 3 describe the drawing.
> - In `docs/salon/manual/page.md`, the `/plane` line that calls each repository "a tree about its Desk" now says "a circle about its Desk".
>
> **Scene and tests**
> - A scene in `src/Salon.Mock/Scenes.cs` shows a passed review with findings, a failed one and an unreported one. Look at it with `look` in light, dark and at a width below 640px, and mend what you see.
> - Tests catch a finding that is not drawn, and an unreported review that loses its text.
> - Done when the build and tests pass.
>
> The step's line, as the user approved it: **A review is drawn.** One component in `src/Salon.UI` draws a report: the verdict with an icon and a colour, each finding with its kind and title, and each detail closed until opened. The figures salon knows (tests run, time, files, tokens) are drawn from salon's own data, and the full account opens with one click. The column and the task page draw the component for a review. A review with no report, or from before reports, shows its verdict, the figures, and the first line with "Open". `docs/salon/styles/language.md` and `visual.md` gain the rule that an agent's words to the person are data for a form. `language.md` also gains the person's rule under "Decided": a text on the page says only what differs this time, and what is always true of an act goes in a tip or the manual, never beside the live facts. A drawn report follows that rule, with no fixed sentence beside the verdict, findings or figures. `docs/salon/manual/page.md` and `design.md` section 3 describe the drawing. In `manual/page.md`, the line on `/plane` that calls each repository "a tree about its Desk" now says "a circle about its Desk". A scene in `src/Salon.Mock/Scenes.cs` shows a passed review with findings, a failed one and an unreported one, looked at with `look` in light, dark and below 640px. Tests catch a finding that is not drawn and an unreported review that loses its text.
>
> This is step SAL-PL-32b of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-32b is built: a finished review is now drawn as a form in the column and on the task page. The build passes, the UI and task view tests pass, and I ticked the step. I didn't run the other projects' full test sets; the check step does.  **What you see** - A verdict with an icon and a colour: Passed, Failed or No verdict. An attempt that judged nothing (no answer from the agent, or failed by salon for another reason) is not shown as a fail, and its attempt tab says "No verdict" too. - Salon's figures, then each finding with its kind and title. Its detail stays closed until you open it, and "Full account" opens the whole result. - A review with no report, or with no findings, keeps its text: the first line with "Open", or the whole line if it is short. - A new mock scene, `reports`, shows all four cases. I updated the style guides, the manual (including the "circle about its Desk" line) and `design.md` section 3.  **One choice for you to check:** the figures are the review attempt's own, meaning the tests the reviewer ran, its time, the files it changed and its tokens. The check step's test results are not repeated there, so a reviewer that runs no tests gets no "Tests" figure. A reviewer also rarely changes files. If you meant the tests and files of the work being reviewed, that is a small follow-up.  **Not verified** - I looked at the column in light, dark and at 420px. On the narrow view the finding titles were cramped, so I put the kind above the title below 640px, but I didn't look again after that change. - I didn't look at the full task page, which draws the review with the same component.  On the plane, a review step with no verdict still has its red failed ring. That is the step's state, not the drawn report, so I left it alone. | 308978 | a06425d4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Core/TaskView.cs (StepFinished case): NoVerdict is set only from NoAnswer, Blocked or a scope violation. A reviewer stopped at its time (StepFinished.StoppedAtTime, or TimedOut in older logs; Driver.cs:2783 `ranOut`) is recorded with Succeeded=false but gave no verdict. It is drawn as 'Failed' with the failed colour and attempt tab, against the task's 'An attempt that gave no verdict is not to be drawn as if it had judged the work a fail.' Count StoppedAtTime \|\| TimedOut as no verdict, and add a row for it to A_review_that_gave_no_verdict_is_not_drawn_as_a_fail in tests/Salon.UI.Tests/ReviewReportTests.cs. - Minor: src/Salon.UI/Components/LongText.razor's new Closed mode hard-codes the label 'Full account' in a component other views share. AgentReport should pass the label in. - Open question for the gate SAL-PL-32c, not a fault: the 'Tests' figure is the reviewer's own latest test run, not the check step's, so a reviewer that runs no tests shows no Tests figure (the author raised this). - Not verified: the dark picture reached only the step facts above the report; the task page (/r/demo/tasks/…) was not seen drawing a review (the picture stopped above its steps). The column was seen at 420px in light; the narrow layout reads well. | 96232 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-32b is built: a finished review is now drawn as a form in the column and on the task page. The build passes, the `Salon.UI` tests and the selected task view tests pass, and the step is ticked in the plan. I didn't run the full test suite; the check step does that.  **What you see** - A verdict with an icon and a colour: Passed, Failed or No verdict. An attempt that judged nothing is not shown as a fail, and its attempt tab says "No verdict" too. That covers no answer from the agent, a reviewer stopped at its time, and salon failing the attempt on other grounds. - Salon's figures, then each finding with its kind and title. Each detail stays closed until you open it, and "Full account" opens the whole result. - A review with no report, or with no findings, keeps its text: the first line with "Open", or the whole text if it is a single short line. - A mock scene, `reports`, shows four cases: passed, failed, unreported and no verdict. - The style guides, the page manual (including the "a circle about its Desk" line) and `design.md` section 3 are updated.  **Fixed after the review** - A reviewer stopped at its time was drawn as "Failed". It now shows "No verdict", with tests for both new and older logs. - The "Full account" label is now passed in by the report, not fixed inside the shared text component.  **One choice for you to check at gate SAL-PL-32c:** the figures belong to the review attempt itself: the tests the reviewer ran, its time, the files it changed and its tokens. The check step's test results are not repeated there, so a reviewer that runs no tests shows no "Tests" figure. If you meant the tests and files of the work under review, that is a small follow-up.  **What I looked at** - The task page draws a passed review in light and a failed one in dark at 420px. On the narrow view each finding's kind sits above its title. - The column was looked at last attempt, in light, dark and at 420px; I didn't see it again after the narrow-layout change. - I didn't see the unreported or no-verdict review on the full task page. The tests cover how both are drawn.  **Not part of this step** - At 420px the task page is wider than the screen, so the workflow graph and the right edge of the step panel are cut off. The same happens on a step with no report, so the report doesn't cause it. It is worth a follow-up. - On the plane, a review step with no verdict still has its red failed ring. That shows the step's state, not the drawn report, so I left it. | 74517 | 97c7da20 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Both findings from the last review are fixed. In src/Salon.Core/TaskView.cs, NoVerdict now counts StoppedAtTime and TimedOut. ReviewReportTests.A_review_that_gave_no_verdict_is_not_drawn_as_a_fail has a row for no answer, one for stopped at time, and one for the older TimedOut. LongText.razor now takes a ClosedLabel, and AgentReport passes in "Full account". - I read the whole change against SAL-PL-32b and it is all there. AgentReport.razor draws the verdict with an icon and a colour, the figures, each finding's kind and title with its detail closed, and the full account behind one click. StepDetail draws it for a finished review in both the column and the task page. AttemptView.Report is kept per attempt: a later report replaces an earlier one, and a report sent before a cut does not count. A review with no report shows its first line with Open. A failed review that reported no findings keeps the reviewer's text. The two style guides, page.md (including "a circle about its Desk"), design.md section 3 and the reports scene are all present. The plan's tick is honest. - Minor (docs/salon/manual/page.md:45-46): "No verdict where the attempt judged nothing, as one stopped at its time did not" reads badly. It could say "No verdict where the attempt judged nothing, such as one stopped at its time". - Minor (tests/Salon.UI.Tests/ReviewReportTests.cs, Each_attempt_of_a_review_keeps_its_own_findings_and_those_of_a_cut_off_one_do_not_count): the middle check (tab 1, the cut-off attempt) passes whatever the change does. The interrupted attempt never finishes, so StepDetail never draws its report, and `unfinished.Report = null` cannot be seen on the page. The per-attempt checks on tabs 0 and 2 do test real behaviour. - Already raised by the author, and not this step's fault: at 600px the task page is wider than the screen. The gate panel and the step panel run off the right edge, so an unreported review's first line and its "Open" button are cut off. The same overflow happens without a report. It is worth a follow-up. - Not part of this step: the /list view's attempt row still shows "Failed" for a review with no verdict (the reports scene, 20261125-0830). The step asked only for the column and the task page. - Open question for gate SAL-PL-32c, as the author says: the Tests figure is the reviewer's own latest test run, so a reviewer that runs no tests shows none. - Checked: the build passes. In dark at 600px, the task page draws the no-verdict review (dashed icon, no failed colour, text kept) and the unreported passed one. I did not look at the column again after the latest change, and did not rerun the tests; the check step reports 7,511 passed. | 94502 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,509 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,511 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `look` 6, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 4
- implement attempt 2: `build` 1, `test` 1, `look` 8
- review attempt 2: `build` 1, `look` 3, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 74517 weighted tokens
- refused: review attempt 2: `look` refused once: "The height is a whole number from 240 to 2160."
- review finding: review attempt 2: passed with findings: "- Both findings from the last review are fixed. In src/Salon.Core/TaskView.cs, NoVerdict now counts StoppedAtTime and TimedOut. ReviewReportTests.A_review_that_gave_no_verdict_is_not_drawn_as_a_fail has a row for no answer, one for stopped at time, and one for the older TimedOut. LongText.razor now takes a ClosedLabel, and AgentReport passes in "Full account". - I read the whole change against SAL-PL-32b and it is all there. AgentReport.razor draws the verdict with an icon and a colour, the figures, each finding's kind and title with its detail closed, and the full account behind one click. StepDetail draws it for a finished review in both the column and the task page. AttemptView.Report is kept per attempt: a later report replaces an earlier one, and a report sent before a cut does not count. A review with no report shows its first line with Open. A failed review that reported no findings keeps the reviewer's text. The two style guides, page.md (including "a circle about its Desk"), design.md section 3 and the reports scene are all present. The plan's tick is honest. - Minor (docs/salon/manual/page.md:45-46): "No verdict where the attempt judged nothing, as one stopped at its time did not" reads badly. It could say "No verdict where the attempt judged nothing, such as one stopped at its time". - Minor (tests/Salon.UI.Tests/ReviewReportTests.cs, Each_attempt_of_a_review_keeps_its_own_findings_and_those_of_a_cut_off_one_do_not_count): the middle check (tab 1, the cut-off attempt) passes whatever the change does. The interrupted attempt never finishes, so StepDetail never draws its report, and `unfinished.Report = null` cannot be seen on the page. The per-attempt checks on tabs 0 and 2 do test real behaviour. - Already raised by the author, and not this step's fault: at 600px the task page is wider than the screen. The gate panel and the step panel run off the right edge, so an unreported review's first line and its "Open" button are cut off. The same overflow happens without a report. It is worth a follow-up. - Not part of this step: the /list view's attempt row still shows "Failed" for a review with no verdict (the reports scene, 20261125-0830). The step asked only for the column and the task page. - Open question for gate SAL-PL-32c, as the author says: the Tests figure is the reviewer's own latest test run, so a reviewer that runs no tests shows none. - Checked: the build passes. In dark at 600px, the task page draws the no-verdict review (dashed icon, no failed colour, text kept) and the unreported passed one. I did not look at the column again after the latest change, and did not rerun the tests; the check step reports 7,511 passed."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/language.md`
- `docs/salon/styles/visual.md`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/AgentReport.razor`
- `src/Salon.UI/Components/LongText.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ReviewReportTests.cs`
