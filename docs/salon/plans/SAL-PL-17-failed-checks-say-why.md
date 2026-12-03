# A failed check says why, and the process tier fails before the landing

What this is for. The person, 2026-12-04, of a review of where salon needs improvement: "I think all of these
are worth doing", then "Let's start item 2 planner". The request: "Write a plan by which a check that fails says
why, and a fault in the process tier is found before a plan's landing."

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
to. Running process tests earlier is therefore the smaller part of this plan's worth. Saying why, naming hangs and
handling faults are the larger.

## Decided

- The person, 2026-12-04: "I think all of these are worth doing", "Let's start item 2 planner".
- The person, 2026-12-02, after a compiler crash in SAL-TK-106: "I think such an infrastructure failure in the
  check step should be escalated, not sent back to the implementer".
- The person, 2026-11-29, "Your recommendations sound reasonable", accepting that "A task's `test` check is the
  first tier. The process tier is run by hand before `salon install`, until a workflow can name a second check for
  its last step."

## The author's choices

- **A task's own check stays the first tier.** Steps g and h add process tests only to the check of a plan's branch
  after a merge. Rests on the 2026-11-29 acceptance above, which is about a task's `test` check, and on choice 65,
  still open.
- **Start and end are kept.** A failed run on a plan's branch keeps 4,000 characters of start and 8,000 of end, cut
  by one function. Rests on SAL-TK-116, which needed the start, and on test summaries being at the end.
- **The report comes first.** Mend, owner and sent-back author get what the report says (failed tests by name, or
  why it broke off), then start and end. The owner gets less of each than a mend, since owner turns are costly.
- **What counts as a fault.** The time limit; a report that ends BrokenOff; a build whose output has a crash line
  (an unhandled exception, "Process terminated.", out of memory, a build node that exited early) even beside coded
  errors. A failure of a few named tests is not called a fault until they pass unchanged. Nothing else is guessed.
  Where the crash lines come from is not yet the person's word: choice 124, under "Open".
- **What keeps a rerun from hiding a fault.** One rerun and no more. Named tests are rerun alone only where the run
  was complete, at most 5 failed, and none is in a test class named after a changed file (`FooTests` for `Foo.cs`).
  Both runs' output is kept, and every pass on the second run is said and listed.
- **How process tests are chosen.** By text, as `TestTierTests` reads test sources: the types declared in the
  changed C# files; the test files marked for the tier that name one of them, and changed test files so marked. At
  most 20 files, those naming most of the changed types first, and the number left out is said.
- **What `{selection}` becomes.** The names of the classes in the chosen files that declare a test, each written
  with `tools.test.each` and joined by `tools.test.join`, as a `test` call's names are, with no limit of 20 names.
  Salon adds no quotes: the check's `run` holds `{selection}` inside double quotes of its own, so that it can stand
  within a larger filter. A name that is not letters, digits, '.' and '_' is never put in.
- **Where they run.** On the plan's branch after a task's merge, after the task workflow's checks pass, in the same
  run (`Driver.CheckPlanBranchAsync`), which goes to its end and records `Overtaken` where a later merge was checked
  first. A failure there is a failed check of the branch like any other.
- **Which near steps are taken up.** From `open_steps_triage.md` "To take up": of group 3, R6 of
  `desk_and_dogfooding_plan.md` (step f), for tests that passed unchanged on a rerun or on the next check. **Not
  taken:** R5 (times across tasks; step a only quotes what `command-runs.json` holds), R7, and of group 6 A4 and D1
  to D5 of `test_tiers_plan.md`. A4 and D1 to D5 would shorten the process tier and lessen load flakes; they are
  worth doing and are a plan of their own.
- **`checks_that_fail_unfairly_plan.md`.** Steps d and e build a narrow part of its proposal A (a third outcome,
  fault) and the 2026-12-02 decision. Its proposal B (rerun on the base commit) and the others are not taken.
- **`command_reports_plan.md` A1** is not taken.

## Open

Five choices are put to the person; the steps are written on option a of each.

- **Choice 64**, one rerun before anyone is told. Holds up the rerun in d and e. With "no rerun", d and e only tell
  a fault and escalate it, and f counts passes on a recheck.
- **Choice 65**, how a process fault is found before the landing. Holds up g, h and m. "Whole tier" replaces the
  selection by running `process` itself after each merge; "task's own check" moves h into the check step; "leave
  it" drops g, h and m.
- **Choice 66**, the hang dump. Holds up c and k. With "only on the run after a time-out", c also defines a setting
  for that second command and d uses it; with "leave it", c and k are dropped.
- **Choice 67**, what the limit is measured from. Holds up the limit part of a. With "measured", a also sets the
  limit to the larger of the set minutes and twice the longest of the last five completed runs.
- **Choice 124**, how a crash or short memory is told from a failure where the command just exits as failed. Left
  open on 2026-12-02 (`checks_that_fail_unfairly_plan.md`: "a run again that passes, or patterns the repository
  names"). Holds up the crash lines in d, and so what e does with them. The steps are written on patterns built into
  salon. With patterns the repository names, or both, d also defines a setting on a check that lists them, refused
  where empty, and its lines go in `docs/salon/salon.json` by the person's hand; with none, d tells a fault by the
  time limit, a broken-off run and the rerun alone.
- Whether the crash of SAL-TK-116 would be told as a fault is not known: its start was not kept, and it printed
  coded errors. Step a keeps the start, so a crash line missed can be added when one is seen. Holds up nothing.

## Steps

- [ ] [[a]] `Salon.Core` defines one function that keeps 4,000 characters of start and 8,000 of end of a failed check's output with the number removed between; `PlanBranches.RunInWorktreeAsync` and `Driver.CheckPlanBranchAsync` record that in place of the 4,000-character tail. A run stopped at its limit reads as BrokenOff, never Passed, with a reason giving the limit, how long the check's recent completed runs took (from `command-runs.json`, where any) and the test projects that gave a result. Tests: both cuts; a stopped run whose finished projects passed.
- [ ] [[b]] {after a} `PlanScheduler.FixText`, `OwnerNews.Printed` and `PromptBuilder.SentBack` and the reviewer's check results give the report (failed tests by name with messages, errors, or why it broke off), then the start and the end of the output; a mend and an author get more of each than the owner, within stated limits. Where there is no reader, start and end alone. Tests read each text for a failed test's name and for a line from the start of a long output.
- [ ] [[c]] {after a} `DotnetTestReader` reads a run ended by `--blame-hang` as BrokenOff, its reason saying a test hung and its `RunningTest` naming it; `ReportText.Line` and what b's texts show include that name. Tests on sample output of such a run. `small`
- [ ] [[d]] {after a} `Salon.Core` defines whether a failed check is a fault, as under "What counts as a fault". A check on a plan's branch, for a landing or in a recheck that faults is run once more on the same commit; one that failed only named tests, within the limits under "What keeps a rerun from hiding a fault", has those alone run again with the `tools.test` selected command, a theory named without its arguments; where `tools.test.selected` is unset or refuses a name, they are not run again. A pass counts as passed and is recorded as failed then passed unchanged, with both outputs; a second failure is escalated, saying both runs. The plan's page and the owner's news say each. Tests with `TableCommandRunner`: each kind of fault, each limit, never a third run. `large`
- [ ] [[e]] {after d} A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation.
- [ ] [[f]] {after d, e} Salon keeps in the machine's data folder each test that failed a check and passed unchanged, on d's or e's rerun or on `salon plan recheck`: the repository, check, test, commit and time. `/usage` lists them by test with the count and the last time, and `task_status` names those of its task. A store that cannot be read or written never fails a check. This is R6 of `desk_and_dogfooding_plan.md`.
- [ ] [[g]] {after a} `salon.json` gains a check that selects: its `run` holds `{selection}`, and `selects` names the tier mark text and the test files' paths; a top-level `afterMerge` lists such checks. `Salon.Core` defines the selection under "How process tests are chosen", from file texts given to it, and the text that replaces `{selection}`, under "What `{selection}` becomes". Loading refuses `selects` without `{selection}` exactly once inside double quotes, a selecting check where `tools.test.selected` is unset, a selecting check in `landing` or in a workflow's check step, and an `afterMerge` name that is not a selecting check. A repository with neither behaves as now. Tests for the selection, the replacing text and each refusal.
- [ ] [[h]] {after b, d, g; large} After a task merges into a plan's branch and its workflow's checks pass, `Driver.CheckPlanBranchAsync` runs the `afterMerge` checks with g's selection and replacing text for the files that merge changed; nothing selected runs nothing and says so. `BranchChecked` records the test files chosen and the number left out. Like the checks before it, the run is not stopped when a later merge lands: it ends and records `Overtaken`. A failure is a failed check of the branch that is mended, rerun by d and, on `salon plan recheck`, run again on the recorded selection. Where `salon merge` runs the task's missing branch checks, it runs these too. Tests in the simulation.
- [ ] [[j]] {after b, c, e, f, h; gate} The whole is shown working: `docs/salon/design.md` says what is kept and told of a failed check, what a fault is, the one rerun, the list of flaky tests and the `selects` and `afterMerge` settings, and a process-tier test drives a check that faults once and passes through a plan's branch.
- [ ] [[k]] {human} Add to the `process` check's command in `docs/salon/salon.json`: `--blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none`. It can be done at once; step c makes salon name the test. Check once that no test of the tier is silent for 5 minutes under load.
- [ ] [[m]] {after j; human} After the landing and `salon install`, add to `docs/salon/salon.json` a check `process-changed` with `"run": "dotnet test -m:1 --filter \"Tier=process&({selection})\""` (g's text for `{selection}` is, for classes `GitTests` and `ServeTests`, `FullyQualifiedName~GitTests|FullyQualifiedName~ServeTests`), the `dotnet-test` reader, the same `ignores` as `process`, and `selects` naming the mark `[Trait("Tier", "process")]` and `tests/**/*.cs`; and `"afterMerge": ["process-changed"]`.
