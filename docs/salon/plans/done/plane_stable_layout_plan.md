# The plane, stable: every node keeps a continuous position

Ended 2026-12-04 with stage 1 in part and stage 2 unbuilt. `done/plane_scenes_plan.md` replaced
the layout these steps change, and keeps the promise within a scene. The human, 2026-12-04:
"Continous position is less relevant now that we have reworked our plane view to show
independent scenes." The unticked steps are not owed; `open_steps_triage.md` has each.

## Why

The user, 2026-11-30, of the plane view:

> "we should review our plane code so that nodes have a continuous position. Currently, zooming in and out and changing node focus can shift the position of nodes, which is a poor pattern."

`done/plane_second_pass_plan.md` chose the opposite on purpose ("Kept slots and the limit of 48 go",
"opening a task moves its neighbours") so that the picture would fit what is in it. The user now
asks for the other thing: a node that has been seen stays where it is seen, whatever is opened,
selected, focused or in view. This plan reverses that decision and says what it costs.

It also reverses a decision of `design.md` (`:213-217`): "There are no kept slots", "An opened
task takes a wider share for its parts and its neighbours move aside", and "The layout is still
worked out, never simulated, and keeps no history: things move when a task arrives, finishes or
is opened." Stage 1 below (decided) keeps no state between renders, so "keeps no history" stays
true; an opened task no longer moves its neighbours, and neither does opening anything else. Only
the optional stage 2 would keep a small state (slots, finish serials, a high-water ring), and so
some history. Step S1-F corrects `design.md` for what stage 1 makes true.

## Decided

The user, 2026-11-30, on the Desk's advice: the plan's heavy part is not built yet. It is in two
stages.

**Stage 1, now.** The layout does not depend on what is opened, selected, focused or in view.
`PlaneLayout.Of(world, opened)` places every mark that is not a part of an opened node where it
would place it with nothing opened; `opened` only adds marks (an opened task's parts, an opened
agent's attempts).

- Live tasks are not displaced by a fan: no `Cone`, no `first *= 1.15` loop, and an opened task
  stays on its ring.
- The finished wedge counts all shown finished tasks, opened or not.
- A fan is drawn over the picture from the task's own place along its bearing, and may cover a
  neighbour. This is open point (b), accepted.
- A region's size depends only on the world: the closed layout plus an allowance for the largest
  fan any task in it could open to. So opening anything moves no region.

This keeps the layout a pure function of the world, with no state kept between renders, so
`design.md`'s "keeps no history" stays true, and open points (a) and (d) are not needed for it.

**Stage 2, undecided and optional.** Slots for live tasks, finish serials, a high-water ring and
state kept between renders, so that a task starting or finishing also moves no other task. Open
points (a) and (d) stay open and apply to stage 2 only. The user has not chosen between remembered
state and a pure form. Stage 2 is built only if the user wants stability across tasks starting and
finishing, which they did not ask for: they asked about zooming and changing focus.

The "Proposed shape" and its costs, below, are the author's; points that are not decided there are
open to the user, and the Open section gives a lean for each.

## What the code shows

Read in `src/Salon.UI/Plane/PlaneLayout.cs`, `Plane.razor`, `src/Salon.UI/WorldSession.cs` and
`src/Salon.UI/wwwroot/salon.css`. Line numbers are of the commit this plan was written against;
those of `PlaneLayout.cs` still hold, but `Plane.razor` has since moved: its `OnParametersSet` is
at `:120-135` (the call of `Of` at `:130`) and the ordering of marks by `Over` at `:80`.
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
asserts the region sizing that step S1-C replaces (a region as large as what is in it) and is
rewritten there. Their bodies have since been read, and the fate of each is in "The tests of old
behaviour and their fates" under Stage 1. The no-overlap tests
(`:294`, `:304`, `:317`, `:671` to `:720`) assert that opened fans overlap nothing, which the
proposal below gives up for opened fans (open point b).

Other plane tests that bear on it are in other files, and are read before S1-A (done) and again by the task that builds S1-B and S1-C:

- `tests/Salon.UI.Tests/PlaneThirdPassTests.cs`: `PlaneStepOutTests : PlaneContext` (from `:435`)
  tests `ViewSettled` and `StepOut` as a component, with `FakeScript` and `PlaneContext` from
  `PlaneTests.cs` (`:17`, `:155`). These assert the selection and focus after a wheel zoom-out
  (`:477` to `:656`). The plan keeps `StepOut`, so they stay as they are, and the component
  tests of this plan are written in that style. `PlaneRegionCircleTests` (`:11`) asserts every
  mark lies in its region's circle, with opened tasks (calls of `Of` with something opened at `:76`, `:91` and `:100`), so it is read in S1-C.
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs:355`
  (`A_change_that_moves_nothing_draws_nothing_and_a_task_that_finishes_draws_again_only_what_moved_or_changed`)
  asserts that after a task finishes only the marks that moved or changed are drawn again. It
  holds under the proposal and is the component check that fewer marks move; it is run, and
  strengthened, in step S2-C (stage 2).

## Proposed shape

The author's, open to the user except where "Decided" says otherwise.

**Stage 1 is what is built first, and it takes from the bullets below only the fan and, in
simpler form, the wedge and the region, with no slots, serials or high-water ring:** the fan is an overlay from the task's own place, the layout reads
`opened` only to add marks, the finished wedge is sized by all shown finished tasks, and a region's
size is worked out from the closed layout plus an allowance for the largest fan any task in it
could open to, so nothing opened moves a region. The rest of this section (slots, serials, a
high-water ring, the state kept by the plane, and the costs that follow from them) is **stage 2**,
optional and not decided. Where this section says "never of how many other tasks there are", that
is stage 2's rule, not stage 1's: in stage 1 a task starting or finishing still moves other tasks
(causes 6 and 7 below stay), because the user did not ask for that.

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

This table is of the full (stage 2) shape. **Stage 1 removes causes 1 to 5, 8 as far as opening is
concerned, 9 and 10** (nothing that is opened moves a mark or a region, so the selection, the
focus and the wheel zoom-out change only which fans are drawn). **Causes 6 and 7 stay in
stage 1:** a task finishing still shifts the finished marks, and a task starting or finishing can
still change the ring and angle of other live tasks and so the size of a region. Cause 8 stays for
those two reasons only, not for opening.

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
  does not shift. `PlaneLayout.cs` states "Worked out, never simulated" and `done/plane_second_pass_plan.md`
  repeats it. Not enough, and against what the code says.

## Open

Each with the author's lean.

- **Stage 1 needs none of (a) and (d); (b) is accepted for it (the user, 2026-11-30); (c), (e)
  and (f) are as below.** (a) and (d) apply to stage 2 only, and the user has not chosen
  between remembered state and a pure form.
- **(a) (stage 2 only) A pure function of the world, or remembered positions?** The pure form (a slot from
  creation order over all tasks) breaks the rule that a place does not depend on how many other
  tasks there are, and wastes space without bound. The two options are that and remembered
  state. Lean: remembered **state** only (live slots, finish serials, the high-water ring; not
  the position of every node, which the Alternatives reject), kept by the plane and given to a
  pure `Of(world, opened, state)`: the layout stays a pure function of the world and the state,
  and only which free slot a new task takes is history. The cost is that two pages can differ and
  tests need a history. If the user prefers the pure form, its unbounded waste is what is
  accepted.
- **(b) Overlap allowed for opened fans, or space reserved for every task?** Decided for stage 1,
  2026-11-30: overlap is accepted. Lean was: overlap. To
  reserve a fan's room for every task would make the plane several times larger to keep room
  for something that is rarely open, and attempts already overlap by the same rule.
- **(c) What a task does when it finishes: moves once to the wedge, or stays and dims?** Lean:
  moves once. A task that stays in its slot would fill the live rings with finished work, which
  the second pass was made to avoid, and the move is the only one that happens, so it is read as
  news. If the user prefers staying, the wedge is then only for the old ones.
- **(d) (stage 2 only) Region size steps and a grid.** In stage 1 a region's size follows the
  world alone (the closed layout plus the fan allowance), so a region moves another only when the
  world changes, never when something is opened. For stage 2, lean: steps by the high-water ring, never shrinking, as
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
  A test holds them to the layout; it is not in `PlaneStableLayoutTests.cs` (which has none of
  `Reach` or `Around`), so S1-D adds it.

## Status

Stage 1 is decided (see "Decided"). Its layout is built, by one task (SAL-TK-53, after this plan's
amendment, SAL-TK-54), and was checked against the code by reading on 2026-12-01 by someone other
than its author; no test was run for the check.

- **Built and verified (ticked):** S1-A only (the invariant tests, no skip left).
- **Built in the code, checked by reading, and not ticked because the step differs as written:**
  S1-B (its tests differ, see B3 under it) and S1-C (the allowance is worked out differently, the
  test of `:207` was not rewritten, and the tests were not run). In `PlaneLayout.cs` `Of` and `Place`
  work out every ring, the finished wedge and every angle from the world alone: an opened task stays
  on its ring, `Cone`, the `first *= 1.15` loop, `blocks` and `Angle` are gone, and no history is
  kept between renders (`Of` is static and builds a new layout from the world and `opened`;
  `Plane.razor` keeps the last layout, with the world and opened list it was made from, and reuses
  it only when neither has changed, otherwise it builds a new one from the world). `Fan` draws the
  parts of an opened task, and the attempts of an opened agent, `Over: true`; a first version of
  SAL-TK-53, by its own account, left only attempts `Over`, but the code as it stands draws parts
  `Over` too. A region's `Half` is the closed layout's furthest mark, or a task's distance from the
  centre plus its `FanExtent`, whichever is further, plus `RegionMargin`: nothing opened changes it.
- **What a later attempt of SAL-TK-53 changed, which the plan did not say:** in `Fan` the turn
  between the attempts of one agent has a minimum, `(2 * AttemptRadius + 1) / AttemptReach`
  (about 0.373 rad), so that two *adjacent* attempts of one agent do not overlap. The turn is
  otherwise `1.75 / (n - 1)`, at most 0.58. From 6 attempts up the turn stays at that minimum, so
  at about 18 attempts the spread passes a full turn and the first and last attempts would wrap round
  onto each other; the code does not prevent that.
- **Not done as written:** S1-B3 and S1-D, each with what differs under it. S1-E is a user's step,
  and S1-F (`design.md`) is not ticked: the passage was corrected on 2026-12-01 and has yet to be
  verified by someone other than its author.
- **Stage 2** is optional and not decided; none of it is built.

## Steps

Steps are in two stages. **Stage 1 is decided; stage 2 is optional and not decided.** Each step is
of one step's size and is ticked only when it is built and checked against the code. A stage-1
step that is not built is not ticked.

**S1-B and S1-C are intended to be one task.** Invariants (i) to (iii) of S1-A cannot pass
without both: S1-B alone leaves every mark where it would stand with nothing opened *about its
repository's centre*, but opening a fan grows the region (`Place` takes the furthest mark plus
`RegionMargin`, `PlaneLayout.cs:272-273`), the region's centre moves (`Of`, `:132`), and so every
mark of the repository shifts in plane coordinates, as do the later regions of its row. This is
what the step A account found ("Opening a task enlarges its region"). S1-C alone changes no
placement. The earlier table of this plan said (i) to (iii) pass at D3 (and (ii) at C2); that was
wrong, since they pass only once the region size is fixed (E in the earlier lettering, S1-C now).

**The task that adds the flow arrows and the repository header** (it changes `Plane.razor`,
`PlaneText.cs`, `salon.css` and a little of `PlaneLayout.Bounds`) was to be merged before the first
step was built; S1-A is built, and whether that task has merged is not something this plan can
check, so whoever builds S1-B reads `Plane.razor` and `PlaneLayout.Bounds` as they are then.

Which files each step changes. The component tests are in `PlaneStepOutTests`' file,
`PlaneThirdPassTests.cs`, or a class deriving `PlaneContext` (`PlaneTests.cs:155`) in
`PlaneStableLayoutTests.cs` (`PlaneStableZoomTests` is one); `PlaneLayoutTests.cs` has no component
context, and holds the tests of `PlaneLayout.Of` alone.

| Stage 1 step | `PlaneLayout.cs` | `Plane.razor` | `PlaneLayoutTests.cs` | other plane tests |
|---|---|---|---|---|
| S1-A (built) | no | no | no | `PlaneStableLayoutTests.cs` (new, built) |
| S1-B (code and comments built, checked by reading; tests partly; not ticked) | yes (`Place`, `Fan`; `Cone`, the loop, `blocks` and `Angle` go) | its comment at `:122` only (the signature `Of(world, opened)` is kept) | the old-behaviour tests it makes fail are deleted or rewritten, see the fates (including `:610`) | `PlaneStableLayoutTests.cs`: a test of places relative to the repository's mark, which holds after S1-B alone (not written) |
| S1-C (code built differently; not ticked) | yes (`Place`'s `Half`, so `Of`'s boxes and `Bounds`) | no | `:196` rewritten (not: a test beside it was added) | `PlaneThirdPassTests.cs` (`PlaneRegionCircleTests`) read; `PlaneStableLayoutTests.cs` skips removed (done) |
| S1-D (partly) | no | no | yes | `PlaneStableLayoutTests.cs` |
| S1-E | no | no | no | no |
| S1-F | no | no | no | no |

Before SAL-TK-53, skip messages in `PlaneStableLayoutTests.cs` named steps in the earlier lettering
("step B, D, E", "step C, D, E", "step F1 (after B, D, E)"). That is a record of the earlier state:
the file has no skip left (see S1-A and the Status).

## Stage 1 (decided)

### The tests of old behaviour and their fates

Read in `tests/Salon.UI.Tests/PlaneLayoutTests.cs` (line numbers of the `public void` line). "Today"
in this section is of the code before SAL-TK-53 (`Cone`, the `1.15` loop, an `opened`-dependent
wedge); none of the three is in `PlaneLayout.cs` now.

| Test | What it asserts | Fate and step |
|---|---|---|
| `Opening_a_task_moves_the_others_and_keeps_their_order_round_the_centre` (`:408`) | that at least one other task's mark differs between shut and open (`Assert.Contains(others, id => shut.Find(id) != open.Find(id))`) | The opposite of stage 1: **deleted** in S1-B, replaced by (i) of S1-A |
| `Opening_any_one_live_task_leaves_every_other_on_its_ring_and_in_its_order_and_turns_none_by_more_than_its_share` (`:500`) | same rings, same order, no neighbour turned by more than twice the fan's share | Holds trivially when nothing moves, and states the old model (shares). **Deleted** in S1-D, with its helpers `Shift` and `Opening` (`:446`-`:494`) if nothing else uses them; (i) of S1-A is the strengthened form |
| `Opening_several_at_once_leaves_every_closed_task_on_its_ring` (`:521`) | same rings and order with several opened | As the one above: **deleted** in S1-D, covered by (i) of S1-A (extended to several opened at once if S1-D wishes; it takes one node today) |
| `An_opened_task_stays_in_the_order_round_the_centre_when_it_stands_on_the_first_ring` (`:642`) | order round the centre of all live tasks, with each inner task opened | Holds trivially; **deleted** in S1-D (covered by (i)) |
| `An_opened_finished_task_stands_at_the_far_end_of_the_circle_where_the_finished_share_begins` (`:732`) | an opened finished task is further round than every live task and has radius `TaskRadius` | False in stage 1 (it stays on the wedge, which is where it was, at its own radius): **rewritten** in S1-B to say an opened finished task keeps the place and radius it had closed (`FinishedRadius`) |
| `The_parts_of_an_opened_task_lie_further_from_the_centre_than_it_and_no_other_task_stands_in_its_share` (`:365`) | parts beyond the task from the centre, and every other mark outside the fan's angular share | The first half stays; the second half is false once a fan may cover a neighbour: **rewritten** in S1-B to parts beyond the task along its own bearing, and the share assertion dropped |
| `Opening_a_live_task_keeps_it_near_its_own_bearing_from_the_centre` (`:430`) | an opened live task turns by at most 60 degrees | Passes (it turns by none), but is weaker than the invariant: **strengthened** in S1-B to the task's mark being equal to its closed place |
| `Tasks_step_out_over_more_rings_when_one_ring_is_too_tight_for_all` (`:276`) | rings over closed worlds of 6 and 50 live tasks | Opens nothing, so it is a closed-layout test that stage 1 keeps **unchanged**. (Stage 2 would change it, with capacities.) |
| `A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest` (`:196`) | region widths order by content, a row as high as its largest, closed worlds | S1-C keeps a region sized by its closed layout, so the assertions may hold as they are; **rewritten** in S1-C to add that the size does not change when anything is opened, and kept for the rest |
| The no-overlap tests: `No_two_marks_of_a_region_overlap_and_none_lies_outside_its_region_or_in_another` (`:294`), `Marks_do_not_overlap_when_an_agent_with_attempts_is_opened_too` (`:304`), `The_marks_of_a_scene_do_not_overlap_and_neither_do_they_when_its_first_live_task_is_opened` (`:317`), `No_marks_overlap_with_an_opened_task_of_many_parts` (`:671`), `No_marks_overlap_with_an_opened_agent_of_several_attempts_in_a_task_of_many_parts` (`:681`), `No_marks_overlap_when_several_tasks_are_opened_at_once` (`:705`), `No_marks_overlap_when_several_tasks_are_opened_at_nine_live` (`:720`) | `AssertSeparate` (`:128`): every drawn mark lies inside its region and in no other region, and the marks that are **not** `Over` are pairwise apart | `AssertSeparate` leaves out `Over` marks from the pairwise check (`:135`), so once fans are `Over` the fan's own marks are not compared and the tests pass **vacuously** as to fans. What stays real is containment in the region, which S1-C's allowance must meet. **Strengthened** in S1-B (D4 of the earlier plan): one test states that no two marks of one fan overlap, and that a fan may cover another task's mark, which is allowed; the names that say "No marks overlap" are changed to say what they now check |
| `Attempts_of_an_opened_agent_are_drawn_over_the_picture_and_nothing_else_is` (`:610`) | the attempts of an opened agent have `Over == true` (`:618`), and every mark that is not an attempt has `Over == false` (`:619`) | S1-B draws an opened task's parts `Over: true` as well, so `:619` **fails** once S1-B is built, since the task's other parts are not attempts. **Rewritten** in S1-B to say that an opened task's parts and an opened agent's attempts are drawn over the picture and every other mark is not |
| Direct callers of `Of(world, opened)` (many) | | If a stage-2 step makes a state a required argument they stop compiling: about 57 lines in six files call `PlaneLayout.Of` (`Plane.razor:130`; `PlaneFlowTests.cs`; `PlaneFollowTests.cs`; `PlaneLayoutTests.cs`, 43; `PlaneStableLayoutTests.cs`, 7; `PlaneThirdPassTests.cs`, 4). **Stage 1 keeps the signature and changes none of them.** Stage 2's first step makes the state optional (S2-B1) or updates all |

Tests in `PlaneThirdPassTests.cs` (`PlaneStepOutTests`, from `:435`) and `PlaneBehaviourTests.cs:355`
were read for this plan as to what they assert (see "What the tests say now") and are expected to
stand; `PlaneRegionCircleTests` is read in S1-C. This is not checked by running them.

### Stage 1 steps, in build order

- [x] S1-A. The invariant tests, `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`, built and
  verified by reading the file.
  - [x] S1-A1. They call `PlaneLayout.Of(world, opened)` as it is, in the file's class
    `PlaneStableLayoutTests`, over made-up worlds (`Made`) and the scenes `thirty-live`,
    `sixty-finished` and `three-repositories`, and state that the place of every mark that is
    not one of an opened node's own parts is equal across opening and closing (`AssertNothingMoves`,
    which also checks that closing gives back what was): (i) a live task, (ii) a finished task,
    (iii) an agent. (iv), the zoom, is the component test
    `PlaneStableZoomTests.A_wheel_zoom_out_that_steps_the_selection_out_of_a_task_moves_no_mark_that_stood_before`,
    which drives `ViewSettled` with a wheel zoom-out on `Plane`. (These are in `PlaneStableLayoutTests.cs`,
    not `PlaneLayoutTests.cs`, which the first draft of S1-A said.) **No test in the file carries a
    `Skip` now** (read 2026-12-01 after SAL-TK-53: the file has none): the six theories (live task,
    finished task, live task of a scene, finished task of a scene, agent at the end of a fan, agents
    of scenes that have attempts), the two that were never skipped (an agent in the middle of a fan; an
    agent of `thirty-live`) and the two zoom tests, `A_wheel_zoom_out_that_steps_the_selection_out_of_a_task_moves_no_mark_that_stood_before`
    and `A_wheel_zoom_out_with_nothing_selected_moves_no_mark`, all run as written. The tick holds by
    reading: the verifier could not run tests. The stage-2 invariants (a task added, a task finishing, an archive, a repository growing) are not
    in S1-A, since they need a history; stage 2 writes them.
  - [x] S1-A2. The old-behaviour tests and their fates are listed above ("The tests of old behaviour
    and their fates"), from reading `PlaneLayoutTests.cs`. Whether `PlaneThirdPassTests.cs` or
    `PlaneBehaviourTests.cs` hold any more is for the task that builds S1-B and S1-C to read; the ones named
    in "What the tests say now" are expected to stand.
- [ ] S1-B. In `PlaneLayout.Place` and `Fan`, `opened` is read only to add marks. A live task stands
  where it would with nothing opened (`first` stays `FirstRing`; `Cone`, the `first *= 1.15` loop at
  `:195-220`, `blocks` and `Angle` go). The finished wedge counts **all** shown finished tasks, opened
  or not (`small` is `shown`, so `smallCount` follows no `opened`). A fan is drawn from the task's own
  place along its bearing from the repository's mark, `Over: true`, and may cover a neighbour; the
  attempts of an opened agent are placed from their part as now. `Plane.OnParametersSet` still lays
  out again when the opened set changes, since fans are marks; the comment at `PlaneLayout.cs:181-182`
  (settled "as if none were opened, so that opening one changes no other's ring") and the one in
  `Plane.razor:122` ("Opening a task or an agent changes where things stand") are rewritten to say what
  is now true (the second is a comment only, so `Plane.razor` changes in nothing else). The old-behaviour tests marked
  for S1-B in the fates table are deleted, rewritten or strengthened, and a new test states that every
  mark that is not a part of an opened node stands, **relative to the repository's mark**, where it
  stands with nothing opened. This makes the live-task, finished-task and agent tests
  of S1-A pass only together with S1-C (plane coordinates also include the region's centre).

  Verified by reading, 2026-12-01, in three notes (not steps, and not ticked); the step as a whole
  is not ticked because of B3.
  - S1-B1 (note). The layout. `PlaneLayout.cs`: `Of` passes `opened` to `Place`, which reads it
    only at the last loop, `marks.AddRange(Fan(...))` for each closed task that is opened. `first` is
    `FirstRing` and is never changed; `Cone`, the growth loop, `blocks` and `Angle` are not in the
    file. `Wedge(smallCount, first)` takes `smallCount` from `shown` (the 20 newest finished) and the
    "earlier" mark, never from `opened`; the finished marks, live tasks, rings and angles are
    worked out before the fan and from the world alone, so an opened task, live or finished, keeps
    its mark. `Fan` places the parts from the task's mark along its bearing from the centre
    (`Math.Atan2(at.Y, at.X)`), with `Over: true` on every part (`Out(..., PartRadius, true)`) and
    on every attempt (`Out(..., AttemptRadius, true)`): parts **are** drawn `Over` in the code as it
    stands; the account of SAL-TK-53 that a first version made only attempts `Over` describes an
    earlier state of the work. A fan takes no share of the circle, and may cover a neighbour.
    Shown by `PlaneLayoutTests.cs`: `The_parts_of_an_opened_task_lie_further_from_the_centre_than_it_and_every_other_task_stands_where_it_stood_closed`,
    `The_parts_of_an_opened_task_are_fanned_out_along_the_tasks_own_bearing_from_the_centre`,
    `A_fan_may_cover_another_tasks_mark_and_that_mark_stays_where_it_stood_closed`,
    `Parts_and_attempts_of_what_is_opened_are_drawn_over_the_picture_and_no_closed_mark_is`, and
    `An_opened_finished_task_keeps_its_place_in_the_finished_share_and_the_live_tasks_theirs`.
    What a later attempt of SAL-TK-53 added: in `Fan`, the turn between the attempts of an agent
    has a minimum, `(2 * AttemptRadius + 1) / AttemptReach`, so that adjacent attempts of one agent
    do not overlap. (From 6 attempts up the turn stays at that minimum, so at about 18 attempts the
    first and last would wrap onto each other; the code does not prevent that.) Shown by
    (`Marks_do_not_overlap_when_an_agent_with_attempts_is_opened_too` and
    `No_marks_overlap_with_an_opened_agent_of_several_attempts_in_a_task_of_many_parts`, through
    `AssertSeparate`, which compares the parts of one parent with each other).
  - S1-B2 (note). The comments. `PlaneLayout.cs` has, above the ring loop, "Every task stands where it
    stands with nothing opened ... Opening a task only adds its fan, over the picture", and the type
    comment says only marks are added; `Plane.razor:122` says "The layout follows the session only to
    add or remove the fan of what is opened; no other mark moves." `Plane.razor` changes in nothing
    else, and `OnParametersSet` still lays out again when the opened list differs (`:123-131`).
  - S1-B3 (note, not done as written). The tests. Done: `Opening_a_task_moves_the_others...` is gone and
    `Opening_a_task_moves_no_other_task_and_keeps_their_order_round_the_centre` (`:434`) stands in
    its place; `An_opened_finished_task_stands_at_the_far_end...` is rewritten as
    `An_opened_finished_task_keeps_its_place_in_the_finished_share_and_the_live_tasks_theirs` (`:723`);
    the parts test is rewritten (`:376`, share assertion dropped); the 60-degree test is
    strengthened to equality of the mark (`:466`); the `Over` test is rewritten (`:575`);
    `AssertSeparate` (`:133`) now compares the parts of one fan with each other and says a fan may
    cover another task's mark, and `A_fan_may_cover_another_tasks_mark_...` (`:653`) states it.
    **Differs:** (1) no test states, "relative to the repository's mark", that every mark that is not
    a part of an opened node stands where it stands with nothing opened; the tests that exist
    (`:376`, `:478`, `:496`, and S1-A) state it in plane coordinates, which also needs S1-C. (2) The
    no-overlap tests keep their names (`No_marks_overlap_with_an_opened_task_of_many_parts`,
    `No_marks_overlap_with_an_opened_agent_of_several_attempts_in_a_task_of_many_parts`,
    `No_marks_overlap_when_several_tasks_are_opened_at_once`,
    `No_marks_overlap_when_several_tasks_are_opened_at_nine_live`, `No_two_marks_of_a_region_overlap_...`),
    though what they now check is closed marks, parts of one fan and the region's bounds.
- [ ] S1-C. A region's size depends only on the world: the half-size (`Local.Half`, `:273`) is the
  closed layout's furthest mark plus the allowance for the largest fan any task in the region could
  open to (its `FanReach` and `PartRadius` for the task with most parts, and the `AttemptReach` of an
  agent's attempts, plus `RegionMargin`), never read from what is opened. `Bounds` follows.
  The `Skip` of every test of S1-A is removed (or the test is changed to say why not) and they pass:
  (i), (ii), (iii) and (iv). `PlaneRegionCircleTests` (`PlaneThirdPassTests.cs:11`) still passes (every
  mark in its region's circle, with tasks opened, `:76`, `:91`, `:100`). The cost to state in the summary: a
  region is larger than the closed layout needs, by the allowance.

  Not ticked: the code does what the step is for (a region's size does not depend on what is
  opened) but differs from the step as written in these ways: (1) the allowance is not one largest
  fan; it is worked out per task, grows with that task's own number of parts, and is measured from
  where the task stands (below). (2) The test `A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest`
  (now `PlaneLayoutTests.cs:207`) was not rewritten, as the step and the fates table require; a
  separate test was added beside it. (3) The step says the S1-A tests "pass", and no test was run
  by the verifier.

  Read 2026-12-01, tests not run. `PlaneLayout.Place` takes `extent` as the furthest
  closed mark (`marks`, and the "earlier" mark), then raises it, for every closed task, to the
  task's distance from the centre plus `FanExtent(world, task)`, which is worked out from the world:
  `TaskRadius` for a task with no parts, else `FanDistance(parts) + far`, where `far` is `PartRadius`,
  or `AttemptReach + AttemptRadius` when any part has children, and `FanDistance` is
  `Max(FanReach, PartPitch * (parts - 1) / WidestFan)`. The fan's marks are added after `extent` is
  settled, and `Half` is `Max(SmallestRegion / 2, Ceiling(extent + RegionMargin))`. **As built, not
  as the step words it:** the allowance is per task and grows with that task's own number of parts
  (not `FanReach` alone), and is measured from the task, so a task far out takes a bigger region
  than one near the centre; it is the region's furthest such reach, not the largest fan placed at the
  region's edge. `Bounds` reads `Regions`, so it follows. The bound holds for a task, opened or not,
  every part and every attempt. Shown by `PlaneLayoutTests.cs`: `A_regions_box_is_the_same_with_and_without_a_task_opened`
  (`:745`, regions and `Bounds` equal with a task and a part opened), `An_opened_task_of_twelve_parts_stays_inside_its_region`
  (`:766`), `Opening_any_one_live_task_leaves_every_other_mark_and_every_region_where_it_was` (`:480`),
  `Opening_several_at_once_leaves_every_closed_task_where_it_was` (`:496`);
  `PlaneThirdPassTests.cs` `PlaneRegionCircleTests` (`:11`, with tasks opened at `:76`, `:91`, `:100`);
  and, for the page, `PlaneStableLayoutTests.cs` (no `Skip` left; zoom tests `:252`, `:269`).
  `A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest` (`:207`) is unchanged,
  the new test beside it carrying the new assertion. The cost is real: a region is as large as its
  largest possible fan needs, even closed.
- [ ] S1-D. The stage-1 tests of old behaviour are rewritten as in the fates table that S1-B and S1-C
  did not do: the three that are deleted, the no-overlap tests renamed, and a test that `Reach` and
  `Around` still hold a task and its parts (the first by `PlaneLayout.Reach`, the second as a component).
  `PlaneBehaviourTests.cs:355` is run. A test shows that `Session.Press("Enter")` onto a closed
  task's parts, `Select` of a task, and `Press("Escape")` back out (two presses from a part: the
  first clears the selection and the task stays opened by the focus, the second moves the focus out
  and closes it) change no mark's place but add or remove the fan's marks, and that arrow keys
  between tasks change no mark at all.

  Not ticked; read 2026-12-01, and it is partly done, differently:
  - The three tests to be deleted were not deleted. `Opening_any_one_live_task_leaves_every_other_...`
    and `Opening_several_at_once_...` are rewritten, as `Opening_any_one_live_task_leaves_every_other_mark_and_every_region_where_it_was`
    (`:480`) and `Opening_several_at_once_leaves_every_closed_task_where_it_was` (`:496`), over
    `AssertOpeningMovesNothing`, the helpers `Shift` and `Opening` being gone;
    `An_opened_task_stays_in_the_order_round_the_centre_when_it_stands_on_the_first_ring` (`:611`) is
    still there, unchanged in kind.
  - The no-overlap tests are not renamed (see S1-B3).
  - `Reach`: `Reach_boxes_a_node_and_what_is_inside_it_...` (`PlaneLayoutTests.cs:555`) holds a
    task and its parts, and `Keys_that_open_a_task_ask_for_the_box_of_the_new_layout_...`
    (`PlaneSecondPassTests.cs:804`) checks the box asked for a component's task and its parts, but no
    test was written for this step, and none exercises `Plane.Around` for it beyond that.
  - `PlaneBehaviourTests.cs:358`, the finishing test, is still there (its comment was updated about
    regions); it was not run by the verifier.
  - No test was found that Enter, `Select` and Escape change no mark's place but the fan's, or that
    arrow keys between tasks change no mark. `PlaneBehaviourTests.cs:424`, `:459` and `:489` check
    focus and selection, not marks, and the only component tests of marks standing are the two wheel
    zoom tests of S1-A.
- [ ] S1-E. (human) Used in a browser on a real set of tasks, including one with thirty live tasks
  and a finished one: zooming in and out, arrowing across tasks, opening (Enter) and closing
  (Escape) a task, and opening a finished one, leave every other node where it was; the overlap of
  an opened fan reads as acceptable. A task starting or finishing still moves others (stage 2), and
  is not a failure of this step.
- [ ] S1-F. `design.md` (`:213-217`) is corrected: "There are no kept slots" stays true for stage 1,
  but "An opened task takes a wider share for its parts and its neighbours move aside" is false once
  S1-B is built, and "keeps no history: things move when a task arrives, finishes or is opened" is
  false of "or is opened". They are replaced by what is true: an opened task's parts are drawn over
  the picture from its own place and may cover a neighbour; a region's size follows the world and a
  fan allowance; things still move when a task arrives or finishes. `CLAUDE.md` was searched for
  "kept slots", "move aside" and "keeps no history" and says none of them, so it needs no change for
  this unless it is written otherwise by then. `done/plane_second_pass_plan.md`'s Decisions (it says, at
  `:38`, that a neighbour moves aside) are left as the record, with a note pointing here. (`CLAUDE.md`
  and `design.md` are not written by the task that amends this plan; they are for whoever builds S1-F.)

  Not ticked. The passage of `design.md` (now `:220-229`) was corrected on 2026-12-01 by the task
  that also verified S1-A to S1-D, so it has no verifier other than its author yet.

## Stage 2 (optional, not decided)

Built only if the user wants stability across tasks starting and finishing; they did not ask for it.
Open points (a) and (d) apply here. The steps below are the earlier plan's B, C, E, with D, F and G
replaced by stage 1 (the fan as an overlay is S1-B, the selection and zoom path is (iv) of S1-A and
passes with S1-B and S1-C, and the closing steps are S1-E and S1-F). They are renumbered S2-B, S2-C
and S2-E; where a step's text says "B2", "C2", "E2" or "A1", it means the step of that letter in this
stage, or in S1-A. What stage 1 has built is assumed: the invariants (i) to (iv) already hold, and
stage 2 adds those that need a history. Stage 2 also replaces S1-C's region size (the closed layout
plus a fan allowance) with the high-water ring of S2-E.

The state argument. S2-B1 as first written made `Of` take the state without saying what happens to
the direct callers, and would not compile. It must make the state argument **optional** (`Of(world,
opened = null, state = null)`, giving the stage-1 behaviour when none is given), or update every
direct caller (about 57 lines in six files, see the fates table). It is corrected below.

### S2-B. Slots for live tasks

- [ ] S2-B1. In `PlaneLayout.cs`, `Of` takes the state (live slots, finish serials, high-water ring;
  this step uses the slots and the high-water ring) as an **optional** argument, so that the 57 or so
  direct callers still compile and mean "no state" (or, instead, each of them is updated); a live
  task's mark is placed from its slot
  and fixed ring capacities; `Rings(live.Count, ...)` and the `first *= 1.15` loop are gone, and
  no radius depends on the number of tasks or on what is open. A function that gives the next
  state from the last and the world (lowest free slot, oldest first; freed at finish or removal;
  the high-water ring raised, never lowered) is in `Salon.UI/Plane/`.
- [ ] S2-B1a. `Plane.razor` keeps the state between renders and passes it to `Of` in
  `OnParametersSet` (`:120-135`).
- [ ] S2-B2. Tests over a history (a list of worlds, the state carried from one to the next) show
  adding a task, and one finishing, leave every other live task's mark where it was, that a task
  added after one finished takes its slot, and that the number of rings after a long history of
  finished tasks is that of the most live at once, not of all seen; and that the high-water ring
  does not fall when a task finishes.
- [ ] S2-B3. No two live tasks' marks overlap for 1, 9, 30 and 50 live tasks, as
  `No_live_task_is_left_without_a_mark_for_want_of_room` already asks.

### S2-C. The finished wedge with held serials

(Stage 1 already sizes the wedge by all shown finished tasks, opened or not; here it is fixed by
`FinishedShown` and held serials.)

- [ ] S2-C1. The finished wedge is sized from `FinishedShown` and the "earlier" mark, not from
  `smallCount`, and a finished task's place on it is its held finish serial modulo
  `FinishedShown`; the state function gives the serial when a task is first seen finished. Only
  tasks whose serial is within the last `FinishedShown` issued are drawn (replacing
  `finished.Take(FinishedShown)`, `:176`); the "earlier" mark is drawn when a finished task in
  the world has an older serial.
- [ ] S2-C2. Tests over a history show a task finishing moves that task and no other mark (the one
  finished twenty before folds into "earlier"), that archiving a finished task, in the middle of
  the finished ones, moves no other finished mark and draws no older task in its place, and
  that, after such an archive and after further tasks finish, no two finished marks share a
  place. (Opening a finished task changing no mark outside it is (ii) of S1-A, already passing
  after S1-B and S1-C.)
- [ ] S2-C3. A task that goes from live to finished moves once: a test compares three worlds
  (running, finished, one more finished) and finds only that task's place different each time
  it should be.

### The opened fan as an overlay, and the selection and zoom path

Done in stage 1 (S1-B, S1-D and (iv) of S1-A). Nothing is left for stage 2 here.

### S2-E. Stable regions by a high-water ring

- [ ] S2-E1. A region's half-size is worked out from the repository's high-water ring in the state
  (never lowered), a fixed fan reach and `RegionMargin`, and takes whole steps; `Bounds` follows
  (this step changes `PlaneLayout.Bounds`). It replaces stage 1's size (the closed layout plus a fan
  allowance), and the test S1-C wrote for that size is rewritten to the new one.
- [ ] S2-E2. Tests over a history show opening a task, adding a task to a ring already reached, a
  task finishing and a task archived do not change any region's box, nor the place of any region;
  adding a task that is first given a slot on a ring beyond the high-water changes that region's
  box once, and a region's box then does not fall when tasks finish.
- [ ] S2-E3. If the user chose the grid in open point (d), the cell is that of the largest region of
  its row, and a test shows a region growing moves nothing in its row.

### S2-G. Close

- [ ] S2-G1. (human) As S1-E, and in addition a task starting or finishing leaves every other node
  where it was.
- [ ] S2-G2. `design.md` (`:213-217`), as corrected by S1-F, is corrected again: live tasks hold
  slots, finished ones a serial, regions follow a high-water ring, and the plane keeps that state
  (and so some history) between renders, though it is still never simulated.
  (`CLAUDE.md` is not written by this plan's task.)
- [ ] S2-G3. A task summary with Friction.
