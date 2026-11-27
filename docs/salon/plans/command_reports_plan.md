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

- A check is recorded as `CheckResult { Name, ExitCode, Output }`, and an agent's call to
  `build` or `test` as `ToolCallFinished { ExitCode, Output, End, DurationMs }`. Both hold
  the command's whole text and nothing read from it.
- `StepDetail.razor` shows a check's output in a `<pre>` and a call's behind "Output".
- A check step ends with the result "check failed: test", the name alone.
- The author sent back is given the tail of each failed check's output, clipped to
  `PromptBuilder.CheckOutputLimit` (4,000 characters).
- An agent's own call returns the whole output to it (`StepTools`), up to seven minutes of
  log for the suite.
- `salon.json` gives a check as a command line (`"test": "dotnet test"`) and the agents'
  `test` tool as a way of selecting within it. Nothing says what kind of output a command
  writes.
- The task's summary lists each check with its exit code.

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

- How an agent asks for more: another argument to `test` naming a call and a test, or a
  tool of its own. The author leans to a tool of its own, `report`, so that asking never
  runs anything.
- Whether a check whose run broke off should be run once more before the work goes back to
  the author.

## Status

Drafted. Nothing built.

## Steps

- [ ] **A1** A report and its two readers in `Salon.Core`: `dotnet-test` reads project
      counts, failed tests with message and first repository frame, and a run broken off;
      `dotnet-build` reads errors and warnings once each. Text neither knows gives no
      report. Tested on the recorded outputs of SAL-TK-4 and SAL-TK-5.
- [ ] **A2** `salon.json` takes a check as a string or as `{ run, reads }`, refuses a
      reader it does not know, and writes back the form it was given.
- [ ] **B1** `TaskView` carries the report of each check and each `build` or `test` call,
      read from the recorded output with the reader the configuration names.
- [ ] **B2** The author sent back after a failed check is given the report; the log's tail
      only where there is none.
- [ ] **B3** A check step's result, the task's summary and the Desk's line name what
      failed.
- [ ] **B4** An agent's own call returns the report in place of the log, and the agent can
      ask for one failed test's whole message, trace and output, or for the log's tail.
- [ ] **C1** The page shows a check and a call as a line with its failures, each opening to
      its message, the log behind a disclosure.
- [ ] **C2** A mock scene has a failed test, a build error and a run broken off.
- [ ] **D1** `CLAUDE.md` and `design.md` describe it; salon's own `salon.json` names its
      readers.
- [ ] **E1** (the human) A task on salon with a failing check shows its failures on the
      page.
