---
task: 20261227-0333-reviewed
address: SAL-TK-977
workflow: reviewed
steps: SAL-PL-89g
stopped: reviewed
started: 2026-12-26T16:33:29Z
ended: 2026-12-26T17:33:59Z
branch: sal/tk-977
base: 3402237a2201d0cb5a9ca2b0b1a4e85020c1af0a
tokens: 935834
by-model: claude-opus-5-6=208045, claude-sonnet-5-6=519744
budget: 0
---

# Task 20261227-0333-reviewed

## Task

> Goal: a quiet plan round costs next to nothing for plans that have ended, and nothing is seen later than today. The rule is the request's: nothing may become stale; a change by another process, by git or by hand is seen as soon as now; a crash leaves nothing wrong. Where a saving and the rule conflict, the rule wins.
>
> In the plan's document, read "What is there already" and "The author's choices" first.
>
> ## Where to start
>
> **`src/Salon.Engine/PlanScheduler.cs`**
> - `Ready` makes a `PlanLog` for each plan folder and calls `log.State()` up to three times: at the top, after `DropCutOff`, and for `Owed` after `Read`, because `Read` may have moved the log. These are the folds to reduce to one a look.
> - `_read` keeps each plan's reading by log sequence, branch tip and the commit of `main` it was read from. `_unmetPlan` marks a reading in which a step waits on another plan. Such a reading is now dropped and made whole again each look.
> - `Read` has an early return for a plan that has landed with nothing in flight and no step ready. It is the natural place to recognise an ended plan, but see the first two traps.
>
> **Stamps.** `PlanLog.Stamp()` gives the length and last write time, and null for no log. Take the stamp before folding, as `UnfinishedTasks.Read` in `PlanTasks.cs` does, so that a line written during the fold is seen next look. Ask the file itself, not a folder listing. `LandedWork.cs` keeps squashes of logs by stamp in the same way and is a good precedent.
>
> **Shape.** Keep the folded states together in one small place, not spread through `Ready`. SAL-PL-89t will share them with `OwnerNews` and move them to a class of their own. Do not do that sharing here.
>
> ## Traps
>
> 1. "No step is ready" does not mean "nothing waits". `PlanSchedule.Ready(...)` is also empty when an open step waits on something outside the plan: another plan, or a task. `_unmetPlan` is set only for a plan, never for a task. A landed plan with such a step (added later by a change, for instance) can become ready because `main` moved, so it is not ended and must be read again when `main` moves. Only a plan with no open step still waiting is independent of `main`.
> 2. `state.Owed` must be null too. A plan that still owes checks is not ended.
> 3. An unmerged, undropped task of an ended plan can have a start that was cut off without any log moving. The form of `DropCutOff` that takes the folded state must still look at such tasks each look. `Drop` in `PlanTasks.cs` already decides under the plan's lock through `log.Append`, which reads the log again. That is the reading before writing; keep it.
> 4. An act in this look (a landing, a taking in, a dropped start) moves the plan's log. The kept state must not be used past it. The changed stamp shows this if it is asked again after the act.
> 5. `OutsideMet.Holds` folds the awaited plan's log on every call. If the waits are judged again each look through it as it is, an ended plan that others wait on is folded each look. Let it take the scheduler's kept states, for example through a form that is given how to read a plan's state. `src/Salon.Engine/OutsideMet.cs` is not in this step's `Files:` but is within the plan's territory. Its other callers stay as they are.
> 6. `CheckAsync` runs apart from the round. It must not touch the kept states or the reader; it goes on reading the plan's log itself.
>
> The branch tip is still asked every look. It comes from the reader's kept tips, so it costs no further git process.
>
> An ended plan starts nothing, so the scheduler need not count its spending at all.
>
> ## Spending
>
> - `SpendingLimit.Remembers` already keeps a log's usage, unweighted, by length and time, for `Plan` and `TryPlan`. Use it. Count the logs read at the places that really read one, not where a kept answer is given.
> - `Read` and `Cap` list the tasks folder through `Logs(period)`. Leave that alone: it is the repository's limit and a Specialist's cap, not a plan's count.
> - `SpendingLimitFactory.Listed` and `For` are also called for a single use by the command line, the Desk's and owners' rooms and the Specialists' pictures. Add new forms for the remembering limits, and leave those two and their callers as they are.
> - `PlanRunner.cs` hands the scheduler its limit where it calls `schedulers.For(...)`, as `owned?.Spending ?? spending.For(root)`. The remembering limit must live as long as the scheduler, or it remembers nothing. `Limit(repository)` in the same file is made for each ask and stays so.
> - The Specialist's grant is asked in `PlanLandings.Unauthorised`, through `DelegatedWork.Refusal(spending, ...)`, for each merged task whose log names a Specialist.
>
> ## Not this step's
>
> - `OwnerNews` still folds plans itself, for its news and gates. That is SAL-PL-89t's. So count folds on the scheduler's own counter, not over a whole round of the runner.
> - The feed's own count of what a plan has used.
>
> ## Tests
>
> - Copy the shape of `tests/Salon.Host.Tests/RunnerCountsTests.cs`, mainly `A_quiet_round_asks_git_no_more_for_many_ended_plans_than_for_few`: `LargeWorld.OnSimulated`, `AddEnded`, the plans' branches made by the test, two rounds with their checks, then one counted. Its `Scheduling` hook gives the test the scheduler. `A_branch_moved_by_hand_is_seen_by_the_next_round` there is the pattern for a branch moved by git.
> - `LargeWorld.AddEnded` makes every eighth plan a declined one. Leave the figures of its existing members as they are, because `RoundCost` measures with them.
> - For the wait: `A_step_after_another_plans_step_starts_once_that_landing_is_merged_and_its_own_branch_has_taken_it_in` in `tests/Salon.Engine.Tests/PlanLandingTests.cs`. Also test trap 1 with a landed plan whose added step waits on a task.
> - For a cut-off start, see `PlanSchedulerTests.cs`; for `Remembers`, `SpendingLimitTests.cs`; both in `tests/Salon.Engine.Tests`.
> - For the landing of a Specialist's work I found no ready test that lands such a plan by a round. `ReshapedPlanTests.cs` in `tests/Salon.Host.Tests` shows how to commit a Specialist's definition and activate it. `A_squashed_plan_landing_is_heard_for_anothers_work_in_it_and_not_for_its_own` in `tests/Salon.Engine.Tests/SpecialistEventsTests.cs` makes a Specialist's task and lands it on a plan's branch. The merged task needs its `events.jsonl` and `workflow.json` in its task folder, since the landing reads both. Check that the test fails when the scheduler is given a limit that knows no Specialist.
> - Counter precedents: `TaskListing.Listings` and `PlanScheduler.Kept`. Compare exact numbers, not text: a search for "BranchTips 1" also matches 10 to 19.
> - Prefer comparing few ended plans with many, and zero folds for ended plans, over fixed totals that break with every new fixture.
>
> ## Manual
>
> In `docs/salon/manual/server.md`, "How the feed reads":
> - Extend "A plan round's reads" with which plans a round reads again, and when.
> - If you touch "The task folders", note that it leaves out that the scheduler also drops the listing after a landing or a taking in.
> - Check that the last bullet, on what a plan has used, is still true of the feed.
> - Leave "A document at a commit" and "The Specialists" alone: SAL-PL-89v may be changing them now.
>
> ## Done when
>
> With many ended plans, a quiet round, and a round after `main` moved, fold none of them and read no unmoved task log to count spending, and each stale case named in the step has a test that fails without its guard. In your report, name any case in which something is now seen later than before, however rare.
>
> The step's line, as the user approved it: **Leave ended plans unread.** `PlanScheduler.Ready` keeps each plan's folded state by its log's length and last write time, and folds a log once a look. A plan that has landed whole, with nothing owed and nothing waiting, is not read again while its log and its branch tip stand, whatever `main` has moved to. A plan with a step waiting on another plan keeps its reading and judges only the waits again. `PlanTasks.DropCutOff` gains a form that takes the folded state and reads the log again only before writing, for the scheduler; the other callers of `DropCutOff` stay as they are. The count of a plan's spending stops reading every plan task's log in each round. `SpendingLimitFactory` in `Factories.cs` gains a limit that counts what `Listed` counts and also sets `SpendingLimit.Remembers`, and `OwnerNews.Spending` in `OwnerNews.cs` is that limit. Where a repository has no `OwnerNews`, `PlanRunner.cs` hands the scheduler the limit of `SpendingLimitFactory.For`, remembering too. The scheduler is not handed the limit of `ForPlans`, which knows no Specialist, while a landing asks the scheduler's limit for a Specialist's grant. `SpendingLimit` and the scheduler count the logs they read, for the tests. Tests count log folds and log reads over `LargeWorld` with ended plans and catch: a quiet round, or a round after `main` moved, that folds ended plans; a quiet round that reads an unmoved task's log again to count spending; spending written by another process and not counted; a landing of a Specialist's work refused because the scheduler's limit knows no Specialist; an event appended to an ended plan's log by another process and not seen; an ended plan's branch moved by git and not seen; and a wait met by another plan's landing and not noticed.
>
> This is step SAL-PL-89g of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Ended plans are now left unread, and `SAL-PL-89g` is ticked. In the tests, a quiet round folds none of them, and a round after `main` moved folds none either.  **What changed** - **Folding:** the scheduler folds a plan's log again only when its length or last-write time has moved. - **Ended plans:** a plan that has landed, owes no checks and has no open step still waiting isn't read again while its log and branch stand. - **Waits:** a step waiting on another plan or a task is still checked every round, using the kept plan states. - **Spending:** it's counted only when a step could start, and each log is read again only when it has moved. - **Manual:** "How the feed reads" in `server.md` describes this.  **Testing** - The build passes, as do all 3,510 engine and 639 host tests in the first tier. - I didn't run the process, slow, live or flaky tiers, so nothing was tried against real git. - Each stale case named in the step has a new test in `EndedPlanCountsTests.cs` that failed when its guard was removed. - The "no checks owed" condition on ended plans has no test, because removing it changes nothing you can see: owed checks are read from the log every round anyway.  **Seen later than before, all rare** - A task log that can't be read now counts towards spending as it did when last read, or as nothing if it never was. The plan had already chosen this. - A plan or task log rewritten with exactly the same length and last-write time would be missed. Logs only grow, so that takes a hand edit that also restores the time. - A plan waiting on another plan is no longer reread every round. It's reread when its log, its branch, `main` or one of its waits changes, or after the scheduler tried a git move for it.  **Outside the step's file list:** I changed `OutsideMet.cs` so the scheduler can check waits through its kept states instead of folding the awaited plan's log each time. Its other callers behave as before.  **Possible existing bug, not fixed:** while writing tests, I found that in a landed plan, an agent step that follows a human step didn't start after the human step was ticked on `main`. The scheduler reads the document on the plan's branch, and nothing brings `main` into it. I listed this as a follow-up in the report. | 451711 | 38cfbdea |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Manual says a wait on a task is asked about every round   docs/salon/manual/server.md, "A plan round's reads", now says: "A step that waits on another plan or on a task is asked about again in every round." That is false for a task. PlanScheduler.Ready (line 243) keeps the waits only where _unmetPlan is set: `_unmetPlan ? [.. _asked] : []`. OutsideMet.Holds never sets unmetPlan for a task. So a plan whose only outside wait is on a task has an empty Waits list, and is judged again only when its own log, its branch tip or the repository's branch moves.      The difference can be met. Driver.Squash and Driver.MergeBack move the repository's branch first and append `Merged` to the task's log after it. A round that falls between the two reads the plan with the wait unmet and keeps that reading. The `Merged` line then moves nothing the scheduler compares, so the wait is not noticed until the branch moves again. The code did the same before this change, so it is no regression, but the manual now promises the opposite.      Either make the text true of the code (a wait on another plan is asked about in every round; a wait on a task when the repository's branch, the plan's branch or its log moves), or keep the unmet task waits in the reading too, so that they are judged each round as the sentence says, with a test in which `Merged` is appended after the branch moved and a round came between.      In the same passage, the sentence before says a plan is read again "only when its log, its branch's tip or the repository's branch has moved". It is also read again when a kept wait changes, so "only" is wrong there. The edited line in "The task folders" ("each landing or taking in that the scheduler makes, and once a lock ... a plan's log).") is also left unwrapped, at about 150 characters where its neighbours stop near 95. - to fix: _asked grows every quiet round while a plan waits   src/Salon.Engine/PlanScheduler.cs. The check of kept waits in Ready (line 237, `read.Waits.Any(wait => Holds(wait.Commit, wait.After) != wait.Held)`) calls the private Holds, which always does `_asked.Add(...)` (line 586). _asked is cleared only at line 240, when some plan is read anew. In a quiet round with a plan waiting on another plan nothing is read anew, so each round adds one entry for each kept wait (usually two for each unmet dependency, the plan's tip and the repository's branch) and none is removed. The scheduler lives as long as the server and a round comes every 5 seconds, so the list grows for as long as nothing moves. No decision is wrong, since the list is cleared before each Read, but the comment on the field ("Of the reading under way") does not hold and a quiet round is meant to cost next to nothing. Judge the kept waits by a call that does not record, for example outside.Holds directly with State, and record only from Read. - follow-up: No test holds that a waiting plan keeps its reading   The step says a plan with a step waiting on another plan keeps its reading and judges only the waits again. EndedPlanCountsTests shows that a met wait is noticed, but no test fails if such a plan is again read whole in every round, as before: the count over LargeWorld has no plan that waits on another. PlanScheduler.Readings already gives the number, so a quiet round over the two plans of A_wait_met_by_another_plans_landing_is_noticed_though_no_branch_has_moved_since, expecting no new reading, would hold it. The step's own list of cases does not name this one. - follow-up: A human step ticked on main does not free a landed plan   Reported by the author and consistent with the code: PlanScheduler.Read takes the ticks from the document at the plan's branch tip, and a landed plan with no step ready returns before anything is taken in. So a human step ticked on the repository's branch does not start the agent step after it. The early return was there before this change. | 226652 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-89g` is built and ticked, and the three things the review sent back are dealt with. In the tests, a quiet round folds no ended plans, and nor does a round after `main` moved.  **What changed** - **Folding:** the scheduler folds a plan's log again only when its length or last write time has moved. - **Ended plans:** a plan that has landed, owes no checks and has no open step still waiting isn't read again while its log and branch stand. - **Waits:** a wait on another plan is checked every round, using the kept plan states. A wait on a task alone is checked when the plan is read again, as before. - **Spending:** it's counted only when a step could start, and a task's log is read again only when it has moved.  **Fixed since the review** - **Manual:** `server.md` no longer says a wait on a task is checked every round, or that a plan is reread "only" when its log or a branch moves. I also rewrapped the long line under "The task folders". - **Growing list:** checking kept waits no longer adds to `_asked`, which grew every quiet round while a plan was waiting. - **Missing test:** the waiting-plan test now checks that a quiet round reads neither plan again.  **Testing** - The build passes, and so did the selected scheduler, landing, spending, round-count and text-rule tests after the code fix. I then changed only the waiting-plan test, and `EndedPlanCountsTests` passed (11 tests). - The full first tier (3,510 engine and 639 host tests) last passed on the previous attempt, before this fix. The workflow's `test` check runs it again. - I didn't run the process, slow, live or flaky tiers, so nothing was tried against real git. - Each stale case named in the step has a test that failed on the previous attempt when its guard was removed. - Nothing tests the "no checks owed" condition on ended plans, because removing it changes nothing you can see: owed checks are read from the log every round anyway.  **Seen later than before, all rare** - A task log that can't be read now counts towards spending as it did when last read, or as nothing if it was never read. The plan had already chosen this. - A plan or task log rewritten with exactly the same length and last write time would be missed. Logs only grow, so that takes a hand edit that also restores the time. - A plan waiting on another plan is no longer reread every round. It's reread when its log, its branch or `main` moves, when a wait changes, or while its last reading couldn't be kept (for example, after an attempted git move).  **Outside the step's file list:** I changed `OutsideMet.cs` so the scheduler can check waits through its kept states instead of folding the awaited plan's log each time. Its other callers behave as before.  **Two existing problems, not fixed** (both are follow-ups in the report) - A task's merge moves the branch before its log records `Merged`. A round between the two can miss a wait on that task until a branch or the plan's log next moves. - In a landed plan, ticking a human step on `main` doesn't start the agent step after it, because the scheduler reads the document on the plan's branch. | 68033 | 4b3612dd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A wait on a task can be missed until a branch moves   Driver.Squash and Driver.MergeBack move the branch before the task's log has `Merged`. A plan round that falls between the two reads a plan whose only outside wait is on that task, finds it unmet and keeps the reading. PlanScheduler.Ready keeps waits to judge again only where _unmetPlan is set, which a task never sets. So the `Merged` line is not noticed until the plan's log, its branch or the repository's branch next moves. The code did this before the change, and server.md now says it truly. Keeping the unmet task waits in Reading.Waits too would close it, with a test that appends `Merged` after a round that saw the moved branch. - follow-up: A human step ticked on main does not free a landed plan   PlanScheduler.Read takes ticks from the document at the plan's branch tip. A landed plan with no step ready returns before the repository's branch is taken in, so a human step ticked only on the repository's branch does not start the agent step after it. The early return was there before this change. The kept reading of an ended plan (From is null) now also skips the reread when main moves, with the same outcome. | 189438 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,567 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,567 tests passed

## Tool calls

- implement attempt 1: `search_files` 38, `read_file` 31, `build` 2, `test` 10, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 7, `test` 1
- implement attempt 2: `read_file` 3, `search_files` 2, `list_files` 1, `build` 1, `test` 3
- review attempt 2: `read_file` 7, `search_files` 7, `test` 1

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 195090, 167189
- waited: 22 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: A wait on a task can be missed until a branch moves   Driver.Squash and Driver.MergeBack move the branch before the task's log has `Merged`. A plan round that falls between the two reads a plan whose only outside wait is on that task, finds it unmet and keeps the reading. PlanScheduler.Ready keeps waits to judge again only where _unmetPlan is set, which a task never sets. So the `Merged` line is not noticed until the plan's log, its branch or the repository's branch next moves. The code did this before the change, and server.md now says it truly. Keeping the unmet task waits in Reading.Waits too would close it, with a test that appends `Merged` after a round that saw the moved branch. - follow-up: A human step ticked on main does not free a landed plan   PlanScheduler.Read takes ticks from the document at the plan's branch tip. A landed plan with no step ready returns before the repository's branch is taken in, so a human step ticked only on the repository's branch does not start the agent step after it. The early return was there before this change. The kept reading of an ended plan (From is null) now also skips the reread when main moves, with the same outcome."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OutsideMet.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Host.Tests/EndedPlanCountsTests.cs`
