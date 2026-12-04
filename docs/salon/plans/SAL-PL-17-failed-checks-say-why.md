# A failed check says why

What this is for. The person, 2026-12-04, of a review of where salon needs improvement: "I think all of these
are worth doing", then "Let's start item 2 planner". The request: "Write a plan by which a check that fails says
why, and a fault in the process tier is found before a plan's landing." The person has since left a process-tier
fault to be found by the landing (choice 65, under "Decided"), so nothing in this plan runs the tier earlier.

Territory: src/**, tests/**, docs/salon/design.md

## What is there already

- **Running a check.** `CheckRuns.RunAsync` (`src/Salon.Engine/PlanBranches.cs`) claims the machine, then runs the
  command with no cut of its output. The limit is `checkTimeoutMinutes` (`SalonConfig`, 60 where unset) and counts
  from the command's start, not from the wait in the queue. A run that passes it is killed, gets exit code -1, and
  has "[The check was stopped after N minutes.]" added at its end.
- **What is kept.** A task's check step records the whole output (`CheckResult`, `Driver.RunChecks`). A run on a
  plan's branch or for a landing keeps only the last 4,000 characters (`PlanTasks.OutputKept`, in
  `PlanBranches.RunInWorktreeAsync` and `Driver.CheckPlanBranchAsync`).
- **What is told.** A mend is given the last 3,000 characters (`PlanScheduler.FixText`). The plan's owner is given
  the last 1,500 (`OwnerNews.Printed`). An author sent back is given the report where there is a usable one, else
  the end (`PromptBuilder.SentBack`). `CutText` (`ToolProcess.cs`) already keeps a start and an end.
- **Reports.** `ReportText.Of` reads a check's output with `DotnetTestReader` or `DotnetBuildReader` into a
  `CommandReport` (end Passed, Failed or BrokenOff; failed tests; errors; reason; running test). The test reader
  does not read salon's time-limit line, so by its code a stopped run whose finished projects all passed can read as
  Passed. `StepTools.ReportOf` guards tool calls against this; checks have no such guard.
- **Crashes.** `DotnetBuildReader` calls a build broken off for a crash only where it printed no coded error.
- **Plan branch checks.** After a task merges (`Driver.CheckPlanBranchAsync`, the checks of the task's workflow),
  after main is taken in (`PlanBranches.CheckAsync`), for a landing (`CheckLandingAsync`) and on `salon plan
  recheck` (`PlanRechecks.cs`, the user's move only). Checks with `ignores` are carried (`PlanCarry.cs`) after main
  is taken in and for a landing. A run stops at its first failure. The runs of `PlanBranches.CheckAsync` and
  `CheckLandingAsync` watch the branch and stop when it moves; the run after a task's merge
  (`Driver.CheckPlanBranchAsync`) does not: it runs to the end and records `Overtaken`.
- **Selecting tests.** `ToolCommands.Plan` (`ToolCommands.cs`) builds a `test` call's command: each name becomes
  `tools.test.each` with `{name}` replaced, the results are joined by `tools.test.join`, and salon quotes the whole
  in place of `{selection}` in `tools.test.selected`. A name is letters, digits, '.' and '_', and at most 20 are
  taken. In `docs/salon/salon.json` `each` is `FullyQualifiedName~{name}` and `join` is `|`.
- **Tiers.** In `docs/salon/salon.json` the `test` check excludes the process, slow and live tiers; `process` runs
  only for a landing, with `-m:1`. Tests are marked `[Trait("Tier", "process")]`.
- **Times.** `command-runs.json` (`CommandRuns`, `MeasuredClaims.Record`) holds duration, memory and processor time
  of the last five completed runs of each check.

## What the landings cost

From Friction in the plan runs and the two task summaries:

| Plan | What failed for the landing | Cause, as recorded | Mend |
|---|---|---|---|
| SAL-PL-1 | 2 of 325 Host tests | timing under load | SAL-TK-92, 227,852 tokens (also found a real race) |
| SAL-PL-6 | process stopped at 60 min; build crashed twice | limit; likely compiler crash | SAL-TK-116, 24,359 tokens, declined |
| SAL-PL-7 | process stopped at 60 min | tests waiting in the machine's queue behind the landing check | SAL-TK-115, 64,129 tokens, declined |
| SAL-PL-8 | 1 of 611 Engine tests | a race in reading output, under load | SAL-TK-129, 49,945 tokens |

By these records none of the process-tier failures was clearly a task breaking a test that its changed files point
to. This plan's worth is in saying why, naming hangs and handling faults.

## Decided

- The person, 2026-12-04: "I think all of these are worth doing", "Let's start item 2 planner".
- The person, 2026-12-02, after a compiler crash in SAL-TK-106: "I think such an infrastructure failure in the
  check step should be escalated, not sent back to the implementer".
- The person, 2026-11-29, "Your recommendations sound reasonable", accepting that "A task's `test` check is the
  first tier. The process tier is run by hand before `salon install`, until a workflow can name a second check for
  its last step."
- cowtrix, 2026-12-04, choice 64, one rerun before anyone is told: option a, "One rerun, recorded and shown". A
  broken-off run is run once more on the same commit; where only a few named tests failed, those alone are run
  again. Both runs are kept, and a pass the second time is said as "failed, then passed unchanged" to the owner, on
  the page and in a list of flaky tests. Never a second rerun.
- cowtrix, 2026-12-04, choice 65, how a process-tier fault is found before the landing: option d, "Leave it to the
  landing". Nothing new runs earlier. The words given: "By the plan's own reading, none of the four landing failures
  was a task breaking a test its changed files point to. The faster-test steps of test_tiers_plan.md would do more
  for landings."
- cowtrix, 2026-12-04, choice 66, the hang dump: option a, "Add --blame-hang to the command". The person adds
  `--blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` to the `process` check, and it applies to every
  run of the check.
- cowtrix, 2026-12-04, choice 67, what a check's time limit is measured from: option a, "Fixed limit, slowness
  said". The limit stays as set, and salon's report of a time-out says the limit and how long the check's recent
  completed runs took.
- cowtrix, 2026-12-04, choice 124, how a compiler crash or short memory is told from a real failure: option a,
  "Patterns built into salon". Nothing is set up; a new kind of crash needs a change to salon, and other toolchains
  get none.

## The author's choices

- **Start and end are kept.** A failed run on a plan's branch keeps 4,000 characters of start and 8,000 of end, cut
  by one function. Rests on SAL-TK-116, which needed the start, and on test summaries being at the end.
- **The report comes first.** Mend, owner and sent-back author get what the report says (failed tests by name, or
  why it broke off), then start and end. The owner gets less of each than a mend, since owner turns are costly.
- **What counts as a fault.** The time limit; a report that ends BrokenOff; a build whose output has a crash line
  (an unhandled exception, "Process terminated.", out of memory, a build node that exited early) even beside coded
  errors. A failure of a few named tests is not called a fault until they pass unchanged. Nothing else is guessed.
  The crash lines are built into salon (choice 124).
- **What keeps a rerun from hiding a fault.** One rerun and no more. Named tests are rerun alone only where the run
  was complete, at most 5 failed, and none is in a test class named after a changed file (`FooTests` for `Foo.cs`).
  Both runs' output is kept, and every pass on the second run is said and listed.
- **Which near steps are taken up.** From `open_steps_triage.md` "To take up": of group 3, R6 of
  `desk_and_dogfooding_plan.md` (step f), for tests that passed unchanged on a rerun or on the next check. **Not
  taken:** R5 (times across tasks; step a only quotes what `command-runs.json` holds), R7, and of group 6 A4 and D1
  to D5 of `test_tiers_plan.md`. A4 and D1 to D5 would shorten the process tier and lessen load flakes; they are
  worth doing and are a plan of their own.
- **`checks_that_fail_unfairly_plan.md`.** Steps d and e build a narrow part of its proposal A (a third outcome,
  fault) and the 2026-12-02 decision. Its proposal B (rerun on the base commit) and the others are not taken.
- **`command_reports_plan.md` A1** is not taken.

## Open

- Whether the crash of SAL-TK-116 would be told as a fault is not known: its start was not kept, and it printed
  coded errors. Step a keeps the start, so a crash line missed can be added when one is seen. Holds up nothing.

## Steps

- [x] [[a]] {by SAL-TK-152} `Salon.Core` defines one function that keeps 4,000 characters of start and 8,000 of end of a failed check's output with the number removed between; `PlanBranches.RunInWorktreeAsync` and `Driver.CheckPlanBranchAsync` record that in place of the 4,000-character tail. A run stopped at its limit reads as BrokenOff, never Passed, with a reason giving the limit, how long the check's recent completed runs took (from `command-runs.json`, where any) and the test projects that gave a result. Tests: both cuts; a stopped run whose finished projects passed.
- [x] [[b]] {after a; by SAL-TK-157} `PlanScheduler.FixText`, `OwnerNews.Printed` and `PromptBuilder.SentBack` and the reviewer's check results give the report (failed tests by name with messages, errors, or why it broke off), then the start and the end of the output; a mend and an author get more of each than the owner, within stated limits. Where there is no reader, start and end alone. Tests read each text for a failed test's name and for a line from the start of a long output.
- [x] [[c]] {after a; by SAL-TK-159} `DotnetTestReader` reads a run ended by `--blame-hang` as BrokenOff, its reason saying a test hung and its `RunningTest` naming it; `ReportText.Line` and what b's texts show include that name. Tests on sample output of such a run. `small`
- [x] [[d]] {after a; by SAL-TK-160} `Salon.Core` defines whether a failed check is a fault, as under "What counts as a fault". A check on a plan's branch, for a landing or in a recheck that faults is run once more on the same commit; one that failed only named tests, within the limits under "What keeps a rerun from hiding a fault", has those alone run again with the `tools.test` selected command, a theory named without its arguments; where `tools.test.selected` is unset or refuses a name, they are not run again. A pass counts as passed and is recorded as failed then passed unchanged, with both outputs; a second failure is escalated, saying both runs. The plan's page and the owner's news say each. Tests with `TableCommandRunner`: each kind of fault, each limit, never a third run. `large`
- [x] [[e]] {after d; by SAL-TK-172} A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation. The task also reviews and corrects what d's merge by hand at a8e9fa2 left unreviewed: `OwnerNews.Printed` giving `FailedCheckText.ForOwner` with no output and then the end of each run where there was a rerun; `CheckFaults.CrashLineLimit`, 300, in place of `ReportText.FirstErrorLimit`; and `OwnerNews.End` cutting at `FailedCheckText.OwnerTailShown` in place of `PrintedKept`. It mends a finding of d's reviewer: `CheckFaults.Of` returns null where `ReportText.Of` does, before looking for a crash line, so a build that prints only a crash line is not judged a fault; `CheckFaultsTests` gets that case.
- [x] [[f]] {after d, e; by SAL-TK-175} Salon keeps in the machine's data folder each test that failed a check and passed unchanged, on d's or e's rerun or on `salon plan recheck`: the repository, check, test, commit and time. `/usage` lists them by test with the count and the last time, and `task_status` names those of its task. A store that cannot be read or written never fails a check. This is R6 of `desk_and_dogfooding_plan.md`.
- [x] [[j]] {after b, c, e, f; gate} The whole is shown working: `docs/salon/design.md` says what is kept and told of a failed check, what a fault is, the one rerun and the list of flaky tests, and a process-tier test drives a check that faults once and passes through a plan's branch.
- [ ] [[k]] {human} Add to the `process` check's command in `docs/salon/salon.json`: `--blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none`. It can be done at once; step c makes salon name the test. Check once that no test of the tier is silent for 5 minutes under load.