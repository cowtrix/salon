# Submodules a consumer may change: consumer branches in a listed library

Status: opened 2026-12-28, by hand, from a conversation with the person. It is a design to be
agreed, with no address yet and no step begun. `salon plan address` gives it one. The steps are an
outline: a planning task reads the code and writes them in full before the plan is approved.

[SAL-PL-92](SAL-PL-92-git-submodules.md) fills a submodule in a worktree and lets a task move its
pointer. A library is changed there by a task in the library's own repository, then a second task
in the consumer moves the pointer (its Choice 85). This plan lets a task in the consumer change the
library in the same task, on a branch of the library that belongs to that consumer. The library
alone decides what reaches its `main`.

The first use is Callistemon.Blazor, project-nova's Blazor library, which both project-nova and
salon's page are to use.

## Why

- 2026-12-28, the person: "85 seems tough for iteration on an early library like
  callistemon.blazor."
- Under Choice 85 a change that crosses the boundary takes two tasks, two landings, and a push and
  a fetch by the person between them. The consumer's checks see the library change only after the
  library has landed it.
- project-nova's own plan assumed the other way. NOV-PL-20, the person on 2026-12-26: "a
  project-nova task on it means a commit inside the submodule and a bump here, so salon's worktree
  fix must let tasks write the submodule".

## Terms used here

- **Library.** A repository that others hold as a submodule, cloned once on the machine and
  listed with salon. It has its own `salon.json`, checks and Desk.
- **Consumer.** A repository listed with salon that holds the library as a submodule and has
  opted in for it.
- **The consumer's library branch.** The branch `consumer/<consumer's key>` in the library. The
  pointer on the consumer's own branch is always a commit of it.
- **Twin.** The branch in the library that goes with a branch salon keeps in the consumer. The
  consumer's library branch is the twin of the consumer's own branch. A plan's branch and a task's
  branch have twins too.

## What is there already

Read on 2026-12-28 at `97f554317`. Nothing was run but the git commands named.

- A worktree's submodule is filled by `GitRepository.Fill`
  (`src/Salon.SourceControl.Git/GitSourceControl.cs`). The files come from the submodule's
  repository in the consumer's main checkout, and are written out as plain files. The folder has
  no git folder of its own.
- A step's tools refuse a write into a submodule (SAL-PL-92, the author's choices).
- `MoveSubmodule` refuses a commit that no remote-tracking branch of the submodule holds.
- Two moves of one pointer that git cannot merge go to the person, with no mend
  (`src/Salon.Engine/PlanBranches.cs`, and SAL-PL-92's choices).
- After salon moves the main checkout, the submodule's checkout there follows the pointer, where
  it was at the old commit and holds no uncommitted change.
- `IRepository` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) has no fetch and no
  push. It has `MergeCommits`, which merges two commits without a checkout, and `AdvanceBranch`,
  which moves a branch only from the commit expected.
- A plan belongs to one repository. SAL-PL-92: salon "keeps no branch in a submodule, never moves
  two repositories in one landing, and shows or undoes no change inside a submodule."
- A Desk belongs to one listed repository. A Desk's draft is refused "for a target of another
  repository" (`manual/server.md`).
- The machine lists two repositories, salon and project-nova. Salon has no `.gitmodules`.
  project-nova has three submodules, all initialised, and no remote. Salon's `main` was 77 commits
  ahead of `origin` (`git rev-list --left-right --count`).
- Callistemon.Blazor is still the folder `web/Ui` of project-nova, 101 tracked files. NOV-PL-20
  dropped its step that split it out, as salon then carried no submodule into a worktree. It has
  no repository of its own that I found.
- SAL-PL-92's two human steps, `SAL-PL-92e` and `SAL-PL-92m`, are not done. Filling has not been
  tried on a real repository, and its cost in time and disk is not measured.

## Decided

- 2026-12-28, the person, of what must be thought through first: "salon submodules containing
  their own Desk, parent repositories being able to run plans that include tasks to change a
  submodule, the ability of our source control system to implement pushing to remote".
- **Each consumer develops on its own branch of the library, and the library owns `main`.**
  2026-12-28, the person: "Perhaps a better rule is that submodule salon checkouts must develop on
  their own branches, e.g. one for salon and one for project-nova, and it is the merging back into
  main from contributors that is the thing the submodule must own entirely." This replaces Choice
  85 of SAL-TK-997 for a submodule that is opted in.
- **The library side is merged first, so what is landed is in the library.** 2026-12-28, the
  person: "I think we could enforce this just to say that merging the branch in the upper repo
  back into main first require merging all submodules into the consumer branch? So if something
  is landed, it is by definition in the available version of the submodule?"
- **A mend may work inside the library on the consumer's side.** 2026-12-28, the person: "If this
  is in the consumer branch then a mend seems reasonable".
- **It is opted into, for each submodule.** 2026-12-28, the person: "Yes I think this deeper
  salon submodule integration should be opt in on the parent and only for submodules setup for
  salon."
- **Salon may push or fetch where the design needs it.** 2026-12-28, the person, of Choice 86 of
  SAL-TK-997: "I'm not attached to the salon never pushes idea - this was more of a description
  than a proscription." What salon pushes, and when, is still open below.

## The design proposed

None of this is built. The person has agreed the rules under Decided; the rest is the author's.

### One store

- The consumer's `salon.json` names the submodule's path and the listed repository behind it.
  That is the opting in. A submodule not named stays as SAL-PL-92 built it: filled, read-only, and
  moved by `move_submodule`.
- Salon refuses the setting where the repository named is not listed, or has no `salon.json`.
- For a submodule opted in, salon reads and writes the listed library's repository only. It fills
  worktrees from it, commits the consumer's library work into it, and keeps the consumer's library
  branch and the twins there.
- So nothing is copied between stores, and the library's Desk sees every consumer's branch as a
  branch of its own repository.
- 2026-12-28, the person: "it seems a little bit like a package cache". It is one, of source: an
  entry is a commit and never changes, and the consumer's pointer is its lock. It differs in that
  a consumer writes to it, on its own branch, and that it has an owner who judges what reaches
  `main`.

### A task that changes the library

- A write scope that names files inside the submodule, such as `Modules/X/**`, allows the writes.
  A scope without them refuses, as now.
- The folder has no git folder, so salon finds what changed inside by building a tree against the
  library's repository with an index of its own. Write scope, putting files back, the diff and the
  review all read that.
- When a step's work is committed, salon commits the library's files into the library, with the
  recorded commit as parent, and records the new commit as the pointer in the consumer's commit.
  One task carries both, and the consumer's checks judge them together.
- Salon keeps a ref in the library for each task's branch and plan's branch of the consumer, and
  drops it with that branch. Without one, git may prune the commits.
- Where a step's scope reaches inside, its prompt and its reviewer's carry the library's
  `contextFiles` beside the consumer's.

### A landing

Take two tasks that both changed the library from commit L0, making L1 and L2. Task A lands, and
the consumer records L1. When task B lands:

1. Salon merges L2 with the twin of the target, which stands at L1, and makes L3. It does not
   move the twin yet.
2. Salon merges in the consumer with the pointer set to L3. The pointer is set by this rule, and
   is never merged or judged.
3. The landing's checks run on that result.
4. Where they pass, salon moves the twin, then the consumer's branch.

- Where one library commit contains the other, the later one is taken and nothing is merged.
- Where L1 and L2 conflict by lines, the consumer's usual mend resolves it, with the conflicted
  files inside the library in its scope.
- A run cut off between the two moves leaves the library one commit ahead of what the consumer
  records. The next landing builds on it.
- The same steps serve a task into the consumer's branch, a plan's step into the plan's branch,
  and a plan's gate into the consumer's branch.
- What holds: the pointer on the consumer's branch is a commit of the consumer's library branch.
  Where it is not, someone moved it by hand, and salon says so.

### The main checkout

- After a landing, the consumer's main checkout follows the pointer, as now. Its submodule first
  needs the new commit, which salon fetches into it from the listed library. That fetch is between
  two folders of the machine.

### The library's side

- A merge of a consumer's library branch into `main` is a task in the library, under the
  library's checks and its Desk. No task of a consumer writes `main`.
- It is a true merge, not a squash. Once the consumer has taken `main` back, its branch and `main`
  are then one commit. A squash would leave them apart for good.
- A consumer takes `main` by merging it into its library branch, through the steps of a landing.
- The page and the library's Desk show how far each consumer's branch is ahead of `main` and
  behind it.

### Pushing

- Nothing above needs a network. A consumer pushed before its library branch breaks every other
  clone, so the library is pushed first. Git's `push.recurseSubmodules=check` refuses the other
  order for a push by hand.

## How it meets the plugins design

[`manual/plugins/design.md`](../manual/plugins/design.md) is a proposal, and this bears on three
of its parts.

- **How far to separate a plugin.** It says a separate repository makes a change across the
  boundary "cost two reviews and two landings". Here the crossing costs one task. The second
  review moves to the merge into `main` and can cover several changes.
- **The clean checkout.** It asks to "try the build from a clean checkout outside the consumer's
  directory". The library's own check runs in the listed library, where no consumer's settings
  reach it. The consumer's checks prove the composition.
- **Who established a pass.** It says a package cannot certify its own contents. Here salon ran
  the library's check itself, on a commit it holds. A pass could be kept for each commit of the
  library and carried into a consumer whose pointer names that commit. Carrying a pass across
  repositories is still only proposed there, and is not a first step here.

The library is a layer below the page's own code. In salon, only `Salon.UI` would reference
Callistemon.Blazor, and a test would hold that, as `SkinSeamTests` holds the plane's seam.

## Open

- **Who starts a merge into `main`.** The library's Desk when a consumer's branch moves, or the
  person only.
- **Which of the library's checks run in a consumer's task.** Proposed: the consumer's checks
  always, and the library's quick check where the task changed the library. The library's slower
  checks run at the merge into `main`. The library's `salon.json` would say which is which.
- **Whether a consumer far behind `main` may land.** Proposed: yes, with the distance shown.
- **What salon pushes, and when.** It may push now. Proposed for a first build: nothing, and the
  person pushes the library before the consumer.
- **A landing that is reverted, declined or squashed.** A revert in the consumer puts the old
  pointer back, but the consumer's library branch still holds the work. A later landing would
  merge it in again. The twin must be set back with the consumer's branch, and how is not worked
  out. Nor is what a squash of a task does to its library commits.
- **A second clone or machine.** A consumer cloned elsewhere has the library only as git made it,
  with no listed library. Not considered yet.
- **A submodule inside a library that is opted in.** Not considered yet.
- **A pointer moved by hand** off the consumer's library branch. Salon can say so; whether it
  refuses to land onto it is not decided.
- **The cost of a fill.** Still unmeasured, and now paid from the listed library.
- **The simulated repository** holds a submodule only as SAL-PL-92 needed. What it must hold for
  these tests is not looked at.

## Steps

An outline, in the order of what waits on what. A planning task writes the steps in full.

- [ ] **The trials SAL-PL-92 still owes.** `SAL-PL-92e` and `SAL-PL-92m`, by the person, on
  project-nova. This plan builds on the fill they try.
- [ ] **Opting in.** The setting in `salon.json`, and what refuses it.
- [ ] **Fill from the listed library** for a submodule opted in.
- [ ] **See what changed inside a filled submodule.** Write scope, putting back, the diff, the
  review.
- [ ] **Commit a step's library work** into the library, with the pointer in the consumer's
  commit, and a ref that keeps it.
- [ ] **Twins for a task's and a plan's branch.**
- [ ] **A landing merges the library first** and sets the pointer by rule. Both branches move
  after the checks. A run cut off between them recovers.
- [ ] **A mend inside the library** on the consumer's side.
- [ ] **The main checkout follows**, with a fetch from the listed library.
- [ ] **What agents are told.** The library's `contextFiles`, and `Texts/submodules.md`.
- [ ] **The library's side.** The distance of each consumer's branch from `main`, the merge into
  `main` as a task, and a consumer taking `main`.
- [ ] **The documents.** `manual/workflows.md` on submodules, SAL-CN-9, and the parts of
  `manual/plugins/design.md` named above.
- [ ] **Try it on Callistemon.Blazor**, by the person: a repository for the library, listed with
  salon, with project-nova as its first consumer.

Adopting the library in salon's page is a plan of its own, after this one.
