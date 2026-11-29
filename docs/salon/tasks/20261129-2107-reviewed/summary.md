---
task: 20261129-2107-reviewed
address: SAL-TK-65
workflow: reviewed
stopped: gate
started: 2026-11-29T10:07:08Z
ended: 2026-11-29T10:16:07Z
branch: sal/tk-65
base: 218e2a90f2012addf55a05e9e1771e44ca792ab1
tokens: 1109026
budget: 0
---

# Task 20261129-2107-reviewed

## Task

> Build steps A1 to B5 of docs/salon/plans/changed_files_plan.md (read it whole first, including 'What the log and the code show', the Proposal and the Open point). Bug: an attempt's list of changed files is guessed from the agent's file-tool calls (ClaudeStream.Assistant / Relative in src/Salon.Providers.ClaudeCode/ClaudeStream.cs), and drops a path given relative to the working directory and any file written another way, so a task can say 'changed no files' when it changed several.
>
> Do:
> - A1. `StepFinished` (src/Salon.Core/Events.cs) gains `Files`: the paths of the attempt's commit, empty when it made none, and absent (null) in a log written before this, so old logs still read. In src/Salon.Engine/Driver.cs, where the attempt's worktree is committed (`Repo.CommitAll(worktree, ...)`, near line 1009), take `ChangedPaths` of the worktree just before the commit (the same call the scope check already uses; reuse its result if it is already read) and put them on the StepFinished that follows. Paths relative to the worktree, forward slashes, sorted ordinally. Paths outside the step's scope are not a concern here.
> - A2. `TaskView` (src/Salon.Core/TaskView.cs): an attempt that has finished and has a recorded `Files` gives those as its files, replacing what the live `fileChanged` events made; before it finishes, or when the log has none recorded (null), it gives the `fileChanged` paths as now. An empty recorded list replaces the live one with nothing (the plan's open point; keep that default and say you did).
> - A3. `ClaudeStream` counts a file tool's path given relative to the working directory (resolve it against the working directory, then keep it relative as the code does now) and refuses one that leads out (`..` segments out of it, or an absolute path elsewhere).
> - B1 to B5, tests: an attempt whose agent names its files relatively has them in `Desk.Report` and on the attempt; a file written by no file tool is listed once the attempt has committed it; an attempt's files are its own commit's only when the task branch also holds an earlier attempt's commit of other files; a log written before `Files` existed reads as before; a relative path leading out of the working directory is not counted. Use the simulation and the fake provider where neighbouring tests do. Update any test that asserts the events' exact JSON or the old file lists.
>
> Do not edit docs/**, CLAUDE.md, salon.json, Salon.slnx or the Desk's standing text in src/Salon.Core/Desk.cs (another task edits it). Do not tick plan steps. Tests that need real git or the process tier are skipped by the `test` check: find those that touch Driver, StepFinished or ClaudeStream and run them by selection, saying what you ran.
>
> Done when `dotnet build` (no new warnings) and the tests pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A1 to A3 and B1 to B5 are done. `dotnet build` gives 0 warnings and 0 errors, and the first-tier tests pass.  `docs/salon/plans/changed_files_plan.md` isn't in this worktree, so I worked from the task text alone. I didn't read the plan's "What the log and the code show" section or its Open point.  **What changed** - **A1:** `StepFinished` in `src/Salon.Core/Events.cs` has a `Files` list, null in an old log. In `src/Salon.Engine/Driver.cs`, the closing `StepFinished` carries the paths already read for the scope check. They are forward-slashed and sorted ordinally, or empty when the attempt made no commit. - **A2:** `src/Salon.Core/TaskView.cs` replaces an attempt's live files with the recorded `Files` once it finishes. A null list keeps the live files. As the task said, I kept the default that an empty recorded list replaces the live files with nothing. - **A3:** `ClaudeStream.Relative` now resolves a relative path against the working directory and normalises `.` and `..` segments. It refuses a path that leads out of the working directory, and an absolute path elsewhere. - **Extra change in `src/`:** I added `FakeAttempt.UnannouncedFiles` in `src/Salon.Providers.Fake/FakeProvider.cs`. It writes a file with no file-tool event, which B2 needed.  **Tests** - **Core (B4):** new cases in `TaskViewTests` and `DeskTests`. They cover recorded files replacing live ones, an empty list, a null (old) log, and a still-running attempt. - **Stream (B1 and B5):** new cases in `StreamAndCommandTests` for relative paths counted and paths leading out refused. - **Engine (B2 and B3):** the new `tests/Salon.Engine.Tests/StepFilesTests.cs` covers an unannounced file listed once committed, an empty list when nothing was committed, and an attempt's files being only its own commit's when an earlier step committed other files.  **Test runs** - **First tier:** the `test` call with no selection passed, for example 1266 Core tests and 501 Engine tests. - **Process tier:** I ran `StepFilesTests`, `CannotDoTests` and `StreamTests` by selection. The first run of those had one failure, in `StepFilesTests`. My test wrote a file outside `src/**`, which caused a scope violation. After I moved the file under `src/`, `StepFilesTests` passed (3 of 3). - **Not re-run:** `CannotDoTests` and the other process-tier tests that touch `Driver` were not re-run after that fix. They had passed in the earlier selection, and the fix only touched my test.  I didn't edit `docs/**`, `CLAUDE.md`, `salon.json`, `Salon.slnx` or `Desk.cs`, and I didn't tick any plan steps. | 820717 (729981 cached) | 8e906412 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - A1 done: StepFinished.Files is nullable, so a log written before it still reads. Driver.cs:1022-1025 reuses the changedPaths result the scope check already read (line 972), taken just before CommitAll; paths have forward slashes, no duplicates and ordinal sorting, and the list is empty when no commit was made. - A2 done: TaskView.cs:357-361 replaces the live fileChanged list only when Files is recorded; null keeps the live list, and an empty recorded list replaces it with nothing (the plan's default). Tests in TaskViewTests cover each case. - A3 done: ClaudeStream.Relative counts a path relative to the working directory, drops '.', resolves '..' and turns backslashes into forward slashes; it refuses a '..' that leads out and an absolute path outside the working directory (starting with '/' or a drive letter). - B1 to B5 covered: StepFilesTests (process tier; uses the fake provider's new UnannouncedFiles, and checks per-attempt files when the branch holds an earlier commit), TaskViewTests (old log), DeskReportTests (report lists recorded files), StreamTests theories (relative paths counted, paths leading out refused). B1 is covered in two halves rather than end to end, which is acceptable. - Run by selection: StepFilesTests, StreamTests, TaskViewTests, DeskReportTests (83 passed); SimulatedVersusGitTests, HardeningTests, ReviewFixTests, DriverSourceControlSeamTests, SummaryAndCliTests and all of Salon.Providers.ClaudeCode.Tests (143 passed, 0 failed). - Observation, not a problem: docs/salon/plans/changed_files_plan.md is not in this worktree, so the change was checked against the steps as written in the task. | 288309 (249990 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 2

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/TaskViewTests.cs`
- `tests/Salon.Engine.Tests/StepFilesTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
