# Authors can delete files

An author step has no way to delete a file. SAL-TK-244 removed the `TooltipService` class and
left `src/Salon.UI/TooltipService.cs` empty. The owner split the deletion into SAL-PL-19q.2,
and SAL-TK-245, started for it, called `cannot_do` six seconds in, having changed nothing. This
plan gives an author step a `delete` tool, so that a file is deleted and never left emptied.
The person, 2026-12-09: "Can we consider what happened with SAL-TK-245, and how we might repair
it and accomodate deletions in future." Then, of the plan proposed: "Yes, let's do it."

Territory: src/**, tests/**, docs/salon/design.md

## What is there already

### What an author is given

- `ClaudeCommand.AuthorTools` in `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs` is
  `Read,Glob,Grep,Edit,Write`. None of these removes a file, and a step has no shell.
- Salon's own tools follow from rights. `Rights.Held` in `src/Salon.Core/Rights.cs` gives an
  author with a write scope the right `write`, whose summary says it "Offers no tool of
  salon's". `Rights.ToolsOf` maps each held right to tool names; `--allowedTools` is built
  from those names.
- `PromptBuilder` in `src/Salon.Core/PromptBuilder.cs` adds a section for each of salon's tools
  that a step holds, such as "If the work cannot be done" for `cannot_do`.
- `StepTools.CallAsync` in `src/Salon.Engine/StepTools.cs` answers each tool. Calls are taken
  one at a time. `describe_change` and `cannot_do` are answered before the command tools;
  `build`, `test` and `look` refuse to run while files outside the step's scope have changed,
  through the `outsideScope` delegate the driver gives.
- `McpToolServer` in `src/Salon.Tools.Mcp/McpToolServer.cs` declares each tool with
  `[McpServerTool(Name = …)]`.

### After the agent ends, a deletion is already handled

- `GitSourceControl.ChangedPaths` reads `git status --porcelain`, which lists a deleted file.
- The driver's scope check in `src/Salon.Engine/Driver.cs` takes those paths. A path outside
  scope is put back by `PutBack`, which runs `checkout HEAD` for a committed path, or the
  attempt fails.
- `GitSourceControl.CommitAll` runs `git add --all`, which stages a deletion.
- `StillLeftBehind` counts only what a command tool's call changed. A deletion by the agent
  between calls is not counted.

### Testing

- `FakeProvider` in `src/Salon.Providers.Fake/FakeProvider.cs` plays a script's `ToolCalls`
  through `request.Tools.CallAsync`, so a driver test can call `delete` with no model.

## Decided

- 2026-12-09, the person agreed to the proposal: a tool of salon's, not a shell, offered with
  the right `write`, so that salon checks every path it deletes.

## The author's choices

- `delete` deletes files, never folders. A folder that its last file leaves empty is not
  tracked by git and needs no deletion.
- A file git ignores is refused: its deletion would not reach the commit.
- A path out of scope or protected is refused at the call, so the agent is told while it can
  still act. The driver's check after the step stays as it is.

## Open

None.

## Steps

- [x] [[a]] {by SAL-TK-246; small} **Offer delete with write.**
  `src/Salon.Core` gains a class for the tool, beside `CannotDo`, holding its name `delete` and
  the refusal of a path given to it: empty, absolute, reaching outside the worktree with `..`,
  or naming more than 50 paths in one call. The right `write` in `src/Salon.Core/Rights.cs`
  offers `delete` through `Rights.ToolsOf`, and its summary says so. `PromptBuilder` gives a
  step holding `delete` a short section: a file is deleted with `delete`, giving its path
  relative to the worktree, and a file is never left emptied in place of being deleted. Tests
  in `tests/Salon.Core.Tests` show that an author with a write scope is offered `delete`, that
  a verifier and an author with no write scope are not, and that each refused form of path is
  refused.
- [x] [[b]] {after a; by SAL-TK-247} **Answer delete in a step.**
  `StepTools.CallAsync` in `src/Salon.Engine/StepTools.cs` answers `delete`, and
  `McpToolServer` declares it. Each path given is deleted from the step's worktree, or the
  whole call is refused and nothing is deleted, where a path is not a file, passes through a
  link or junction (`WorkingCopyFolders.RequireNoLink`), is ignored by git, or is outside the
  step's scope or protected (the `outsideScope` delegate). The call is recorded in the task's
  log as the other tool calls are, and a deletion is never counted as left behind by a tool
  call. `design.md`, in its paragraph on rights, says that `write` gives `delete`. Tests in
  `tests/Salon.Engine.Tests`, through `FakeProvider`, show a deleted file gone from the task's
  commit; a protected path, a path out of scope, a folder and an ignored file refused with the
  file still there; and a later `build` not refused because of the deletion.
- [x] [[c]] {after b; gate} **Deletion lands.**
  The person reads the change and lands it on main.
- [ ] [[d]] {after c; human} **Finish SAL-PL-19q.2.**
  The person runs the process tier, installs the build with `salon install`, and retries
  SAL-TK-245, so that `src/Salon.UI/TooltipService.cs` is deleted on the branch of SAL-PL-19
  and SAL-PL-19q.2 is ticked by its task.
