# What a build or a test run said

## Why

SAL-TK-4 built the tooltip service and then escalated. Its check failed because the UI
test process crashed; every other project passed. That one fact sat in 14,000 characters of
log. The author sent back was given the last 4,000, which were the lower half of a stack
trace, and could not tell a crash from a failed test. The page showed "test: failed" and
the log.

The human, 2026-11-27: "let's consider if we could show more structured output from the
build/test commands (e.g. something better than raw logs)", and then "Yes, we should write
up the structure command input plan".

## Decided

- 2026-11-27, the human: a plan for this is wanted.

- 2026-11-27, the human, on reading the text or having the tools write a file: "having a
  seam where we translate an arbitrary test output (maybe log, maybe trx) into an
  intermediate, well-defined salon test/build report is best". So the report is salon's own
  form, and what a reader reads from is the reader's business: text today, a file later.
- 2026-11-27, the human, on an agent's own call: "we might consider not returning the whole
  log, but giving the agent a way to request the deeper info for a test (maybe just the
  error is enough to diagnose?)". So a call returns the report, and the agent may ask for
  more about one test.

The rest of the shape below is the author's proposal.

## What the code shows

Read 2026-11-28. Items marked "Before A1" were true when this plan was written and are not
now; the rest still hold.

- Before A1: a check is recorded as `CheckResult { Name, ExitCode, Output }`, and an agent's call to
  `build` or `test` as `ToolCallFinished { ExitCode, Output, End, DurationMs }`. Both hold
  the command's whole text and nothing read from it. Still so for the events: the report is
  derived and never recorded (`CommandReport` in `src/Salon.Core/CommandReport.cs`).
- Before C1: `StepDetail.razor` showed a check's output in a `<pre>` and a call's behind
  "Output". Now a check or call with a report shows `ReportView` and the log behind "Log";
  one with no report is drawn as before.
- Before B3: a check step ended with the result "check failed: test", the name alone. Now,
  where the check has a reader that knows the output, the result reads
  "check failed: test: <one line of the report>" (`Driver.cs`, near line 743); with no
  report it is the name alone.
- Before B2: the author sent back was given only the tail of each failed check's output,
  clipped to `PromptBuilder.CheckOutputLimit` (4,000 characters). Now it is given the
  report in full (`ReportText.Full`) where there is one; the tail is still given where
  there is none.
- Before B4: an agent's own call returned the whole output to it (`StepTools`), up to seven
  minutes of log for the suite. Now it returns the report where there is one, and the
  agent asks `report` for more.
- Before A2: `salon.json` gave a check only as a command line. Now a check is a string or
  `{ run, reads }`; a string names no reader. The agents' `test` tool is still a way of
  selecting within the check. Salon's own `docs/salon/salon.json` still gives both checks as
  strings, so no reader is named for this repository (D1).
- Before B3: the task's summary listed each check with its exit code. Now it adds the
  report's line where the summary is written with the configuration and a reader knows the
  output (`SummaryWriter.cs`).

## Proposed shape

**A report beside the log.** When a command ends, its output is read into a report: what
ran, what failed, and where. The log stays in the event as it is; the report is derived
from it. Because it is derived, logs already recorded can be read the same way and nothing
recorded changes.

**What a report holds.**

- How it ended: passed, failed, or **broken off** (the run did not finish: a test process
  crashed, the build could not start, the time limit). Broken off is apart from failed.
- For tests: each project with its counts of passed, failed and skipped and how long it
  took; each failed test with its name, its message, and the first place in its trace that
  is a file of the repository.
- For a build: each error and warning once, with its file, line, code and message.
- When a run broke off: the reason in a line, and the test that was running if the output
  names one.

**The report is the seam.** It is one well-defined form in `Salon.Core`, and everything
past it (the page, prompts, summaries) knows the report and no tool's output. A reader
turns what a command left into a report. The first two read the command's text and are
pure functions in `Salon.Core`; a reader of a file the tool wrote (trx, say) would be given
that file's text by the engine and is the same kind of function.

**Reading is named.** `salon.json` names the reader a command's output is for; where none is named, or
the reader finds nothing it knows, there is no report and the log is shown as today. Two
readers at first, for what this repository runs: `dotnet-build` and `dotnet-test`. Another
toolchain is another reader and one name.

```json
"checks": {
  "build": { "run": "dotnet build", "reads": "dotnet-build" },
  "test":  { "run": "dotnet test",  "reads": "dotnet-test" }
}
```

A check given as a plain string still means what it does today.

**Where the report goes.**

- The page: a check reads as a line ("test: 1 failed of 3,960, 7m"), with its failures
  listed and each opening to its message. The log is behind "Log".
- The author sent back: the report in place of the clipped tail, and the log's tail only
  where there is no report.
- An agent's own call: the report, with each failed test's message, in place of the log.
  The agent may ask for more about one failed test by name and is given its whole message,
  its trace and what it wrote to output; and may ask for the log's tail when there is no
  report or the run broke off.
- The step's result, the task's summary and what the Desk is told: "check failed: 1 test,
  `MachineFeedTests.A_folder…`" in place of "check failed: test".

## What this does not do

- It does not run a check again when its run broke off, nor note a test that fails on one
  run and passes on the next. Both rest on this and are their own decisions.
- It does not change what a command is or how it is run. No logger is added to the command
  line and no file is read from the worktree.

## Open

- Settled by B4: an agent asks for more with a tool of its own, `report`, which runs
  nothing (`ToolCommands.Report`, `StepTools.Report`).
- Settled by the code: a check whose run broke off is not run once more; nothing in
  `Driver.cs` or `StepTools.cs` does so. It stays one of the decisions left to its own plan.

## Status

Built, checked against the code 2026-11-28, but for what is left. A2, B1, B2, B3, B4, C1
and C2 are built and ticked; B4 is the agent's call returning the report, with a `report`
tool for one failed test or the log's tail. A1 is built but one of its words is not true
(below), so it is not ticked. D1 needs the manual and `salon.json`: `salon.json` now gives
`reads` for `build`, `test` and `process`, and `docs/salon/manual/page.md` lists the scene
`failing-checks`, but no concept or part of the manual describes reports or readers. E1 is
the human's. Neither is done.

## Steps

- [ ] **A1** A report and its two readers in `Salon.Core`: `dotnet-test` reads project
      counts, failed tests with message and first repository frame, and a run broken off;
      `dotnet-build` reads errors and warnings once each. Text neither knows gives no
      report. Tested on the recorded outputs of SAL-TK-4 and SAL-TK-5.
      *Differs:* the code is as the step says (`CommandReport.cs`, `DotnetTestReader.cs`,
      `DotnetBuildReader.cs`, `ICommandReader` and `CommandReaders`;
      `tests/Salon.Core.Tests/CommandReaderTests.cs` covers counts, failed tests with the
      first repository frame, a crashed host as broken off, build errors and warnings once
      each, and unknown text giving none). The tests do not run on the recorded outputs of
      SAL-TK-4 and SAL-TK-5: the file's header says those logs could not be read, and the
      outputs in it are written out as realistic captures. The step is ticked when the
      readers are run on those two recorded logs, or when the step is reworded to say what
      was done.
- [x] **A2** `salon.json` takes a check as a string or as `{ run, reads }`, refuses a
      reader it does not know, and writes back the form it was given.
      `SalonConfig.CheckReaders` and `ReaderOf`; parsing and writing in `SalonJson.cs`;
      `tests/Salon.Core.Tests/CheckFormTests.cs` (string or object, form written back,
      unknown reader refused with its name, malformed object refused).
- [x] **B1** `TaskView` carries the report of each check and each `build` or `test` call,
      read from the recorded output with the reader the configuration names.
      `TaskView.CheckReports` (`CheckView`) and `ToolCallView.Report` in `TaskView.cs`,
      when `TaskView.Build` is given the configuration; a call carries a report when it
      completed, or when the reader says the run broke off.
      `tests/Salon.Core.Tests/TaskViewReportTests.cs`.
- [x] **B2** The author sent back after a failed check is given the report; the log's tail
      only where there is none.
      `PromptBuilder.cs` (near line 159), `ReportText.Full`;
      `The_retry_is_given_the_report_in_place_of_the_tail` in
      `tests/Salon.Engine.Tests/CommandReportWordingTests.cs`, and
      `tests/Salon.Core.Tests/PromptTests.cs`. A broken-off report with no reason is not
      used, and the tail is given instead.
- [x] **B3** A check step's result, the task's summary and the Desk's line name what
      failed.
      `ReportText.Line` and `ReportText.Of` (`ReportText.cs`) are used in `Driver.cs` (the
      step's result), `SummaryWriter.cs` (the summary) and `Desk.Report` and the Desk's
      task list in `Desk.cs`; `DeskRoom.ReportTasks` sends `Desk.Report`. Tests in
      `CommandReportWordingTests.cs` and `tests/Salon.Core.Tests/DeskTests.cs`. Note: the
      summary names what failed only where `SummaryWriter` is given the configuration.
- [x] **B4** An agent's own call returns the report in place of the log, and the agent can
      ask for one failed test's whole message, trace and output, or for the log's tail.
      `StepTools.cs`: `Describe` returns the report (`ReportText.Full`) with the call's
      number in place of the log, and the end of the log only where the call was cut short
      or broke off with no reason; with no report it returns the whole output as before.
      `Report` answers the `report` tool: a failed test's whole message, trace and output
      (`ReportText.DetailOf`, `IFailureDetailReader`, `DotnetTestReader`), or with `log`
      the tail of a call's log, even where there is no report. `ToolCommands.Report`,
      `McpToolServer.Report`, and the tool's text in `PromptBuilder.cs` (line 137).
      Tests: `tests/Salon.Engine.Tests/ReportToolTests.cs` (report in place of the log, no
      reader gives the whole output, a stopped call, a test by name and by part of a name,
      a name not in the report refused, `log`, before any call, offered only with `build`
      or `test`), `tests/Salon.Core.Tests/FailureDetailTests.cs`.
- [x] **C1** The page shows a check and a call as a line with its failures, each opening to
      its message, the log behind a disclosure.
      `Salon.UI/Components/ReportView.razor`, `StepDetail.razor` (the check at line 116, the
      call at line 192), `Salon.UI/ReportWords.cs`;
      `tests/Salon.UI.Tests/CommandReportUiTests.cs` (failure with its message in a
      `details`, the log behind "Log", a broken-off run read as broken off, a long list
      cut with "and N more", no report drawn as before).
- [x] **C2** A mock scene has a failed test, a build error and a run broken off.
      The scene `failing-checks` (`Scenes.cs`, `FailingChecks`) with `MockOutput.TestFailed`,
      `BuildFailed` and `TestBrokenOff`; `Each_new_mock_scene_check_parses_to_the_report_it_says`
      in `CommandReportUiTests.cs`. `CLAUDE.md`'s list of scenes does not name it yet (D1).
- [ ] **D1** The manual (`docs/salon/manual/`) and `design.md` describe it; salon's own `salon.json` names its
      readers. Taken up by SAL-PL-25.
- [ ] **E1** (the human) A task on salon with a failing check shows its failures on the
      page.
