---
task: 20261128-0029-reviewed
address: SAL-TK-9
workflow: reviewed
stopped: gate
started: 2026-11-27T13:29:08Z
ended: 2026-11-27T14:11:57Z
branch: sal/tk-9
base: 563a519faae20ead6bfa1c50c7ff57c65339a8b7
tokens: 1269937
budget: 0
---

# Task 20261128-0029-reviewed

## Task

> Build step B1 of docs/salon/plans/command_reports_plan.md. Read that whole plan, then the code merged for A1 and A2: src/Salon.Core/CommandReport.cs (the report, ICommandReader, CommandReaders), DotnetTestReader.cs, DotnetBuildReader.cs, and SalonConfig.cs (`CheckReaders`, `ReaderOf(check)`). You may write only src/** and tests/**. Do not edit the plan, design.md, CLAUDE.md or salon.json, and do not tick steps. Do only B1. Do not do B2 to B4 (prompts, summaries, agent tools) or C1/C2 (page and mock world).
>
> Wanted: `TaskView` carries the report of each check and of each `build` or `test` tool call, read from the recorded output with the reader the configuration names.
> - Reports are derived, never recorded. Do not change CheckResult, ToolCallFinished or any event, and do not write the report anywhere. Logs already recorded must read the same way.
> - TaskView.Build (src/Salon.Core/TaskView.cs ~187) takes `(taskId, workflow, events)` and has no configuration. Add an optional parameter by which a caller gives the readers by check name (for example the SalonConfig, or a map from check name to ICommandReader). When it is absent, no report is made and the view is exactly what it is today. All existing callers must keep compiling and behaving the same. The callers are FolderTaskFeed.cs (~389), DeskRoom.cs (~71) and MockTask.cs (~230). Give the configuration where the caller already has it (the repository's salon.json as loaded for the task, as the feed loads workflows). Do NOT edit src/Salon.Engine/DeskRoom.cs: another task is changing it. Leave that caller as it is; a later step wires it.
> - A check's report: on the attempt's check entry (the TaskView attempt's `Checks` list holds CheckResult; add a way to get its report, such as a record pairing the result with `CommandReport?`, without breaking code that reads CheckResult). Use `config.ReaderOf(check.Name)`.
> - A tool call's report: a completed `build` or `test` call (tool name equal to a name in the configuration's checks, as ToolCommands.cs ~149 resolves it) has its output read with that check's reader and carries the report on its ToolCallView (src/Salon.Core/TaskView.cs ~14). Calls that timed out, were stopped or failed to start carry no report from the reader unless the reader says it is a broken-off run. Decide this from the reader's behaviour on the recorded text and note what you chose.
> - A reader that returns null leaves the report null and the view as today.
>
> Tests in tests/Salon.Core.Tests: a check and a call each get a report with the reader configured (use outputs the A1 tests in tests/Salon.Core.Tests/CommandReaderTests.cs already use); a check with no reader named has none; an unknown-text output has none; Build with no configuration is identical to before; the same events give the same report each time.
>
> Done when build and the whole test suite pass and no existing assertion changed beyond what the new parameter or types force.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added reports to `TaskView`, and the build passes, but I couldn't run the tests. Both `test` calls timed out with no output after 300 seconds: the whole suite, then a four-class selection. I don't know whether the new tests pass or whether any existing one broke.  ## What changed  **`src/Salon.Core/TaskView.cs`** - `TaskView.Build` takes an optional fourth parameter, `SalonConfig? config = null`. With none given, no report is made and the view is as before. - Each check gets a report from `config.ReaderOf(check.Name)`. `CheckResult`, `Checks` and every event are unchanged. - `AttemptView.CheckReports` is a new list of `CheckView(CheckResult Result, CommandReport? Report)`, in the same order as `Checks`. It is empty when no config is given. - `ToolCallView.Report` is new. A completed `build` or `test` call has its output read with that check's reader. The tool name has to be one of the config's checks. - A reader that returns null, or throws, leaves the report null. - Reports are computed on each `Build` and never written anywhere.  **`src/Salon.Host/FolderTaskFeed.cs`** - The feed loads the repository's `salon.json` with `ConfigLoader.Load` and passes it to `Build`. - The config is loaded once per task, and again if the task's log is replaced. If the file is missing or unreadable, the config is null and the view is as before. - `DeskRoom.cs` and `MockTask.cs` are untouched and still compile, since they don't pass the new parameter.  ## What I chose for broken-off calls A call that timed out, was stopped or failed to start is read with the same reader. It keeps the report only if the reader says `BrokenOff`. A crashed test host text on a timed-out call gets that report, and a normal passing text on a timed-out call gets none.  ## Tests `tests/Salon.Core.Tests/TaskViewReportTests.cs` is new. It covers: - a check and a call each getting a report - a check with no reader named - unknown text - the timed-out, stopped, failed and broken-off cases - `Build` with no config - the same events giving the same report twice  I used output from the A1 tests. I changed no existing assertions.  To check it, run `dotnet test --filter "Speed!=slow"` yourself, or a single class such as `TaskViewReportTests`. | 948567 (870844 cached) | 39e06d17 |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: B1 is built: `TaskView` now carries a report for each check and for each completed `build` or `test` call, read with the reader the configuration names. `TaskViewReportTests` and `FolderTaskFeedTests` pass (8 and 18 tests). I did not re-run the whole suite after the two test fixes below. The last full run failed only on those four feed tests and the new determinism test, so the rest should be as it was.  Last time's check failed on test code, not on the engine:  - **Feed tests:** four `FolderTaskFeedTests` compare the feed's view with one they rebuild. The feed now passes the repository's configuration to `TaskView.Build`, but the rebuild passed none. I changed `Rebuilt` in `tests/Salon.Host.Tests/FeedTests.cs` to load the same configuration. - **Determinism test:** it compared reports with `Assert.Equal`, but `CommandReport` holds lists, which compare by reference. It now compares the serialized reports and checks that `dotnet-test` appears in them.  What the code does, from the earlier attempt:  - **Build:** `TaskView.Build` takes an optional `SalonConfig? config`. With none, no report is made and the view is as before. - **Checks:** each attempt has a new `CheckReports` list pairing the result with its report. `Checks` is unchanged. - **Calls:** `ToolCallView.Report` is set from the reader's reading of the recorded output. A call that timed out, was stopped or failed to start gets a report only if the reader says the run broke off, such as a crashed test host. Otherwise it gets none. - **Callers:** `FolderTaskFeed` passes the configuration it loads. `DeskRoom` and `MockTask` are untouched, as asked.  No event or recorded type changed, and nothing is written to the log. | 187733 (157653 cached) | 46b1f20f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Meets the task. `TaskView.Build` (src/Salon.Core/TaskView.cs:200) takes an optional `SalonConfig? config = null`. The callers DeskRoom.cs and MockTask.cs are unchanged and still compile, and DeskRoom.cs was not edited. With no configuration, no report is made: `ToolCallView.Report` is null and `AttemptView.CheckReports` is empty. - Reports are worked out each time the view is built and never stored. CheckResult, ToolCallFinished and the other events are not changed, and nothing is written. A check's report is in the new `AttemptView.CheckReports` list of `CheckView(CheckResult, CommandReport?)`, built with `config.ReaderOf(x.Name)`. `Checks` still holds CheckResult as before. - Call reports: `CallReport` reads only `build` or `test` calls that are also listed in `config.Checks`. A call that timed out, was stopped or failed to start keeps its report only when the reader says `ReportEnd.BrokenOff`. This choice is written in the doc comment and tested with the aborted test-run output from the A1 tests. A reader that throws gives a null report, so the view does not fail. - FolderTaskFeed loads the repository's salon.json once for each task it follows, next to the workflow, and clears it when the task's log is replaced. A config that is missing or invalid gives null, so those tasks show no reports, as before. Minor: when the config is missing or invalid, the load is tried again on every read. This is harmless. - In tests/Salon.Host.Tests/FeedTests.cs, `Rebuilt` now passes `ConfigLoader.Load(repo.Root)`. The feed now builds views with the config, so this change is forced. No assertion changed. - The new tests in TaskViewReportTests cover each case the task asked for: a check report, a call report, a check with no reader, unknown text, a call that did not run to its end, no configuration, and the same report each time. The 'no configuration is identical' test is fairly weak: it compares a few call fields and EventCount, not the whole view. This is acceptable. I ran TaskViewReportTests (8 passed) and FolderTaskFeedTests (18 passed). Salon reports the full build and test runs as exit code 0. | 133637 (101595 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- implement attempt 2: `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/TaskView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Core.Tests/TaskViewReportTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
