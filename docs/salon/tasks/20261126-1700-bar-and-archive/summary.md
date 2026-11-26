---
task: 20261126-1700-bar-and-archive
date: 2026-11-26
stage: 0, the process by hand
description: One bar for messages and commands, archived tasks, a clearer plane, and a Desk in every repository
plan: docs/salon/plans/bar_and_archive_plan.md
shape: one author (Fable) for the code; one helper (Sonnet) for the tests, with mutations, two runs; one verifier (Opus), two rounds
stopped: built and checked twice; G3 waits on a third check, E3 is the human's
---

# A bar, an archive and a clearer plane

## Why

Two rounds of feedback from the human on 2026-11-26, after using the plane. The first: a
"universal search/command/chat input bar"; more zoom out; circular regions; "Unclear what
individual icons represent"; overlapping arrows; "Clicking on the canvas shouldn't deselect
the current node"; breadcrumbs; and "Allow archiving". The second: archiving "should return
focus to the parent node"; the bar centred; "Every repo should have a desk, always"; and
two that reach into the engine and went to a plan of their own.

## What was built

- **The bar.** One input in the header. Plain text goes to the listener, the nearest thing
  to the selection that may be talked to, which is named beside the input. A line that
  begins with `/` is a command: `/find`, `/archive`, `/unarchive`, `/view`, `/close`,
  `/help`.
- **The plane.** Zoom out to a third of the window; regions as circles; a key to the marks
  and signs; links between the same two marks on their own paths; no deselecting by a
  press on the empty plane; the selection stepping out when the person zooms out.
- **The column.** The way down to the selection, and a Close.
- **Archived tasks.** Left out of every list, count and skin, found by `/find` or their own
  address. Kept in `archived.json` in the machine's data folder.
- **Second round.** A selection whose thing goes falls to what held it. The bar sits in the
  middle. Every repository has a Desk, which cannot be talked to yet.

## Checks, as observed

- `dotnet build`: no warnings.
- `dotnet test --filter "Speed!=slow"` at commit 4358ab6, run by the author: Core 234, UI
  1109, MCP 14, adapter 56, engine 263, host 203, all passing.
- Slow tests: not run.
- The author looked at three headless screenshots. Nobody drove a browser by hand.

## What verification found

First round, at 7dab2b7:

- Zooming out let go of the selection whenever the zoom fell, whoever made it fall: going
  to a repository from the sidebar, or the arrow keys gliding the view, dropped it.
- Stepping out to nothing left the focus inside the task, which stayed opened.
- A list of archived tasks that could not be written threw an error that would end the
  page.
- Enter on `/unarchive` with no words brought back a task nobody had picked.
- The wheel over the key zoomed the plane.

Second round, at 4358ab6, all of those verified, and from the Desk in every repository:

- A missing repository no longer looked missing on the plane: its own mark was gone and
  its Desk was drawn as waiting.
- A Desk that cannot be talked to still took the place of a conversation, holding the
  detail to under half the column with nothing beneath it.
- A walk to a surviving ancestor that would never end on a world whose parents form a
  ring. No source makes one.

## Decisions

The author's, in the plan under "Decisions by the author": plain text is always a message;
zooming out steps the selection out at twice over; archived tasks are the machine's fact,
not the repository's; a running task cannot be archived; the key starts closed.

## Not done

- G3's mending is not yet checked. E3 is the human's.
- Task names with icons, and acting on a task that waits, are in
  `task_names_and_intervening_plan.md`. The second waits on the human's answer.

## Friction

- **"Zoomed out" was read off a number.** The first version took any fall in zoom for the
  person zooming out. The page cannot know who moved the view; only the script can, and it
  now says. The same lesson as the last pass: what the script knows has to be asked of it.
- **The script is still checked as text.** Four of this task's defects lived there or at
  its edge, and the tests for their fixes match strings. This is the fourth summary to say
  so; it wants a plan of its own, not another line here.
- **A small change to the world reached everywhere.** "Every repository has a Desk" was
  nine lines and broke thirty-seven tests, changed what the column shows by default, and
  hid a missing repository. The verifier found the consequences, not the author.
- **The helper's first mutation runs lied.** It restored files keeping their old times, so
  nothing was rebuilt and every mutation looked caught. It noticed, and ran them again.
- **Building is one at a time.** With memory tight, the author cannot build while a helper
  or a verifier does, so the code for the next piece was written blind and built later. It
  cost one missing `using`.
- **Feedback arrived mid-check.** The second round came while the first was being
  verified. Folding it into the same plan kept one place to look; it also means the plan's
  status paragraph is now the hardest part of it to read.
