# Plans that hold up when steps collide

Steps of an approved plan that wait on nothing start at once, each on a branch of its own.
Where two change the same lines, the one that ends second can only escalate, and neither its
owner nor `salon update` can bring it on. And what a task cannot do as briefed, a note can
withdraw for its author but not for its reviewer. This plan has collisions seen when a plan
is written and approved, resolved by the task where they happen, and has the reviewer judge
what is now asked.

The human, 2026-12-03: "make sure to document this failure so we can build more resilient
workflows. For instance, would a planning agent have caught this lack of dependency?" Then,
of the fixes listed: "Yes, write SAL-PL-11 through the planner".

Territory: src/**, tests/**
Budget: 3,900,000

## What happened, 2026-12-03

- SAL-PL-10a, SAL-PL-10f and SAL-PL-10g had no `after`, so the server started all three at
  once; SAL-PL-10b started once a was merged. b, f and g each changed
  `src/Salon.Engine/PlanBranches.cs`. SAL-TK-118 (f) merged first. SAL-TK-120 (b) and
  SAL-TK-119 (g) passed their reviews and escalated at their end, conflicting with
  `sal/pl-10` (63 lines in five places for b, 26 in two for g). g also no longer compiled
  against f's changed `RunAsync`, though git merged that part cleanly.
- The owner could do nothing: `salon update` refuses a merge that conflicts, and a retry
  stays on the old base. Both went up to the Desk and then the user. SAL-TK-120 was
  declined, about 201,000 tokens thrown away. SAL-TK-119 was kept by a merge made by hand,
  committed under salon's own message so that `salon update` would record it.
- SAL-TK-121 (SAL-PL-8a) built its step, but the owner's brief also asked it to edit
  `CLAUDE.md`, outside the plan's territory. The reviewer failed it for that edit alone. The
  owner retried with a note withdrawing the edit; the note reached the author and not the
  reviewer, so it stopped again on the same finding. The user made the edit by hand.
- A planning agent would not have caught the missing `after`: `plan.md` and
  `review-plan.md` say how to write `after` and ask that each step name what it comes after,
  and neither says that steps with nothing between them start at once.

## What is there already

- `PlanSchedule.Ready` (`PlanRun.cs`) gives every approved, unticked step that comes after
  nothing unmet, and `PlanScheduler` starts as many as the limit on running tasks leaves
  room for, each on a branch cut from the plan's.
- At a task's end `Driver` asks `MarksLeft()` and `PlanConflicts()`; where the work
  conflicts with the plan's branch the task escalates at its workflow's last step, "Its work
  conflicts with … in …".
- For a conflict between the plan's branch and the repository's, `PlanTasks.ForMend` begins
  the merge with `IRepository.MergeMarked`, the plan's log records the marked files, and
  `Driver.MarksLeft` refuses an end that still holds a mark. `PlanScheduler.Mendable` leaves
  to a person a conflict in the plan's document or outside the territory.
- `Driver.BringUpToDate` records `UpToDateHeld` where the merge would conflict. Where the
  task's branch has moved, it records `BroughtUpToDate` in two cases: the task had no work
  yet (its head is its base) and the branch's tip is already in the branch it is brought up
  to; or the tip is a merge of two parents, the first the task's head, with salon's own
  author and the message "bring … up to date". Anything else is held as "moved outside
  salon".
- `Driver.RetryAsync` records `Retried` with a note and leaves the task's base where it is.
- `TaskState.Notes` holds a note for the one step that runs again and drops it when that
  step ends an attempt. `PromptBuilder` shows it to that step only. A Verify step's prompt
  does not give the plan's territory; an author's does.
- `OwnerRoom`'s `brief` refuses a step that is not ready, done or begun, and a brief that is
  empty or over `Owner.BriefLimit`. It looks at no path. Neither `Owner.ReadyText` nor
  `Owner.Standing` lists the territory's paths.
- A plan task's author ticks and splits its steps in the plan's document through
  `plan_step`, so two tasks may conflict in that document.
- `salon plan check` (`PlanCheck.Run`) prints refusals, plans with no territory, and how
  many steps of two plans come after one another's. It says nothing of steps within a plan
  that may run side by side.
- On the page, a plan not approved has its own Approve: `PlanCommands.razor` shows its
  refusals, territory and budget from the `PlanView` that `PlanView.OfUnapproved` makes. It
  says nothing of steps side by side either.

## Decided

- 2026-12-03, the human: "make sure to document this failure so we can build more resilient
  workflows."
- 2026-12-03, the human, of the fixes listed in the request: "Yes, write SAL-PL-11 through
  the planner".
- 2026-12-03, the request: "Where a step of this plan changes the same files as a step of
  those, put it after that step or that plan", of SAL-PL-8, SAL-PL-9 and SAL-PL-10, and
  "Within this plan, name for each step the files it will change, and order steps that share
  one."
- 2026-12-03, the human, asked which of fixes 1, 2, 3, 4 and 7 the plan takes, and in what
  order (choice 51), took option a: "All five: 7 first, then 1, then 2; 3 and 4 as soon as
  the plans they wait on allow."
- 2026-12-03, the human, asked whether a plan's owner may hold a ready step until another
  step's task is merged, through `brief`, fix 5 (choice 52), took option a: "Leave it out."
- 2026-12-03, the human, asked what happens with a brief that asks for a path outside the
  plan's territory, fix 6 (choice 53), took option a: "Do not refuse; tell the owner, the
  author and the reviewer the territory."
- 2026-12-03, the human, asked whether the steps that share files with SAL-PL-9, which is not
  approved, wait for it (choice 54), took option a: "Wait, as the request says."
- 2026-12-03, the human, asked whether the words for `plan.md` and `review-plan.md` under "The
  words" are the ones (choice 55), took option a: "These words."
- 2026-12-03, the human, asked whether the two new templates and their words under "The words"
  are the ones (choice 177), took option a: "These words, in these two files."
- 2026-12-03, the human, asked what the page's label for the side-by-side list is (choice
  178), took option a: "Side by side".
- 2026-12-03, the human, of SAL-PL-10c's line, which began "It is said.": "let's ensure that
  we ask the planner to state each step description as a complete sentence that doesn't refer
  to any other sentence except by its shortcode, and that vague subjects like "it" are too
  ambigious." Asked whether the words for it under "The words" are the ones, took "These
  words".
- 2026-12-03, the human, after SAL-PL-8c and SAL-PL-10c, of two plans approved together,
  changed the same file and needed a mend (SAL-TK-131): "Yes, add cross-plan side by side to
  SAL-PL-11f".

## The author's choices

- A task resolves its own conflict at most twice; a third escalates as now. The plan's
  branch can move again while it works, and without a bound two tasks could chase each other.
  There is no setting.
- It does so only where every conflicted file but the plan's document is one its author may
  write. The document salon writes itself, as the plan's branch has it with the task's ticks
  and splits made again, since the author may not edit it.
- A conflict found only as salon merges an ended task, the branch having moved in between,
  is held as now. So is work that merges cleanly and does not compile: the checks of the
  plan's branch find it and the owner mends it.
- A task resolving its own conflict adds nothing to the page or to the task's summary: fix 1
  asks for neither. The task's log records it, and its prompts say it.
- `salon update` takes a merge by hand whatever its message and author, where it is one
  merge commit on the task's head, of a commit the branch it is brought up to holds, with no
  mark left. Commits on top of it are refused, so that what is recorded stays one merge. The
  retry's review then sees the resolution as part of the task's change.
- Every retry note of a task is shown to its reviewers and to later attempts of its author,
  whoever wrote it: the record does not tell the owner's from the person's. A note amends
  the brief and the task's description, never a plan's step line as approved.
- The side-by-side list is said by `salon plan check`, by `salon plan approve` and by the
  page beside a plan's Approve, since the request wants the person to see it at the
  approval and they may approve in either place. On the page it stands with the territory
  and the budget, under the label asked about in choice 178. It is not a refusal, and the
  `plans` check of a planning task does not fail on it.
- `salon update`'s behaviour and the new event are left for the documentation to describe
  once the plan is carried out.
- The budget, reckoned from the quartiles of past `reviewed` tasks that SAL-PL-8 gives
  (228,000, 544,000, 1,540,000): c large; a and f medium; b, d and e small; 3,312,000, and
  a sixth more for the owner, rounded to 3,900,000.

## The words

In `plan.md`, under "Steps":

> Steps with nothing between them start at once, each on a branch of its own, and neither
> sees the other's work until it is merged. Where two steps change the same files, put one
> after the other. Name in each step the files or folders it changes.

> Write each step in whole sentences, each of which stands alone. Name what a sentence is
> about: never "it", "this", "that" or "the above" for something another sentence said.
> Name another step only by its full address, such as `SAL-PL-2c`, and a part of the plan
> by its heading.

In `review-plan.md`:

> Two steps with nothing between them that change the same file are a finding. Read the code
> to tell which files a step changes.

> A step with a sentence that is not whole, or that names its subject only by "it", "this",
> "that" or "the above", is a finding; so is a step named other than by its full address.

In a new `step-conflict.md`, to the author that resolves its task's conflict:

> Your work conflicts with `{{branch}}`, the branch of plan `{{plan}}`, in: {{files}}. Your
> worktree holds the merge of that branch into your work, begun. Each of those files has both
> sides where they differ: your side after a line that begins <<<<<<<, then a line =======,
> then the branch's side, ended by a line that begins >>>>>>>. Change each file so that it
> keeps what both sides meant and holds none of those lines. A file one side deleted has no
> such lines and is there as the other left it. The branch's other changes are merged in
> already, and your work may need changing to fit them. Do not run git: salon finishes the
> merge.

In a new `review-conflict.md`, to its reviewer:

> `{{branch}}` was merged into this work, and these files were in conflict: {{files}}. Check
> that each keeps what both sides meant.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-135} **The reviewer judges what is now asked.** `TaskState` keeps every note a task
  was retried with, with its date, for the life of the task. `PromptBuilder` shows them to
  each Verify step, and to each later attempt of the author they were first given to, saying
  that they may withdraw or correct what the task asked and that a plan's step line as
  approved still stands. For a task that has a territory, a Verify step is also told the
  paths the author could write, not to fail the change for leaving out what lay outside
  them, and to say so in its findings. Changes `src/Salon.Core/TaskState.cs` and
  `src/Salon.Core/PromptBuilder.cs`. Tests in `Salon.Core.Tests`: a note outlives the
  author's attempt and a loop back, reaches the reviewer, and a task of no plan is told of
  no territory.
- [x] [[b]] {after SAL-PL-9i; by SAL-TK-153} **The owner is told the territory.** What the owner is told
  of a ready step (`Owner.ReadyText`) lists the plan's territory, and the description of
  `brief` says that a brief asks for no change outside it and that such a change is to be
  passed up. No brief is refused for its paths. Changes `src/Salon.Core/Owner.cs` and
  `src/Salon.Engine/OwnerNews.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests`.
- [x] [[c]] {after a, SAL-PL-9i; by SAL-TK-154} **A task resolves its own conflict.** Where a task of a
  plan would end approved and its work conflicts with the plan's branch, salon begins the
  merge of that branch into the task's with the marks left, records it in the task's log
  with the commit that is its base from then on and the marked files, and runs again the
  author that the last step's loop goes back to, told which files to resolve and not to run
  git; the checks and review follow as before, with the loops counted from nothing. The
  author is told what `step-conflict.md` holds and the reviewer what `review-conflict.md`
  holds, both under "The words". `Driver.MarksLeft` holds these files as it does a mend's.
  A conflict in the plan's document is written by salon, as the plan's branch has it with the
  task's ticks and splits made again. The task escalates as now, saying which, where a
  conflicted file is one the author may not write, the document cannot be so written, the
  workflow's last step has no loop to an author, git cannot say, or it has done this twice.
  Changes `src/Salon.Core/Events.cs`, `TaskState.cs`, `TaskPlanChanges.cs`,
  `PromptBuilder.cs`, new `step-conflict.md` and `review-conflict.md` in
  `src/Salon.Core/Texts/`, and `src/Salon.Engine/Driver.cs`. Tests in `Salon.Core.Tests` and
  `Salon.Engine.Tests`: two tasks that change the same lines both merge; adjacent ticks in
  the document; a mark left; each way it escalates; what the author and the reviewer are
  told.
- [x] [[d]] {after c; by SAL-TK-158} **A merge by hand is recorded.** `salon update` records as brought up
  to date a task whose branch is at one merge commit whose first parent is the task's head
  and whose second is a commit that the plan's branch, or for a task of no plan the
  repository's, holds and the task did not, whatever its message and author; the second
  parent is the base from then on. It is held, with the reason, where a file the two
  conflicted in still has a mark, and for anything else the branch was moved to, saying the
  form it takes; a task with no work yet whose branch is at a commit that branch holds is
  recorded as now. The escalation of a task whose work conflicts says that it may be merged by
  hand on the task's branch and recorded with `salon update`, then retried. Changes
  `src/Salon.Engine/Driver.cs`. Tests in `Salon.Engine.Tests`.
- [x] [[e]] {after SAL-PL-8d, SAL-PL-9c; by SAL-TK-155} **The planner orders and words steps.**
  `plan.md` and `review-plan.md` hold the words under "The words". Changes
  `src/Salon.Core/Texts/plan.md` and `review-plan.md`. Tests in `PlanWorkflowTests` hold
  the words.
- [x] [[f]] {after SAL-PL-8c, SAL-PL-9a, SAL-PL-9b, SAL-PL-9d, SAL-PL-9e, SAL-PL-9i, SAL-PL-10c; by SAL-TK-156}
  **The approval says what runs side by side.** `Salon.Core` works out, for a plan, the
  pairs of steps and parts that a task does, unticked and not dropped, where neither comes
  after the other, directly or through others, a part also coming after what its step does.
  `salon plan check` says them for each plan not approved that has any, a line for each step
  naming those it may run beside, and `salon plan approve` says the same of the plan it
  approves. `PlanView.OfUnapproved` carries the same lines, and the page shows them under
  "Side by side" beside the plan's territory and budget, above its Approve, and nothing
  where there are none. Nothing is refused for it. The same lines also name each step or
  part of another plan that is approved and not ended, unticked on that plan's branch and
  not dropped, where neither step comes after the other, directly or through others, so a
  plan approved beside a running plan is shown what it may run beside. Changes a new file in
  `src/Salon.Core/`, `src/Salon.Core/PlanView.cs`, `src/Salon.Cli/PlanCheck.cs`,
  `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.UI/Components/PlanCommands.razor`.
  Tests in `Salon.Core.Tests`, `Salon.Host.Tests`, `Salon.UI.Tests` and beside the tests of
  `PlanCheck`, one of which names a step of another, running plan.
- [ ] [[g]] {after a, b, c, d, e, f; gate} **Landing.** What the plan built lands.
