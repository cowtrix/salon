---
task: 20261228-2030-reviewed
address: SAL-TK-1096
workflow: reviewed
steps: SAL-PL-96r
stopped: reviewed
started: 2026-12-28T09:30:04Z
ended: 2026-12-28T10:25:33Z
branch: sal/tk-1096
base: a25c6df90714e0a9fb34edec3700539f435030dc
tokens: 698638
by-model: claude-opus-5-6=162005, claude-sonnet-5-6=374628
budget: 0
---

# Task 20261228-2030-reviewed

## Task

> The plane draws what stands round a repository's Desk as a segmented doughnut: a filled segment for each Specialist, and thinner grey outlines, the "fixtures", for the Board and the Archive control. This step mends four small faults in it. Its look, its order and its sizes are settled.
>
> ## Where to start
>
> **`src/Salon.UI/Plane/PlaneLayout.cs`**
> - `Segment`, at the top of the file: `LabelGap` (14), `LabelArc` (the line the letters stand on), `LabelRoom` (the boxes that keep other things off them) and `Letters` (how many fit). `Clearance`, further down, is how far out links keep. It uses `LabelGap` too, between `SegmentLabelRoom` and `MostClearance`.
> - `Around` prices each bend as `(Hit, Crossed, Named, Push)`. When the best one still crosses the doughnut (`Crossed == 2`) it calls `Skirt`.
> - `Skirt` runs straight in from one mark, round, and straight out to the other, and looks at no marks.
> - `Docked`, for a link that ends at a segment, already does what `Skirt` lacks: it tries many angles round the doughnut and prices the straight run by the marks and names it meets. Copy that pattern.
>
> **`src/Salon.UI/wwwroot/salon.css`**: the block that begins "The doughnut:", with the `.archive` rules after it. The Board is a `.mark.fixture`. The Archive control is a `g.archive` with rules of its own, so a change of hover has to be made for both.
>
> **`src/Salon.UI/Plane/PlaneMark.razor`**: the `else` after `@if (Segment is { } segment)`, whose content is not indented.
>
> **`src/Salon.UI/Plane/Plane.razor`**: `g.archive` near the top, and `Labels`, which cuts and places the names along the doughnut. Read them; they may need no change.
>
> ## Points to get right
>
> - **Why names touch.** This is worked out from the code, so check it on the page. The outline is 16 units wide when selected or focused, so 8 of the 14 units are gone. On the upper half `LabelArc` puts the baseline itself at `Outer + LabelGap`, so the tail of a "p" or "g" hangs below it, towards the outline, by a share of the letter size. Letters get larger in units as the plane is zoomed out, and so do the tails. A larger fixed gap may therefore be enough at 1280x720 and not on a phone. If so, allow for the tail in `LabelArc` on the upper half, and keep `LabelRoom` in step with where the letters really stand. On the lower half the letters' tops face the outline.
> - **What a wider gap pushes on.** `Clearance` is capped, so with ten Specialists the names could reach the way the links take. The first outer circle is also set out from the doughnut's reach. Do not let a repository grow noticeably for this. No name may lose letters at 1280x720, and what a phone shows in `crowded-repository` today should not get worse: 3 or 4 letters of most Specialists' names.
> - **Hover.** A Specialist's hover changes its fill. A fixture has no fill at rest, and its hover only goes from the muted grey to the text colour. Settle by looking what makes it as plain, for example a light neutral fill or a thicker outline. Hover must not hide or be taken for selection or keyboard focus, which use the accent colour. The hover of a thing that is selected still shows that it is selected.
> - **Links.** Try both ways round the doughnut, and let the run in and the run out each choose its angle. Compare the result with the bend that stays outside the doughnut and touches a mark, so that the better of the two is drawn. If every way meets a mark, draw the one that meets fewest. Staying out of the doughnut and its names comes before missing a mark. Keep the rule by which several links between the same two marks lie apart (`taken`, `nth`). Links that `Around` can already bend clear of everything should come out as they do now.
> - `PL-9` to `PL-7` in `waiting-plans` crosses the lower edge of the name `TK-4`. That is known and accepted: do not work on it.
> - **Zoom and selection move no mark**, and the gap must not depend on whether a segment is selected or focused.
>
> ## Tests
>
> In `tests/Salon.UI.Tests/PlaneDoughnutTests.cs`:
> - `Words_on_the_doughnut_read_left_to_right_outside_it_at_any_zoom` reads the drawn arc of each name at three zooms. It asks only that the line is outside `Outer`: copy or extend it for the outline at its thickest, with the tails of the letters counted.
> - `No_link_runs_through_the_doughnut_or_the_words_along_it` checks links between every pair of tasks with `Made.World(new Shape(...))` and `PlaneChevrons.Flatten`. Its nine tasks may all stand on the first circle. For links from a second circle, use a world with enough tasks to fill the first, and check the links against the marks as well.
>
> Make sure that the new link test fails on the code as it is now, and say so in your report.
>
> ## Documents
>
> `docs/salon/styles/layout.md`, heading "The plane", and the entries on the plane in `docs/salon/manual/page.md`: change them only where a sentence is no longer true.
>
> ## Looking
>
> The step's line names the scenes, sizes and themes. No scene is known to draw a Specialist that itself waits on the person, or a link that goes round by `Skirt`. A small addition to a scene in `src/Salon.Mock/Scenes.cs` is welcome where it lets these be seen; a test that counts nodes may then need its number changed. Hover and keyboard focus need a real pointer and real keys on the page. For focus: click nothing, tab to the plane, press Right to the Desk, Enter, then Right.
>
> List in your report each combination of scene, size and theme that you looked at, and each that you did not.
>
> The step's line, as the user approved it: **Doughnut names, hover and links tidied.** Four small faults that the review of SAL-PL-96q left are mended; the look and the rules of the doughnut stay. **Names:** a name along the upper or the lower half stands clear of its segment's outline, also of the dashed outline of a paused Specialist and of the thicker outline of selection and keyboard focus. Today the feet of `Resting` and `Broken` in `specialist-states`, and of `Exports` and `Reports` in `specialists` under keyboard focus, stand on the outline at 1280 x 720. Change `Segment.LabelGap` in `src/Salon.UI/Plane/PlaneLayout.cs` by no more than that needs. **Hover:** hover on the Board and on the Archive control shows as plainly as on a Specialist, as SAL-PL-96q asked, still with no fill at rest and no new colour. Today only the outline changes from one grey to another. **Links:** a link between two plans or tasks that has to go round the doughnut (`Skirt`, called by `Around`) passes under no mark where a way round without one can be found. Today `Skirt` checks no marks, and a bend that crosses the doughnut is preferred to one that stays outside and touches a mark. A link stays out of the doughnut and its names as now. **Code:** the `else` block round the old mark in `src/Salon.UI/Plane/PlaneMark.razor` is indented. **Still to hold:** what SAL-PL-96q gave for names, presses, sizes and order, with zoom and selection moving no mark. Tests are to catch a name that meets its segment's outline at its thickest, on either half, and a link from the second or a later circle that goes round the doughnut under a mark of the first though a clear way is there. Change `layout.md` and `page.md` only where what they say is no longer so. The author and the reviewer each look at `specialist-states`, `specialists`, `three-repositories`, `waiting-plans` and `crowded-repository`, at 1280 x 720 and 390 x 844, light and dark. They look at hover and keyboard focus on a Specialist, the Board and the Archive control, and, on a page made for the look if no scene shows it, at a Specialist that waits on the person and a link that goes round the doughnut. They say in the account what they saw.
>
> This is step SAL-PL-96r of the plan in docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All four faults are mended and step `SAL-PL-96r` is ticked. The last build passed, and the UI tests in the first tier passed (4537 of 4537).  **What changed** - **Names:** the letter tails of upper names were hanging into the outline. Those names now sit a quarter of the letter size further out. `LabelGap` stays at 14, and the room a name takes is unchanged, so no name loses letters. - **Hover:** the Board and the Archive control now get a light fill and a brighter outline, using existing colours. - **Links:** a link going round the doughnut now tries both directions and several angles. It passes under no mark where it finds a way, and under as few as it can otherwise. - **Code:** the `else` block in `PlaneMark.razor` is indented. - **Docs:** `layout.md` and `page.md` are still true, so I left them.  **Tests** - The name test failed on the old code in four scenes. - The link test, in its first form with 60 tasks, failed on the old code. I then cut it down, and checked the final form against a copy of the old routing behaviour, where it failed on the same pair of marks.  **What I saw** I looked at all five scenes at 1280 x 720 and 390 x 844, light and dark (20 combinations):  \| Scene \| What I saw \| \|---\|---\| \| `specialist-states` \| `Resting` and `Broken` stand clear of the outline. \| \| `specialists` \| `Exports` and `Reports` are clear at rest, and `Reports` is clear under keyboard focus. \| \| `three-repositories` \| `Board` and `Archive` are clear. \| \| `waiting-plans` \| Names are clear. The known crossing of the `TK-4` name is still there. \| \| `crowded-repository` \| On the phone most Specialists' names show 3 or 4 letters, and `Imports` and `Mailer` show none. I took no earlier picture, but the code that fits names is unchanged. \|  - **Hover (dark):** it shows plainly on the Board, the Archive control and a Specialist. - **Keyboard focus (light):** the thick dashed accent outline on the Board, the Archive control and `Reports` can't be mistaken for hover. - **Waiting Specialist:** `specialist-asks` shows one, with its badge (1280 x 720, light). - **Link round the doughnut:** no scene showed one, so I changed scenes temporarily and then put them back. The links stayed out of the doughnut and its names and passed under no square.  **Not looked at** - Hover in the light theme. - Keyboard focus in the dark theme. - `Exports` under keyboard focus. - Hover over a selected segment.  I also did not time the new routing in a very large repository.  **Two things left for later** - Routing assumes every plan or task name is written under its mark. Some are written above, so a link can cross one, as happened with `TK-1` in a temporary scene. - Routing treats a plan's square as a circle, so a link could clip a corner. | 374628 | 15e548b8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A link drawn round the doughnut was not seen by me   No scene draws a link by `Skirt`, and I may not add one. I read the routing and ran `A_link_from_an_outer_circle_goes_round_the_doughnut_under_no_mark_of_the_first`, which passes. The author saw such links on scenes changed for the look and then put back. To see one: in `src/Salon.Mock/Scenes.cs`, temporarily let a plan of the second circle in `crowded-repository` wait on one straight across the Desk, and open `/plane`. Expect the link to run in, round the doughnut outside its names, and out, under no task or plan of the first circle. - unverified: The new link test was not run on the old routing here   The author says an earlier form of the test (60 tasks) failed on the code before the change, and that the final form failed on a copy of the old routing, on the same pair of marks. I have no way to run the old code. To check: put `PlaneLayout.cs` back to commit a25c6df90714, keep the new `PlaneDoughnutTests.cs`, and run `PlaneDoughnutTests`. Expect the new link test to fail with "runs under", and the rows of the words test to fail with "meet its outline". - unverified: Time of `Skirt` in a very large repository not measured   For each link that goes round, `Skirt` tests up to 127 straight runs from each end, 61 points each, against every mark twice and every name, then prices every pair of runs both ways. By reading, this is of the same order as the 61 steps of bends `Around` already tries, and `_around` keeps the result for the layout. The scenes loaded without a note of slowness, but none of them draws such a link. Neither the author nor I timed a repository with hundreds of marks and many links across the Desk. - follow-up: Links do not know of names written above a mark   `PlaneLayout.Words` puts every plan's and task's name under its mark. The page writes some above, such as `TK-1` in `waiting-plans` and `TK-7`, `TK-14`, `TK-15` and `TK-16` in `crowded-repository`. So `Around`, `Skirt` and `Docked` may cross such a name, and may avoid an empty place under the mark. This was so before the change, and the author names it too. `page.md` already says a link may cross a label. | 324010 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,426 tests passed

## Tool calls

- implement attempt 1: `read_file` 56, `search_files` 21, `build` 8, `look` 40, `test` 12, `plan_step` 1
- review attempt 1: `read_file` 48, `build` 1, `search_files` 5, `look` 39, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: A link drawn round the doughnut was not seen by me   No scene draws a link by `Skirt`, and I may not add one. I read the routing and ran `A_link_from_an_outer_circle_goes_round_the_doughnut_under_no_mark_of_the_first`, which passes. The author saw such links on scenes changed for the look and then put back. To see one: in `src/Salon.Mock/Scenes.cs`, temporarily let a plan of the second circle in `crowded-repository` wait on one straight across the Desk, and open `/plane`. Expect the link to run in, round the doughnut outside its names, and out, under no task or plan of the first circle. - unverified: The new link test was not run on the old routing here   The author says an earlier form of the test (60 tasks) failed on the code before the change, and that the final form failed on a copy of the old routing, on the same pair of marks. I have no way to run the old code. To check: put `PlaneLayout.cs` back to commit a25c6df90714, keep the new `PlaneDoughnutTests.cs`, and run `PlaneDoughnutTests`. Expect the new link test to fail with "runs under", and the rows of the words test to fail with "meet its outline". - unverified: Time of `Skirt` in a very large repository not measured   For each link that goes round, `Skirt` tests up to 127 straight runs from each end, 61 points each, against every mark twice and every name, then prices every pair of runs both ways. By reading, this is of the same order as the 61 steps of bends `Around` already tries, and `_around` keeps the result for the layout. The scenes loaded without a note of slowness, but none of them draws such a link. Neither the author nor I timed a repository with hundreds of marks and many links across the Desk. - follow-up: Links do not know of names written above a mark   `PlaneLayout.Words` puts every plan's and task's name under its mark. The page writes some above, such as `TK-1` in `waiting-plans` and `TK-7`, `TK-14`, `TK-15` and `TK-16` in `crowded-repository`. So `Around`, `Skirt` and `Docked` may cross such a name, and may avoid an empty place under the mark. This was so before the change, and the author names it too. `page.md` already says a link may cross a label."

## Files reported changed

- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneDoughnutTests.cs`
