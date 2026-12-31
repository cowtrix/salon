---
task: 20261231-1955-assembled-2
address: SAL-TK-1231
workflow: assembled
stopped: gate
started: 2026-12-31T08:55:10Z
ended: 2026-12-31T09:53:52Z
branch: sal/tk-1231
base: 5015c87be3a80a010f18a8fad3bbabab703f8ec9
tokens: 524995
by-model: claude-opus-5-6=103908, claude-sonnet-5-6=317179
budget: 0
---

# Task 20261231-1955-assembled-2

## Task

> The Desk's column mixes lists and facts: "Waiting on you" stands above the tabs, and the Status tab holds task rows, the merge queues and a few counts, so the merge queue is reached only by scrolling. The person asked for this shape instead: "a cleaner solution would be for the merge queue to be in its own tab, and arguably the 'Waiting on you' as well. Then, each arbitrary list sits in a shared UX context. We should probably move the Finished/Specialist/Board and Latest Commit rows to above those tabs as well."
>
> ## Starting files
>
> - `src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.Desk`: the whole column. `CountedTab`, `TaskRows` and `MergeQueues` are further down in the same file. `_tabs` keeps the chosen tab of each Desk and each Specialist.
> - `src/Salon.UI/Components/TabStrip.razor`: the strip, used elsewhere too.
> - `tests/Salon.UI.Tests/WorldColumnTests.cs`: `DeskColumnTests` and `DeskTabsTests`, with the helpers `Selected`, `Column`, `Facts`, `Choose`, `Tabs` and `Chosen`. `WaitsInsideTests.cs`, `DirectionTests.cs`, `PlanOwnerTests.cs` and `CommitHistoryTests.cs` in the same folder also look for `ul.waiting-list`, `.desk-facts` or `#desk-tab-commits`.
> - `src/Salon.Mock/Scenes.cs`: the scene `merge-queue` has a queue into `main` with three places.
>
> ## Wanted
>
> 1. **Above the tabs,** in this order: the Desk's own problem, a failed read of its notes, a failed read of the merge queues (`QueueProblem`, today inside the Status tab), what the Desk is doing, then the facts Finished, Specialists, Boards and Latest commit, each left out at none as today. Keep this part compact, since it pushes the lists down.
> 2. **The tabs,** in this order: Waiting on you, Tasks, Merge queue, Plans, Notes, Commits. Each holds one kind of list, carries its count, and is left out at none. Status goes, since nothing is left for it to hold. With no tab at all, neither the strip nor an empty panel is drawn.
>    - **Waiting on you** is today's list, unchanged. Its count is marked as the page marks such counts elsewhere (`.count.waiting-on-you` in `src/Salon.UI/Layout/Sidebar.razor`), so that it is seen while another tab is open.
>    - **Tasks** is today's rows of tasks under way that do not wait on the person, in today's order.
>    - **Merge queue** is today's queues. Its count is the places in all the queues drawn. Each queue still says which branch it merges into, also where there is only one.
> 3. **Which tab is shown.** With nothing chosen, the first tab in the order above, so "Waiting on you" opens by default whenever something waits. The view must not change to another tab while the person looks at it: a wait that arrives while Tasks is shown by default adds its tab and count and leaves Tasks open. When the shown tab goes because its count fell to zero, the first tab is shown. A chosen tab is kept for each Desk while the page is up, as today.
> 4. Rows, links, badges and the Specialist's column do not change. The Specialist's column keeps its Status tab and its own rule.
>
> ## Documents
>
> - `docs/salon/styles/layout.md`, the bullet "A Desk's column shows what needs attention before what has happened". It says today that what waits on the person is "never folded or put in a tab". The person has chosen otherwise for the Desk's column, so rewrite the bullet and say what replaces the rule: that tab is first, is the default while something waits, and its count is always in sight. The problems still never go in a tab. Look at the neighbouring general bullets ("It leads with the person", "What waits on the person is never folded behind the figures") and make sure that they do not contradict this; they still hold for the other columns.
> - `docs/salon/manual/page.md`, the passage "A Desk's column" with its entries for each tab. The text on places in a queue, and that a queue of one is not drawn, stays true and moves to the Merge queue tab.
> - `docs/salon/styles/visual.md`, "Lists in a column", rule 20, names two things that are not a list folding its tail. Add a third: in a comparison, the rows that are the same may be folded behind their count, where the rows that differ stand in place. `src/Salon.UI/World/SpecialistColumn.razor` does this (`details.grant-same`), and `layout.md` already asks for it. Do not change that component.
> - Leave the list of mock scenes in `page.md` alone; another task rewrites it.
>
> ## Tests
>
> Bring the existing tests to the new shape without weakening what they hold. New tests should fail when:
> - a list stands outside its tab, or a tab is drawn at zero;
> - "Waiting on you" is not the default while something waits;
> - a wait that arrives moves the person from the tab they are looking at;
> - the shown tab goes and nothing, or the wrong tab, is shown;
> - a failed read of the queues is not seen because no queue is drawn.
>
> ## Done when
>
> The build and tests pass, the three documents agree with the page, and you have looked at `merge-queue` and at a scene where something waits on the person, in light and dark, at desk width and at 390 wide. Six tabs with counts must fit the column's ordinary width and a phone without the page scrolling sideways, every tab must be reachable, and the keyboard must work as before. If your tools let you choose pictures for your report, choose those that show the new column.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Desk's column now has the shape you asked for. The build passes, all 4,914 UI tests pass, and so does the small Host selection I ran; the check step runs the full first tier.  **The column** - **Above the tabs:** any problems (including a failed read of the merge queues), what the Desk is doing, then Finished, Specialists, Boards and Latest commit, one line each. - **Tabs:** Waiting on you (count marked in the waiting colour), Tasks, Merge queue, Plans, Notes and Commits. Empty ones are left out, and Status is gone. - **Which tab shows:** with nothing chosen it is the first one, and a new wait doesn't move you off the tab you're on.  **Things you might notice** - **Six tabs don't fit on one line.** They wrap onto two rows at desk width and at 390 wide, and three in the narrowest column I tried, with no sideways scrolling. - **A tab you choose still wins over "Waiting on you".** As the task asks, your choice is kept for that Desk while the page is up, so later visits show new waits only through the orange count.  I updated `layout.md`, `page.md` and `visual.md` to match. I also added a small `FailQueues` helper to the mock for the tests, and no new packages or references. Two existing checks in `PlanOwnerTests` now look for the "what the Desk is doing" line, because the facts list is only drawn when there is something to count.  I looked at `merge-queue` and `busy-desk` (which has waits) in light and dark, at desk width and 390 wide. No mock scene has all six tabs, so I checked that with a temporary queue on `busy-desk` and then removed it. Git still listed `Scenes.cs` as modified afterwards; I found nothing left over but couldn't run a diff, so check that file shows no change. I didn't try the column against a real host. | 317179 | b128bbdc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Scenes.cs lost one blank line, unrelated to the task   This answers the author's doubt about src/Salon.Mock/Scenes.cs. The temporary queue on `busy-desk` is gone, and the only difference left is one deleted blank line, before `world.Note("demo",` in the busy-desk scene (near line 514). It changes no behaviour. Put the line back if the file is touched again. - follow-up: page.md: new sentence splits "The line" from its subject   In docs/salon/manual/page.md, line 700, "A Desk's column is ordered as above." was put between "a task's facts in one line ..." and "The line has the workflow, branch, ...". "The line" now reads as if it belonged to the Desk's column, and the source line runs well past the file's usual width. Move the sentence to the end of the bullet, or put it in brackets after the order, and wrap the line again. - unverified: Six tabs at once were not seen in this review   No mock scene has all six tabs. I saw five on `busy-desk` (two rows at 1440 and at 390 wide, no sideways scrolling) and three on `merge-queue`. The strip wraps (`.tabs` has `flex-wrap: wrap`), so a sixth should wrap as well, and the author reports seeing that with a temporary queue. To confirm, open the Desk's column of a repository with a wait, a running task, a merge queue of two or more, a live plan, notes and commits, at desk width and at 390 wide. Expect two rows of tabs, or three in a very narrow column, each tab reachable and no sideways scrolling. | 207816 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,402 tests passed

## Tool calls

- implement attempt 1: `read_file` 39, `search_files` 35, `build` 5, `look` 12, `test` 3, `list_files` 1, 1 refused
- review attempt 1: `read_file` 17, `build` 1, `search_files` 9, `look` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- waited: 28 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Scenes.cs lost one blank line, unrelated to the task   This answers the author's doubt about src/Salon.Mock/Scenes.cs. The temporary queue on `busy-desk` is gone, and the only difference left is one deleted blank line, before `world.Note("demo",` in the busy-desk scene (near line 514). It changes no behaviour. Put the line back if the file is touched again. - follow-up: page.md: new sentence splits "The line" from its subject   In docs/salon/manual/page.md, line 700, "A Desk's column is ordered as above." was put between "a task's facts in one line ..." and "The line has the workflow, branch, ...". "The line" now reads as if it belonged to the Desk's column, and the source line runs well past the file's usual width. Move the sentence to the end of the bullet, or put it in brackets after the order, and wrap the line again. - unverified: Six tabs at once were not seen in this review   No mock scene has all six tabs. I saw five on `busy-desk` (two rows at 1440 and at 390 wide, no sideways scrolling) and three on `merge-queue`. The strip wraps (`.tabs` has `flex-wrap: wrap`), so a sixth should wrap as well, and the author reports seeing that with a temporary queue. To confirm, open the Desk's column of a repository with a wait, a running task, a merge queue of two or more, a live plan, notes and commits, at desk width and at 390 wide. Expect two rows of tabs, or three in a very narrow column, each tab reachable and no sideways scrolling."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `docs/salon/styles/visual.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
