# Salon as a plane: tasks and agents drawn as a graph

Status: approved to proceed, 2026-11-25 (human: "Generally sounds good, we can proceed.
Let's be sure to commit as we go."). All nine questions are answered. Read cold once (Opus,
16 findings: buildable with changes) and revised from it; the revision, and the skin layer
added after it, have not been read cold.
Sections A to E were checked by Opus against commit 3b89e96 with 36 mutations of its own,
after two earlier rounds on A and B. Ticked on that check: A1 to A3, A7, all of B, C1 to
C3, C5, C6, C8 to C11, C13, D0 to D8, D10, D11 and E1. Partial then, fixed and tested
since, and waiting on one more look: A4 (the deleted tests and their reasons are now in
the task summary), C4 (a missing repository was told by colour alone), C7 (the test could
not tell the middle of the view from its corner), C12 (a node with no mark could hold the
focus with nothing standing for it), D9 (the full-width page lacked the conversation) and
D12 (the scan looked for fewer words than it claimed). A6 was observed by the author only:
26 of 26 slow tests. The same check found five bugs outside any step's wording, all fixed:
the script module broke for good on an element with no size; a selection made from the
column was not brought into view; an address naming another selection on the same page
was ignored; links could not be reached from the outline; the list page drew twice for
each change.

## Goal

The human, 2026-11-25: "Let's try to think about the representation of tasks and agents in a
more geometric way. We can imagine an infinite scrollable canvas with a graph network drawn
representing the state of salon. Selection of a project is moving to a particular grouping on
that plane. An agent is shown as a selectable dot, and within that task grouping if it belongs
to that task. Links are shown representing interactions - e.g. a conversation between an agent
and the Desk. Selecting an agent brings up a sidebar on the right, with more specific
form-type controls for deeper inspection and feedback. [...] I think it is core to the value
of the project."

When this plan is done:

- The page's main view is one plane that can be scrolled without limit and zoomed between
  stated bounds. Everything salon is doing on the machine is drawn on it.
- A repository is a region of the plane, laid out around its Desk. Choosing a repository in
  the left sidebar moves the view to its region.
- A task is a grouping inside its repository's region. An agent is a dot inside the grouping
  of the task it belongs to.
- A link between two things is an interaction between them: a hand-over, a review, a
  question to the human, a conversation.
- The right-hand column follows the selection: the conversation with a repository's Desk
  when nothing is selected, a task and the conversation with its user-facing agent, or the
  detail and controls of whatever else is selected.
- The plane can be driven by a made-up world as well as by the real one, so that it can be
  designed, shown and tested ahead of the engine.

## Why a made-up world comes first

Most of what the human describes does not exist in the engine yet:

| Thing on the plane | In the engine today |
|---|---|
| Repository, task | Yes |
| Step of a workflow, its attempts, its tool calls, token use | Yes |
| Gate waiting on the human | Yes |
| An agent as a thing with its own life | Partly: a step that runs on a provider has one agent per attempt |
| The Desk: a long-running orchestration agent per repository | No |
| Conversation between the human and a Desk, or a task's user-facing agent | No |
| Several agents at once in a task (swarm, `design.md` section 9) | No |
| Boards and messages between agents (section 9) | No |
| An agent spawning another (section 10) | No |
| Shortcodes for tasks and the rest (section 15) | No |

A plane fed only by today's engine would show a row of four dots per task and no links worth
drawing. So the first thing built is the model of the world the plane draws, and a made-up
world that fills every part of it. The plane is designed against that. The real feed then
fills as much of the same model as the engine can, and each later engine feature has a place
waiting for it on the page.

The made-up world is also the test data: a fixed, named scene gives the same picture every
time, which page tests and a human reviewer can both check.

## Not in this plan

- Building the Desk, conversation, boards, swarms, spawning or shortcodes in the engine.
  The plane shows them from the made-up world only. Each wants a plan of its own.
- Whether a task's shortcode replaces its dated id on disk.
- Stopping a running step from the page (`design.md` section 14, "Observed: running work was
  stopped by a slip", applies from the first control that can).
- Moving things on the plane by hand.
- A third skin. The building in cross-section is the example the seam is shaped for; it is
  not built here.
- Choosing a skin as a setting. The plane and the outline are two addresses.
- Where real conversations are kept, and anything else a real Desk needs.
- More than one tab open on the plane at once behaving as one.
- More than one human, or a view shared between machines.
- A phone layout for the plane.
- Quick back-and-forth iteration with the human as a workflow salon supports. The human
  raised it on 2026-11-25 while doing it by hand; it wants its own entry in `design.md`.

## Current state

- The page is Blazor, Interactive Server, in `Salon.UI`; `Salon.Host` serves it. Pages read
  `ITaskFeed` and send commands through `ITaskCommands`. `Salon.UI` references `Salon.Core`
  only and may not touch files, processes, the network or the clock.
- `TaskView` (in `Salon.Core`) folds a task's events into steps, attempts, tool calls and
  usage. It is the only model of a task the page has. Nothing in it is called an agent.
- A fast period on 2026-11-25, outside the process, changed the page: a left sidebar of
  repositories with generated icons, a folder picker in a dialog, "New task" in a dialog, a
  page per repository, and the rename of run to task throughout. That work was unverified
  when this plan was written, and left 51 page tests failing because they describe the old layout
  (46 in `Salon.UI.Tests`, 5 in `Salon.Host.Tests`). Its summary is
  `tasks/20261125-2200-fast-ux-pass/summary.md`. `plans/repository_picker_plan.md`
  describes a design that was replaced during it.
- The page carries no script file of its own today; the folder picker calls the browser's
  storage directly. Scroll and zoom will be the first script module. `design.md` section 13
  lists `use-js-interop` for exactly this.
- A preview server run from the source tree on its own data folder was used through the
  fast period, since an installed build only shows committed work.

## Design

### Two feeds, one source

The page keeps `ITaskFeed` and gains `IWorldFeed`. They are not rivals:

- `ITaskFeed` stays what it is: repositories, tasks as `TaskView`s, a task's change and
  records. The sidebar, the lists and the detail of a task, an agent, an attempt, a gate or
  a check go on reading it. The components that show those today take a `TaskView` or a
  `StepView` and are not rewritten.
- `IWorldFeed` gives the plane its picture: a `WorldView`, a change event, and the detail
  of the things `ITaskFeed` knows nothing about (a Desk, a board, a conversation).
- **One pure mapping** turns repositories and `TaskView`s into the nodes and links of a
  `WorldView`. The real world is that mapping applied to what `FolderTaskFeed` already
  holds: no second reading of the task folders. The made-up world is the same mapping
  applied to made-up tasks, plus the nodes and links no task can give yet.
- So a node that stands for a task or a part of one carries the repository key, task id
  and step id that find it in `ITaskFeed`.

### State, interaction and skin

The human, 2026-11-25: "In building this rendering and interaction layer, especially in
reference to the maintained list and form method of navigation, we should try to implement
salon state rendering in an abstracted way so that later we can consider building some
other 'skin' for this. For instance, maybe we do something fun where we render state as a
pixel art cross section of a building, with each floor a task, and the internal agents
represented by little characters."

So the page is in three layers, and only the last knows what anything looks like:

- **State**: the `WorldView` and the task feed. What exists, what state it is in, what is
  inside what, what is linked to what.
- **Interaction**: one small model for the page, `WorldSession`, pure and tested without a
  picture. It holds what is selected, what has focus, what is opened out, and which
  repository is current. It answers what a skin may ask: the children of a node, the next
  and previous among its siblings, what a selection shows in the column, what may be
  talked to. Keyboard movement is defined here, by structure and not by where things are
  drawn: next and previous sibling, into a node's children, out to its parent. The
  sidebar, the right-hand column, the dialogs and the page's addresses belong to this
  layer and are the same under every skin.
- **Skin**: a way of drawing the state and of telling the session what the person did. A
  skin is a component that is given the world and the session. It must draw every node the
  session says is in view or give a way to reach it, mark the selection and the focus,
  give each thing a spoken name, and report select, open out and focus. Where things go,
  what they look like, whether there is zoom, and any script are the skin's own.

Two skins are built here, and the second is the proof that the seam is real:

- **The plane**: the radial picture described below. Its layout, rings, slots, zoom bands,
  marks and script are the plane's and nothing outside it depends on them.
- **The outline**: the "list and form" way in. The same world as nested lists: repositories,
  their Desks and tasks, a task's parts. It replaces today's two task lists, so that
  everything on the plane, Desks and boards included, can be reached without a picture.

A third skin, such as the building in cross-section with a floor per task, would be a new
component and a new stylesheet, with no change to state, interaction or the column.

### The world model

`WorldView`, a pure model in `Salon.Core` beside `TaskView`. It holds what the plane draws
and nothing about where to draw it.

- **Node.** An id, an optional address, a kind, a label, a state, a progress (done of
  total, or none), the node it sits inside (if any), whether the human may talk to it, and
  when it last changed. Kinds:
  - *repository*: a region.
  - *desk*: a repository's long-running orchestration agent. One per repository, at the
    centre of its region. The human may talk to it.
  - *task*: a grouping inside a repository.
  - *agent*: a dot, one job given to an agent, however many tries it takes. Sits inside a
    task. A task's user-facing agent may be talked to; an isolated one (a reviewer) may not.
  - *attempt*: one try at an agent's job. Sits inside its agent and is drawn only when the
    agent is opened out.
  - *gate*: a point where the human decides. Sits inside a task.
  - *check*: a step salon runs itself (build, tests). Sits inside a task.
  - *board*: a place agents talk to each other. Sits inside a repository or a task.
  There is no node for the human. Something that waits on the human says so in its state
  and carries the sign for it; a conversation with the human is in the column, not a line
  on the plane.
- **Id.** `<repository key>/<task id>/<step id>/<attempt>` as far down as the thing goes,
  and `<repository key>/@desk`, `<repository key>/@board/<name>`; no task id may begin
  with `@`. Unique on the machine and
  stable for the life of the thing, so a selection survives every refresh.
- **Address.** The one agreed way to refer to a thing (`design.md` section 15, as the human
  restated it on 2026-11-25). Set only for kinds that have one: a task and a Desk have a
  shortcode of their own (`SAL-TK-0042`); a part of a task is addressed beneath it
  (`SAL-TK-0042/implement`, `SAL-TK-0042/implement/2`). A repository and a board have none
  yet. A link has none and is named by its ends. A real task's address is its dated id
  until the engine mints shortcodes. Section 15's kind `ST`, a plan step, is not a thing on
  the plane and is untouched.
- **Link.** Two node ids, a kind, a direction, a state (live, done, waiting, refused), a
  count and a last-changed time. Kinds to begin with: *hands over to* (the workflow's
  order), *reviews*, *sends back* (a failed review returning work to its author, with how
  many times of how many allowed), *talks to* (an agent and a Desk, agents on a board),
  *spawned*.
- **Detail** is not in `WorldView`. For task things the column reads `ITaskFeed`. For a
  Desk, a board or a conversation it asks `IWorldFeed` by node id and gets a typed record:
  `DeskDetail`, `BoardDetail`, `Conversation` (messages with who, when and text).

`ITaskCommands` stays as the way back and gains one command, sending a message to a node.
In the real world nothing can be talked to yet: no node says it may be, and the command
refuses. A host with no commands draws no message box at all, as it draws no buttons now.

### The Desk and conversation

From the human's answer to question 8:

- Each repository has one Desk: a long-running orchestration agent, the only one of its
  kind there.
- The human talks to a repository's Desk about that repository: what to do next, what is
  going on, starting work.
- The human talks straight to a task's own user-facing agent about that task: questions and
  answers, refining its plan. Those exchanges do not pass through the Desk and are not in
  its context.
- So there are several conversations, one per Desk and one per task that has a user-facing
  agent. Each is kept.
- An isolated agent cannot be talked to (`design.md` section 3). The human can watch it.

"Desk" now names two things: this orchestration agent, and section 16's registrar of
addresses. Section 16 says the registrar is code, and that its clerk has a fresh context
and is outside the requester's lineage; a long-running agent the human talks to is neither.
Whether the two are one thing, or the registrar is something the Desk uses, is not settled
here.

### The made-up world

`Salon.Mock`, a project of its own. It is pure: scenes and their changes over time, with no
file, process, network or clock, and the same scan that holds `Salon.Core` and `Salon.UI`
to that is run on it. The host does not reference it; the program chooses which feeds to
hand the host. It ships inside an installed build like the rest of the program, and an
installed build refuses to serve it.

- A **scene** is a named, fixed world: "one quiet task", "a review loop", "a swarm of five
  with a board", "three repositories, twelve tasks, one waiting on you", "an agent asking
  the Desk for a concept", "a repository with sixty finished tasks", "one repository,
  thirty live tasks of mixed size", "fifty live tasks and three hundred agents".
- A scene's tasks are made as real tasks are: lists of events, folded by `TaskView`. So a
  made-up task opens in the same components as a real one, with a transcript, tool calls
  and a change.
- A scene can **play**: timed changes applied to the world, so that arrival, links lighting
  up, a task finishing and moving outward, and a reply arriving can be designed and
  tested. Time comes from the caller; the scene reads no clock and starts no timer.
- Under a scene the whole page is made up. The scene gives `ITaskFeed`, `IWorldFeed`,
  `ITaskCommands` and `IFolders`: starting a task adds a made-up one, deciding a gate moves
  it on, a message gets a canned reply, and the folder picker walks a made-up tree. The
  real commands and the real folders are not registered.
- A scene for a part of the design that is still a proposal is marked as one, and the page
  says so while it is shown.
- `salon serve --mock <scene>`, on the source-tree build only. It needs `SALON_HOME` like
  any source-tree server, holds that folder's server lock, and listens on port 5141 unless
  told, so that it never meets the installed server's port.

### The plane

**Drawing.** SVG, written by Blazor components from a `WorldView` and a layout (ruled by
the human, question 3).

**Who owns the view.** One script module owns scrolling and zooming and nothing else.

- Blazor renders an outer `<svg>` and inside it one group that holds everything. The script
  moves that group with a style it sets itself. Blazor never writes that style, so a
  re-render cannot undo the view.
- The script tells the page where the view is when it comes to rest, not on every wheel
  tick: the rectangle in view and the zoom. From that the page works out the zoom band and
  which repository's region is under the middle of the view.
- The page tells the script "move to this rectangle" for the sidebar, for a selection that
  is out of view, and for keyboard focus that lands out of view.
- A drag that ends on a node does not select it; the script swallows that click.
- The plane is not prerendered. It is drawn once the page is live, with the view its
  address asks for, so there is no jump from a first picture to a second.
- The script keeps the view in the tab's own storage, so a reload or a lost connection
  comes back to the same place.
- Zoom has stated bounds: out until every region fits, in until one task fills the view.

**Layout** is a pure function, in `Salon.UI`, from a `WorldView` to positions and sizes. It
is worked out, not simulated, and the human does not move things (question 4). The same
world always gives the same picture.

- **Regions are cells of one fixed size**, placed in the order of the list of repositories.
  A region does not grow, so nothing a repository does moves its neighbours. Adding or
  removing a repository does move the regions after it.
- **A Desk is at the centre of its region.** In the real world, until there is a Desk, the
  centre holds the repository's own mark.
- **Live tasks sit in slots on rings around the Desk** (question 6). A slot is a fixed
  place of a fixed size. A task takes the lowest free slot when it is first seen and keeps
  it until it finishes; no other task moves when one starts or finishes. There are three
  rings of 8, 16 and 24 slots. A region with more than 48 live tasks shows the rest as one
  "more" mark that opens the list.
- **A task is live until it is finished.** Running, waiting at a gate, escalated and over
  budget are all live. A running task that nothing is driving is live and carries a sign
  that it has stalled.
- **Finished tasks sit in a band of twenty small marks** outside the rings. A task that
  finishes moves once, visibly, into the band, taking the place of the oldest mark there,
  which folds into the region's "earlier" mark. No other mark moves. "Earlier" opens the
  list.
- **Inside a task's slot**, its agents, checks and gates are placed in the workflow's
  order. A task with more parts than fit at full size draws them smaller.
- **Opening out is drawn over the picture, not in it.** An agent's attempts appear around
  it, above whatever is beside it, and move nothing. The rule that nothing overlaps does
  not apply to what is opened out. The same holds for anything later that has parts.

**What is drawn at each zoom.** Three bands, with the zoom at which each begins stated in
the layout:

| Band | Drawn |
|---|---|
| Far | Regions, each with its repository's mark and a count of what waits on the human |
| Middle | Desks; each task as one mark; the finished band; "earlier" and "more" |
| Near | Inside each task: agents, checks, gates and links, with labels |

Only what a band draws is on the page, which is what keeps a large world light.

**State is drawn, not written.** The human, 2026-11-25: "We might also consider showing
task progress and state in our 'dot' object by colour and icon." Every mark carries three
things without a word of text:

- *colour* for state, the colours the badges use now: running, waiting on the human,
  passed, failed, escalated;
- *an icon* inside the mark for what it is or what it needs: an agent's role, a gate, a
  check, a Desk, and over any of them a sign that it waits on the human or has stalled.
  State is never carried by colour alone;
- *progress* as a ring around the mark: for a task, the share of its steps that are done;
  for an agent at work, a ring that turns, since how far along it is cannot be known.

A finished task's small mark keeps its colour and icon. Running also pulses. Nothing moves
or pulses for a person whose system asks for reduced motion; the finished task is simply
in its new place.

**Keeping up with change.** The real feed can change twice a second.

- The page listens to a feed once, not once in the layout and again in the page.
- A layout is worked out once for a `WorldView` and kept with it.
- Each mark is its own component, keyed by its node's id, and draws again only when its
  node or its place has changed.
- A mark that moves keeps its element and is moved by a style, so the browser can animate
  it.

**Selection.** One thing at a time. It is in the page's address, replacing the entry in
the browser's history, so Back leaves the plane and does not walk through every click. Esc
clears it, unless the caret is in a message box.

**Keyboard and screen readers.**

- One mark in the plane takes Tab. Arrow keys move to the next and previous sibling,
  Enter goes into a node's children and Esc comes out to its parent, as the session
  defines for every skin, so hundreds of marks are not a hundred Tab stops.
- Moving focus draws what it lands on if the zoom band would have left it out, and moves
  the view to it.
- Every mark has a spoken name giving its kind, label and state, from the session.
- The outline is the other way in, and holds everything the plane does.

### Addresses of the page

| Address | Shows |
|---|---|
| `/` | Leads to the skin the person last chose, the plane at first; `?at=` is carried |
| `/plane` | The plane |
| `/plane?at=<node id>` | The plane with that thing selected |
| `/list` | The outline of the whole world; `?at=` selects as on the plane |
| `/r/<key>` | The outline of one repository |
| `/r/<key>/tasks/<task id>` | One task's detail at full width: what the column shows for it |

The human, 2026-11-26: "We should consider `/` to direct the user to the selected skin, not
necessarily the plane." So each skin has an address of its own and `/` is none of them. The
skins are one list in the interaction layer (name, address, label); the one last opened is
kept in the browser's own storage, and `/` replaces itself with it once the page is live. A
third skin is one more entry in that list.

`/r/<key>/tasks/<task id>` stays. A list's links lead there, so a person using the lists
never needs the plane. It is the column's task detail given the whole page, not a second
page to keep in step.

### The outline

The second way in (question 2), as a skin of its own, with one switch between plane and
outline that keeps the selection. Repositories are sections; under each, its Desk, what
waits on the human, its live tasks and its finished ones, each task opening to its parts.
It has the same right-hand column. The "earlier" and "more" marks of a region on the plane
open that repository's outline. Today's two lists of tasks become this.

### The right-hand column

One column that follows the selection (question 9). It does not cover the selected thing.
It has two widths, a narrow one beside the plane and a wide one for reading, and a link to
the full-width address for a task.

| Selected | Shown | Controls |
|---|---|---|
| Nothing; the view is over a repository with a Desk | The conversation with that Desk | Message the Desk; new task |
| Nothing; no Desk there | The repository: path, tasks by state | New task; remove from salon |
| Repository | Path, tasks by state | New task; remove from salon |
| Desk | What it is doing; the conversation | Message it |
| Task | Description, state, why it stopped (escalation reason, budget used), a warning when nothing is driving it and how to resume, a warning when its log cannot be read, workflow, branch, base and head commits, tokens against budget, summary and outcome records; below, the conversation with its user-facing agent when it has one | Message that agent |
| Agent | Role, model, attempts, what it is doing, transcript, tool calls, files touched, tokens, how many times work was sent back to it; a conversation only when it may be talked to | Message it, when it may be talked to |
| Attempt | That try's transcript, tool calls and result | None |
| Gate | What is being decided, the change, the checks | Approve; reject with a reason |
| Check | Command, result, output | None |
| Board | Messages | None in this plan |
| Link | The interaction: hand-over, review verdict, times sent back, messages | None |

A control the feed cannot carry out is not drawn. The absence of a message box on an
isolated agent is how the isolation rule is seen.

## Steps

Steps marked (human) need the human at a browser or an install and cannot be checked by an
agent reading code.

### A. Close the fast period

- [x] A1. The fast period has a task summary with a Friction section, saying what was built
  outside the process and what was not checked.
- [x] A2. `plans/page_pass_plan.md` states what the fast period built as steps that can be
  checked: the sidebar, repository icons, the folder picker, the two dialogs, the
  repository page, and the rename with its moved and rewritten files.
  `plans/repository_picker_plan.md` points to it.
- [x] A3. Tests describe what is kept as it now is: the sidebar, repository icons, the
  folder picker, the two dialogs, the lists and the repository page.
- [ ] A4. The task page's tests pass against the present page. Tests of things that are
  gone are deleted, each with its reason recorded.
- [x] A5. `dotnet test --filter "Speed!=slow"` passes in every project.
- [ ] A6. `dotnet test tests/Salon.Host.Tests --filter "Speed=slow"` passes; it covers the
  installer, the launcher and the hand-over, which the rename touched.
- [x] A7. No process is left after the tests.
- [x] A8. Every step of `plans/page_pass_plan.md` is checked by a fresh agent on another
  model.
- [x] A9. `design.md` section 11 says that the page can list the folders of the machine,
  beside what it already says a local program can do through the page.

### B. The world model and the made-up world

- [x] B1. `WorldView` in `Salon.Core`: nodes with the fields and kinds above, links with
  the kinds above, ids in the stated form; no I/O.
- [x] B2. The mapping from repositories and `TaskView`s to nodes and links, pure and
  tested: a node per step by kind, attempts beneath an agent, *hands over to*, *reviews*
  and *sends back* links, live against finished as defined, stalled when nothing drives a
  running task.
- [x] B2a. `WorldSession` in `Salon.UI`, pure: selection, focus, what is opened out, the
  current repository; children, siblings and parent of a node in a stated order; a spoken
  name for each node. Tested without any component.
- [x] B3. `IWorldFeed` in `Salon.UI`, with `DeskDetail`, `BoardDetail` and `Conversation`.
  `ITaskCommands` has the message command. `Salon.UI` still passes its scan.
- [x] B4. `Salon.Mock` exists, is referenced by the program and the tests and not by the
  host, and passes the same scan as `Salon.Core`.
- [x] B5. Each named scene is the same on every load, and its tasks are folded from events
  by `TaskView`.
- [x] B6. A scene plays from a caller's clock: the same readings give the same worlds.
- [x] B7. Under a scene, starting a task, deciding a gate and sending a message change the
  made-up world and nothing else; a message to a node that may not be talked to is
  refused.
- [x] B8. `salon serve --mock <scene>` serves the scene on port 5141 unless told; the real
  commands and the real folders are not registered; an installed build refuses it; an
  unknown scene is named with the scenes there are.
- [x] B9. Every node kind, link kind and state appears in at least one scene. Every task
  and Desk in a scene has a shortcode; every part of a task has an address beneath its
  task's.

### C. The plane

- [x] C1. Layout, pure, in `Salon.UI`: the same world gives the same layout; regions are
  one size in the list's order; a Desk or repository mark is at each centre; no two slots,
  marks or regions overlap; every part of a task is inside its slot.
- [x] C2. Slots are kept: in the thirty-live-task scene, when one task starts, finishes or
  folds into "earlier", no other task's place changes. Past 48 live tasks there is a
  "more" mark; past twenty finished there is an "earlier" mark; sixty finished tasks give
  the same region size as none.
- [x] C3. The plane draws a scene: regions, Desks, tasks, agents, gates, checks and links.
  A test finds each node of the scene at the place the layout gives it.
- [ ] C4. Each mark shows state by colour and by icon; a task's mark shows the share of its
  steps done as a ring. A test tells every state in the scenes from every other by icon
  alone.
- [x] C5. The three zoom bands: given a band, only the kinds in its row of the table are on
  the page.
- [x] C6. The script module is loaded once the page is live and is given the plane's
  element. Scroll, zoom about the pointer, the zoom bounds, keeping the view in the tab's
  storage and swallowing the click after a drag are in the module. Blazor writes no
  position or scale on the group the module moves. A test sees the module asked for.
- [ ] C7. When the module reports a view, the page takes the band and the region under the
  middle from it; a test gives a report and sees both.
- [x] C8. Choosing a repository in the left sidebar asks the module to move to that
  region's rectangle from the layout.
- [x] C9. An agent's attempts open out when it is selected, or when the focus goes into
  it, and close again; no other mark's place changes.
- [x] C10. A change in the feed keeps the selection and asks the module for nothing but the
  picture's new size when that has changed. A task
  that finishes keeps its element and is given its new place by a style.
- [x] C11. A feed change draws again only the marks whose node or place changed, and the
  page listens to a feed once. A test counts renders.
- [ ] C12. Keyboard: one Tab stop; arrows between neighbours; Enter into a grouping and Esc
  out; focus on a mark the band leaves out draws it and asks the module to move to it.
  Every mark has a spoken name of kind, label and state.
- [x] C13. With reduced motion asked for, the stylesheet moves and pulses nothing.
- [ ] C14. (human) Scrolling, zooming and dragging feel right in a browser, and a drag does
  not select.
- [ ] C15. (human) The scene of fifty live tasks and three hundred agents, playing changes
  twice a second, scrolls and zooms without a visible stall on the human's machine.

### D. Selection and the right-hand column

- [x] D0. `/` leads to the skin last opened, the plane at first, carrying `?at=`; each
  skin has its own address and records that it was opened; the skins are one list.
- [x] D1. Selecting a node or link marks it and shows it in the column; `/plane?at=<node id>`
  opens with it selected; selecting replaces the history entry; Esc clears it, and does
  not while the caret is in a message box.
- [x] D2. With nothing selected, the column shows the Desk's conversation for the
  repository under the middle of the view, or the repository where there is no Desk.
- [x] D3. A test for each row of the column's table shows what that row says is shown.
- [x] D4. A message box is drawn only for a node that may be talked to and only when the
  host has commands; sending shows the message and the reply in that conversation and no
  other.
- [x] D5. Deciding a gate from the column sends the command the page sends today.
- [x] D6. The column has its narrow and its wide width, and a task's column links to its
  full-width address.
- [x] D7. The task page's components (step detail, change, records, budget, decide) are
  used by the column.
- [x] D8. Their tests pass against the column.
- [ ] D9. `/r/<key>/tasks/<task id>` shows the column's task detail at full width, and the
  separate task page is gone.
- [x] D10. The outline skin: `/list` shows every node of a scene as nested lists and
  `/r/<key>` one repository's; a switch goes between plane and outline keeping the
  selection; "earlier" and "more" open the repository's outline. Today's two task lists
  are gone.
- [x] D11. One set of interaction tests (select, clear, move focus by sibling, child and
  parent, open out, the column's content for each kind, the message box only where
  allowed) is run against the plane and against the outline, and passes for both.
- [ ] D12. Nothing outside the plane's own files names a ring, a slot, a zoom band or a
  position; a test scans for it.

### E. The real world

- [x] E1. The real `IWorldFeed` is the mapping of B2 over what `FolderTaskFeed` holds. It
  reads no file itself, and the host still passes its scan.
- [ ] E2. For a real task the column shows what the task page showed before D9; a test
  holds the two lists of content against each other.
- [ ] E3. (human) `salon serve` on an installed build opens on the plane.
- [ ] E4. (human) The human starts a task, watches it on the plane and decides its gate
  from the column.

### F. Close

- [ ] F1. `design.md` section 3 and section 11 describe the plane, the two feeds and the
  made-up world, and that a message to a Desk will carry the power to start work.
- [ ] F2. `design.md` section 15's premise is rewritten as the human restated it, with `TK`
  as the task.
- [ ] F3. `design.md` section 16 gains the Desk as a repository's orchestration agent and
  direct conversation with a task's user-facing agent, as a proposal, with the registrar
  and its clerk left as they are and the question of how the two relate recorded as open.
- [ ] F4. `CLAUDE.md` gives the page's addresses and how to serve a made-up world.
- [ ] F5. A task summary with Friction.

## Questions and answers

1. **What is an agent's dot?** In the engine an agent lives for one attempt of one step. A
   step that fails review and is tried again has had two agents.

   Answered 2026-11-25, human: "1 is fine here", of the option "a dot per step". A dot is
   one job given to an agent, however many tries it takes. Agents that are not a workflow
   step (swarm members, spawned agents) are each a dot for their own job.

   Changed 2026-11-25, human, on answering question 3: "I think this leads credence to
   option 3 of our first question, so that we show detail on demand, which also fits with
   our progressive disclosure goals". Option 3 as it was put: "A dot per step that fans
   out on demand. One dot as in the first option; selecting it, or zooming in close, opens
   its attempts as small dots around it." So: a dot per job, opening out into its attempts.
   Making "opening out" a general rule for anything with parts is the author's extension.

2. **Does the plane replace the list pages, or sit beside them?**

   Answered 2026-11-25, human: "Yes 1 sounds good", of the option "the plane is the main
   view; lists remain as a second way in". The plane opens at `/`. A plain list of the same
   world stays at its own address with one switch between the two. The separate task page
   goes: its content moves into the column, which can widen for a transcript or a change.

3. **Drawing technology** (juncture): SVG written by Blazor with a small script for the
   view; or a canvas drawn entirely by script; or a graph library.

   Ruled 2026-11-25, human: "1", SVG written by Blazor with one small script for the view.

4. **May the human move things on the plane, and is that kept?**

   Answered 2026-11-25, human: "Let's go with 1", no moving; the layout decides. With it:
   "consider a radial layout with the Desk at the center", and "we want a 'chat' with our
   user-facing agent (did that end up all consolidated to the Desk?) that is persistent,
   that can be on the right side of the screen". These became questions 8 and 9.

5. **Are node ids the addresses of `design.md` section 15, and what of its kind "Task"?**

   The author put this to the human as "addresses are for things that have no good name of
   their own", after section 15's "Only address what lacks a good address already". The
   human, 2026-11-25: "This concept is maybe wider than is phrased here [...] this is not
   the domain. This is for general concept addressability in a recognizable and uniform
   shortcode. There might be a good name for a concept - but the issue is there might be
   *several* good names for a concept, and uniformity of definition is important for
   agentic collaborative processes." So the premise of section 15 is wrong as written and
   is to be rewritten: an address is the one agreed way to refer to a thing, whether or
   not it has other names.

   Answered 2026-11-25, human: "1 is good here", of the option "things that are referred
   to get their own shortcode; their parts are addressed beneath them". Own shortcode:
   task (`TK`, which is the task of this page; no separate "request" kind), concept,
   interface, decision, finding, question, resource, and each repository's Desk. Parts of
   a task hang off its shortcode: `SAL-TK-0042/implement`, `SAL-TK-0042/implement/2`. A
   link has no address and is named by its ends. Every node in the model has an address
   field in this shape; the made-up world fills it for every kind; the real feed shows a
   task's dated id until the engine mints shortcodes. The allocator, and whether a task's
   shortcode replaces its dated id on disk, belong to a plan of their own.

6. **What happens to finished tasks on the plane, and what does distance mean?**

   Answered 2026-11-25, human: "1 is good here", of the option "distance is liveness".
   Running and waiting tasks sit in the inner ring beside the Desk. A finished task moves
   once, visibly, to an outer ring and shrinks to a small mark that can still be selected.
   Past the most recent finished tasks (twenty, to be tuned) the rest fold into one
   "earlier" mark per repository, which opens the list. A region's size does not grow with
   the repository's age.

7. **The 51 failing page tests of the fast period** (juncture).

   Ruled 2026-11-25, human: "1 is good here", of the option "rewrite the tests for
   everything that is kept; carry the task page's tests over when its parts move". Tests
   of the sidebar, icons, picker, dialogs, lists and repository page are written now. The
   task page's tests are fixed only enough to pass and move with its components in
   section D. Tests of things that are gone are deleted.

8. **What is at the centre, and who does the human chat with?** `design.md` did not join
   these: section 16's Desk was a registrar with no conversation, and section 3 had chat
   "with the user-facing step only".

   Answered 2026-11-25, human: "I think there is a middle ground here. We want long-running
   singleton orchestration agents for each repo, and thinking about it, the Desk is sort of
   a repo-centric concept. But we don't want the orchestrator to be the middle-man between
   user and specific task QA, plan refinement, etc - this just pollutes that context
   window." The author's reading is under "The Desk and conversation" above, was put to
   the human on 2026-11-25, and was not corrected. Two things in it are the author's and
   not the human's words: that the machine has no centre, and what becomes of section 16's
   registrar. The second is left open.

9. **How the right side is shared** between a chat that is always there and the detail of
   whatever is selected.

   Answered 2026-11-25, human: "1 sounds reasonable here", of the option "one right-hand
   column that follows the selection". With nothing selected in a repository the column is
   the chat with its Desk. A selected task shows its state and, below, the conversation
   with its user-facing agent. Anything that may not be talked to shows detail and controls
   and no chat box. Esc clears the selection and returns to the Desk.

## Decisions by the author

Made in revising after the cold read, and open to being overruled:

- `ITaskFeed` stays and `IWorldFeed` is added beside it; one pure mapping serves the real
  world and the made-up one. The other course, replacing `ITaskFeed`, would rewrite every
  component that shows a task.
- Under a scene the whole page is made up, commands and folders included.
- The made-up world is a first-class part of the product's source and is kept after the
  real feed exists. It ships in an installed build, which refuses to serve it.
- There is no node for the human. Waiting on the human is a sign on a mark.
- The list way in becomes a skin, the outline, holding the whole world, in place of
  today's two lists of tasks. The human asked for the abstraction "especially in reference
  to the maintained list"; making the list itself the second skin is the author's step.
- Keyboard movement is by structure (sibling, child, parent), the same in every skin, and
  not by what is nearest in the picture.
- Regions are one fixed size, with 48 slots for live tasks and twenty marks for finished
  ones; what does not fit is behind "more" and "earlier".
- A task keeps its slot while live. Only the task that finishes moves.
- What is opened out is drawn over the picture and may cover its neighbours.
- `WorldView` is in `Salon.Core`; the layout, which knows sizes, is in `Salon.UI`.
- A node says whether it may be talked to; the page does not work it out from the kind.
- A task's detail keeps a full-width address, so the lists stand on their own. The human's
  answer to question 2 said the separate task page goes; what stays is the column's own
  content at full width.
- Selection replaces the browser's history entry.
- A scene serves on port 5141.

Made while building section B, put to the human on 2026-11-25 and agreed ("Those choices
are fine, continue"):

- A Desk's shortcode has the kind `DK` (`DEM-DK-0001`). Section 15 has no kind for a Desk.
- A swarm's workers are under way at once in the made-up world, though the engine runs
  steps in order today.
- A task started under a scene plays to its gate, one beat every two seconds.

Made while building section B and not put to the human:

- Scenes are named by slugs (`three-repositories`), with the plan's wording as their
  description.
- `Salon.Mock` references `Salon.UI` for the feeds it stands in for, and its tests are in
  `Salon.UI.Tests`.
- A link is selected by an id made of its ends and its kind.
- The mapping draws a *hands over to* link between each step and the next, so a swarm's
  workers are joined in a chain as well as to their plan.

## Known limits

- The made-up world runs ahead of `design.md`: the Desk as an orchestration agent, direct
  conversation with a task's agent, boards, swarms and shortcodes are shown before the
  engine has them and before their plans exist. Their scenes are marked as proposals. A
  scene is still likely to be read as the design of those things; it is not.
- The reading of question 8 was put to the human and not corrected, which is weaker than
  agreed. It is to be looked at again when the Desk gets a plan.
- A repository with more than 48 live tasks cannot show them all on the plane.
- Adding or removing a repository moves the regions after it.
- Two tabs each have their own view and selection.
- A repository's page listens to the task feed itself as well as through the frame, so that
  it notices its repository being added or removed; a change there draws its outline twice.
- A skin is a component, not a plug-in: adding one means building salon again.
- Two skins are a thin proof of a seam. A third, unlike both, may still find something the
  session assumed.
- No test drives a browser. What the script does is checked by the human (C14, C15).
- SVG is expected to hold some hundreds of marks on the page at once. The zoom bands keep
  the count down; C15 is the check that says when that is not enough.
- Old addresses of the list pages (`/` as the list of all tasks) are not redirected.
- From the fast period: nothing reads the old names, so task folders under
  `docs/salon/runs/` in any other repository, and tasks begun by a build from before the
  rename, are not shown or continued by this one. On this machine only salon's own
  repository had any.
