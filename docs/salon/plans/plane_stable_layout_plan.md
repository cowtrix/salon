# The plane, stable: every node keeps a continuous position

## Why

The user, 2026-11-30, of the plane view:

> "we should review our plane code so that nodes have a continuous position. Currently, zooming in and out and changing node focus can shift the position of nodes, which is a poor pattern."

`plane_second_pass_plan.md` chose the opposite on purpose ("Kept slots and the limit of 48 go",
"opening a task moves its neighbours") so that the picture would fit what is in it. The user now
asks for the other thing: a node that has been seen stays where it is seen, whatever is opened,
selected, focused or in view. This plan reverses that decision and says what it costs.

It also reverses a decision of `design.md` (`:213-217`): "There are no kept slots", "An opened
task takes a wider share for its parts and its neighbours move aside", and "The layout is still
worked out, never simulated, and keeps no history: things move when a task arrives, finishes or
is opened." Under this plan the plane keeps a small state between renders (slots, finish serials,
a high-water ring), so it does keep history, though of that state only, and an opened task no
longer moves its neighbours. Step G2 corrects `design.md` to say so.

## Decided

Nothing yet beyond the user's statement above. The shape below is the author's and is open to
the user; the Open section gives a lean for each point.

## What the code shows

Read in `src/Salon.UI/Plane/PlaneLayout.cs`, `Plane.razor`, `src/Salon.UI/WorldSession.cs` and
`src/Salon.UI/wwwroot/salon.css`. Line numbers are of the commit this plan was written against.
The Desk's account was checked point by point; where it is corrected or added to, that is said.

### What makes a node move

1. **The layout takes what is opened.** `PlaneLayout.Of(world, opened)` (`PlaneLayout.cs:118`)
   gives every repository to `Place` (`:157`), which uses `opened` to decide which tasks are
   fanned. `Plane.OnParametersSet` (`Plane.razor:106-122`) builds the list of opened tasks and
   agents (`:109`, only nodes of kind Task or Agent), and lays out again when it differs from the
   last (`:110-117`). So opening or closing a task re-lays-out the plane. Confirmed.

2. **An opened task takes a share of the circle, and the others close up.** `Fan` (`:318-349`)
   gives an opened task a `Cone` whose width is the angle that holds its parts. In `Place`,
   `Angle(along)` (`:227`) is the start plus `along` plus the widths of every cone whose `At` is
   at or before it, so every live task after an opened one is turned round the ring by that
   width, and the free angle is the circle less the finished wedge less all the cones
   (`:208`). Confirmed. The comment at `:181-182` says opening one "changes no other's ring". That
   is true only of the ring index (see 3); angle and radius do change.

3. **Radius changes too.** When a ring is too tight, `first` is multiplied by 1.15 (`:219`) up to
   40 times (`:195`, `:213`) and every live task stands at `first + ring * RingStep` (`:241`).
   So opening one task can push every live task outward. This happens only while a cone exists
   (`:213`: it stops at once when none is opened). Confirmed, with that condition.

4. **An opened live task jumps to the first ring.** Not on the Desk's list. `Fan` puts the task
   itself at `(first, 0)` (`:320`) and `Turned` rotates the whole fan (`:234`, `:351`), so an
   opened task stands at radius `first` whatever ring it stood on closed (a task on ring 2 closes
   to `first + 2 * RingStep`). It moves in radius as well as in angle.

5. **The finished wedge depends on what is opened.** `small` is the shown finished tasks that
   are not opened (`:178`), and `smallCount` adds one for the "earlier" mark (`:179`).
   `Wedge(smallCount, first)` (`:300`, used at `:183` and `:207`) and the arcs
   (`WedgeArcs`, `:302`: 1 arc to 4 marks, 2 to 10, else 3) follow that count. So opening a
   finished task changes the wedge, the free angle, and, through `Rings` (`:183`, `:277`), may
   change how many live tasks stand on each ring. This also contradicts the comment at
   `:181-182`: the ring assignment is "settled as if none were opened" only for the live tasks.
   Confirmed, and worse than the Desk said.

6. **The finished marks themselves are not stable.** Not on the Desk's list. Finished tasks are
   ordered newest first (`:173-175`) and take places in that order on the arcs
   (`:253-269`), with the number per arc taken from `smallCount`. A task finishing becomes
   index 0 and every finished mark shifts by one place, and the arc a mark is on changes when the
   count crosses 4 or 10.

7. **A live task's place depends on how many live tasks there are.** `(place + 0.5) /
   whole[ring]` (`:187`) is the share of the free angle, and `Rings(live.Count, ...)` (`:277-297`)
   splits the tasks over rings by count, filling evenly, oldest innermost. A task starting or
   finishing changes `live.Count`, so it can change every other task's ring and angle.
   Confirmed.

8. **A region's size depends on its extent.** `Place` returns `Half` as the greater of half of
   `SmallestRegion` and the furthest mark plus `RegionMargin` (`:272-273`). `Of` places regions
   `RegionsAcross` (4) to a row from each other's sizes (`:125-139`, `RegionGap` added between).
   A region that grows moves every region after it in its row, and a row that grows moves every
   later row. Confirmed. `Bounds` (`:79-81`) follows, and `Plane.OnParametersSet` then tells the
   script to resize (`:118-121`).

9. **What opens things: the selection and the focus, not only zoom.** The Desk named only
   zoom. `WorldSession.IsOpened` (`WorldSession.cs:189-191`) is true for a node that was opened
   (`Open`, `:177`), is selected, has the selection or the focus strictly inside it (`Inside`,
   `:371-382`, looks at parents only), or is the start of a selected link. `Select` (`:122-133`)
   sets the focus to the node. Arrow keys only move between siblings (`Move` with Next or
   Previous, `:211-212`; `Press`, `:237-242`), so they cannot land on a part of a closed task and
   moving between tasks opens nothing. What opens a task is **Enter** (`FocusMove.In`, `:213`,
   `:246-248`: focus goes to its first child), **Space** or a click (`Select`). What closes it is
   **Escape**, in one or two presses: `Clear` (`:135`, `:252-254`, taken while something is
   selected) only calls `Select(null)`, which empties the selection and leaves the focus where it
   was. If the focus is on one of the task's parts, `IsOpened` stays true through the focus
   (`Inside(Focus…)`, `:190`), so the first Escape does not close the task; the next, with
   nothing selected, is `FocusMove.Out` (`:255-257`), which moves the focus to the parent and
   closes it. If the focus is on the task itself (as after `Select` of it), clearing the
   selection closes it at once, since `Inside` is strict. Selecting something else also closes
   it. Each of these is "changing node focus", the user's second case, and each that changes
   the opened set re-lays-out the plane by cause 1. It is as common a cause as zoom, since every
   selection of a task is one.

10. **Zooming reaches the layout in one way only.** `ViewSettled` (`Plane.razor:179-198`) stores
    the view and the zoom, calls `StepOut` only when the zoom fell and the user turned the wheel
    (`:189-192`), and then calls `Session.LookAt` (`:196`). `LookAt` (`WorldSession.cs:168`)
    changes only the current repository, which the layout does not read. `StepOut` (`:208-237`)
    moves the selection to the nearest enclosing node that does not fit the view twice over
    (`Small`, `:235-236`), by `Session.Select` (`:227`) or, from a repository, `Session.ClearTo`
    (`:231`; `WorldSession.cs:138-146` sets focus and clears the selection). Both change the
    selection and focus, so they change `IsOpened` and close a task, which is cause 1. `ClearTo`
    is called nowhere else in `Plane.razor`. So the Desk is right that wheel zoom-out shifts
    positions, and only by closing a task. Zoom in, a pan, a drag and zooming by anything other
    than the wheel do not touch the layout (as far as the C# goes; the script was not read).

11. **The stylesheet shows every move as a slide.** `.mark` has `transition: transform 0.6s ease`
    (`salon.css:742`), `.spoke` and `.link` have `transition: d 0.6s ease` (`:775`, `:783`),
    and `:802` turns all three off for reduced motion. Confirmed. The marks are moved by a style
    on an element that keeps its key (`@key`, `Plane.razor:68`), which is what lets the
    transition run. This is why the move is visible; it is not a cause.

### What does not move, and what is already as wanted

- Nodes never move because of **selection alone** except by opening, and never because of
  **the view**: `_view` is read by `ViewSettled` (`Plane.razor:194`), `StepOut`/`Small` (`:236`)
  and `BringIntoViewAsync` (`:378`), and `_zoom` by `ViewSettled` (`:187`) and `Small` (`:236`);
  the layout reads neither.
- Attempts are already drawn `Over` (`PlaneLayout.cs:339`) and the marks are ordered so that
  `Over` ones are drawn last (`Plane.razor:66`); the cone's width counts them (`:343-348`) but
  they have no ring of their own, and no test of theirs asserts that neighbours do not move.
- `Reach` (`PlaneLayout.cs:96-115`) and `Around` (`Plane.razor:392-416`) read the current layout
  (`Around` reads `World` and `_layout`, and calls `_layout.Reach` and `RegionOf`), so they
  follow any change of where marks stand and need no change for it. What they return for an
  opened task includes its fan, which under the proposal crosses neighbours (open point f).

### What the tests say now

`tests/Salon.UI.Tests/PlaneLayoutTests.cs` has 31 test methods (`[Fact]` and `[Theory]`, lines
153-732). Several state the behaviour this plan removes, by name: `Opening_a_task_moves_the_others_and_keeps_their_order_round_the_centre`
(`:408`), `Opening_any_one_live_task_leaves_every_other_on_its_ring_and_in_its_order_and_turns_none_by_more_than_its_share`
(`:500`), `Opening_several_at_once_leaves_every_closed_task_on_its_ring` (`:521`),
`An_opened_task_stays_in_the_order_round_the_centre_when_it_stands_on_the_first_ring` (`:642`),
`An_opened_finished_task_stands_at_the_far_end_of_the_circle_where_the_finished_share_begins`
(`:732`), `The_parts_of_an_opened_task_lie_further_from_the_centre_than_it_and_no_other_task_stands_in_its_share`
(`:365`) and `Tasks_step_out_over_more_rings_when_one_ring_is_too_tight_for_all` (`:276`), and
`A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest` (`:196`), which
asserts the region sizing that step E replaces (a region as large as what is in it) and is
rewritten there. Their
bodies were not read for this plan; each is read before it is rewritten. The no-overlap tests
(`:294`, `:304`, `:317`, `:671` to `:720`) assert that opened fans overlap nothing, which the
proposal below gives up for opened fans (open point b).

Other plane tests that bear on it are in other files, and are read before step A:

- `tests/Salon.UI.Tests/PlaneThirdPassTests.cs`: `PlaneStepOutTests : PlaneContext` (from `:446`)
  tests `ViewSettled` and `StepOut` as a component, with `FakeScript` and `PlaneContext` from
  `PlaneTests.cs` (`:17`, `:155`). These assert the selection and focus after a wheel zoom-out
  (`:477` to `:656`). The plan keeps `StepOut`, so they stay as they are, and the component
  tests of this plan are written in that style. `PlaneRegionCircleTests` (`:11`) asserts every
  mark lies in its region's circle, with opened tasks (`:90`, `:104`), so it is read in step E.
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs:355`
  (`A_change_that_moves_nothing_draws_nothing_and_a_task_that_finishes_draws_again_only_what_moved_or_changed`)
  asserts that after a task finishes only the marks that moved or changed are drawn again. It
  holds under the proposal and is the component check that fewer marks move; it is run, and
  strengthened, in step C.

## Proposed shape

The author's, open to the user.

**One rule.** A node's place is a function of that node and of a slot it was given once: never of
what is opened, selected, focused or in view, and never of how many other tasks there are now.
What opening adds is marks (the parts of the task), and those are placed from the opened task's
own place.

- **Live tasks: a slot, given once and held while the task is live.** A slot is a number: ring
  `r` has a fixed capacity, and slot `s` is a fixed ring and angle, `(place + 0.5) / capacity`
  of a fixed free angle (the circle less the finished wedge), never `live.Count`. Capacities are
  constants, not `Rings(live.Count, ...)`; ring radii are `FirstRing + r * RingStep` and are
  never multiplied (the loop at `:195-220` goes). A task is given the lowest free slot when it
  is first seen (several at once: oldest first, the order `Place` already uses, `:171-172`), and
  it is freed when the task finishes. Adding a task takes a free slot and moves nothing, and a
  task finishing frees its slot and moves nothing else.
- **Why the slot is held, not worked out from the order.** Keying a slot by a task's number in
  creation order over every task ever seen (live and finished, as the first draft had it) was
  tried and set aside. It breaks the rule above, since the number of a task counts the tasks
  before it; and it has no bound: every finished task leaves its slot empty for good, so in a
  long-lived repository a new task stands on a ring as far out as the number of tasks ever seen
  needs, and its region grows without end. Reusing a freed slot is the fix, and it cannot be
  worked out from the world: a node of the world has no creation time (`WorldNode`,
  `WorldView.cs:89`, has `ChangedAt`, which is `task.LastEventAt` at `:242` and moves with every
  event of a live task), so which slots were free when a task began is not in it. The slots are
  therefore **an input to the layout**: `Of(world, opened, state)` stays pure, given the state,
  and the state is kept by the plane (the `Plane` component, or `WorldSession`). It holds a map
  from a live task's id to a slot number, added to as tasks appear and dropped from as they
  finish, with the finish serials and high-water ring described below ("the state"). On a
  fresh page, with a world that arrives whole, the slots are given oldest first from the lowest,
  which is compact; two pages may differ in which slot a task has if their histories differ
  (cost, below).
- **An opened task's parts fan outward along its own bearing,** from the task's own mark, which
  stays where it was closed (cause 4 goes), and are drawn `Over` the picture as attempts are.
  The fan takes no share of the circle (`Cone` and the `Angle` sum go). Its width, and so
  whether it crosses a neighbour, is not the layout's concern.
- **The finished tasks keep a wedge of fixed size,** sized by the most that can be shown
  (`FinishedShown`, 20, plus the "earlier" mark), not by `smallCount`. Each finished task is
  given, when the plane first sees it finished, the **next finish serial** of its repository, a
  number that only goes up, and its place on the wedge is **the serial modulo `FinishedShown`**.
  **Which are shown is fixed by the serial, not by the world:** a finished task is drawn on the
  wedge only while its serial is among the last `FinishedShown` issued (serial at least the next
  serial less 20); an older one is not drawn and stands for the "earlier" mark. Today the code
  takes the 20 newest finished tasks in the world (`finished.Take(FinishedShown)`,
  `PlaneLayout.cs:176`); that is not kept, because after one shown task is archived the 21st
  newest would be drawn, with a serial 20 below the newest and so the same place modulo 20, and
  two marks would stand on one place. With the rule here, any 20 consecutive serials have 20
  different places, so no two shown marks share one, and archiving leaves a gap (fewer than 20
  shown) that no older task fills.
  The serials are kept with the slots (below), so a place counts no other task: a task
  finishing takes the next serial, and so the place of the one finished twenty before, which
  folds into "earlier"; no other finished mark moves; and **archiving a finished task**, which
  removes it from the world, drops its serial and leaves every other serial as it was. (Placing
  by the task's index among the finished tasks now in the world, as a first reading had it,
  would shift every later finisher when one earlier is archived, and is not used.) On a fresh
  page the finished tasks that arrive together are given serials oldest first by `ChangedAt`
  (as `:173-175` orders them, reversed). The "earlier" mark has a fixed place and is drawn when
  there is a finished task not shown. An opened finished task fans outward from its place on the
  wedge in the same way. A task that finishes later takes its serial at that moment, whatever
  its `ChangedAt` does afterwards.
- **A region's size changes only in steps, and never shrinks while the page lives.** The
  plane's state (below) also keeps, for each repository, the **highest ring any slot has ever
  been given in it** (a high-water ring). The region's half-size is worked out from the radius of
  that ring, plus the fan's reach (`FanReach` and `PartRadius`) and `RegionMargin`, not from the
  furthest mark drawn and not from which rings are occupied now. It changes only when a task is
  first given a slot on a ring beyond the high-water, so a task finishing, a task being added
  to a ring already reached, and anything opened change no region's size. A region already
  placed does not move for that growth, except where a row's height or a later cell moves, which
  is the cost put in open point d. The same wedge, not what is open, fixes the size when only
  finished tasks are open.
- **The state kept by the plane** is therefore: a map from a live task's id to its slot, a map
  from a finished task's id to its finish serial, the next serial, and the high-water ring, per
  repository. A function in `Salon.UI/Plane/` gives the next state from the last and the world.
  `Of(world, opened, state)` is pure given the state.
- **Zoom and the selection.** After the above, the layout does not read `Session.IsOpened` for
  any place but the fan, so `StepOut` can go on stepping the selection out (open point e) and no
  mark but the stepped-out task's parts changes anything. Zooming out changes the view and the
  highlighted selection, and may close a fan, which removes its marks and moves none.

### Tested against the causes

| Cause | Under this shape |
|---|---|
| 1, 2, 3, 4 opening a task | Nothing outside the fan changes; the task stays on its ring and bearing; no radius is scaled |
| 5 opening a finished task | The wedge is fixed; no ring assignment depends on it |
| 6 finished marks shifting | Place on the wedge is a held finish serial modulo 20: one mark replaced; archiving moves none |
| 7 a task starting or finishing | Starting takes a free slot; finishing frees its slot (see costs) |
| 8 a region growing | Only when a slot is first given beyond the high-water ring; never shrinks, so finishing moves no region |
| 9 Enter, Space, click, Escape | Opens or closes a fan over the picture; moves nothing |
| 10 wheel zoom-out | Selection steps out; the only change is a fan closing |
| 11 the slide | Stays, now showing only the one move that should be seen |

### Costs

- **Overlap.** An opened fan reaches `FanReach` (260) beyond its task, and the ring step is
  `RingStep` (240), so a fan on an inner ring covers the tasks on the rings outside it. This is
  accepted for attempts already (they are `Over`). The opened task's fan is on top while it is
  opened. The cost is that a covered neighbour cannot be clicked until the fan is closed.
- **Wasted space.** Because freed slots are reused, the rings that exist are bounded by the most
  live tasks the repository has had at once (more exactly, by the lowest free slot at each
  arrival), not by how many tasks it has had. Holes remain: a ring with a few live tasks has its
  other slots empty, and a region never shrinks (it follows the high-water ring), so a
  repository whose live count fell stays as large as its busiest moment, until the page is
  reloaded and the state is given again from the lowest. This is the price of a finishing task
  moving no region. Fixed
  capacities also leave a ring partly empty. This waste is bounded by the peak, and is what the
  user is asked to accept in open point (a).
- **A task going from live to finished moves once,** from its slot to its place on the wedge, and
  nothing else moves; the transition slides it. Its old slot is then free and the next task to
  start takes it, which is a new mark appearing, not a move.
- **Purity.** `Of(world, opened, state)` is a pure function of its arguments, so it is as easy to
  test as before, but "the same world with the same things opened is always drawn the same"
  (`PlaneLayout.cs`) no longer holds of the world alone: it holds of the world and the state.
  Two pages with different histories can place the same live task differently, and a test needs
  a history (a list of worlds) to state an invariant of a task being added. The pure form, a
  slot from creation order, is the alternative in open point (a) and was set aside for the
  unbounded waste above. Archiving a task (left out of `ITaskFeed.Tasks`, per CLAUDE.md) removes
  it from the world. A live task archived frees its slot and its mark disappears; a finished
  task archived drops its serial and its mark disappears; in neither case does any other mark
  move, and the high-water ring stays.
- **Finished marks.** A finished task's place on the wedge is a serial given once, modulo
  `FinishedShown`, so it does not depend on other finished tasks, on archiving, or on a later
  change of its `ChangedAt`. The cost is that it is part of the remembered state, and a fresh
  page gives serials from the order of `ChangedAt` among the finished tasks it receives, so
  two pages can differ in which finished mark stands where.

## Alternatives considered

- **Animate every change (what exists).** The 0.6 s transitions (`salon.css:742`, `:775`,
  `:783`) are why moves are seen at all. They make a jump readable but do not stop it: a user who
  has opened a task (Enter, Space or a click) sees every task after it slide away, and sees it
  again when the task closes. (Arrow keys alone open nothing, cause 9.) It also costs the user a
  mental map. Not enough; kept, for the one move that should be seen.
- **Freeze positions in the session (remember the first place of each node).** Gives continuity
  without changing the layout, by masking the causes: the layout still moves everything when
  something opens or arrives, and the frozen copy hides it. The positions kept would be per node
  and unbounded, would go stale when the layout's rules change (a frozen place can overlap a
  later one that the layout would have kept apart), and a world arriving all at once (the real
  feed does) gets no help, since there is no first place to remember. Not enough.

  This is not what the Proposed shape does, though it shares the cost that two pages with
  different histories can differ and that tests need a history. The proposal removes the causes
  (nothing in a place reads what is opened or how many tasks there are) and keeps only the state
  that the layout cannot work out from the world: which slot a task was given, the serial it
  finished under, and the highest ring reached. That is a few numbers per task, dropped when the
  task finishes or is archived (the high-water ring excepted), and the places are still worked
  out from it by the layout, not stored.
- **A force layout.** Gives continuity by relaxing from the last picture, and spreads
  neighbours when something opens. It is simulated, so it needs state across renders, is hard to
  test and to make identical, and moves things all the time; the user asked for position that
  does not shift. `PlaneLayout.cs` states "Worked out, never simulated" and `plane_second_pass_plan.md`
  repeats it. Not enough, and against what the code says.

## Open

Each with the author's lean.

- **(a) A pure function of the world, or remembered positions?** The pure form (a slot from
  creation order over all tasks) breaks the rule that a place does not depend on how many other
  tasks there are, and wastes space without bound. The two options are that and remembered
  state. Lean: remembered **state** only (live slots, finish serials, the high-water ring; not
  the position of every node, which the Alternatives reject), kept by the plane and given to a
  pure `Of(world, opened, state)`: the layout stays a pure function of the world and the state,
  and only which free slot a new task takes is history. The cost is that two pages can differ and
  tests need a history. If the user prefers the pure form, its unbounded waste is what is
  accepted.
- **(b) Overlap allowed for opened fans, or space reserved for every task?** Lean: overlap. To
  reserve a fan's room for every task would make the plane several times larger to keep room
  for something that is rarely open, and attempts already overlap by the same rule.
- **(c) What a task does when it finishes: moves once to the wedge, or stays and dims?** Lean:
  moves once. A task that stays in its slot would fill the live rings with finished work, which
  the second pass was made to avoid, and the move is the only one that happens, so it is read as
  news. If the user prefers staying, the wedge is then only for the old ones.
- **(d) Region size steps and a grid.** Lean: steps by the high-water ring, never shrinking, as
  above. A fixed grid cell sized
  by the largest region of a row is the alternative: nothing in the row moves when one grows, but
  every region is as large as the largest, so one busy repository makes all of them large. The
  choice is between that and a later cell moving when a ring is added. The user is asked which.
- **(e) Should zoom-out still step the selection out?** The user's phrase is about positions,
  not selection, so this plan **keeps** `StepOut` (`Plane.razor:208-237`) and the selection it
  makes, and changes only what the layout does with it (nothing). Lean: keep. It is how the
  second pass lets a user zoom out of a task, and with the layout stable the only visible effect
  is a fan closing. If the user finds that closing is itself a shift, the alternative is to open
  fans only for the selection and not the focus, which is a change to `IsOpened`, not the layout.
- **(f) Keyboard navigation, "Around" and "Reach".** They stay correct, since they read the
  current layout and the world (above) and so follow any change of places. What changes is that `Around` for an opened task is its fan,
  which now crosses neighbours, so the view fits more than the task alone. Lean: leave as is.
  A test (step A) holds them to the layout.

## Status

Drafted. Nothing built.

## Steps

Steps are in build order and each is one step's size. **The task that adds the flow arrows and
the repository header (it changes `Plane.razor`, `PlaneText.cs`, `salon.css` and a little of
`PlaneLayout.Bounds`) must be merged before the first step, A, is built, and so before all of
them.** Step A changes tests only, but it changes `PlaneLayoutTests.cs` and adds a component test
that renders `Plane`, which that task changes; so it is gated too. Step A uses only the API that
exists (`Of(world, opened)`), so it compiles before B; invariants that need the slots are in the
steps that add them.

Which files each step changes. The component tests are in `PlaneStepOutTests`' file,
`PlaneThirdPassTests.cs`, or a new class deriving `PlaneContext` (`PlaneTests.cs:155`) in
`PlaneStableLayoutTests.cs`; `PlaneLayoutTests.cs` has no component context, and holds the tests
of `PlaneLayout.Of` alone.

| Step | `PlaneLayout.cs` | `Plane.razor` | `PlaneLayoutTests.cs` | other plane tests |
|---|---|---|---|---|
| A | no | no | yes | `PlaneStableLayoutTests.cs` (new) |
| B | yes | yes (keeps the slots, passes them to `Of`) | yes | `PlaneStableLayoutTests.cs` |
| C | yes | no | yes | `PlaneBehaviourTests.cs:355` |
| D | yes | no | yes | `PlaneStableLayoutTests.cs` |
| E | yes (`Of`, `Bounds`) | maybe | yes | `PlaneThirdPassTests.cs` (`PlaneRegionCircleTests`) |
| F | yes (the comment at `:181-182` only) | yes (F3: the comment at `:108`; more only if F1 or F2 shows a need) | no | `PlaneStableLayoutTests.cs`; `PlaneThirdPassTests.cs` read, not changed |
| G | no | no | no | no |

### A. The invariants as tests

- [ ] A1. Each of these is a test, and states that the place of every mark that is not one of an
  opened node's own parts is equal across: (i) opening and closing a live task, (ii) opening
  and closing a finished task, (iii) opening and closing an agent. (i) to (iii) are in
  `PlaneLayoutTests.cs`, calling `Of(world, opened)` as it is, over made-up worlds (`Made`,
  `PlaneLayoutTests.cs:10`) and the scenes of `Salon.Mock` (`thirty-live`, `sixty-finished`,
  `three-repositories`). (iv) is a component test in `PlaneStableLayoutTests.cs`: zoom-out, by
  `ViewSettled` with a wheel zoom-out on `Plane` (as `PlaneStepOutTests` does), comparing
  `Layout.Find` before and after, apart from marks that vanish with a closed fan. The
  invariants that need a history and the state, a task being added, a task finishing, a finished
  task archived and a repository growing, are not in A: they call an API that A does not add,
  and are written with it, in B2, C2 and E2. Tests that do not yet pass are marked
  `Skip = "plane_stable_layout_plan step B..F"` so that the build stays green, and each skip is
  removed by the step that makes it pass.
- [ ] A2. The tests that state the old behaviour (those named under "What the tests say now",
  in `PlaneLayoutTests.cs`, and any in `PlaneThirdPassTests.cs` or `PlaneBehaviourTests.cs` found
  to assert that an opened task moves others or reserves room) are listed in the task summary,
  each with whether it is deleted or rewritten, and by which step.

### B. Slots for live tasks

- [ ] B1. In `PlaneLayout.cs`, `Of` takes the state (live slots, finish serials, high-water ring;
  this step uses the slots and the high-water ring) and a live task's mark is placed from its slot
  and fixed ring capacities; `Rings(live.Count, ...)` and the `first *= 1.15` loop are gone, and
  no radius depends on the number of tasks or on what is open. A function that gives the next
  state from the last and the world (lowest free slot, oldest first; freed at finish or removal;
  the high-water ring raised, never lowered) is in `Salon.UI/Plane/`.
- [ ] B1a. `Plane.razor` keeps the state between renders and passes it to `Of` in
  `OnParametersSet` (`:106-122`).
- [ ] B2. Tests over a history (a list of worlds, the state carried from one to the next) show
  adding a task, and one finishing, leave every other live task's mark where it was, that a task
  added after one finished takes its slot, and that the number of rings after a long history of
  finished tasks is that of the most live at once, not of all seen; and that the high-water ring
  does not fall when a task finishes.
- [ ] B3. No two live tasks' marks overlap for 1, 9, 30 and 50 live tasks, as
  `No_live_task_is_left_without_a_mark_for_want_of_room` already asks.

### C. The finished wedge

- [ ] C1. The finished wedge is sized from `FinishedShown` and the "earlier" mark, not from
  `smallCount`, and a finished task's place on it is its held finish serial modulo
  `FinishedShown`; the state function gives the serial when a task is first seen finished. Only
  tasks whose serial is within the last `FinishedShown` issued are drawn (replacing
  `finished.Take(FinishedShown)`, `:176`); the "earlier" mark is drawn when a finished task in
  the world has an older serial.
- [ ] C2. Tests over a history show a task finishing moves that task and no other mark (the one
  finished twenty before folds into "earlier"), that archiving a finished task, in the middle of
  the finished ones, moves no other finished mark and draws no older task in its place, and
  that, after such an archive and after further tasks finish, no two finished marks share a
  place; and that opening a finished task changes no
  mark outside it; (ii) of A1 passes with its skip removed.
- [ ] C3. A task that goes from live to finished moves once: a test compares three worlds
  (running, finished, one more finished) and finds only that task's place different each time
  it should be.

### D. The opened fan as an overlay

- [ ] D1. `Fan` no longer returns a share of the circle: an opened task, finished or live, stays
  at its own mark, and its parts are placed outward along its own bearing from the centre, with
  `Over: true`; `Cone`, `Angle` and `blocks` are gone.
- [ ] D2. Attempts of an opened agent are placed as now, from their part.
- [ ] D3. Tests that asserted the old behaviour (A2) are rewritten: the parts of an opened task
  lie beyond it along its bearing, parts of a task with many parts do not overlap each other,
  and `Reach` and `Around` still hold a task and its parts. (i), (ii) and (iii) of A1 pass.
- [ ] D4. A test names what overlap remains: a fan may cover another task's mark, which is
  `Over`, and no two marks of one fan overlap.

### E. Stable regions

- [ ] E1. A region's half-size is worked out from the repository's high-water ring in the state
  (never lowered), a fixed fan reach and `RegionMargin`, and takes whole steps; `Bounds` follows
  (this step changes `PlaneLayout.Bounds`). `A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest`
  (`PlaneLayoutTests.cs:196`) asserts the old sizing and is rewritten here to the new one.
- [ ] E2. Tests over a history show opening a task, adding a task to a ring already reached, a
  task finishing and a task archived do not change any region's box, nor the place of any region;
  adding a task that is first given a slot on a ring beyond the high-water changes that region's
  box once, and a region's box then does not fall when tasks finish.
- [ ] E3. If the user chose the grid in open point (d), the cell is that of the largest region of
  its row, and a test shows a region growing moves nothing in its row.

### F. The selection and zoom path

- [ ] F1. A test on `Plane` (`ViewSettled` and `StepOut`, in `PlaneStableLayoutTests.cs`) shows
  that a wheel zoom-out that steps the selection out changes no mark's place that was in place
  before; (iv) of A1 passes with its skip removed. The tests of `PlaneStepOutTests` still pass unchanged.
- [ ] F2. A test shows that `Session.Press("Enter")` onto a closed task's parts, `Select` of a
  task, and `Press("Escape")` back out (two presses from a part: the first clears the selection
  and the task stays opened by the focus, the second moves the focus out and closes it) change no mark's place but add or remove the fan's marks,
  and that arrow keys between tasks change no mark at all.
- [ ] F3. `Plane.razor` `OnParametersSet` (`:106-122`) still lays out again when the opened set
  changes, since the fans are marks; the comment at `PlaneLayout.cs:181-182` and `:108` in
  `Plane.razor` are rewritten to say what is now true. Nothing else in `Plane.razor` changes
  unless F1 or F2 shows a need.

### G. Close

- [ ] G1. (human) Used in a browser on a real set of tasks, including one with thirty live tasks
  and a finished one: zooming in and out, arrowing across tasks, opening (Enter) and closing
  (Escape) a task and
  a task finishing leave every other node where it was, and the overlap of an opened fan reads
  as acceptable.
- [ ] G2. `design.md` (`:213-217`) is corrected: "There are no kept slots", "its neighbours
  move aside" and "keeps no history: things move when a task arrives, finishes or is opened" are
  replaced by what is true: live tasks hold slots, finished ones a serial, regions follow a
  high-water ring, opened parts are drawn over the picture, and the plane keeps that state (and
  so some history) between renders, though it is still never simulated. `CLAUDE.md` is
  corrected to say the same if it says otherwise; `plane_second_pass_plan.md`'s Decisions are left as the record, with a note
  pointing here. (`CLAUDE.md` is not written by this plan's task; it is for whoever builds G2.)
- [ ] G3. A task summary with Friction.
