---
plan: SAL-PL-43
outcome: finished
approved: 2026-12-16T04:03:45Z
ended: 2026-12-17T02:17:04Z
branch: sal/pl-43
into: main
base: a0160976a6e46bbab920f707d06ec1d70e23dd00
tokens: 1766750
budget: 1969939
---

# Plan SAL-PL-43

Finished: its last gate, d, landed in main.

## Steps

- **a** **Navigation drawer and recipient.** In Layout/ and wwwroot/salon.css replace stacked narrow navigation with a labelled drawer. Keep the recipient identifiable before sending. Preserve access to commands, the machine popup, repository actions and all routes. Support Escape, outside press, keyboard focus within the drawer and return to the opener on dismissal. Avoid simultaneous overlays. Test opening a route and resizing with navigation open. Preserve the desktop collapse preference.
  Size: unmarked. SAL-TK-508 (588,733 weighted tokens): merged.
- **b** **Full-width detail and return.** In World/, WorldSession.cs and wwwroot/salon.css give the active skin the available width until explicit selection. Open detail with a visible Back action. Honour direct links and browser history. Return to the same selection, focus, scroll and plane position. Keep geometry in Plane/. Preserve Desk and owner chat, drafts and pending actions. Test nested selections, direct entry without local history, a pending decision and returning while the feed changes. Walk Back from chat and from a dialog before leaving detail.
  Size: large. SAL-TK-509 (686,026 weighted tokens): merged.
- **c** **Tables and controls fit the screen.** In Pages/, Components/, World/ and wwwroot/salon.css reflow Usage, Friction, list rows and decision controls. Keep identifying values, units and actions together. Allow local scrolling for genuinely wide data. Prevent page-wide sideways scrolling. Inspect at 320, 390, 640 and 641 pixels with long names, large totals and a gate. Walk a rotation with an unsent message and verify focus and text survive. Record any inaccessible action as a blocker.
  Size: unmarked. SAL-TK-510 (375,657 weighted tokens): merged.
- **d** **Narrow navigation and details.** Review the phone walks, the breakpoint on both sides and desktop behaviour after resizing.
  Landed 2026-12-17T02:17:04Z.

## Landings

- 2026-12-17T02:16:59Z gate d: approved by cowtrix.
- 2026-12-17T02:17:04Z gate d: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

1,766,750 of 1,969,939 weighted tokens used: 1,650,416 by its tasks, 116,334 by its owner's turns.
- Approved with 1,969,939 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-508: refused 1, nothing new 1, review finding 1.
- SAL-TK-509: refused 3, nothing new 1, waited 1, review finding 1.
- SAL-TK-510: refused 2, review finding 1.
