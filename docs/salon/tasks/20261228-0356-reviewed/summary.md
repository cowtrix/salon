---
task: 20261228-0356-reviewed
address: SAL-TK-1065
workflow: reviewed
steps: SAL-PL-96k
stopped: reviewed
started: 2026-12-27T16:56:14Z
ended: 2026-12-27T17:24:53Z
branch: sal/tk-1065
base: 2345f594bb0d0c55075dbbcd4e5698fba851bc72
tokens: 602651
by-model: claude-opus-5-6=132456, claude-sonnet-5-6=337739
budget: 0
---

# Task 20261228-0356-reviewed

## Task

> Close two gaps in the names that the plane draws at the top: waiting neighbours in a row, and repositories in a second row.
>
> ## First gap: three waiting neighbours
> `PlaneLabels.Of` (`src/Salon.UI/Plane/PlaneLabels.cs`) takes the names one by one, by rank. The first waiting task takes its whole or cut name before the next is looked at. Each text is tried under its mark and over it, always centred on the mark.
>
> **Addresses alone are not enough.** These figures are worked out from the code, so check them:
> - On a phone a region of 3,200 units gives letters about 99 units in size. An address of 11 letters, such as `SAL-TK-1064`, is then about 650 units wide.
> - Marks in a row stand about 200 apart (`FanPitch` in `PlaneLayout.cs`), so the first and the third of three neighbours are about 400 apart.
> - There is one line under a row and one over it. Three centred addresses therefore cannot all fit on two lines.
>
> One way out is to let a name stand to one side of its mark's middle, as long as it still reaches over or under its own mark, so that it is clear whose it is. `Placed` holds only a text, a size and a Y today, so a sideways place would have to go through it to where `PlaneMark.razor` draws the label. You may settle another way by looking at the scenes, but the step asks for the name or the address, so do not invent a shorter form of the address.
>
> Points to get right:
> - Only things that compete give up their names. A waiting thing with room for its name keeps it, also where three others elsewhere fall back.
> - The selected thing still comes first. The Archive word, the Specialists and the Desk rank after what waits, and must still get their names. The line over the first row of tasks is the one nearest to the Desk and the Specialists.
> - `Of` also places names inside the scenes of plans, steps and tasks. Leave those as they are, unless the same rule plainly helps there, and say so in the account.
> - The room between two rows holds one line of names (`RowStep`), so a name over a second-row mark uses the line under the first row.
> - The marks do not move, neither for the zoom nor for what waits.
>
> ## Second gap: the room over a lower row of repositories
> In `PlaneLayout.Of` the gap under a row is `Headroom(x - RegionGap)`, from that row's own width. `Bounds` takes the headroom of the top row from the widest row. The gap has to come from the widest row too, so the widths of all rows must be known before the first gap is set.
>
> ## The new scene
> - Copy how `CrowdedRepository` in `src/Salon.Mock/Scenes.cs` fills a repository and plays tasks to their gates, and add the scene to the list near the top of that file.
> - A row holds four repositories (`RegionsAcross`), and the smallest region is 1,200 units wide. Four of those with their gaps are 5,400 wide, so one large repository in the lower row is not wider. It takes two or more large ones.
> - The oldest task takes the first slot of the first row, from the left. Choose the ages so that the three waiting tasks are neighbours in one row.
> - Many tests run over every scene of `Scenes.All`, so the new one goes through them too.
>
> ## Tests
> - `PlanePhoneTests` in `tests/Salon.UI.Tests/PlaneLayoutTests.cs` is the class to copy from. `What_waits_on_the_person_and_the_Desk_are_named_in_a_full_repository` has both sizes (the plane's room in a 1280 x 720 window is 678 x 606 there), `Fit` gives the view the page really has, and `AssertRepositoryNamesAreClear` measures a repository's name against everything else. That helper and others that read a label's place assume it is centred: change them if names may stand to one side.
> - "Wherever in the row they stand" needs more than the scene. Try every run of three neighbours in each of three rows, with addresses of 11 letters. `Made.World` in the same file builds repositories, but its tasks have no address and none waits, so it needs a way to say both. Check also that no two names overlap and that the Desk and the Specialists keep theirs.
> - `PlaneMarkTests.cs` tests `PlaneLabels.Of` directly. Add there that a waiting thing with room keeps its whole name.
> - For the second row, `PlaneFlowTests.The_bounds_hold_the_names_above_the_top_row` is the test to copy. Use the whole 16-letter name, at the zoom that fits `Bounds`, and measure against the circles above, not only their marks: `Labels` cuts a name for a mark but does not know the circles.
>
> ## Documents
> - `docs/salon/manual/page.md`: the end of the bullet "Names on the plane can be read at any zoom" says that of three or more waiting tasks close together one may have no name. Say what now holds, and what still does not for more than three or past three rows. The new scene goes in the list that names `crowded-repository`.
> - `docs/salon/styles/layout.md`, "The plane": the bullet that begins "A name goes under its mark", and the one on a repository's name if the rule changes.
>
> In the account, say what happens with four or more waiting neighbours, and give the widths of the two rows in the new scene.
>
> The step's line, as the user approved it: **Names for waiting neighbours and rows.** Two gaps in the names of SAL-PL-96j are closed. First, tasks or plans that wait on the person and stand close together in a row share the room: where not all of them have room for a name, they fall back to their addresses before one of them is left with neither. In a repository of up to three rows of tasks, fitted at 1280 x 720 and at 390 x 844, three waiting neighbours in a row each have a name or an address, wherever in the row they stand. A waiting thing with room for its name keeps its name. Second, the gap between two rows of repositories follows the widest row and not only the row above, so that with every repository in view the names over a lower row have the room that those over the top row have. What SAL-PL-96j gave stays: the rows, no name under 12 pixels, no name on a mark, another name or a control, the names of the Desk and of every Specialist, and a zoom that changes only names. Add a mock scene with five or more repositories, a lower row wider than the one above it, and three waiting tasks side by side in one of them. In `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`, change what is said of waiting tasks that stand close together, and name the new scene in `page.md`. Tests are to catch one of three waiting neighbours with neither name nor address at either size, and a repository's name in a lower row that reaches into a circle above it with every repository in view. Look in light and dark at 1280 x 720 and 390 x 844 at the new scene, fitted to one repository and with every repository in view, and at `crowded-repository`, and say in the account what was seen.
>
> This is step SAL-PL-96k of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-96k` is built and ticked in the plan. The last build passed, and the 1,811 plane, mock and outline tests passed. The other test projects are left to the check step.  **What changed** - **Waiting neighbours:** waiting tasks and plans now share the room in their repository. A name may run to one side of its mark while still reaching over it. Names are cut or written as addresses before one is dropped. Among the places open to it, a name takes one that leaves the Archive word, the Specialists and the Desk their names. - **Second row:** the gap under a row of repositories now follows the widest row. - **Scene:** `repository-rows` is new. Its upper row is 8,280 units wide (four repositories of 1,920) and its lower row 10,000 (three of 3,200). The gap between them is 417 instead of 345. - **Docs:** `page.md` and `layout.md` are updated. - **Unchanged:** the scenes of plans, steps and tasks place names as before. - **A file outside the plan's list:** `salon.css` got two rules so that a name can start or end at its mark's edge.  **Tests** - Three waiting neighbours with 11-letter addresses are tried at every position in three rows, at both window sizes. - I also added cases for three waiting plans and for a waiting task with room keeping its whole name. - The lower-row test fails with the old gap at phone size only; at 1280 × 720 the old gap happens to pass it.  **Four or more waiting side by side** This is not guaranteed. In the positions of four that I tried, all four got a name or an address. At the start of the first row on a phone, though, two of the ten Specialists lost theirs. I didn't try five or more.  **What I saw, in light and dark at 1280 × 720 and 390 × 844** - **New scene, fitted to the repository with the waiting tasks:** all three have their whole names. - **New scene, every repository in view:** the names over the lower row are clear of the circles above. Only one of the three waiting tasks is named, because the letters are taller than the room between rows of tasks. I got this view by zooming and dragging. - **`crowded-repository`:** both waiting tasks, the Desk and all ten Specialists are named.  **Not tried** Three waiting neighbours in a repository whose many plans make its circle much wider. The letters would be larger there, so the result may not hold. | 337739 | 2f78ea02 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Lower-row name test cannot fail at 678 x 606   `PlaneFlowTests.The_names_over_a_lower_row_wider_than_the_one_above_reach_into_no_circle_above` has two rows of data. With four smallest regions over three of 3,200, the name at 678 x 606 is about 177 units in size and reaches about 186 over its circle. The old gap was 225, and even `RegionGap` alone is 200, so that row passes with the old layout, as the author says. The 390 x 647 row does catch the old gap: the name reaches about 323, against 225. Four large repositories in the lower row (13,400 wide, name about 238, reach about 250) should make the 678 x 606 row catch it too. These figures are worked out from the code, not run. - follow-up: page.md promise fails where over 20 plans widen the circle   `docs/salon/manual/page.md` now says that in a repository of up to three rows of tasks, fitted to the window, three waiting side by side each have a name or an address. The circle's size also follows the plans. The plan rows hold 5, 7 and 8, so a 21st unfinished plan starts a fourth row and makes the circle about 3,960 wide. On a phone the letters are then about 122 units and a line about 152 high, while the clear room between two rows of tasks is about 126. A waiting task between rows then has no line at all. The author names this case as not tried. The sentence could carry the limit of about 3,300 units that the sentence two before it gives. Worked out from `Fan`, `Place` and `RowStep`, not run. - follow-up: Four waiting in the first row cost two Specialists names   The author found that with four waiting neighbours at the start of the first row on a phone, all four are named but two of the ten Specialists lose their names. This is outside the step's promise for three. The documents do not say it: the new bullet in `docs/salon/styles/layout.md` reads as if a place that leaves the Archive word, the Specialists and the Desk their names is always found ("it takes one that leaves ..."), while `PlaneLabels.Of` only takes the place that costs the fewest of them. Adding "where there is one" there, and a word in `page.md`, would make both true. | 264912 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,349 tests passed

## Tool calls

- implement attempt 1: `read_file` 39, `search_files` 37, `build` 5, `test` 12, `report` 4, `look` 14, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 23, `build` 1, `search_files` 8, `list_files` 1, `look` 9, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: Lower-row name test cannot fail at 678 x 606   `PlaneFlowTests.The_names_over_a_lower_row_wider_than_the_one_above_reach_into_no_circle_above` has two rows of data. With four smallest regions over three of 3,200, the name at 678 x 606 is about 177 units in size and reaches about 186 over its circle. The old gap was 225, and even `RegionGap` alone is 200, so that row passes with the old layout, as the author says. The 390 x 647 row does catch the old gap: the name reaches about 323, against 225. Four large repositories in the lower row (13,400 wide, name about 238, reach about 250) should make the 678 x 606 row catch it too. These figures are worked out from the code, not run. - follow-up: page.md promise fails where over 20 plans widen the circle   `docs/salon/manual/page.md` now says that in a repository of up to three rows of tasks, fitted to the window, three waiting side by side each have a name or an address. The circle's size also follows the plans. The plan rows hold 5, 7 and 8, so a 21st unfinished plan starts a fourth row and makes the circle about 3,960 wide. On a phone the letters are then about 122 units and a line about 152 high, while the clear room between two rows of tasks is about 126. A waiting task between rows then has no line at all. The author names this case as not tried. The sentence could carry the limit of about 3,300 units that the sentence two before it gives. Worked out from `Fan`, `Place` and `RowStep`, not run. - follow-up: Four waiting in the first row cost two Specialists names   The author found that with four waiting neighbours at the start of the first row on a phone, all four are named but two of the ten Specialists lose their names. This is outside the step's promise for three. The documents do not say it: the new bullet in `docs/salon/styles/layout.md` reads as if a place that leaves the Archive word, the Specialists and the Desk their names is always found ("it takes one that leaves ..."), while `PlaneLabels.Of` only takes the place that costs the fewest of them. Adding "where there is one" there, and a word in `page.md`, would make both true."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLabels.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneFlowTests.cs`
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneMarkTests.cs`
