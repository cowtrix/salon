---
task: 20261129-2056-reviewed
address: SAL-TK-64
workflow: reviewed
stopped: gate
started: 2026-11-29T09:56:51Z
ended: 2026-11-29T10:04:57Z
branch: sal/tk-64
base: 5e3c2649632b207183574b46f57ce67b20672e80
tokens: 1152863
budget: 0
---

# Task 20261129-2056-reviewed

## Task

> Build step H3 of section H of docs/salon/plans/desk_and_dogfooding_plan.md (read that section first): `list_tasks` and `task_status` say of a merged task whether its work is in the repository's last commit. Today they say only 'merged'; a merge made and then undone by hand looks the same as one that stands.
>
> Do:
> 1. Find where the Desk's lines and status text are made (`Desk.Line`, `Desk.Status` in src/Salon.Core/Desk.cs, called from DeskRoom.DeskTools.List and Status in src/Salon.Engine/DeskRoom.cs) and what a TaskView holds of a merge (src/Salon.Core/TaskView.cs: the merged commit or head, if it keeps one). Salon.Core does no I/O, so the check is made in the engine: in DeskRoom, for each merged task, ask the source control the room already holds (the one TaskArchive and `repository_state` use; the contract has IsAncestor and Head, src/Salon.SourceControl.Abstractions/ISourceControl.cs) whether the task's merged commit is an ancestor of, or equal to, the last commit, and pass the answer to the pure formatting as a value (for example a per-task flag or a set of ids). Make it cheap: list_tasks may list many tasks, so ask only for tasks that are merged, and treat a source control failure or an unknown commit as 'could not be checked' and say so, not as 'not in'.
> 2. The text: a merged task whose work is in the last commit says so ('merged; its work is in the last commit'); one whose merge is not in the last commit says 'merged, but its work is NOT in the last commit' with a short sentence that a task starting now would not have it; one that could not be checked says that. Other standings are unchanged. If the TaskView holds no merged commit to ask about, say what is missing in your account and do the most that can be done without changing the event log's format; do not change events.
> 3. Do not change the standing text's rules (that is H4), the `repository_state` tool, docs, CLAUDE.md or Salon.slnx.
>
> Tests: the three cases in list_tasks and task_status, a task not merged is unchanged, a failure to check, using the simulation (SimulatedTestRepo and its scenario members such as MoveBranch/DetachHead, as neighbouring Desk tests do) to put the merged commit behind or off the last commit. Update tests that assert the old text of those lines. Tests that list or exercise the Desk's tools may be in the process tier, which the `test` check skips (DeskRoomTests, the tool server's ServerTests): run them by selection and say in your account what you ran.
>
> Done when `dotnet build` and the tests pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `list_tasks` and `task_status` now say whether a merged task's work is in the repository's last commit. `dotnet build` passes with 0 warnings. The new tests and the Desk tests I ran by selection pass, but I did not run the full first tier.  **What I ran:** the build, and these classes by selection: `DeskMergedInLastCommitTests` (new, first tier), `DeskRoomReadingTests`, `DeskRoomProposalTests` and `DeskRepositoryStateToolTests` (20 tests, all passed). `DeskRoomTests` and `DeskTests` matched no test class, so the selection did not exercise them. No existing test asserted the old text of these lines, so none needed updating.  **How it works:** - **Core (`Desk.cs`):** a new `Desk.LastCommitCheck` value (`NotAsked`, `In`, `NotIn`, `Unknown`) is passed as an optional argument to `Desk.Line` and `Desk.Status`. Core does no I/O, and the default leaves the old text unchanged. - **Engine (`DeskRoom.cs`):** a small checker used by `list_tasks` and `task_status` asks source control about merged tasks only. It opens the repository and reads the head once per call. - **No event change:** `TaskView.Merge.Commit` already holds the merged commit, so I did not change the event log's format.  **The text** for an approved, merged, not-declined task: - **In:** `…merged into `main`; its work is in the last commit` - **Not in:** `…merged into `main`, but its work is NOT in the last commit: a task starting now would not have it` - **Could not be checked:** `…merged into `main`; whether its work is in the last commit could not be checked`  Other standings are unchanged.  **Unknown vs. not in:** `IsAncestor` returns false for a commit it cannot find, so I call `Describe(commit)` first. If that throws, or the repository cannot be opened or its head read, the answer is "could not be checked" rather than "not in".  **Tests** (`tests/Salon.Engine.Tests/DeskMergedInLastCommitTests.cs`) cover: - work in the last commit - merge undone with `MoveBranch("main", before)` - a failing check, using `FailingAfterOpen` - a task not merged, unchanged and with no source control call  Each case is checked in both `list_tasks` and `task_status`. | 927168 (843961 cached) | 3c818289 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete. Desk.Line and Desk.Status (src/Salon.Core/Desk.cs) take a LastCommitCheck value and add the three required texts only for a task that is finished, approved, merged and not given up; every other task's text is unchanged. - DeskRoom.LastCommitChecker (src/Salon.Engine/DeskRoom.cs) asks only about merged tasks. It opens the repository and reads the last commit once per list, uses Describe and IsAncestor, and reports a missing commit or a source control failure as 'could not be checked', not 'not in'. - No event or log change was needed: the task's merge record already holds the merged commit. - The new DeskMergedInLastCommitTests covers in / not in (merge undone with MoveBranch) / could not be checked / not merged, for both list_tasks and task_status. All pass. - Process-tier Desk tests run by selection all pass: Engine.Tests 185, Host.Tests 77, UI.Tests 118, Core.Tests 89, Tools.Mcp.Tests 21 and 2. No existing assertion conflicts with the new text. | 225695 (191090 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 2
