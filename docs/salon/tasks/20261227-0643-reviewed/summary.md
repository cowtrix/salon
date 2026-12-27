---
task: 20261227-0643-reviewed
address: SAL-TK-989
workflow: reviewed
steps: SAL-PL-89k
stopped: reviewed
started: 2026-12-26T19:43:05Z
ended: 2026-12-26T20:29:06Z
branch: sal/tk-989
base: 2bdee064267b3eb0bbd4f13b7cea993399d61ac8
tokens: 830906
by-model: claude-opus-5-6=279601, claude-sonnet-5-6=271704
budget: 0
---

# Task 20261227-0643-reviewed

## Task

> **Where it starts**
> - `src/Salon.Engine/LandedWork.cs`. `In(repository)` wraps `Read` in a `Lazy`, so each lookup reads once. But `OutsideMet.Holds` (`src/Salon.Engine/OutsideMet.cs:32`) makes a new lookup for each wait. Each `Read` lists the tasks and the `plan-runs` folder, and `Recorded` stats every task log and plan log. `_kept` saves the parsing, not the stats.
> - `src/Salon.Engine/TaskListing.cs` is the look. `Open()` begins one, `Dispose()` closes it, `Apart()` begins work that must answer nothing from it, and `Drop()` clears every open look's shared listings. It is opened at `PlanRunner.cs:160`, `FolderTaskFeed.cs:360` and `DeskFeed.cs:776`.
>
> **What is settled**
> - What is read for a look belongs to that look and goes with it, by the same `Drop()` that drops its listings. So `TaskListing.cs` may be changed, though the step does not list it. Do not make a second scope or a second drop.
> - Key by the main checkout's folder: one look covers several repositories.
> - A closed look, work under `Apart`, and no look at all read as they do now. `Judge` gives the same answers as now.
> - `_kept`, by length and last write time, stays as it is.
>
> **What can go wrong**
> - `PlanLog`'s append calls `Drop()` once it holds the lock, before the line is written. Squashes read between that drop and the write would lack the new line. The runner drops again after each command (`PlanRunner.cs:791`), as does the scheduler after a landing or taking in (`PlanScheduler.cs:498`). Check that no squash written in a round can be missed by a later wait of that round, and add a drop where one can.
> - A reading begun before a `Drop()` and ended after it must not be kept for the look.
> - A log that cannot be read carries nothing, as now. Do not let that outlast the look.
>
> **Tests**
> - Copy the fixture of `tests/Salon.Engine.Tests/LandedWorkTests.cs`: `SimulatedTestRepo`, `PlanSquashed()`, and `SquashedLanding.Of`, which writes a squashed landing to the repository and the plan's log. For opening looks in a test, see `tests/Salon.Host.Tests/ListingCountsTests.cs`.
> - Nothing counts log stamps today. Add an internal count for each repository, in the way of `TaskListing.Listings`. `Salon.Engine.Tests` sees internals.
> - Judge several waits through one `OutsideMet` in one look, and hold the count to one reading of the logs. Also hold that the count outside a look is one reading for each lookup, as now.
> - For the landing in the same round, go through the act that really writes the line, not a call of `Drop()` from the test. For another process, write the line to the log's file directly, then open the next look.
>
> **Manual**
> In `server.md`, under "How the feed reads", add to the item "The task folders", or put an item after it: squashes are read once for a look, what drops them, and that one written by another process during a look is seen by the next.
>
> The step's line, as the user approved it: **Read squashes once per look.** The squashes that `LandedWork.In` reads are read once for a look, the scope that SAL-PL-89c defines, not once for each lookup, and are dropped after a take-in, a landing or a merge in that look. Outside a look each lookup reads as now. A test counts log stamps for several waits judged in one round and catches: the reading repeated for each wait; and a squash written by a landing in the same round, or by another process before the next, that a wait does not see.
>
> This is step SAL-PL-89k of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-89k is built: squashes are now read once per look for each main checkout, instead of once per lookup. The build passes and the selected tests pass. The full first tier is left to the `check` step.  **What changed** - `TaskListing.cs` keeps the squashes for the length of a look. The same `Drop()` that clears the listings clears them, and a reading that a drop overtakes is not kept. The plan doesn't list this file for the step; the task said it could be changed. - `LandedWork.cs` reads through that, so `Judge` uses it too. It also counts log stamps for each checkout, for the tests. `_kept` and behaviour outside a look are unchanged. - `server.md` has a new "Squashes" item under "How the feed reads". - `LandedWorkLookTests.cs` covers:   - three waits read the logs once in a look, and three times outside one;   - a landing in the same look is seen;   - another process's line is seen by the next look;   - two repositories in one look are kept apart;   - a reading that a drop overtakes is not kept. - I ticked SAL-PL-89k.  **Missed squashes:** I added no drop to `PlanLog`, because I found no case where a later wait in the round misses a squash. The one squash line that could be missed is `LandingSquashed`: the landing reads squashes just before writing it. The landing's second append drops them again before any branch moves. With that dropping disabled, the same-look landing test failed, and I then restored it.  **One limit:** a drop only reaches the look of the work that calls it. So a move made on the page while a plan round is running is seen by the next round, just like a write from another process. The manual says so.  I did not run the `process` tier, as nothing that starts git, salon or a server changed. | 155150 | 6dc7202e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A Specialist's rescan keeps an answer from stale squashes   `SpecialistEvents.Look` (src/Salon.Engine/SpecialistEvents.cs) relies on an order: 'The tip is read before the tasks: a task's landing in it was approved before, so its log says so here.' `Changes` then asks `landedWork.In(repository)`, which until this change read the logs after the tip. With this change it may be given squashes read earlier in the round, before the tip.      How it goes wrong, in one plan round:   1. `PlanScheduler.Next` judges a wait whose commit is not behind its tip, or `Rescan` runs for a first Specialist. The look now keeps the repository's squashes.   2. Another process, or a move on the page, lands the Specialist's own task (or the plan holding it) as a squash. Nothing in this look is dropped.   3. `PlanRunner.SpecialistsAsync` calls `OwnerNews.SpecialistTurnsDue`, which calls `events.Rescan(Git, name)`. `Git` is the plain source control, not the round's reader, so `Tip` gives the new squash. `Tasks` reads the task's log afresh, so the task is in `landing` with its base and head.   4. `isIn(t.Head!, commit)` is answered from the kept squashes and says false. The task's paths are not taken out, and the Specialist's own work is given as a change with `Own: false`.   5. `Rescan` saves that reason in the inbox and moves the cursor past the commit.      The next look does not put this right, because the cursor is already past the squash. The Specialist is told of its own landing as someone else's change and can be given a turn for it, which spends tokens. Before this change it could not happen: `SquashMade` and `LandingSquashed` are written before the branch moves, so logs read after the tip always held the squash. It also breaks two things that were asked for: that what is read for a look goes with it, and that a squash written by another process is seen by the next look (the new item in server.md says so too).      Found by reading; I did not reproduce it, as a reviewer may add no test.      Mend: have this lookup read no squashes older than its tip. For instance, call `TaskListing.Drop()` in `Look` once the tip is read and is not the cursor's revision, so that a quiet round still reads once; or read this lookup's squashes apart from the look. `In` is lazy, so wrapping only the call to `In` in `Apart` would do nothing. Add a first-tier test: open a look, have a lookup read the squashes, land the Specialist's own task by a squash with its log lines written outside the look (for instance the driver run under `TaskListing.Apart`), then `Rescan` in the same look and expect no path of its own work among the reasons. `Its_own_tasks_end_is_told_once_and_what_it_landed_is_not_heard_as_a_change` in SpecialistEventsTests.cs has the fixture. | 297038 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-89k is built: a look now reads each main checkout's squashes once, not once for each lookup. The fault the review found is fixed. The build passes and the selected tests pass.  **What changed** - `TaskListing.cs` keeps the squashes for the length of a look. The `Drop()` that clears the listings clears them too, and a reading that a drop overtakes is not kept. - `LandedWork.cs` reads through that, so `Judge` does too. It also counts log stamps for each checkout, for the tests. `_kept` and behaviour outside a look are unchanged. - `SpecialistEvents.cs` now drops what the look shares after reading the tip, where the tip differs from the Specialist's baseline. Before this, a Specialist's own squash, landed by another process during a round, was told to it as someone else's change. A look with no new commits still reads the squashes once. - `server.md` has a "Squashes" item under "How the feed reads", which now covers the Specialist case. - `LandedWorkLookTests.cs` covers:   - reading once in a look, and once for each wait outside one;   - a landing in the same look being seen;   - another process's line being seen by the next look;   - two repositories in one look being kept apart;   - a reading overtaken by a drop not being kept. - `SpecialistEventsTests.cs` has a test for the review's fault. It failed with the new drop commented out and passes with it. - SAL-PL-89k is ticked in the plan.  **Files the plan does not list for this step** - `TaskListing.cs`: the task said it could be changed. - `SpecialistEvents.cs` and `SpecialistEventsTests.cs`: the review's fix and its test.  **Missed squashes** - I added no drop to `PlanLog`. The one line a read could miss there is `LandingSquashed`, and the landing's next append drops the squashes before any branch moves. - A drop only reaches the look of the work that calls it. A move made on the page during a plan round is therefore seen by the next round, as the manual says. - The scheduler and the feed take their tips from a reader that lists them early and is forgotten along with each drop. From reading the code, I found no other case like the Specialist one, but I did not test that or trace every path through a round.  I did not run the `process` tier, as nothing that starts git, salon or a server changed. The full first tier is left to the `check` step. | 116554 | 019e6e60 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: pass | 262164 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,645 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,646 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 12, `build` 3, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 30, `search_files` 8, `test` 1, 4 refused
- implement attempt 2: `read_file` 9, `search_files` 11, `build` 1, `test` 4, `post` 1
- review attempt 2: `read_file` 22, `search_files` 7, `build` 1, `test` 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at the budget of plan SAL-PL-89: 12612344 of 12000000 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- waited: 21 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 4 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- stopped: stopped at the budget of plan SAL-PL-89
- waited: the budget stop stood under a minute until it was acted on

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/LandedWork.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/TaskListing.cs`
- `tests/Salon.Engine.Tests/LandedWorkLookTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
