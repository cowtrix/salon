# Ideation and suggestions: planning before building, and what to do next

Retired 2026-12-02, never approved: built by hand and by tasks that built its steps. What it
built is ticked. Its open steps are dropped, each saying where its work went. The human,
2026-12-02, of the open F steps: "F2 only".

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

- 2026-11-27, the human: both belong in the planning.
- 2026-11-27, the human, on addresses: "We can consider, in the process of plan
  construction, a plan having a shortcode type `PL`, and a step within that plan depicted by
  a suffix `a-z`, so `SAL-PL-1a` refers to the first step in the first plan, and then being
  able to reliably define dependencies between steps in order to organize the execution
  order." So a plan has an address of kind `PL`, each step has one beneath it, and a step
  names the steps it depends on by address. How the step's part is written, and the rest of
  H below, are the author's proposal.

- 2026-11-27, the human, of four points taken from research into two public swarms, one
  being that the Desk says in one sentence why a proposed task serves the plan: "I think
  these 4 points sound reasonable, let's work them into the plan." It is I below; the other
  three are in `checks_that_fail_unfairly_plan.md`.

- 2026-11-28, the human, after SAL-TK-22 (the first task run from a workflow its Desk
  assembled) ran a code author and a docs author in turn: "I think there is perhaps some
  merit to trying to keep tasks linear, and so parallel work is represented by multiple
  tasks." Asked whether to record that and plan for honouring `after`: "Yes in general our
  dependency system is required here I think (e.g. after TK task, after PLa plan step)".
  So a workflow gains no parallel steps and no joined gate, and F below is wanted. The
  author's reading, not the human's words: a task may wait on a task as well as on a plan
  step, both named by address, which answers open point 10 as far as tasks go.

- 2026-11-30, the human: "really the Desk should execute on a plan basis, not a task
  basis." `plan_execution_plan.md` holds it. Within a plan, E and F1a to F1d2 below are
  superseded: the plan is approved, not its tasks. F1e and F1f stay, keyed on steps, and
  F1 as written may still serve a task that has no plan.

- 2026-12-01, the human, of a planning task: "A missing piece here is the back-and-forth
  clarification before we write the plan. The user prompt to begin a plan doesn't
  necessarily contain all relevant information, and the agent will likely have several
  open questions to solve by the user's input." Asked whether the questions should be
  for planning tasks only at first: "Yes, planning tasks only first. An implementer that
  hits an open question means we didn't drill down on the plan well enough before
  starting - it's more of a failure that should be escalated, than the usual way of doing
  things." So only a planning step may ask the person, and an author of any other step
  that cannot go on without an answer calls `cannot_do`, which escalates, as now. P below
  is the author's shape for the rest.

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
- Since `plans/done/where_work_is_plan.md`, an approved task is merged into the checked-out
  branch. A task that should follow another now has a moment to start at: the merge.

Addresses:

- An address is `PREFIX-KK-number` (`Addresses.Parse`); the allocator mints any kind of two
  capital letters and knows nothing of what a kind is. Only `TK` is minted today.
- A part of a thing is addressed beneath it after a slash: `SAL-TK-7/implement`
  (SAL-CN-1). `SAL-PL-1a` is not read as an address today.
- Plans are files named by a slug, `<feature>_plan.md`. Their steps are named by a letter
  and a number within sections (`A1`, `B4`), chosen by the author, unique only within the
  plan. Twenty plans exist, some with over thirty steps.
- `docs/salon/catalogue.json` is written only by salon's allocator, in the main checkout.
  A planning task's agent, in a worktree, cannot mint.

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

**C. A task knows its steps.** A task is dispatched for named steps (`SAL-PL-1a`,
`SAL-PL-1b`), recorded in its log. The task's page links the plan; the plan's steps show on
the page with the task that is doing each. Ticking stays with verification: a step is
ticked by the task's own commit only when its review passed.

**D. Plans the Desk can ask about.** A tool `list_plans`: each plan, its status line, and
its unticked steps by address, each with what it depends on, whether it is the human's or
spends tokens, the task already dispatched for it (from C), and whether it is **ready**:
unticked, every step it depends on ticked, no task on it. Readiness is worked out by code
from H, not by the Desk's reading.

**H. Plans and steps have addresses.**

- A plan is `SAL-PL-<n>`, minted when the planning task starts, as a task's own address is,
  so the planner is told its plan's address and never mints. The file is
  `docs/salon/plans/SAL-PL-1-<slug>.md`: found by address, still readable in a listing.
- A step is the plan's address and a letter: `SAL-PL-1a`. Letters are given in the order
  steps are first written and never reused or moved: a step added later takes the next
  letter wherever it sits on the page, and a step removed leaves its letter unused. After
  `z` comes `aa`.
- A step is one line the code can read:
  `- [ ] **a** (after b, SAL-PL-2c; human) text`. Within its own plan a dependency is the
  letter alone. `human` marks a step only the person can do; `spends` one that spends
  tokens on a real provider.
- Salon checks a plan as it checks a workflow, before the planning task's gate: every
  dependency names a step that exists, none is circular, no letter is used twice. A plan
  that fails is sent back to the planner with what failed.
- A step with no dependency written is free to start. The planner's role says to write a
  dependency only where one step needs another's code or decision, since each one written
  takes away parallelism.

**E. A suggested batch.** The Desk answers "what next" with a set of proposals in one
preview: each a task as today, naming the steps it is for. Steps that are best done by one
agent in one sitting may share a task. The person approves the whole, some, or none. Order
comes from the steps' dependencies; the Desk adds what the dependencies cannot say, which
is whether two ready tasks would change the same files.

**F. Salon honours the order.** A task whose steps depend on steps not yet ticked is
approved and waits, and starts from the branch as it stands once the tasks doing those
steps are merged; it does not start if one of them is rejected or declined, and the Desk
is told. Tasks whose steps are ready start at once, each in its worktree, as now.

**G. Knowing what overlaps.** For a finished or running task, the files it changed are
known. For a proposed one, only a guess: the Desk names the folders it expects the task to
touch, and the proposal shows it. Narrower write scopes for a task (`scopes_plan.md`) would
make the guess a rule; this plan does not wait for that.

**I. A proposal says what it is for.** Each proposal carries one sentence, apart from its
description, saying what finishing it gives toward the plan or the request it serves, and
names the steps it is for once C is built. The proposal's preview shows it first. A Desk
that cannot write the sentence is told not to propose the task. From
`research_notes/AI swarms in the wild/pequalsnp.md`: that fleet's strategists spent a day on
checked work with no route to the goal, and then required of every line of work one
sentence on what its end gives. A proposal has a `why` today, which says why the task may
run where and when it does, not what it is for.

The order to build in, as proposed: I at any time, being small; then H's reading and
checking of a plan, then A and the standing-text rule (ideation works end to end and writes plans salon can read); D
(suggestions work by conversation, the person starting each task by hand); then C, F, E,
B2, G.

**F1. A task that waits on a task.** The part of F that needs no plan addresses, and so
could be built first. The author's proposal of 2026-11-28, but for what the human decided:

- **A proposal is given a task's address when it is made.** 2026-11-28, salon's own Desk
  put three tasks on the same two files as P23 to P25 and told the person to approve them
  in order: "I couldn't name the earlier tasks in after: because their ids don't exist
  yet." The human: "this is a good point, and we should ensure that our dependency work
  would prevent this requirement." The author first let `after` name a proposal by its
  `P` id. The human, 2026-11-29: "What I don't like here is breaking the "entity address
  shortcode" pattern with something like `P23`, and this somewhat ephemereal entity of
  "proposal"." Offered two sizes of mend, the address only or a proposed task as a task
  in full with its folder and a place in the task lists: "Yes I think your first proposal
  is better."
  - The address is minted when the Desk proposes, and the tool tells the Desk it. The
    proposal is still kept in the Desk's log, under that address as its id.
  - On approval the launcher starts the task under that address and mints no other.
  - A proposal turned down keeps its address, which is never given again, so task numbers
    have gaps.
  - A proposal made before this keeps its `P` id and is read as now.
- `after` names one or more addresses of tasks, proposed or started. Each is held at the
  call to be a task of the repository that is not rejected, declined or turned down; one
  that is not is refused, as an unknown workflow is. A proposal can only name what exists
  when it is made, so no circle can be written.
- **Nothing approved rests on something unapproved.** The human, 2026-11-29: "the Desk
  should not propose a task that is dependent on another task which has not been
  approved." Offered the rule at the proposal (the Desk may only name an approved task)
  or at the approval (a chain may be proposed together, and one link cannot be approved
  before what it follows): "Yes I lean towards the 2nd as well, but the label copy should
  be much tighter (refer to language guidelines). Just disabled button state and "Depends
  on SAL-TK-23" is fine." So a proposal that follows something not yet approved shows
  Approve disabled and `Depends on SAL-TK-23`, and no more words. A chain is approved in
  order, in one sitting, with no wait for a merge between.
- Approving a proposal that follows something approved and unmerged starts nothing. It is
  recorded as approved and waiting, and the page shows the same `Depends on` line.
- The server, which already watches each repository's tasks to tell the Desk of them,
  starts the waiting task when it sees everything it follows merged, from the branch as
  it then stands. With no server running, it starts when one next runs.
- **What it follows ended without a merge.** The human, 2026-11-29: "we should consider
  what happens if task A is dependent on task B, but task B is declined." The author's
  proposal, of which the human said "The sendback recommendation sounds reasonable" (the
  author reads that as the whole of it):
  - A proposal not yet started, approved or not, is withdrawn by salon with the address
    at fault as the reason, and so is everything that follows it. Its description was
    written for work that will not exist. The Desk is told once and may propose afresh.
    Addresses are kept and never given again.
  - Only an ending without a merge counts: rejected at a gate, declined, or turned down as
    a proposal. While what it follows is sent back at its gate, has escalated, or is
    approved and not merged, it goes on waiting (open point 5's lean).
- A waiting proposal may itself be followed, and may be turned down while it waits.
- The Desk's standing text stops saying that `after` is not acted on.

Not in F1: a task waiting on a plan step (needs H), several proposals in one preview (E),
a limit on how many run at once (open point 6), and a proposed task as a task in full.

**F2. A started task can be brought up to date.** The author's proposal, 2026-11-29; the
human, the same day, asked whether this or a plain `retry` that picks up new work was
meant: "Your proposal sounds reasonable." F1
keeps a task that follows another from starting early. It does not help one that has
started and then finds it needs work merged since.

- What happened: SAL-TK-23, 24 and 25 were approved together, each starting from the same
  commit. 24 and 25 each said at `implement` that the work before theirs was not in their
  worktree, and escalated having changed nothing. The human, 2026-11-29: "they are now
  stuck in that worktree snapshot of the project, so they can't retry either."
- Why they are stuck: a task's base commit is recorded once, when it starts. Every step's
  worktree is cut from the task's own head, what the task changed is the difference from
  that base, and "changed nothing" is the head equal to the base. Moving the branch by
  hand would be read as the task's own work.
- Proposed: a task that waits after an escalation may be brought up to the branch the
  repository is on, as an event of its own that moves its base. One that has changed
  nothing simply takes the new commit as base and head. One that has changed files has
  that branch merged into its own; a merge that would conflict is not begun and the task
  goes on waiting.
- Proposed: `salon retry <task> --after <address>` (and the page's Retry, likewise) leaves
  the task waiting until that address is merged, brings it up to date, and runs the
  failed step again. So a dependency nobody wrote down can be given late, to the same
  waiting F1 builds.
- A task that shows "Not merged" for a conflict has the same need and no move today
  either. Whether bringing it up to date should send it back through its checks and
  review is open.

**What SAL-TK-26 showed.** 2026-11-29. The task started at 02:01 from the commit before
the test tiers; the tiers were committed at 02:04. Its description, written by the Desk,
said the `test` check takes about 12 seconds. In its worktree `test` was the whole suite.
The agent finished its change in three minutes, then waited on test runs (two of them
stopped at the tool's ten minutes) until the step's 30 minutes ran out. Nothing was
committed and the worktree was removed. A retry would run on the same commit, which is
F2's case. Two more things, neither planned before; the proposals are the author's and
the human has not answered them:

- **A step stopped at its limit keeps nothing.** A step's work is committed only when the
  step ends well, so three minutes of finished code went with the 27 of waiting.
  Proposed: when a step is stopped by its limit, the driver commits what the worktree
  holds under a ref of its own (`salon/stopped/<branch>/<step>-<attempt>`), off the
  task's branch, and records the commit. The task's head does not move, so "changed
  nothing" and what the task changed read as now. A retry may be told to start from it.
  Apart from that, the agent is told how long its step has, and a tool call that would
  outlast what is left says so in its reply.
- **The Desk describes a tree the task does not get.** The Desk reads the working tree; a
  task starts from the last commit. The tiers were uncommitted when the description was
  written. Proposed: salon tells the Desk, when it proposes, which paths differ from the
  last commit, and the proposal's preview names them, so the person commits first or
  approves knowing. Not proposed: refusing the proposal, since most uncommitted files
  have nothing to do with the task.

## What the Desk does unaided

2026-11-27, the human put the question to salon's own Desk in the words of "Why" above, plus
"Say which could run at the same time in separate worktrees", with no tool for it. One turn.

- It found every unticked step an agent could do, and left the human's steps alone.
- It read the order within a plan rightly from prose (command reports A, then B1, then
  B2 to B4, then C; Desk B6 before B7).
- It judged overlap by the files each step would touch, named from the plans and the code,
  not by workflow scope, and proposed two tasks at once, citing open point 6.
- It found that no workflow writes `CLAUDE.md` or `salon.json`, so some steps cannot be
  dispatched whole.
- It was wrong once: it proposed building the tooltip service again, from the escalated
  SAL-TK-4. SAL-TK-5 built it and it is merged. Nothing ties the two tasks, and an
  escalated task that still waits reads as pending work.

So D is a saving of reading more than of judgment at this size, and the fault a tool
would mend is the one about tasks, not plans: a task that was done again by another should
say so (open point 7).

## Open

1. **Answered 2026-12-01**, the human: "Yes, I think the distinction makes sense. `docs` is
   for bringing documentation in line with the reality of the project, whereas `plan` is
   speculative and shouldn't feel as bound by that reality (i.e. a plan can rework a
   significant chunk of the behaviour)". So `plan` is a workflow of its own (P6). Its
   review holds what a plan says the code does now to the code, and does not hold what
   the plan proposes to it. As first asked:
   **Is ideation a workflow of its own, or the `docs` workflow told to plan?** The author
   leans to its own: its review asks a different thing (is the plan true of the code, are
   its steps checkable), and its author should not be able to edit `design.md`.
2. **Answered 2026-12-01**, the human: "A, the Desk decides (we can always ask explictly,
   or explictly say "this doesn't need a plan")". So the Desk proposes a `plan` task
   unasked for work that is multi-file, multi-concept or not yet decided, and does as the
   person says where they ask for a plan or say none is needed (P7). As first asked:
   **Does the Desk decide to plan first, or does the person ask?** The author leans to the
   Desk proposing a plan when the work is large or undecided, and saying why, with the
   person free to say "just build it".
3. **Answered 2026-12-01**, by the human's words under "Decided": both. The planner asks
   while it writes, as threads (P below, which takes the place of B2), and the gate
   refines as now. As first asked:
   **How is a plan refined: at the gate only (B1), or with open points answered on the
   page (B2)?**
4. **Does a batch start as one approval, or each task approved on its own?** The human,
   2026-11-26, on the Desk starting work: "a preview of said proposal should need approval
   from the user". A batch shown whole and approved once seems within that.
5. **What does a following task do when the task before it is sent back at its gate, or
   its merge is held?** The author leans to: it waits, and the page says what it waits on.
6. **Answered 2026-11-30**, the human, of what follows: "Yes I agree".
   - The machine's load is the resource queue's (`resource_queue_plan.md`), built and not
     on: it is switched on by giving `claims` in `salon.json`.
   - Beside it, a count for each repository: `"running": 3` in `salon.json`, and 3 where
     nothing is written, not no limit.
   - A task counts when it is started and not waiting on a person.
   - Ready steps and approved tasks with no plan wait alike, the oldest first, shown as
     `Waiting to start`. A mend for a plan's branch that is in conflict or failing its
     checks goes before them.
   - No count for each plan, until a real run shows one plan starving another.

   As first asked:
   **How many tasks may run at once?** Parallel worktrees each run the build and the tests,
   and this machine has shown it cannot bear many. A limit per repository in `salon.json`
   is the author's proposal, with the rest waiting their turn.
   - 2026-11-29, from `research_notes/Multi agent coding orchestrator lessons/gastown_and_beads.md`:
     Gas Town's cap on workers defaults to none (`max_polecats = -1`). A liveness check that
     looked for a `node` process started 812 refinery sessions in four days. Its cost came
     from agents that stay resident and from defaults that bound nothing, not from the work.
     That argues for a limit that is on unless set otherwise, before tasks are proposed in
     numbers, and for the Desk to be woken by events, never by a timer.
7. **Where do suggestions come from besides plans?** Escalated tasks, unmerged branches and
   friction sections of task summaries are also "pending work". The author leans to plans
   and tasks that wait at first.

8. **Answered 2026-11-30**, the human, of `SAL-PL-1a` with the rules here: "Sounds good".
   A step is `SAL-PL-1a`, with no slash: it is put where a slash is awkward (`after`, a
   command, a commit message, `?at=`), and it is told apart from a stage of a task's
   workflow (`SAL-TK-7/implement`). SAL-CN-1 records it as the one exception. It is
   written in lower case and read in either. The letters `i`, `l` and `o` are never given,
   so that `SAL-PL-1l` does not sit beside `SAL-PL-11`; after `z` comes `aa`. Within its
   own plan a step is its letter alone. As first asked:
   **How is a step's part written: `SAL-PL-1a`, or `SAL-PL-1/a`?** A part beneath a thing
   is written after a slash everywhere else (`SAL-TK-7/implement`). The human's form is
   shorter and reads well aloud; the slash keeps one rule for parts. The author leans to
   the human's form for steps, recorded in SAL-CN-1 as the one exception, because a step is
   said and typed far more often than any other part.
9. **Answered 2026-11-30.** No plan written before addresses is given one or read by
   salon. Its unticked steps, when they are wanted, are carried into a new plan with an
   address by a planning task, which marks each in the old plan as carried and to where;
   the new plan names where it came from and is reviewed and approved as any plan. Until
   then they may be run as tasks with no plan. The human: "Yes this sounds good. Let's not
   bother with converting plans only waiting on the user to test something themselves, and
   call those almost done plans finished. We can have a "stretch goals" plan document
   where we put any stragglers, and move those to done". So a plan whose only unticked
   steps are the person's to test is finished and moved to `done/`, and steps left over
   that are not worth a plan are gathered in one document of stretch goals. As first
   asked:
   **Do the twenty plans that exist get addresses?** The author leans to no for finished
   ones, and to giving an address to an unfinished plan when it is next worked on, its
   steps keeping their old names beside the letters until it is done.
10. **Answered 2026-11-30**, the human, of what follows: "I agree".
    - There is one kind of dependency, `after` and an address, which may name: a step of
      the same plan, met when it is ticked on the plan's branch; a step of another plan,
      met when the landing that carries it is merged; a task with no plan, met when it is
      merged; a whole plan, met when its last landing is merged.
    - A step does not depend on a concept or an interface: citing one says what a step
      means, not when it may start.
    - A decision or a question of the person's is a step marked `human`, and what needs it
      comes after it. The answer is written under the step with the date and the person's
      words, and the step is ticked. A `human` step is not a gate.
    - A `human` step that nothing comes after does not hold a plan open: it is shown as
      the person's to do, and the plan finishes at its last landing.
    - No circle may be written across plans: the check is run over every approved plan
      when one is approved or changed. A dependency that can no longer be met is an
      escalation to the owner (`plan_execution_plan.md`).

    As first asked:
    **May a step depend on something that is not a step?** A decision of the person's, a
    task, an open point. The author leans to open points being steps marked `human`, so
    that there is one kind of dependency.
11. **What is kept of a step stopped at its limit?** See "What SAL-TK-26 showed". The
    author leans to a commit under a ref of its own that a retry may start from. Open
    besides: whether the same holds for a step that escalates or is abandoned, and
    whether a retry starts from the kept work unless told not to.
12. **What is done about uncommitted changes when a task is proposed?** The author leans
    to telling the Desk and naming the paths in the preview, and against refusing.

## Known limits

- A dependency the planner did not write is not known to salon. The plan's review is asked
  to look for them, and can miss one.
- A ticked step says its code was verified when it was ticked, not that it still holds.
- Two tasks in separate worktrees that do not share a file can still fail to merge cleanly
  in meaning: each passes its checks alone, and the second merge is not checked again
  against the first. A check after the merge is not in this plan.

## Steps

Written 2026-11-29 for F1 and F2 only, whose shape the human has agreed. The rest have
none until their open points are closed. Not begun: SAL-TK-22 and SAL-TK-23 are changing
`Driver.cs`, which F1b and F2 change too.

H, plans and steps salon can read, written 2026-11-30 once open points 8 and 10 were
answered. `plan_execution_plan.md` waits on them. The marks `gate`, `plan` and `dropped`
are that plan's; that they are written among a step's marks is the author's choice.

- [x] [[h1]] A step has an address. `SAL-PL-1a` is read as the plan `SAL-PL-1` and the
  step `a`, in either case, and written in capitals with the letter small. Letters run
  `a` to `z` without `i`, `l` and `o`, then `aa`; the next letter of a plan is the one
  after the furthest it has used. `Addresses.Parse` reads no step as an address.
- [x] [[h2]] A plan's steps are read from its document. A line
  `- [ ] **a** (after b, SAL-PL-2c; human) text` gives the letter, whether it is ticked,
  what it comes after (a letter of its own plan, a step of another, a task, a whole
  plan) and its marks: `human`, `spends`, `gate`, `plan`, `dropped`. A checkbox that is
  not such a line, a mark that is not one of these, marks never closed or written after
  the text, an `after` that
  names nothing readable, and a fenced block never closed are each reported with the
  line. Marks and text may run on over the indented lines beneath. A plan's address is read from its file's
  name, `SAL-PL-1-<slug>.md` or `SAL-PL-1.md`.
- [x] [[h3]] A plan is checked. Refused, each with the step: a letter used twice or never
  given; an `after` that names a step the plan has not, a dropped step, or the step
  itself; a circle; a step both ticked and dropped; a gate that is also `human` or
  `plan`; a plan whose last step that is not the person's is not a gate.
- [x] [[h4]] Plans are checked together. Given every plan: an `after` naming a plan or a
  step of another plan that does not exist; a step of another plan with no gate at or
  after it; a circle through more than one plan. The check gives the number of edges
  between each two plans.
- [x] [[h5]] `salon plan check` reads every `SAL-PL-*.md` of the repository's plans,
  prints what H3 and H4 found, and exits 1 if anything was refused.

R, a limit on running tasks (open point 6) and the other settings `plan_execution_plan.md`
names:

- [x] [[r1]] `salon.json` gives the settings. `running`, 3 unless given, 1 or more;
  `landing`, names of checks, each defined among `checks`; `escalation.acts`, 1 unless
  given, 0 for agents that only pass an escalation up; `escalation.topUp`, a quarter unless given, above 0 and at most 1. None is
  written back unless given.

- [x] [[r2]] A task waits its turn. Before a task's driver runs an agent step or a check
  it has not yet been let through for, it counts the repository's other tasks that a
  process drives and that wait on no person nor for their turn. With `running` of them
  or more, or with another task that has waited longer, it records `startQueued` once
  and looks again every two seconds; when let through it records `startAdmitted`. A task
  that never waited records neither. Two tasks deciding at once do so one at a time,
  under a lock kept with the repository's own records. A task whose process is gone
  holds no place, and one resumed keeps the place it had. Another task's log is read
  without holding it from its driver, and one that cannot be read counts for nothing. A
  task that cannot have the count goes on.
- [x] [[r3]] The page and the Desk say it. A task that waits its turn is still running
  and waits on no one; its node carries `waiting to start` while a process drives it, and
  the Desk is told the same of it.

C, a task that knows its steps:

- [x] [[c1]] A task is started for steps. `salon task … --steps SAL-PL-1b,SAL-PL-1c`
  records them in the task's first event, each written one way and once. A start is
  refused, and leaves no task and gives out no address, for what is not a step, steps of
  two plans, a plan the repository has not, and a step that is not there, is ticked,
  dropped, the person's, or a gate. The plan is read as it stands in the checkout.
  `steps` is not a provider option.
- [x] [[c2]] The steps are in the task's state and view, and the Desk's line for the task
  names them. A task with no plan, and a log from before, has none.

Not in C: ticking a step when its task is merged, and the plan's steps on the page with
the task doing each. Both are `plan_execution_plan.md`'s (B3, G1), where the plan is read
from its own branch.

Not in R: a mend for a plan's branch going before the others, which waits on plans; and
the server holding a ready step back before it asks for a brief (`plan_execution_plan.md`,
B4), which will count with the same rule.

F1, a task that waits on a task. Dropped 2026-12-02 but for f1a: plans order work beyond one
task.

- [x] [[f1a]] {by SAL-TK-106} A proposal is made under a task's address. `propose_task` mints the next
  `TK` address from the repository's catalogue and records it as the proposal's id; its
  reply names the address. A refused call mints nothing. A proposal recorded with a `P`
  id is still read, shown and answered.
  Superseded by `SAL-PL-36`: a proposal is given a `PR` address, not a `TK` one.
- [ ] [[f1b]] {dropped} A task starts under an address it is given. The driver's start takes an
  address and then mints none. It refuses one the catalogue has not given, and one a
  task already has. The launcher passes the proposal's address on approval, and the
  task's branch and page carry it.
- [ ] [[f1c]] {dropped} `after` names addresses. A proposal's `where` may be `after:` and one or
  more addresses. Each is held at the call to be a task or a proposal of the repository
  that is not rejected, declined or turned down; otherwise the call is refused with the
  address at fault. The proposal keeps them as a list.
- [ ] [[f1d]] {dropped} A proposal is approved only after what it follows. While anything it
  follows is a proposal not yet approved, its Approve is disabled and the preview says
  `Depends on SAL-TK-23`, naming each such address and nothing else. An approval sent
  anyway is refused.
- [ ] [[f1d2]] {dropped} Approving what follows something unmerged starts nothing. The approval is
  recorded with no task, the Desk is told it waits and on what, and the preview keeps its
  `Depends on` line. With everything it follows merged already, approval starts the task
  as now.
- [ ] [[f1e]] {dropped} The server starts it. On its regular reading of the Desks, the server
  starts an approved, waiting proposal once everything it follows is merged, from the
  branch as it then stands, records the task, and tells the Desk. It is started once,
  whatever else answers at the same moment, and a server started later takes up what
  waits.
- [ ] [[f1f]] {dropped} What it follows ended without a merge. When something a proposal follows
  is rejected, declined or turned down, salon withdraws the proposal, approved or not,
  and every proposal that follows it, each recorded as turned down with the address at
  fault. None is started. The Desk is told once. A task sent back at its gate, escalated,
  or approved and not merged withdraws nothing.
- [ ] [[f1g]] {dropped} A waiting proposal may be turned down, and what follows it is then treated
  as in F1f.
- [ ] [[f1h]] {dropped} The Desk is told. Its standing text says that `after` is acted on, that it
  names addresses, that a proposal's address is in the tool's reply, and that tasks
  touching the same files are proposed as a chain. It no longer says every task starts
  as soon as it is approved.
- [ ] [[f1i]] {human, spends, dropped} A real Desk proposes two tasks, the second after the
  first; both are approved at once, and the second starts from the first's merge.

P, a planning task that asks before it writes. Written 2026-12-01. The shape is the
author's but for open points 1 and 2, answered. Questions are design.md section 3's `ask` and `choose`, whose page is
built against the made-up world (`AskWidget`, `ChooseWidget`, `AskView.razor`, the
`questions` scene) and whose tools are not. The planner runs again with its answers
rather than keeping a session open while the person is away: every step already starts
fresh, and the exchange stays in the task's log. The human, 2026-12-01: "A, standing
texts steps 1–2 first". So P is begun once steps 1 and 2 of `standing_texts_plan.md` are
done, and P6's texts are templates from the first.

- [x] [[p1]] A planning task is given its plan's address. A task of the `plan` workflow
  is given a `PL` address from the catalogue when it starts, beside its `TK` one, and
  records it in its first event. The human, 2026-12-01, of both addresses or `PL` alone:
  "A, both addresses". Built 2026-12-01: `TaskStarted.WritesPlan`, minted above every
  plan number in the catalogue, the tasks' files, the plans' documents (`done/` too) and
  `plan-runs/`. A number held only by a plan document on a branch that never reached the
  checkout, with the catalogue and its mark both lost, could be given again. The planner is told it and the file to write,
  `docs/salon/plans/SAL-PL-<n>-<slug>.md`. An address given to a task that ends unmerged
  is not given again.
- [x] [[p2]] `ask` and `choose` for a planning step. Each call is recorded in the task's
  log as a question with an id. `ask`: the question, its background, and what it blocks.
  `choose`: the fork, a closed list of options with what each leads to and costs to undo,
  the option elevated and why or none, any stake the agent has, and whether the plan may
  be written on the elevated option meanwhile. Refused from every step but the author of
  a `plan` workflow. The boards' `ask` of section 9 is not built; this one keeps the name.
  Built 2026-12-01: `QuestionAsked` and `ChoicesOffered`, each numbered by its place in
  the log and folded into `TaskState.Questions`; the right `question`; options lettered a,
  b and on, two to six, each text at most 2,000 characters. The author's text is the
  template `Texts/questions.md`. The author's choices, open to the human: an `ask` must
  say what it blocks; a reason is refused where nothing is elevated; `meanwhile` needs an
  elevated option. Until P3 a question changes nothing about how the task runs.
- [x] [[p3]] The task waits on its questions. A planning step that ends with a question
  open that blocks ends neither as passed nor as failed: no check or review runs, the task
  waits on the person, and its node carries the sign of it. A `choose` that does not block
  is shown and waits on nothing.
  Built 2026-12-01: `StepFinished.Asking`, the phase `Asking` and the step status
  `Asking`; the planner's `WaitForAnswers`; `TaskState.WaitsOnAnswers`. The task and step
  nodes wait on the person and the attempt node is shown awaiting; the task's page shows
  "Questions at" the step, with Decline and no Resume; the Desk is told it waits. The draft is committed to the task's
  branch, and a step that asks and writes nothing has not failed. The author's choices,
  open to the human: a question left by an earlier attempt of the step holds it too; an
  attempt whose agent failed fails as any does, its questions kept; resuming a task that
  waits runs nothing; declining one escalates it with "Declined while it waited on
  answers". Once nothing blocks, the planner runs the step again; what that run is told
  is P5. Until P4 nothing answers, so a task that asks waits until it is declined.
- [x] [[p4]] The person answers. On the task's page each question is a thread: a reply
  answers it, a further reply follows it up, and a question may be withdrawn by the
  person. Each is recorded in the task's log with the time. An answer to choices that is
  none of the options is a reply like any other.
  Built 2026-12-01: `QuestionReplied` and `QuestionWithdrawn`, each with who and when;
  `TaskState.Threads`; `Driver.AnswerAsync`; `salon answer <task> <number> <text>`, with
  `--option <letter>` or `--withdraw`. The task's page shows the questions under its banner,
  each a thread with its number, Withdraw while open and a further reply once answered.
  Choices have a thread of their own, and in the made-up world words on choices answer
  them where they once became a question. Answering or withdrawing the last question that
  blocks drives the task on, and the step runs again. The author's choices, open to the
  human: an option is taken only while the choices are unanswered, and words follow them
  up after; only an open question is withdrawn, and a withdrawn one takes no reply; a
  question is answered only while no process drives the task, so a fork the plan went on
  past is answered once its step has ended; a reply is held to 2,000 characters, as the
  agent's texts are; the questions of a task that has ended are closed; a reply typed in a
  terminal may not begin with `--`. Until P5 the step that runs again is told nothing of
  the answers.
- [x] [[p5]] The planner runs again. Once no question that blocks is open, the planning
  step runs again in the same worktree, its draft there, given every question with its
  thread. It writes each answer into the plan's "Decided" with the person's words and the
  date. A step may ask in at most two rounds (`limit` on the step, 2 unless given); after
  that a call to `ask` or `choose` is refused and the plan is written with what is still
  open under "Open".
  Built 2026-12-01: `Step.Limit`, refused on any step but an author and below 1;
  `Questions.Round`, `NoMore` and `Earlier`; the templates `answers.md` and
  `no-more-questions.md`, and `questions.md` saying which round this is of how many. The
  attempt that runs again starts from the commit of the attempt that asked, so its draft
  is in its worktree; it is given each question it put at earlier attempts, the person's
  words fenced with who and the date, the option taken by its letter and label, a
  withdrawal, and "No answer yet" for one still open. The author's choices, open to the
  human: a round is an attempt that put anything to the person, a fork it went on past
  included; the rounds are counted over the whole task, so a review that sends the plan
  back does not give more; past the limit the tools are still offered and each call is
  refused with the reason, which the step's text says beforehand. Whether the planner
  does write each answer into "Decided" is the agent's to do, and is seen first in P9.
- [x] [[p6]] The `plan` workflow. A planner, strong, writing `docs/salon/plans/**` and
  `docs/salon/concepts/**` and not `design.md`, told what a plan is here by a standing
  text of its own; it may propose reworking as much of the behaviour as the request
  needs. Then a check that runs `salon plan check` on the worktree and sends a refused
  plan back to the planner with what was refused. Then a review: does what the plan says
  the code does now hold, is each step checkable, is each answer recorded. It does not
  refuse a plan for departing from the code or the design. Then the gate.
  Built 2026-12-01: `Templates/plan.json`, the library's `plan` and `review-plan` with the
  templates `plan.md` and `review-plan.md`, and `asked.md`, which gives the reviewer every
  question with what the person said. The check is `plans`, salon's own, run in the
  driver's process with no command (`Plans.Report`, `Plans.CheckName`). Each loop back to
  the planner, from the check and from the review, has a limit of 2. The author's choices,
  open to the human: the check counts only the plan the task writes, so a fault in another
  plan does not hold a planning task up; it refuses that plan where it has no document or
  names no territory, which `salon plan check` only mentions, as a plan with no territory
  cannot be approved; a budget is not required, as P8 asks for one at approval; a
  repository may not define a check named `plans`; an assembled workflow may not name the
  two steps, so that a plan is written only by a task that has a plan's address. A
  workflow of a repository's own that names `plans` for a task with no plan's address has
  every plan held, and is not told of plans with no territory, since whether one is approved
  is not read there; the check is not timed out and claims nothing on the machine.
- [x] [[p7]] The Desk proposes a plan first. Its standing text says to propose a `plan`
  task for work that is multi-file, multi-concept or not yet decided, and to say why; to
  plan where the person asks for one and not where they say none is needed; and to ask
  only what it needs to shape that task: the planner asks the rest once it has read the
  code.
  Built 2026-12-01: the template `plan-first.md`, put into the Desk's standing text after
  the paragraph that has larger work put as several tasks. The author's choices, open to
  the human: it is said only to a Desk that has the `plan` workflow among its workflows;
  the Desk is also told to say in the task's description what the plan is to settle.
  Whether a real Desk does as it is told is seen first in P9.
- [x] [[p8]] A merged plan is approved on the page. A plan with an address that is not
  approved shows Approve, with a budget where its document names none, doing what
  `salon plan approve` does, and says what `plan check` refuses where it would.
  Built 2026-12-01: `PlanView.OfUnapproved`, with `Unapproved`, `Refusals`, `Budget` and
  `Territory`; the server reads every plan document with an address in the checkout that
  has no log (`PlanFiles.Texts`, `PlanFiles.Stamp`), again only when a document,
  `salon.json`, a log or the commit checked out changes; `IPlanMoves.ApprovePlanAsync`,
  which the host makes with `PlanApprovals.AsWritten` as the command does. The plan's node
  shows its steps, none ready, and the column shows its territory, its budget or a field
  for one, what approving it would be refused for, and Approve. The author's choices, open
  to the human: what is refused is what the approval would refuse (`PlanRuns.Refusals`,
  which holds the plan and the plans it comes after, and the territory against the
  protected paths), and a document that differs from what is committed, while what the
  checkout does not show (uncommitted changes in a plan it comes after or `salon.json`, the
  branch, no branch checked out) is left to the approval's own refusal; Approve is
  disabled while anything is refused; a plan not approved waits on the user on every view,
  and has no owner to talk to; "Merged" is read as committed in the checkout, so a plan
  written by hand and committed is shown the same way.
- [ ] [[p9]] {human, spends, dropped} A real Desk is asked for something not yet planned,
  proposes a `plan` task, the planner asks, the person answers on the page, and the plan
  that reaches the gate passes `salon plan check` and is approved from the page.
  Run 2026-12-02 as SAL-TK-102, which wrote SAL-PL-3: the check and the review passed at the
  first attempt and what it said of the code held, but the planner asked nothing. It put
  six choices that were the person's under "Decided" as its own and listed them in its
  account for the approval. The Desk had told the person "Few decisions are needed", and
  its description said what the plan was to settle and that `step.md` was "shown to the
  user before approval". The person, 2026-12-02, on the fixes below: "Yes, each of these
  sound reasonable." P10, then P9 again.
  Run again 2026-12-02 as SAL-TK-103: the planner asked nine in its first round and three
  in its second, and "Decided" held only the person's answers. The person found it "a bit
  *too* eager to seek clarification": scope, the template test, the reviewers, the docs
  edits and the budget it might have chosen itself, the elevated option taken in six of
  eight. It wrote SAL-PL-4, as told, where SAL-PL-3 was to be replaced: a planning task
  is always given a new address. The task was declined and the work taken into
  `standing_texts_plan.md`, to be built by hand. Still to do: the planner asks only what
  changes the plan and is costly to undo, and uses `meanwhile`; an open question shows the
  task as waiting on the person while its step runs; a planning task may be given an
  unapproved plan's address to rewrite; an answer's date is the local one.
  Carried, with those four, to SAL-PL-7.
- [x] [[p10]] The planner asks what is the person's. `plan.md` says that a setting,
  command or file the plan adds, behaviour it takes away, how far the work reaches where
  the request leaves it open, what more or fewer tokens buy, and words the person is to
  approve are asked and not decided; that a request saying what
  the plan is to settle asks for it to be settled with the person; that the approval is not
  where a question is answered; that "Decided" holds only what the person said or the
  request says, and the author's own choices go under "The author's choices" with what
  each rests on. `review-plan.md` makes a finding of an author's choice under "Decided" and
  of a choice of the person's not put to them. `plan-first.md` has the Desk leave the
  settling to the planner and the user, not tell the user how few questions there will be,
  and not leave a decision to the approval. `answers.md` puts a withdrawn question the
  planner decides under "The author's choices". Tests in `PlanWorkflowTests` find each.
  Built 2026-12-02. The verifier (Sonnet) judged that SAL-PL-3 as written would now be
  failed, and that four of its six choices are plainly the person's under the new list;
  "how far the work reaches" was added for the other two, which were choices of scope.

F2, a started task brought up to date:

- [x] [[f2a]] An event moves a task's base. A task that waits after an escalation and has
  changed nothing is brought up to the commit the repository's branch is on: its branch
  is moved, and its base and head are that commit from then on, for the next step's
  worktree, for what the task is said to have changed, and for "changed nothing".
- [x] [[f2b]] A task with work of its own has that branch merged into its branch, and
  its base becomes the commit merged in, so what it changed is still only its own. A
  merge that would conflict is not begun: the task waits as it did and says why.
  Built 2026-11-30 as `Driver.BringUpToDateAsync`. Not in F2a and F2b: no command and
  nothing on the page calls it, which is F2c to F2e. The author's choices, open to the
  human: a repository on no branch brings nothing up to date; a task whose work is in the
  repository's branch already is refused, so its base is not moved past its own work; a
  task that changed nothing is moved to the repository's commit even where that lies
  behind it. It was tried on the simulated repository; only the merge itself was run
  against git.
- [ ] [[f2c]] `salon retry <task> --after <address>` records that the task waits on that
  address, which must be a task or proposal of the repository. The task's standing says
  what it waits on. Run again without `--after`, or with another address, it is
  replaced.
  - [x] [[f2c.1]] {by SAL-TK-104} A task's address may be waited on.
  - [ ] [[f2c.2]] {after f1c} A proposal's address may be waited on. Dropped with F1,
    2026-12-02; a part takes no mark, so it stays unticked.
- [ ] [[f2d]] {dropped} The server retries it. When the address is merged the server brings the
  task up to date and runs the failed step again, once. If what it waits on is rejected,
  declined or turned down, it goes back to waiting on the person and its Desk is told.
- [ ] [[f2e]] {dropped} The page offers it. Retry on a task that waits after an escalation may name
  a task to wait for.
- [ ] [[f2f]] {dropped} The Desk is told that a task which stopped for want of another's work may
  be retried after it, and to say so to the person in place of proposing it again.
  F2d to F2f are carried to SAL-PL-6.

- [ ] [[land]] {gate, dropped} What the plan has built lands.
