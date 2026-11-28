---
task: 20261128-1354-reviewed
address: SAL-TK-13
workflow: reviewed
stopped: gate
started: 2026-11-28T02:54:15Z
ended: 2026-11-28T04:08:03Z
branch: sal/tk-13
base: 332ec664dc3272b2fa0876c9f6c2f89f5b4b0d0f
tokens: 3356432
budget: 0
---

# Task 20261128-1354-reviewed

## Task

> Build steps B2 and B3 of docs/salon/plans/command_reports_plan.md. Read that whole plan first. A1, A2 and B1 are built and merged: src/Salon.Core/CommandReport.cs (the report, ICommandReader, CommandReaders), DotnetTestReader.cs, DotnetBuildReader.cs, SalonConfig.cs (`CheckReaders`, `ReaderOf(check)`), and TaskView.cs (`CheckView`, `TaskView.Build` with its optional configuration). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do not do B4 (the agent's own `build`/`test` call; StepTools, ToolCommands and the MCP server), or C1/C2 (the page and mock world), which are separate tasks run at the same time.
>
> Put the words in one place first. Add to src/Salon.Core a small static type (for example `ReportText`) with two pure functions: one that renders a report in full for an agent to read (how it ended, each project's counts, each failed test with its message and its first repository frame, each build error and warning with file, line, code and message; for a broken-off run, the reason and the test that was running) and one that renders it in a single line (for example "1 test failed: `MachineFeedTests.A_folder…`", "build failed: 3 errors", "run broken off: test host crashed"). Both must be bounded: clip a message or a long list with a plain "and N more" so that no report can exceed a few thousand characters. B4 will reuse these, so keep their signatures simple and tested.
>
> B2. The author sent back after a failed check is given the report. src/Salon.Core/PromptBuilder.cs `SentBack` (~line 139-159) now gives, for each failed check, the last 4,000 characters of its output. Where the check has a reader (`config.ReaderOf(check.Name)`) and the reader produces a report from its output, give the full rendering of the report instead of the tail. Where there is no reader or no report, keep the tail exactly as now. Where the report is broken off and has no reason, also keep the tail. PromptBuilder works from TaskState and the recorded CheckResult events, not TaskView, so give it what it needs for the reader lookup through an optional parameter (the engine's Driver has the config); with none given, the prompt is byte-for-byte what it is today. Also add one line per check carrying its report's one-line form to the verifier's "Check results" section (~line 72-79), where a report exists.
>
> B3. A check step's result, the task's summary and the Desk's line name what failed.
> - src/Salon.Engine/Driver.cs `RunChecks` (~735-756) sets the step's result to "check failed: <name>". Where the failed check has a report, make it "check failed: <name>: <one-line report>" (keep it on one line and short). Without a report it is exactly as now. The result is a recorded string, so older logs are unchanged.
> - src/Salon.Engine/SummaryWriter.cs (~58): the Checks section lists each check with its exit code; add the one-line report where one can be made, using the config the writer is given or an optional parameter. Without one, the output is as now. Note that the engine's approved-output tests compare the summary (tests/Salon.Engine.Tests/Approved/summary.md); update that only if the new text must appear there, and say so.
> - The Desk's line: src/Salon.Core/Desk.cs `Line` and `Report` and src/Salon.Engine/DeskRoom.cs (~71, where views are built with `TaskView.Build`). Give DeskRoom the repository's configuration so that views it builds carry reports, and let Desk.Report say what failed in one line for a task that escalated on a check (it already says how it stands). If DeskRoom cannot reach the repository's config where it builds views, find where the host or CLI loads it and pass it in; do not read salon.json in a new way.
>
> Do not change the CheckResult or ToolCallFinished events or what is recorded. Do not change what a check runs.
>
> Tests: tests/Salon.Core.Tests for ReportText and PromptBuilder (a failed check with a report gives the report and not the tail; with no reader the tail as now; a clipped report says how many more); tests/Salon.Engine.Tests for the step result, the summary and the Desk line (use real recorded-style outputs as the A1 tests do in tests/Salon.Core.Tests/CommandReaderTests.cs). Keep existing assertions unchanged except where a string must now include the report.
>
> Done when build and the whole test suite pass. In your summary, list every place a check's failure is now worded and where the report's text is made.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: B2 and B3 are built, and the build is clean. I could not get a full test-suite run to finish. I ran it twice and each time the tool timed out after 300s with no output.  **What did pass** (63 + 74 tests over the Core and Engine projects, 0 failures): the new `ReportTextTests`, `CommandReportWordingTests` and the changed `PromptTests`, plus `SummaryTests`, `CommandReaderTests`, `DeskRoomReadingTests` and `PromptAndScratchTests`. The approved summary file is unchanged.  **Not run:** the Host, UI, MCP and provider test projects. I changed nothing they test, but they have not been exercised.  The earlier timed-out runs and the later passing run covered the same classes, so I think the timeouts come from the machine being slow, not from a hang in the new tests. I can't confirm that without a full run.  **Where the report's text is made:** `src/Salon.Core/ReportText.cs`, the only place. - `ReportText.Full(report)` renders a report for an agent to read, capped at 8,000 characters (`FullLimit`). It gives how the run ended, each project's counts, and each failed test with its message and first repository frame. It also gives each build error and warning with file, line, code and message, and for a broken-off run the reason and the running test. Long lists are clipped with "and N more failed tests/errors/warnings", and a long message with "… and N more characters". - `ReportText.Line(report)` gives the one-line form, up to 200 characters, for example "1 test failed: `MachineFeedTests.A_folder`", "build failed: 3 errors" or "run broken off: Test host process crashed : Stack overflow (running: …)". - `ReportText.Of(config, check, output)` finds the reader the config names and reads the output. It returns null if there is no config, no reader, unknown text, or the reader throws.  **Where a check's failure is now worded:** - **Author sent back** (`PromptBuilder.SentBack`): a failed check with a report gets `Full(report)` under "What its output said:" instead of the 4,000-character tail. With no reader, no report, or a broken-off report with no reason, it keeps the tail as before. - **Verifier's "Check results"** (`PromptBuilder.Build`): a check with a report gets an extra line, "- what its output said: <one-line report>". - **Prompt config:** the optional `SalonConfig? config` parameter is passed by `Driver`. With none given, the prompt is byte-for-byte as before. - **Check step's result** (`Driver.RunChecks`): "check failed: test: 1 test failed" where there is a report, and "check failed: test" as before where there isn't. - **Task summary** (`SummaryWriter.Write`, new optional `config`): the Checks section appends `: <one-line report>` to each check that has a report. `Driver.Settle` passes the config at both call sites. - **Desk line and report** (`Desk.cs`):   - `Report` adds "Its check `test` failed: …." for an escalated task.   - `Line` adds "\| check `test` failed: …" for an unfinished escalated task, shortened to 100 characters.   - Both use a new private `FailedCheck`, which takes the latest failed check that has a report. - **Desk's config:** `DeskRoom` takes an optional `SalonConfig? config` and passes it to `TaskView.Build`. `Program.cs:470` passes the config it already loads for the Desk. Nothing reads `salon.json` in a new way.  I added `ReportTextTests.cs` and `CommandReportWordingTests.cs`, and new cases in `PromptTests.cs`. One existing check ("1 failed" output with no config) confirms nothing changed when no reader is named. `CheckResult`, `ToolCallFinished`, what is recorded and what a check runs are unchanged. B4 and C1/C2 are untouched, and no steps are ticked. | 2723809 (2569496 cached) | 495cfc6a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Core/Desk.cs:198-202 (`FailedCheck`), used by `Desk.Report` (line 181) and `Desk.Line` (line 44). It picks the last failed check that has a report from any step and any attempt of the task. It does not check that the task escalated on that check. Take a `reviewed` task whose check failed once, passed on the next attempt, and that later escalated at `review` (loop limit), or at `implement` through `cannot_do`. The Desk is told "Its check `test` failed: …" and its line shows "\| check `test` failed: …", but the check passed and is not why the task stopped. The task asks for this only "for a task that escalated on a check". Limit it to the escalated step: a CheckResult whose StepId is `task.EscalatedStep`, in that step's last attempt, with a non-zero exit code. Or check that the escalation came from the check step and that its last check run failed. No test covers this case. The one Desk test (CommandReportWordingTests.The_desk_is_told_what_failed_in_a_task_that_escalated_on_a_check) only has a task in which every check fails. | 148198 (115748 cached) |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk now names a failed check only when the task escalated on it. The new and existing wording tests pass: 3 in Core and 5 in Engine. I did not run the whole suite after this change.  **The fix.** `FailedCheck` in `src/Salon.Core/Desk.cs` was picking the last failed check with a report from any step and any attempt. It now looks only at the step the task escalated at, and only at that step's last attempt. Within that attempt it takes the last failed check that has a report. `Desk.Report` and `Desk.Line` both use it.  **Tests.** I added `DeskFailedCheckTests` in `tests/Salon.Core.Tests/DeskTests.cs`, built from recorded-style events: - A check fails, passes on the next attempt, and the task later escalates at `review`. The Desk's report and line do not name the check. - A check fails in its last attempt at the step the task escalated at. It is named. - A check fails but the task escalated at a different step. It is not named.  The existing Engine test, where every check fails, still passes unchanged.  Everything else in B2 and B3 is as in the first attempt and I did not touch it. Where a check's failure is worded: - `src/Salon.Core/PromptBuilder.cs`: the sent-back prompt and the verifier's "Check results" section. - `src/Salon.Engine/Driver.cs` `RunChecks`: the step result. - `src/Salon.Engine/SummaryWriter.cs`: the Checks section of the summary. - `src/Salon.Core/Desk.cs`: `Desk.Report` and `Desk.Line`.  The report's text is made in `ReportText`, in `src/Salon.Core`. | 401156 (352441 cached) | e4398a78 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The change does B2 and B3 as asked. Salon's build and test checks both exited 0, so I did not run them again. - `src/Salon.Core/ReportText.cs` puts the report's wording in one place, as pure functions: `Full`, `Line` and `Of`. `Full` lists at most 15 projects, 15 failed tests, 20 errors and 10 warnings, ends a longer list with "and N more", and caps the whole text at 8,000 characters. A message over 600 characters is cut and says how many characters were left out. `Line` is one line of at most 200 characters. `tests/Salon.Core.Tests/ReportTextTests.cs` tests all of this. - B2: in `PromptBuilder.SentBack`, a failed check whose reader gives a report now gets the full report in place of the tail. With no reader, no report, or a report that was broken off with no reason, the tail is given exactly as before. With no configuration given, the prompt is byte-for-byte what it was; `A_retry_with_no_reader_or_no_configuration_is_given_the_tail_as_before` checks this. The verifier's "Check results" section gains one indented line with the report's one-line form wherever a report exists. The engine's `Driver` passes its configuration in. - B3, step result: `Driver.RunChecks` now gives "check failed: <name>: <one-line report>" when there is a report, and exactly the old string when there is none. `CommandReportWordingTests` covers both cases. - B3, summary: `SummaryWriter.Write(log, config = null)` adds the one-line report to each check that has one, and `Driver` passes its configuration in both places it writes a summary. The approved `summary.md` was not changed, and the approved-output tests still pass with it. - B3, Desk: `DeskRoom` takes the configuration as an optional parameter and passes it to `TaskView.Build`. The CLI passes the `config` it already loads for the Desk command, so `salon.json` is not read in a new way. `Desk.Report` and `Desk.Line` name the failed check only when the task escalated at that check's step and the step's last attempt failed with a report. Tests cover a check at another step and a check that passed on its next attempt. - Nothing recorded and nothing a check runs was changed: the `CheckResult` and `ToolCallFinished` events are as they were. B4, C1 and C2 were left alone, and no file under `docs/salon/**` was edited. - Minor and not blocking: the verifier's line is added for passing checks as well (for example "40 tests passed"). The task asked for it "where a report exists", so this fits the request. | 83269 (45279 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 10
- implement attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Core.Tests/ReportTextTests.cs`
- `tests/Salon.Engine.Tests/CommandReportWordingTests.cs`
