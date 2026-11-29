# The files a step changed

**Status:** A1 to A3, B1 to B5 and C1 verified in the code. C2 awaits a human or a check run. C3 is the human's.

## Why

The Desk, 2026-11-29, of SAL-TK-62: "Salon says it 'changed no files', but the work is on
main. … I'd treat that line as a reporting glitch." The merge (`5e3c264`) brings in all three
test files the task was asked to change.

The human, the same day, of taking the files from git instead: "we must accommodate multiple
'alongside' agents working in a branch (though in well-defined scopes)."

## What the log and the code show

Task `20261129-2049-direct` (SAL-TK-62), read 2026-11-29:

- Its `events.jsonl` has 51 `Edit` calls and no `fileChanged` event. `20261129-2056-reviewed`
  is the same. The other tasks of the day have between 3 and 41 `fileChanged` events.
- **The file list is guessed from tool calls.** `ClaudeStream.Assistant` makes an
  `AgentFileChanged` from a file tool's `file_path`, and `ClaudeStream.Relative` keeps it only
  when the path is absolute and under the working directory. Both tasks' agents gave paths
  relative to it (`tests/Salon.Engine.Tests/InterveningTests.cs`), and every one was dropped
  as outside the repository. `20261129-2056-direct` gave absolute paths and was listed.
- **A file written another way is never listed**, by `Bash` or by a tool's build, however the
  path is given.
- That list is all an attempt's `Files` hold (`TaskView`, `FileChanged`). `Desk.Report`,
  `Desk.Status` and the page's "Files changed" read them.
- **What was done is not affected.** Whether a step changed nothing, its scope, and its commit
  are decided from git: `Repo.ChangedPaths(worktree)` (`git status` of the attempt's own
  worktree, against the commit it began at) and `CommitAll` of the same worktree.
- A task's steps run one at a time, each attempt in a worktree of its own (design.md,
  "Swarms", decided 2026-11-28). Work alongside is several tasks, each on its own branch.

## Proposal

- **An attempt's files are those its own commit took.** The driver records, on
  `StepFinished`, the paths `ChangedPaths` gave for the attempt's worktree just before
  `CommitAll` committed them: exactly what that commit holds over its parent. That stays true
  however many agents commit to the same branch, before or after it; neither the branch
  against the base nor anything outside the attempt's worktree is read.
- **The live list still fills while a step runs**, from tool calls, and counts a path given
  relative to the working directory. When the attempt finishes with a recorded list, that list
  replaces it. A log written before this keeps the live list.
- **Agents sharing a worktree** are not built here: nothing shares one. If they ever do, each
  agent's commit must take only the paths in its own step's scope, or one agent commits
  another's work. With disjoint scopes that is a filter at `CommitAll`, and the recorded list
  is then right with no further change. `design.md` says so beside the swarm proposal.

## Open

- An attempt that ends well but leaves no commit (a verify step, or a later author step that
  undid its own edits): is its recorded list empty, so the live list it made is replaced by
  nothing? Default taken below: yes, since nothing it wrote was kept.

## As built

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
