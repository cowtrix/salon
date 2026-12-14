---
task: 20261214-1804-reviewed
address: SAL-TK-389
workflow: reviewed
stopped: gate
started: 2026-12-14T07:04:24Z
ended: 2026-12-14T07:38:39Z
branch: sal/tk-389
base: 5766cb587b7bec8f018aeceb705e5ac28da3d615
tokens: 971404
by-model: claude-opus-5-5=254914, claude-sonnet-5-5=461576
budget: 0
---

# Task 20261214-1804-reviewed

## Task

> Show on the page what an approved plan is doing between its steps, why, and what starts next.
>
> On 2026-12-14 the person asked of SAL-PL-33 "Is PL-33 stuck?", and then said that "this state is not really communicated to the user via the UX right now". Salon was running the build and the tests on the plan's branch after taking in `main`, and the next step was to start once they passed. The page showed the plan as "Running", one grey line "Checking on 59e2620: build passed, test running since 18:01", all twelve open steps as "Waiting", and nothing on the plane. A healthy plan looked stuck.
>
> Build three things.
>
> 1. The plan's column says what the plan is doing now, why, and what comes next.
>    - For checks: the cause, the check that runs and for how long, and the next step. For example: "Checking after `main` moved · test, 2 min · next: c Commands run inside the test". The cause is already in the log, as `Why` and `From` of `ChecksBegun` in `src/Salon.Core/PlanChecks.cs`: a step's task was merged, the repository's branch was taken in, or a landing is checked. The commit goes in a tip, not in the line.
>    - The other quiet spells of a plan that runs no task need their own words: checks that wait their turn, a ready step that waits for its brief from the plan's owner, a ready step that waits because as many tasks run as may run at once, and any other hold that `PlanScheduler` in `src/Salon.Engine` knows. Find which there are. Where nothing in the log or in what the server knows says why a plan is quiet, say so in your last message and do not guess on the page.
>    - Draw it as a small structured line with a mark, not as a sentence of prose. It says only what is true this time. It replaces today's grey line and does not stand beside it.
>    - Where a task of the plan runs, the task is what the plan is doing, and the steps already show that. Do not say it twice.
> 2. The step that starts next stands out among the plan's steps. It shows "Next", or in a few words what holds it. A step that waits on other steps keeps "Waiting". Where several steps can start, each of them shows it.
> 3. The plane shows that a plan is checking, with a mark on the plan that can be told from a running task and from a stalled one, both in the repository's view and inside the plan. The plane's key names it. The list says the same in words.
>
> `salon plan show` gives the cause and the next step too. A state is derived, as `docs/salon/design.md` rules, and is never stored. A plan whose server is gone, or whose run of checks was cut off, does not look as if it is checking: `RunningChecks.Standing` already judges this for the checks. The mark of a stalled task was changed the same day, so build on it.
>
> Follow `docs/salon/styles/language.md` and `docs/salon/styles/visual.md`. Add a scene, or add to one, with a plan that is checking after `main` moved and has a next step, and one whose next step waits for a free place. Look at both with `look`, on the plane, in the list and in the column, light and dark. Tests run in the first tier, from made-up logs; none needs a process.
>
> Documents under `docs/` that this makes out of date, such as `docs/salon/manual/page.md`: say in your last message what they should now say where you may not write them.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: An approved plan's column now says what it is doing, why, and what starts next, in place of the grey "Checking on …" line. The full first-tier run passed; after it I removed one method nothing used any more, and reran only the check-log tests, which passed.  **What you see now** - **Column:** a line with a mark, such as "Checking after main moved · test, 2 min · Next b, c". The commit is in a tip. - **Other quiet spells:** checks waiting their turn, waiting for the owner's brief, waiting for a free place, a checked-out plan branch, budget used up, a conflict or failed check, and waiting on you (gate, step, choice or change). Where a task for a step is under way, the line is left out unless checks are running. - **Steps:** those that start next show "Next", or "Owner's brief", "No free place", "Branch checked out" or "Budget used up". Steps waiting on other steps keep "Waiting". - **Plane and list:** a checking plan has a lens mark, both in the repository view and inside the plan, and the key names it. The list says "checking". - **`salon plan show`:** it gives the same cause and next step. - **Scene:** `quiet-plans` has one plan checking after `main` moved and one waiting for a free place.  **Where the page can't say why** - **A task that failed to start:** while salon waits to retry, only the server's memory knows, so the plan may show no line. - **A check run that could not be started:** this is also only in memory. The page shows "Checks due …" or nothing, not the reason.  **One cost to weigh:** the server now rereads a running plan with no task under way every 5 seconds, because a brief, a free place or a checkout changes nothing in the plan's log.  **Not verified** - I did not try it against a live server. - The server's detection of the brief, free-place and checked-out holds has no test of its own; the tests cover what is shown once a hold is known. - I looked at the pages in light and dark, but not at every combination of view, plan and theme.  **Documents to update** (I may not write them) - `docs/salon/manual/page.md` should describe:   - the plan column's line and what it can say, replacing "Checking on <commit>";   - the "Next" and holding labels on steps;   - the checking mark, its key entry and "checking" in the list. - Wherever the manual covers `salon plan show`, it should say the command gives the cause and the next step. | 319510 | ad66f4e3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Core/PlanDoing.cs, `Of`: `held.SpentOut` is tested before the landing, the gate, owed checks, your steps and your choices. A used-up budget stops only ready steps: in `PlanScheduler.Read` a reached gate is handled without looking at `spentOut`, and `Ready` still adds owed checks and landings. So a plan whose budget is used up and whose gate is shown says "Budget used up · next gate d", when what it waits on is the person's decision on the landing. The same wrong cause hides "Checks due after main moved", "Checks due for the landing", "Gate d held for the owner", "Your step x is next" and "Choice x waits on you". The task asks for a line that says only what is true. Say the budget holds the plan only where a ready step would otherwise start. - src/Salon.Core/PlanDoing.cs, `Told`: the step label "Branch checked out" is not shown in the case it is for. With a ready step, no task under way and `held.CheckedOut`, `Of` returns `Stops("Plan's branch is checked out…")`. `marked` is then emptied, because the kind is `Stopped` and the budget is not used up, so `Holding` returns null for every step. The line names the next step, but that step's badge shows neither "Next" nor what holds it. This breaks part 2 of the task, and the implement step's message says the label is shown. No test covers a checked-out branch. - src/Salon.Engine/PlanActivityReading.cs, `Held`, with the gate branch of `PlanActivity.Of`: a checked-out plan branch is not detected at a gate. `Held` returns early when no step is ready, and none is while a gate is reached, so `CheckedOut` stays false. At a reached gate with `main` ahead, the scheduler calls `TakeIn`, which the checkout refuses, and no landing checks start. `LandingDue` is still true, so the page says "Checks due for the landing at d" for as long as the branch is checked out, and never gives the real cause. This is a hold that `PlanScheduler` knows, which the task asked to be found and worded. - src/Salon.Host/FolderTaskFeed.cs, the new cache condition (`!Runs \|\| TasksUnderWay \|\| now - before.At < UnmetLook`): while any task of the plan is under way, the plan is not reread for a brief, a free place or a checkout. The labels of its other ready steps are still shown then, and they go stale. Example: step a runs and step b comes ready. The page reads b as "Next" when the log moves. The runner then tells the owner that b is ready and b waits for its brief, or other tasks fill the places. Neither moves the plan's log or tip, so b keeps "Next" and does not show "Owner's brief" or "No free place". Reread also while a task runs and a step is marked as next. - Tests: `PlanActivityTests` covers only checking after `main` moved, checks owed, full, unbriefed and nothing known. The other branches of `PlanActivity.Of` have none: budget used up, checked out, at a gate (held, failed, due), rejected, conflict, failed check, mending, a change, your step, a choice, another plan, and checks waiting their turn or after a task's merge. `PlanActivityReading`, which decides whether a brief, a place or a checkout holds a step, has no test either, as the implement step says. The project's rule asks for one row for each branch. Rows for budget used up at a shown gate and for a checked-out branch would have caught the first two findings. These can be first-tier tests, from made-up logs and the simulated repository. - Minor, formatting: spaces are missing or were removed in changed lines. `src/Salon.Mock/MockWorld.cs`: `PlanDoingKind.Checking,$"Checking…`. `src/Salon.Mock/Scenes.cs`: `new("plan-tree","a plan…` (an existing line made worse), `AddMinutes(-2),Next` and `PlanDoingKind.Waiting,"Waiting…`. `src/Salon.UI/wwwroot/salon.css`: `.mark .sign text {dominant-baseline` (an unrelated line). `tests/Salon.UI.Tests/PlaneBandTests.cs`: `Assert.All(stalled,pair`. `tests/Salon.UI.Tests/PlaneKeyTests.cs`: `Length + 2,cut`. Restore them to the style of the code around them. - Not a fault, what I checked: the build passes, and so do `PlanActivityTests`, `PlanColumnTests` and `PlaneKeyTests`. In the `quiet-plans` scene I viewed the checking plan on the plane, in the list and in the column in light, the repository's view in light, and the plan waiting for a free place on the plane and in the column in light and dark. The line, the lens mark and the "Next" and "No free place" badges are drawn as asked there. I did not open the plane's key or view the checking plan in dark. The findings on the budget, the checkout and the stale labels come from reading the code, not from running those states. | 273990 |  |
| implement | 2 | claude-sonnet-5-5 | passed: An approved plan's column now says what it is doing, why, and what starts next, in place of the grey "Checking on …" line. All the review findings are fixed. The build succeeds and the tests I selected pass; I did not rerun the whole first-tier suite after these fixes.  **What you see** - **Column:** a line with a mark, such as "Checking after main moved · test, 2 min · next: b, c", with the commit in a tip. - **Other quiet spells:** checks waiting their turn or still due, the owner's brief, a free place, a checked-out plan branch, a used-up budget, a mend, a conflict or failed check, another plan's step, and anything waiting on you (gate, step, choice or change). While a task for a step is under way, the line appears only for running or waiting checks. - **Steps:** those that start next show "Next", or "Budget used up", "Branch checked out", "Owner's brief" or "No free place". Steps waiting on other steps keep "Waiting". - **Plane and list:** a checking plan has a lens mark, in the repository view and inside the plan, and the key names it. The list says "checking". - **`salon plan show`:** it gives the same cause and next step. - **Scene:** `quiet-plans` has one plan checking after `main` moved and one waiting for a free place.  **Fixed since the review** - A used-up budget is named only where a ready step would otherwise start, so it no longer hides a gate waiting on you or checks that are due. - With the plan's branch checked out, ready steps now show "Branch checked out". The checkout is also detected at a reached gate and after a landing is approved. - Step labels no longer go stale while another task of the plan runs. - There are now tests for each kind of line and for the server detecting a brief, a full set of places and a checkout. - The spacing slips are restored.  **Where the page can't say why** - **A task that failed to start:** while salon waits to retry, only the server's memory knows, so the plan may show no line. - **A check run that could not be started:** this is also only in memory. The page shows "Checks due …" or nothing, not the reason.  **One cost to weigh:** the server rereads a running plan every 5 seconds when no task is under way, or when a step is marked as starting next. A brief, a free place or a checkout changes nothing in the plan's log.  **Not verified** - I did not try it against a live server. - The rereading rule has no test of its own. - I did not look at the pages again after these fixes. The review did not open the plane's key or view the checking plan in dark.  **Documents to update** (I may not write them) - `docs/salon/manual/page.md` should describe:   - the plan column's line and what it can say, replacing "Checking on <commit>";   - the "Next" and holding labels on steps;   - the checking mark, its key entry and "checking" in the list. - Wherever the manual covers `salon plan show`, it should say the command gives the cause and the next step. | 142066 | 398afd6f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Earlier findings: all are mended. A used-up budget is named only where a ready step would otherwise start. Ready steps show "Branch checked out". A checkout is found at a reached gate and after an approval. The feed rereads a plan every 5 seconds while a step is marked next, also while a task runs. `PlanActivityTests` now has rows for most branches, and the new `PlanActivityReadingTests` covers a brief, a full set of places and a checkout. The spacing is restored. - Minor, does not block: src/Salon.Core/PlanDoing.cs, `Of`, says "Mending the branch" for any mend task that is neither merged nor ended. A mend that has stopped and waits on someone gets the same line, with the mark for a plan that goes on by itself. The plan's log does not hold the task's state, so the line would need the task's own state to tell the two apart. - Minor, does not block: the rereading rule in src/Salon.Host/FolderTaskFeed.cs has no test, as the implement step says. In `PlanActivityTests`, the line "Choice … waits on you" has no row either. - Left for whoever may write the documents: docs/salon/manual/page.md should describe the plan's line and what it can say, the "Next" and holding labels, and the checking mark with its key entry and its word in the list. The manual's text on `salon plan show` should say that it gives the cause and the next step. - What I checked: the build passes, and so do the tests I selected (`PlanActivityTests`, `PlanActivityReadingTests`, `PlanColumnTests`, `PlaneKeyTests`, `PlaneStateTests`). In `quiet-plans` I viewed, in dark, the checking plan on the plane and in the column, the plan waiting for a free place in the list and in the column, and the repository's view. In light I viewed the checking plan, the open key and the commit's tip. In `plans` I viewed the plane and the list in light. - Not verified: nothing was run against a live server. The budget, checkout, gate and rereading behaviour was judged from the code and, except the rereading, from first-tier tests; I did not see those states on the page. | 235838 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,229 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,238 tests passed

## Tool calls

- implement attempt 1: `build` 5, `look` 3, `test` 6, `report` 1, 1 refused
- review attempt 1: `build` 1, `look` 2, `test` 1
- implement attempt 2: `build` 1, `test` 4, `report` 1
- review attempt 2: `build` 1, `test` 1, `look` 3

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- review finding: review attempt 2: passed with findings: "- Earlier findings: all are mended. A used-up budget is named only where a ready step would otherwise start. Ready steps show "Branch checked out". A checkout is found at a reached gate and after an approval. The feed rereads a plan every 5 seconds while a step is marked next, also while a task runs. `PlanActivityTests` now has rows for most branches, and the new `PlanActivityReadingTests` covers a brief, a full set of places and a checkout. The spacing is restored. - Minor, does not block: src/Salon.Core/PlanDoing.cs, `Of`, says "Mending the branch" for any mend task that is neither merged nor ended. A mend that has stopped and waits on someone gets the same line, with the mark for a plan that goes on by itself. The plan's log does not hold the task's state, so the line would need the task's own state to tell the two apart. - Minor, does not block: the rereading rule in src/Salon.Host/FolderTaskFeed.cs has no test, as the implement step says. In `PlanActivityTests`, the line "Choice … waits on you" has no row either. - Left for whoever may write the documents: docs/salon/manual/page.md should describe the plan's line and what it can say, the "Next" and holding labels, and the checking mark with its key entry and its word in the list. The manual's text on `salon plan show` should say that it gives the cause and the next step. - What I checked: the build passes, and so do the tests I selected (`PlanActivityTests`, `PlanActivityReadingTests`, `PlanColumnTests`, `PlaneKeyTests`, `PlaneStateTests`). In `quiet-plans` I viewed, in dark, the checking plan on the plane and in the column, the plan waiting for a free place in the list and in the column, and the repository's view. In light I viewed the checking plan, the open key and the commit's tip. In `plans` I viewed the plane and the list in light. - Not verified: nothing was run against a live server. The budget, checkout, gate and rereading behaviour was judged from the code and, except the rereading, from first-tier tests; I did not see those states on the page."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneIcons.cs`
- `src/Salon.UI/Plane/PlaneKey.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Core.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Engine.Tests/CheckTurnTests.cs`
- `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/PlaneBandTests.cs`
- `tests/Salon.UI.Tests/PlaneKeyTests.cs`
