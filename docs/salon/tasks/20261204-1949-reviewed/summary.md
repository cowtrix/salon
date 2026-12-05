---
task: 20261204-1949-reviewed
address: SAL-TK-190
workflow: reviewed
steps: SAL-PL-15d
stopped: reviewed
started: 2026-12-04T08:49:15Z
ended: 2026-12-04T09:00:00Z
branch: sal/tk-190
base: 347efde092b044454474171a38528cb58684c087
tokens: 342457
by-model: claude-opus-5-5=42979, claude-sonnet-5-5=256499
budget: 0
---

# Task 20261204-1949-reviewed

## Task

> Build step SAL-PL-15d of `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`: friction is listed across tasks. Read the plan whole first. Step a is built: `src/Salon.Core/Friction.cs` (`Friction.Of(log, workflow)`, `FrictionItem`, `FrictionKind`) and the `## Friction` section of `src/Salon.Engine/SummaryWriter.cs` (`FrictionLine` shows how an item is put in a line, what is quoted and cut, and how failed tests are named). Reuse these rather than writing second versions.
>
> 1. In `Salon.Engine`, one reader of the items of every task `TaskArchive` (`TaskArchive.cs`) has on this machine, newest first by the item's time. A task whose log or workflow it cannot read is skipped, and the reader says which. Later steps use this same reader: the Desk's `list_friction` (newest 50, with how many are left out) and a page `/friction` (items of the repository's tasks, each leading to its task, and how often each check and test is under `passed unchanged`). So give items whole, with what a caller needs to name failed tests through the check's report reader. Do not build the Desk or page parts.
>
> 2. A command `salon friction` in `src/Salon.Cli`, worked out from the logs on this machine each time (no store of its own). It prints each item with its task, step, kind and text, says that only this machine's tasks are listed, and says which logs were skipped. Some items have no step (a budget stop, the waits summed). Free text from a log is shown only as a quotation.
>
> 3. The plan summary: `PlanSummary.Write` (`src/Salon.Core/PlanSummary.cs`, which is pure: the same input gives the same text) adds under its `## Friction` the counts by kind for each of the plan's tasks and quotes what their agents said. `src/Salon.Engine/PlanSummaries.cs` is what reads and writes; it is called from there and from `PlanLandings.cs`. "None the plan's log has." is said only where neither the plan's log nor its tasks have anything. A task log that is not on this machine or cannot be read must not stop the summary, a landing or a decline, and should not read as a task with no friction.
>
> What agents say is the kind `said`, which step c of the plan adds (the tool `report_friction`). Look at whether it is in `Friction.cs` when you begin. If it is, quote those items, with step and attempt, apart from the counts. If it is not, do not build the tool, its event or the kind: build the rest and use `plan_step` to split d, leaving the quoting of what agents said as a part not built, `after` c. The parts together say what the step said and nothing more.
>
> 4. In `docs/salon/plans/desk_and_dogfooding_plan.md`, mark R3 and R6 as taken up by SAL-PL-15, in the document's manner, without ticking them as if each were done there; leave R5 as it is. R6 is worked out from the logs, not kept in a store. If your step may not write that file, do not call `cannot_do` and do not edit it (the attempt would be discarded): build the rest and split that marking off as its own part with `plan_step`.
>
> Tests cover the reader (order, a log it cannot read), the command and the plan summary (counts, tasks with and without friction, an unreadable task log, and when "None the plan's log has." is said). Build and tests pass. Tick or split the step with `plan_step` according to what you built.
>
> The step's line, as the user approved it: **Friction is listed across tasks.** `Salon.Engine` defines one reader of the items of every task `TaskArchive` has on this machine, newest first, which skips a log it cannot read and says which; `salon friction` prints them with task, step, kind and text, and says that only this machine's tasks are listed; `PlanSummary` adds under its `## Friction` the counts by kind for each of the plan's tasks and quotes what their agents said, and says "None the plan's log has." only where neither has anything; R3 and R6 in `docs/salon/plans/desk_and_dogfooding_plan.md` are marked as taken up by SAL-PL-15 and R5 is left; tests cover the reader, the command and the plan summary.
>
> This is step SAL-PL-15d of the plan in docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built friction listing across tasks, except the quoting of what agents said. The build passed, and the 131 tests I selected by name passed.  **Built** - **Reader:** `FrictionReader.All(TaskArchive)` in `src/Salon.Engine/FrictionReader.cs` returns whole items, newest first, each with its task's address. A task whose log or workflow can't be read, or whose log is empty, is skipped and named with the reason. - **Shared wording:** I moved the item line and the naming of failed tests out of `SummaryWriter` into `FrictionText`, so later steps can reuse them. - **Command:** `salon friction` prints each item with its time, task, step, kind and text. It says only this machine's tasks are listed and which logs were skipped. It reads the tasks of the checkout it is run in. - **Plan summary:** `## Friction` now counts each task's items by kind, and shows a task whose log can't be had as "unknown". "None the plan's log has." appears only when neither the plan nor its tasks have anything. A task that never began and has no log isn't listed in the counts. `TaskArchive.OfMain` reads the main checkout's tasks through the repository already open. - **Documents:** I added a short section to `design.md`, and marked R3 and R6 in `desk_and_dogfooding_plan.md` as taken up by SAL-PL-15 without ticking them. R5 is unchanged.  **Tests** - New tests cover the reader, the command and the plan summary. I also updated the existing `PlanSummary.Write` callers in tests for its new argument. - In the existing last-landing test, the summary no longer says "None the plan's log has.", because its two tasks each have a review finding. The test now expects those counts.  **Left undone** - Quoting what agents said: `Friction.cs` has no `said` kind, so step c isn't built. I didn't add the tool, its event or the kind. I split step d: d.1 is ticked and d.2 (the quoting) waits on c. - The Desk's `list_friction` and the `/friction` page are left to their later steps.  **Not verified** - I didn't run `salon friction` against this machine's real logs. - I didn't run the whole suite; salon's checks run after this step.  I added no package or project references. | 256499 | 1c2d0a91 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Reader: `FrictionReader.All` in `src/Salon.Engine/FrictionReader.cs` lists every task's items, newest first. Each item is given whole, with its `Check` and `Output`, so a later caller can name the failed tests through `FrictionText.FailedTests`. A log that is empty or cannot be read, or a workflow that cannot be read, puts the task in `Skipped` with the reason. Tests cover the order and each of those three cases. - Command: `salon friction` (`src/Salon.Cli/FrictionCommand.cs`) works the list out from the logs on each run and keeps no store. It first says that only this machine's tasks are listed. Each line has the time, the task, the kind, the step and attempt where there is one, and the text. Free text appears only as a quotation, and control characters are removed. It names the logs it skipped. The old `FrictionLine` was moved to `FrictionText.Line` rather than written a second time, so the task summary and the command share one version. - Plan summary: `PlanSummary.Write` stays pure and now takes a friction map from task id to items. It counts each task's items by kind, in a fixed order. A task with nothing gives "none.". A task missing from the map is "unknown", not "none". "None the plan's log has." is said only when neither the plan's log nor any of its tasks has anything. `PlanSummaries.EachFriction` reads from the main checkout. It catches errors from listing the tasks and from each task's log, so an unreadable log does not stop a summary, landing or decline. Tests cover the decline path with an unreadable log and with an empty one. - There is no `said` kind in `Friction.cs` (step c is not built), so leaving out the quoting of what agents said is right. The split of d into d.1 (built, the whole line apart from the quoting) and d.2 (`after c`, the quoting) together says what d said and nothing more. - `desk_and_dogfooding_plan.md`: R3 and R6 are marked as taken up by SAL-PL-15 and left unticked, and R5 is left as it was. This matches the plan's 'Of the three items' paragraph. - Minor style point: `src/Salon.Engine/PlanLandings.cs:219` has no space after a comma in `marked,spending ?? ...`. The build's analyzers did not catch it. - Minor wording point: the command's heading "Skipped, as their logs could not be read:" also covers tasks skipped because their workflow could not be read. The reason given beside each task makes the cause clear. - Possible side effect, not verified: the plan summary now depends on task logs that may keep growing. `PlanSummaries` rewrites the summary when the text changes, so a summary may be committed again more often than before. This does not break the purity contract. - Build and the full first-tier test run passed in the checks. I re-ran FrictionListTests and PlanSummaryTests: 19 passed. | 85958 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,929 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 6, `report` 4, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/plans/desk_and_dogfooding_plan.md`
- `src/Salon.Cli/FrictionCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/FrictionReader.cs`
- `src/Salon.Engine/FrictionText.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanSummaries.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `tests/Salon.Core.Tests/PlanCarriedTests.cs`
- `tests/Salon.Engine.Tests/FrictionListTests.cs`
- `tests/Salon.Engine.Tests/PlanGateMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
