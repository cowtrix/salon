# More room for active work in Plane and List

## Goal

Make the current work recognisable at the opening scale. Keep the selection in sight when switching views.

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md

## What is there already

At 1280 × 720 the sidebar took 255 pixels, the plane 410 and the column 615. The only active plan had no visible title. Switching to List kept the selection but showed the earliest finished plans. Salon.UI/wwwroot/salon.css sets the column width. World/Outline.razor draws nested rows from WorldSession.

In `Plane/PlaneChevrons.cs`, `Along` places intermediate chevrons in the middle of equal sections and adds a final tip. Increasing spacing alone can leave a chevron halfway along the connector.

## Decided

The person, 2026-12-16: “We especially want to avoid "agent writing", a distinctive style of UX that agentic development can produce that sounds unhuman, overcomplicated, and difficult to parse.”

The person, 2026-12-16: “Within this work, can we also slightly increase the distance between connector chevrons in the plane view.” For two tasks in sequence, “it would be better to just have the two chevrons at the start and end in that case.”

## The author's choices

Try 15%, 53% and 32% for navigation, work and detail at the observed desktop size. Treat those shares as a starting point. Legible controls, an unobscured selection and room for long names decide the result. Keep all geometry inside Plane/.

The first step waits for SAL-PL-40e because both plans touch the page stylesheet or manual. Each step updates the page manual where behaviour changes. Record what the page does in `manual/page.md` and where things appear in `styles/layout.md`.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Each page step builds before using `look`. Use Salon.Mock scenes and add missing states. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls with pointer and keyboard. In each account give the scene, steps, result and any view not looked at. Run relevant first-tier tests. Test changed browser scripts through the existing browser suite.

## Open

None.

## Steps

- [x] [[a]] {after SAL-PL-40e; by SAL-TK-489} **Wider desktop workspace.** In Layout/, World/ and wwwroot/salon.css give the work area at least half the width at 1280 pixels with the ordinary inspector. Keep Widen and sidebar collapse. Refit on size changes without losing a deliberate pan or zoom. Check 641, 1024, 1280 and 1920 pixels, long repository names, decision controls and the machine popup. Record the measured widths and any trade-offs.
- [x] [[b]] {after a; by SAL-TK-492} **Label active marks first.** In Salon.UI/Plane/ reserve label space for waiting, selected and running or checking marks before finished work. Show the sole active plan’s short title at fit scale among twenty finished tasks. Avoid collisions with marks, labels and controls. Keep full names available by focus and hover. Test crowded placement and inspect a plan with external links at two zoom levels. Preserve selection as the way to enter a scene.
- [x] [[c]] {after b; by SAL-TK-495; large} **Current work first in List.** In World/Outline.razor and WorldSession group sibling plans by attention, active work and history. Fold finished plans with a count. Preserve individual outcomes, pending signs, task groups and workflow order. Use the group heading for shared labels. Let titles wrap before clipping distinguishing words. Keep keyboard traversal in visible order. Test a state change while a row has focus and an all-finished repository.
- [x] [[d]] {after c; by SAL-TK-499} **Reveal the selected list row.** In World/ and the existing list navigation code, open the selected row’s ancestors and history group on entry from Plane or a deep link. Scroll the selected row into view once. Respect later scrolling and folding across feed changes. Walk a nested finished selection, switch skins twice and check Back, focus, recipient and URL. Test that a refresh cannot pull the reader back to the selection.
- [x] [[f]] {after d; by SAL-TK-501; small} **Space plane chevrons further apart.** In `Plane/PlaneChevrons.cs`, slightly increase the spacing along connectors. On a standard link between consecutive tasks A → B, show exactly two chevrons pointing towards B. Place one just clear of A and one at the end by B. Keep the space between them clear. Retain evenly spaced direction cues on longer links and skip sharp bends. Preserve a single tip on very short links and spokes. In `tests/Salon.UI.Tests/PlaneChevronTests.cs`, verify both positions on a connector from the actual two-task layout. Check the visible gaps on longer paths independently of the spacing constant. Compare the two-task scene and curved and routed links at fit scale and zoomed in. Update the link description in `docs/salon/manual/page.md`.
- [x] [[e]] {after f; gate} **Desktop plane and list.** Review workspace widths, mark readability, chevron spacing and the walk from a selected plan into List and back.
  - Read: account of SAL-PL-41a
  - Read: account of SAL-PL-41b
  - Read: account of SAL-PL-41c
  - Read: account of SAL-PL-41d
  - Read: account of SAL-PL-41f
