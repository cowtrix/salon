# Submodules a consumer may change: what is left for later

Status: **not in force as a plan, and holds no steps.** It was written by hand on 2026-12-28 as
the whole design. Its first part is now planned in
[SAL-PL-101](SAL-PL-101-submodule-consumer-branches.md), which is in force for that part and
differs from the design as first written. This file keeps what is left for a later plan. A later
planning task reads SAL-PL-101 and the code first.

[SAL-PL-92](SAL-PL-92-git-submodules.md) fills a submodule in a worktree and lets a task move its
pointer. SAL-PL-101 lets a task of no plan in a consumer change the library in the same task, on a
branch of the library that belongs to one branch of that consumer. The library alone decides what
reaches its `main`.

The first use is meant to be Callistemon.Blazor, project-nova's Blazor library, which both
project-nova and salon's page are to use. Moving it out of project-nova is project-nova's own
decision and no part of SAL-PL-101.

## Why

- 2026-12-28, the person: "85 seems tough for iteration on an early library like
  callistemon.blazor."
- 2026-12-28, the person, of what must be thought through first: "salon submodules containing
  their own Desk, parent repositories being able to run plans that include tasks to change a
  submodule, the ability of our source control system to implement pushing to remote".
- NOV-PL-20, the person on 2026-12-26: "a project-nova task on it means a commit inside the
  submodule and a bump here, so salon's worktree fix must let tasks write the submodule".
- 2026-12-28, the person, of the store: "it seems a little bit like a package cache".

SAL-PL-101's "Decided" holds the rest of the person's words.

## Left for a later plan

- **Tasks and gates of a consumer's plan.** A plan's branch needs its own branch in the library,
  and a gate lands both. SAL-PL-101 refuses such a write.
- **Mends inside the library** on the consumer's side. The person, 2026-12-28: "If this is in the
  consumer branch then a mend seems reasonable". Until then a conflict inside the library is the
  person's.
- **The library's side.** The page and the library's Desk show how far each consumer's branch is
  ahead of `main` and behind it. The page also shows a library branch that salon could not set to
  its consumer's pointer, which SAL-PL-101 says only in logs and in what a move answers. A merge of a consumer's branch into `main` is a task in the
  library, under the library's checks and its Desk, and a true merge, not a squash: once the
  consumer has taken `main` back, its branch and `main` are one commit.
- **Who starts a merge into `main`**: the library's Desk when a consumer's branch moves, or the
  person only. Open.
- **Which of the library's checks run in a consumer's task.** Proposed: the consumer's checks
  always, and the library's quick check where the task changed the library. The library's
  `salon.json` would say which is which.
- **Whether a consumer far behind `main` may land.** Proposed: yes, with the distance shown.
- **Pushing.** A consumer pushed before its library branch breaks every other clone, so the
  library is pushed first. Git's `push.recurseSubmodules=check` refuses the other order.
- **A second clone or machine.** A consumer cloned elsewhere has the library only as git made it,
  with no listed library.
- **An opted-in submodule inside an opted-in library.**
- **Carrying a check's pass between repositories**, as
  [`manual/plugins/design.md`](../manual/plugins/design.md) proposes: a pass kept for a commit of
  the library and carried into a consumer whose pointer names that commit.
- **The layering in salon.** Only `Salon.UI` would reference Callistemon.Blazor, and a test would
  hold that, as `SkinSeamTests` holds the plane's seam. Adopting the library in salon's page is a
  plan of its own.
