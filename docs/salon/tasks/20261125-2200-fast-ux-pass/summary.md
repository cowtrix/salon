---
task: 20261125-2200-fast-ux-pass
date: 2026-11-25
stage: 0, outside the process at the human's direction
description: A fast pass over the page with the human, and the rename of run to task
plan: none while it happened; docs/salon/plans/canvas_plan.md section A closes it
shape: one author and the human, turn by turn, on a preview server; one helper on another model for the wording of the docs
stopped: when the human asked for a plan for the plane; nothing here is verified and 51 page tests fail
---

# A fast pass over the page

## Why

The human, 2026-11-25: "It's a little onerous to go back and forth between suites right now -
let's enter a quick period of faster, direct iteration where we aren't dogfooding our process.
We just want to smash some UX design out."

It began as a folder picker for adding a repository, planned and half built inside the
process, and was turned into a pass over the whole page.

## What was built

- **A left sidebar** on every page: all tasks, then each repository. It collapses to a strip
  of round icons. A count shows only where something waits on the human.
- **A repository's icon**: its first letter on a colour made from its name, or the
  repository's own `docs/salon/icon.svg`, `.png`, `.jpg` or `.webp` up to 256 KB.
- **A folder picker** as a general component in a dialog: a path bar, back and up, a
  scrolling list, and the folder last used kept in the browser. The server lists the
  folders, since a browser's own picker never gives a page the path.
- **Add repository** is that picker; only a git repository not yet added can be chosen.
- **New task** is a button and a dialog. Repository shows only when there is more than one;
  workflow and budget are under Options.
- **A page per repository** at `/r/<key>`, with removal behind a menu.
- **Lists show less**: state, the first line of the description and when it last moved.
  The task page folds its facts under Details.
- **Run became task everywhere**: the page, addresses (`/r/<key>/tasks/<id>`), the command
  (`salon task`, `--description`, `--description-file`, `--task-id`), code names, the
  folder `docs/salon/tasks/`, `task.json`, `task.lock`, and `taskStarted` and
  `taskFinished` in logs. The task's text is its description. Nothing reads the old names.
  This repository's folder was moved and its three local logs rewritten.

## Checks, as observed

| Command | Result |
|---|---|
| `dotnet build` | 0 errors |
| `dotnet test --filter "Speed!=slow"` after the rename | Core 206 of 206, adapter 56 of 56, tools 14 of 14, engine 229 of 237, UI 52 of 98, host 154 of 159 |
| engine tests after fixing test data | 235 of 237, then the remaining two seen passing on their own; the whole set was not run again |
| slow tests | not run |

The 46 UI failures and 5 host failures are tests of the page as it was. The sidebar icons
were added after the last test run; nothing was run for them. The page was looked at by the
human on the preview and never by the author.

## Decisions

- "Task" for what was a run (human, 2026-11-25: "Task is fine").
- The rename goes all the way, with no reading of old names (human, 2026-11-25, choosing
  "Everything, no compatibility").
- By the author: the task's text is "description"; `salon task` replaces `salon run`;
  finished plans and earlier summaries keep the word run; an icon over 256 KB is ignored.

## Not done

- No step was verified by another model. No plan described the work while it was done.
- The page tests were not rewritten.
- `plans/repository_picker_plan.md` describes a design that was replaced.
- `design.md` section 15 has an address kind "Task" that may now collide with this one.
- The installed server shows nothing for this repository until this is committed and
  installed, since the old build reads `docs/salon/runs/`.
- The collapsed state of the sidebar is not kept across a reload.

## Friction

- **The process cost more than the work for small visual changes.** A plan, tests and a
  suite run for a folder picker were under way when the human stopped them. Turn-by-turn
  work on a preview gave six rounds of design in the time one verified step takes. The
  human wants this considered as a workflow salon supports.
- **An installed build cannot show uncommitted work**, so the fast period needed a server
  from the source tree on a data folder of its own. The human met this as a surprise.
  Salon has no sanctioned way to preview a working tree.
- **The first picker was built in the wrong place and shape**: inline, under the list, then
  in a sidebar too narrow for it. The human asked why it was custom at all. The reason, that
  a browser's picker gives no path, was in the plan and had not been said to the human.
- **The author built before thinking about the whole page.** The human had to ask for
  progressive disclosure and for the word "run" to go; both were visible faults.
- **A wide rename by script went better than feared and still needed the compiler.** A
  protected verb, `RunIn`, also protected `RunInfo`; a rule for the command word `"run"`
  changed test ids that happened to be `"run"`; a nested class named `Run` became the type
  `Task`. Each was found by building or by a failing test, none by reading.
- **The author went quiet during the rename** and was prompted many times to say what was
  happening.
- **Leaving the process leaves a debt that the process then has to price.** Fifty-one tests
  describe a page that is gone, and the next plan may replace the page again.
