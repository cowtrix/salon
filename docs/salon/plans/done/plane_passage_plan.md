# The plane: passage between scenes, proxies and rings

What the human said on seeing the plane as scenes (`done/plane_scenes_plan.md`), and what
is built for it.

## Why

The human, 2026-12-01, of build `79ae358`:

- "transitions between layers could be worked on, as it is a hard jump between layers
  instead of a smooth zoom and pan. Maintaining container shape would help here - plans
  remain rounded squares instead of fitting rectangles."
- "we might show externally linked entities (e.g. the plan gate linking back to the
  owner) as sort of "proxy" objects outside the container, clicking on them would switch
  the selection to those objects, and the link would be more explicit (currently the
  arrows leading the edge of the container are somewhat ambigious as to what they
  actually link to)."
- "selected state in the top-level desk view conflicts with this new flow (select an
  entity, back out of it, and the entity is still "selected" with the dotted line effect,
  but not with any real consequence in the UX)."
- "The "tiny dot" in our step is also a relatively flawed way to show child state
  (currently, letters like `g` draw over the dot, it is too small, and unclear what it
  actually represents). We might consider using segmented arc pieces around the circular
  shape to clearly show completed, in progress, failed etc steps as segmented and
  sequential pieces of the parent."

## Shape (the author's, open to the human)

- **Passage.** Going into a thing, the new scene is first put exactly where that thing's
  mark was on the screen, at the mark's size, and the view then glides until the scene
  fills it. Coming out is the same backwards: the mark of what was left starts where its
  bound was and the view glides out to the scene above. The page writes the passage as
  an attribute with the scene, and the module acts on it before the scene is painted, so
  the new scene is never seen at the old view. A change between scenes of which neither
  holds the other is a cut, as now. With reduced motion every change is a cut.
- **A plan's bound is a square** with the corners of a plan's mark, so the mark and the
  bound are one shape at two sizes. A wide plan leaves room above and beneath its steps.
- **A proxy** is a mark outside the bound for a thing that is not in the scene. It is
  drawn as that thing is, fainter and smaller, with its name, and selecting it selects
  the thing.
  - A link with an end outside the scene runs to a proxy of that end: the end itself
    where it holds the scene, else the thing beside the scene's own line that holds it
    (another task, not that task's agent).
  - Flow runs from and to a proxy of what holds the scene. A plan's: from the Desk at
    the left into each first step, and from each gate to the Desk again: at the right
    for a gate with nothing to its right, and beneath the bound for one with a step in
    the way. A task's: from its step or Desk at the left into its first part, and back
    from its last. So a task's ring of parts has its gap at the left, not the top.
  - No line ends at a bound's edge, and none runs out of view.
- **The dashes of focus** are drawn only while the keyboard is in use on the plane, as
  the accent already was. After a click or the wheel nothing is dashed, until an arrow,
  Enter or Tab is pressed: the module marks the plane `pointed` meanwhile.
- **A ring in place of dots.** A closed plan, step, task or agent has a ring round its
  mark cut into one piece for each thing it holds, in order from the top, clockwise,
  each coloured by state; a piece that runs pulses. A plan's ring is square as it is.
  The ring takes the place of a task's arc of progress and of an agent's turning arc.
  Nothing is drawn inside the mark for what it holds.

## Steps

- [x] **1** The dashes of focus show only under `:focus-visible`, and not after a press or the wheel. Test of the stylesheet and of the module's text.
- [x] **2** `PlaneMark` draws the ring of pieces and no dots; a mark with a ring has no arc of progress and no turning arc; the key says so. Tests.
- [x] **3** `PlaneLayout`: a plan's bound is a square with nothing outside it; a task's parts leave their gap at the left; proxies have places outside the bound that overlap nothing, and the picture's bounds hold them. Tests over made worlds and every mock scene.
- [x] **4** `Plane.razor` draws the proxies, runs flow and outside links to them, and selects the thing when one is pressed; no line ends at the bound's edge or far off. Tests.
- [x] **5** Passage: the page writes it with the scene, `plane.js` puts the new scene where the mark or the bound was and glides; a cut where neither scene holds the other, and with reduced motion. Tests of the attribute; the glide looked at in a browser.
- [x] **6** (human) The human has looked at it. Looked 2026-12-01, build `818329e`: "This is fit for purpose for now".

## Known and left

- During a passage only the view moves. The scene left is gone at once; it does not fade.
- A proxy of the Desk stands at each side of a plan's scene when the plan has a gate, and
  once more beneath for each gate that is not the last: one thing drawn several times.
- A proxy takes a press and no key. Escape still goes up.
- A wide plan's steps are smaller on the screen than they were, the square being as high
  as it is wide.
- An agent with one attempt has a whole ring round its circle.
- The line from a gate to its Desk beneath runs straight down, behind any step under the
  gate.
- A turn of the wheel or a move by key in the first moments of a passage holds the view
  to its limits at once, which shows as a small jump.
- Going two scenes at once, as from the top to a task of a plan by the column, the scene
  opens from the mark of the plan, the nearest thing that was drawn.
- Escape alone does not bring the dashes back after a press: an arrow, Enter or Tab does.
  A Tab into the plane from elsewhere does not either, the key being pressed elsewhere.
