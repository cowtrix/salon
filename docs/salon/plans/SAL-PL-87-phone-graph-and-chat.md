# Phone layout of the page: the selection kept apart from the column, so a plan's graph shows

On a phone, a plan's dependency graph is seen on the plane, and a conversation with an agent does not
bring up the column. The desktop page stays as it is.

The person's report (2026-12-26): "the inspector-only view of a plan steps is less useful as it doesn't
show the dependency graph." And: "opening a conversation with an agent also selects that agent, bringing
up the inspector (good on desktop, annoying on mobile)."

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/styles/layout.md, docs/salon/manual/page.md

Display title: Plan graphs and chats on a phone

Icon: 👆

## What is there already

Read from the code at `ef01e167`. Nothing was run.

- `src/Salon.UI/World/WorldFrame.razor` gives `.world` the class `detail` whenever
  `WorldSession.Selected` is set. In `src/Salon.UI/wwwroot/salon.css`, at 640 pixels and below,
  `.world.detail .column` covers the page and `.world.detail .world-skin` is hidden.
- The same component writes the selection to `?at=`. On a narrow window a selection the person makes
  adds a history entry marked `salon-detail`. The column's Back goes back in history where the entry
  has that mark, and otherwise calls `WorldSession.Clear`.
- The component's `NavigationLock` stands only on a narrow window with something selected. It lets the
  browser's Back close a chat or a dialog first (`closeOver` in `src/Salon.UI/wwwroot/detail.js`).
- `detail.js` keeps the focus and the scroll of the column for each selection, and takes the column to
  be shown wherever `data-at` is not empty.
- The plane draws the inside of the selection (`WorldSession.Scope`). `Pressed` in
  `src/Salon.UI/Plane/Plane.razor` calls `SelectToTalk` for a Desk, a Specialist and a board, and
  `Select` for any other mark. The owner's mark in a plan's scene calls `SelectToTalk`.
- `WorldSession.SelectToTalk` and `TalkTo` in `src/Salon.UI/Layout/CommandBar.razor` select, then ask
  the bar to open.
- `WorldSession.Listener` follows the selection. `HoldOnDesk` points the bar at a Desk with the
  selection as it is, and any change of selection or repository ends the hold.
- `src/Salon.UI/World/WorldColumn.razor` shows a plan's steps as marks without the waits between them.
- `docs/salon/styles/layout.md`, "Width", and `docs/salon/manual/page.md` say that on a narrow window
  a selection has the whole page.
- `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs` and `tests/Salon.UI.Tests/WorldFrameTests.cs`
  hold the behaviour of today.

## Decided

- 2026-12-26, the report, as quoted above.
- 2026-12-26, the task: "The desktop behaviour is good and stays as it is."
