---
plan: SAL-PL-35
outcome: finished
approved: 2026-12-15T07:13:40Z
ended: 2026-12-15T09:23:00Z
branch: sal/pl-35
into: main
base: ac1a8b8fa27200cc03e197b38b22228e40fc144f
tokens: 1021721
budget: 3450134
---

# Plan SAL-PL-35

Finished: its last gate, d, landed in main.

## Steps

- **a** **Plane links: chevrons and curves.** In `Plane.razor`, `PlaneLayout.cs`, `wwwroot/plane.js` and `wwwroot/salon.css`, the repository scene draws no link whose state is `LinkState.Done`, and the plan scene draws one dimmed. Each link, in either scene, carries small arrowheads repeated along its path at an even spacing, so that the direction shows where the end marker is behind the target; the chevrons do not move, and a dimmed link keeps them. An external link of the plan scene, now a straight line, is drawn as a bezier that bends away from the marks it would pass, by one function in `plane.js` or `PlaneLayout.cs`; a link between two neighbours stays straight enough to read. A selected link and the links of `layout.Shared` still take presses. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md`. Mock scenes in `src/Salon.Mock/Scenes.cs` show a repository scene with a complete link and a plan scene with external links, looked at with `look` in light, dark and below 640px. Tests catch a complete link drawn in the repository scene, a link drawn without its chevrons, and a curve that ends away from its source or target.
  Size: large. SAL-TK-428 (396,607 weighted tokens): merged.
- **b** **Double-ring mark for persistent agents.** A component under `src/Salon.UI/Plane` defines the mark of a persistent agent: a circle with a second concentric ring and no glyph. `PlaneOwner.razor`, the Desk's node in `PlaneMark.razor` and `PlaneIcons.cs`, `PlaneKey.razor` and the header of `World/ConversationView.razor` all draw it. The glyph `PlaneIcons.Owner` and the Desk's desk-shaped glyph in `PlaneIcons.Kind` are removed. A task's agents keep a single ring. The state signs (running, waiting on you) stay where they are. The step updates `wwwroot/salon.css` and `docs/salon/manual/page.md`, wherever the manual describes the owner's or the Desk's mark. Looked at with `look` in the `plans` scene, in light, dark and below 640px. Tests catch a persistent agent drawn with the single ring, and a task's agent drawn with the double.
  Size: small. SAL-TK-429 (245,356 weighted tokens): merged.
- **c** **Owner and Desk open their conversation.** Pressing the owner widget in a plan's scene, or the Desk's mark in a repository scene, selects what `WorldSession.cs` names as its conversation, and `WorldColumn.razor` draws the conversation with that agent open to write in, where `MayBeTalkedTo` holds. Where the agent cannot be talked to, the press selects as today. The command bar's target follows the selection (`Session.TalkAsked`, `CommandBar.razor`). Files: `PlaneOwner.razor`, `Plane.razor`, `WorldSession.cs`, `WorldColumn.razor`. The step updates `docs/salon/manual/page.md`. Tests catch a press of the owner that leaves the column on the plan's detail, a press of the Desk that leaves it on the repository's detail, and a press of an agent that cannot be talked to that opens a box to write in.
  Size: small. SAL-TK-431 (246,322 weighted tokens): merged.
- **d** **Plane links, mark and selection landed.** The person looks at the chevron links, the curved external links, the double-ring mark and the owner and Desk opening their conversation on live work, to say whether each reads well before plan C changes the left bar and the inspector.
  Landed 2026-12-15T09:23:00Z.

## Mends

- SAL-TK-432: merged.

## Landings

- 2026-12-15T09:05:12Z gate d: approved by cowtrix.
- 2026-12-15T09:22:56Z gate d: approved by cowtrix.
- 2026-12-15T09:23:00Z gate d: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

1,021,721 of 3,450,134 weighted tokens used: 991,501 by its tasks, 30,220 by its owner's turns.
- Approved with 3,450,134 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Mock/Scenes.cs, src/Salon.UI/World/WorldColumn.razor.

By task, as each task's log shows it:

- SAL-TK-428: refused 1, nothing new 1, review finding 1.
- SAL-TK-429: review finding 1.
- SAL-TK-431: refused 1, waited 1, review finding 1.
- SAL-TK-432: review finding 1.
