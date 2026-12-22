---
task: none
date: 2026-12-23
by: hand
---

# Pausing on the page: hard to find, and Pausing looks like Paused

The person, 2026-12-23: "there doesn't seem to be any way in the UX to pause a repo."

## What is there

The move exists, and the installed build (`815c4551`) has it. SAL-PL-52g gave a repository's
toolbar Pause, Resume and Abort. They are drawn only while the repository itself is selected, and
the plane hardly offers that. Read from the code, not tried on the page:

- The mark at the centre of a repository's circle is its Desk. `Plane.Shown` leaves the
  repository's own mark out wherever there is a Desk, and the circle and its name take no press.
- The repository's name in the sidebar moves the plane there and selects nothing
  (`WorldSession.GoTo`). With nothing selected, the column shows the Desk (`WorldSession.Subject`).
- What selects a repository is its name in the breadcrumbs above the column's heading, or its row
  in the list.

`salon pause repository`, run in the repository's folder, does the same.

## Friction

- **Pause for a repository is out of sight on the plane.** A person who looks where the repository
  is drawn, or presses its name in the sidebar, is shown the Desk.
- **The Desk's Pause is easily taken for the repository's.** It stands where a person would look for
  the repository's, with the same label and the same tip, "What runs goes to its next safe point".
  It stops only the Desk's turns (SAL-CN-15): tasks go on, and ready steps still start.
- **Pausing is not told apart from Paused at a glance.** With the repository paused, plan SAL-PL-59
  was taken for paused while its task SAL-TK-683 was still in its review step. The person, on
  looking again, 2026-12-23: "perhaps it is not quite obvious enough - pausing is an active state
  that should have a pulsing effect similar to executing, because that communicates action".
  In `salon.css` the two states share the `--paused` colour and the dashed edge of a held mark, and
  neither moves. They differ by a small sign on the mark and by the word. Running pulses, in the
  mark's edge, in the ring of what a mark holds (`plane-pulse`) and in a dot (`pulse`).
  Proposed: Pausing keeps the pause colour and pulses in the places Running does; Paused stays
  still. As with every animation, it is off under `prefers-reduced-motion`, where the sign and the
  word still tell the two apart.

None of these is tracked yet by a plan step or a task.
