---
task: 20261218-2010-pinned-build-resume
date: 2026-12-18
by hand: bringing Nova in line with SAL-PL-49, and answering NOV-TK-16's choice 59
---

# A task resumed on its old build refused a config the installed build accepts

After SAL-PL-49 landed and the server was restarted on `429d29256ebf`, Nova was brought in line
with the new texts: `AGENTS.md` gained a map of Nova's documents (`8f3dae75`), and `salon.json`
replaced the `strong` model alias with `"specialist": "claude-code/opus"` in `roleModels`
(`68fe1c6f`), which SAL-TK-543 had made valid. `salon validate` passed on every workflow.

## Friction

- **A task resumed on its old build refused a config the installed build accepts.** 2026-12-18,
  Nova, NOV-TK-16 (`20261218-1526-plan`).

  What happened: NOV-TK-16 started at 15:26 on build `3bf3be5cf145`, before SAL-TK-543, and
  stopped at choice 59. At 20:07 the person answered the choice. Salon handed the task over to
  its own build, as `docs/salon/manual/installing.md` says: "A task stays on the build that
  started it. `decide` and `resume` hand over to that build." That build read Nova's current
  `salon.json` and refused it: "docs/salon/salon.json is not valid: Give 'specialist' a library
  agent role, or use the default provider for desk and owner." The answer was recorded, but
  nothing drove the task. Nothing on the page said that the task was on an old build, or that the
  config was valid for the build in use.

  Worked round: `68fe1c6f` was reverted (`0f36974a`) and `salon resume 20261218-1526-plan` run.
  The resumed planner also misses what landed since its build, such as a step being told its task's
  start commit (SAL-TK-546), which the person's answer relied on.

  The person, 2026-12-18: "Resuming a task should resume on the built salon version, not a pinned
  version."

  Proposal: `resume`, `decide` and an answer that restarts a task run on the installed build, not
  the build in the task's `task.json`. The hand-over in `Program.Elsewhere` (`HandOver.Choose`)
  then applies to none of them, and `installing.md` says the new rule. The installed build must
  read a task's log and files written by an older build, and tests show that it reads each kind of
  event a resumed task meets. Where an older log cannot be read, the refusal
  names the task, the build that wrote it and what it could not read.

  Follow-up: Nova's `salon.json` gets `"specialist": "claude-code/opus"` back, and loses the
  `strong` alias, once NOV-TK-16 has ended or the proposal has landed.

  Tracked by: SAL-TK-562 (`20261218-2045-reviewed`).
