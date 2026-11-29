# The files a step changed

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

## Steps

### A. The engine

- [ ] A1. `StepFinished` carries `Files`: the paths of the attempt's commit, empty when it made
  none, and absent in a log written before this. The driver sets it from the attempt's
  `ChangedPaths` at the moment it commits.
- [ ] A2. `TaskView` gives an attempt's recorded `Files` once it has finished with them, and
  its `fileChanged` paths before that or when the log has none recorded.
- [ ] A3. `ClaudeStream` counts a file tool's path given relative to the working directory,
  and refuses one that leads out of it (`..`, or rooted elsewhere).

### B. Tests

- [ ] B1. An attempt whose agent names its files relatively has them in `Desk.Report` and on
  the attempt.
- [ ] B2. A file written by no file tool (as by a command) is listed once the attempt has
  committed it.
- [ ] B3. An attempt's files are its own commit's only, when the task branch also holds an
  earlier attempt's commit of other files.
- [ ] B4. A log written before `Files` was recorded reads as before.
- [ ] B5. A relative path that leads out of the working directory is not counted.

### C. Record

- [ ] C1. `design.md`, beside the swarm proposal: agents sharing a worktree would each commit
  only their own scope's paths.
- [ ] C2. Build with no warnings; the first tier passes; the process tier passes for the
  files touched.
- [ ] C3. (human) A task whose agent gives relative paths is told to the Desk with its files.
