---
task: 20270101-1304-assembled
address: SAL-TK-1262
workflow: assembled
stopped: gate
started: 2027-01-01T02:04:33Z
ended: 2027-01-01T02:50:16Z
branch: sal/tk-1262
base: fd03e673677b9f69e8fa92f13dfb6d774b3224a3
tokens: 564251
by-model: claude-opus-5-6=195656, claude-sonnet-5-6=172939
budget: 0
---

# Task 20270101-1304-assembled

## Task

> In the scene of a plan's step, and in the scene of a task, the names of the things drawn above the circle can lie on the scene's title. Make no such name lie on the title, and keep every one of those names.
>
> It was reported from the page as feedback 32, at a zoom of 0.337: a step that comes after three gates, whose middle gate's name was drawn across the step's title. The cause below was found by reading the code and by arithmetic; nothing was run, so confirm it with a failing test first.
>
> ## Cause
>
> - `PlaneLayout.PlaceBeforeAndAfter` sets what comes before a step in a row above its circle, and what comes after in a row below, 340 apart (`NamedPitch`). `NameOf` keeps a room 340 wide under each for its name.
> - `Plane.razor` `ProxyLabel` cuts a name there to 28 letters, whatever the zoom. `PlaneLabels.Of` draws it at no less than 12 pixels on the screen, so at zoom 0.337 its size is 36 and 28 letters are about 605 wide. Even at zoom 1 they are about 353 wide.
> - So the left name takes its seat under its mark, the middle one no longer fits beside it and is seated over its mark instead, where the title stands.
> - `Plane.razor` `Labels` adds `layout.TitleBox` to the boxes already taken, but `TitleBox` is null for a round bound, which a step's and a task's scene have. So nothing keeps a name off the title there.
>
> Reserving the title alone is not enough: the middle name would then have no seat and be left out.
>
> ## Wanted
>
> - In every scene that draws a title, no name lies on the title, at any zoom at which names are drawn. The box reserved is that of the title as it is drawn, cut as it is drawn.
> - In a row of two or more above or below the circle, a name too long for its own 340 place is cut to the letters that place holds at the zoom, and not straight to 14 letters, which is the first cut `PlaneLabels` tries now. With room for 26 letters it shows 26. All the names of the row are drawn wherever its place holds at least the 6 letters `PlaneLabels` takes as the least.
> - Something alone in its row keeps the name it has now, as long as it does not lie on the title.
> - The same holds in a step's scene and a task's scene, above and below.
> - Names in a plan's own scene and at the top stay as they are.
> - No mark, line or scene moves, and `PlaneLayout.Picture` and `Bounds` stay as they are for round scenes. `InScene.AssertProxiesSound` in `tests/Salon.UI.Tests/PlaneSceneTests.cs` reads a null `TitleBox` as "the picture is no larger than the bound", so take care if `TitleBox` is given for round scenes.
> - The mark's tip and its spoken name keep giving the full name.
>
> ## Tests
>
> - Three gates with long titles before one step, drawn in that step's scene at zoom 1 and at 0.337: three names are drawn, none lies on another or on the title. It must fail on the code as it is now; say in your account whether you saw it fail.
> - The same for a row below the circle, and for a task's scene that has such a row.
> - A name in a row is cut to what its place holds, not to 14 letters, where more fit.
> - One thing alone in its row keeps its name uncut beyond today's cut.
>
> `MadePlan.World` in `PlaneSceneTests.cs` makes a plan; its steps have short titles, so lengthen them. `NamedTaskDrawingTests.Drawn` in `PlaneMarkTests.cs` draws a made world at a zoom, and `PlaneLabels.BoxOf` gives the box of drawn words. No new mock scene is needed, so leave `Scenes.cs` alone.
>
> ## Texts
>
> - `docs/salon/manual/page.md`, about lines 541-548, says that only a step's name in a plan's scene is cut short first, and what a name never lies on. Make both true of the new behaviour.
> - `docs/salon/styles/layout.md`, about line 484, says "Only a step's name in a plan's scene is cut short first. A label never lies on a mark, another label or a control." Make that true as well, and say that a label never lies on the scene's title.
> - While in `page.md`, two small things left by an earlier task: about line 725 a line holds only the words "small marks,", so wrap that paragraph again; about line 506, say that a plan declined after its last gate landed keeps the date it landed.
>
> Other tasks are changing other passages of these two documents, so change only these.
>
> It is done when the new tests pass, the existing tests of the plane pass, and both documents say what the page does.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Names above and below a step's or task's circle no longer lie on the scene's title, and every name in your three-gate case is still drawn.  **The cause was as described.** I wrote the tests first and saw them fail on the old code. Names ran to 28 letters and the middle one was moved up over its mark. At zoom 0.14 it was left out altogether.  **What changed** - The title's space is now kept clear in step and task scenes, not only plan scenes (`PlaneLayout.TitleBox`). `Picture` and `Bounds` for round scenes are unchanged. - In a row of two or more, a long name is cut to what its own 340-wide place holds: 26 letters at zoom 1 and 15 at 0.337. A name alone in its row is cut as before. - `page.md` and `layout.md` describe the new behaviour. I also made your two small fixes in `page.md`.  **Tests** - The new tests are in `tests/Salon.UI.Tests/PlaneRowNameTests.cs`. They cover rows above and below, in step and task scenes, and names alone in their row. - I changed two conditions in `PlaneSceneTests.AssertProxiesSound`. They used a missing `TitleBox` to mean "round scene", so they now check the scene's shape instead and test the same things. - The build passes, and so do the 1140 plane and page tests I selected. The documentation edits came after that test run.  **Pictures:** I looked at a step scene with two names above and two below, at two window sizes. I did not rebuild the exact plan from feedback 32; the three-gate test stands in for it.  Below zoom 0.3, finished steps still show no names, as the existing rule says. So "every name is drawn down to 6 letters" applies there only to unfinished ones. | 154844 | 0766b9e2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Both documents deny a cut that the page still makes   docs/salon/manual/page.md:543-545 and docs/salon/styles/layout.md:484-485 now say that only a step's name in a plan's scene, and a name in a row of two or more above or below a step's or a task's circle, are cut short first. The page cuts others too. In `Plane.razor` `Add`, `Cuts` is true for every PlanStep, so a step's proxy that is in no such row still gets the 14-letter cut of `PlaneLabels.Seats` where its 28 letters have no free seat.      Seen on `look`: scene `plan-tree`, `/plane?at=demo%2F%40plan%2FDEM-PL-1%2Fd`, window 1100 by 430, then into the task Upload progress. The step that holds the task, at the left of the circle, is written "DEM-PL-1d Upl…". At 1100 by 600 the same name is whole. By the same code a step alone in its row above or below is cut to 14 where something, such as the view switch, is in the way.      The code is right here: the task asks that a lone name keeps today's cut. The task also asks that this sentence be made true in both documents. Say that any step's name may be cut short first, to 14 letters where the whole has no room, and that one in a row of two or more is cut to what its own place holds instead. "One alone in its row is not cut to a place" in page.md may stay if the 14-letter cut is said beside it. - to fix: page.md:525 is one line of about 155 characters   The passage on a plan declined after its last gate landed was put in without wrapping what follows: docs/salon/manual/page.md:525 runs from "landed), and a task at its last event" to "A row says its type, address,", where the lines about it are about 95 long. Wrap the rest of that paragraph. The task asked for the wrapping of this file to be mended in the other small passage, so it should not leave a new fault of the same kind. The words themselves are right. | 241692 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Names above and below a step's or task's circle no longer lie on the scene's title, and every name in the three-gate case is still drawn. Both review findings are fixed.  **The cause was as the task described.** In the first attempt I wrote the tests first and saw them fail on the old code. Names ran to 28 letters and the middle one was moved up over its mark. At zoom 0.14 it was left out altogether.  **What changed** - **Title:** its space is now kept clear in step and task scenes, not only plan scenes (`PlaneLayout.TitleBox`). `Picture` and `Bounds` for round scenes are unchanged. - **Rows:** in a row of two or more, a long name is cut to what its own 340-wide place holds: 26 letters at zoom 1 and 15 at 0.337. A name alone in its row is cut as before. - **Review fix, the cut:** `page.md` and `layout.md` now say that any step's name may be cut short first, to 14 letters where the whole has no room, and to fewer by a side of a plan's background. A name in a row of two or more is cut to its own place instead. - **Review fix, wrapping:** I rewrapped the rest of the paragraph about a plan's end date, and one short line in the names paragraph. - **Your two small fixes in `page.md`:** a plan declined after its last gate landed keeps its landed date, and the "small marks," line is wrapped.  **Tests** - The new tests are in `tests/Salon.UI.Tests/PlaneRowNameTests.cs`. They cover rows above and below, in step and task scenes, and names alone in their row. - I changed two conditions in `PlaneSceneTests.AssertProxiesSound`. They used a missing `TitleBox` to mean "round scene", so they now check the scene's shape instead and test the same things. - In this attempt the build passed, and so did the 1140 plane and page tests I selected. After that run I only rewrapped three lines of `page.md`.  **Pictures:** in the first attempt I looked at a step scene with two names above and two below, at two window sizes. This attempt changed only documents, so I took no new pictures. I did not rebuild the exact plan from feedback 32; the three-gate test stands in for it.  Below zoom 0.3, finished steps still show no names, as the existing rule says. So "every name is drawn wherever its place holds 6 letters" applies there only to unfinished ones. | 18095 | eec4ec73 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A row's name near the view switch goes, not cut to 14   A name in a row of two or more has one cut only, the letters its place holds (`Fills` in `PlaneLabels.Seats`). Where a page control clips the end of that, no shorter cut is tried, and above the circle the seat over the mark is now the title's. Seen on `look`: scene `plan-tree`, `/plane?at=demo%2F%40plan%2FDEM-PL-1%2Fd`, 1440 by 900, the plane dragged by 135, -100. "DEM-PL-1b A totals row" is left out beside the Plane switch, where by arithmetic 14 letters would fit. It comes back when the plane is moved, its tip gives the full name, and both documents say a name with no free place is left out, so it does not hold this change. If it is wanted, `Seats` could try the 14-letter cut after the place's own. | 149620 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,794 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,794 tests passed

## Tool calls

- implement attempt 1: `search_files` 12, `list_files` 1, `read_file` 18, `test` 2, `build` 1, `look` 2, 1 refused
- review attempt 1: `read_file` 21, `build` 1, `search_files` 10, `test` 1, `look` 8, 1 refused
- implement attempt 2: `read_file` 4, `build` 1, `test` 1
- review attempt 2: `read_file` 12, `build` 1, `search_files` 4, `test` 1, `look` 6

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 18 min in all to start or for the machine's resources
- refused: review attempt 1: `send_report` refused once: "The title of finding 1 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 2: passed with findings: "- follow-up: A row's name near the view switch goes, not cut to 14   A name in a row of two or more has one cut only, the letters its place holds (`Fills` in `PlaneLabels.Seats`). Where a page control clips the end of that, no shorter cut is tried, and above the circle the seat over the mark is now the title's. Seen on `look`: scene `plan-tree`, `/plane?at=demo%2F%40plan%2FDEM-PL-1%2Fd`, 1440 by 900, the plane dragged by 135, -100. "DEM-PL-1b A totals row" is left out beside the Plane switch, where by arithmetic 14 letters would fit. It comes back when the plane is moved, its tip gives the full name, and both documents say a name with no free place is left out, so it does not hold this change. If it is wanted, `Seats` could try the 14-letter cut after the place's own."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLabels.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `tests/Salon.UI.Tests/PlaneRowNameTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
