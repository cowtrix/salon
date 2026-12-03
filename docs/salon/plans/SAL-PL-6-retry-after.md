# A retry that waits on a task

`salon retry <task> --after <address>` records that an escalated task is to be run again
once another task is merged. Nothing then acts on it, for a task of no plan. This plan has
the server act on it, the page offer it, and the Desk told of it. It carries steps f2d to
f2f of `done/SAL-PL-5-ideation-and-suggestions.md`.

The human, 2026-11-28: "Yes in general our dependency system is required here I think
(e.g. after TK task, after PLa plan step)". On 2026-12-02, asked which of SAL-PL-5's open
F steps go on: "F2 only".

Territory: src/**, tests/**
Budget: 1,600,000

## What is there already

- `salon retry <task> --after <address>` (`Program.cs`) calls `Driver.RetryAfterAsync`. It
  refuses a task that is not waiting after escalating, an address that is not a task's, a
  task of no such address, the task itself, and a task that ended without being merged.
  Otherwise it appends `WaitSet` with the address, the note and who set it, and runs
  nothing. `TaskState.WaitsOn` holds the address; a retry, a decision or a raised budget
  clears it.
- `Driver.BringUpToDateAsync` (`salon update`) brings an escalated task up to the
  repository's commit, or its plan's branch, and leaves it waiting.
- `TaskLauncher.RetryAfterAsync` launches `salon retry … --after …`. Nothing calls it.
- The Desk's status line of such a task says it waits for the address to be merged
  (`Desk.cs`). The page shows nothing of the wait.
- For a task of a plan, the owner's `retry_task` with `after` is carried out:
  `OwnerNews.Asks` holds the ask until that task is merged into the plan's branch, or
  settles it as failed where that task ended unmerged, and `PlanRunner` then brings the
  task up to date and retries it. Nothing reads `WaitsOn`.

## Decided

- 2026-12-02, the human: a proposal's address is not waited on, and F1 (a proposal that
  follows another) is dropped. A retry waits on a task only.

## The author's choices

- The server does what `salon retry` and `salon update` do, through the launcher, as
  `PlanRunner` does for an owner's ask. It rests on the Host writing nothing itself.
- A task whose awaited task ends without a merge goes back to waiting on the person, its
  wait cleared and the reason recorded. It rests on F2d as written in SAL-PL-5.
- The budget, reckoned by the sizes of SAL-PL-8 from this
  repository's past `reviewed` tasks (small 228,000, medium 544,000): a and b medium, c
  small, 1,316,000, and a sixth more for the owner.

## Steps

- [x] [[a]] {by SAL-TK-108} The server retries a waiting task. On its regular look at each listed
  repository, for a task of no plan that waits after escalating with `WaitsOn` set: once
  that task is merged, it brings the task up to date and runs its failed work again, with
  the note `WaitSet` carried, once; where bringing it up to date would conflict it
  retries nothing and the task says why. Where the awaited task ends without a merge, the
  wait is cleared with the reason, and the task waits on the person. A server started
  later takes up what waits. Tests cover each.
- [x] [[b]] {by SAL-TK-109} The page offers it. Retry on a task of no plan that waits after
  escalating may name a task to wait for, sent through `TaskLauncher.RetryAfterAsync`, and
  a refusal is shown as the command gave it. A task that waits so shows what it waits for.
  Tests in `Salon.UI.Tests`.
- [x] [[c]] {by SAL-TK-110} The Desk is told. Its standing text says that a task which stopped for want of
  another's work may be retried after it, and to say so to the person in place of
  proposing the work again. Tests find the words.
- [x] [[d]] {after a, b, c; gate} What the plan built lands.
- [ ] [[e]] {after d; human} A task escalated for want of another's work is set to wait
  for it on the page, and is retried by the server when that task is merged.
