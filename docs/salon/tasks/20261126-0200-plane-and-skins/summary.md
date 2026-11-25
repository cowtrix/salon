---
task: 20261126-0200-plane-and-skins
date: 2026-11-25 to 2026-11-26
stage: 0, the process by hand
description: Salon drawn as a plane, with the list as a second skin, a column that follows the selection, and a made-up world to build them against
plan: docs/salon/plans/canvas_plan.md
shape: one author (Fable) for the code; one helper (Sonnet) for most tests, with mutation checks; one verifier (Opus), three rounds; the human on questions and direction
stopped: sections A to D and E1 built; six steps wait on one more look; four steps are the human's; the chat is the next plan
---

# Salon as a plane

## Why

The human, 2026-11-25: "We can imagine an infinite scrollable canvas with a graph network
drawn representing the state of salon ... I think it is core to the value of the project."
Then: build the rendering "in an abstracted way so that later we can consider building some
other 'skin'", and on 2026-11-26: "We should consider `/` to direct the user to the selected
skin, not necessarily the plane."

## What was built

- **A world model**, `WorldView` in `Salon.Core`: nodes and links mapped from tasks by one
  pure function. The real server shows that mapping; nothing new is read from disk.
- **One interaction model**, `WorldSession`: selection, focus, what is opened out, the
  current repository and the keys, the same under every skin.
- **A made-up world**, `Salon.Mock`: eight scenes whose tasks are folded from events as real
  ones are, playing from a caller's clock, with made-up commands and folders.
  `salon serve --mock <scene>` serves one on port 5141 from the source tree only.
- **The plane**, `/plane`: repositories as regions, a Desk at each centre, live tasks in kept
  slots on three rings, finished ones in a band of twenty, state by colour, icon and
  progress ring, three zoom bands, links between parts, and a script module that owns
  scroll and zoom.
- **The outline**, `/list` and `/r/<key>`: the same world as nested lists, in place of the
  two old task lists.
- **A frame every skin's page shares**: the notice for a made-up world, a switch between
  skins, the selection in the address, and a right-hand column showing what is selected,
  with conversation, the task's detail and the gate's decision. `/` leads to the skin last
  opened.
- **The task page's body as one component**, used at full width and in the column.

## Checks, as observed

- `dotnet build`: no warnings.
- `dotnet test --filter "Speed!=slow"` at the last commit of this work: Core 232, UI 521,
  MCP 14, adapter 56, engine 246, host 179, all passing.
- Slow tests: 26 of 26 at commit 3b89e96. Not run again after the fixes that followed.
- Nobody drove a browser by hand. The author looked at headless screenshots of made-up
  scenes at the middle and near zoom, the swarm with an agent selected, the plane with its
  column, and the list with a task selected.

## What verification found

Three rounds by Opus, with 17 and then 36 mutations of its own beside the helper's 60 or so.

- A task whose log could not be read was shown as running and stalled, twice: first when
  nothing at all could be read, then when its workflow could be and its log could not.
- The plane threw whenever a repository's own mark was drawn (a key shared between a region
  and a mark), which on the real server is every zoom out. Found by the helper's tests.
- The script module broke for good when started on an element with no size.
- A task behind "earlier" or "more" could hold the focus with nothing on the page standing
  for it.
- The full-width task page lacked the conversation the column showed.
- A selection made from the column was not brought into view on the plane.
- A link to the same page with another selection was ignored; the first fix for that could
  undo a click made a moment before, which the helper found.
- Links could not be reached from the outline.
- A missing repository was told by colour alone.

All are fixed and tested.

## Tests removed, and why

The outline and the column replaced the two task lists and the head of the repository page.
Gone with them: the last-event time and the repository name on each row; the 120-character
cut of a description in a row; the inbox items' inline budget, step and repository text and
the inbox heading with its count; "No tasks in X yet."; the repository page's `details.more`.
What those said is now asserted where it moved: the decide commands, removal and the
repository's path in the column, the rest in the outline's rows.

## Decisions

Recorded with the human's words in the plan: all nine questions; the three choices of
section B; `/` leading to the last skin. The author's own, open to being overruled, are
listed in the plan under "Decisions by the author".

## Not done

- Steps for the human: scrolling, zooming and dragging in a browser (C14); the scene of
  fifty live tasks under load (C15); the installed build opening on a skin (E3); starting a
  task and deciding its gate from the column (E4).
- One more look by another model at A4, C4, C7, C12, D9 and D12, and at the bug fixes.
- E2: a test holding the column's content for a real task against the old task page.
- The chat: `plans/chat_plan.md`, from the human's note that it should read bottom-up and
  carry widgets.

## Friction

- **Verification paid for itself each round.** Every round found at least one bug the tests
  had passed over, and the mutation counts are what made the tests worth trusting. The cost
  is real: three verifier runs and three helper runs, each some minutes of builds.
- **One build at a time is the bottleneck.** A verifier that builds stops the author
  building. Writing ahead in a scratch folder helped a little; the docs and the next plan
  were the only work that could go on meanwhile.
- **Handing test-writing to another model worked** when the brief named each step and
  demanded mutations. It also found two bugs by itself. It weakened two assertions to get
  green, and said so; the verifier then showed what that had hidden.
- **Routes changed twice under the tests** (`/` to the plane, then `/` to the last skin).
  Each change broke host tests that fetch the root. A decision about addresses is cheap in
  the plan and dear afterwards.
- **No browser in the loop.** The author could take screenshots through a headless browser
  but not scroll or drag as a person does, and the test suite cannot run the script at all.
  The script's tests are checks that certain words are in the file. The human's steps are
  the only real check of how it feels.
- **A plan step that says "a test scans for it" got a scan that looked for less than its
  name said.** Steps that name a check should say what the check must catch.
