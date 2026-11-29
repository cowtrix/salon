# Changed files plan

**Status:** A1 to A3, B1 to B5 and C1 verified in the code. C2 awaits a human or a check run. C3 is the human's.

**Note on this file.** `changed_files_plan.md` was not in the repository when this was written
(SAL-TK-65 also found it missing, and worked from the task text). It is written here from the
task's own description of the steps and from the code as merged; nothing in it comes from an
earlier version of the plan. The sections 'What the log and the code show' and the open point of
the original, if it existed elsewhere, are not reproduced.

## The bug

An attempt's list of changed files was guessed from the agent's file-tool calls
(`ClaudeStream`), and dropped a path given relative to the working directory and any file
written another way (a shell command), so a task could say it changed no files when it changed
several.

## What the code shows

- `StepFinished.Files` (`src/Salon.Core/Events.cs`): `IReadOnlyList<string>?`, the paths of the
  attempt's commit; null in a log written before it.
- `Driver.cs`: the paths come from `Repo.ChangedPaths(worktree)`, read once before the scope check
  (line 972) and reused for the `StepFinished` after `CommitAll`. Backslashes become `/`, no
  duplicates, ordinal order; an empty list when the attempt made no commit.
- `TaskView.cs` (line 357): on `StepFinished` with a recorded list, the attempt's live
  `fileChanged` list is cleared and replaced. Null keeps the live list. An empty list replaces the
  live one with nothing (the default for the open point, kept).
- `ClaudeStream.Relative`: resolves a path against the working directory, drops `.`, resolves
  `..`, uses forward slashes; refuses a path that leads out by `..`, an absolute path elsewhere
  (leading `/` or a drive letter), and a path that resolves to nothing.

## Steps

### A. The code

- [x] **A1.** `StepFinished.Files`, filled by the driver from the paths it read before the commit.
  Read: `Events.cs:242`, `Driver.cs:972,1009,1022-1025`.
- [x] **A2.** `TaskView` gives a finished attempt its recorded files; before it finishes, or with
  none recorded, the `fileChanged` paths. Read: `TaskView.cs:322-328,357-361`.
- [x] **A3.** `ClaudeStream` counts a relative path and refuses one that leads out.
  Read: `ClaudeStream.cs:172,188-234`.

### B. The tests

- [x] **B1.** An attempt whose agent names its files relatively has them on the attempt and in
  `Desk.Report`. Covered in two halves, not end to end: `StreamAndCommandTests`
  `A_path_given_relative_to_the_working_directory_is_reported_relative` (theory: `src/a.txt`,
  `src\a.txt`, `./src/a.txt`, `src/../b.txt`) for the stream, and `DeskTests`
  `A_report_lists_the_files_the_attempts_commit_recorded_though_no_file_tool_named_them` for the
  report. `TaskViewTests` `A_finished_attempt_with_recorded_files_gives_those_in_place_of_the_live_ones` for the attempt.
- [x] **B2.** A file written by no file tool is listed once the attempt has committed it.
  `StepFilesTests.A_file_written_by_no_file_tool_is_listed_once_the_attempt_has_committed_it`
  (uses `FakeAttempt.UnannouncedFiles`); also
  `A_step_that_made_no_commit_records_an_empty_list_of_files`. The class is
  `[Trait("Tier","process")]`, so the first tier does not run it.
- [x] **B3.** An attempt's files are its own commit's only when the branch holds an earlier
  attempt's commit of other files.
  `StepFilesTests.An_attempts_files_are_its_own_commits_when_the_branch_holds_an_earlier_attempts_commit`.
- [x] **B4.** A log written before `Files` existed reads as before. `TaskViewTests`
  `A_log_written_before_files_were_recorded_keeps_the_live_files_and_reads_as_before` (also asserts
  `Files` is null on the old event), `An_empty_recorded_list_replaces_the_live_files_with_nothing`,
  `Files_not_yet_recorded_show_the_live_ones_while_the_attempt_runs`.
- [x] **B5.** A relative path leading out of the working directory is not counted.
  `StreamAndCommandTests.A_relative_path_that_leads_out_of_the_working_directory_is_not_counted`
  (theory: `../x.txt`, `src/../../x.txt`, `/etc/x.txt`, a `D:` path).

### C. Closing

- [x] **C1.** design.md notes, beside the swarm proposal (section 'Swarms'), that agents sharing a
  worktree would each commit only the paths of their own step's scope, and that an attempt's
  files are those its own commit took.
- [ ] **C2.** `dotnet build` with no warnings, the first tier, and the process tier for the
  touched files (`StepFilesTests`, the stream tests, the tests that touch `Driver`). Not ticked:
  the author of this edit cannot run code. SAL-TK-65's summary says its build gave 0 warnings and
  the first tier passed, and that its reviewer ran the process-tier selections; that is its
  account, not an observation here. Awaits a human or a check run.
- [ ] **C3.** A human reads the result. Left to the human.
