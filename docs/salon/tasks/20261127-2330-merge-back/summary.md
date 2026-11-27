---
task: 20261127-2330-merge-back
date: 2026-11-27
stage: 0, the process by hand
description: Merge an approved task into the branch the repository is on; name branches from addresses; tag what must not come back; decline, and ask before archiving what waits
plans: docs/salon/plans/where_work_is_plan.md, docs/salon/plans/command_reports_plan.md
shape: one author (Fable); a helper (Sonnet) for the tests, three rounds; a verifier (Opus), three rounds
stopped: built and checked; the mends after the third check are unread; the merge is not drawn on the plane; the human's step remains
---

# Where a task's work is

## Why

SAL-TK-4 built a tooltip service and escalated on a test crash that was not its doing. A
second task, SAL-TK-5, built it again and was approved, and `main` did not change: salon
recorded the decision and left the merge to the human, and the page said only "Approved".
The human asked for the merge to be "a standard last step", and in the same sitting for
branches named `proj/task shortcode`, a tag on a branch that "shouldn't come back", a word
for a task the person gave up as apart from one that failed, and a question before
archiving a task that still waits.

## What was built

- Approving a task merges its branch into the branch the repository is on, fast-forward or
  a merge commit, as the task's last act. A merge that would conflict, or would meet a merge
  or rebase of the person's own, or whose branch was moved, is not begun: the task shows
  "Not merged" with the reason and waits. `salon merge` and the page's Merge try again.
- A task's branch is named from its address: `sal/tk-5`.
- A rejected task's work is tagged `salon/rejected/<branch>`, a declined one's
  `salon/declined/<branch>`. A tag is never moved.
- "Declined" where the page, the CLI, the summary and the Desk said "given up". A task may
  be declined at a gate and after a held merge, as well as after it escalates or stops.
- Archiving a task that waits asks first, declines it, then archives it.
- SAL-TK-5 and SAL-TK-3, which holds the concept ticket SAL-CN-1, were merged by hand.
- A plan for reading build and test output into a report was written and not begun.

## Checks, as observed

- `dotnet build`: no warnings.
- Quick suite at the end: Core 831, MCP 19, adapter 96, UI 2723, host 333, engine 813, all
  passing.
- `Starts_from_separate_drivers_at_once_never_share_an_address` failed once in a whole run
  and passed in seven after. Its cause was not found.
- The slow tests were not run. Nothing was run for real: no task has been approved by this
  build, and the page was not looked at in a browser.

## What verification found

Three readings, each of the mends of the one before.

- First, of merge-back: a merge of the person's own, under way in the checkout, was undone
  by salon when its own merge failed. Also: a branch moved after approval was merged
  unchecked; a task with no outcome committed could be merged; autostash could leave
  conflict markers; resuming an old approved task merged it.
- Second: those were mended. New: a branch's own merge options could leave a merge unmade
  and recorded as made; a tag could be moved off other work; a task declined at its gate
  kept a summary saying it waited; the CLI said "Approved" of a declined task and advised a
  merge it would refuse.
- Third: those were mended, and every step held. New and mended unread: a merge strategy
  set by the person could make an empty merge; the archive's question could archive another
  task chosen while it worked.

The helper's tests found one fault no reader had: the summary written again after a decline
at the gate left the decline out.

## Decisions

The human's: merge on approval, always; branches named from the address in lower case;
merged branches kept; `salon/rejected` and `salon/declined` as tags; declined is not
archived; ask before archiving what waits, decline it first, the same at a gate. The
author's, open: a held merge counts as waiting on the person; a task is merged only as its
outcome is committed, so an old approved task is not merged for being resumed; `salon merge`
runs on the build in use, not the task's own.

## Not done

- The merge drawn as the last mark of a task on the plane.
- The plan for command reports. Scopes.
- A way out for a check that broke off, which is what stopped SAL-TK-4.

## Friction

- **The first reading earned its place.** Undoing the person's own merge would have lost
  their work, and no test of the author's or the helper's would have met it: it needed
  someone asking what else could be in that checkout.
- **Each mend made new faults, fewer each time.** Three rounds, of five, six and three
  findings above low. Stopping after the third with its mends unread is a judgment, and the
  plan says so.
- **Decisions came faster than code.** Naming, tags, declining and archiving were settled
  in six short messages while a helper was still on the first tests. Recording each in the
  plan as it came kept them from being lost, and meant one large change where three small
  ones would have been easier to read.
- **A test helper that may not touch `src/` reported a fault and left its test failing.**
  That was the rule working: the fault was the author's.
- **Renaming branches broke fifty-six tests** that had the old name written into them. They
  now read the name from the task.
- **Salon's own task was not merged by salon.** SAL-TK-5 was approved by the build from
  before this, so the first merge of the feature was made by hand.
