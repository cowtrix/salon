---
task: 20261216-2358-reviewed
address: SAL-TK-495
workflow: reviewed
steps: SAL-PL-41c
stopped: reviewed
started: 2026-12-16T12:58:26Z
ended: 2026-12-16T13:54:04Z
branch: sal/tk-495
base: d9539b42382a2f39e51b590542c4a9dddab1c7d7
tokens: 413304
by-model: claude-opus-5-5=70652, claude-sonnet-5-5=272000
budget: 0
---

# Task 20261216-2358-reviewed

## Task

> Goal of the plan: make current work recognisable at the opening scale. This step is the List view. Observed: switching to List showed the earliest finished plans first.
>
> Wanted:
> - Sibling plans are grouped in this order: those that need attention, active work, history.
> - Finished plans are folded, with a count.
> - Kept as now: each plan's own outcome, pending signs, task groups and workflow order.
> - A label shared by a whole group is said once, in the group heading, not repeated on each row.
> - Titles wrap before any words that tell them apart are clipped.
> - Keyboard traversal follows the visible order.
> - Tests cover a state change while a row has focus, and a repository whose plans are all finished.
>
> Where to look, under src/Salon.UI:
> - World/Outline.razor draws the nested rows. Its `Group` gives headings to tasks only ("Waiting on you", "Stalled", "Running", "Finished"), and a row drops its state badge where it equals the heading. Plans are inside the repository's Desk.
> - WorldSession.cs: `Children` and `Rank` give the order, `Siblings` and `Move` drive the arrow keys, `IsOpened` says what is shown. Other views use this session too (Plane.razor handles keys through it), so check that a List grouping or fold does not strand focus or change movement on the plane.
> - wwwroot/salon.css: `.outline .row .what` is one line with an ellipsis; `.group-name` styles headings. The previous steps changed the widths of the sidebar, work area and column (design.md section 3, SAL-PL-41a), so check the narrower list.
>
> A later step (SAL-PL-41d) opens the selected row's ancestors and the history group on entry from the plane or a deep link, and scrolls to it. Do not build that here, but keep the fold state where that step can open it.
>
> Heading and count words are plain and short. The person wants no unnatural, overcomplicated phrasing.
>
> Check: tests in tests/Salon.UI.Tests (OutlineTests.cs, WorldSessionTests.cs). Use Salon.Mock scenes (src/Salon.Mock/Scenes.cs) and add missing states, including plans in all three groups, long titles and all finished.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls, including the history fold, with pointer and keyboard. Run the relevant first-tier tests.
>
> Documents: update docs/salon/manual/page.md where behaviour changes, and record the design decision in section 3 of docs/salon/design.md.
>
> Your account gives, for each check, the scene, steps and result, and names any view you did not look at.
>
> The step's line, as the user approved it: **Current work first in List.** In World/Outline.razor and WorldSession group sibling plans by attention, active work and history. Fold finished plans with a count. Preserve individual outcomes, pending signs, task groups and workflow order. Use the group heading for shared labels. Let titles wrap before clipping distinguishing words. Keep keyboard traversal in visible order. Test a state change while a row has focus and an all-finished repository.
>
> This is step SAL-PL-41c of the plan in docs/salon/plans/SAL-PL-41-plane-and-list.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The List view now puts current work first: plans that need attention, then active work, then history. Finished plans are folded behind a heading with their count. All 3350 UI tests passed; only the manual and design document changed after that run.  **What changed** - **Headings:** they read "Needs attention", "Running" (or "Active") and "Finished" (or "Declined"). A state named in the heading isn't repeated on each row. - **Opening history:** click the heading, or reach it with the arrows and press Enter or Space. Folding it leaves the cursor on the heading. - **Focus:** if a focused plan finishes, the history opens so its row stays in view. A repository whose plans are all finished now opens its Desk and shows the count. - **Titles:** they wrap instead of being clipped. In a wide list, a step's line is cut after two lines. - **Plane:** its order and keys are unchanged. - **Also:** I added the `plan-groups` and `finished-plans` mock scenes, updated the manual and section 3 of the design document, and ticked plan step c.  **Checks**  \| Scene \| Steps \| Result \| \|---\|---\|---\| \| `plan-groups`, light, 1280×720 \| Clicked the history heading, pressed Down \| The three groups were in order, long titles wrapped, and focus was on the first finished plan \| \| `plan-groups`, dark, 390×844 \| Opened the List \| Titles wrapped. The history was below the screen, and the browser tool couldn't click it there \| \| `plan-groups`, dark, 390×1500 \| Clicked the history heading, pressed Down \| The fold opened and focus was on the first finished plan \| \| `finished-plans`, light, 1280×720 \| Opened the List with the Desk selected \| "Finished (3)" showed, folded \| \| Tests \| Keys through the fold, a focused plan finishing, all plans finished \| Passed \|  **Not looked at in the browser** - `plan-groups` in dark at 1280×720 or light at 390×844. - `finished-plans` at 390 wide. - Enter and Space on the history heading; only the tests cover them. - The older plan scenes.  **Worth knowing** - A plan can sit under "Needs attention" while its row says only "Running". In `plan-groups`, the waiting step is inside the plan, and I left the plan's signs as they were. - A finished plan still waiting on you goes under "Needs attention". A plan stopped by a failed check, with nothing waiting on you, stays with active work. - The next step (SAL-PL-41d) still has to open a selection's ancestors and the history on entry, and scroll to it. | 272000 | 9036fb7c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Looked at: grouping, fold and keys in both scenes   I built the project and looked at the pages myself. (1) `plan-groups`, dark, 1280×720, /list: the groups are "Needs attention" (DEM-PL-5), "Running" (DEM-PL-3, DEM-PL-4) and "Finished (2)", folded. Long titles wrap with nothing cut off. I clicked the fold: it opened, and DEM-PL-1 and DEM-PL-2 appeared in the order the code gives them. DEM-PL-1 has no 'finished' badge, and DEM-PL-2 keeps its 'Declined' badge. Pressing ArrowDown twice from the heading reached DEM-PL-2. (2) `finished-plans`, light, 390×844, /list?at=demo%2F%40desk: the Desk is open and shows "Finished (3)", folded. (3) `finished-plans`, dark, 390×844: clicking the fold opened it and Enter folded it again, with focus kept on the heading. Space opened it, and ArrowDown twice reached DEM-PL-2. Titles wrap at 390. Not looked at: `plan-groups` light at 1280 and light at 390, and the plane, which has no change to how it draws or moves. Its key path (`Press`/`Move`) is unchanged apart from `Tell`, which only adds to the list's fold set. - note: Code matches the step   `WorldSession.GroupOf` and `Listed` order sibling plans by attention, active and history. `OrderBy` is stable, so the earlier order is kept within each group. A Desk holds only plans (WorldView.cs:312), so no task heading can merge with a plan heading and hide the fold. `PressListed`/`MoveListed`/`Rows` follow the rows as shown, heading included. The plane still uses `Press`/`Move`/`Siblings`, unchanged. `Tell` reopens the history when the focus is inside a finished plan, which keeps a focused row in view when its plan finishes. The fold state is the `_history` set, which SAL-PL-41d can open. The tests on the fold, the keys, the all-finished repository and a plan finishing under focus would each fail without the change. The manual and section 3 of design.md say what changed, and ticking step c of the plan is warranted. - follow-up: Plan under Needs attention may show no reason   A plan whose step is at a gate is grouped under "Needs attention" by `NeedsAttention`, which looks inside it. Its row still shows only its own state, such as 'Running', because the plan node has no WaitsOnHuman, WaitsInside or AsksYou set. This is DEM-PL-5 in `plan-groups`. The heading gives the reason for the group, but a row cannot say which of its steps waits until it is opened. The author flagged this too. A later step could add a sign to the plan's row, such as 'at a gate'. | 141304 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,037 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 39, `list_files` 1, `build` 5, `test` 2, `look` 7, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 14, `search_files` 4, `build` 1, `look` 3

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 39 min in all to start or for the machine's resources
- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- review finding: review attempt 1: passed with findings: "- note: Looked at: grouping, fold and keys in both scenes   I built the project and looked at the pages myself. (1) `plan-groups`, dark, 1280×720, /list: the groups are "Needs attention" (DEM-PL-5), "Running" (DEM-PL-3, DEM-PL-4) and "Finished (2)", folded. Long titles wrap with nothing cut off. I clicked the fold: it opened, and DEM-PL-1 and DEM-PL-2 appeared in the order the code gives them. DEM-PL-1 has no 'finished' badge, and DEM-PL-2 keeps its 'Declined' badge. Pressing ArrowDown twice from the heading reached DEM-PL-2. (2) `finished-plans`, light, 390×844, /list?at=demo%2F%40desk: the Desk is open and shows "Finished (3)", folded. (3) `finished-plans`, dark, 390×844: clicking the fold opened it and Enter folded it again, with focus kept on the heading. Space opened it, and ArrowDown twice reached DEM-PL-2. Titles wrap at 390. Not looked at: `plan-groups` light at 1280 and light at 390, and the plane, which has no change to how it draws or moves. Its key path (`Press`/`Move`) is unchanged apart from `Tell`, which only adds to the list's fold set. - note: Code matches the step   `WorldSession.GroupOf` and `Listed` order sibling plans by attention, active and history. `OrderBy` is stable, so the earlier order is kept within each group. A Desk holds only plans (WorldView.cs:312), so no task heading can merge with a plan heading and hide the fold. `PressListed`/`MoveListed`/`Rows` follow the rows as shown, heading included. The plane still uses `Press`/`Move`/`Siblings`, unchanged. `Tell` reopens the history when the focus is inside a finished plan, which keeps a focused row in view when its plan finishes. The fold state is the `_history` set, which SAL-PL-41d can open. The tests on the fold, the keys, the all-finished repository and a plan finishing under focus would each fail without the change. The manual and section 3 of design.md say what changed, and ticking step c of the plan is warranted. - follow-up: Plan under Needs attention may show no reason   A plan whose step is at a gate is grouped under "Needs attention" by `NeedsAttention`, which looks inside it. Its row still shows only its own state, such as 'Running', because the plan node has no WaitsOnHuman, WaitsInside or AsksYou set. This is DEM-PL-5 in `plan-groups`. The heading gives the reason for the group, but a row cannot say which of its steps waits until it is opened. The author flagged this too. A later step could add a sign to the plan's row, such as 'at a gate'."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/OutlineTests.cs`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
