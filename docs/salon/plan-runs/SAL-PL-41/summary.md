---
plan: SAL-PL-41
outcome: finished
approved: 2026-12-16T04:03:37Z
ended: 2026-12-16T22:57:18Z
branch: sal/pl-41
into: main
base: a0160976a6e46bbab920f707d06ec1d70e23dd00
tokens: 2440164
budget: 2819703
---

# Plan SAL-PL-41

Finished: its last gate, e, landed in main.

## Steps

- **a** **Wider desktop workspace.** In Layout/, World/ and wwwroot/salon.css give the work area at least half the width at 1280 pixels with the ordinary inspector. Keep Widen and sidebar collapse. Refit on size changes without losing a deliberate pan or zoom. Check 641, 1024, 1280 and 1920 pixels, long repository names, decision controls and the machine popup. Record the measured widths and any trade-offs.
  Size: unmarked. SAL-TK-489 (421,360 weighted tokens): merged.
- **b** **Label active marks first.** In Salon.UI/Plane/ reserve label space for waiting, selected and running or checking marks before finished work. Show the sole active plan’s short title at fit scale among twenty finished tasks. Avoid collisions with marks, labels and controls. Keep full names available by focus and hover. Test crowded placement and inspect a plan with external links at two zoom levels. Preserve selection as the way to enter a scene.
  Size: unmarked. SAL-TK-492 (562,721 weighted tokens): merged.
- **c** **Current work first in List.** In World/Outline.razor and WorldSession group sibling plans by attention, active work and history. Fold finished plans with a count. Preserve individual outcomes, pending signs, task groups and workflow order. Use the group heading for shared labels. Let titles wrap before clipping distinguishing words. Keep keyboard traversal in visible order. Test a state change while a row has focus and an all-finished repository.
  Size: large. SAL-TK-495 (413,304 weighted tokens): merged.
- **d** **Reveal the selected list row.** In World/ and the existing list navigation code, open the selected row’s ancestors and history group on entry from Plane or a deep link. Scroll the selected row into view once. Respect later scrolling and folding across feed changes. Walk a nested finished selection, switch skins twice and check Back, focus, recipient and URL. Test that a refresh cannot pull the reader back to the selection.
  Size: unmarked. SAL-TK-499 (586,720 weighted tokens): merged.
- **f** **Space plane chevrons further apart.** In `Plane/PlaneChevrons.cs`, slightly increase the spacing along connectors. On a standard link between consecutive tasks A → B, show exactly two chevrons pointing towards B. Place one just clear of A and one at the end by B. Keep the space between them clear. Retain evenly spaced direction cues on longer links and skip sharp bends. Preserve a single tip on very short links and spokes. In `tests/Salon.UI.Tests/PlaneChevronTests.cs`, verify both positions on a connector from the actual two-task layout. Check the visible gaps on longer paths independently of the spacing constant. Compare the two-task scene and curved and routed links at fit scale and zoomed in. Update the link description in `docs/salon/manual/page.md`.
  Size: small. SAL-TK-501 (271,803 weighted tokens): merged.
- **e** **Desktop plane and list.** Review workspace widths, mark readability, chevron spacing and the walk from a selected plan into List and back.
  Landed 2026-12-16T22:57:18Z.

## Landings

- 2026-12-16T22:57:11Z gate e: approved by cowtrix.
- 2026-12-16T22:57:18Z gate e: landed.

## Carried after taking in

- 2026-12-16T11:12:39Z checks at 92730db959d0. No check was run there. Carried: 'build' passed at 697f3dfbdd01 (4 paths changed since); 'test' passed at 697f3dfbdd01 (4 paths changed since).
- 2026-12-16T12:55:43Z checks at 722879ffcd5e. No check was run there. Carried: 'build' passed at 062202330780 (1 path changed since); 'test' passed at 062202330780 (1 path changed since).
- 2026-12-16T12:57:49Z checks at d9539b42382a. No check was run there. Carried: 'build' passed at 062202330780 (2 paths changed since); 'test' passed at 062202330780 (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

2,440,164 of 2,819,703 weighted tokens used: 2,255,908 by its tasks, 184,256 by its owner's turns.
- Approved with 2,819,703 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-489: waited 1, review finding 1.
- SAL-TK-492: refused 2, waited 1, review finding 1.
- SAL-TK-495: refused 1, waited 1, review finding 1.
- SAL-TK-499: refused 1, nothing new 1, review finding 1.
- SAL-TK-501: review finding 1.
