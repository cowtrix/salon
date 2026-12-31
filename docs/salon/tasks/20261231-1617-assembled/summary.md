---
task: 20261231-1617-assembled
address: SAL-TK-1213
workflow: assembled
stopped: gate
started: 2026-12-31T05:17:26Z
ended: 2026-12-31T05:49:45Z
branch: sal/tk-1213
base: 3be9679d1f55fd3af050f49f3a9bbdbc8b9b3812
tokens: 649451
by-model: claude-opus-5-6=145697, claude-sonnet-5-6=358057
budget: 0
---

# Task 20261231-1617-assembled

## Task

> This task comes from feedback 26. The person wrote of the page's Archive dialog: "Archive is currently two long but concatenated lists (plans, then tasks). This is poor usability. Show a better filter at the top (search, type, result etc.) and 'Put Away' is a very confusing button that is unclear the function of. Show a single list of all work, in chronological order."
>
> ## What is there now
>
> - `src/Salon.UI/Components/ArchiveDialog.razor` draws two groups, "Ended plans" (by address number) and "Finished tasks" (in the feed's order). They hold the plans and tasks of `World.Nodes` for which `World.Stays` is false. Each group draws 50 rows, then "Show more". The toggle "Put away" (`.put-away`, `_putAway`) swaps both groups for the tasks the person archived, `Tasks.Archived`, each with Unarchive.
> - `src/Salon.UI/Bar.cs`: `Nodes` and `Archived` do the search.
> - `PlanView` (`src/Salon.Core/PlanView.cs`) says that a plan landed or was declined, and not when. `WorldNode.ChangedAt` (`src/Salon.Core/WorldView.cs`) is set for tasks, steps and attempts, and not for plans.
>
> ## What is wanted
>
> 1. **One list.** All ended plans, finished tasks and archived tasks stand in one list, the newest end first, with no group headings. It draws 50 rows, then "Show more" for the next 50. A task that is both finished and archived has one row.
> 2. **Each row** shows its type (plan or task), its address and title, its result and the date it ended. Dates follow `docs/salon/styles/language.md`.
> 3. **Filters on top,** beside the search: type (all, plans, tasks), result, and archived. They work together with the search, and "Show more" starts again from 50 when one changes. Build them from controls the page already has, such as the `<select>` in `src/Salon.UI/Components/StartTask.razor`. When nothing matches, the dialog says so.
> 4. **Results in the page's own words.** Use `Format.Label` for a task, so "Merged", "Approved" and "Declined" mean what they mean elsewhere; a plan is "Landed" or "Declined". Do not add "given up" as a result: the page already calls that "Declined". An archived task need not have ended (it may be escalated or paused, for example). Show its own label, order it by its last event, and make sure the result filter can reach it.
> 5. **"Put away" goes,** the button and the words. An archived task's row is marked "Archived" and keeps Unarchive.
> 6. **A plan's end time** comes from its log: the time of the last gate's landing, or of the decline. `PlanEvent.At` (`src/Salon.Core/PlanRun.cs`) has it, and `LandingMerged` and `PlanDeclined` are the events. `PlanLanding` and `PlanDecline` are compared by equality in many places, so a field of its own on the plan's state is probably safer than a new member of either record. Older logs must give the time too, with nothing rewritten. Where a plan has no known end time, its row still shows, without a date and below the dated ones. The mock builds `PlanView` by hand (`src/Salon.Mock/MockWorld.cs`), so give its ended plans times as well.
>
> ## What must keep working
>
> - A row opens its plan or task in the column; an archived task's row opens its task page.
> - Opening, closing, Back, Escape and where the focus goes, also after Unarchive takes a row away or changes it.
> - Unarchive's refusal, shown in the dialog.
> - The search finds what it finds now, in plans, finished tasks and archived tasks.
> - Which plans and tasks stay on the plane (`World.Stays`) does not change.
>
> ## Documents
>
> Correct `docs/salon/styles/layout.md` and `docs/salon/manual/page.md` wherever they describe the dialog, its groups, "Put away" or where archived tasks are found. SAL-TK-1197 changes both just before this task and adds a rule on lists in a column to `docs/salon/styles/visual.md`, so read all three as they now are. This dialog is not a column, and its list grows without end, so it keeps its "Show more".
>
> ## Tests
>
> - Change `tests/Salon.UI.Tests/ArchiveDialogTests.cs` to the new behaviour: the order across plans and tasks, each filter and two together, the mark and Unarchive, and an archived task that has not ended.
> - Test that a plan's end time is read from its log, for a landing at the last gate, an earlier gate that does not count, and a decline.
> - `tests/Salon.Engine.Tests/Scripts/ArchivePageTests.cs` uses `.put-away`, `.archive-group` and `.unarchive`. It is marked `Tier=process`, which the ordinary `test` check leaves out. Bring it up to date and run it yourself if your tools allow it. If they do not, say so in your report.
>
> ## Done when
>
> The dialog is one list as above, the documents say so and the tests pass. Look at the mock scenes `plans`, `sixty-finished` and `plan-among-finished` at 390 wide and at desk width: the filters fit without the page scrolling sideways, and a row can be read on a phone.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Archive dialog is now one list of ended plans, finished tasks and archived tasks, newest end first, with search and filters above it. Each row shows type, address, title, result and date, and "Put away" is gone. Archived rows are marked "Archived" and keep Unarchive. I updated `layout.md`, `page.md` and the tests; `visual.md` needed no change.  The build passes, as do the test classes I ran, including the browser test `ArchivePageTests`. I looked at `plans`, `sixty-finished` and `plan-among-finished` at 390 wide and at desk width. The filters fit without sideways scrolling and the rows read well.  Choices you might want to change: - **Archived filter:** it is an "Archived only" checkbox. - **Unfinished archived tasks:** they show the date of their last event. - **Mock data:** archived tasks there showed their long task id instead of the short address, so I fixed that in `MockWorld.cs`.  Not verified: - I did not run the whole test suite. - Plan end dates were tested on made-up log events, not on this repository's own logs. - The phone check was a 390-wide browser window, not a real phone. | 358057 | 8dcf95e7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A landed plan declined later reads Landed, decline's date   A plan whose last gate has landed can still be declined, for example while a human step is left (`PlanDeclines.Decline` refuses only an unapproved plan). `PlanView.Of` then gives both `Finished` and `Declined`. `WorldView` puts `Finished` first and makes the node Passed, so `ArchiveDialog.Rows` says "Landed". `PlanView.EndedAt` puts `Declined` first and gives the time of the decline. The row pairs the word of one event with the date of the other, and the result filter "Declined" does not find the plan. Each half can be defended: the plan did land, as its mark on the plane says, and it ended at the decline. The task does not say which should win, so this does not fail the change. Someone should choose one order and use it in both places, with a test row in `PlanViewTests`. I found this by reading the code; no test or mock scene has such a plan. - unverified: End dates of this repository's own ended plans   `PlanViewTests` folds made-up events, and the mock gives its plans made-up times. By reading, `PlanState.LandedAt` and `DeclinedAt` are folded from `PlanEvent.At` each time a log is read, so older logs should give a date with nothing rewritten. I could not see the page over real logs. To check: open the Archive of this repository on an installed build, set the type to Plans, and compare a few dates with the `At` of the last `LandingMerged` or of the `PlanDeclined` in those plans' logs. Expected: the same local day, newest first, and any plan with no date at the bottom. | 291394 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,110 tests passed

## Tool calls

- implement attempt 1: `read_file` 36, `search_files` 54, `build` 4, `test` 7, `report` 1, `look` 6
- review attempt 1: `read_file` 17, `build` 1, `search_files` 23, `look` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A landed plan declined later reads Landed, decline's date   A plan whose last gate has landed can still be declined, for example while a human step is left (`PlanDeclines.Decline` refuses only an unapproved plan). `PlanView.Of` then gives both `Finished` and `Declined`. `WorldView` puts `Finished` first and makes the node Passed, so `ArchiveDialog.Rows` says "Landed". `PlanView.EndedAt` puts `Declined` first and gives the time of the decline. The row pairs the word of one event with the date of the other, and the result filter "Declined" does not find the plan. Each half can be defended: the plan did land, as its mark on the plane says, and it ended at the decline. The task does not say which should win, so this does not fail the change. Someone should choose one order and use it in both places, with a test row in `PlanViewTests`. I found this by reading the code; no test or mock scene has such a plan. - unverified: End dates of this repository's own ended plans   `PlanViewTests` folds made-up events, and the mock gives its plans made-up times. By reading, `PlanState.LandedAt` and `DeclinedAt` are folded from `PlanEvent.At` each time a log is read, so older logs should give a date with nothing rewritten. I could not see the page over real logs. To check: open the Archive of this repository on an installed build, set the type to Plans, and compare a few dates with the `At` of the last `LandingMerged` or of the `PlanDeclined` in those plans' logs. Expected: the same local day, newest first, and any plan with no date at the bottom."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Components/ArchiveDialog.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/Scripts/ArchivePageTests.cs`
- `tests/Salon.UI.Tests/ArchiveDialogTests.cs`
