---
plan: SAL-PL-22
outcome: landed
approved: 2026-12-09T06:57:38Z
ended: 2026-12-09T08:40:45Z
branch: sal/pl-22
into: main
base: 20ed3ef0d08b64a0aa2c26ded8fb733e3e0a7c57
tokens: 438562
budget: 944615
---

# Plan SAL-PL-22

Landed: its last gate, c, landed in main. At that landing these waited on the person to be marked done: SAL-PL-22d.

## Steps

- **a** **Offer delete with write.** `src/Salon.Core` gains a class for the tool, beside `CannotDo`, holding its name `delete` and the refusal of a path given to it: empty, absolute, reaching outside the worktree with `..`, or naming more than 50 paths in one call. The right `write` in `src/Salon.Core/Rights.cs` offers `delete` through `Rights.ToolsOf`, and its summary says so. `PromptBuilder` gives a step holding `delete` a short section: a file is deleted with `delete`, giving its path relative to the worktree, and a file is never left emptied in place of being deleted. Tests in `tests/Salon.Core.Tests` show that an author with a write scope is offered `delete`, that a verifier and an author with no write scope are not, and that each refused form of path is refused.
  Size: small. SAL-TK-246 (150,348 weighted tokens): merged.
- **b** **Answer delete in a step.** `StepTools.CallAsync` in `src/Salon.Engine/StepTools.cs` answers `delete`, and `McpToolServer` declares it. Each path given is deleted from the step's worktree, or the whole call is refused and nothing is deleted, where a path is not a file, passes through a link or junction (`WorkingCopyFolders.RequireNoLink`), is ignored by git, or is outside the step's scope or protected (the `outsideScope` delegate). The call is recorded in the task's log as the other tool calls are, and a deletion is never counted as left behind by a tool call. `design.md`, in its paragraph on rights, says that `write` gives `delete`. Tests in `tests/Salon.Engine.Tests`, through `FakeProvider`, show a deleted file gone from the task's commit; a protected path, a path out of scope, a folder and an ignored file refused with the file still there; and a later `build` not refused because of the deletion.
  Size: unmarked. SAL-TK-247 (254,383 weighted tokens): merged.
- **c** **Deletion lands.** The person reads the change and lands it on main.
  Landed 2026-12-09T08:40:45Z.
- **d** **Finish SAL-PL-19q.2.** The person runs the process tier, installs the build with `salon install`, and retries SAL-TK-245, so that `src/Salon.UI/TooltipService.cs` is deleted on the branch of SAL-PL-19 and SAL-PL-19q.2 is ticked by its task.
  Not done.

## Landings

- 2026-12-09T08:40:41Z gate c: approved by cowtrix.
- 2026-12-09T08:40:45Z gate c: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

438,562 of 944,615 weighted tokens used: 404,731 by its tasks, 33,831 by its owner's turns.
- Approved with 944,615 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-246: refused 1, review finding 1.
- SAL-TK-247: nothing new 1, review finding 1.
