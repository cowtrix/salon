---
plan: SAL-PL-29
outcome: finished
approved: 2026-12-13T02:45:00Z
ended: 2026-12-13T11:33:59Z
branch: sal/pl-29
into: main
base: 95a5e5338dfad3f9846bce239eed3fa57ad9d5df
tokens: 4617099
budget: 6633892
---

# Plan SAL-PL-29

Finished: its last gate, n, landed in main.

## Steps

- **a** **Finished plans take no note.** `plan_note` in `src/Salon.Engine/StepTools.cs` refuses a plan in `plans/done/` (`PlanFiles.IsFinished`), as `PlanTasks.Committed` does, and says that the plan is finished. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, under "Its note", adds that a finished plan's note is refused. A test in `PlanNoteTests` catches a note written for a finished plan. The summary comment on `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs` is corrected to say that finished plans are left out. A test in `ReportToolTests` has a call with a report followed by a call without one, and catches `report` answering from the last call when it is given a test's name.
  Size: small. SAL-TK-348 (161,560 weighted tokens): merged.
- **b** **A dead driver leaves an event.** When a driver ended without finishing, the next driver that resumes the task writes an event saying so, before it goes on. A killed driver and a driver ended by an error are both covered. A task resumed after waiting at a gate, on an escalation, on a budget, on the provider's limit or on an answer writes no such event. The step changes `src/Salon.Core` (the events), `src/Salon.Engine/Driver.cs` and `docs/salon/concepts/SAL-CN-2-task.md`. The tests stop a driver dead with the driver's existing test hook and resume the task, and catch both a missing event and an event after an ordinary wait.
  Size: small. SAL-TK-349 (630,505 weighted tokens): merged.
- **c** **A declined task's summary is committed.** When a task is declined, `Driver.Settle` in `src/Salon.Engine/Driver.cs` writes `summary.md` in the main checkout and commits that one file there, including for a task declined at its final gate. Salon commits nothing where the main checkout is on a task's or a plan's branch or in the middle of a merge or a like operation, as `Catalogue` does, and leaves the file written. A rejected task is left as it is. `docs/salon/design.md` section 8 and `docs/salon/concepts/SAL-CN-2-task.md` say so. The tests run on the simulated repository and catch a summary left uncommitted and a commit made on a task's branch checked out in the main checkout.
  Size: small. SAL-TK-353 (441,397 weighted tokens): merged.
- **d** **The error stream is no result.** In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, a step that salon stopped at its time, and a step whose provider gave a result of its own, take nothing from the error stream into the result. Where the process ended with no result and salon did not stop it, the end of the error stream stays in the failure, named as the provider's error stream. The provider's usage limit is still found when only the error stream says it. `docs/salon/design.md` section 5 says so. The tests in `tests/Salon.Providers.ClaudeCode.Tests` catch a warning kept in a stopped step's result.
  Size: small. SAL-TK-354 (137,686 weighted tokens): merged.
- **e** **Say when the last commit was made.** `CommitInfo` in `src/Salon.SourceControl.Abstractions/Types.cs` gets the time of the commit, which `Salon.SourceControl.Git` reads from git and `Salon.SourceControl.Simulated` takes from a clock a test can set. The Desk's `repository_state` (`src/Salon.Core/Desk.cs`, `src/Salon.Engine/DeskRoom.cs`) says when the last commit was made, with its offset, and the tool's description says that it does. The source control contract's tests check both implementations, and a test of the tool catches the time left out.
  Size: small. SAL-TK-350 (199,012 weighted tokens): merged.
- **f** **Readers tried on recorded output.** The output of this project's own `dotnet build` and `dotnet test` is recorded and kept as test data under `tests/Salon.Core.Tests`: a passing run, a failed test, a run whose test host crashed, and a build with an error and a warning. The task makes the faults for as long as the recording takes and undoes them. Paths of this machine and the user's name are taken out of what is kept. The outputs of SAL-TK-4 and SAL-TK-5 are used instead where they can still be read. Tests run `DotnetTestReader` and `DotnetBuildReader` on the recorded outputs, and a reader that misreads one is mended.
  Size: small. SAL-TK-351 (213,973 weighted tokens): merged.
- **g** **Prove or mark the four UI tests.** `Salon.UI.Tests` is run five times over, and the four tests of R9 that still exist are watched. A test that fails is mended where the mend is small. A test that cannot be mended quickly is marked `[Trait("Tier", "flaky")]`, as `AGENTS.md` says. Under R9 in `docs/salon/plans/desk_and_dogfooding_plan.md` the task writes what each test waits on, why it timed out, what the runs showed, and that the `OneChatBarTests` test is gone. R9 is not ticked.
  Size: small. SAL-TK-352 (260,738 weighted tokens): merged.
- **h** **Git.cs is gone from the engine.** `src/Salon.Engine/Git.cs` is deleted. `Processes.Run` and `Processes.RunShell` are deleted if they still have no caller. The shell's start information, the deleting of a folder and salon's author name and address go to files named for what they hold, and `GitException` to a file of its own. The names of the variables that point a command at another repository, and the question whether a folder belongs to a repository, are asked through `ISourceControl`, so `Catalogue.cs` and `RepositoryList.cs` no longer look for `.git` themselves. Both implementations answer them. A check still runs without the `GIT_*` variables salon was started with. Tests that name the removed types are changed with them.
  Size: unmarked. SAL-TK-355 (585,125 weighted tokens): merged.
- **j** **The programs give the source control.** `Salon.Cli`, `Salon.Host` and `Salon.Eval` pass a source control to every type and static method of `Salon.Engine` that takes one, from the one place in each program that makes it. `Salon.Host` and `Salon.Eval` are given it by the CLI wherever they can be. A project that has to make `GitSourceControl` gets a project reference to `Salon.SourceControl.Git`, and the step says which and why. The engine passes its own on wherever it now drops it, as `PlanLandings` and `PlanSummaries` do for `SpendingLimit`. No behaviour changes.
  Size: large. SAL-TK-356 (651,265 weighted tokens): merged.
- **k** **The engine has no git default.** `SourceRepositories.Default()` in `src/Salon.Engine/SourceRepositories.cs` is deleted, and every parameter in `Salon.Engine` that fell back to it is required. `Salon.Engine.csproj` no longer references `Salon.SourceControl.Git`. Tests give the source control themselves: the simulated repository where they test salon's logic, and git only where git is what they test. A test project that needs git gets its own reference to `Salon.SourceControl.Git`.
  Size: large. SAL-TK-357 (911,522 weighted tokens): merged.
- **m** **The git invariant is scanned and said.** `DriverSourceControlSourceTests` in `tests/Salon.Engine.Tests` is widened from `Driver.cs` and `StepTools.cs` to every source file and the project file of `Salon.Engine`, and refuses a reference to `Salon.SourceControl.Git`, git's own folder and variable names, and a process started as git. A process scan of the same files is written new, and refuses a process started outside the command runner except by the files that start the page's server and the browser, each named with its reason. `AGENTS.md`'s invariants say that `Salon.Core` and `Salon.Engine` reference nothing specific to any source control and start no process but through the command runner, with those exceptions. `docs/salon/design.md` sections 5 and 9 say the same, and the "Projects" table and notes of section 11 agree with it.
  Size: small. SAL-TK-358 (181,542 weighted tokens): merged.
- **n** **The person looks it over.** The person reads what SAL-PL-29g wrote under R9 and any test it marked `flaky`, and decides which of R9, R12, H2, A1, B2, B3 and B5 to tick in their own plans.
  Landed 2026-12-13T11:33:59Z.

## Landings

- 2026-12-13T11:33:20Z gate n: approved by cowtrix.
- 2026-12-13T11:33:59Z gate n: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

4,617,099 of 6,633,892 weighted tokens used: 4,374,325 by its tasks, 242,774 by its owner's turns.
- Approved with 6,633,892 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-348: waited 1, review finding 1.
- SAL-TK-349: refused 2, broke off 3, waited 1, review finding 1, said 1.
- SAL-TK-350: broke off 1, waited 1, review finding 1.
- SAL-TK-351: waited 1, review finding 1, said 1.
- SAL-TK-352: refused 1, nothing new 1, waited 1, review finding 1, said 1.
- SAL-TK-353: refused 1, broke off 2, waited 1, review finding 1.
- SAL-TK-354: waited 1, review finding 1.
- SAL-TK-355: broke off 5, nothing new 1, waited 1, review finding 1.
- SAL-TK-356: review finding 1.
- SAL-TK-357: refused 2, broke off 6, stopped 1, review finding 1.
- SAL-TK-358: review finding 1.

Said by agents, in their own words:

- SAL-TK-349 implement attempt 1:
  > `test` with `select` matches names by substring across all tiers, so short names such as "Driver" or "Mock" pulled in process tests that timed out; two calls each ran to the 10-minute limit with no result, using most of the step's 30 minutes. Applying the first-tier filter together with `select` would have spared this.
- SAL-TK-351 implement attempt 1:
  > Task asked for recorded output kept as files. A temporary test wrote them, but salon discards files a test call leaves unchanged, and the brief's suggested route didn't say so. I had to edit each file (renamed a path placeholder) to keep it. A way to say a test's written files are meant to be kept would spare that.
- SAL-TK-352 implement attempt 1:
  > The `test` call for run 4 of 5 of Salon.UI.Tests waited over 10 minutes in the queue for memory and processors, saying twice "likely in under a minute". That was a third of the step's 30 minutes, and each wait cost a further call. An estimate that holds, or step time not counted while queued, would have spared it.
