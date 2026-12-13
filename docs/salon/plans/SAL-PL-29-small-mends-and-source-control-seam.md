# Small mends, and the source control seam finished

This plan takes groups 4 and 5 of "To take up" in `open_steps_triage.md`, offered to the
person on 2026-12-10. Both groups waited for SAL-PL-21, which has landed. The person agreed on
2026-12-13: "Yes, you can proceed".

Territory: src/**, tests/**, AGENTS.md, docs/salon/design.md, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/plans/desk_and_dogfooding_plan.md

## What is there already

Read from the code on 2026-12-13. Nothing was built or run.

### The tests that failed unfairly (R9)

The five tests are named in point 9 of `desk_and_dogfooding_plan.md`. Each one releases a task
that the test itself holds, then waits for bUnit's renderer to draw the page again.

| Test | Where it is now | What it waits on, and why |
|---|---|---|
| `Disposing_the_plane_stops_the_module` | `PlaneBehaviourTests.cs`, class `PlaneModuleTests` | The fake script holds the import of the plane's module. The test opens it and waits for the plane to draw its marks. |
| `The_module_is_imported_once_whatever_happens_to_the_plane_afterwards` | the same | The same import, and the same marks. |
| `It_does_not_lead_anywhere_until_it_has_read_the_choice` | `PlanePageTests.cs` | The test holds the reading of the stored skin. It releases it and waits for `HomePage` to lead to the list. |
| `While_a_listing_is_awaited_nothing_more_is_asked_or_sent` | `FolderTests.cs` | The test waits for the first listing to enable the button, then releases a pending listing and waits for the box to show the folder. |
| `A_send_that_fails_in_the_host_frees_the_bar_for_another` | nowhere | No test has this name now. `OneChatBarTests` is in `OneChatTests.cs`. |

The waits could run out because bUnit gave each one second. `ThreadPoolSetup.cs` in
`Salon.UI.Tests` now gives 10 seconds, and raises the thread pool's minimum so that the
renderer is not starved. That appears to deal with the reported failures. No run has shown it
for these tests. SAL-PL-29g does.

### The small things (R12)

- `report` given a test's name is **already built**. `StepTools.cs` takes the latest call that
  has a report. The refusal quoted in point 11 is given only when no call has one.
  `ReportToolTests` has no test where a later call has no report, so SAL-PL-29a adds it.
- The error stream is partly built. In `ClaudeStream.cs`, a step that succeeds takes its result
  from the stream alone. A step that fails, or is stopped at its time, gets the end of the error
  stream appended to its result.
- Nothing records that a driver died. `Driver.ResumeAsync` writes no such event. `TaskLock`
  deletes `task.owner` when a driver lets a task go, so a driver that is killed leaves the file.
- `Driver.Settle` commits `summary.md` for a task at its final gate or approved. For a declined
  task it only writes the file, or writes nothing where the summary was recorded at the gate.

### The time of a commit (H2)

`CommitInfo` has no time. `repository_state` is built apart from that
(`Desk.RepositoryStateText`, `DeskRoom`).

### The readers (A1)

`DotnetTestReader` and `DotnetBuildReader` are tested on captures written by hand
(`CommandReaderTests.cs`). The task folders of SAL-TK-4 and SAL-TK-5 are not in a task's
working copy, and no `events.jsonl` is.

### Two findings of the review of SAL-TK-346

Both stand. `plan_note` refuses an approved plan and not a finished one. The comment on
`RefreshUnapproved` does not say that finished plans are left out, though the code leaves them
out.

### The source control seam (B2, B3, B5)

- `Git.cs` no longer runs git. It holds `GitException`, a shell's start information (which
  removes the `GIT_*` variables), salon's author name and address, and the deleting of a folder.
  `Processes.Run` and `Processes.RunShell` have no caller. The notes under B2 in
  `test_tiers_plan.md` are out of date in this.
- `Catalogue.cs` looks for a `.git` in a folder, and `RepositoryList.cs` knows that name too.
- `SourceRepositories.Default()` returns `GitSourceControl`. Many types in the engine take an
  optional source control and fall back to it. The CLI, the host, the eval runner and many
  tests make them without one. `PlanLandings` and `PlanSummaries` each make a `SpendingLimit`
  without passing theirs on.
- Only `Salon.Engine` among the programs' projects references `Salon.SourceControl.Git`.
- `DriverSourceControlSourceTests`, in `DriverSourceControlSeamTests.cs`, scans `Driver.cs`
  and `StepTools.cs` for git. No test scans the engine for started processes.
  `CommandRunnerSourceTests`, which the request and the notes in `test_tiers_plan.md` name,
  was removed by SAL-TK-335 (SAL-PL-21r.14) as having no fault a user could meet. The
  invariant of B5 needs a process scan, so SAL-PL-29m writes one new.

## Decided

- The person, 2026-12-13: "Yes, you can proceed".
- The task, 2026-12-13: the plan takes groups 4 and 5. Group 6, the rest of
  `test_tiers_plan.md`, R4, R5, R7 and R8 are not in it.

## The author's choices

- **The two groups do not run wholly side by side.** Making the engine require a source control
  changes `StepTools.cs`, `Driver.cs`, `FolderTaskFeed.cs` and `DeskRoom.cs`, which group 4
  changes too. So SAL-PL-29h and SAL-PL-29j wait for the mends in those files.
- **B3 is two steps.** About 200 places in 87 files make something that falls back to git. The
  programs pass the source control first, while the default still stands. The default is
  removed after.
- **The error stream stays where it is the only account.** When the provider's process ends
  with no result of its own and salon did not stop it, nothing else says why. There the end of
  the stream stays in the failure, named as the provider's error stream.
- **A rejected task's records are left as they are.** `design.md` section 8 says a person
  commits them. Only declined tasks change.
- **`GitException` keeps its name.** Renaming it touches every place that catches it and changes
  no behaviour. The scan of SAL-PL-29m does not refuse the name.
- **The invariant has both halves of B5.** `test_tiers_plan.md` words it as no reference to any
  source control, and no process started but through the command runner. The page's server and
  the browser are started directly today, so they are named as exceptions.

## What is done when this plan lands

R9, R12 and H2 of `desk_and_dogfooding_plan.md`, A1 of `command_reports_plan.md`, and B2, B3
and B5 of `test_tiers_plan.md`. No step ticks them. The person does.

## Open

- **Choice 76 of SAL-TK-347: a test that cannot be mended quickly.** Written on option a.
  a) It is marked `flaky` and left for later. b) It is mended in this plan whatever that costs.
  SAL-PL-29g waits on this.
- **Choice 77 of SAL-TK-347: who may reference the git implementation.** Written on option a.
  a) Only the programs reference `Salon.SourceControl.Git`, and test projects that need real git.
  `Salon.Engine` does not. b) The engine keeps the reference for helpers. SAL-PL-29k and
  SAL-PL-29m wait on this.

## Steps

<<<<<<< 2ecd7402fb1ef66ce7cababfcc57213fd0c4699e
- [ ] [[a]] {small} **Finished plans take no note.** `plan_note` in `src/Salon.Engine/StepTools.cs` refuses a plan in `plans/done/` (`PlanFiles.IsFinished`), as `PlanTasks.Committed` does, and says that the plan is finished. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, under "Its note", adds that a finished plan's note is refused. A test in `PlanNoteTests` catches a note written for a finished plan. The summary comment on `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs` is corrected to say that finished plans are left out. A test in `ReportToolTests` has a call with a report followed by a call without one, and catches `report` answering from the last call when it is given a test's name.
- [x] [[b]] {by SAL-TK-349; small} **A dead driver leaves an event.** When a driver ended without finishing, the next driver that resumes the task writes an event saying so, before it goes on. A killed driver and a driver ended by an error are both covered. A task resumed after waiting at a gate, on an escalation, on a budget, on the provider's limit or on an answer writes no such event. The step changes `src/Salon.Core` (the events), `src/Salon.Engine/Driver.cs` and `docs/salon/concepts/SAL-CN-2-task.md`. The tests stop a driver dead with the driver's existing test hook and resume the task, and catch both a missing event and an event after an ordinary wait.
=======
- [x] [[a]] {by SAL-TK-348; small} **Finished plans take no note.** `plan_note` in `src/Salon.Engine/StepTools.cs` refuses a plan in `plans/done/` (`PlanFiles.IsFinished`), as `PlanTasks.Committed` does, and says that the plan is finished. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, under "Its note", adds that a finished plan's note is refused. A test in `PlanNoteTests` catches a note written for a finished plan. The summary comment on `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs` is corrected to say that finished plans are left out. A test in `ReportToolTests` has a call with a report followed by a call without one, and catches `report` answering from the last call when it is given a test's name.
- [ ] [[b]] {small} **A dead driver leaves an event.** When a driver ended without finishing, the next driver that resumes the task writes an event saying so, before it goes on. A killed driver and a driver ended by an error are both covered. A task resumed after waiting at a gate, on an escalation, on a budget, on the provider's limit or on an answer writes no such event. The step changes `src/Salon.Core` (the events), `src/Salon.Engine/Driver.cs` and `docs/salon/concepts/SAL-CN-2-task.md`. The tests stop a driver dead with the driver's existing test hook and resume the task, and catch both a missing event and an event after an ordinary wait.
>>>>>>> 322dae41e6669dab9f37bbbc76bdaef8d9047046
- [ ] [[c]] {after b; small} **A declined task's summary is committed.** When a task is declined, `Driver.Settle` in `src/Salon.Engine/Driver.cs` writes `summary.md` in the main checkout and commits that one file there, including for a task declined at its final gate. Salon commits nothing where the main checkout is on a task's or a plan's branch or in the middle of a merge or a like operation, as `Catalogue` does, and leaves the file written. A rejected task is left as it is. `docs/salon/design.md` section 8 and `docs/salon/concepts/SAL-CN-2-task.md` say so. The tests run on the simulated repository and catch a summary left uncommitted and a commit made on a task's branch checked out in the main checkout.
- [ ] [[d]] {after c; small} **The error stream is no result.** In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, a step that salon stopped at its time, and a step whose provider gave a result of its own, take nothing from the error stream into the result. Where the process ended with no result and salon did not stop it, the end of the error stream stays in the failure, named as the provider's error stream. The provider's usage limit is still found when only the error stream says it. `docs/salon/design.md` section 5 says so. The tests in `tests/Salon.Providers.ClaudeCode.Tests` catch a warning kept in a stopped step's result.
- [x] [[e]] {by SAL-TK-350; small} **Say when the last commit was made.** `CommitInfo` in `src/Salon.SourceControl.Abstractions/Types.cs` gets the time of the commit, which `Salon.SourceControl.Git` reads from git and `Salon.SourceControl.Simulated` takes from a clock a test can set. The Desk's `repository_state` (`src/Salon.Core/Desk.cs`, `src/Salon.Engine/DeskRoom.cs`) says when the last commit was made, with its offset, and the tool's description says that it does. The source control contract's tests check both implementations, and a test of the tool catches the time left out.
- [x] [[f]] {by SAL-TK-351; small} **Readers tried on recorded output.** The output of this project's own `dotnet build` and `dotnet test` is recorded and kept as test data under `tests/Salon.Core.Tests`: a passing run, a failed test, a run whose test host crashed, and a build with an error and a warning. The task makes the faults for as long as the recording takes and undoes them. Paths of this machine and the user's name are taken out of what is kept. The outputs of SAL-TK-4 and SAL-TK-5 are used instead where they can still be read. Tests run `DotnetTestReader` and `DotnetBuildReader` on the recorded outputs, and a reader that misreads one is mended.
- [ ] [[g]] {small} **Prove or mark the four UI tests.** `Salon.UI.Tests` is run five times over, and the four tests of R9 that still exist are watched. A test that fails is mended where the mend is small. A test that cannot be mended quickly is marked `[Trait("Tier", "flaky")]`, as `AGENTS.md` says. Under R9 in `docs/salon/plans/desk_and_dogfooding_plan.md` the task writes what each test waits on, why it timed out, what the runs showed, and that the `OneChatBarTests` test is gone. R9 is not ticked.
- [ ] [[h]] {after c, e} **Git.cs is gone from the engine.** `src/Salon.Engine/Git.cs` is deleted. `Processes.Run` and `Processes.RunShell` are deleted if they still have no caller. The shell's start information, the deleting of a folder and salon's author name and address go to files named for what they hold, and `GitException` to a file of its own. The names of the variables that point a command at another repository, and the question whether a folder belongs to a repository, are asked through `ISourceControl`, so `Catalogue.cs` and `RepositoryList.cs` no longer look for `.git` themselves. Both implementations answer them. A check still runs without the `GIT_*` variables salon was started with. Tests that name the removed types are changed with them.
- [ ] [[j]] {after a, h; large} **The programs give the source control.** `Salon.Cli`, `Salon.Host` and `Salon.Eval` pass a source control to every type and static method of `Salon.Engine` that takes one, from the one place in each program that makes it. `Salon.Host` and `Salon.Eval` are given it by the CLI wherever they can be. A project that has to make `GitSourceControl` gets a project reference to `Salon.SourceControl.Git`, and the step says which and why. The engine passes its own on wherever it now drops it, as `PlanLandings` and `PlanSummaries` do for `SpendingLimit`. No behaviour changes.
- [ ] [[k]] {after j; large} **The engine has no git default.** `SourceRepositories.Default()` in `src/Salon.Engine/SourceRepositories.cs` is deleted, and every parameter in `Salon.Engine` that fell back to it is required. `Salon.Engine.csproj` no longer references `Salon.SourceControl.Git`. Tests give the source control themselves: the simulated repository where they test salon's logic, and git only where git is what they test. A test project that needs git gets its own reference to `Salon.SourceControl.Git`.
- [ ] [[m]] {after d, k; small} **The git invariant is scanned and said.** `DriverSourceControlSourceTests` in `tests/Salon.Engine.Tests` is widened from `Driver.cs` and `StepTools.cs` to every source file and the project file of `Salon.Engine`, and refuses a reference to `Salon.SourceControl.Git`, git's own folder and variable names, and a process started as git. A process scan of the same files is written new, and refuses a process started outside the command runner except by the files that start the page's server and the browser, each named with its reason. `AGENTS.md`'s invariants say that `Salon.Core` and `Salon.Engine` reference nothing specific to any source control and start no process but through the command runner, with those exceptions. `docs/salon/design.md` sections 5 and 9 say the same, and the "Projects" table and notes of section 11 agree with it.
- [ ] [[n]] {after f, g, m; gate} **The person looks it over.** The person reads what SAL-PL-29g wrote under R9 and any test it marked `flaky`, and decides which of R9, R12, H2, A1, B2, B3 and B5 to tick in their own plans.
