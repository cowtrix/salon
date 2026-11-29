# A bar for everything, a clearer plane, and archived tasks

Status: built 2026-11-26 at commit 7dab2b7; code by the author (Fable), tests by a helper
(Sonnet) with thirty mutations. Checked once by Opus at 7dab2b7: A1 to A5, B1, B2, C1 to
C3, C5, D2, D3, D5 and E1 verified; A6, C4, D1 and D4 partial. Sections F and G were added
after that check and the human's second round of feedback. Checked again by Opus at
4358ab6: F1 to F7, G1 and G2 verified, and with them A6, C4, D1 and D4; G3 partial, for a
missing repository that no longer looked missing on the plane and a column squeezed by a
Desk that cannot be talked to. Both are mended and G3 waits on a third check, with E3,
which is the human's. The plan was not read cold before it was built.

## Goal

The human, 2026-11-26, after using the plane of `plane_second_pass_plan.md`:

> UI, Generally:
> - A universal search/command/chat input bar at the top of the screen. Similar to claude
>   code, commands can be dispatched by starting a message with `/`. Messages that don't
>   start as that should be consider an input to the "closest" agent to the active selection
>   (also shown explicitly)
>
> Canvas:
> - Increase max zoom out distance
> - Repository container should be circular
> - Unclear what individual icons represent. We can see 2 purple triangles and a smaller red
>   cross - why is the red cross smaller?
> - Zoom in detailed view: Not bad ion terms of placement, but state arrows are overlapping.
>   Let's offset arc start by index perhaps?
> - Clicking on the canvas shouldn't deselect the current node - that should be done by
>   zooming out, or by a "Close" control in the right panel (can just be an X)
>
> Task inspector panel (on right):
> - At top, show breadcrumbs as we select down hierarchy
>
> Tasks, generally:
> - Allow archiving, which removes from view unless explicitly searched for

## Design

### The bar

- One input in the page's header, on every page. Text that starts with `/` is a command;
  anything else is a message to the **listener**: the nearest thing to the selection that
  may be talked to. That is the selected thing itself; for a task its own agent; otherwise
  the nearest thing it sits inside that may be talked to, and last the repository's Desk.
  The bar names the listener beside the input before anything is sent, and says so when
  there is none.
- Typing `/` lists the commands, narrowed as more is typed:
  `/find <words>` lists what matches, archived tasks among them, and goes to the one picked;
  `/archive` archives the task the selection is in; `/unarchive <words>` lists archived
  tasks that match and brings back the one picked; `/view <name>` changes skin; `/close`
  selects nothing; `/help` lists the commands.
- What a line of text means is worked out by code that touches no page (`Bar`), and who
  listens by the session (`WorldSession.Listener`), so both are the same under every skin.

### The plane

- The view may zoom out until the whole picture is a third of the window.
- A repository's region is drawn as a circle that holds everything of the repository.
- A key in a corner of the plane names every sign and every kind of mark, and says that a
  small mark at the bottom of a region is a finished task. That is why the red cross was
  smaller: it was a finished task that had failed.
- Links between the same two marks no longer lie on one another: each one of a pair bends
  further than the last, and leaves and arrives at its own point on the mark's edge.
- A press on the empty plane no longer clears the selection. The selection is cleared by
  the column's Close, by Escape, or by zooming out: when the person zooms out until the
  selected thing would fit the view twice over, the selection steps out to what holds it
  that is not also that small, and to nothing from a repository. The view is not moved.

### The column

- At its top, the way down to what is selected: repository, task, agent, attempt, each a
  button that selects it. Beside it a Close, shown while something is selected.

### Archived tasks

- A task that is not running may be archived, and brought back. An archived task is in no
  list, no count and no skin; it is found by `/find` and by its own address, where it says
  that it is archived.
- Which tasks are archived is this machine's fact about its view, not the repository's: it
  is kept in `archived.json` in salon's data folder, by repository folder and task id.
  Nothing in a repository is written.
- The task feed gives archived tasks apart from the rest, so everything that reads the rest
  leaves them out without knowing of them.

## Steps

### A. The plane

- [x] A1. The furthest zoom out shows the whole picture at a third of the window.
- [x] A2. Each region is drawn as a circle, and every mark of the repository lies inside it.
- [x] A3. The plane carries a key naming each state's sign and each kind's mark, and saying
  what a small task mark is.
- [x] A4. Two links between the same two marks have different paths, starting and ending at
  different points.
- [x] A5. A press on the plane that is on no mark leaves the selection as it was.
- [x] A6. When the view comes to rest zoomed out, with the selected thing fitting it at
  least twice over, the selection steps out as the design says, and the script is not
  asked to move the view.

### B. The column

- [x] B1. The column shows the way down to the selection, each step selecting it.
- [x] B2. A Close control clears the selection, and is not there with nothing selected.

### C. The bar

- [x] C1. `Bar.Parse` tells a command from a message; `Bar.Matching` lists commands for
  what is typed; `Bar.Find` matches nodes and archived tasks by every word.
- [x] C2. `WorldSession.Listener` is the nearest thing that may be talked to, as designed.
- [x] C3. The bar is in the header of every page, names the listener, and sends a message
  to it; with no listener nothing is sent and it says so.
- [x] C4. Each command does what the design says, and an unknown one is refused by name.
- [x] C5. A found thing that is picked is gone to; an archived one opens its own page.

### D. Archived tasks

- [x] D1. `ArchivedTasks` keeps the list in the data folder, safely against another
  process changing it, and writes nothing elsewhere.
- [x] D2. The task feed gives archived tasks apart; the world, the lists and the counts
  hold none of them; `Find` still finds one.
- [x] D3. Archiving a running task is refused; archiving and bringing back are commands of
  the page, and the page that asked sees the change at once.
- [x] D4. A task's detail offers Archive; an archived task's page says so and offers to
  bring it back.
- [x] D5. The mock world archives and brings back in the same way.

### F. What the first check found

- [x] F1. The selection steps out only when the person turned the wheel: a glide to a
  repository from the sidebar, a glide that follows the focus, and a report left waiting
  from before a glide change nothing.
- [x] F2. Stepping out to nothing takes the focus out to the repository, so the task that
  was selected closes.
- [x] F3. A list of archived tasks that cannot be written is refused as a command's
  outcome, never as an error that ends the page.
- [x] F4. `/unarchive` with no words brings nothing back when Enter is pressed, and `/`
  alone lists the commands.
- [x] F5. A message is not sent to anyone but the listener the bar last named.
- [x] F6. The wheel and a press on the key do not move the plane.
- [x] F7. A found list keeps room for archived tasks, and a long repository name is cut.

### G. The human's second round, 2026-11-26

> - Archiving a task should return focus to the parent node (and in general the node
>   losing focus)
> - Input bar should be centered
> - Every repo should have a desk, always.

- [x] G1. When what is selected goes from the world, the selection falls to the nearest
  thing it sat inside that is still there, as the focus does; a link that goes leaves the
  node it started from.
- [x] G2. The bar is in the middle of the header.
- [x] G3. `WorldView.Of` gives every repository a Desk, which may not be talked to; the
  made-up world's own Desks stand in place of it. No repository's own mark is drawn on the
  plane.

The same round asked that agents name tasks and choose an icon, and for ways to act on a
task that waits. Both reach into the engine and are in `task_names_and_intervening_plan.md`.

### H. The step graph

The human, 2026-11-26: "Let's alter the step graph to run vertically".

- [x] H1. A task's steps are drawn one under another, each joined to the next by an arrow
  down; the ways back from a failed step run up the right-hand side, the longer further
  out. No two share a line, and ways back that are nested, chained or go to the same step
  do not cross. Two that overlap without one holding the other do cross, once.

### E. Close

- [x] E1. `design.md` and `CLAUDE.md` say what changed.
- [x] E2. A task summary with Friction.
- [ ] E3. (human) The bar, the key, the arrows and stepping out by zoom read right in a
  browser.

## Decisions by the author

Open to being overruled:

- Plain text is always a message; searching is the `/find` command. The bar does not guess.
- Zooming out steps the selection out when the selected thing would fit the view twice
  over. Escape still clears, for the keyboard.
- Archived tasks are kept per machine in the data folder, not in the repository and not in
  the task's log.
- A running task cannot be archived; one that waits on the human, or is stalled, can.
- The key is closed until asked for: open, it covered a third of a narrow plane.
- No `salon` terminal command for archiving yet.

## Known limits

- A turn of the wheel that interrupts a glide inward, and stops short of where the view
  was before the glide, does not step the selection out.
- The bar refuses a message when the listener has changed since the server last drew the
  bar. A drawing still on its way to the browser is not known of.
- With nothing selected the column shows the Desk, so a repository's folder and "Remove
  from salon" are reached through the Desk's "Repository" link, the first crumb, or the
  repository's row in the list.
- A repository with no tasks shows a Desk and nothing else; the list no longer says
  "Nothing here yet."
- Changing the list of archived tasks waits up to ten seconds for another process that
  holds it, on the page's own thread.

- The bar has no key that brings focus to it, and its lists are reached by Tab, not by the
  arrow keys.
- The selection outlives a change of page, so on a page that is no skin the listener is
  whoever was nearest the last selection. The bar names it all the same.
- `/archive` acts on the selection, not on a task whose own page is open; that page has its
  own control.
- Archived tasks are kept by the folder of their repository. A repository that is moved
  loses which of its tasks were archived.
- Zooming out from a part of a task steps past the task to the repository, since a task
  and its parts are fitted by the same rectangle.
- The script is still checked only as text.
