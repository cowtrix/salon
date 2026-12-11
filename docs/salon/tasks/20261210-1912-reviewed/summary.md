---
task: 20261210-1912-reviewed
address: SAL-TK-274
workflow: reviewed
steps: SAL-PL-25j
stopped: reviewed
started: 2026-12-10T08:12:39Z
ended: 2026-12-10T08:23:47Z
branch: sal/tk-274
base: 8b1526f50d90cadc2fd7acaeabdb39286d0122f0
tokens: 408951
by-model: claude-opus-5-5=129140, claude-sonnet-5-5=150671
budget: 0
---

# Task 20261210-1912-reviewed

## Task

> Describe check reports and readers in the manual. This is a docs change to `docs/salon/manual/workflows.md` only. No part of `docs/salon/manual/` describes them now.
>
> Read for the facts, and describe what the code does rather than what a design says:
> - `src/Salon.Core/CommandReport.cs`: what a report holds, and the readers there are (`CommandReaders`).
> - `src/Salon.Core/DotnetBuildReader.cs` and `DotnetTestReader.cs`: what each reader takes from the output.
> - `src/Salon.Core/SalonJson.cs` and `SalonConfig.cs`: how a command in `salon.json` names a reader with `reads`, and what is refused.
> - `docs/salon/salon.json`: this repository's own use of `reads`, for an example.
> - The code that runs checks and the `build`, `test` and `report` tools (search for the uses of `CommandReaders` and `CommandReport`): what an agent is given, with a report and without one (no reader named, or a reader that does not know the output).
> - `docs/salon/design.md` already describes report readers; read it for background only and do not change it.
>
> Wanted in the manual:
> - what a report holds;
> - which readers there are;
> - how `reads` names a reader for a command in `docs/salon/salon.json`;
> - what an agent is given where there is no report.
>
> Write it as part 2 of `docs/salon/styles/language.md` asks for documents: plain sentences, subject first, no word left out. `workflows.md` already mentions `build`, `test` and `report`; fit the new part with that text and do not repeat it.
>
> Done when: `workflows.md` states the four things above, each one true of the code as it stands. Where the code and `design.md` differ, the manual follows the code, and your closing account says where they differ.
>
> The step's line, as the user approved it: **Manual: check reports.** `docs/salon/manual/workflows.md` describes check reports and readers as `src/Salon.Core/CommandReport.cs` and the configuration code read them: what a report holds, which readers there are, how `reads` names a reader for a command in `docs/salon/salon.json`, and what an agent is given where there is no report.
>
> This is step SAL-PL-25j of the plan in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The new "Check reports" section is written in `docs/salon/manual/workflows.md` and `SAL-PL-25j` is ticked. This is my closing account.  **What the section covers** - What a report holds, and the size limits on the text an agent reads. - The two readers, `dotnet-build` and `dotnet-test`. - How `reads` names a reader in `docs/salon/salon.json`, with this repository's checks as the example, and what is refused. - What a `build`, `test` or `report` call gives with and without a report. - What authors, reviewers, mends and plan owners are told about a failed check.  **Where the code and `docs/salon/design.md` differ** (the manual follows the code; I did not change `design.md`): 1. **Work sent back:** `design.md` says the author is given the failed check's report, or the tail of the log where there is none. The code gives the report plus the start and end of the output. Without a report it gives the start and end alone. 2. **Broken-off runs:** `design.md` says a check whose run broke off is not run again, under "Not built". `CheckFaults.cs` now classes such a run as a fault, which salon can run again. 3. **Recording:** `design.md` says a report is never recorded. For a check that fails on a plan's branch, salon does record the report's full and short text in the plan's log (`FailureReport`).  I read these facts from the code and ran no build or tests, since only a Markdown file and the plan's tick changed. | 121076 | 449a22ee |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - docs/salon/manual/workflows.md, section 'Naming a reader': the text says "This repository's checks, without their `ignores`:", but the example shows only `build` and `test`. `docs/salon/salon.json` has a third check, `process` (`"reads": "dotnet-test", "landing": true`), so the sentence is untrue as written. Fix it one of two ways: add `process` to the example (leaving out its `ignores`), or reword the lead-in to something like "Two of this repository's checks, without their `ignores`:". - docs/salon/manual/workflows.md, section 'Where there is no report', the paragraph on failed checks: "Where the check was run twice, each run's output has half of those limits" comes right after the sentences on authors, reviewers, mends and owners, so it reads as if it covers all of them. The code halves the limits only for a plan's branch, in `FailedCheckText.Told`, which is used by `ForMend` and `ForOwner`. An author or reviewer is told one run's output through `FailedCheckText.OfStep`, at the full 2,000 and 4,000 characters. Say that the halving applies to a mend and to a plan's owner only. - Checked against the code and found true: what a report holds (`CommandReport.cs`); the full report's limits of 8,000 characters, 15 projects, 15 failed tests, 20 errors and 10 warnings (`ReportText`); the two readers and when each says a run was broken off (`DotnetBuildReader`, `DotnetTestReader`); that only `dotnet-test` implements `IFailureDetailReader`; how `reads` is parsed and refused, with the name matched case-sensitively and the refusal listing the readers (`SalonJson.CheckForms`, `CommandReaders.Find`); that a `build` or `test` call is read by its check's reader whatever command it runs, and has no report without such a check (`StepTools.ReportOf`); the output clipped to 20,000 characters, the first 2,000 and the last 18,000 (`ToolProcess`); the 4,000-character tail of a stopped call and of `report` with `log` (`CheckOutputLimit`); how `report` picks a call; the 2,000/4,000 and 500/1,500 characters of output and the brief report of at most 4,000 (`FailedCheckText`, `ReportText.Brief`); that a report saying 'passed', or giving no reason for breaking off, is left out (`FailureReport.Of`); and the one-line report for each passed check given to a reviewer (`PromptBuilder`). - Ticking SAL-PL-25j in the plan document is right once the two findings above are fixed. The closing account should still say where the manual differs from `design.md`; I did not check that account against `design.md`. | 151108 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed both review findings in `docs/salon/manual/workflows.md`. I ran no build or tests, because this change is to documentation only.  - **The example:** its lead-in now reads "Two of this repository's checks, without their `ignores`:". - **Halved output limits:** the text now says they apply only to a mend and a plan's owner, where a check on a plan's branch was run twice. I checked this against `src/Salon.Core/FailedCheckText.cs`.  Step `SAL-PL-25j` was already ticked, so `plan_step` refused a second tick and nothing changed there.  The new section covers what a report holds, the two readers, how `reads` names one, and what an agent is given with no report.  **Where `design.md` differs from the code** (its paragraph "Built 2026-11-28", about line 858). The manual follows the code, and I left `design.md` unchanged.  - **Recording:** `design.md` says a report is never recorded and the events keep the whole output. When a check fails on a plan's branch, the code also records the report's text, and the plan's log may keep only the start and end of the output. - **What a failed check tells:** `design.md` says the author is given the report, or the tail of the log where there is none. The code gives the report followed by the start and end of the output, or the start and end alone. - **Broken-off runs:** `design.md` says a run that broke off is not run again. `src/Salon.Core/CheckFaults.cs` now treats most such runs as faults, which are run again. A test run broken off because the build failed counts as one only if the build crashed.  `design.md` should be updated on those three points. | 29595 | 76d213f2 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The new section `## Check reports` in `docs/salon/manual/workflows.md` covers the four things the step asks for: what a report holds, which readers there are, how `reads` names a reader, and what an agent is given where there is no report. - Every claim was checked against the code, and each one matches. The report's fields match `src/Salon.Core/CommandReport.cs`. The display limits (8,000 and 4,000 characters; 15 projects, 15 failed tests, 20 errors, 10 warnings) match `ReportText.cs`. The readers' broken-off cases match `DotnetBuildReader.cs`, `DotnetTestReader.cs` and `CheckOutput.StopOf`. Only `dotnet-test` gives one failed test's detail, through `IFailureDetailReader`. - The `reads` rules match `SalonJson.cs:476-519`. A null `reads` is accepted, and a value that is not a string is refused. An unknown name is refused, compared with its case, and the refusal lists the readers. `ReportText.Of` finds the reader through `SalonConfig.ReaderOf`. The example matches the `build` and `test` checks in `docs/salon/salon.json`, with `ignores` left out as the text says. - The account of tool calls matches `StepTools.ReportOf`, `Describe` and `Report` (`StepTools.cs:547-679`). The output is cut to its first 2,000 and last 18,000 characters (`ToolProcess.OutputLimit` and `OutputHead`). A stopped call, or a report with no reason for breaking off, is followed by the last 4,000 characters (`PromptBuilder.CheckOutputLimit`). How `report` chooses a call, and what it refuses, also match. - The account of failed checks matches `FailedCheckText.cs` and `FailureReport.Of`. That covers the 2,000 and 4,000 characters for authors, reviewers and mends, the 500 and 1,500 for owners with the brief report, half limits for each of two runs, and leaving out a report that says the run passed or gives no reason. The one-line report a reviewer is given for a passed check matches `PromptBuilder.cs:201-203`. - A small gap with no effect on readers: for a failed check on a plan's branch, `FailedCheckText.Said` can also show a legacy `Errors` text where there is no report. Only plan logs written before reports were recorded have that text, so 'those characters alone' holds for current runs. - The tick of SAL-PL-25j in the plan's document is right: the step was built whole by a change to `workflows.md` alone. `design.md` was not changed, as the task asked. This review cannot see the author's closing account, so it could not check that the account says where the code and `design.md` differ. | 107172 |  |

## Texts that judged

- review attempt 2: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,799 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,799 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1
- implement attempt 2: none carried out, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `plan_step` refused once: "Step j is ticked already."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 29595 weighted tokens
- review finding: review attempt 2: passed with findings: "- The new section `## Check reports` in `docs/salon/manual/workflows.md` covers the four things the step asks for: what a report holds, which readers there are, how `reads` names a reader, and what an agent is given where there is no report. - Every claim was checked against the code, and each one matches. The report's fields match `src/Salon.Core/CommandReport.cs`. The display limits (8,000 and 4,000 characters; 15 projects, 15 failed tests, 20 errors, 10 warnings) match `ReportText.cs`. The readers' broken-off cases match `DotnetBuildReader.cs`, `DotnetTestReader.cs` and `CheckOutput.StopOf`. Only `dotnet-test` gives one failed test's detail, through `IFailureDetailReader`. - The `reads` rules match `SalonJson.cs:476-519`. A null `reads` is accepted, and a value that is not a string is refused. An unknown name is refused, compared with its case, and the refusal lists the readers. `ReportText.Of` finds the reader through `SalonConfig.ReaderOf`. The example matches the `build` and `test` checks in `docs/salon/salon.json`, with `ignores` left out as the text says. - The account of tool calls matches `StepTools.ReportOf`, `Describe` and `Report` (`StepTools.cs:547-679`). The output is cut to its first 2,000 and last 18,000 characters (`ToolProcess.OutputLimit` and `OutputHead`). A stopped call, or a report with no reason for breaking off, is followed by the last 4,000 characters (`PromptBuilder.CheckOutputLimit`). How `report` chooses a call, and what it refuses, also match. - The account of failed checks matches `FailedCheckText.cs` and `FailureReport.Of`. That covers the 2,000 and 4,000 characters for authors, reviewers and mends, the 500 and 1,500 for owners with the brief report, half limits for each of two runs, and leaving out a report that says the run passed or gives no reason. The one-line report a reviewer is given for a passed check matches `PromptBuilder.cs:201-203`. - A small gap with no effect on readers: for a failed check on a plan's branch, `FailedCheckText.Said` can also show a legacy `Errors` text where there is no report. Only plan logs written before reports were recorded have that text, so 'those characters alone' holds for current runs. - The tick of SAL-PL-25j in the plan's document is right: the step was built whole by a change to `workflows.md` alone. `design.md` was not changed, as the task asked. This review cannot see the author's closing account, so it could not check that the account says where the code and `design.md` differ."

## Files reported changed

- `docs/salon/manual/workflows.md`
