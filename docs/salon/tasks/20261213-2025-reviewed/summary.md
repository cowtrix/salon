---
task: 20261213-2025-reviewed
address: SAL-TK-358
workflow: reviewed
steps: SAL-PL-29m
stopped: reviewed
started: 2026-12-13T09:26:05Z
ended: 2026-12-13T09:36:37Z
branch: sal/tk-358
base: a1c6e8beeb29f79decb1b166f9a3d5ba6d88f3e8
tokens: 181542
by-model: claude-opus-5-5=47018, claude-sonnet-5-5=87506
budget: 0
---

# Task 20261213-2025-reviewed

## Task

> `Salon.Engine` now references no source control implementation and has no git default. Scan for it and say it.
>
> Scans, in `tests/Salon.Engine.Tests`:
> - Widen `DriverSourceControlSourceTests` (`DriverSourceControlSeamTests.cs`, about line 113) from `Driver.cs` and `StepTools.cs` to every source file and the project file of `Salon.Engine` (leave out `bin` and `obj`). It refuses a reference to `Salon.SourceControl.Git`, git's own folder and variable names (`.git`, `GIT_*`), and a process started as git. The name `GitException` stays and is not refused. Keep what the class checks already.
> - Write a process scan of the same files: it refuses a process started outside the command runner, except by the files that start the page's server and the browser, each named in the test with its reason. Today processes are started in `ToolProcess.cs` (what `ShellCommandRunner` in `CommandRunner.cs` runs), `PageLooker.cs` (the page's server) and `BrowserProcess.cs` (the browser); `Shell.cs` makes start information. Check this yourself. Do not restore the removed `CommandRunnerSourceTests` as a list of two files.
> - Each scan must fail on a real breach: check that once and undo it.
>
> Documents:
> - `AGENTS.md`'s invariants: `Salon.Core` and `Salon.Engine` reference nothing specific to any source control and start no process but through the command runner, with those exceptions.
> - `docs/salon/design.md` sections 5 and 9 say the same, and the "Projects" table and notes of section 11 agree with it. Say what is now true of the project references: the programs reference `Salon.SourceControl.Git`, the engine does not.
>
> If a scan finds a breach in the engine or in `Salon.Core`, mend it where the mend is small, and say what you found.
>
> Done when the build succeeds and the tests pass. Run the new and widened scans by name too.
>
> The step's line, as the user approved it: **The git invariant is scanned and said.** `DriverSourceControlSourceTests` in `tests/Salon.Engine.Tests` is widened from `Driver.cs` and `StepTools.cs` to every source file and the project file of `Salon.Engine`, and refuses a reference to `Salon.SourceControl.Git`, git's own folder and variable names, and a process started as git. A process scan of the same files is written new, and refuses a process started outside the command runner except by the files that start the page's server and the browser, each named with its reason. `AGENTS.md`'s invariants say that `Salon.Core` and `Salon.Engine` reference nothing specific to any source control and start no process but through the command runner, with those exceptions. `docs/salon/design.md` sections 5 and 9 say the same, and the "Projects" table and notes of section 11 agree with it.
>
> This is step SAL-PL-29m of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I widened the git scan to all of `Salon.Engine` and wrote the new process scan. The build succeeds, and the scans pass when run by name, as do `TestTierTests`, `AgentsFileTests` and `ConversationArchitectureTests`. I did not run the whole suite.  **The scans** (in `tests/Salon.Engine.Tests`) - **Git:** `DriverSourceControlSourceTests` now reads every `.cs` file and the project file of `Salon.Engine`. It refuses:   - the names it already refused   - `Salon.SourceControl.Git` and `GitSourceControl`   - `.git` and `GIT_*`   - git named as a program or at the start of a command line - **Processes:** `ProcessSourceTests.cs` is new. Only `ToolProcess.cs` (the command runner), `PageLooker.cs` (the page's server) and `BrowserProcess.cs` (the browser) may start a process. `Shell.cs` may make start information but not start anything. It also refuses calling `RunShellAsync` around the runner. - **Breach check:** I added a temporary engine file with breaches, saw both scans fail on it, and deleted it. I did not try a breach in the project file itself.  **Documents:** `AGENTS.md`'s invariants and `design.md` sections 5 and 11 now say this. Of the projects under `src`, only `Salon.Cli` references `Salon.SourceControl.Git`.  **Where I differed from the step's wording:** I did not change `design.md` section 9, although the step names it and I ticked the step. Section 9 is now about boards. The request comes from B5 of `test_tiers_plan.md`, which appears to use the old numbering: its quote from "section 9" is now in section 11, which I did update.  **Found:** neither scan found a breach in the engine, and a search of `Salon.Core` found no `.git`, `GIT_*` or source control reference. Some messages in `Driver.cs` still name git to the person, such as "It needs git 2.38 or later". The scans do not refuse these and I left them, but they would be wrong with another source control. | 87506 | d6a8ba99 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking finding. `DriverSourceControlSourceTests` and the new `ProcessSourceTests` read every `.cs` file and the project file of `Salon.Engine`, leaving out `bin` and `obj`. I ran them by name with `ConversationArchitectureTests` and `ArchitectureTests`, and all passed. I checked by reading that the files that start processes are the three named (`ToolProcess.cs`, `PageLooker.cs`, `BrowserProcess.cs`), that `Shell.cs` only makes start information, and that a project reference to `Salon.SourceControl.Git` would match the pattern. I could not plant a breach, as this step may write no file, so that the scans fail on a real one rests on the author's report and my reading of the patterns. - For the person, not blocking: `SAL-PL-29m` is ticked, but `docs/salon/design.md` section 9 was not changed, although the step names it. Section 9 is "Boards: shared spaces for agents". The reference comes from B5 of `test_tiers_plan.md`, whose quoted "section 9" sentence on the `git` executable now stands in section 11. The invariant is said there and in section 5, so the intent is met, and adding it to the boards section would be wrong. The author said this openly. The section number in the plan's line and in B5 is out of date. - Minor, not blocking: in `DriverSourceControlSeamTests.cs` the pattern for a git command line sees only a literal directly after `ProcessStartInfo(`, `Start(`, `CommandRequest(`, `RunShellAsync(`, `FileName` or `CommandLine`. A command line such as "git status" held in a variable, or given to `Shell.StartInfo(` or a target-typed `new(`, would pass. No such code is in the engine today: both `CommandRequest` calls take the project's configured commands. - Outside this step: messages in `Driver.cs`, `PlanBranches.cs`, `Catalogue.cs`, `RepositoryList.cs`, `SourceRepositories.cs` and `StepTools.cs` still name git to the reader, such as "It needs git 2.38 or later". The task did not ask the scan to refuse them. They would be wrong with another source control, and sit loosely beside the new words "reference nothing specific to any source control". | 94036 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,069 tests passed

## Tool calls

- implement attempt 1: `test` 2, `delete` 1, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- No blocking finding. `DriverSourceControlSourceTests` and the new `ProcessSourceTests` read every `.cs` file and the project file of `Salon.Engine`, leaving out `bin` and `obj`. I ran them by name with `ConversationArchitectureTests` and `ArchitectureTests`, and all passed. I checked by reading that the files that start processes are the three named (`ToolProcess.cs`, `PageLooker.cs`, `BrowserProcess.cs`), that `Shell.cs` only makes start information, and that a project reference to `Salon.SourceControl.Git` would match the pattern. I could not plant a breach, as this step may write no file, so that the scans fail on a real one rests on the author's report and my reading of the patterns. - For the person, not blocking: `SAL-PL-29m` is ticked, but `docs/salon/design.md` section 9 was not changed, although the step names it. Section 9 is "Boards: shared spaces for agents". The reference comes from B5 of `test_tiers_plan.md`, whose quoted "section 9" sentence on the `git` executable now stands in section 11. The invariant is said there and in section 5, so the intent is met, and adding it to the boards section would be wrong. The author said this openly. The section number in the plan's line and in B5 is out of date. - Minor, not blocking: in `DriverSourceControlSeamTests.cs` the pattern for a git command line sees only a literal directly after `ProcessStartInfo(`, `Start(`, `CommandRequest(`, `RunShellAsync(`, `FileName` or `CommandLine`. A command line such as "git status" held in a variable, or given to `Shell.StartInfo(` or a target-typed `new(`, would pass. No such code is in the engine today: both `CommandRequest` calls take the project's configured commands. - Outside this step: messages in `Driver.cs`, `PlanBranches.cs`, `Catalogue.cs`, `RepositoryList.cs`, `SourceRepositories.cs` and `StepTools.cs` still name git to the reader, such as "It needs git 2.38 or later". The task did not ask the scan to refuse them. They would be wrong with another source control, and sit loosely beside the new words "reference nothing specific to any source control"."

## Files reported changed

- `AGENTS.md`
- `docs/salon/design.md`
- `src/Salon.Engine/ScanProbe.cs`
- `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`
- `tests/Salon.Engine.Tests/ProcessSourceTests.cs`
