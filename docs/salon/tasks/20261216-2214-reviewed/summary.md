---
task: 20261216-2214-reviewed
address: SAL-TK-489
workflow: reviewed
steps: SAL-PL-41a
stopped: reviewed
started: 2026-12-16T11:14:58Z
ended: 2026-12-16T11:41:37Z
branch: sal/tk-489
base: 92730db959d0c2c430a3a6dbd2abcd637781d811
tokens: 421360
by-model: claude-opus-5-5=71105, claude-sonnet-5-5=279150
budget: 0
---

# Task 20261216-2214-reviewed

## Task

> Goal of the plan: make current work recognisable at the opening scale in Plane and List. This step gives the work area (the skin: plane or list) more room on desktop. At 1280 × 720 today the sidebar takes about 255 px, the plane 410 px and the right-hand column 615 px.
>
> Wanted: at 1280 px wide, with the ordinary (not widened) inspector, the work area is at least half the window's width. The author's starting point is about 15% navigation, 53% work, 32% detail. Treat those shares as a starting point only: legible controls, an unobscured selection and room for long names decide the result. Widen and sidebar collapse keep working. A size change refits the view but does not lose a pan or zoom the person made on purpose.
>
> Where to look, under src/Salon.UI:
> - wwwroot/salon.css: `.side` is 17rem (3.4rem collapsed). `.column` is `clamp(22rem, 48vw, 50rem)`, and `.world.wide .column` is `min(76rem, 68vw)`. `.world-body`, `.world-skin` and the `max-width: 640px` rules lay out the page. `.machine*` rules are the machine popup, with a separate layout for 641–1359 px. `.skins` sits over the top right of the work area, and `.world-skin > .page-head` reserves 9rem for it.
> - Layout/Sidebar.razor (collapse), World/WorldFrame.razor (Widen), World/WorldColumn.razor (the column, its Widen and Close buttons, crumbs and toolbar).
> - wwwroot/plane.js: `onResize` today keeps the view's top-left corner and zoom, and only refits a box that could not be fitted while the element had no size. Plane.razor calls into it. This is where refitting on a size change belongs. Collapsing the sidebar and Widen also change the work area's size.
> - At 641 px the present minimums (17rem sidebar plus 22rem column) leave almost nothing for the work area, so check that width in particular.
>
> Check 641, 1024, 1280 and 1920 px, each with long repository names, the decision controls in the column and the machine popup, and with Widen on and off and the sidebar open and collapsed. Also inspect 390 × 844 so the narrow layout is not broken.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Use Salon.Mock scenes and add any state that is missing. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls with pointer and keyboard. Run the relevant first-tier tests. Test a changed browser script through the existing browser suite (tests/Salon.Engine.Tests/Scripts; PlaneStartTests.cs and PlaneFixturePage.cs cover the plane script).
>
> Documents: update docs/salon/manual/page.md where behaviour changes, and record the design decision in section 3 of docs/salon/design.md.
>
> Done when: the width target is met at 1280 px, the behaviour above holds at each checked width, and your account gives the measured widths (sidebar, work area, column) at 641, 1024, 1280 and 1920 px and any trade-offs. The account also gives, for each check, the scene, steps and result, and names any view you did not look at.
>
> The step's line, as the user approved it: **Wider desktop workspace.** In Layout/, World/ and wwwroot/salon.css give the work area at least half the width at 1280 pixels with the ordinary inspector. Keep Widen and sidebar collapse. Refit on size changes without losing a deliberate pan or zoom. Check 641, 1024, 1280 and 1920 pixels, long repository names, decision controls and the machine popup. Record the measured widths and any trade-offs.
>
> This is step SAL-PL-41a of the plan in docs/salon/plans/SAL-PL-41-plane-and-list.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-41a is built and ticked. At 1280 px the plane or list now gets 678 px, or 53% of the window (it was about 412 px).  **What changed** - The sidebar and right-hand column now follow the window's width. - Long repository names, narrow list rows and a task's facts line wrap instead of being cut off. - The plane refits when its size changes, including on Widen and sidebar collapse. Once you have panned or zoomed, it keeps your zoom and middle point instead. - I added a `long-names` mock scene and three browser tests, and updated `page.md` and section 3 of `design.md`.  The full first-tier run passed. The plane browser tests (98) passed after the script change, and the bar, tooltip and plane-view browser tests (80) passed after the last edits. No packages or references were added.  **Measured widths (px)**, ordinary inspector, sidebar open:  \| Window \| Sidebar \| Work area \| Column \| Work area with Widen on \| \|---\|---\|---\|---\|---\| \| 641 \| 165 \| 222 \| 254 \| 136 \| \| 1024 \| 165 \| 531 \| 328 \| 164 \| \| 1280 \| 192 \| 678 \| 410 \| 219 \| \| 1920 \| 255 \| 1052 \| 613 \| 526 \|  A collapsed sidebar is 51 px. Collapsed, the work area was 819 px at 1280. With Widen on as well, it was 155 px at 641 and 730 px at 1920.  **Trade-offs** - At 641 px the work area is still under half (35%), and Widen leaves little of it below 1920 px. - The column is narrower than before (410 px instead of about 615 at 1280). - In the narrowest sidebar, long names break mid-word.  **Checks**, all on the `long-names` scene. "Gate" means opening the waiting task, so that Approve, Send back and Decline show in the column.  \| Window \| Page \| Steps \| Result \| \|---\|---\|---\|---\| \| 641 × 720 \| plane, list \| gate, machine popup, Widen, hide sidebar \| Readable and controls reachable; tight when widened \| \| 1024 × 720 \| list \| gate, machine popup, Widen \| Fine \| \| 1024 × 720 \| plane \| gate, Widen \| Fine; plane refitted \| \| 1280 × 720 \| plane \| gate, Widen, hide sidebar, machine popup, keyboard \| Fine; plane refitted \| \| 1280 × 720 \| list, plus dark plane and list \| opening view \| Fine \| \| 1920 × 900 \| plane, list \| gate, Widen; plane also hide sidebar and machine popup \| Fine \| \| 390 × 844 \| plane, list, dark plane \| opening view, gate (dark plane), machine popup (plane) \| Layout as before; the plane is only a narrow strip \|  **Not checked** - I did not see 390 px list in dark, or every combination of width, state and page. - I walked the keyboard only at 1280: Enter on Widen/Narrow and Tab to the sidebar button. - Keeping your pan or zoom across a resize is covered by browser tests; I did not check it by eye.  **Follow-up:** at 390 px the plane beside the column is barely usable, and the "Plane" button wraps. I left the column width there unchanged. | 279150 | 3b6d6db4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Width target met at 1280 × 720   Checked on the long-names scene at 1280 × 720. The sidebar is about 192 px (clamp(11rem, 15vw, 17rem)), the column 410 px (32vw) and the skin about 678 px, which is 53%. That matches the author's table. At 641 px, opening the gate task (Approve, Send back, Archive, Decline) leaves every control reachable. Hide sidebar gives its width to the plane, and the plane refits. Widen leaves the View switch clear of the column (the 100% - 9rem cap). At 390 × 844 in dark, the list wraps long names and the layout is unchanged. - note: Plane refit logic and its tests hold   In plane.js, `fitted` is cleared by a wheel, a drag and a press that stops a glide, and is restored from sessionStorage at start. PlaneViewTests and PlaneStartTests pass when run with every tier (30 tests). The three new tests would fail on the old onResize, which kept the top-left corner, so they test real behaviour. One small effect: when a resize lands mid-glide while the view is fitted, as when a selection opens a closed column, `halt()` cuts the glide and the view jumps to the target. It ends in the right place. A stored fitted box is not checked with Number.isFinite the way `kept` is, but `set` ignores non-finite values. - follow-up: Narrow button shows no icon   When the column is widened, the Narrow button at WorldColumn.razor:35 draws an empty square at 641 and at 1280. It asks for the icon `chevrons-right`, which seems not to be drawn. This change did not touch that file and the fault looks older than it, but the person will meet it when using Widen. - unverified: Not every width × state looked at   I looked at 1280 (plane and list, Widen on), 641 (gate controls, Widen on, machine popup, hidden sidebar) and 390 dark (list). I did not look at 1024 or 1920 myself, and I did not walk the keyboard. For those I rely on the author's account. | 142210 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,963 tests passed

## Tool calls

- implement attempt 1: `read_file` 54, `search_files` 35, `list_files` 2, `build` 4, `look` 13, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 3, `build` 1, `look` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Width target met at 1280 × 720   Checked on the long-names scene at 1280 × 720. The sidebar is about 192 px (clamp(11rem, 15vw, 17rem)), the column 410 px (32vw) and the skin about 678 px, which is 53%. That matches the author's table. At 641 px, opening the gate task (Approve, Send back, Archive, Decline) leaves every control reachable. Hide sidebar gives its width to the plane, and the plane refits. Widen leaves the View switch clear of the column (the 100% - 9rem cap). At 390 × 844 in dark, the list wraps long names and the layout is unchanged. - note: Plane refit logic and its tests hold   In plane.js, `fitted` is cleared by a wheel, a drag and a press that stops a glide, and is restored from sessionStorage at start. PlaneViewTests and PlaneStartTests pass when run with every tier (30 tests). The three new tests would fail on the old onResize, which kept the top-left corner, so they test real behaviour. One small effect: when a resize lands mid-glide while the view is fitted, as when a selection opens a closed column, `halt()` cuts the glide and the view jumps to the target. It ends in the right place. A stored fitted box is not checked with Number.isFinite the way `kept` is, but `set` ignores non-finite values. - follow-up: Narrow button shows no icon   When the column is widened, the Narrow button at WorldColumn.razor:35 draws an empty square at 641 and at 1280. It asks for the icon `chevrons-right`, which seems not to be drawn. This change did not touch that file and the fault looks older than it, but the person will meet it when using Widen. - unverified: Not every width × state looked at   I looked at 1280 (plane and list, Widen on), 641 (gate controls, Widen on, machine popup, hidden sidebar) and 390 dark (list). I did not look at 1024 or 1920 myself, and I did not walk the keyboard. For those I rely on the author's account."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/wwwroot/plane.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs`
