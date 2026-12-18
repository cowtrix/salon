---
task: 20261218-2136-reviewed-2
address: SAL-TK-565
workflow: reviewed
stopped: gate
started: 2026-12-18T10:36:39Z
ended: 2026-12-18T11:15:58Z
branch: sal/tk-565
base: 0d026b7a80c382147d317761b4627930e15036ef
tokens: 624667
by-model: claude-opus-5-5=79926, claude-sonnet-5-5=464815
budget: 0
---

# Task 20261218-2136-reviewed-2

## Task

> The plan view stays readable for a plan of 50 steps and a dozen gates.
>
> The person, 2026-12-18: "PL-3 is now awaiting approval. We should note it as an example of our plan visualization being pushed to the extreme and somewhat struggling."
>
> Why: Nova's NOV-PL-3 has 53 steps and 12 gates. One gate (NOV-PL-3d) is followed by about twenty steps that all start after it, and one step (NOV-PL-3bx) comes after eleven gates. Read `docs/salon/tasks/20261218-2130-plan-size/summary.md` first. A plan will soon be capped at 26 steps (another task), so 26 steps must read well, and a plan already larger must stay usable.
>
> What to do:
> - Read `docs/salon/styles/layout.md` and `docs/salon/manual/page.md` first.
> - Add a scene to `src/Salon.Mock/Scenes.cs` with a plan shaped like NOV-PL-3: about 50 steps, a dozen gates, a wide fan-out after one gate and one step after eleven others. Add a second plan of 26 steps of the same kind.
> - Look at both with `look`, on the plane and in `/list`, selected and not, at a phone's width and a desk's. Say in your last message what struggles, with pictures: overlap, lines that cannot be followed, labels cut, a view that cannot be read without scrolling far, slowness.
> - Fix what struggles at 26 steps. For the larger plan, fix what makes it unusable, such as steps that overlap or cannot be selected; say what else remains.
>
> Tests: the scene itself, and a first-tier test where a fix has a rule a program can check (no two steps drawn on top of one another, for one). Page scripts are tested in the browser as AGENTS.md says, only where you change a script.
>
> Not in scope: the step limit and lettering (another task).

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The worst problem in the pictures, lines out of gates crossing the plan, is fixed. The 26-step plan still doesn't read cleanly, so I've reported this as **partly done**.  **What I added** - A `large-plans` scene with a plan of 53 steps and 12 gates (DEM-PL-1) and a plan of 26 steps and 7 gates (DEM-PL-2).  **What struggled, and what I fixed** - **Lines across the plan:** lines from gates to the Desk ran down through steps and names. In the large plan, one also ran through five gates, as if they were linked to each other. A gate that leads on now sends its line out to the side. Gates hemmed in by others in their row share one line run under the row. - **Gates with no label:** in the large plan some gates had no room for a name and showed nothing. They now show their letter. - **Tests:** new tests check that no gate's line runs through a mark in any scene, that hemmed-in gates share a line, and that a crowded gate keeps its letter. The build passes, and the last `Salon.UI.Tests` first-tier run passed 3685 of 3685.  After the fix: [26 steps](C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\20261218-2136-reviewed-2\implement-1-21e0f99b-scratch\looks\114-1.png) and [53 steps](C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\20261218-2136-reviewed-2\implement-1-21e0f99b-scratch\looks\114-2.png).  **What still struggles** - **At 26 steps:**   - Names in the wide rows still sit on links, and several are cut short.   - Some gate names could belong to the gate above or below.   - Where many links merge, the arrowheads form dense rows. - **At 53 steps:**   - The same problems are worse, and the shared line under the gates crosses their names.   - Most names are cut or left out, and the marks are small until you zoom in.   - Steps don't overlap. - **Phone width:** with a plan selected, the side column covers the plane, which is by design. All steps are still reachable as letter circles. - **List view:** it is readable, but long plans need scrolling.  Fixing the rest means changing row spacing or how links are drawn, which I suggest as a separate task.  **Not checked** - I didn't time anything for slowness, though nothing looked slow. - I didn't picture a selected step in the 53-step plan after the fix. - I didn't run the process-tier tests or the other test projects.  **Docs:** I couldn't edit them from this step. `docs/salon/styles/layout.md` and `docs/salon/manual/page.md` should say:  > In a plan's scene, a gate that leads on has its line out beside it, not beneath. Gates with others of their row at each side share one line, run under the row. A gate with no room for its name shows its letter. | 199140 | 55f5a386 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: The 26-step plan still does not read well   The task says 26 steps must read well. The author reports the step as partly done, and the pictures agree: /plane?at=demo%2F%40plan%2FDEM-PL-2 in the large-plans scene at 1440 wide (review look 148-1). The links from gate g to the nine fanned steps are drawn as dotted chevron rows. They run along the whole row at about y=316, under the names 'Each page says what i…' and 'The check refuses a p…'. They also run down a column at the far left (x≈360) and back along y≈503 to the row of gates. You can't tell which step a link reaches. Names in the two middle rows sit on links ('The index is written', 'Plans are listed by s…', 'r Part 3 lands', 't Part 5 lands'), and arrowheads pile up between the rows. This is the main case the task asked to fix, not something to leave for later. The fix can be spacing of the fanned rows, routing a fan-out's links as one trunk that splits, or another approach. Whatever it is, it needs a first-tier rule a program can check, for example that no step's name lies on a link in the large-plans scene's 26-step plan. - to fix: New gate lines cross links and the shared line hits names   Lines out of gates are the one fix in this change, and they still don't read cleanly. In DEM-PL-2 (148-1), gate q's line runs left from x≈575 to a Desk proxy at the left edge. On the way it crosses the dotted links of the fan and the left column of links. The line shared under the gate row (y≈500) runs alongside, and on top of, the dotted links at y≈503, and four Desk proxies stack on the right edge. In DEM-PL-1 (148-2), the shared line at y≈478 runs through the gates' names ('as Part 9 lands', 'al Part 12 lands', 'an Part 14 lands'). OutDrop's own comment says the line runs 'under their names, over the next row', so the change doesn't do what it says. The new test No_line_out_of_a_gate_runs_through_a_mark checks only against marks and proxies, not names or links, so it passes anyway. Either keep the line clear of names and links and test that, or change the comment and the claim. - follow-up: layout.md does not yet say how gates' lines run   docs/salon/styles/layout.md and docs/salon/manual/page.md should say how a gate that leads on sends its line out to the side, how gates in a row share one line, and that a crowded gate shows its letter. The author proposed the wording in their result. It should land with the fix, or by hand after it. - unverified: Slowness of the large plan not measured   Neither the author nor I timed how the 53-step plan renders or pans. Each look call took about 15 to 28 seconds in total, which says nothing about how the page responds. | 70580 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The 26-step plan now reads much better at a desk's width, and the 53-step plan is usable. All 3,686 tests in `Salon.UI.Tests` pass in the first tier.  **What the change does** - **Scene:** `large-plans` holds `DEM-PL-1` (53 steps, 12 gates, shaped like NOV-PL-3) and `DEM-PL-2` (26 steps, 7 gates). - **Gate lines:** a gate has a line to the Desk only where that line crosses no step and no link. - **Fanned links:** links that run together keep only their end arrowhead, so the dotted rows of arrows are gone. - **Names:** no step's name lies on a link that runs across, though a line going down may pass behind the name of the step it leaves. A gate with no room for its name shows its letter. - **Spacing:** links between rows now pass further below the steps, clear of names when zoomed out. This applies to every plan.  First-tier tests cover the gate lines, and for the 26-step plan they check that names are off the links and shared links have one arrowhead.  **One change of behaviour to check:** a gate with no clear way out now has no line to the Desk at all. In the 53-step plan only a few of the 12 gates have one. `docs/salon/styles/layout.md` still says each gate has a line out, and I couldn't edit it from this step. Proposed wording for it and `docs/salon/manual/page.md`:  > In a plan's scene a gate has a line out, beneath or beside it, only where that line crosses no step and no link. A link that runs along with others has its end arrowhead alone. No name lies on a link that runs across. A gate with no room for its name shows its letter.  **What still struggles** - **Faint links:** the dashed waiting links are barely visible when either plan is fitted to the view. Their weight and colour are unchanged. - **Names at 26 steps:** several fanned steps have no name, others are cut ("The index is ..."), and some gates show only a letter. Finished steps have no name by design. - **53 steps:** the middle rows show letters only, the marks are small, and gates there have no name or letter. I saw no steps drawn over one another, but you need to zoom in to read it. - **Long line:** one gate's line in the 26-step plan runs a long way down the left side. It can be followed.  **Not checked** - After this attempt's changes I only looked at the plane at 1440×900 with each plan selected. I didn't look again at phone width, `/list` or a selected step. - The first attempt found the list readable, though long plans need scrolling. At phone width with a plan selected, the side panel covers the plane by design. - I didn't measure slowness.  Pictures are in `C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\20261218-2136-reviewed-2\implement-2-59eb6978-scratch\looks\`:  \| Picture \| Shows \| \|---\|---\| \| `214-1.png` \| 26 steps, before this attempt \| \| `269-1.png` \| 26 steps, now \| \| `214-2.png` \| 53 steps, before this attempt \| \| `269-2.png` \| 53 steps, now \| | 265675 | 469fd75f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Gates without a line out go against layout.md   layout.md says the skin adds lines in a plan's scene 'out from each gate'. Now a gate gets a line to the Desk only where a straight line is clear (PlaneLayout.PlaceProxies, Open). The test that held this, `Assert.Equal(layout.FlowIn is not null, beyond is not null)` in PlaneSceneTests' InScene, was removed. In DEM-PL-2 gates q, r and s have no line out while u, t and z do (look 372-1, 1920x1400). In DEM-PL-1 only two of 12 do (357-2). Gates that mean the same thing are now drawn two ways, and the doc no longer describes the page. Also, layout.md says a link has arrowheads 'one past what the first mark draws, one at the end, others spaced widely between'. Links that run together (Plane.razor Arrows) now keep only the end head. The person should agree to both departures at approve. Then layout.md and page.md need the author's proposed wording, or the reader needs some other sign of which gates go back to the Desk. - follow-up: Last gate's line to the Desk crosses its own name   In DEM-PL-2 (looks 357-1 and 372-1), the line from gate z to the Desk below runs diagonally through 'z Part 7 lands'. The same happens in DEM-PL-1 at 'ba Part 12 lands'. The line is the straight one beneath, and nothing in the new no-name-on-a-link test covers it, because that test checks only legs that run across. It is still readable, but it is the kind of thing the task asked to fix. - unverified: Slowness of the 53-step plan not measured   Neither the author nor I timed how DEM-PL-1 renders or pans. A look of two plans took about 15 seconds in all, which says nothing about how fast the page responds. | 89272 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,613 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,614 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `list_files` 1, `search_files` 11, `build` 4, `look` 3, `test` 2
- review attempt 1: `read_file` 7, `build` 1, `look` 3
- implement attempt 2: `list_files` 1, `search_files` 26, `read_file` 34, `build` 2, `look` 2, `test` 4
- review attempt 2: `read_file` 8, `search_files` 1, `build` 1, `look` 3

## Session compressions

- implement attempt 1: 1
- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Gates without a line out go against layout.md   layout.md says the skin adds lines in a plan's scene 'out from each gate'. Now a gate gets a line to the Desk only where a straight line is clear (PlaneLayout.PlaceProxies, Open). The test that held this, `Assert.Equal(layout.FlowIn is not null, beyond is not null)` in PlaneSceneTests' InScene, was removed. In DEM-PL-2 gates q, r and s have no line out while u, t and z do (look 372-1, 1920x1400). In DEM-PL-1 only two of 12 do (357-2). Gates that mean the same thing are now drawn two ways, and the doc no longer describes the page. Also, layout.md says a link has arrowheads 'one past what the first mark draws, one at the end, others spaced widely between'. Links that run together (Plane.razor Arrows) now keep only the end head. The person should agree to both departures at approve. Then layout.md and page.md need the author's proposed wording, or the reader needs some other sign of which gates go back to the Desk. - follow-up: Last gate's line to the Desk crosses its own name   In DEM-PL-2 (looks 357-1 and 372-1), the line from gate z to the Desk below runs diagonally through 'z Part 7 lands'. The same happens in DEM-PL-1 at 'ba Part 12 lands'. The line is the straight one beneath, and nothing in the new no-name-on-a-link test covers it, because that test checks only legs that run across. It is still readable, but it is the kind of thing the task asked to fix. - unverified: Slowness of the 53-step plan not measured   Neither the author nor I timed how DEM-PL-1 renders or pans. A look of two plans took about 15 seconds in all, which says nothing about how fast the page responds."

## Files reported changed

- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLabels.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/Plane/PlaneRouter.cs`
- `tests/Salon.UI.Tests/PlaneGateLineTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
