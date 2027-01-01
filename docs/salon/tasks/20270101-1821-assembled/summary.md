---
task: 20270101-1821-assembled
address: SAL-TK-1280
workflow: assembled
stopped: reviewed
started: 2027-01-01T07:21:14Z
ended: 2027-01-01T08:02:07Z
branch: sal/tk-1280
base: 379d914e487943e2a7105be8b5210a8819ca8046
tokens: 682972
by-model: claude-opus-5-6=209756, claude-sonnet-5-6=263460
budget: 0
---

# Task 20270101-1821-assembled

## Task

> Two places on the page answer for themselves what one rule already answers. Make each use the rule. Both faults were found by reading the code and not reproduced, so begin each with a failing test.
>
> ## 1. A landed plan's column says that follow-ups not yet due wait on you
>
> `src/Salon.UI/Components/PlanCommands.razor` draws the section "Landed, waiting on you" from `plan.LeftToYou` without those in `plan.LeftFailed`. `LeftToYou` holds every open `human` step of the landed plan, also one that comes after another `human` step not done. `docs/salon/concepts/SAL-CN-21-follow-up.md` calls that one "Not yet due" and says it waits on no one. The follow-ups dialog and the list already put it under "Not yet due".
>
> `src/Salon.Core/FollowUps.cs` holds the rule: failed where the step is `Failed`, ready where it is `MayMark`, and not yet due otherwise.
>
> Wanted, for a landed plan:
> - "Landed, waiting on you" names only the ready ones.
> - Those not yet due stand in a list of their own under "Not yet due", the words of `src/Salon.UI/Components/FollowUpList.razor`, and do not read as waiting on the person.
> - "Failed" stays as it is.
> - A list with nothing in it is not drawn, and no open step is lost from the column.
> - The state comes from the one rule in `FollowUps.cs`, and is not worked out a second time in the component.
>
> SAL-PL-112d has just changed how these sections name a step. Keep its form and use it for the new list. What a plan that is not landed shows does not change.
>
> ## 2. The plane and the list can disagree on whether an ended plan is still at hand
>
> `WorldView.Stays` (`src/Salon.Core/WorldView.cs`) decides what the plane keeps. `WorldSession.UnderWay` (`src/Salon.UI/WorldSession.cs`) decides for the list (`GroupOf`, and the look of the row in `World/Outline.razor`) and for the Desk's column (`World/WorldColumn.razor`). `UnderWay` looks only for a live mend directly under a landed plan. `Stays` also keeps an ended plan that holds, in a step or directly, a task whose log cannot be read or any other task that stays. The plane then keeps the plan while the list folds it into history as finished.
>
> Wanted: one rule. An ended plan that stays on the plane is never in the list's folded history, its row is not drawn as ended, and the Desk's column has it among the plans under way. A plan that does not stay is in history, unless it needs attention as `NeedsAttention` has it now. What the plane keeps does not change.
>
> ## Tests
>
> - `tests/Salon.UI.Tests/PlanColumnTests.cs`: copy the fixture `Tried` and the test that begins `A_failed_step_reads_failed_is_listed_apart`. Draw a landed plan with one ready, one not yet due and one failed step, and assert which list each is in.
> - `tests/Salon.UI.Tests/FollowUpsDialogTests.cs`, about lines 205-228, asserts the group of a landed plan while its mend runs and after. Beside it, add an ended plan with a step's task whose log cannot be read: `Stays` is true and the group is not `History`.
> - `tests/Salon.UI.Tests/PlanOutlineTests.cs` holds the look of an ended plan's row. Cover the same plan there.
> - Say in your account which of the new tests you saw fail on the old code.
>
> ## Texts
>
> - `docs/salon/styles/layout.md`, "The list", says "A landed plan is active work until its mend has ended, and history then." Make it say the one rule. The rule for the plane, under "The plane", stays as it is.
> - `docs/salon/manual/page.md`, "Finished work leaves the plane", says that the list and the Desk's column have a landed plan with the plans under way until the mend ends. Make it agree, and say where the column names the follow-ups not yet due.
>
> Look at a landed plan with a follow-up of each of the three states, in light and dark, at desk width and at 390 pixels. The scene that SAL-PL-111b added to `src/Salon.Mock/Scenes.cs` for ready, failed and mended follow-ups is the place to start. Extend it only if it has no follow-up that is not yet due.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both faults are fixed, and each page now uses the existing rule.  **Landed plan's column** (`PlanCommands.razor`) - The lists now come from `FollowUps.Of`. "Landed, waiting on you" names only the ready follow-ups, and "Failed" is as before. - Those not yet due have their own "Not yet due" list after "Failed". It doesn't carry the class that marks things waiting on you, and empty lists aren't drawn. - Plans that haven't landed show what they did before.  **Plane and list** (`WorldSession.cs`) - `UnderWay` is now `WorldView.Stays`, so the list and the Desk's column agree with the plane. What the plane keeps is unchanged. - This also covers any other ended plan the plane keeps, such as one with a read problem, or a declined one whose task is still running.  **Tests, scene and docs** - I saw all three new tests fail on the old code, then pass:   - `A_landed_plans_follow_up_not_yet_due_is_listed_apart_from_those_that_wait_on_you`   - `An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way`   - `An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended` - The `plan-waits-on-you` scene had no follow-up that was not yet due, so I added step `f`. The existing empty-group dialog test now filters it out, so it still has an empty group to check. - `layout.md` and `page.md` now state the one rule, and `page.md` says where "Not yet due" appears. `SAL-CN-21` needed no change.  **Checks** - The build passes. All 5281 UI tests in the first tier passed; after a final variable rename, I rebuilt and reran the 177 column, dialog and outline tests. - I looked at the landed plan in light and dark, at desk width and at 390 pixels. - I didn't look at the second fix in a browser, as I know of no scene with an ended plan holding an unreadable task. The tests cover it. - I didn't run the other test projects (the `check` step does) or the process tier, since nothing here starts git, salon or a server.  **Left unchanged: a third place with the same fault.** The badge under a landed plan's title still counts `f` in "your steps: b, d, e.2, f", although the column below lists it as not yet due. That line is built in `WorldView.cs` without the follow-up rule. The task named only two places, so I've reported it as a follow-up. | 164123 | e4e13463 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Badge under a landed plan's title still counts f as yours   On DEM-PL-3 of `plan-waits-on-you` the line under the title, and the plan's row in the list, read "your steps: b, d, e.2, f · failed steps: c", while the column below has f under "Not yet due". `LeftLine` in `src/Salon.Core/WorldView.cs` (about line 790) works it out from `LeftToYou` without `LeftFailed`, not from `FollowUps.Of`. The fault was there before and the task names only the column's section and the list's grouping, so it does not hold this change. The mend is to build the line from `FollowUps.Of` and either leave out those not yet due or name them apart. - follow-up: layout.md does not name the not yet due letters   `docs/salon/styles/layout.md`, lines 240-242, says that above a plan's list of steps "each that waits on the person or has failed is a button that selects it". The column now also has a button there for each follow-up not yet due, which is neither. `docs/salon/manual/page.md` says it correctly. The task asked only for the passage under "The list" in layout.md, so this is one clause to add later. - unverified: Ended plan with an unreadable task not seen in a browser   I found no scene used for this that has an ended plan holding a task whose log cannot be read, so the second fix was not seen drawn. The component tests `An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way` and `An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended` cover it and pass. To see it, open `/list` in a repository with such a plan: the plan stands under "Active" (or "Needs attention" where something in it waits), not in the folded "Finished" group, its row is not greyed, and the Desk's Plans tab lists it. | 240116 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both places now use the one rule, and the conflicts with `main` are resolved. The build passes and all 5289 tests in `Salon.UI.Tests` pass on the merged code.  **What changed** - **Landed plan's column:** "Landed, waiting on you" names only the ready follow-ups. Those not yet due are listed by letter under "Not yet due", and "Failed" is as before. The state comes from `FollowUps.Of`, and a plan that hasn't landed shows what it did before. - **Ended plans:** `WorldSession.UnderWay` is now `WorldView.Stays`. An ended plan that stays on the plane is never in the list's folded history or drawn as ended, and the Desk's column has it under way. What the plane keeps is unchanged. - **Scene:** `plan-waits-on-you` has a new step `f`, which is not yet due. - **Docs:** `layout.md` and `page.md` now state these rules.  **Conflicts with `main`** - **`Scenes.cs`:** I kept both my step `f` and `main`'s two follow-up records. - **`FollowUpsDialogTests.cs`:** I kept `main`'s test of all three groups, now expecting 8 rows because of step `f`. My check that an empty group is left out is now a small test of its own. - **Fit with `main`:** a follow-up's letter can now be empty in the shared type, so I made one small change in `PlanCommands.razor`. Steps always have a letter.  **Tests seen failing on the old code**  I saw all three fail before `main` was merged in, and did not run them again against the old code afterwards: - `A_landed_plans_follow_up_not_yet_due_is_listed_apart_from_those_that_wait_on_you` - `An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended` - `An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way`  **Still wrong, outside this task**  The badge under a landed plan's title still counts steps not yet due as "your steps". In the scene it reads "your steps: b, d, e.2, f" although `f` is not due. It is built by `LeftLine` in `WorldView.cs`, a third place with the same fault. I left it because the task named two.  **Not verified** - **In the browser:** I looked at the landed plan in light and dark, at desk width and at 390 pixels. I didn't look at the ended-plan fix, as no scene has a plan with an unreadable task. - **Other tests:** I ran no other test project, and no process-tier or slow tests. | 99337 | 9437d3a5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Badge under a landed plan's title still counts f as yours   Not mended since attempt 1, and outside the two places the task names. On DEM-PL-3 of `plan-waits-on-you` the badge under the title, and the plan's row in the list, read "your steps: b, d, e.2, f · failed steps: c", while the column has f under "Not yet due". `LeftLine` in `src/Salon.Core/WorldView.cs` (about line 793) takes `LeftToYou` without `LeftFailed`. Building the line from `FollowUps.Of`, and leaving out those not yet due or naming them apart, would mend it. - follow-up: layout.md does not name the not yet due letters   Not mended since attempt 1. `docs/salon/styles/layout.md`, about lines 241-243, says of the steps named above a plan's list that "each that waits on the person or has failed is a button that selects it". A follow-up not yet due now has such a button too, and is neither. `docs/salon/manual/page.md` says it correctly. The task asked only for the passage under "The list", so one clause can be added later. - unverified: Ended plan with an unreadable task not seen in a browser   I know of no scene that has an ended plan holding a task whose log cannot be read, so the second fix was not seen drawn. The component tests `An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way` and `An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended` cover it and passed here. To see it, open `/list` in a repository with such a plan. Expect the plan under "Active", or under "Needs attention" where something in it waits, and not in the folded "Finished" group. Its row is not greyed, and the Desk's Plans tab lists it. | 179396 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,987 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,066 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 22, `test` 3, `build` 3, `look` 4
- review attempt 1: `read_file` 23, `search_files` 14, `build` 1, `look` 4, `test` 1
- implement attempt 2: `search_files` 16, `read_file` 11, `build` 1, `test` 1, `look` 4
- review attempt 2: `read_file` 18, `search_files` 10, `build` 1, `look` 4, `test` 1, 5 refused

## Session compressions

- implement attempt 2: 1

## Gate decisions

- approve: approved

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Badge under a landed plan's title still counts f as yours   On DEM-PL-3 of `plan-waits-on-you` the line under the title, and the plan's row in the list, read "your steps: b, d, e.2, f · failed steps: c", while the column below has f under "Not yet due". `LeftLine` in `src/Salon.Core/WorldView.cs` (about line 790) works it out from `LeftToYou` without `LeftFailed`, not from `FollowUps.Of`. The fault was there before and the task names only the column's section and the list's grouping, so it does not hold this change. The mend is to build the line from `FollowUps.Of` and either leave out those not yet due or name them apart. - follow-up: layout.md does not name the not yet due letters   `docs/salon/styles/layout.md`, lines 240-242, says that above a plan's list of steps "each that waits on the person or has failed is a button that selects it". The column now also has a button there for each follow-up not yet due, which is neither. `docs/salon/manual/page.md` says it correctly. The task asked only for the passage under "The list" in layout.md, so this is one clause to add later. - unverified: Ended plan with an unreadable task not seen in a browser   I found no scene used for this that has an ended plan holding a task whose log cannot be read, so the second fix was not seen drawn. The component tests `An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way` and `An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended` cover it and pass. To see it, open `/list` in a repository with such a plan: the plan stands under "Active" (or "Needs attention" where something in it waits), not in the folded "Finished" group, its row is not greyed, and the Desk's Plans tab lists it."
- refused: review attempt 2: `read_file` refused 5 times: "No match for after in this file."
- review finding: review attempt 2: passed with findings: "- follow-up: Badge under a landed plan's title still counts f as yours   Not mended since attempt 1, and outside the two places the task names. On DEM-PL-3 of `plan-waits-on-you` the badge under the title, and the plan's row in the list, read "your steps: b, d, e.2, f · failed steps: c", while the column has f under "Not yet due". `LeftLine` in `src/Salon.Core/WorldView.cs` (about line 793) takes `LeftToYou` without `LeftFailed`. Building the line from `FollowUps.Of`, and leaving out those not yet due or naming them apart, would mend it. - follow-up: layout.md does not name the not yet due letters   Not mended since attempt 1. `docs/salon/styles/layout.md`, about lines 241-243, says of the steps named above a plan's list that "each that waits on the person or has failed is a button that selects it". A follow-up not yet due now has such a button too, and is neither. `docs/salon/manual/page.md` says it correctly. The task asked only for the passage under "The list", so one clause can be added later. - unverified: Ended plan with an unreadable task not seen in a browser   I know of no scene that has an ended plan holding a task whose log cannot be read, so the second fix was not seen drawn. The component tests `An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way` and `An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended` cover it and passed here. To see it, open `/list` in a repository with such a plan. Expect the plan under "Active", or under "Needs attention" where something in it waits, and not in the folded "Finished" group. Its row is not greyed, and the Desk's Plans tab lists it."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.UI.Tests/FollowUpsDialogTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
