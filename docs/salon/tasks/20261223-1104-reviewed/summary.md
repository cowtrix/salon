---
task: 20261223-1104-reviewed
address: SAL-TK-714
workflow: reviewed
steps: SAL-PL-67b
stopped: reviewed
started: 2026-12-23T00:04:59Z
ended: 2026-12-23T00:12:24Z
branch: sal/tk-714
base: 98b0e385a1a907b6c29200d9eca783121a0fe14a
tokens: 105331
by-model: claude-opus-5-5=27257, claude-sonnet-5-5=50817
budget: 0
---

# Task 20261223-1104-reviewed

## Task

> Have the page's plan refresh stop opening plan logs that have not changed. All of the change is in `src/Salon.Host/FolderTaskFeed.cs`, in `RepositoryPlans.Refresh`, which starts at about line 552.
>
> What happens now: for each plan folder, the loop takes `log.Stamp()`, the log's length and when it was written. It then always calls `log.ReadIdentified()` and `PlanState.Fold(events)`, at about line 604. Only after that does it compare `before.Stamp == stamp`, at about line 625. So every plan log is read and folded on every refresh, even though the summary says a plan is read again only when something moved.
>
> Wanted:
> - Compare the stamp before opening the log. Where it equals the stamp kept from the last reading, reuse the `identity` and `PlanState` kept from that reading, and do not call `ReadIdentified`.
>   - Keep them with the plan's `Read` record (the `private sealed record Read(...)`, at about line 950), or beside it.
>   - Every later use of `identity` and `state` in the loop takes the kept values. That includes `ReadEscalations`, `RunningChecks.Standing(state)`, `PlanMarksDone.OnInto`, `activity.Tell`, `Landing.Log = identity` and `state.WithAdded`.
> - Treat a log whose plan is not approved, or has no branch or document, the same way. Today it is removed from `_read` and read again on every refresh. Remember its stamp, for example in a small dictionary of name to stamp, and do not open it again until its stamp moves. It must still be left off the page as now, so `changed` and `Plans` must not treat it as a plan.
>   - When its stamp moves, read it again. If it is now approved, it is shown.
>   - Drop such entries when the folder goes, as `_read` entries are dropped now.
> - Leave unchanged everything a refresh looks at when no log moved: the branch's tip (`ResolveBranch` and `BranchExists` through `Ask`), checks under way (`RunningChecks.Lives`), `Runs`/`UnmetLook`, escalations and their spending stamps, and what is unmet. Only the reading and folding of the log is skipped.
> - `_asked.Clear()` on a moved stamp stays as it is.
> - Add a count to `src/Salon.Host/FeedReads.cs` for plan logs opened, for example `PlanLogs` with `CountPlanLog()`, in the style of the counts there. Increment it wherever `RepositoryPlans` reads a plan log's events.
>
> Test, in `tests/Salon.Host.Tests/`, beside the existing tests that use `FeedReads`/`Reads` on the feed:
> - Given approved plans and one plan that is not approved, the first refresh reads each log. A second refresh with nothing changed opens no plan log: the new count does not move.
> - After an event is appended to one plan's log, the next refresh opens that log only, and the page shows the change. Use any event whose effect shows in `Plans`.
> - Optionally, a plan that is not approved shows up once an approval is appended to its log.
>
> Done when those tests pass and the existing Host tests still pass. Change nothing outside the step's line. In particular, leave alone the task feed (`RepositoryTasks`) and the work of later steps on finished tasks' logs.
>
> The step's line, as the user approved it: **Plan logs read only when changed.** In `src/Salon.Host/FolderTaskFeed.cs`, `RepositoryPlans.Refresh` compares a plan log's stamp before it opens the log, and uses the state and identity kept from the last reading where the stamp is the same. A log whose plan is not approved is kept in the same way and is not opened again until its stamp moves. What a refresh looks at with no log moved (the branch's tip, checks under way, escalations, what is unmet) is looked at as before. A test in `tests/Salon.Host.Tests/`, through the counts of `FeedReads`, holds that a refresh with nothing changed opens no plan log, and that an event added to a log is shown at the next refresh.
>
> This is step SAL-PL-67b of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `RepositoryPlans.Refresh` now compares a plan log's stamp before it opens the log. An unchanged log is no longer opened or folded. The new tests and the existing Host tests I ran pass; I did not run the full suite.  - **Kept reading:** The plan's `Read` record now holds the `Identity` as well as the `State`. Where the stamp equals the kept one, the loop uses both and does not call `ReadIdentified`. Every later use takes the kept values, including `ReadEscalations`, `RunningChecks.Standing`, `PlanMarksDone.OnInto`, `activity.Tell`, `Landing.Log` and `state.WithAdded`. - **Unapproved logs:** A log whose plan is not approved, or has no branch or document, is remembered by name and stamp in a new `_notShown` dictionary. It is not opened again until its stamp moves, and it is still left off `_read`, so `changed` and `Plans` do not treat it as a plan. The entry goes when the folder goes, when the log file is missing, and when the plan is shown. - **Unchanged looks:** The branch tip, running checks, `Runs`/`UnmetLook`, escalations and unmet checks are looked at as before. `_asked.Clear()` on a moved stamp is untouched. - **Count:** `FeedReads.PlanLogs` and `CountPlanLog()` are added. It is incremented at the one place the feed opens a plan log. - **Tests:** I added three to `tests/Salon.Host.Tests/PlanLogReadTests.cs`.   - With two approved plans and one that is not approved, a quiet refresh opens no log: the count stays at 3.   - An event added to one plan's log opens that log only (4), and its escalation shows on the page.   - The plan that was not approved is shown once an approval is appended to its log.  A plan removed because its document is missing from the branch, or because reading it threw, is still read on every refresh. The task did not ask for those cases to be kept.  I added no package or project reference. | 50817 | 84e4c185 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Plans left off for a missing document re-read logs   In `RepositoryPlans.Refresh` (src/Salon.Host/FolderTaskFeed.cs), two kinds of approved plan are still left off the page and re-read on every refresh: one whose document is not on its branch (the `text is null` branch), and one whose reading threw (the catch). Both remove the entry from `_read` and put nothing in `_notShown`, so their logs are opened and folded on every refresh, as before. The task did not ask for these cases. Keeping them is harder than it looks, because the document can appear when the branch's tip moves without the log changing. So this is worth a later step only if it costs anything in practice. | 54514 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,843 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `list_files` 2, `search_files` 3, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 3, `search_files` 1, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Plans left off for a missing document re-read logs   In `RepositoryPlans.Refresh` (src/Salon.Host/FolderTaskFeed.cs), two kinds of approved plan are still left off the page and re-read on every refresh: one whose document is not on its branch (the `text is null` branch), and one whose reading threw (the catch). Both remove the entry from `_read` and put nothing in `_notShown`, so their logs are opened and folded on every refresh, as before. The task did not ask for these cases. Keeping them is harder than it looks, because the document can appear when the branch's tip moves without the log changing. So this is worth a later step only if it costs anything in practice."

## Files reported changed

- `src/Salon.Host/FeedReads.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Host.Tests/PlanLogReadTests.cs`
