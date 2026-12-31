---
task: 20261231-1138-assembled
address: SAL-TK-1197
workflow: assembled
stopped: gate
started: 2026-12-31T00:38:42Z
ended: 2026-12-31T02:21:59Z
branch: sal/tk-1197
base: 50077ffa061b6ff6f2a7412b25eb07021cdd96ce
tokens: 290495
by-model: claude-opus-5-6=89490, claude-sonnet-5-6=111515
budget: 0
---

# Task 20261231-1138-assembled

## Task

> This task comes from feedback 22. The person wrote of the Desk's column, Status tab, where the tasks under way show five rows and put the rest behind "and N more: ...": "No other tabs in this section limit rows in this way. Use consistent rules for displaying tables of data."
>
> What is wanted: a list of data in a column on the page shows all its rows in place, under one rule that every such list follows.
>
> What is there now:
> - `src/Salon.UI/World/WorldColumn.razor`: `RowsInPlace = 5` and `TaskRows` draw the first five tasks in `ul.desk-tasks` and the rest in `<details class="more-tasks">`. The Plans, Notes and Commits tabs of the same column have no such fold.
> - `src/Salon.UI/wwwroot/salon.css` styles `.column details.more-tasks`.
> - `src/Salon.UI/World/SpecialistPanel.razor`: `ReasonsInPlace = 5` does the same to the reasons a Specialist will take a turn, with `<details class="more-reasons">`.
> - `docs/salon/styles/layout.md` prescribes the fold of five for the Desk's Status, and five reasons in place for a Specialist's Status.
> - `docs/salon/styles/visual.md`, rule 17 on foldouts, uses the text "and 7 more: 4 running, 2 paused, 1 stalled" as its "Right" example, though the same rule says a foldout is wrong where the content is what the reader came for.
> - `docs/salon/manual/page.md` describes both folds.
>
> Do this:
> 1. Draw every task row in place in the Desk's Status, in the order the rows have now (stalled first, then paused, and so on). Remove the constant, the foldout and CSS that nothing uses any more. The column scrolls as it does for its other tabs.
> 2. Do the same for the reasons in `SpecialistPanel.razor`.
> 3. State the rule once in `visual.md`, where rules on foldouts or lists belong: a list of data in a column shows all its rows in place, and no list folds its tail behind a count. A log that grows without end may stop at a stated number, as the Commits tab does. Finished or archived groups that are folded whole under their own heading are a different thing and stay as they are. Give rule 17 a new "Right" example that the page really has.
> 4. Correct `layout.md` and `page.md` to match, and point to the rule instead of repeating it.
> 5. Look for any other list in `src/Salon.UI` that shows its first few rows and folds the rest. Bring one that is a list of data in a column under the rule. Name in your account any that you leave, with the reason.
>
> SAL-TK-1168 changes the same documents just before this task, so read them as they now are. SAL-PL-112c later removes "Latest commit" from the same Status tab: leave that line alone.
>
> It is done when a Desk with more than five tasks under way, and a Specialist with more than five reasons, show every row with no foldout, the documents say so, and the tests in `tests/Salon.UI.Tests` (`WorldColumnTests.cs` has the helpers `InPlace` and `Folded`) hold the new behaviour in place of the fold. Look at the page in a mock scene with more than five tasks, at the normal and the narrow width.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Everything is checked, and the description and report are recorded. Here is the result.  The Desk's Status now shows every task under way, and a Specialist's Status shows every reason it will take a turn, with no foldout.  **Changes** - **Page:** the "and N more" foldouts are gone from `WorldColumn.razor` and `SpecialistPanel.razor`, along with their constants and CSS. Tasks keep their order: stalled, then paused, then running. "Latest commit" is unchanged. - **Rule:** `visual.md` states it as rule 20, under "Lists in a column". Rule 17's "Right" example is now "Log 240" under a check's report. - **Documents:** `layout.md` and `page.md` point to rule 20. - **Tests:** `WorldColumnTests` and `SpecialistTests` now check that every row is in place and that there is no foldout.  **Checks** - The build passed, and so did the selected first-tier tests, including `WorldColumnTests` and `SpecialistTests`. - In the `thirty-live` scene, the Desk's rows show in place and the column scrolls, at widths of 1280 and 390. - In the `specialists` scene, all eight reasons show at both widths.  **Lists I left as they are**  In a column: - **A step's transcript:** it is a growing log that shows the latest entries, with "Show all". - **Friction items on a task:** also a growing log, which shows 50 and then an "N more" button. - **A plan step's "Earlier notes" or "Failed before":** history folded whole under its own heading. - **A Specialist's "N the same" rows in a grant comparison:** a named group folded whole. It is neither finished nor archived, so say if you want it under the rule. - **Archived posts on the Board:** an archived group.  Not lists of data in a column: - the Usage and Friction pages - the Archive dialog - the command bar's suggestions - the three task icons on a plan step's mark in the plane  **One consequence to know about:** the merge queues and the Finished, Specialists and Boards counts come after the task rows. With thirty tasks, you have to scroll past all of them to reach a merge queue. I recorded this as a follow-up; drawing the queues above the rows would fix it. | 111515 | 0b6ba7d7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: "N the same" fold does not fit rule 20 as written   `SpecialistColumn.razor` lines 65-68 (`details.grant-same`) draws the grant rows that differ and folds the rest behind "N the same", and `docs/salon/styles/layout.md` line 237 prescribes it: "the rows that are the same behind a count". Rule 20 in `visual.md` says no list folds its tail behind a count, and its two exceptions (an endless log, a finished or archived group) do not cover this. The author left the fold and named it in the account, as the task allows, and SAL-PL-82 asked for it. The person should choose: name it as a third exception in rule 20, or draw the same rows in place. - follow-up: Merge queues now sit below every task row   In `WorldColumn.razor` the Status tab draws `TaskRows`, then `MergeQueues`, then the counts. With all rows in place, a Desk with many tasks shows its merge queues only after scrolling: in `thirty-live` at 1440 wide the 25 rows take about 680 pixels before anything that follows them. The task asked for no change of order, so this is not a fault here. Drawing the queues above the rows would mend it, with `layout.md` and `page.md` changed to match. | 178980 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,092 tests passed

## Tool calls

- implement attempt 1: `read_file` 39, `search_files` 48, `build` 6, `test` 3, `look` 5
- review attempt 1: `read_file` 13, `search_files` 14, `build` 1, `look` 6, `test` 1

## Friction

- waited: 56 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: "N the same" fold does not fit rule 20 as written   `SpecialistColumn.razor` lines 65-68 (`details.grant-same`) draws the grant rows that differ and folds the rest behind "N the same", and `docs/salon/styles/layout.md` line 237 prescribes it: "the rows that are the same behind a count". Rule 20 in `visual.md` says no list folds its tail behind a count, and its two exceptions (an endless log, a finished or archived group) do not cover this. The author left the fold and named it in the account, as the task allows, and SAL-PL-82 asked for it. The person should choose: name it as a third exception in rule 20, or draw the same rows in place. - follow-up: Merge queues now sit below every task row   In `WorldColumn.razor` the Status tab draws `TaskRows`, then `MergeQueues`, then the counts. With all rows in place, a Desk with many tasks shows its merge queues only after scrolling: in `thirty-live` at 1440 wide the 25 rows take about 680 pixels before anything that follows them. The task asked for no change of order, so this is not a fault here. Drawing the queues above the rows would mend it, with `layout.md` and `page.md` changed to match."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `docs/salon/styles/visual.md`
- `src/Salon.UI/Components/FrictionItems.razor`
- `src/Salon.UI/Components/ReportView.razor`
- `src/Salon.UI/ReportWords.cs`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
- `tests/Salon.UI.Tests/FrictionPageTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
