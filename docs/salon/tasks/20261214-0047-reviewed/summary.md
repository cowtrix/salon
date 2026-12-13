---
task: 20261214-0047-reviewed
address: SAL-TK-362
workflow: reviewed
stopped: gate
started: 2026-12-13T13:47:56Z
ended: 2026-12-13T14:08:37Z
branch: sal/tk-362
base: ac39a4dbea4b430ab13badde486a5936156474ab
tokens: 345774
by-model: claude-opus-5-5=75891, claude-sonnet-5-5=193992
budget: 0
---

# Task 20261214-0047-reviewed

## Task

> Three small mends to the page's looks.
>
> The person, 2026-12-14: "we should drop the lines between the desk and its plans/steps in the plane view, as the repo circle already relates that relationship. And there are various other small styling bugs (the universal search bar needs a margin at the top)".
>
> 1. **No lines from the Desk at the plane's top.** At the top of the plane, draw no line from a repository's centre to the plans and tasks around it, nor to the finished ones. They are the `spoke` paths of `src/Salon.UI/Plane/Plane.razor`, the `spoke small` ones among them. The repository's circle already says what belongs to it. This takes the place of the person's earlier wish (2026-11-26) that each task has a link to the Desk. Keep every line that says something else: those inside a plan's or a task's scene (order, waits, send-backs, reviews, the lines in and out of a scene), and links at the top between one task or plan and another. If a mark other than the Desk has a spoke at the top, say in your last message what you did with it and why.
> 2. **The bar has room above it.** The bar is `.bar-wrap` and `.bar-panel` in `src/Salon.UI/wwwroot/salon.css`. Closed, it has the header's `0.75rem` above it. Open, the panel is placed `0.35rem` higher than the bar, so it nearly touches the top of the window. Give it clear room above in both states, so that opening it does not look cut off and the text in it does not jump. Look at it both ways, wide and below 640px, with the sidebar open and collapsed.
> 3. **A long role does not run out of the column.** In the right-hand column, a step's "Role" (`src/Salon.UI/Components/StepDetail.razor`, a `LongText` in `.facts`) is wider than the panel: its first line is cut by the column's edge and its "Open" button cannot be reached. Seen on 2026-12-14 on a review step, at a window of 1600 by 1000. It should end in an ellipsis with "Open" beside it, as "Result" does.
>
> Build, then look at each with `look`, light and dark, before and after the change. Change the tests that hold the Desk's lines (`tests/Salon.UI.Tests/PlaneSpokeTests.cs` among them) to what now holds, and remove what tests only the lines that are gone. Follow "What to test" in `AGENTS.md`.
>
> You may not write under `docs/`. Say in your last message what section 3 of `docs/salon/design.md` and `docs/salon/manual/page.md` should now say of these lines. The reviewer should not fail the work for those documents.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All three mends are made. The build passed and the `Salon.UI.Tests` run passed (2916, none failed).  1. **Lines at the plane's top:** nothing at the top is joined to a repository's centre any more, including plans, tasks and finished marks. Links between one task or plan and another are kept, as are all the lines inside scenes.    - **Boards:** these also had a spoke at the top, to the repository rather than a Desk, and only the mock makes them. I removed it too, because it only said the board belongs to the repository, which the circle already says.    - **Tests:** I rewrote `PlaneSpokeTests.cs` to match, and removed the old line assertions from `PlaneFlowTests.cs` and `PlaneTests.cs`. 2. **Room above the bar:** the header now has `1.1rem` above the bar instead of `0.75rem`. The open panel clears the top of the window, and its text stays where it was. I looked at it wide and at 600px, with the sidebar open and collapsed. 3. **Long role:** it now ends in an ellipsis with "Open" beside it, in light and dark. The fix applies to any long fact in that column.    - **Mock change:** the `long-text` scene could not show the fault, so I gave its role a long first line in `src/Salon.Mock/LongTexts.cs`.    - **Step used:** the mock only let me check this on an implement step, not a review step like the one the person saw. It is the same component.  **Looking before and after** - There are no "before" pictures in dark for the open bar or the long role; only the plane's lines were seen dark both before and after. - The "after" pictures of the narrow window and the collapsed sidebar are light only. - The CSS changes have no automated test, since one would only repeat the stylesheet.  **Noticed and left alone:** the plane page was already slightly taller than the window, so the "Key" button is cut off at the bottom. The plane's height assumes a shorter header than the real one. I adjusted it only for the height I added.  **For the documents I may not write** - **Section 3 of `docs/salon/design.md`, and `docs/salon/manual/page.md`:** both should say: "At the plane's top no line runs from a repository's centre to its plans, tasks, finished marks or boards; the repository's circle says what belongs to it. Lines at the top only link one thing to another. Lines inside a scene are unchanged." - **Line 5 of `page.md`:** it calls each repository "a tree about its Desk". "A circle with its Desk at the centre" would now be more accurate. | 193992 | 7b0f1ab9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, does not block: src/Salon.UI/wwwroot/salon.css:451 lost the space after the brace (`.facts dt {color: ...`). It was `.facts dt { color: ...` before and every neighbouring rule has the space. The rule still works; restore the space when the file is next touched. - Item 1 holds. I looked at the top of the plane in `plans` and `three-repositories` (light) and `sixty-finished` (dark): no line runs from the centre to plans, tasks, finished marks or the '+40' mark. The code that draws links, joins and the in and out arrows of a scene is unchanged. The rewritten PlaneSpokeTests would fail if the lines came back. PlaneSpokeTests, PlaneFlowTests and PlaneWithAPlanTests pass (27 tests). Removing the boards' line too is reasonable and the author reported it. - Item 2 holds. I looked at 1440 wide in light and 600 wide in dark, closed and open, with the sidebar open. The open panel stands about 11px below the window's top and its text stays at the same height. I did not look at it with the sidebar collapsed; the author says they did. - Item 3 holds. In `long-text` on the implement step, at 1600 by 1000 in light and 1100 wide in dark, the Role ends in an ellipsis with 'Open' beside it inside the column. I did not see it on a review step, because the mock gives only the implement step a long role; both use the same component. - Left as it was: the 'Key' button is cut off at the bottom of the plane. The author reports it was so before this change. The page's height was lowered by the same 0.35rem the header gained, so this change should not make it worse. I did not look at the page as it was before. | 151782 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,069 tests passed

## Tool calls

- implement attempt 1: `build` 3, `look` 15, `test` 1
- review attempt 1: `build` 1, `look` 10, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- Minor, does not block: src/Salon.UI/wwwroot/salon.css:451 lost the space after the brace (`.facts dt {color: ...`). It was `.facts dt { color: ...` before and every neighbouring rule has the space. The rule still works; restore the space when the file is next touched. - Item 1 holds. I looked at the top of the plane in `plans` and `three-repositories` (light) and `sixty-finished` (dark): no line runs from the centre to plans, tasks, finished marks or the '+40' mark. The code that draws links, joins and the in and out arrows of a scene is unchanged. The rewritten PlaneSpokeTests would fail if the lines came back. PlaneSpokeTests, PlaneFlowTests and PlaneWithAPlanTests pass (27 tests). Removing the boards' line too is reasonable and the author reported it. - Item 2 holds. I looked at 1440 wide in light and 600 wide in dark, closed and open, with the sidebar open. The open panel stands about 11px below the window's top and its text stays at the same height. I did not look at it with the sidebar collapsed; the author says they did. - Item 3 holds. In `long-text` on the implement step, at 1600 by 1000 in light and 1100 wide in dark, the Role ends in an ellipsis with 'Open' beside it inside the column. I did not see it on a review step, because the mock gives only the implement step a long role; both use the same component. - Left as it was: the 'Key' button is cut off at the bottom of the plane. The author reports it was so before this change. The page's height was lowered by the same 0.35rem the header gained, so this change should not make it worse. I did not look at the page as it was before."

## Files reported changed

- `src/Salon.Mock/LongTexts.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneFlowTests.cs`
- `tests/Salon.UI.Tests/PlaneSpokeTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
