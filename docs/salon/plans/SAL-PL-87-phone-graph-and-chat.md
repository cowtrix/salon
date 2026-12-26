# Phone layout of the page: the selection kept apart from the column, so a plan's graph shows

On a phone, a plan's dependency graph is seen on the plane, and a conversation with an agent does not
bring up the column. The desktop page stays as it is.

The person's report (2026-12-26): "the inspector-only view of a plan steps is less useful as it doesn't
show the dependency graph." And: "opening a conversation with an agent also selects that agent, bringing
up the inspector (good on desktop, annoying on mobile)."

Territory: src/Salon.UI/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/styles/layout.md, docs/salon/manual/page.md

Display title: Plan graphs and chats on a phone

Icon: 👆

## What is there already

Read from the code at `ef01e167`. Nothing was run.

- `src/Salon.UI/World/WorldFrame.razor` gives `.world` the class `detail` whenever
  `WorldSession.Selected` is set. In `src/Salon.UI/wwwroot/salon.css`, at 640 pixels and below,
  `.world.detail .column` covers the page and `.world.detail .world-skin` is hidden.
- `WorldFrame.razor` writes the selection to `?at=`. On a narrow window each selection the person makes
  adds a history entry marked `salon-detail`. The column's Back goes back in history where the entry
  has that mark, and otherwise calls `WorldSession.Clear`.
- The `NavigationLock` of `WorldFrame.razor` stands only on a narrow window with something selected.
  The lock lets the browser's Back close a chat or a dialog first (`closeOver` in
  `src/Salon.UI/wwwroot/detail.js`).
- `detail.js` keeps the focus and the scroll of the column for each selection, and takes the column to
  be shown wherever `data-at` is not empty.
- The plane draws the inside of the selection (`WorldSession.Scope`). A plan's inside is its steps and
  the waits between them. `src/Salon.UI/World/WorldColumn.razor` shows a plan's steps as marks without
  the waits.
- `WorldSession.Select` is what the plane, the list's rows, the links of the column and the bar, and an
  address all call.
- `Pressed` in `src/Salon.UI/Plane/Plane.razor` calls `SelectToTalk` for a Desk, a Specialist and a
  board, and `Select` for any other mark. The owner's mark in a plan's scene calls `SelectToTalk`.
- `WorldSession.SelectToTalk` and `TalkTo` in `src/Salon.UI/Layout/CommandBar.razor` select, then ask
  the bar to open.
- `WorldSession.Listener` follows the selection. `HoldOnDesk` points the bar at a Desk with the
  selection as it is, and any change of selection or repository ends the hold.
- The "Message" and waiting-question buttons of `WorldColumn.razor`, and the "Message" button of
  `src/Salon.UI/World/TaskSubject.razor`, call `WorldSession.Talk`, which only asks the bar to open,
  so the chat opened is that of `Listener`. Both files read `Listener` to name a button.
- `src/Salon.UI/Layout/MainLayout.razor` puts the bar on every page. `/usage` and a task at full width
  draw no `WorldFrame`. The bar's `/view` command builds its own `?at=` address.
- `docs/salon/styles/layout.md`, "Width", and `docs/salon/manual/page.md` say that on a narrow window
  a selection has the whole page.
- `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs` and `tests/Salon.UI.Tests/WorldFrameTests.cs`
  hold the behaviour of today.

## Decided

- 2026-12-26, the report, as quoted above.
- 2026-12-26, the task: "The desktop behaviour is good and stays as it is."

- **Choice 60 of SAL-TK-904: A press on a mark on a phone.** Option a (cowtrix, 2026-12-26): "Select; a
  strip opens the column". Leads to: Every mark is only selected, and a plan, step or task shows its
  graph. A strip under the plane has Back, the name, state and what waits, and a Details button. Details
  opens the column; its Back closes it and keeps the selection.
- **Choice 61 of SAL-TK-904: A mark that waits on the person.** Option a (cowtrix, 2026-12-26): "Only
  where there is no graph". Leads to: A waiting gate opens the column at once. A waiting plan, step or
  task with something inside shows its graph, and the strip says that it waits.
- **Choice 62 of SAL-TK-904: Opening a chat on a phone.** Option a (cowtrix, 2026-12-26): "Chat only,
  selection stays". Leads to: Closing the chat shows exactly the screen you left, a plan's graph
  included. The chat gets a Details button that selects the agent and opens its column, for its Pause,
  Notes and the rest.
- **Choice 63 of SAL-TK-904: Back after several presses in a graph.** Option a (cowtrix, 2026-12-26):
  "Leave the graph in one press". Leads to: Back returns to the screen you entered the graph from.
  Pressing marks within one graph adds nothing to the history.

## The author's choices

- Only the plane's own presses select without opening the column. A link with `?at=`, a row of the list,
  and every button or link of the column and the bar that takes the person to a thing open the column at
  once. Every such way calls `WorldSession.Select`, which stays as it is for them. The question of choice
  60 said: "Whichever you pick, a link, a pressed notice and a row of the list still open the column at
  once, and the desktop does not change."
- A pressed notice of a gate (`SAL-PL-79m`) therefore still reaches its node with the column shown,
  where the notice uses `Select` or an `?at=` address.
- A link, the scene's own outline and a mark of another scene are pressed like any mark. So is an agent
  that may not be talked to.
- The strip is drawn under whichever skin is shown. The list's rows open the column at once, so the list
  shows the strip only where a closed column is carried to the list, as by the View switch or by Back.
- The plane already marks what is selected and names the selected thing before others. The strip adds the
  name, the state and what waits.
- Whether the column is closed is kept in the address beside `at`, on a narrow window only, so that a
  reload, the View switch, the bar's `/view` and the browser's Back and Forward give the same screen. A
  phone reloads a page that has slept.
- Back closes what lies over the page first, the chat included, then the column, then returns to the
  previous screen.
- A link followed inside the column adds a history entry, as today. Back goes through those entries and
  then closes the column.
- A first selection at the top adds a history entry, as today, so that the browser's Back clears the
  selection and does not leave salon.
- A page opened straight on a selection has no history: the column's Back closes the column and keeps the
  selection, and the strip's Back then clears the selection. Today one Back clears the selection.
- A chat opened on a phone points the bar as the Desk's hold does today: closing the panel does not end
  the pointing. The closed bar goes on naming the agent, so reopening returns to the same chat, until
  "Back to", another selection, another repository or a "Message" button. The plane and the column are
  as they were left.
- A "Message" or waiting-question button of the column, or of a task at full width, ends a pointing, so
  that the chat opened is the one the button names.
- A chat opened on a phone ends a Desk's hold, so that the agent pressed is the one talked to. A press on
  an agent ends the hold today too, through the change of selection, which a phone no longer makes.
- "Details" in the chat on `/usage` or on a task at full width, which draw no column, goes to the
  default skin at the agent, as the bar's commands do.
- The graph lands first and waits on no other plan. `SAL-PL-79g`, finished and not yet on `main`, also
  changes `WorldSession.cs`, `layout.md` and `page.md`, by the task's account. By its step line it is about
  a lost connection and keeps unsent text across a reload; its change was not read. Waiting would hold the
  graph behind the person's two phone trials of SAL-PL-79.
- The chat step waits on `SAL-PL-79n`, where `SAL-PL-79g` lands: `SAL-PL-79g` changed `CommandBar.razor`,
  `bar.js` and the text the bar holds for a Desk, which the chat step builds beside.
- No step waits on SAL-PL-86, which changes other parts of the same folders and documents.
- The task "Pinch zooms the plane" is no part of the plan. Until pinch zoom lands, a phone leaves a
  scene by the strip's Back.

## Open

- Whether a history entry made through `NavigationManager` as a chat opens leaves no press of Back that
  does nothing once the chat is closed by its Close control. `SAL-PL-87d` waits for the finding and
  finds the answer out.

## Steps

- [x] [[a]] {by SAL-TK-909} **Column state apart from selection.** `WorldSession` (`src/Salon.UI/WorldSession.cs`) gains, and this step defines, `ColumnOpen`, `SelectInPlace(id)` and `CloseColumn()`. `Select` opens the column, also for the thing already selected. `SelectInPlace` selects and leaves the column closed, except where the selected node has `WaitsOnHuman` and `HoldsScene` is false for the node, where `SelectInPlace` opens the column. `CloseColumn` keeps the selection. No page calls `SelectInPlace` until `SAL-PL-87b`. In `src/Salon.UI/World/WorldFrame.razor` the class `detail` of `.world` means that something is selected and the column is open. On a narrow window the address carries `column=closed` beside `at` while the column is closed over a selection, the View switch's links included, and an address with `column=closed` opens with the column closed. A wide window writes no `column` in the address. `Leave` and `ClearTo` keep `ColumnOpen` as it was. Two history entries of one selection can differ only in `column`, so `OnParametersSet` must compare `column` as well as `At`. A change the person makes on a narrow window adds a history entry in three cases only: the column is shown and the selection changed or the column was closed before; the column is not shown and `Scope` changed; the column is not shown and the selection went from nothing to something or back. Every other change replaces the entry, so that presses within one graph add nothing. The column's Back, where the entry has nothing of the page beneath, calls `CloseColumn` in place of clearing the selection. `src/Salon.UI/wwwroot/detail.js` takes the column to be shown from the class `detail`, not from `data-at`, so a closed column leaves the focus on the skin. In `docs/salon/manual/page.md`, the step adds `column=closed`, a narrow window's only, to the list of the page's addresses at the top, and under the line on 640 pixels changes the sentence on a link opened straight on a selection. In `tests/Salon.UI.Tests/WorldFrameTests.cs`, two claims change: `Back_from_a_selection_that_was_linked_straight_to_shows_the_skin_without_leaving_the_page` now keeps the selection, and `On_a_narrow_window_each_selection_adds_an_entry_and_a_change_in_the_world_does_not` holds only for selections made with `Select`. In `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`, the claim that the skin is covered while something is selected becomes a claim about an open column. A test is to catch a person who needs one Back for each mark pressed in a graph, a reload that brings the column back over a graph, and a desktop address or history that changed.
  - Files: `src/Salon.UI/WorldSession.cs`, `src/Salon.UI/World/WorldFrame.razor`, `src/Salon.UI/wwwroot/detail.js`, `tests/Salon.UI.Tests/WorldFrameTests.cs`, `tests/Salon.UI.Tests/WorldSessionTests.cs`, `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` change the page for a lost connection, the web app and the notices, not whether the column is open over a selection. A notice of `SAL-PL-79m` reaches its node by `Select` or by an address, which both still open the column.
  - Same file: `SAL-PL-86a`, `SAL-PL-86c`, `SAL-PL-86g` and `SAL-PL-86p` change what a plan's move answers, the notice of an old server, a plan change's section and the Desk's forks. `SAL-PL-86s` adds a Specialist's wait to its node and column. None of those steps changes the column state, the address or `detail.js`.
- [x] [[b]] {after a; by SAL-TK-910; large} **Phone plane presses only select.** Every way the plane selects uses `WorldSession.SelectInPlace` of `SAL-PL-87a`: in `src/Salon.UI/Plane/Plane.razor` a press on a mark, on the scene's outline, on a link, on shared links and on a mark of another scene, Enter and Space on the plane, and the step out on zooming. `SelectToTalk` on a Desk, a Specialist, a board or an owner that may be talked to stays as it is until `SAL-PL-87d`; where the agent may not be talked to, the press selects in place. `WorldFrame.razor` draws a strip under whichever skin while something is selected and the column is closed, shown by `salon.css` at 640 pixels and below only. The strip holds Back, the name of what is selected, the state, what waits ("waiting on you", "waiting inside" or what is waited for) and "Details". A link is named by its kind with its state. "Details" opens the column with the selection kept. The strip's Back goes back in history where the entry has an entry of the page beneath, and otherwise clears the selection. The step changes the two bullets of `docs/salon/styles/layout.md`, "Width", that say that the skin has the whole width until something is selected and that a selection makes the column the whole page: the new rule says what a press does, when the column opens at once, what the strip holds and what Back does, as choices 60, 61 and 63 under "Decided" give. The step also changes the bullet under "Width" on a sent question, which takes the column to be shown, and adds the strip, a phone's only, to the places that the opening of `layout.md` lists. The step rewrites the matching bullet of `docs/salon/manual/page.md`. The step looks at the scene `plans` with `look` at the widths 390 and 1280, and says what was seen. A test is to catch a plan pressed on a phone whose graph is covered, a waiting gate that opens no column, a waiting plan whose column covers the graph, a strip with no way back, and a strip shown on a wide window.
  - Files: `src/Salon.UI/Plane/Plane.razor`, `src/Salon.UI/World/WorldFrame.razor`, `src/Salon.UI/WorldSession.cs`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` change the page, `layout.md` and `page.md` for a lost connection, the web app and the notices, not what a press on the plane does or the narrow window's selection.
  - Same file: `SAL-PL-86a`, `SAL-PL-86c`, `SAL-PL-86g`, `SAL-PL-86p` and `SAL-PL-86s` change a plan's move, the notice of an old server, a plan change's section, the Desk's forks and a Specialist's wait, not what a press on the plane does or the narrow window's selection.
- [x] [[c]] {after b; gate} **Plan graphs on a phone.** A press on the plane of a phone shows the graph, the column opens when asked, and a wide window is as before.
  - Read: `docs/salon/styles/layout.md`, "Width"
  - Read: account of SAL-PL-87a
  - Read: account of SAL-PL-87b
- [x] [[d]] {after c, SAL-PL-79r; by SAL-TK-912; large} **A phone's chat selects nothing.** At 640 pixels and below, opening a conversation points the bar at the agent and leaves the selection and the column as they were. `WorldSession` learns whether the window is narrow. The bar is on every page and `WorldFrame` is not, so `CommandBar.razor` learns the width from `src/Salon.UI/wwwroot/bar.js` and tells `WorldSession`. `WorldSession` gains a pointing that this step defines, and `Listener` gives the pointed agent in place of `Own`. The pointing has a method of its own, which points and asks the bar to open without calling `Talk`. A hold on a Desk and a pointing never stand together. A new hold ends a pointing. The method of the pointing ends a hold, so that the chat opened is that of the agent pressed; the words typed while held are kept for that Desk's next hold, as when a hold ends today. The panel shows "Back to" `Own` while the bar is pointed, as while the bar is held. The pointing ends by "Back to", by any change of selection or repository, by a new hold, by `Talk`, and by the waiting-question button of `src/Salon.UI/World/TaskSubject.razor`. That button calls `Select` and not `Talk`, so it ends the pointing itself, also where the task's agent is already selected; with no pointing the button does what it does today. The ordinary line is the one the person types into while the bar is pointed; the text kept for a held Desk is not used for a pointing. `SelectToTalk` and `TalkTo` in `src/Salon.UI/Layout/CommandBar.razor` point in place of selecting where the window is narrow and the agent may be talked to. `WorldSession` also defines the listener without the pointing, which is the held Desk or else `Own`. `src/Salon.UI/World/WorldColumn.razor` and `src/Salon.UI/World/TaskSubject.razor` use that listener, in place of `Listener`, to decide which buttons that call `Talk` they show and whom each button names, so that both files show the same while the bar is pointed as with no pointing. `Talk` ends the pointing, so the chat opened is the one the pressed button names. The bar's panel gains, at 640 pixels and below, a "Details" button for the listener, which closes the panel. On `/plane`, `/list` and `/r/<key>` the button selects the listener with `Select`, which opens the column. On `/usage` and on a task at full width the button goes to the default skin's address with `?at=`, as the bar's commands do. A wide window selects as now and shows no such button. The `/view` command of `CommandBar.razor` carries `column=closed` where the window is narrow and the column is closed, as the View switch does after `SAL-PL-87a`. With a chat open on a narrow window on `/plane`, `/list` or `/r/<key>`, the browser's Back closes the chat and keeps the screen beneath, also with nothing selected and on a page opened straight at its address; closing the chat by its Close control leaves no press of Back that does nothing. With a chat open, a press on the strip's Back of `SAL-PL-87b` closes the chat only, as a press on the column's Back does today: the click listener of `src/Salon.UI/wwwroot/detail.js` matches only `.column > .back`, and gains the strip's Back. Where the strip goes while it holds the focus and the column stays closed, as after a press on the strip's Back that leaves nothing selected, `detail.js` puts the focus on the skin, as it does when the column closes; the focus in a chat stays there. Today the lock of `WorldFrame.razor` stands only with something selected, and the panel is opened and closed by `bar.js` without telling the server, so `detail.js` is where to watch the panel. The step changes, in `docs/salon/styles/layout.md` under "The command bar", the bullet on pressing the mark of a plan's owner, a Desk or a Specialist, adds the rule of the pointing and of "Details", and adds to the bullet that begins "The hold ends by" that a chat opened on a phone ends the hold. The step changes the matching lines of `docs/salon/manual/page.md`, those under "Ask about a landing" on when the bar turns back among them. The script test copies `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`, whose claim on a step through history gains the chat with nothing selected. The step looks at the scene `long-conversation` as `AGENTS.md` says, and at the width 390. A test is to catch a column left over the plane after a chat is closed, an agent pressed while the bar is held on a Desk whose chat does not open, a message that goes to another agent than the bar names, a "Message" or waiting-question button that opens another agent's chat than the button names after a chat was closed, a waiting-question button of a task at full width that leaves the bar pointed at another agent where the task's agent is already selected, a `/view` command that opens a column that was closed, a Back that leaves salon while a chat is open, a press on the strip's Back that closes the chat and also leaves the graph, a press on the strip's Back that leaves the focus on nothing, and a press on an agent in a wide window that no longer selects the agent.
  - Files: `src/Salon.UI/WorldSession.cs`, `src/Salon.UI/Layout/CommandBar.razor`, `src/Salon.UI/World/WorldColumn.razor`, `src/Salon.UI/World/TaskSubject.razor`, `src/Salon.UI/World/WorldFrame.razor`, `src/Salon.UI/wwwroot/bar.js`, `src/Salon.UI/wwwroot/detail.js`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/DetailScriptTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79j` adds a manifest, icons and a service worker, and `SAL-PL-79m` adds the notices, their control in the drawer and what a pressed notice opens. Neither changes where the bar points or what a phone's chat selects. A notice that opens a question or a choice through `SelectToTalk` or `Talk` opens the right chat whichever of the steps lands first.
  - Same file: `SAL-PL-86a`, `SAL-PL-86c`, `SAL-PL-86g`, `SAL-PL-86p` and `SAL-PL-86s` change a plan's move, the notice of an old server, a plan change's section, the Desk's forks and a Specialist's wait, not where the bar points or what a phone's chat selects.
- [x] [[e]] {after d; gate} **Chats on a phone.** A conversation opened on a phone leaves the screen beneath as it was, and Back closes the conversation first.
  - Read: `docs/salon/styles/layout.md`, "The command bar"
  - Read: account of SAL-PL-87d
- [ ] [[f]] {after e; human} **Try the graph and chats on your phone.** Run `salon install` and start the server again. On the phone, press a plan on the plane and see its graph, press several steps, open "Details", and press Back until you are out of the graph. Press a gate that waits and see its column open. From inside a graph, open the Desk's chat and close it, then open it again, press "Details" and press Back. From inside a plan's graph, open the Desk's chat and close it, press the strip's "Details", press "Message" on the plan and see the owner's chat open. With a chat open at the top, use the phone's Back. On the desktop, see that a press on a plan, an agent and a gate does what it did before. Note with the step anything that felt wrong.
