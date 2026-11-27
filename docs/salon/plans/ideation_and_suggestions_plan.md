# Ideation and suggestions: planning before building, and what to do next

Not yet a plan of work. It records what was asked, what the code does today and a proposed
shape; steps are written once the open points are closed.

## Why

The human, 2026-11-27: "Two common workflows that I want to make sure we have in our
planning: ideation and suggestions. The former is the Desk being able to spawn a planner to
create and refine a plan document, instead of jumping straight into an implementer. The
latter is being able to ask "what pending tasks can you pull from in-progress plans, and
what makes sense to do in what order?", with a mind for the parallelism possible via the
task-worktree model."

Both are how salon itself has been built by hand: a plan is opened and argued over before
any code, and each sitting begins by reading the plans for what is unticked and what can
run beside what.

## Decided

- 2026-11-27, the human: both belong in the planning. Nothing else is decided.

## What the code shows

Ideation:

- The `docs` workflow may write `docs/salon/plans/**`, so a Desk can already propose a task
  that writes a plan. It is one author, a build, a review and a gate.
- Nothing tells the Desk to do so. Its standing text speaks only of proposing work, and a
  Desk asked for a feature proposes the task that builds it.
- A plan is refined today only at the gate: `revise` sends the work back with one note, and
  the author runs again with no memory of the conversation. There is no back-and-forth with
  the person while the plan is being written, and no way for the planner to ask a question
  (the design's question protocol is followed by hand only).
- The `write` step is given the task's description and the repository. It is not told what a
  plan is here: the sections, steps as checkboxes that map to code state, the person's words
  quoted with the date.
- A task that builds from a plan is not tied to it. Nothing records which plan and which
  steps a task was dispatched for, and nothing ticks a step or says a step is under way.

Suggestions:

- The Desk has file tools and can read `docs/salon/plans/`. It has no tool that lists the
  plans and their open steps, so each such question is a fresh read of every plan.
- A plan's steps are checkboxes in prose. Which steps are the human's, which spend tokens,
  and which wait on another step are said in words, differently in each plan.
- A proposal is one task. The Desk cannot put a set of tasks with an order to the person.
- A proposal says where it should run (`alongside`, `after:<task>`, `main tree`), and salon
  does not act on it: every task starts in a worktree of its own as soon as it is approved.
  The standing text tells the Desk so.
- What a task may touch is known only as its workflow's write scope, which for code is all
  of `src/**` and `tests/**`. Two code tasks always look as though they overlap.
- Since `plans/where_work_is_plan.md`, an approved task is merged into the checked-out
  branch. A task that should follow another now has a moment to start at: the merge.

## Proposed shape (the author's, open to the human)

**A. A planning task.** A workflow `plan`: a planner (strong, read-only on code, writes
`docs/salon/plans/**` and `docs/salon/concepts/**`), the build as its check, a review that
holds the plan against the code it describes (does what it says the code shows hold?), and
a gate. The planner's role text says what a plan is in this repository, taken from the
repository's own instructions where they say. The Desk's standing text gains a rule: work
that is multi-file, multi-concept or not yet decided is proposed as a plan first, and built
by later tasks.

**B. Refining a plan.** Two ways, not exclusive:

1. At the gate, as now: the person reads the plan, sends it back with notes, as often as
   wanted. Cheap to build: it is built.
2. Open points as questions. The planner ends with its open points listed in the plan; the
   task's page shows them at the gate with a box under each, and the answers are written
   under the question with the date and the person's words before the planner runs again.
   This is the stage-0 question protocol made a feature.

**C. A task knows its plan.** A task may be dispatched for named steps of a named plan
(`plan: where_work_is_plan.md, steps: B4`). The task's page links the plan; the plan's
steps show on the page with the task that is doing each. Ticking stays with verification:
a step is ticked by the task's own commit only when its review passed.

**D. Plans the Desk can ask about.** A tool `list_plans`: each plan in
`docs/salon/plans/`, its status line, and its unticked steps, marked where the text says
they are the human's or spend tokens, and with the task already dispatched for a step
where there is one (from C). It reads the checkboxes as they are written; no new format is
asked of a plan beyond a step id in bold at the start of the line, which every plan here
has.

**E. A suggested batch.** The Desk answers "what next" with a set of proposals in one
preview: each a task as today, plus what it must follow. The person approves the whole,
some, or none. The Desk is told to say for each pair why they may run together or may not,
by the files each would change.

**F. Salon honours the order.** A task proposed `after:<task>` is approved and waits, and
starts from the branch as it stands once that task is merged; it does not start if that
task is rejected or declined, and the Desk is told. Tasks with nothing to follow start at
once, each in its worktree, as now.

**G. Knowing what overlaps.** For a finished or running task, the files it changed are
known. For a proposed one, only a guess: the Desk names the folders it expects the task to
touch, and the proposal shows it. Narrower write scopes for a task (`scopes_plan.md`) would
make the guess a rule; this plan does not wait for that.

The order to build in, as proposed: A and the standing-text rule (ideation works end to
end); D (suggestions work by conversation, the person starting each task by hand); then F,
E, C, B2, G.

## Open

1. **Is ideation a workflow of its own, or the `docs` workflow told to plan?** The author
   leans to its own: its review asks a different thing (is the plan true of the code, are
   its steps checkable), and its author should not be able to edit `design.md`.
2. **Does the Desk decide to plan first, or does the person ask?** The author leans to the
   Desk proposing a plan when the work is large or undecided, and saying why, with the
   person free to say "just build it".
3. **How is a plan refined: at the gate only (B1), or with open points answered on the
   page (B2)?**
4. **Does a batch start as one approval, or each task approved on its own?** The human,
   2026-11-26, on the Desk starting work: "a preview of said proposal should need approval
   from the user". A batch shown whole and approved once seems within that.
5. **What does a following task do when the task before it is sent back at its gate, or
   its merge is held?** The author leans to: it waits, and the page says what it waits on.
6. **How many tasks may run at once?** Parallel worktrees each run the build and the tests,
   and this machine has shown it cannot bear many. A limit per repository in `salon.json`
   is the author's proposal, with the rest waiting their turn.
7. **Where do suggestions come from besides plans?** Escalated tasks, unmerged branches and
   friction sections of task summaries are also "pending work". The author leans to plans
   and tasks that wait at first.

## Known limits

- A plan's steps are read from prose. A step whose dependence on another is said only in a
  sentence is seen by the Desk's reading, not by salon.
- Two tasks in separate worktrees that do not share a file can still fail to merge cleanly
  in meaning: each passes its checks alone, and the second merge is not checked again
  against the first. A check after the merge is not in this plan.

## Steps

None yet. They are written when the open points are closed.
