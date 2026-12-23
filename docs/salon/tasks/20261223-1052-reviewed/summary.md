---
task: 20261223-1052-reviewed
address: SAL-TK-710
workflow: reviewed
steps: SAL-PL-66a
stopped: reviewed
started: 2026-12-22T23:53:03Z
ended: 2026-12-23T00:00:14Z
branch: sal/tk-710
base: 6f4793a4dd60959fe4911ccc55534b743dc2b260
tokens: 94209
by-model: claude-opus-5-5=26320, claude-sonnet-5-5=41569
budget: 0
---

# Task 20261223-1052-reviewed

## Task

> Record, in Salon.Core only, that a carried check can come from a task's own check step, and show that carry. You don't change the carry rule itself or any Engine code here: later steps do that.
>
> Where things are on the plan's branch:
> - `CarriedCheck(string Check, string From, int Changed)` is at `src/Salon.Core/PlanRun.cs` near line 332, and its `Said()` is at line 335. Add an optional `string? Task` init property, null by default. Make it skip JSON when null, so older logs serialize and read unchanged. Where `Task` is set, `Said()` names the task, for example "'build' passed at <commit> in task <id>'s check step (n paths changed since)". Where it is null, `Said()` gives exactly the text it gives today.
> - `BranchChecked` is declared in `PlanRun.cs` (line 386), not in Events.cs. Its `Carried` comment (line 399) says "None of a task's merge". Change that comment to say a task's merge may carry checks too. The `CheckResult.Commit` comment is in `src/Salon.Core/Events.cs` near line 549. Change it to say the commit checked, set for every result (a log from before may lack it). Change comments only. Change no behaviour of `CheckResult`.
> - `PlanState` (near line 1020) has `LandingCarried`, `TookInCarried` and `CarriedAt` (line 1026), which has no `BranchFailure.AfterTask` case. Add `TaskCarried` (a list of `CarriedRun`) and fill it in the `BranchChecked { TaskId.Length: > 0 } x` fold (line 1282) with `WithRun(TaskCarried, x.Commit, x.Carried, x is { Failed: null, Passed.Count: 0 })`. The rejected-landing case at line 1281 stays as it is. `CarriedAt(BranchFailure.AfterTask, commit)` reads `TaskCarried`. The taking-in fold (line 1292) keeps filling `TookInCarried`.
> - `src/Salon.Core/PlanSummary.cs`: `TookIn` (line 199) matches any `BranchChecked` with a carry. Narrow it to `TaskId` empty. Add a section, called something like "Carried after a task's merge", placed next to "Carried after taking in" (line 56). Its lines come from a `BranchChecked` with a task's id and a carry. Each line names the task whose merge it was, the commit, and `CarriedRun.Said()`, which already says "No check was run there" when nothing ran.
> - `src/Salon.Core/CitedLogs.cs` `Carried` (line 266) prints `check.Said()`. Make sure the task shows there, either through `Said()` or explicitly.
>
> Tests go in `tests/Salon.Core.Tests/`, in `PlanCarriedTests.cs` or a new file beside it:
> - A `BranchChecked` JSON from before, with no `Task` in its carry, deserializes and folds as before, and `Said()` is unchanged.
> - `CarriedAt(AfterTask, commit)` returns a task merge's carry, and returns null for another commit.
> - The summary says no check ran when every check was carried, and names the source task.
> - A task's carry is listed under the task-merge section and never under "Carried after taking in". A taking-in carry still appears under "Carried after taking in".
>
> Done means: those tests pass, the existing Core tests still pass, and the change stays inside `src/Salon.Core/PlanRun.cs`, `Events.cs`, `PlanSummary.cs`, `CitedLogs.cs`, `tests/**` and the plan's document. Run only the test projects you touch, not the whole suite.
>
> The step's line, as the user approved it: **Record the task as a carry's source.** In `src/Salon.Core/PlanRun.cs`, `CarriedCheck` gains an optional `Task` (null by default), and `Said()` names the task where it is set. `PlanState` gains `TaskCarried`, filled from a `BranchChecked` that has a task's id and a carry, and `CarriedAt` answers `BranchFailure.AfterTask` from it. In `src/Salon.Core/Events.cs`, the comment of `CheckResult.Commit` says it is the commit checked, set for every result, and the comment of `BranchChecked.Carried` no longer says none of a task's merge. `src/Salon.Core/PlanSummary.cs` (line 199) has `TookIn` match every `BranchChecked` with a carry and no test of `TaskId`; the step narrows `TookIn` to a `BranchChecked` whose `TaskId` is empty, and adds a section for checks carried after a task's merge, taken from a `BranchChecked` with a task's id. `CitedLogs.cs` shows `Task` where it prints a carry. Tests in `tests/Salon.Core.Tests/` beside `PlanCarriedTests.cs`: a log from before (no `Task`) reads as before; `CarriedAt(AfterTask, commit)` gives the carry of a task's merge and none for another commit; the summary says that no check ran where all were carried and names the source task; a task's carry is listed under the task's section and never under "Carried after taking in".
>
> This is step SAL-PL-66a of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-66a is done. A carried check can now name the task whose check step passed it, in Salon.Core only. The 13 tests in `PlanCarriedTests` pass; I ran no other test project and no build on its own.  - **`CarriedCheck.Task`:** it is an optional property, null by default and left out of the JSON when null. Older logs read unchanged. `Said()` adds "in task X's check step" when `Task` is set, and gives exactly today's text when it is null. - **Fold:** `PlanState.TaskCarried` is filled from a `BranchChecked` that has a task's id. `CarriedAt(BranchFailure.AfterTask, commit)` reads it. The rejected-landing case and the taking-in fold are as before. - **Summary:** `TookIn` now matches only a `BranchChecked` with an empty `TaskId`. A new "Carried after a task's merge" section sits after "Carried after taking in". Each line names the task whose merge it was, the commit and `CarriedRun.Said()`. - **Comments:** the `BranchChecked.Carried` comment now says a task's merge may carry checks too. The `CheckResult.Commit` comment says the commit checked is set for every result, and that a log from before may lack it. - **`CitedLogs.cs`:** I left it alone. It prints `check.Said()`, so the task shows there through `Said()`. - **Tests:** they cover a log from before with no `Task`, `Said()` with a task, `CarriedAt(AfterTask, …)` for the right and another commit, and the summary naming the source task and saying no check ran. They also check that a task's carry never appears under "Carried after taking in" and that a taking-in carry still does.  No Engine code changed, and I added no package or project reference.  I ticked the step in the plan's document. | 41569 | 927766ba |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Old-log test reads JSON with Web options, not SalonJson   In tests/Salon.Core.Tests/PlanCarriedTests.cs, A_log_from_before_a_carry_named_its_task_reads_and_folds_as_it_did deserializes and serializes with `new JsonSerializerOptions(JsonSerializerDefaults.Web)`. Plan logs are actually read and written by `SalonJson.ParsePlanEvent` and `SerializePlanEvent`, whose `Line` options are camelCase, with WhenWritingNull set globally. The test passes either way for this event. Going through SalonJson would test the reader that really reads the logs, as AGENTS.md asks: 'test it through what depends on it'. | 52640 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,812 tests passed

## Tool calls

- implement attempt 1: `search_files` 5, `read_file` 8, `list_files` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 3, `test` 1, 1 refused

## Friction

- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Old-log test reads JSON with Web options, not SalonJson   In tests/Salon.Core.Tests/PlanCarriedTests.cs, A_log_from_before_a_carry_named_its_task_reads_and_folds_as_it_did deserializes and serializes with `new JsonSerializerOptions(JsonSerializerDefaults.Web)`. Plan logs are actually read and written by `SalonJson.ParsePlanEvent` and `SerializePlanEvent`, whose `Line` options are camelCase, with WhenWritingNull set globally. The test passes either way for this event. Going through SalonJson would test the reader that really reads the logs, as AGENTS.md asks: 'test it through what depends on it'."

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `tests/Salon.Core.Tests/PlanCarriedTests.cs`
