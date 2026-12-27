# Plane sections, Archive dialog, agent icons

A repository on the plane gets a place for each kind of thing round its Desk, one Archive control
in place of the small marks of finished work, and icons for the Desk and the Specialists. The
layout serves every width. The person asked, in feedback of 2026-12-27: "Instead of scattering
entities around haphazardly, consider a more structured sectional approach. The bottom
"complete/archived" section is rarely used and could be replaced by a single "Archive" control
which opens up completed tasks in a new explorer modal. Specialists should be given a consistent,
prominent place. They could sit in a tighter ring around the Desk, rendered smaller like the
Board. Both the desk and specialists could have an icon (the desk consistent, the specialists
choosing their own)." When asking for this plan the person added that it is "for all screen sizes
and not only the phone".

Territory: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `src/Salon.Tools.Mcp/**`, `src/Salon.Eval/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`

Display title: Structured plane layout

Icon: 🗺️

Specialist: friction

## What there is already

- `PlaneLayout.Place` (`src/Salon.UI/Plane/PlaneLayout.cs`) lays out one repository. The Desk is at
  the centre and boards stand on a ring of radius `BoardRing`. Specialists, running plans and live
  tasks share one list of rings, with angles shared out by count, so an arrival moves the others.
- A wedge at the bottom holds the last `EndedPlansShown` (6) ended plans, up to `FinishedShown`
  (20) finished tasks, and a "+N" (`Region.Earlier`) that opens the repository's list.
- `Place` counts an ended plan with a live task in it among the running plans.
- A finished task is not an archived one. An archived task is one put away with `/archive`. The
  machine keeps which in `archived.json`, `ITaskFeed.Archived` gives them apart from
  `ITaskFeed.Tasks`, `/find` finds them and `/unarchive` brings one back.
- An archived task has no node in `WorldView`, so it has no column. `/find` opens it as the task's
  page at full width (`PickAsync` in `Layout/CommandBar.razor`). The toolbar on that page offers
  Unarchive, by `Stands.Archived` in `Acts.cs`. `Bar.Archived` narrows archived tasks by words.
- `WorldView` gives a task that cannot be read `Live = false` and the state Failed. The wedge holds
  such a task among the finished ones today.
- `PlaneMark.razor` draws the Desk and a Specialist as `PersistentMark`, a circle with a second
  ring, with nothing inside. `PlaneKey.razor`, `PlaneOwner.razor` and the header in
  `World/ConversationView.razor` draw `PersistentMark` too.
- A task and a plan carry one emoji in `WorldNode.Icon`, checked by `TaskNames.IsOneEmoji`. A
  Specialist has none. `SpecialistDefinition` is read strictly, so a new field in a definition file
  would need a merge and every build that reads it.
- `SpecialistRoom.Folder` is the folder of the data folder where a machine keeps a Specialist's
  conversation and notes. `SpecialistPictures.Read` reads that folder.
- `Components/LongText.razor` is a dialog with `aria-modal`, spans that turn Tab back inside, Escape
  to close and focus returned to its opener.

## Decided

- **Choice 107 of SAL-TK-1036: Plane layout: how are a repository's sections arranged round its Desk, and does a narrow window get its own arrangement?** By the person, 2026-12-27, "Sectors, same at every width": "Plans stand in a fixed fan above the Desk, tasks of no plan in a fixed fan below it, and the Archive control at the very bottom. Each fan grows outward. A new plan moves no task. A repository with much of one kind and little of the other looks lopsided." The question said: "In every option the Desk is at the centre and your Specialists and the board stand on a small ring round it."
- **Choice 108 of SAL-TK-1036: Does finished work leave the plane at once, or do a few recent ones stay for a while?** By the person, 2026-12-27, "It leaves at once": "A task that lands or is declined, and a plan with nothing left live, goes from the plane into the Archive dialog. The plane shows only what is still to do." The question said: "Anything that waits on you stays on the plane either way."
- **Choice 109 of SAL-TK-1036: What does the new Archive control hold?** By the person, 2026-12-27, "Finished and put away, told apart": "The dialog opens on finished tasks and ended plans. A filter shows the tasks you put away, which can be brought back there. The rule that an archived task is in no list changes to 'in no list but this dialog'."
- **Choice 110 of SAL-TK-1036: How does a Specialist choose its icon?** By the person, 2026-12-27, "It sets it itself, kept by the machine": "A Specialist gets a tool to set its icon, on its first turn or later. No merge and nothing to confirm. The icon may differ between machines, and a Specialist that has had no turn yet shows its initial." The question said: "The Desk's icon is fixed by salon, and a Specialist with none shows its initial."

## The author's choices

- **The sides of the inner ring.** Specialists take the left side of the Desk and the board takes
  the right side, so that the four kinds read as left, right, above and below. More Specialists than
  the inner ring holds step outward on the left, which moves no plan and no task.
- **Slots of a fixed pitch in a fan.** A new task or plan takes the next slot and moves no mark of
  its fan. One that ends lets the later ones close up. The person allows marks to move, and no
  layout state is kept.
- **A task that cannot be read stays on the plane**, because salon cannot tell that such a task is
  finished. The same holds for a plan with a problem.
- **Until the dialog lands, the Archive control opens the list**, as "+N" does. The layout can then
  land at SAL-PL-96c with no finished work out of reach.
- **The control is in every region**, also with nothing finished, because a task put away is reached
  there too and a fixed place can be learned. The control shows the word "Archive" and no count.
- **The dialog holds one repository**, the one whose control was pressed. It lists every finished
  task of that repository, also a task of a plan.
- **The Desk's icon is the `lamp-desk` symbol** of `wwwroot/icons/lucide.svg`. A Specialist's icon is
  one emoji, as a task's and a plan's are.
- **No step waits on another plan.** Other open plans list some of the same files, and each step's
  `Same file:` items say why the changes do not clash. `SAL-PL-93` took over and built the
  Specialist's recorded wait of `SAL-PL-86s`, so `wait_on_task` is already in
  `SpecialistAgent.Tools` and `McpToolServer` for SAL-PL-96f to build beside. `SAL-PL-91g` and
  `SAL-PL-91h` change the feedback dialog, its scripts and what a Specialist is given.
  `SAL-PL-79j` and `SAL-PL-79m` change the app's manifest and notices. `SAL-PL-95b` adds the item
  for a matter passed to the Desk. The Archive dialog reads the world and the feed's lists, so the
  records of `SAL-PL-94` need no change and no wait.
- **No concept changes.** No concept in `docs/salon/concepts/` describes the plane, an archived
  task or a Specialist. The behaviour is described in `layout.md`, `page.md` and `server.md`.

## Open

- Nothing waits on the person. SAL-PL-96a settles the radii and the angles of the fans by looking at
  the scenes.

## Steps

- [x] [[a]] {by SAL-TK-1040; large} **Sections round the Desk.** Rewrite `PlaneLayout.Place` so that each kind of thing keeps a sector of its repository's region, the same at every width. The Desk stays at the centre. A ring tighter than the plans and tasks holds the Specialists, from the left side outward, and the boards, on the right side, a Specialist drawn smaller, near the size of a board. Running plans, and ended plans that hold a live task, stand in a fan of fixed angle above the Desk. Tasks of no plan stand in a fan of fixed angle below the Desk. Each fan fills slots of a fixed pitch, the oldest innermost, and grows outward in arcs. The wedge of finished work stays at the very bottom, outward of the tasks' fan, until SAL-PL-96b. A Specialist keeps its name, its signs and a press target of at least 24 screen pixels at the fitted view of a 390 x 844 window, and a press target covers no neighbour. No mark or name overlaps another, names are never under 12 pixels, zoom and selection move no mark, and the scenes inside a plan, step or task are laid out as before. Change how repositories are placed beside each other only where a region's new size forces it. Add a mock scene `crowded-repository` to `src/Salon.Mock/Scenes.cs`, with ten Specialists, a board, many plans and many tasks of no plan. In `docs/salon/styles/layout.md`, "The plane", say where each kind stands, and keep the rules that there are no kept slots and no limit on live tasks. Name the new scene in `docs/salon/manual/page.md`. Tests in `PlaneLayoutTests.cs` and `PlaneStableLayoutTests.cs` are to catch a mark outside its kind's sector, a new task that moves any other mark, a new plan that moves a task, and an overlap with none, one or many of each kind. Look in light and dark at 1280 x 720 and 390 x 844 at `three-repositories`, `thirty-live`, `fifty-live`, `specialist-states` and `crowded-repository`, and say in the account what was seen.
   - Files: `src/Salon.UI/Plane/**`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
   - Same file: `SAL-PL-79j` writes of the phone web app in `page.md`. This step writes where each kind stands on the plane.
   - Same file: `SAL-PL-79m` adds a notice control to the drawer and says what a press on a notice opens. This step changes where the plane draws marks.
   - Same file: `SAL-PL-91h` changes the feedback dialog and its mock scenes. This step adds the scene `crowded-repository`.
   - Same file: `SAL-PL-95b` adds the item for a matter passed to the Desk, with its scene and rules. This step changes where the plane draws marks.
- [x] [[b]] {after a; by SAL-TK-1062} **Finished work leaves the plane.** `PlaneLayout.Place` no longer draws a finished task or an ended plan. One function says whether a task or plan stays on the plane, so that SAL-PL-96d can list exactly what the plane leaves out. A task stays while it is live, waits on the person or cannot be read. A plan stays while it is live, waits on the person, holds something that waits on the person or a live task, or has a problem. `WorldView` marks a task that cannot be read, by its `Unread` rule, because the state Failed alone does not tell such a task from one given up. An Archive control, with the `archive` icon, takes the place of the wedge and of `Region.Earlier`: it stands at the very bottom of every region and opens the repository's list. A selected task or plan with no mark keeps its column and its scene, and focus that would fall on such a mark falls on the Archive control (`Standing` in `Plane.razor`). Change what `docs/salon/styles/layout.md` says of the order of names and of finished work far out, the plane's key, and what `docs/salon/manual/page.md` says of the plane's finished tasks and ended plans. Tests are to catch a landed plan with a step left to the person, a failed or escalated task, a task that cannot be read, or an ended plan with a live task that has no mark. Tests are to catch a finished task or ended plan that is still drawn. Look in light and dark at 1280 x 720 and 390 x 844 at `sixty-finished`, `plan-among-finished`, `plan-waits-on-you` and `three-repositories`, and say in the account what was seen.
   - Files: `src/Salon.UI/Plane/**`, `src/Salon.Core/WorldView.cs`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `tests/Salon.Core.Tests/WorldViewTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
   - Same file: `SAL-PL-79j` writes of the phone web app in `page.md`. This step writes what the plane leaves out.
   - Same file: `SAL-PL-79m` opens a gate or a landing from a notice with its node selected. A thing that waits keeps its mark in this step, so the two changes do not meet.
   - Same file: `SAL-PL-91h` changes the feedback dialog and its mock scenes. This step changes which tasks and plans have a mark.
   - Same file: `SAL-PL-95b` adds the item for a matter passed to the Desk and what counts that item. This step changes neither.
- [x] [[c]] {after b, j, k, m; gate} **The new layout lands.** The person merges the sectors, the Archive control and the names on the plane. This landing is safe alone: the Archive control opens the list, which holds the finished tasks and ended plans that the plane no longer draws.
  - Read: account of SAL-PL-96a
  - Read: account of SAL-PL-96b
  - Read: account of SAL-PL-96j
  - Read: account of SAL-PL-96k
  - Read: account of SAL-PL-96m
- [ ] [[d]] {after c; large} **The Archive dialog.** The Archive control opens a dialog of one repository's finished work, in place of the list. The dialog shows the ended plans and the finished tasks that the plane leaves out, newest first, by the function of SAL-PL-96b. A search field narrows both by name, address and what was asked, with the word matching of `Bar.Find`. Each group draws 50 rows and a button for more, so that thousands of tasks stay usable. Pressing the row of an ended plan or a finished task closes the dialog and opens the thing's column, on a narrow window too. A filter "Put away" shows, in place of the ended plans and finished tasks, the tasks of `ITaskFeed.Archived` for the repository, newest first. The search field narrows the put-away tasks too, by `Bar.Archived`, and the 50 rows and the button for more hold for them too. A put-away task has no column: pressing its row closes the dialog and opens the task's page at full width (`Format.Address`), as `/find` does. Each put-away row also has Unarchive (`ITaskCommands.ArchiveAsync` with `false`), offered where the toolbar offers Unarchive, by `Stands.Archived` in `Acts.cs`, and not offered on a server with no commands. A refusal is said in the dialog. Give the mock scene `sixty-finished` a few put-away tasks. Follow `Components/LongText.razor` for `aria-modal`, the focus turns, Escape and the focus returned to the control. On a narrow window the dialog is one of the things of which one lies over the page at a time, and the browser's Back closes the dialog, keeps the screen beneath and leaves no press of Back that does nothing, by the means `wwwroot/detail.js` uses for a chat. In `docs/salon/styles/layout.md`, change "An archived task is in no list, count or skin" to say that an archived task is in no list but this dialog, and in no count or skin, and add the dialog to "Width". Say the same in `docs/salon/manual/page.md`. Tests are to catch a finished task or ended plan of the world that is neither on the plane nor in the dialog, a task of another repository in the dialog, more than 50 rows drawn at first, a put-away task that a press on its row does not open, and an Unarchive offered on a server with no commands. A headless browser test is to catch a Back that leaves the page while the dialog is open, and focus that does not return to the control. Look in light and dark at 1280 x 720 and 390 x 844 at `sixty-finished` and `plan-among-finished`, and say in the account what was seen.
   - Files: `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
   - Same file: `SAL-PL-79j` adds the app's manifest and service worker under `wwwroot`, with a script test of its own. This step adds the dialog's own styles, scripts and tests.
   - Same file: `SAL-PL-79m` adds a notice control to the drawer. This step adds the Archive dialog, which is a different control.
   - Same file: `SAL-PL-91h` changes the feedback dialog and `feedback.js`. This step changes neither and adds a dialog of its own.
   - Same file: `SAL-PL-95b` adds the item for a matter passed to the Desk, which the Archive dialog does not draw.
- [ ] [[e]] {after c} **The Desk's icon and a Specialist's mark.** `PersistentMark` draws something inside: the `lamp-desk` symbol for every Desk, and for a Specialist the emoji of `WorldNode.Icon`, or the first letter of the Specialist's name while the node has none. Draw the same on the plane (`PlaneMark.razor`), in the plane's key (`PlaneKey.razor`), in the header of a conversation (`World/ConversationView.razor`), in the rows of the list and in the headings of the column that name the Desk or a Specialist. A plan owner's mark stays as it is. The signs of state on a mark stay readable beside the icon, and the icon is not the only thing that names the agent. Say the rule in `docs/salon/styles/layout.md` beside "An agent that lasts", and in `docs/salon/manual/page.md`. Also correct what the two documents say of waiting neighbours since SAL-PL-96k: `page.md` says that the promise of a name or an address for three side by side holds on a phone while the repository's circle is up to about 3,300 units across, which more than 20 unfinished plans exceed, and `layout.md` says that a name takes a place that leaves the Archive word, the Specialists and the Desk their names where there is one. A test is to catch a Specialist with no icon drawn with an empty mark, and a Desk and a Specialist drawn alike. Look in light and dark at 1280 x 720 and 390 x 844 at `specialists` and `three-repositories`, and say in the account what was seen.
  - Files: `src/Salon.UI/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: SAL-PL-96d adds a dialog, its styles and its rules. This step changes how an agent's mark is drawn, so the changes merge by lines.
  - Same file: `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-91h` and `SAL-PL-95b` change the app's manifest, notices, the feedback dialog and the item for a passed matter, not how an agent's mark is drawn.
- [ ] [[f]] {after e} **A Specialist sets its icon.** A Specialist gets a tool `set_icon`, in `SpecialistAgent.Tools`, `McpToolServer` and the dispatch of `SpecialistRoom`, usable on its first turn or any later one. The tool refuses anything but exactly one emoji (`TaskNames.IsOneEmoji`). The icon is kept in `SpecialistRoom.Folder` on the machine, is not part of the definition file, and needs no merge and no confirmation. `SpecialistPictures.Read` carries the icon on `SpecialistPicture` to `WorldView.SpecialistNode`, which sets `WorldNode.Icon`, so that every place of SAL-PL-96e shows the icon. `specialist.md` tells the Specialist of the tool and when to use it, by the rules of `docs/salon/styles/language.md`. Give a mock scene a Specialist with an icon beside one without. Say in `docs/salon/manual/page.md` that the icon is kept by the machine and may differ between machines. In `docs/salon/manual/server.md`, "A Specialist's conversation", add the icon's file to the sentence that says what a Specialist's folder holds, and `set_icon` to the list of the only tools salon gives a Specialist. Add `set_icon` to `EveryTool` in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, which lists by hand every tool the server offers. Tests are to catch an icon lost when the server restarts, an icon set during a turn that the page does not show, and a text of two emoji or a word that is accepted.
   - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Host/**`, `src/Salon.Tools.Mcp/**`, `src/Salon.Eval/**`, `src/Salon.Mock/**`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `tests/Salon.Core.Tests/**`, `tests/Salon.Tools.Mcp.Tests/**`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`
   - Same file: SAL-PL-96d changes scenes, browser tests and `page.md` for the Archive dialog. This step changes them for a Specialist's icon, so the changes merge by lines.
   - Same file: `SAL-PL-79j` and `SAL-PL-79m` change the host, `page.md` and `server.md` for the phone web app and notices, not for a Specialist's tools.
   - Same file: `SAL-PL-85k` and `SAL-PL-85m` change authors' sessions in the core and the engine, not a Specialist.
   - Same file: `SAL-PL-91h` gives a Specialist the picture of a piece of feedback, in `SpecialistRoom.cs` and `McpToolServer.cs`. This step adds a tool of its own there.
   - Same file: `SAL-PL-95b` reads how a passed matter stands in `SpecialistPictures.cs`. This step reads the icon there.
   - Same file: `SAL-PL-92f`, `SAL-PL-92g`, `SAL-PL-92h` and `SAL-PL-92j` change how salon moves and merges a submodule's pointer, and add a tool `move_submodule` in `McpToolServer.cs`, `ServerTests.cs` and `server.md`. This step adds a Specialist's tool, so the changes merge by lines.
- [x] [[j]] {after b; by SAL-TK-1063} **Names of waiting work and repositories.** In a full repository, what waits on the person is named on the plane, and a repository's name can be read. In `crowded-repository`, fitted at 1280 x 720 and at 390 x 844, every task and plan that waits on the person has its name, whole or cut short, or its address where not even the cut name has room. The Desk has its name there too. The order of names alone does not give this, because what waits on the person already ranks first after the selected thing: the arcs of the tasks' fan stand too close for a line of 12 pixels at those zooms. Settle the spacing of the fans, the order of names and the use of the address by looking at the scenes. A repository's name over its circle is never under 12 pixels on the screen, by the rule that `PlaneLabels` keeps for the names of marks, and the room kept for it grows with it. It lies on no mark, name or control. What SAL-PL-96a and SAL-PL-96b gave stays: the sectors, a new task or plan that moves no other mark of the fans, every Specialist's name and press target of at least 24 pixels in `crowded-repository` at 390 x 844, no overlap, and a zoom that changes only names. In `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`, change what is said of names on the plane. Tests are to catch a task or plan that waits on the person with neither name nor address in `crowded-repository` at either size, a Desk with no name there, and a repository's name under 12 pixels or lying on another thing. Look in light and dark at 1280 x 720 and 390 x 844 at `crowded-repository`, `three-repositories` and `fifty-live`, and say in the account what was seen, and in how full a repository these names still hold.
  - Files: `src/Salon.UI/Plane/**`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79m` adds a notice control to the drawer and says what a press on a notice opens. This step changes how names are drawn on the plane.
  - Same file: `SAL-PL-97b` shows a plan's change in the command bar. This step changes how names are drawn on the plane.
- [x] [[k]] {after j; by SAL-TK-1065} **Names for waiting neighbours and rows.** Two gaps in the names of SAL-PL-96j are closed. First, tasks or plans that wait on the person and stand close together in a row share the room: where not all of them have room for a name, they fall back to their addresses before one of them is left with neither. In a repository of up to three rows of tasks, fitted at 1280 x 720 and at 390 x 844, three waiting neighbours in a row each have a name or an address, wherever in the row they stand. A waiting thing with room for its name keeps its name. Second, the gap between two rows of repositories follows the widest row and not only the row above, so that with every repository in view the names over a lower row have the room that those over the top row have. What SAL-PL-96j gave stays: the rows, no name under 12 pixels, no name on a mark, another name or a control, the names of the Desk and of every Specialist, and a zoom that changes only names. Add a mock scene with five or more repositories, a lower row wider than the one above it, and three waiting tasks side by side in one of them. In `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`, change what is said of waiting tasks that stand close together, and name the new scene in `page.md`. Tests are to catch one of three waiting neighbours with neither name nor address at either size, and a repository's name in a lower row that reaches into a circle above it with every repository in view. Look in light and dark at 1280 x 720 and 390 x 844 at the new scene, fitted to one repository and with every repository in view, and at `crowded-repository`, and say in the account what was seen.
  - Files: `src/Salon.UI/Plane/**`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79m` adds a notice control to the drawer and says what a press on a notice opens. This step changes how names are drawn on the plane.
- [x] [[m]] {after k; by SAL-TK-1066} **Feedback tests off the plane's layout.** Three cases of `LostLinkTests` fail since the new layout, because they mark an area at a fixed place on `/plane` where the Desk now stands: `An_area_marked_or_an_element_removed_as_the_connection_drops_stays_so_in_the_draft_and_in_what_is_sent` (both rows) and `A_marking_open_as_the_connection_is_lost_takes_no_key_until_it_is_back_and_then_goes_on`. Mend them so that they no longer depend on where the plane draws anything, for example by opening a page that has no plane under the box, or by hiding the plane for the test. What each test guards stays. Look in `LostLinkTests` and `FeedbackScriptTests` for other tests that rest on a place on the plane, and mend those too. Change no code under `src` unless the page itself is at fault, and then say so in the account. The author and the reviewer each run all of `LostLinkTests` and `FeedbackScriptTests`, which carry the process tier that no check of a task runs, and say what passed.
  - Files: `tests/Salon.Engine.Tests/Scripts/**`
- [ ] [[g]] {after d, f; gate} **Archive dialog and icons land.** The person merges the Archive dialog and the icons. This landing is safe after SAL-PL-96c: a Specialist that has set no icon shows its initial.
   - Read: account of SAL-PL-96d
   - Read: account of SAL-PL-96e
   - Read: account of SAL-PL-96f
- [ ] [[h]] {after g; human} **Try the plane on desktop and phone.** On your own repositories, on a desktop and on your phone, open the plane. See whether each kind of thing is where you expect it, whether a Specialist can be pressed on the phone, whether the Archive control finds a finished task, an ended plan and a task you put away, whether Back closes the dialog on the phone, and whether the Specialists show the icons they chose.
