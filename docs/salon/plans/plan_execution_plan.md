# Plan execution: a plan is approved and run, not each task

Not yet a plan of work. It records what was asked, what has been decided and a proposed
shape; steps are written once the open points are closed.

## Why

The human, 2026-11-30: "Let's consider our current pattern of discussion and planning for
the desk. We've basically just been saying "go ahead" constantly, and really the Desk
should execute on a plan basis, not a task basis. But this requires our full dependency
framework, and the ability to break a plan down into a dependent set of tasks that can be
presented as a full task tree to the user, instead of this conversation. Escalation
requests to the user then bubble upwards, reaching the user, as any snags are hit within
that tree."

The review of the first sixty tasks (`desk_and_dogfooding_plan.md`) found many gates
approved within seconds of opening, with no reason given.

## Decided

All 2026-11-30, the human.

- **Work is approved as a plan.** The words under "Why".
- **A plan has a branch of its own.** Offered a plan branch with the user's gate at its
  merge: "A plan branch could have some benefit, for sure. However, consider the
  possibility of cross-plan dependencies, which (if cross-stream merging is not allowed)
  effectively makes plans unable to interleave if dependent."
- **Plans meet only in the repository's branch, and a plan lands in parts.** Offered three
  ways for a step of one plan to follow a step of another (wait for the whole plan, merge
  one plan's branch into the other's, or land the first plan in parts): "Yes, the 3rd is
  the best option here." And of leaving out merging between plan branches: "Landing I
  think is maybe the only option we should consider, for the cost described above for
  stacking." The cost: a plan would carry work the user has not approved, and rejecting
  the one it is built on strands it.
- **A plan has an agent that owns it, and it is the planner kept on.** "It also sounds
  like we sort of need a persistent agent per-plan, to coordinate (a specialist who owns
  that branch?)" And of the owner being the session that wrote the plan: "That makes sense
  to keep the planner on, though perhaps beginning compressed." The author's reading of
  the last words: the owner does not begin with the whole planning session in its context,
  but with the plan and a note, as a Desk does after it hands over.
- **An escalation gives every agent above it a turn, in order.** Offered that what the
  owner cannot settle goes straight to the user with the Desk only told: "I think the
  escalation should ping each agent in the hierarchy on the way up and take a turn, which
  can either solve (if within rights) or escalate further."

## What is there today

- Plan and step addresses, a plan salon can read and check, a task that knows its steps,
  `list_plans`, and salon honouring the order: `ideation_and_suggestions_plan.md`, H, C,
  D, F. Proposed, none built.
- A task that waits on a task, and a started task brought up to date: the same plan, F1
  and F2. Steps written, none begun.
- An escalation of a task the Desk dispatched gives the Desk a turn (design, section 16).
  The Desk can only tell the user.
- Every workflow ends at a gate that is the user's, and the validator refuses one that
  goes to the Desk (SAL009). The Desk decides no gate.
- A scope hands work down out of its own budget (`scopes_plan.md`). Decided, not built.
- A Specialist is "a type of planning agent which is capable, like the Desk, of proposing
  work and is stickier than the single planning session" (the human, 2026-11-28,
  `planning_step_plan.md`).

## Proposed shape (the author's, open to the human)

**A. What is approved.** A plan's steps, what each depends on, its gates, a budget and a
territory. Not the briefs: a brief written with the plan describes code that does not
exist yet, which is how SAL-TK-24 and SAL-TK-25 failed. A brief is written when its task
is dispatched, from the plan's branch as it then stands, and the task's address is minted
then. Approving the plan is the preview-and-approve the human asked for on 2026-11-26, for
all of it at once.

**B. The plan's branch.** `sal/pl-<n>`, cut from the repository's branch when the plan is
approved. A task of the plan starts from it and, once its review has passed, is merged
into it with no gate of the user's. The checks are run again on the plan's branch after
each merge, since nobody looks between; a failure there is an escalation.

**C. Landings.** A gate is a step of the plan, marked so. At a gate the user is shown what
the plan's branch holds beyond the repository's branch, and approving merges it. A plan
has a gate as its last step. A step of another plan that depends on a step here waits on
the landing that carries it, and the plan's check refuses a plan another depends on where
no gate stands at or after that step. Two plans with many such edges are one plan, or
share a part that should be a plan of its own: the check counts the edges and says so.

**D. Code schedules.** Starting a step whose dependencies are met, merging a passed task,
running the checks after, holding to the limit on running tasks, withdrawing what cannot
now run: all code, in the server, as F1e and F1f have it. No agent is asked whether a step
is ready.

**E. The plan's owner.** A scope (`scopes_plan.md`) with a branch and a lifetime where a
Specialist has paths.

- It begins when the plan is approved, from the plan and a note the planner leaves, and
  ends when the plan's last landing is merged.
- Its document is the plan. A session lost or handed over is built again from the plan and
  the summaries of its tasks.
- Its budget is the plan's, given by the Desk out of the Desk's own. Its tasks draw on it.
- It is given a turn by events only: a step ready for a brief, a task of its own finished,
  an escalation, a landing decided. Never by a timer.
- It writes each brief, acts on an escalation within its rights, and proposes changes to
  the plan.
- It is on the author's side of every isolation rule: it wrote the plan and the briefs. It
  decides no review and no gate.
- The Desk keeps what lies between plans: their order, the edges between them, the budget
  each is given. It is told in one line when a plan lands, breaks or asks for more.

**F. Escalation goes up one agent at a time.** A task, its plan's owner, the Desk (and any
scope between, once there are scopes), the user. Each is given one turn for an escalation
and either settles it or passes it up with a line saying why it could not.

- The owner's rights: retry with a note, retry after another task, bring a task up to
  date, add to a task's budget out of the plan's.
- The Desk's rights: add to a plan's budget out of its own, and anything that is between
  plans.
- Only the user's: a change to the approved steps or gates, a `cannot_do` that no retry
  answers, the repository's limit.
- A bound, so that invariant 5 holds: an agent acts once on an escalation. The same step
  failing again goes past that agent without a turn.
- What reaches the user is shown at the node where it began, with what each agent above it
  said, and not as a line in a conversation.

**G. Changing an approved plan.** The owner may split or join steps into tasks as it
likes. Adding, dropping or reordering steps, or moving a gate, is put to the user as the
difference from what was approved.

**H. The page.** A plan is a node between its Desk and its tasks, with its owner. A step
not yet dispatched is drawn as pending, with `Depends on` and the addresses. The plan is
approved, and its landings decided, at that node.

## What this changes elsewhere

- `ideation_and_suggestions_plan.md`, F1a to F1d2 and E: within a plan there are no
  proposals to approve one by one or as a batch. F1e and F1f stay, keyed on steps.
  `propose_task` stays for work that has no plan, and F1 as written may still serve it.
- The same plan's open point 6, a limit on running tasks, must be built before D here.
- A workflow run inside a plan has no gate of the user's at its end, which SAL009 refuses
  today.
- F2 is needed by B: a task that cannot be merged into the plan's branch is brought up to
  date and sent back to its author.

## Order to build in, as proposed

H of the ideation plan (a plan salon reads and checks); C there (a task knows its steps);
the limit on running tasks; B and D here; A and C; E and F; G; the page. Everything before
"A and C" is worth having whether or not the gate moves.

## Open

1. **Does a task of a plan pass into the plan's branch with no gate of the user's?** B
   assumes so. The human agreed to the branch and to landings, and was not asked this in
   so many words.
2. **Is one turn per escalation the right bound for an agent?** F proposes it.
3. **May a step open a plan beneath it?** The author leans to one level at first.
4. **What does the planner's note hold**, and is the owner a new session or the planner's
   own after a compression?
5. **A landing that would conflict with the repository's branch.** The author leans to
   bringing the plan's branch up to date as F2 would a task, and running the checks again
   before the gate is shown.
6. **A rejected landing.** Whether the plan ends, or the owner is told why and may propose
   a change to it.
7. **Does a Specialist own the plans in its territory**, in place of an owner for each?
   Left until scopes are built.
8. **What the process tier is run on.** A task's `test` is the first tier alone; a landing
   may be where the process tier belongs.
