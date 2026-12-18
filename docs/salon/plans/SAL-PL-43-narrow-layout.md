# One view at a time on narrow screens

## Goal

Keep the plane or list usable on a phone. A person can open details, act and return to the same place.

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md

## What is there already

At 390 × 844, navigation filled most of the upper half. Collapsing left a vertical strip of icons above the content. The Desk left about 60 pixels for the plane. Usage scrolled sideways. Layout/MainLayout.razor hosts the header and sidebar. WorldSession shares selection between skins.

## Decided

The person, 2026-12-16: “We especially want to avoid "agent writing", a distinctive style of UX that agentic development can produce that sounds unhuman, overcomplicated, and difficult to parse.”

## The author's choices

Use the existing 640 pixel breakpoint. Keep navigation, inspector and command bar in the current session. A default Desk selection should not cover the opening plane. An explicit detail link should open the requested detail. Record the narrow layout rule in the manual and `styles/layout.md`.

The first step waits for SAL-PL-42c because both plans touch the page stylesheet or manual. Each step updates the page manual where behaviour changes. Record what the page does in `manual/page.md` and where things appear in `styles/layout.md`.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Each page step builds before using `look`. Use Salon.Mock scenes and add missing states. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls with pointer and keyboard. In each account give the scene, steps, result and any view not looked at. Run relevant first-tier tests. Test changed browser scripts through the existing browser suite.

## Open

None.

## Steps

- [x] [[a]] {after SAL-PL-42c; by SAL-TK-508} **Navigation drawer and recipient.** In Layout/ and wwwroot/salon.css replace stacked narrow navigation with a labelled drawer. Keep the recipient identifiable before sending. Preserve access to commands, the machine popup, repository actions and all routes. Support Escape, outside press, keyboard focus within the drawer and return to the opener on dismissal. Avoid simultaneous overlays. Test opening a route and resizing with navigation open. Preserve the desktop collapse preference.
- [x] [[b]] {after a; by SAL-TK-509; large} **Full-width detail and return.** In World/, WorldSession.cs and wwwroot/salon.css give the active skin the available width until explicit selection. Open detail with a visible Back action. Honour direct links and browser history. Return to the same selection, focus, scroll and plane position. Keep geometry in Plane/. Preserve Desk and owner chat, drafts and pending actions. Test nested selections, direct entry without local history, a pending decision and returning while the feed changes. Walk Back from chat and from a dialog before leaving detail.
- [x] [[c]] {after b; by SAL-TK-510} **Tables and controls fit the screen.** In Pages/, Components/, World/ and wwwroot/salon.css reflow Usage, Friction, list rows and decision controls. Keep identifying values, units and actions together. Allow local scrolling for genuinely wide data. Prevent page-wide sideways scrolling. Inspect at 320, 390, 640 and 641 pixels with long names, large totals and a gate. Walk a rotation with an unsent message and verify focus and text survive. Record any inaccessible action as a blocker.
- [x] [[d]] {after c; gate} **Narrow navigation and details.** Review the phone walks, the breakpoint on both sides and desktop behaviour after resizing.
  - Read: account of SAL-PL-43a
  - Read: account of SAL-PL-43b
  - Read: account of SAL-PL-43c
