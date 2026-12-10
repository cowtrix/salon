# Plan execution: a plan is approved and run, not each task

It records what was asked, what has been decided, a proposed shape, and steps. P1, P2 and
B1 to B6, L1, L2, L5, L6, O1, O2 and O3 are built, and most of P2a. What it waits on in `SAL-PL-5-ideation-and-suggestions.md` is built.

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

- **A task of a plan is merged into the plan's branch with no gate of the user's.** Put
  to the human with three conditions: "Yes I agree here".
  - Only a workflow with an independent review of its own may be merged so. Inside a plan
    salon refuses one without, or adds the review.
  - Gates are what the planner sets against one weak task being built on: a landing after
    a step much rests on. The plan's review checks where they stand, and the user may add
    or move them when approving. There is one kind of gate, and it lands.
  - The user may open any task of a running plan and send it back unasked. One already
    merged is not unmerged: the owner is told, with the note, and dispatches a mend.
    Nothing waits on the user unless they act.
  - A step is ticked when its task is merged into the plan's branch.

- **An agent acts once on a step's escalations, and always has its turn.** Put to the
  human as below: "Sounds good."
  - The count is for each step and each agent. A step that fails again after an agent
    has acted still gives that agent a turn, in which it can only pass the escalation up
    with what it tried.
  - The user acting on the step sets the count back for every agent.
  - A turn that fails or runs out passes the escalation up by itself, and says so. No
    agent holds one by being broken.
  - The count is a setting in `salon.json`, 1 unless set.
  - On a `cannot_do` the owner may act, by writing the brief again.
  - The checks failing on the plan's branch after a merge is an escalation about the
    branch: the owner may dispatch one mend, and after that it goes up.
  - While agents act, the node shows the escalation and who has it. Nothing waits on the
    user.

- **No plan lies within a plan. A step may be a planning step.** Put to the human as
  below: "Yes I think that sounds good."
  - A plan within a plan would need a branch cut from a plan's branch, which is the
    stacking ruled out above, and a gate that does not land in the repository's branch.
  - A step marked as a planning step has a task that writes a plan. What it writes is a
    plan in full, beside the first: its own address, branch and owner, approved by the
    user.
  - The new plan records the step it came from, and the page draws it beneath that step.
  - Steps of the first plan that need its work name its steps, and wait on its landing as
    on any other plan's.
  - When a landing that a plan waits on is merged, that plan's branch is brought up to
    the repository's branch before the waiting step starts.

- **A landing's gate has a task gate's three moves, and a rejected landing does not end
  the plan.** Put to the human as below: "Yes I agree".
  - Approve merges the stretch into the repository's branch.
  - Revise keeps the work: the owner is given the note and dispatches mends within the
    approved steps, and the gate opens again when they are merged. A note that needs
    other steps is answered by a proposed change to the plan.
  - Reject discards the stretch. The plan's branch is tagged where it stood,
    `salon/rejected/sal/pl-<n>`, and set back to the repository's branch. The owner is
    told the reason and may make one proposal, the same steps or changed ones. The plan
    waits until the user approves that or declines the plan. Only declining ends it.
  - A tick is a change to the plan's document on the plan's branch, so it reaches the
    repository's branch only with its landing. A rejected stretch leaves its steps
    unticked there with nothing undone.
  - Plans that wait on a plan that waits go on waiting. When a plan is declined, each
    plan with a step that can no longer be met has an escalation of it to its owner,
    who can only propose a change to its own plan.

- **A plan's branch takes the repository's branch in at three moments, and a conflict is
  mended by a task.** Put to the human as below: "Yes sounds good".
  - The moments: when a landing it waits on is merged; before a step is dispatched, if
    the repository's branch has moved; before a landing's gate is shown. The server does
    it, with no agent, where the merge is clean. The checks are run after, as after any
    merge. A commit on the repository's branch brings nothing about by itself.
  - If the repository's branch moves after a gate is shown, approving takes it in again
    and runs the checks. Clean and passing, the landing is merged without asking twice.
    Otherwise the gate is withdrawn and it is an escalation.
  - A merge that conflicts, or is clean and fails the checks, is an escalation about the
    branch. For a conflict salon begins the merge in the mend task's worktree and leaves
    the marks; the author resolves them as changes to files, and the task is reviewed and
    checked as any other. No agent runs git.
  - While the branch is in conflict the plan's other steps do not start.
  - A task running when the repository's branch is taken in is merged afterwards as
    usual, and brought up to date as F2 has it if that conflicts. So F2 comes before this
    plan, not after.

- **A repository names the checks run before a landing.** Put to the human as below:
  "Yes sounds good."
  - `salon.json` gains a list, `"landing": ["build", "test", "process"]` for salon, of
    checks defined beside `build` and `test`. They are run once before a landing's gate is
    shown. A repository that names none runs its ordinary checks there.
  - A task, and a merge into the plan's branch, keep the ordinary checks.
  - A failure shows no gate and is an escalation about the branch. The mend's brief names
    the failing tests, for the author to run by name.
  - Not in this plan: the same checks for a task that has no plan.

- **The owner begins as a new session, from a hand-over.** Offered the planner's own
  session compressed by the provider, or a new session begun from its standing text, the
  plan and a note the planner wrote: "Yes this is effectively a handover from the spawning
  agent".
  - The note is bounded as the Desk's notes are, an excess refused. It holds what an owner
    needs and a plan should not: what was considered and dropped, where trouble is
    expected, which code matters most. What a step depends on belongs in the plan.
  - The planner writes it at the end of each attempt, so the one kept is the approved
    plan's. It is kept on the machine beside the owner's conversation and shown read-only
    on the plan's node. It is not reviewed.
  - An owner whose session is lost begins again the same way, with the summaries of the
    plan's tasks.

- **The user approves steps, not briefs.** Put to the human as A below has it: "Yes".
  What is approved is each step's line, what it comes after, the gates, a budget and a
  territory. A brief is written by the owner when its step is ready, and may be read on
  its task from then. So a step's line must say what will be true when it is done, and
  the plan's review checks that each does.

- **What the owner and the Desk may do on an escalation.** Put to the human as below:
  "Yes this sounds correct".
  - The owner, within its plan: retry a task with a note; retry it after another is
    merged; bring it up to date with the plan's branch; write a brief again after a
    `cannot_do`; dispatch one mend for a branch in conflict or failing its checks; add to
    a task's budget out of the plan's; propose a change to the plan.
  - The Desk: add to a plan's budget once for each plan, by at most a quarter of what the
    user approved and never past the repository's limit, the fraction a setting; say in
    its turn what cause lies outside the plan; propose a task or a plan, as it may today.
    It has no other power over a plan.
  - Neither may decide a review or a gate, change the approved steps, gates or territory,
    spend past the repository's limit, act on another plan's tasks, or write in the
    repository.

- **What change to a plan needs the user's approval.** Put to the human as below: "Yes
  sounds good".
  - The owner's without asking: which steps share a task, whether a step takes more than
    one task, every brief, and mends within their bounds. A step done by several tasks is
    ticked when the last is merged.
  - The user's to approve: a step added or dropped, what a step comes after, the words of
    a step's line, a gate added, moved or removed, the territory, and a budget raised
    beyond the Desk's one addition.
  - The owner proposes a change through a tool, as step lines. Salon runs the plan's
    check on the result, shows the user its difference from what was approved, and on
    approval writes the lines into the plan's document on the plan's branch, as it writes
    ticks. No model reviews a change. A large one is a planning step, whose plan is
    reviewed in full, and the user may reject a change and ask for that.
  - While a change waits, the steps it would drop or alter do not start. Every other
    ready step does, and running tasks go on.
  - A ticked step is not changed or dropped. A dropped step stays in the document, marked
    so, and its letter is not given again.
  - The user changes a plan the same way, by telling the owner. The plan's document is
    not edited by hand on the repository's branch while the plan runs.

- **The page.** Put to the human as below: "Yes sounds reasonable".
  - A plan is a node under its Desk, and its children are its steps, which exist from the
    start, so the tree keeps its shape as the plan runs. A task hangs beneath the first
    step it covers, and any other step it covers links to it. A gate is a step and a node;
    a landing waits there. A plan from a planning step is beneath that step.
  - A plan shows its name, address, steps done of all, and one of `Proposed`, `Running`,
    `Landing`, `Rejected`, `Escalated`, `Finished`, `Declined`. A step shows its letter,
    its line and one of `Pending`, `Waiting to start`, `Running`, `Done`, `Held`,
    `Dropped`. A pending step shows `Depends on` and the addresses. A `human` step is
    marked the person's and has a place for the answer.
  - A dependency is a link: a line on the plane, the `Depends on` line in the list.
  - The moves are at the plan's node. A proposed plan: `Approve`, `Decline`. A landing:
    `Approve`, `Revise`, `Reject`. A change: `Approve`, `Reject`, with the difference. A
    running plan: `Decline`.
  - An escalation is shown where it began, with `With owner`, `With Desk` or `Waits on
    you`; what each agent said is behind a disclosure. The count of what waits on the
    person takes in plans to approve, landings, changes, escalations that reached them,
    and `human` steps something comes after.
  - The owner is the listener for what is selected within its plan.
  - The list is built first, the plane after: how a tree within a tree is laid out is
    open in `scopes_plan.md` and rests on `plane_stable_layout_plan.md`.

- **Where a plan's record is kept.** Put to the human as below: "Sounds good".
  - The plan's log of what happened is in a folder of its own in the repository, beside
    the tasks' folders and ignored by git as theirs are. What the page shows of a plan is
    read from it; no status is stored.
  - A summary is written there when the plan finishes or is declined, and committed: the
    steps and the tasks that did each, the landings and what was decided, each escalation
    and how far up it went, the budget used against the budget approved, and Friction.
  - The owner's conversation and its note are in the machine's data folder, as the Desk's
    are.
  - Only salon's server and commands write the plan's folder, under a short lock of the
    file. No agent does.

## What is there today

- Plan and step addresses, a plan salon can read and check (`salon plan check`), a task
  that records its steps, and a limit on running tasks: `SAL-PL-5-ideation-and-suggestions.md`,
  H, C and R, built 2026-11-30. `list_plans` and salon honouring the order (D, F there)
  are proposed, not built.
- A started task brought up to date: the same plan, F2a and F2b, built 2026-11-30 in the
  engine, with no command or page for it yet. It brings a task up to the repository's
  branch; a plan's branch is not yet a thing it can be brought up to.
- A task that waits on a task: the same plan, F1. Steps written, none begun.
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
- Only the user's: a change to the approved steps or gates, the repository's limit.
- The bound, so that invariant 5 holds, is under Decided.
- What reaches the user is shown at the node where it began, with what each agent above it
  said, and not as a line in a conversation.

**G. Changing an approved plan.** The owner may split or join steps into tasks as it
likes. Adding, dropping or reordering steps, or moving a gate, is put to the user as the
difference from what was approved.

**H. The page.** A plan is a node between its Desk and its tasks, with its owner. A step
not yet dispatched is drawn as pending, with `Depends on` and the addresses. The plan is
approved, and its landings decided, at that node.

## What this changes elsewhere

- `SAL-PL-5-ideation-and-suggestions.md`, F1a to F1d2 and E: within a plan there are no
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

1. Answered 2026-11-30: see Decided.
2. Answered 2026-11-30: see Decided.
3. Answered 2026-11-30: see Decided.
4. Answered 2026-11-30: see Decided.
5. Answered 2026-11-30: see Decided.
6. Answered 2026-11-30: see Decided.
7. **Does a Specialist own the plans in its territory**, in place of an owner for each?
   Left until scopes are built.
9. Answered 2026-11-30: see Decided. A, the rights in F, G and H were each put to the
   human.
10. Answered 2026-11-30: see Decided.

## Steps

Written 2026-11-30. Each is ticked only when verified against the code.

Needed first, from `SAL-PL-5-ideation-and-suggestions.md`: H (a plan salon reads and checks,
with addresses), C (a task knows its steps), R (a limit on running tasks, and the settings
this plan names), F2a and F2b (a task brought up to date). All were built
2026-11-30; their steps there say what is verified.

Two things the building of H settled, the author's and open to the human:

- A gate, a planning step and a dropped step are marks on the step's line, beside `human`
  and `spends`: `(after c; gate)`, `(plan)`, `(dropped)`.
- A plan's last gate waits on every step of the plan that is not the person's, whether or
  not it is written after them, so that a plan does not finish with work unrun. A step
  written after the last gate is therefore a circle, and refused.

P, a plan that is approved:

- [x] **P1. A step may be marked a gate or a planning step**, read with the rest of its
  line. The plan's check refuses a plan whose last step is not a gate, and a plan another
  plan's step depends on where no gate stands at or after the step depended on. It says
  how many edges two plans share.
  Built with H, mended and verified 2026-11-30. "At or after" is read as: a gate that
  waits on the step, by what it is written after or through other steps, and not one
  merely written below it. The refusal is against the plan depended on.
- [x] **P2. A plan is approved.** The approval records the steps, their dependencies, the
  gates, a budget and a territory as approved, and cuts `sal/pl-<n>` from the
  repository's branch. A plan not approved starts nothing.
  Built 2026-11-30: `salon plan approve <address> --budget <tokens> --territory
  <globs>`. The last sentence was settled with B1: the one way to start work for a step
  is `salon task --steps`, which refuses a plan that is not approved. Verified in two
  parts, the last sentence with B1. The author's choices, open to the human: a plan is
  approved only as it and every plan it waits on are committed, with none of them
  refused; a territory may not take in a protected path; a plan with no step left to run
  is not approved.
  Changed 2026-11-30. "The territory seems like something that should be embedded in
  the plan or tasks themselves, not in our approval command?" (the human, 2026-11-30),
  and "Let's build it before the trial". A verifier passed it at one reading and named
  six faults; four are mended and were not read again, and the rest are below.
  - The plan's document names its territory in a line of its own, `Territory: src/**,
    tests/**`, at the start of a line, outside any step and any fenced block, its paths
    separated by commas, each as written or in backticks, a full stop at the line's end
    left out. It is read from the document as committed. `salon plan approve <address>` grants that and prints it. A
    plan whose document has no such line is not approved, and `salon plan check` says
    so of each plan not yet approved, without refusing it.
  - `--territory` is gone from the command, which says where the territory is written.
  - The document may name a budget, `Budget: 2,000,000`. `--budget` at the approval is
    used in its place, and one of the two is needed.
  - A line that gives either a second time, a territory with no path, or a budget that
    is not a number above nought, is a problem of the plan, and it is refused as for
    any other.
  - An approved change of territory is written into the document's line in the commit
    that writes the change.
  - The author's, open to the human:
    - The budget may be in the document, and the command's wins. How much to spend is
      the human's at the moment of approving.
    - The territory is the plan's, not each step's.
    - A document with no territory is a note of `salon plan check` and not a refusal:
      a refusal there would also refuse the steps of every plan approved before this.
  - Known and left:
    - The log is what holds a running plan's territory. A `Territory:` line edited by
      hand on the plan's branch changes nothing, and nothing says the two differ.
    - The `Budget:` line is what was asked. It is not written again when the budget is
      added to.
    - A change of territory to a plan whose document has no line for it is recorded in
      the log and not written into the document.
    - A path with a comma in it is read as two.
    - A line of prose that begins `Territory:` or `Budget:`, in either case, is read
      as the plan's, and one that begins `Budget:` and is no number refuses the plan.
      A line written in bold, `**Territory:**`, is not read.
    - A change of territory alone now makes a commit on the plan's branch, so it is
      refused while that branch is checked out, as a change of steps is.
    - Nothing yet tells an agent that writes a plan to give it these lines (P4).
    - No test goes through `salon` itself or a real process.
- [x] **P2a. A plan has a log and a summary.** What happens to a plan is appended to a
  log in a folder of its own beside the tasks' folders, ignored by git, written only by
  the server and `salon`'s commands under a lock of the file, and a plan's state is read
  from it. A plan that finishes or is declined has a `summary.md` there, committed. An
  agent's write under the folder is refused as one under `tasks/` is.
  Built 2026-11-30, all but the summary, which waits on a plan that can finish or be
  declined (L2, L5): the folder is `docs/salon/plan-runs/<address>/`, the author's name
  for it. A verifier refused it for how a line cut short was mended, which could lose
  the log; that was rewritten, and a second verifier passed everything here but the
  summary. Known and left: the lock rests on Windows refusing a second open of a file.
  The summary was built 2026-11-30. A verifier found each claim true at its first
  reading, with six small faults and four sentences untrue; four faults and the
  sentences are mended, two faults are below, and its second reading found one line
  `salon plan decline` printed wrongly, mended since and not read again.
  - It is `docs/salon/plan-runs/<address>/summary.md`, written by `PlanSummary` from the
    plan's log, the plan's document where the plan ended and what was spent: the steps
    and the tasks that did each, mends, the landings and changes with who decided, what
    was passed above the owner and how far, the budget and each adding to it, and
    Friction.
  - Finished: the landing of the plan's last gate makes a second commit on top of the
    one that ticks the gate, holding the summary, before either branch moves. So the
    repository's branch has it with the landing, and a landing the checkout refuses
    leaves none behind.
  - Declined: `salon plan decline` writes it when it leaves no task of the plan under
    way, in a commit on the plan's branch. Declining again commits it only where it has
    changed. `salon plan show` says where it is committed. A plan declined after its
    last gate landed keeps the summary it has, and a plan whose branch is gone has none.
  - The author's, open to the human:
    - Friction is counted from the log, not written by anyone: each check that failed
      on the branch, conflict, task ended unmerged, landing sent back or rejected,
      approval withdrawn, change rejected, step stranded, adding to the budget.
    - A declined plan's summary is committed on the plan's branch, one commit above
      the tag that marks where it stood, since nothing of a plan reaches the
      repository's branch but by a landing. Where the plan's branch is checked out it
      is written into the plan's folder, uncommitted, for the human to commit.
    - It is written once, when the plan ends. Nothing writes it for a plan still
      running.
  - Known and left:
    - An escalation the owner settled itself is not in the plan's log as one. What
      caused it is under Friction where the log has it; a task that waited escalated
      and was retried is in that task's log only.
    - The owner's turns are counted only where the machine lists the repository:
      the server and `salon` count them, and a landing made with no data folder says
      none.
    - A landing found made already after being cut off is recorded as it stands, so a
      last landing merged by hand carries no summary.
    - What a task spent after the plan's last landing was approved is not in it.
    - A task that `salon plan decline` could not end, and that ends later by itself,
      brings no summary: declining again writes it.
    - A finished plan's summary gives its last landing a time a moment before the one
      the log has, since it is written before the merge.
    - A plan's branch checked out in a worktree other than the main one is moved under
      it, as a landing moves it.
    - The page shows none (G).
    - No test goes through git or a real process, and none has a declined plan whose
      branch is checked out or gone.
- [x] **P3. A change to an approved plan is put to the user** as its difference from what
  was approved, after the plan's check has passed on it: a step added, dropped or
  reworded, what a step comes after, a gate, the territory, the budget. On approval salon
  writes it into the plan's document on the plan's branch. While it waits, the steps it
  touches do not start and the rest run. A change to a ticked step is refused. Which
  steps share a task needs no approval.
  Built 2026-11-30, and passed by a verifier at its second reading, after it refused it
  for a change that could be approved once the plan had ended and one that could not be
  approved again after being cut off.
  - The owner's tool `propose_change` (the lines, a line for the user, and where they
    change the territory and tokens to add). It only records what is asked; the server
    puts it to the user at its next look as `changeProposed` in the plan's log, and tells
    the owner its number, or why it was not put.
  - The lines are step lines as the plan's document writes them. One with a step's
    letter takes that step's place, its continuation lines with it; one with a new
    letter is written after the step given before it, or before the plan's last gate
    where it is given first; a line the same as its step, ticked or not, changes
    nothing and only places the next; `dropped` drops a step, which stays in the
    document.
  - Refused: a ticked step, a dropped one, one a task is doing, a ticked box, a letter
    given twice, anything the plan's reader refuses, a change that alters nothing, a
    change to a plan whose last gate has landed, and
    whatever `PlanRuns.Refusals` says of what the change would leave: the plan's check
    alone and with the repository's other plans, a territory over a protected path, no
    step left to run. The tool refuses at once and the server checks again.
  - `salon plan show` gives the change's number, the owner's line and the difference:
    each step added, dropped or changed with what it was, the territory, the budget.
    It is taken against the steps the plan's log has as approved, so a line of the
    document changed by hand since shows in it.
  - While it waits: the steps it alters are not ready and `salon task --steps` refuses
    them, a gate it alters has no landing's checks run and a landing shown at it is
    withdrawn, and every other step goes on. A
    proposal made while one waits takes its place under the next number.
  - `salon plan change <address> approve <number>` reads the lines again against the
    plan's branch as it then stands, refuses where the check no longer passes or the
    branch is checked out, commits the document on the plan's branch and records
    `changeApproved` with the steps, territory and budget as approved from then. A
    document that holds the change already, from an approval cut off before it was
    recorded, is recorded as it stands.
    `reject <number> [--reason]` records `changeRejected`. The owner is told either.
  - After a rejected landing (L4) the owner may propose no lines at all, the same
    steps again. Approving a change then ends the rejection, and the tasks of the
    rejected stretch, marked as discarded when the landing was rejected, no longer hold
    their steps.
  - "Which steps share a task needs no approval" was true before this: the owner's
    brief and `salon task --steps` decide it.
  - The author's, open to the human:
    - Only the owner proposes. The user changes a plan by telling the owner, as the
      decision has it, and no command proposes.
    - A change is approved by its number, so that one put in its place meanwhile is
      not approved unseen.
    - The budget is only added to. The territory is given whole.
    - A new step's place in the document is by the line given before it.
    - A step a task is doing is not changed. The decision speaks only of a ticked one.
    - Approving a change that writes the document moves the plan's branch, so a
      landing shown is no longer of the branch as it stands: its checks are run again,
      and an approval of it that waited is withdrawn as for a branch moved by hand.
    - A gate may land while a change that does not alter it waits. Where that was
      the plan's last gate the change can no longer be approved.
    - No check is run on the commit that writes the change, as none is on a tick.
    - The name `propose_change`.
  - Known and left:
    - The difference is of steps as salon writes them, not of the document's text.
      Prose in the document is not changed by a change.
    - A changed step's continuation lines are replaced by one line.
    - "A large one is a planning step, whose plan is reviewed in full" waits on P4.
    - A step dropped that another plan's step comes after leaves that step waiting
      with nothing said. The check run on a change reads the plans this one needs,
      not those that need it, and L6's hope that this step would make it an
      escalation is not met.
    - The other plans are read as the main checkout has them, not as their branches.
    - A task of the plan on a build from before this cannot read the plan's log once
      it holds one of the new events.
    - Nothing but `salon plan show` says that a change waits: the Desk is not told,
      and the page shows none (G).
    - A proposal that adds tokens does not hold an escalation of the plan's budget
      with the owner.
    - A territory's path with a comma in it is read as two.
    - No test has a new territory reaching a task started later, and none goes
      through a real process.
- [ ] **P4. A planning step's task writes a plan beside its own**, which records the step
  it came from and is approved as any plan.

B, the plan's branch:

- [x] **B1. A task of a plan starts from the plan's branch**, under an address minted
  when it is dispatched, and its log names the plan and the steps it is for.
  Built and verified 2026-11-30: `salon task <workflow> --steps SAL-PL-1b`. The plan's
  log records the task and its steps under the plan's lock, so of two starts for one step
  one is refused, and a task that is declined gives its steps back. The author's choices,
  open to the human: the task's log also carries the plan's territory, and a write
  outside it is a scope violation, as is a write to the plan's own document; a task of a
  plan is started only in the repository's main checkout.
- [x] **B2. Inside a plan a workflow ends without a gate of the user's.** The validator
  allows it only for a task of a plan, and only for a workflow with an independent review
  of its own; one without is refused. Outside a plan SAL009 holds as now.
  Built and verified 2026-11-30. The author's choices, open to the human: the gate at the
  end of the workflow given is taken off when the task starts, so the built-in workflows
  serve inside a plan as they are; any other gate of the user's is refused (SAL011), and
  so is a workflow with no Verify step (SAL012).
- [x] **B3. A task whose review passed is merged into the plan's branch by the server**,
  its steps are ticked in the plan's document on that branch, and the repository's checks
  are run on the branch. A failure there is an escalation about the branch.
  Built 2026-11-30 and verified by a third verifier, after two refused it for how the
  escalation was recorded and for a live task that could lose its step. Not as written,
  the author's choices and open to the human: the task's own process makes the merge as
  its last act, under the plan's lock, and not the server, and `salon merge` makes one
  that was held; the checks run are those the task's workflow names; the escalation is
  only recorded in the plan's log, and E gives it to someone. Work that conflicts with
  the plan's branch escalates the task before it ends. Known and left:
  - A task merged between another's last look for conflicts and its merge leaves that
    one approved and not merged. It needs a conflict sent back to its author (F2c).
  - A process ended while the branch's checks run leaves them unrun until `salon merge`;
    B4's server should run what is owed.
  - A plan's branch checked out in a working copy apart from the main checkout is not
    seen, and is moved under it.
  - Which check is the newest is told by one commit lying behind another, which holds
    until a rejected landing sets the branch back (L4).
  - A task declined after its merge was made and not recorded leaves the plan's log
    saying its step is no one's, though the document says done.
- [x] **B4. The server starts what is ready.** A step is ready when the steps it depends
  on are ticked on the plan's branch, or, for another plan's, landed. Ready steps are
  given to the owner for a brief and started within the limit on running tasks, each
  once, whatever else happens at the same moment. A server started later takes up what
  waits.
  Built and verified 2026-11-30, by the second verifier. The server looks every five
  seconds; what is ready is read from the plan's log and the document on its branch, so
  nothing is kept that a later server lacks.
  - Not built, and left to their own steps: there is no owner, so no brief. A task's
    description is the step's line and a sentence naming the step and the plan (O4).
    Nothing lands, so a step after another plan's step, or after a gate of its own plan,
    never starts (L6, L2).
  - The author's choices, open to the human: every step's task runs `reviewed`; a step
    is started once, and one whose task was declined or ended unmerged is started again
    only by hand with `salon task --steps`, until an owner can retry it; nothing starts
    while the plan's branch has an escalation; a step after a task waits until that
    task's merge is in the plan's branch; `plan` steps are not started until P4; a start
    that fails is tried again after five minutes, and nobody is told but the server's
    log.
  - Known and left: the server still does not run branch checks that are owed. A task
    whose process died after it began holds its steps until `salon resume`. A starter the
    server cannot see as alive (an elevated one) can be taken for cut off in the moment
    before its log exists, and its step started twice. A step after a task that is
    recorded as merged only after the plan was approved is seen by the next server, not
    the running one. No test has two repositories with one that cannot be read, or a
    repository listed by a linked worktree.
- [x] **B5. The plan's branch takes the repository's branch in** when a landing it waits
  on is merged, before a step is dispatched if that branch has moved, and before a
  landing's gate is shown; the checks are run after. A commit on the repository's branch
  starts nothing by itself.
  Built 2026-11-30, and verified by the fifth verifier after four refusals, for the one
  moment that exists: before a step is dispatched. The
  server merges the repository's branch into the plan's branch with nothing checked out,
  records it in the plan's log, and runs the checks on what that left. A later server
  finds checks that are owed and runs them.
  - Not built, and left to their own steps: the two moments of a landing (L2, L6), which
    have the same merge and checks to call. A merge that conflicts is not made and the
    plan's steps wait, with nothing recorded and nobody told (B6).
  - The author's choices, open to the human: no step of the plan starts until the checks
    of the merge are recorded, where after a task's merge the next step starts while the
    checks run; the checks are every check of `salon.json`, since no workflow is at hand;
    the branch is taken in only when a step would otherwise start now and the repository
    has room among its running tasks, which is how a commit on the repository's branch brings nothing
    about by itself; a step after a task counts that task's merge in the repository's
    branch as met, and the plan's branch takes it in before the step starts; checks that
    could not be run are tried again after five minutes, and only the server's log says
    so; a failure of these checks is ended or replaced only by the checks of another
    taking in, whatever a task's checks say before or after, since a task's checks may be
    fewer, and what a task's checks left is kept apart from it, ended by these checks
    passing only where the task was merged before the taking in; a branch whose checks failed after it took the repository's branch in takes it
    in again when that branch moves and a step would start but for the escalation, so a
    mend committed there ends it, while an escalation left by a task's merge is not ended
    so; a plan whose repository's branch is gone takes nothing in and
    its steps go on.
  - Known and left:
    - Nothing shows an escalation about a plan's branch but the plan's log, and
      `salon merge` cannot run these checks again (G, B6).
    - A server killed between moving the branch and recording it leaves the merge
      unchecked.
    - A plan's branch that is checked out is not moved, and one git cannot judge the
      merge of is not either; the steps wait without a word. While it is checked out the
      server asks again every five seconds, under the plan's lock.
    - Room is the repository's, not what plans approved earlier leave: a plan may take
      the branch in and run the checks for a step that then waits its turn.
    - An escalation left by a taking in stands for good if the repository's branch is
      then deleted.
    - Of two escalations about one branch, a taking in's and a task's, the plan's state
      gives the taking in's first; the task's shows when that ends. While a task's
      stands nothing is taken in, so a taking in's beside it waits on the task's.
    - A task already running is merged into the plan's branch, and its own checks run,
      while checks are owed or an escalation stands.
    - Checks that cannot be run are tried every five minutes without end. A check
      whose claim is more than the machine's budget is recorded as failed, as a task's
      is.
    - The checks are those of `salon.json` in the main checkout, not as committed on the
      plan's branch.
    - A `salon.json` that cannot be read stops the look at every plan of the repository.
    - The server still does not run a task's owed checks: only those of a taking in.
    - Taking in decides on the state read before the plan's lock was had; that is right
      while the scheduler is its one caller.
    - A merge git refuses to make after saying it would be clean is not tried again
      until a branch or the log moves.
    - While a plan's ready steps wait for room or after a failed start, its document is
      read from its branch again every five seconds.
    - The checks run on another thread through the repository the scheduler reads with;
      the git one starts a process for each call and keeps nothing between them, and
      nothing tests the two at once.
    - A step after a task merged into the repository's branch may wait one more move of
      a branch or the log, where the server looked between the merge and its record.
    - The repository's branch may move between a step being chosen and its task
      starting; the task's merge then meets it as F2 has it.
    - Where these checks pass and a task's merge made before the taking in fails its
      own a moment earlier, the pass ends that escalation.
    - Once a landing has checks of its own (L1), "every check of `salon.json`" must
      leave those out.
    - A server with no data folder runs these checks outside the machine's resource
      queue, and in the queue the server's claim is named as a driver's.
    - `salon task --steps` by hand minds neither an escalation nor owed checks.
    - No test has a task's merge and a taking in at the same moment, a check with a
      claim on the machine, or a server stopped while the checks run. With git, only a
      plan's branch with no work of its own is tested; the merge commit is tested on the
      simulated repository.
- [x] **B6. A merge that conflicts** is an escalation about the branch, and no other step
  of the plan starts until it is mended. The mend's worktree is given with the merge
  begun and the marks left in the files.
  Built and verified 2026-11-30, by the first verifier, for the merge that exists: taking the repository's branch in before a
  step is dispatched. The conflict is an event of the plan's log, `branchConflicted`, with
  the two commits and the paths; while it stands no step of the plan is ready. A mend is a
  task of the plan for no step, `salon task <workflow> --mend SAL-PL-1`. When its merge is
  in the plan's branch the server records the branch as having taken the repository's in,
  and every check is owed and run as B5 has it.
  - Not built, and left to their own steps: the owner, which is to dispatch the mend (E4);
    until then the server starts it. An escalation that reaches anyone (E): the conflict
    shows in the plan's log, and in a task once a mend is started. The same for the merges
    of a landing (L2, L6). A mend for a branch that is clean and fails its checks.
  - The author's choices, open to the human:
    - "Salon begins the merge in the mend task's worktree and leaves the marks" is done
      without a merge under way in any checkout. Salon makes a merge commit of the two
      branches whose conflicting files hold both sides between the marks, and the mend's
      branch is cut at it. The worktree has the marks, the author's diff is only its
      resolutions, and the task is reviewed, checked and merged as any other. The driver
      knows nothing of a merge in progress.
    - A mend that would end approved with a mark still in a file it began with escalates
      and is not merged.
    - The server starts one mend for each commit of the repository's branch that
      conflicts, with `reviewed`, its description naming the files and the marks. One
      that was declined or ended unmerged is started again only by hand.
    - No mend is started where a file in conflict is outside the plan's territory or is
      the plan's document, since no task of the plan may write those. A person merges by
      hand into the plan's branch, and the server finds the branch holding what
      conflicted and records it.
    - While a mend runs nothing else of the plan starts and nothing more is taken in. If
      the repository's branch has moved on by the time the mend is merged, it is taken in
      again when a step would start, and may conflict again.
    - A conflict ends, with no mend, when the repository's branch moves to where the
      merge is clean and a step would start.
    - The conflict is recorded only when a step would otherwise start, as the taking in
      is.
  - Known and left:
    - A mend's territory is the plan's and its write scope its workflow's. A conflict in
      a file inside the territory and outside what `reviewed` writes gets a mend that
      cannot write the file, and escalates as a scope violation.
    - A file one side deleted and the other changed has no marks: it is kept as changed,
      and only the description says so.
    - The marks name the two commits by id, not the branches.
    - A file that holds a line beginning `<<<<<<< ` or `>>>>>>> ` for its own reasons
      cannot pass a mend.
    - The mend's merge is checked twice: its workflow's checks by the task, then every
      check by the server.
    - A mend started by hand for a conflict the server has a mend for is refused; one
      started after the repository's branch moved on mends the commit recorded, not the
      newest.
    - The merge commit a refused or failed start made is left in the repository with no
      branch on it.
    - A mend declined after it was merged and before the server recorded the taking in
      leaves that record to the next look, which makes it.
    - With git, one mend is tested end to end through the server; the refusals and the
      other orders are tested on the simulated repository.
    - `salon task --steps` by hand minds no conflict, as it minds no escalation.
    - A conflict stands for good, and the plan is passed over at every look, if the
      repository's branch is then deleted.
    - While the plan's branch is checked out, or git cannot judge the merge, a mend may
      be started for the conflict recorded though the repository's branch has since
      moved to where the merge is clean.
    - The marks are taken to be git's ordinary two sides. A repository set to show the
      base as well has a third the description does not name, and a conflict of binary
      files or of renames leaves no mark for salon to find.
    - Nothing but the plan's log shows that a conflict's one mend was declined.
    - No test has the repository's branch moving on while a mend runs, a mend started by
      hand after one was declined, a conflict beside an escalation from a taking in, or,
      with git, a file one side deleted.

L, landings:

- [x] **L1. `salon.json` names the checks run before a landing**, `landing`, each defined
  among `checks`; with none named, the ordinary checks. They are run once before the gate
  is shown, and a failure shows no gate and is an escalation about the branch.
  Built 2026-11-30, and passed by the third verifier for its code after two refusals: a
  gate that stayed shown when a task's late checks failed, and one withdrawn whenever the
  repository's branch moved. A gate is reached when every step it waits on is ticked on the plan's
  branch. The server then takes the repository's branch in if it has moved (B5's third
  moment, and B6's conflict and mend with it), runs the landing's checks on the plan's
  branch, and records `landingChecked` in the plan's log: passing, the plan's state has
  the landing, which is the gate shown; failing, it has an escalation about the branch.
  - Not built, and left to their own steps: anything that decides a landing (L2 to L4),
    so a plan at a gate waits there; the gate on the page and in a command (G); the
    escalation reaching anyone, and a mend whose brief names the failing tests (E4).
    `docs/salon/salon.json` names no `landing` yet: no agent writes that file.
  - The author's choices, open to the human:
    - The decided `"landing": ["build", "test", "process"]` needs something to keep
      `process` from every task, since a task runs every check of `checks`. A check
      given as `{ "run": "...", "landing": true }` is for landings only: `landing` must
      name it, a check step that salon assembles leaves it out, a workflow whose check
      step names it is refused, and the checks after a taking in leave it out. The
      ordinary checks are the rest. This ends what B5 left, "every check of
      `salon.json`". The `build` and `test` tools of an agent do not mind the mark.
    - A plan at a gate starts none of its steps, also those that do not come after the
      gate, and the landing's checks wait until every task of the plan has ended. So
      what a landing shows is the whole of the plan's branch, and it does not grow
      while the person looks. A task of another step that waits on a person holds the
      landing.
    - Where the repository's branch has moved, it is taken in and the ordinary checks
      are run as B5 has them, and then the landing's: checks in both are run twice.
    - A failure stands until the branch has moved, by a taking in or a merge, and the
      checks pass there; nothing runs them again on the same commit.
    - A gate shown stands though the repository's branch moves, and nothing is taken in
      for it: that waits for the approval (L2), as decided. It is withdrawn when a task
      is merged into the plan's branch, and the checks are run on what that left.
    - The landing's checks are not begun while the branch has an escalation from a
      task's merge or a taking in, and a gate shown is withdrawn when a task's checks of
      its merge fail.
    - A landing's failed checks hold only the plan at its gate: should the gate stop
      being reached, the plan's steps start again.
  - Known and left:
    - The last task's own checks of its merge may still run when the landing's begin, so
      a gate can be shown and then withdrawn, and where no `landing` is named the same
      checks run twice at once on one commit. Where an earlier task's checks fail late
      and the last task's then pass, the landing's checks run a second time on a commit
      they passed on.
    - A gate written after nothing, and not the last, is reached when the plan is
      approved, and the plan starts nothing until that landing is decided. The plan's
      check does not refuse such a gate.
    - `salon task --steps` by hand starts a step of a plan at a gate.
    - A commit made by hand on the plan's branch while a gate is shown leaves the
      landing recorded for the commit before it until the server next looks, which
      runs the checks again.
    - Checks that could not be run are tried again after five minutes, as B5's are.
    - With git, one landing's checks are tested through the server; the failure and
      the other orders are tested on the simulated repository. No test moves the
      branch while a landing's checks run.
- [x] **L2. Approving a landing merges it.** The gate shows what the plan's branch holds
  beyond the repository's. On approval the repository's branch is taken in again if it
  has moved and the checks run; clean and passing, the plan's branch is merged; otherwise
  the gate is withdrawn and it is an escalation.
  Built 2026-11-30, and passed by the second verifier after the first refused it for an
  approval that outlived a commit made by hand on the plan's branch: `salon plan show
  <address>` and `salon plan decide <address> approve`. When a gate is shown salon writes the difference of the plan's branch from
  the repository's, as the plan's branch last held it, to `landing-<gate>.diff` in the
  plan's folder. Approving records `landingApproved`, ticks the gate in a commit on the
  plan's branch, moves the repository's branch up to it, and records `landingMerged`;
  the steps after the gate then start.
  - Not built then, and left to their own steps: revising, rejecting and declining (L3 to
    L5); a step after another plan's landing (L6); the gate on the page (G); a plan's
    summary when its last landing is merged (P2a); telling anyone of a gate withdrawn (E).
  - The author's choices, open to the human:
    - The command merges at once where the repository's branch has not moved. Where it
      has, the command only records the approval, and the server takes the branch in,
      runs the ordinary checks and the landing's, and merges. With no server running
      such a landing waits.
    - The landing is a moving up of the repository's branch and no merge commit, since
      the plan's branch holds the repository's by then; a checkout whose git is set
      never to move a branch up makes a commit of it, and both branches are left there. Where the repository's
      branch is checked out in the main checkout its files are updated, and a merge
      that would overwrite changes there is not made: the approval stands, and
      `salon plan decide` again tries it. Where it is not checked out the branch alone
      is moved.
    - The gate is ticked by the landing, in a commit that only changes the plan's
      document, and no check is run on that commit.
    - An approval ends with no landing when the checks of the taking in or of the
      landing fail, when the two branches conflict, when a task is merged into the
      plan's branch, or when a task's checks of its merge fail. The person approves
      again once a gate is shown again.
    - An approval is for the commit the gate was shown for, and for what salon's own
      taking in leaves after it. A plan's branch found moved by hand ends the approval,
      recorded as `landingWithdrawn`, and the checks are run on it before a gate is
      shown again.
  - Known and left:
    - The difference is a file for a person to read; nothing lists the commits or
      counts the files. It is written when the gate is shown, and one that could not be
      written is not tried again.
    - A landing held by the checkout is tried again by the server only when a branch or
      the plan's log moves.
    - The repository's branch checked out in a working copy apart from the main
      checkout is moved under it.
    - A plan whose last landing is merged has nothing more to do, and nothing says it is
      finished.
    - The repository's branch moving between salon's look and its merge is caught under
      the plan's lock only against salon's own moves. Where that branch is not checked
      out a commit by hand in that moment makes the moving up fail, and the server
      tries when a branch or the log next moves; where it is checked out, a commit made
      in the instant before the merge is merged with the landing, unchecked.
    - A merge cut off after the repository's branch moved, where the plan's branch was
      then moved by hand, ends the approval: the taking in brings the tick, the steps
      after the gate start, and the log never has that landing as merged.
    - `landingMerged` found already made has, as where the repository's branch was, the
      commit that branch was at when it was found.
    - A gate ticked by hand on the plan's branch while an approval waits ends the
      approval, unless the repository's branch holds that commit, when it is recorded
      as the landing merged.
    - No test has the merge cut off after both branches moved, a git set never to move
      a branch up, or the repository's branch read again before the merge.
    - The commit that ticks the gate is made in a working copy of its own, and one left
      by a process cut off there is not cleared away.
    - No test has `salon plan show` while an approval waits, the exit code of a landing
      held, or a failure of git inside the server's merge.
    - With git, one approval is tested end to end; the taking in after a move, the
      failures and the cut-off merge are tested on the simulated repository.
- [x] **L3. Revising a landing** gives the owner the note, keeps the work, and opens the
  gate again when the mends it dispatches are merged.
  Built 2026-11-30, and passed by a verifier at its second reading, after it refused it
  for a mend that could be started without the user's note.
  - `salon plan decide <address> revise --reason <text>` records `landingRevised` where
    a gate is shown for the plan's branch as it stands. The note is at most 2,000
    characters and may not be empty. The branch is not moved and nothing is tagged.
  - While the revision stands no gate is shown, the landing's checks are not run and
    the repository's branch is not taken in.
  - The owner is told the note under `branch:revise:<gate>:<commit>`, as an escalation
    of the branch, and may call `mend` for it: the mend's task is told the user's note,
    a check that fails on the branch if one then does, and then the owner's text.
    `salon task <workflow> --mend` starts one too, told only what the user gives it.
  - A task merged into the plan's branch ends the revision. The scheduler then takes
    the repository's branch in if it has moved, runs the landing's checks, and the gate
    is shown again for what the branch then holds.
  - A revision the owner dispatches no mend for, or whose mend ended unmerged, goes up
    to the Desk and the user as any escalation of the branch does. `salon plan show`
    says the landing was sent back, with the note, and what mends it.
  - The author's, open to the human:
    - "The mends it dispatches" is one mend, the number E2 has. The user sending a
      landing back counts as the user acting, so the owner's count of mends begins
      again there. A second mend needs a second sending back.
    - Any task merged into the plan's branch ends the revision, the user's own
      `--mend` among them. Nothing checks that the mend did what the note asked: the
      user sees that at the gate.
    - Nothing takes a revision back. A user who thinks again starts a mend, or
      declines the plan.
    - A landing that is approved and not yet merged may still be sent back or
      rejected while its gate is shown, and that ends the approval. One whose merge
      the repository's branch holds already, cut off before it was recorded, may not.
  - Known and left:
    - "A note that needs other steps is answered by a proposed change to the plan":
      the owner has `propose_change` since P3, and is told so in words.
    - A revision made before the owner was first told anything is not said to it.
    - The mend's own checks of its merge failing is an escalation of its own, as for
      any task, and the owner has by then used its one mend.
    - The page has no Revise (G).
    - No test goes through a real process, and none has the Desk's turn on a revision.
- [x] **L4. Rejecting a landing** tags the plan's branch `salon/rejected/sal/pl-<n>`, sets
  it back to the repository's branch, and gives the owner the reason and one proposal.
  The plan waits until that is approved or the plan declined. The steps of the stretch
  are unticked on the branch.
  Built 2026-11-30, the rejecting first and the proposal with P3. A verifier found
  each claim of the rejecting true at its second reading, and another passed the
  proposal and what its approval does.
  - Built: `salon plan decide <address> reject [--reason <text>]`, where a gate is
    shown for the plan's branch as it stands. Under the plan's lock the branch is tagged
    where it stood, `salon/rejected/sal/pl-<n>` or the next free name after it, and
    moved to where the repository's branch then is; `landingRejected` records the gate,
    both commits, the tag and the reason. The steps of the stretch are unticked there
    because the branch no longer holds their ticks.
  - Built: while the rejection stands the scheduler starts nothing, takes nothing in
    and runs no check; `salon task --steps` and `--mend` are refused, and so is a merge
    into the plan's branch. Approving and revising are refused, and rejecting again
    answers as the first did and records nothing. A task's checks of its merge recorded
    after the rejection raise nothing.
    The conflict, the escalations of the branch and the checks owed are cleared, since
    they were of commits the branch has left.
  - Built: the owner is told the reason, the tag and that the plan waits. It is not an
    escalation and nothing goes up. `salon plan show` says the same.
  - Built: a plan's branch that is checked out is not moved, and the rejection is
    refused, as it is while a task of the plan is under way. A rejection cut off after
    the branch was set back and before it was recorded is recorded when asked again,
    though the repository's branch has moved since, and the server starts nothing of
    the plan meanwhile.
  - Built with P3: the owner's proposal, `propose_change`, with changed lines or with
    none for the same steps again, and the user's approval of it, which ends the
    rejection and has the steps of the stretch start again.
  - The author's, open to the human:
    - The branch is set back to where the repository's branch is when the plan is
      rejected, not to where it was when the gate was shown.
    - Rejecting ends no task. One started by hand while the gate is shown is to end
      first.
    - The tasks of the stretch stay in the plan's log as merged, and are marked as
      discarded so that their steps are no one's.
    - "One proposal" is one at a time: a proposal takes the place of one that waits,
      and after the user rejects one the owner may make another.
  - Known and left:
    - B3's note that the newest check is told by one commit lying behind another is
      met by forgetting the commits checked when a landing is rejected.
    - A plan's branch checked out in a working copy apart from the main checkout is
      moved under it, as for a landing.
    - A second rejection of a plan cannot be made, so the tag's next free name is not
      tested here.
    - No test has a task's merge refused for a rejected plan, since a rejection is
      refused while a task is under way.
    - A rejection cut off before it was recorded, where the plan's branch was then
      moved by hand, is not found: the tag stands and the log still has the gate.
    - The Desk is not told of a rejection.
    - The page has no Reject (G). No test goes through a real process.
- [x] **L5. Declining a plan ends it**, tagged `salon/declined/sal/pl-<n>`, its running
  tasks ended as `abandon` ends one. Every plan with a step that can no longer be met has
  an escalation of it.
  Built 2026-11-30, and passed by a verifier at its second reading, after it refused
  the step for a start that could take its steps after the plan was declined and for
  tasks the command could never end: `salon plan decline <address> [--reason <text>]`. The plan's log
  records `planDeclined` with the tag, put on the plan's branch where it stood. From
  then the server reads nothing of the plan, so it starts no step, takes nothing in and
  begins no check, and a check under way records nothing; a start by hand, a mend, a
  task's merge into the plan's branch, a landing and a second approval of the plan are
  each refused, a start also where it was begun before the plan was declined and takes
  its steps after. A task whose start was cut off, or that ended with the plan's log
  not told, is given up in the plan's log. The command then ends
  every task of the plan that has neither merged nor ended, as `salon abandon` does and
  by the build that started the task. Each other approved plan that is not declined has
  `stepsStranded` recorded for its unticked steps that come after a step of the declined
  plan that was neither ticked when that plan was approved nor carried by a landing of
  it, or after the whole plan where its last landing was not merged; `salon plan show`
  says them.
  - Not built, and left to their own steps: the escalation reaches no one, there being
    no owner (E1, O); it is a line in the plan's log and in `salon plan show`. The
    plan's summary when it is declined (P2a). Declining on the page (G2). A step that
    comes after a step dropped from another plan: no step is dropped from an approved
    plan until a change to one can be approved (P3), and the escalation is left to it.
  - The author's choices, open to the human:
    - A plan is declined first and its tasks ended after, so nothing new starts or
      merges while they end. A command cut off between leaves tasks running, and
      declining again ends them.
    - A stranded step holds nothing but itself and what comes after it: the plan's
      other steps go on, and its last gate is never reached.
    - A declined plan's branch is kept as a task's is, and a declined plan is not
      approved again.
    - What the declined plan landed stays in the repository's branch, and a step after
      a step so landed is still met.
  - Known and left:
    - A plan approved after another was declined, with a step after it, has nothing
      recorded: its step waits, as any step after an unlanded one does.
    - A step stranded behind another stranded step of its own plan is not named, only
      the step that comes after the declined plan.
    - A task whose review passes after its plan was declined and before the command
      ended it is held unmerged with "Plan was declined", and then ended.
    - A task approved and cut off before its merge was tried is not ended by the
      command, which names it at every decline; `salon resume` on it finds the plan
      declined.
    - A plan whose log or document could not be read when another was declined has no
      steps recorded, and nothing says so; declining again records them.
    - A plan with a step after a declined plan's is still read again at every look.
    - Tested on the simulated repository only, and the ending of a task only for one
      that waits; the ending of a running one is `abandon`'s, tested there. No test
      has a mend refused, a task's merge refused, or the command run from `salon`.
- [x] **L6. A step that depends on another plan's step** starts only when the landing
  that carries that step is merged and its own plan's branch has taken it in.
  Built 2026-11-30, in the scheduler, and passed by the second verifier at its second
  reading, after the first refused it for an untrue sentence, a read that failed being
  kept, and two claims with no test. A step of another plan is met at a commit when that
  plan's log has the landing of the gate that carries it and the commit holds that
  landing's; a whole plan, when its last gate's landing is so. A step met in the
  repository's branch and not yet in the plan's own is ready, so the plan's branch takes
  the repository's in and the step starts once the checks are recorded. B5's first
  moment, "when a landing it waits on is merged", is so folded into its second, before
  a step is dispatched. A gate that comes after another plan's step is reached the same
  way.
  - The author's choices, open to the human:
    - A step of another plan that was ticked when that plan was approved is met by the
      commit that plan was approved at: no landing carries it.
    - A step of a plan that is not approved is never met.
    - The landing is taken in when the waiting step would start, with room among the
      running tasks, and not at the moment the landing is merged.
  - Known and left:
    - A plan with a step that waits on another plan is read again at every look, its
      document from its branch with it.
    - A step dropped from a plan that another plan's step comes after leaves that step
      waiting for good, with nothing said; P3 is to make it an escalation, as L5 does
      for a plan declined.
    - A step added to the other plan's document after that plan was approved counts
      as carried by the gate it sits under, and a gate added after the last landed
      one moves what "the whole plan" waits for.
    - Two plans that land into different branches: a step of one that comes after the
      other waits for good.
    - The other plan's document is read at the path it was approved at. Moved, by hand
      to `plans/done/` or anywhere, it leaves every step that waits on that plan
      waiting.
    - A plan with an unmet step of another plan before an earlier gate, and a later
      landing approved that the checkout refuses, tries that merge at every look.
    - Tested on the simulated repository only. No test has a plan approved before the
      other plan's step was ticked: the taking in before any start covers it, and the
      commit is asked for besides. No test has the other plan's landing
      merged and not yet recorded, or a read of the other plan that fails.
- [x] **L7. The user may send back a merged task of a running plan.** The owner is given
  the note and dispatches a mend; nothing is unmerged, and nothing waits on the user.
  Built 2026-11-30, and passed by a verifier at its second reading, after it refused it
  for an owner that could mend no later note once one had gone up.
  - `salon decide <task> revise --reason <text>`, for a task merged into its plan's
    branch, records `taskSentBack` in the plan's log, with the note, at most 2,000
    characters and not empty. For any other task, and where the task's log or its
    plan's cannot be read, the command is the task's own, as before. No branch moves
    and nothing is tagged.
  - The plan is held by nothing: steps start, the repository's branch is taken in, and
    a gate is shown and may land with the note standing.
  - The owner is told under `branch:sent-back:<task>:<n>`, as an escalation of the
    branch, and may call `mend` for it: the mend's task is told a landing's note if one
    was sent back, each task's note, a check that fails if one does, and then the
    owner's text. `salon task <workflow> --mend` starts one too, told only what the
    user gives it. An escalation of the branch that went up earlier does not take a
    later note from the owner.
  - The note stands until a task for no step and no conflict, started after it, is
    merged into the plan's branch. `salon plan show` says it, and names a mend under
    way that was started after it.
  - A note the owner dispatches no mend for goes up to the Desk and the user as any
    escalation of the branch does.
  - Refused: a task whose work a rejected landing discarded, any task while a rejected
    landing holds the plan, and a task of a plan that was declined or has landed its
    last gate.
  - The author's, open to the human:
    - The command is `salon decide <task> revise`, the one a task at a gate is sent
      back with. Which it is rests on whether the task is merged into a plan.
    - "Dispatches a mend" is one mend, as for a landing sent back, and sending a task
      back counts as the user acting: the owner's count of mends begins again.
    - A gate may be shown and land while a note stands. Holding it would make the
      plan wait on the user, which the decision rules out.
    - A task already landed in the repository's branch may be sent back while the
      plan runs: the mend lands with the next gate.
    - Nothing takes a note back.
  - Known and left:
    - Nothing checks that the mend did what the note asked, nor that it was told the
      note: a `--mend` by hand is told only what the user gives it, and an owner's mend
      asked for a moment before a note is made is told nothing of that note. Either
      ends it.
    - A note ended by a mend whose work a rejected landing then discards does not
      stand again, and no one is told.
    - A note standing when the plan's last gate lands, or when the plan is declined,
      is never mended, and no one is told so.
    - A note still standing after its mend ended unmerged goes up, and stays in
      `salon plan show` until some mend is merged.
    - A mend under way for a failing check when the note is made does not end it.
    - A task whose log cannot be read is taken for a task of no plan.
    - A task started by a build from before this cannot read the plan's log once it
      holds the new event.
    - The page has no such move (G).
    - No test goes through `salon` itself or a real process.

O, the owner:

- [x] **O1. The planner leaves a note** through a tool of its own, bounded, an excess
  refused, written again at each attempt. It is kept on the machine.
  Built 2026-11-30 and passed by a verifier at its first reading: the tool `plan_note`,
  given a plan's address and the text, and the right `plan-note` that offers it. The note is one text in
  `<data>/plans/<repository key>/<address>/note.md`, and each call replaces it whole. A
  call is in the task's log with the note as its output.
  - The author's, open to the human:
    - There is no planner yet (`planning_step_plan.md`, C, is not built), so the tool
      is offered to any author step that may write under `docs/salon/plans/`: the
      `write` step of `docs` today. A verifier is never offered it.
    - The bound is 4,000 characters, where the Desk's notes may hold 6,000 in all.
    - It is refused for an address that is no plan's, for a plan with no document in
      the step's worktree, and once the plan is approved: the owner began from the note
      as it then was.
    - The folder is found by the repository's key on the machine's list, as the Desk's
      is. In a repository not on the list the call is refused and says why, and the
      step goes on.
  - Known and left:
    - The step's instructions say to call it at every attempt. Nothing fails an attempt
      that writes a plan and leaves no note; the owner then begins from the plan alone.
    - A note left by an attempt that was discarded, or by a task that was rejected or
      declined, stays until a later call replaces it.
    - Nothing reads the note yet (O2), and it is on no page (G3).
    - A note edited by hand is read whole, whatever its length: the owner must hold it
      to the bound when it reads it.
    - Whether the plan is approved is read before the note is written, with no lock, so
      an approval between the two can have its note replaced.
    - No test has a write that fails, or the command line giving the driver the data
      folder.
- [x] **O2. The owner begins when the plan is approved**, a new session given its
  standing text, the plan and the note, and ends when the plan's last landing is merged
  or the plan is declined. A session that is lost begins again the same way, with the
  summaries of the plan's tasks.
  Built 2026-11-30, and passed by a verifier at its second reading, after it refused
  the step for an owner told to look for a summary where it is not: `OwnerRoom`, a
  conversation in `<data>/plans/<repository key>/<address>/`
  beside the note, and `salon plan owner <address> [<text>]`, which says something to
  the owner and gives it a turn.
  - A session that begins is told the standing text, then the plan as it stands on the
    plan's branch, the note, and each of the plan's tasks with its summary, read as it
    is when the session begins. A session in being is not told them again.
  - A plan not approved has no owner. A plan declined, or whose last gate has landed,
    gives its owner no turn, and a turn asked of the room is recorded in the
    conversation as refused, with why. The command says why and records nothing.
  - The author's, open to the human:
    - "Begins when the plan is approved" is read as: from then it may be given a turn.
      Approving gives none by itself, since a turn costs tokens and the owner has
      nothing to act on until a step is ready (O3).
    - Every session is told the tasks' summaries, not only one that begins again: a
      first session has none to be told.
    - The bounds: 40,000 characters of the plan, the note's own 4,000, 3,000 of each
      summary and 15,000 of all, each cut said, and summaries left out counted.
    - The owner's model is `models.owner` in `salon.json`, else `strong`, else the
      first model it names, as the Desk's is found.
  - Known and left:
    - Nothing gives the owner a turn but the command (O3), and it has no tools (O4).
    - Its turns are counted against neither the plan's budget nor the repository's
      limit, though a turn is refused at the limit (O5).
    - The command needs the repository on the machine's list, and has no test of its
      own: the room is tested, the command line is not. It takes any second word as
      what is said, and is refused in a linked worktree.
    - No test has a session that begins after the owner hands over; the owner has no
      tool to hand over with.
    - It is on no page (G3).
- [x] **O3. The owner is given a turn only by events**: a step ready for a brief, a task
  of its plan finished, an escalation, a landing decided, something the user says to it.
  Built 2026-11-30, with the `brief` tool of O4, since a step ready for a brief means
  nothing to an owner that cannot brief it. Passed by a verifier on its second reading.
  - The server (`OwnerNews`, from the plan runner's five-second look) says each event in
    the owner's conversation, as salon, and records it as told (`ownerTold`), so that it
    is said once. Then it starts `salon plan owner <address>` in a process of its own,
    once for what the owner then has to answer.
  - The events: a step ready to start; a task of the plan merged, or ended unmerged; a
    task that waits escalated or stopped for budget, once for each time it comes to
    stand so; a check failed on the plan's branch after a merge, a taking in or at a
    landing; a conflict with the repository's branch; a landing merged; a step that
    can no longer be met. What the user says is `salon plan owner <address> <text>`.
  - A ready step is held from starting while the turn told of it is to come or under
    way, until the owner briefs it. It is started with its line once that turn has
    ended with no brief for it, has failed, was refused (the limit), or could not be
    given.
  - The owner's process starts no task: on Windows what it starts ends with it. A brief
    is a record in the owner's conversation (`ownerBriefed`), and the server starts the
    step, when it is ready and there is room, with the brief. So the owner can start
    nothing the server would not.
  - The author's, open to the human:
    - What had happened before the owner was first told anything is recorded as told
      and not said: a session that begins is given the plan and its tasks as they are.
    - A landing shown, a landing withdrawn and the plan's approval give no turn. "A
      landing decided" is, today, a landing approved and merged.
    - An owner that does not brief a step is not an escalation: the step starts with
      its line, so that no plan waits on an owner that is broken.
    - A turn is asked for once for each state of what is unanswered. A turn that fails
      is not asked for again until something more is said.
  - Known and left:
    - Each event gives a turn, and each turn costs tokens that nothing counts (O5).
    - A turn cut off with its process is asked for again only when the server next
      finds the conversation held by no process; a step it held starts when that turn
      is closed as failed.
    - A step that is held takes one of the places `running` leaves for the length of
      the turn, and a step beyond those places is not put to the owner until one frees.
    - The server waits on each owner's process to say it has begun, up to a minute,
      before it looks again.
    - A turn's process that fails after it has said it began records that, and the
      step is released. One that is killed outright, or finds the conversation held,
      records nothing: see the turn cut off, above.
    - An older build cannot read a conversation that holds `ownerTold` or
      `ownerBriefed`.
    - A brief recorded after the server has started the step with its line is never
      used, though the tool said it would be. That needs the step released while a
      turn still runs, as when a turn is given again after a lost session.
    - No test gives the owner a refusal at the limit, or finds its conversation held
      by another process.
    - The server tells and wakes only with a data folder, which `salon serve` always
      has. The process tier has no test of the owner's turn in a process of its own.
- [x] **O4. The owner's tools**: brief a ready step, retry a task with a note or after
  another, bring a task up to date, add to a task's budget, propose a change to the plan.
  It has none that decides a review or a gate, and a test holds that.
  Built 2026-11-30, with O3: `brief`, given one step and the text. It is refused for a
  step salon has not told the owner is ready, for one that is ticked, for one a task has
  begun on, ended or not, and for a text that is empty or over 8,000 characters. It
  records the brief and starts nothing: the server starts the step, and the task's
  description is the brief and, after it, the step's line as approved. A brief given
  again before the task starts replaces the last. One brief for several steps is not
  built.
  Built 2026-11-30: `retry_task` (a task, a note, a task to come after) and
  `update_task`. Passed by a verifier on its third reading.
  - Each records what is asked in the owner's conversation (`ownerAsked`). The server
    does it at its next look and records how it went (`ownerAskSettled`), so it is done
    once. The owner's process starts nothing, as with a brief.
  - Each is refused for a task that is not the plan's, or that does not wait escalated,
    while something asked of the same task is still to be done, and for a note over
    2,000 characters. A retry is refused for a task to come after that is the same
    task, is not the plan's, or ended unmerged.
  - A retry after another task waits until that task is merged into the plan's branch,
    is then brought up to date, and then retried. Where that task ends unmerged, or the
    bringing up to date is not made, it is not retried and the owner is told.
  - `salon update <task-id>` is new: the driver could bring a task up to date and no
    command reached it. It is handed to the build that started the task, as `retry`
    and `resume` are.
  - The author's, open to the human:
    - The names `retry_task`, `update_task` and `salon update`.
    - A retry that was made is not told to the owner: what comes of it is. A bringing
      up to date is told either way.
    - A task stopped for budget is not brought up to date: the driver does it only
      for one that escalated.
  - Known and left:
    - A retry after a task that already has everything the plan's branch holds is
      refused by the bringing up to date, and the owner must retry without `after`.
    - The owner may retry a task any number of times (E2).
    - A task started by a build from before `salon update` cannot be brought up to
      date, and so cannot be retried after another: that build refuses the command
      with its usage text, of which the owner is told the first 400 characters.
    - A retry that waits on another task cannot be withdrawn, and nothing more can be
      asked of its task until that other task is merged or ends.
    - The server waits a minute on each command. A bringing up to date that takes
      longer is told as not made, though it may yet be.
    - A server that stops between doing what was asked and recording it does it again
      at its next start. The driver refuses what no longer applies, and the owner is
      then told it was not done.
    - Two askings of one task made at the same moment may both be recorded; the second
      is refused when it is done.
    - What was asked of a plan that has since ended is never settled.
    - The process tier tests `salon update`, and not the server's doing of what an
      owner asked through a real process.
  Built 2026-11-30, with O5: `add_budget` (a task, the tokens), for a task that stopped
  at a budget of its own. It is refused for a task that stopped at the plan's budget or
  the repository's limit, for tokens that are not more than the task is over by, and for
  more than the plan has left. The server does it as `salon budget` does, and tells the
  owner only where it could not.
  Built 2026-11-30: the test that the owner has no tool that decides
  (`The_owner_has_no_tool_that_decides_a_review_or_a_gate`). It holds the owner's tools
  to the four above and what the server may do for an owner to those and a start, and
  has an owner call every other tool salon serves and some names made up, each on a task,
  the plan and its gate: all are refused and neither log gains a line. A new tool fails it until
  the test is read again. A verifier found it held only the names it listed; it now
  takes every tool salon's tool server offers, and passed at the second reading.
  Proposing a change to the plan, `propose_change`, was built with P3 and passed by a
  verifier, who found that only `salon plan change` approves or rejects one.
- [x] **O5. A plan's budget is the Desk's to give and its tasks' to draw on.** A task's
  budget comes out of the plan's, and the plan's running out is an escalation.
  Built 2026-11-30. A verifier passed the code on its second reading and refused the
  step for the first two readings under "The author's" below. The human accepted them
  on 2026-11-30: "All sounds good, let's continue".
  - What a plan has used is counted, not stored: every token its tasks' logs report,
    however each task ended, and every token of its owner's turns (`SpendingLimit.Plan`).
    It is in tokens as a task's budget is, unweighted, and no period bounds it.
  - Once it is used up, a task of the plan stops before its next agent step
    (`budgetExceeded` with the plan's address), the server starts no step of the plan,
    mends among them, takes the repository's branch in for none, and the owner is told
    once for each budget the plan has had. `salon plan show` says what is used.
  - `salon plan budget <address> <tokens>` adds to it (`planBudgetRaised` in the plan's
    log) and, once the plan is no longer out, names the tasks that stopped for it. Such a task goes on with `salon
    resume`, which is refused while the plan is still out; `salon budget` is refused
    for it.
  - The owner's turns are now counted against the repository's limit as well.
  - The author's, accepted by the human:
    - "The Desk's to give" is not built here: the user gives the budget at approval and
      adds to it with `salon plan budget`. The Desk's one addition is E5.
    - "A task's budget comes out of the plan's" is read as: a task spends the plan's
      budget and never past it. A task is not handed a share when it starts; it keeps
      the budget `salon.json` gives a task, and the owner may add to that out of what
      the plan has left.
    - "Running out is an escalation" was, until E1, the tasks stopped, the steps held,
      the owner told and `salon plan show` saying so. Since E1 it goes up as any
      escalation does: the owner, which has no tool for it, then the Desk, then the user.
    - An owner's turn is not refused at the plan's budget: its turns come only from
      events, and it is how a plan will ask for more (E1, E5).
    - A landing is not held by a budget used up: its checks spend no tokens.
  - Known and left:
    - The stop is before an agent step, so a plan overruns its budget by what the steps
      then running use.
    - The server does not resume the tasks that stopped once the budget is raised: the
      user does, one by one.
    - A build from before this cannot read a plan's log that holds `planBudgetRaised`,
      so a task still on such a build fails at its merge once the budget is raised.
    - A task's log that cannot be read just then counts as nothing used.
    - What the owner added to a task's budget is written in the task's summary as the
      user's doing, as its retries are.
    - What the plan has left is checked when the owner asks, not when the server adds.
    - Without the machine's data folder, as in a test's driver, the owner's turns are
      not counted.
    - The page shows the stop on the task. It has no plan to show a budget on (G1).
    - The process tier has no test of `salon plan budget` through a real process.
    - A task started by a build from before this never stops at its plan's budget:
      every command on it is handed to that build.
    - `/usage` does not show the owners' turns, though the limit counts them, so the
      page may show a repository under a limit it has reached.
    - Two things the owner asks for at once may each add up to all the plan has left.
      The tasks still stop at the plan's budget.
    - No test holds a mend while the plan is out, has the repository's limit reached
      at the same moment as the plan's budget, or reaches `SpendingLimit.Of` for a
      listed repository.

E, escalation:

- [x] **E1. An escalation gives each agent above it a turn in order**: the plan's owner,
  then the Desk, then the user. An agent that does not settle it passes it up with a
  line.
  Built 2026-11-30, with E3. A verifier refused it on its first reading: an escalation
  told while a turn was under way went up as failed when that turn failed, and one could
  stay with the Desk for good after a turn cut off or a process that failed. Mended, and
  passed at its second reading, with one more fault found then: an escalation the Desk
  had answered stayed with it while anything else said to the Desk had no turn. That
  was mended and passed at a third reading.
  - An escalation of a plan is: a task of it that waits escalated or stopped at a budget
    of its own; a check failed on its branch after a task's merge, a taking in or for a
    landing; a conflict before any mend of it, and again once a mend of it has ended
    unmerged; a step that can no longer be met; its budget used
    up (`Owner.Escalations`). A task merged, ended or stopped at the plan's budget or
    the repository's limit, and a landing merged, are news to the owner and go no
    further.
  - The owner is told of each as before, and now also what to name it by. Its tool
    `pass_up` (what it is about, a line of at most 600 characters) records the passing
    in its conversation. It is refused for what the owner was not told of, for what has
    gone up, and for what the owner has asked salon to do something about. Once an
    escalation of a task has gone up, the owner's tools for that task are refused.
  - The server, at each look, records in the plan's log (`escalationPassed`) each
    escalation that has left the owner: with its line where it called `pass_up`;
    without one where a turn told of it ended, well or not, and nothing the owner asked
    for it still stands. A turn that failed counts only where it was told of the
    escalation; what is said during a turn has a turn of its own. It then tells the Desk, once, with what the owner said, and gives the Desk a
    turn. The Desk's `pass_up`, or its turn ending, is recorded the same way, and the
    escalation then waits on the user.
  - `salon plan show` says of each escalation that still stands and has gone up whether
    it is with the Desk or waits on the user, and what each agent said.
  - An escalation that no longer stands is passed no further. What was passed stays in
    the plan's log.
  - The author's, open to the human:
    - To settle is to act: the owner asking for a retry or for budget for the task
      holds the escalation with the owner. Where salon could not do what was asked, the
      owner is told and has one more turn before it goes up. Bringing a task up to date
      holds it only until that is done: the owner is told how it went, and has a turn
      in which to retry.
    - What has gone up is no longer the owner's to act on, though the user asks it to
      through `salon plan owner`. This narrows O4's tools.
    - A turn that ends with nothing done passes the escalation up by itself, with no
      line. Nothing waits on an agent saying so.
    - The Desk is given a turn though it can only say what it makes of it: the one
      thing it may do for a plan is E5.
    - A conflict is not an escalation while a task mends it.
    - The name `pass_up`.
  - Known and left:
    - What reaches the user is shown by `salon plan show` only. The page, and the
      user's moves there, are E6.
    - A retry the server made holds the escalation with the owner though the task then
      does not run again.
    - An owner told of something before this was built, whose turn has since ended, has
      it passed up at the server's next look.
    - What stood before an owner was first told anything is never passed up.
    - A build from before this cannot read a plan's log that holds `escalationPassed`,
      so a task of the plan still on such a build fails at its merge.
    - A turn asked for whose process ends before it records anything is waited for
      until the server starts again, and for good if it ends so each time.
    - Where a turn's process is slow to say it began, the server records the turn as
      one that could not be given, and the escalation may go up as failed though the
      turn then runs.
    - A retry after another task holds the escalation with the owner for as long as
      that other task neither merges nor ends.
    - A conflict whose mend the server could not start, where a file is outside the
      territory, is told to the owner as any conflict is.
    - No test has two plans' escalations with the Desk at once, a retry after another
      task holding one, or a budget used up going the whole way up.
    - Each escalation of a plan gives the Desk a turn of its own where they reach it at
      different looks, and the Desk's turns are spent against the repository's limit,
      not the plan's budget.
    - The process tier has no test of this through a real process.
- [x] **E2. An agent acts once on a step.** A further escalation of that step still gives
  it a turn, in which its tools for acting are refused. The number is `salon.json`'s, 1
  unless set, and the user acting on the step sets the count back.
  Built 2026-11-30. A verifier passed it, and found with E5 that the Desk's addition
  set the count back. That was mended, and passed at its second reading.
  - The owner's acts are counted in its conversation, for each task: a `retry_task` or
    an `add_budget` counts when it is asked, and no longer where salon could not do it.
    `update_task` does not count.
  - At the number `salon.json` gives in `"escalation": { "acts": N }`, 1 unless set and
    0 allowed, `retry_task`, `add_budget` and `update_task` are refused for that task.
    The owner is still told when the task waits again, with a sentence saying it can
    only pass it up, and `pass_up` is not refused.
  - When a task comes to wait escalated anew and the owner had asked nothing of it
    since it was last told of it as an escalation, the user moved it on: the server
    records that (`ownerActsReset`) and the count for the task begins again. A stop at
    the plan's budget or the repository's limit between two escalations changes
    nothing, whoever had the task go on after it.
  - The author's, open to the human:
    - The count is kept for a task, not a step. A step has one task unless the user
      starts another for it, which is the user acting on the step, and a new task is
      counted from nothing.
    - Bringing a task up to date is not an act that counts, and is refused with the
      others once the count is reached.
    - The Desk has no tool that acts on a step, so nothing is counted for it. Its one
      addition to a plan's budget is counted for the plan (E5).
    - A task resumed after it stopped at the plan's budget or the repository's limit,
      by the user or after the Desk's addition, is not the user acting on it.
  - Known and left:
    - Where the user retries a task before it fails again after the owner's own
      retry, the count is not set back: salon cannot tell whose retry ran.
    - The owner's standing text says only that it may act so often, not the number.
    - An owner that asks for a task before salon has told it of that escalation, as
      on the user's word through `salon plan owner`, is never told of it, and the
      next escalation then sets its count back.
    - No test goes through a real process.
- [x] **E3. A turn that fails or runs out passes the escalation up**, recorded as that.
  Built 2026-11-30, with E1, and passed by a verifier at its second reading. A passing
  is recorded with how it came about: `said`, `unanswered` for a turn that ended well
  with nothing done, and `failed` where a turn told of the escalation failed, or one was
  refused, as at the repository's limit, or could not be given after it was said.
  `salon plan show` says which. The same holds for the Desk.
  - The author's, open to the human: "runs out" is read as a turn refused at the
    repository's limit. A turn has no budget of its own to run out of.
- [x] **E4. On a `cannot_do` the owner may write the brief again**; on an escalation
  about the branch it may dispatch one mend.
  Built 2026-11-30, and passed by a verifier at its first reading, with doubts that are
  mended or written below.
  - A task whose agent called `cannot_do` is told to the owner as that, with a sentence
    saying it may write the brief again: the note of `retry_task` may then be as long
    as a brief, 8,000 characters, where another task's is 2,000.
  - `mend` (the text) is the owner's tool for the plan's branch. It records what is
    asked; the server starts one `reviewed` task of the plan for it at its next look,
    as `salon task reviewed --mend` does, and tells the owner only where it could not.
    The task is told what salon knows, and then the owner's text.
  - For a conflict whose mend ended unmerged, that is a mend as B6 has it. For a check
    that fails on the branch, after a task's merge, a taking in or for a landing, it is
    new: a task of the plan for no step, cut at the plan's branch, told the check and
    the end of what it said. `--mend` starts one where the branch is in no conflict
    and a check has failed, and one at a time.
  - Its merge ends the escalation as each kind ends: its own checks of its merge for a
    task's; every check, owed at its merge as after a taking in, for a taking in's;
    the landing's checks, run again as the branch has moved, for a landing's.
  - `mend` is refused where nothing of the branch waits, where a mend is under way or
    asked for, where a conflict is in a file outside the territory or in the plan's
    document, for what has gone up, and once the owner has dispatched as many as
    `escalation.acts`. That count begins again when the branch stands with no
    conflict, no failed check and no checks owed.
  - While a mend is asked for or under way the escalation stays with the owner. One
    that ends unmerged leaves it to go up at the owner's next turn.
  - The author's, open to the human:
    - The brief written again is the note of a retry. The task keeps its first brief,
      and its agent is given the note after it, as any retry's.
    - "One mend" is the number E2 has, counted for the plan's branch and not for
      each escalation of it, so a mend whose checks fail again is not followed by
      another.
    - The owner is told it may mend after every escalation of the branch, and that
      it may only so often; the tool says when it may not.
    - The name `mend`.
  - Known and left:
    - The server still starts the first mend of a conflict, as B6 has it. The owner's
      `mend` is taken for a conflict once that one has ended, or where the server's
      start of it failed and no mend runs.
    - The escalation stays with the owner while any mend of the branch is under way,
      the user's own among them, and while such a task waits escalated; `pass_up` is
      then refused as for something the owner asked. The task's own escalation still
      goes up.
    - Where the server is told a mend did not start though it then does, the owner's
      count is given back.
    - A mend's brief does not name the failing tests one by one: it has the end of
      the check's output, 3,000 characters.
    - Between the server starting a mend and the plan's log having its task, an
      owner's turn that ends lets the escalation go up.
    - A user who starts a task with `--mend` for a failing check is not counted.
    - A task of a plan for no step from before this, if any is under way, reads as a
      mend of checks.
    - No test runs a mend for a taking in's checks or a landing's through a driver,
      and none goes through a real process.
- [x] **E5. The Desk may add to a plan's budget once**, by at most the fraction
  `salon.json` gives, a quarter unless set, and never past the repository's limit. A
  second call, or one over the fraction, is refused. It is told in one line
  when a plan lands, waits, is declined or asks for more.
  Built 2026-11-30. A verifier refused it on its first reading: a task resumed after
  the Desk's addition set the owner's count back, and an addition made was told as not
  made where the stopped tasks could not then be read. Mended, and passed at its
  second reading.
  - `add_plan_budget` (a plan, the tokens) is the Desk's tool. It records what is asked
    in the Desk's conversation; the server adds it at its next look
    (`planBudgetRaised` with `desk`), once, and tells the Desk only where it could not.
  - It is refused for a plan the Desk has added to, while an addition asked for is
    still to be made, for a plan whose budget being used up has not reached the Desk
    or has left it, for more than the part `"escalation": { "topUp": 0.25 }` gives of
    the plan's budget as it then stands, for no more than the plan is over by, and for
    more than the repository has left of its limit in the period. The server holds to
    the once and to the part again when it adds.
  - The Desk is told what it may add when the plan's budget being used up reaches it.
    While its addition is still to be made the escalation is not passed to the user.
  - Once it is added and the plan is no longer out, the server resumes each task of the
    plan that had stopped for the budget, as `salon resume` does.
  - `salon plan show` says what the Desk added.
  - The Desk is told in one line, once each, when a plan lands, when a landing is shown
    to the user, and when a plan is declined. It is given no turn for these: they are
    read at its next. A plan asking for more is its budget's escalation reaching it.
  - The author's, open to the human:
    - The Desk adds only once the plan has used its budget up and its owner has not
      settled that, not before.
    - "What the user approved" is read as the plan's budget when the Desk adds, with
      what the user has added since approving.
    - "Never past the repository's limit" is read as no more tokens than the repository
      has left in its period, though the limit is weighted and a plan's budget is not.
    - The Desk must add more than the plan is over by, so that its one addition is not
      spent leaving the plan stopped.
    - The server resumes the stopped tasks after the Desk's addition. After the user's
      own `salon plan budget` it still does not.
    - The name `add_plan_budget`.
  - Known and left:
    - The limit is checked when the Desk asks, not when the server adds, and not at
      all where the repository's configuration could not be read.
    - The server adds though the user has raised the budget since the Desk asked.
    - The Desk has no turn on an addition the server refused: the escalation goes to
      the user without the reason.
    - A task the server could not resume is only logged by the server: the Desk is
      not told, and the user resumes it. Where the stopped tasks cannot be read after
      the addition, none is resumed and nothing is logged.
    - A server that stops between adding and recording it refuses the addition as
      made already when it starts again, and the tasks are then not resumed.
    - What had happened to a plan before the Desk was first told of plans is not said.
    - The page shows none of this (E6, G1).
    - No test goes through a real process.
- [ ] **E6. What reaches the user is shown where it began**, with what each agent above
  said, and offers the user's moves there.

G, the page and the commands:

- [ ] **G1. `WorldView` has a plan**: a node under its Desk, with its owner, whose
  children are its steps, each with its state. A task is beneath the first step it
  covers and linked from the others. A pending step carries what it depends on. A plan
  that came from a planning step is beneath that step. The list draws it; the plane
  follows `plane_stable_layout_plan.md`.
- [ ] **G2. The plan's node offers its moves**: approve the plan, decide a landing,
  approve a change, decline. `salon` has a command for each.
- [ ] **G3. The owner may be talked to** from the plan's node, and its note is shown
  read-only there.
- [ ] **G4. A mock scene** shows a plan part-way: steps ticked, running, pending, a
  landing waiting and an escalation on its way up.
- [ ] **G5. The repository's instructions and the design say all this** as built.
- [ ] **G6. (human, spends tokens)** A real plan of several steps with two landings is
  approved once and runs to its last landing, a second plan waiting on its first.
8. Answered 2026-11-30: see Decided.

## The first trial, 2026-11-30

"Are we ready to try salon under this new model?" (the human, 2026-11-30). `SAL-PL-1`,
four steps and a gate, written by hand: an approved plan as a node of the world. It is
not G6, which asks for two landings and a second plan.

What happened: approved at 12:50 UTC, at its gate at 13:13, with 708,679 tokens of
4,000,000 used. Step a merged; b and c ran together and merged; the build then failed
on the plan's branch, each having defined a `RepositoryPlan`; the owner dispatched one
mend, which merged in two minutes; d ran; the landing's checks passed.

It landed at 15:43 UTC, 2 hours 53 minutes after approval, at `2b5626e`. In all:
five tasks' worth of steps in 23 minutes, then the user's send-back and one mend, a
landing check that failed and one more mend, and a second landing check that passed.
1,219,807 tokens: 1,061,294 by seven tasks, 158,513 by the owner. The user approved the
plan, sent the landing back once and had it approved; nothing else waited on a person.

What worked, each for the first time through real processes:

- Steps started by themselves in the order of the plan, two side by side.
- The owner briefed each step, and dispatched each of three mends within 20 seconds
  of being told, none of them needing the Desk or the user.
- A landing sent back: the note reached the owner, one mend was made, and the gate
  was shown again.
- A landing's check that failed: the gate was not shown, the owner was told what the
  check printed, and its mend found a fault in salon no test had shown, one task
  removing the shared folder of working copies as another made one under it.
- The summary, written and committed with the last landing.
- The mend's reviewer ruled out the plan's own work as the cause of the timeouts, by
  reading the feed's code. The Desk, before approval, had named the test that the
  first landing check did not run.

What did not:

- Two of the three mends were for faults of the trial's own making: the briefs that
  had two steps define one type, and a landing check that ran every test project at
  once. Of the plan's tokens, 41% went to its three mends.
- The escalation that went up after it was mended is in the summary as having gone
  "as far as the user", with the tool's instructions to the owner as its text.
- An agent's `test` call is cut off at ten minutes, less than one run of the Host
  tests on a loaded machine, so no agent could confirm the mend of the timeouts.
- The machine ran short of memory with the server, one task and a landing check.

What it showed, and what was done:

- An escalation went up while its mend was merged and the checks of that merge were
  still running. The owner's next turn ended with it standing, and that counted as
  unanswered. The Desk was given a turn for a fault already mended. Mended 2026-12-01:
  a check that failed before a mend was merged stays with the owner for an hour after
  that merge. The checks run again on the merge end it, or fail under another key,
  which is told to the owner afresh. A verifier refused the first mending, which held
  it only while the mend's own task ran and so missed a landing's checks, and held it
  without end while the server owed checks it could not run. Its second reading found
  the code to hold and one sentence of the instructions untrue, reworded since: the
  owner's own `pass_up` still goes up at once.
- `salon plan show` named no task under way. Mended 2026-12-01: it names each.
- The owner said "I couldn't see the build errors, so the mend's brief is a guess".
  Mended 2026-12-01: it is told the last 1,500 characters the check printed.
- The landing ran the build and the first tier only, and step b's tests are process
  tier, so they had never run. They were run by hand on the plan's branch and passed.
  `salon.json` now names `process` as a landing check, with the leave the human gave
  for that edit.
- "The territory seems like something that should be embedded in the plan" (the
  human): see P2.
- The first landing with the process tier failed, 2 of 1,034 tests, both waiting a
  minute for a Desk to be woken. The check ran every test project at once and each
  took three to ten times as long as it does alone: 20 to 27 minutes. The owner
  dispatched a mend in 14 seconds, told what the check printed, and named both causes
  it could see, the plan's own change to the feed and a loaded machine. Changed
  2026-12-01: the check runs one test project at a time, `-m:1`. Whether the plan's
  change is also at fault is the mend's to find.
- A plan's budget counts tokens in that were not read from the cache, and tokens out,
  with no weight for the model. `SAL-PL-1` used 988,540 so counted, 1,289,000 with
  the weights of `salon.json`, and read 6.2 million more from the cache, which no
  budget or limit counts.

Known and left:

- The owner cannot read its plan's branch: "I couldn't read the merged `PlanView` from
  the plan's branch". Its briefs for b and c each told the task to define a
  `RepositoryPlan`, which is what then clashed.
- "The Desk does not yet have a way to do this itself" (the human, 2026-11-30): it
  cannot write a plan, check one or put one to the user. It said so when asked.
- The Desk's turn read about 370,000 tokens each time, against 709,000 for the whole
  plan, and those are not counted in the plan's budget.
- The Desk named the plan's shape as the cause and could not see the briefs.
- Where the checks are never run again after a mend is merged, the failing check
  goes up an hour after the merge and not before.
- The hour is fixed, and a landing's checks that take longer than it would see the
  escalation go up while they run.
- What a failing check printed is given to the owner as it was printed.
- Where a landing's check fails, a mend is merged and the mend's own checks then fail,
  the landing's are not run again: its escalation goes up after the hour beside the
  new one, though both are one fault.
- `salon plan show` reads the plan's log alone: a task whose start was cut off, or one
  approved and not yet merged, is named as under way.
- `docs/salon/catalogue.json` is left changed and uncommitted by a plan's tasks until
  the landing.
- "We should note two pieces of missing data in our chat window - no context size,
  and no duration during thinking." (the human, 2026-12-01). The conversation in the
  bar's panel shows neither how full the agent's context is nor how long a turn under
  way has run. Not built.
- Steps that run side by side and share a type: one line is to say it defines it and
  the other that it uses it. The Desk's lesson, for the next plan written.

## The second trial, 2026-12-01

"When salon completes, see if you can move it on to the next tasks" (the human,
2026-12-01). `SAL-PL-2`, six steps and two gates, written by hand: a plan on the page
may be acted on. It is G2, G3 and E6, with the owner's sight of its branch and the chat
window's two figures. Its budget was set low on purpose: "Perhaps setting to a slightly
starved budget will allow us to test our top-up mechanism?" (the human, 2026-12-01).

What happened: approved at 15:45 UTC, landed at its last gate at 00:43, at `d29c0ad`.
Six tasks, `SAL-TK-93` to `98`, each passed its review at its first attempt and merged.
No mend, no check failed on the branch, no landing sent back. Both landings passed the
build, the first tier and the process tier. 2,248,574 tokens of 2,500,000: 1,919,603 by
the tasks, 328,971 by the owner. 46 files under `src` and `tests`, 2,861 lines added.
The user approved the plan and both landings; the budget stopped it twice.

What worked:

- Two gates in one plan, the steps after the first starting once it landed.
- The line of each step saying which defines a shared type and which uses it. The
  fault of the first trial did not come back.
- The owner read its plan's branch from step a on.
- The budget's second stop, at 2,121,794 of 2,000,000: the owner passed it up, the Desk
  added 500,000, and the server resumed the task. No person was asked.
- The owner and the Desk each gave a figure and the exact command for it.

What did not:

- The budget's first stop, at 1,371,628 of 1,000,000. The Desk may add a quarter,
  250,000, and must add more than the plan is over, 371,628. It could add nothing and
  passed to the user. 1,000,000 was added by hand.
- The plan ended with 2,500,000, over the 2,000,000 the human gave as the limit ("we
  can extend it up to 2 million at the limit", 2026-12-01). The Desk's rule knows of no
  such limit.
- The summary's Friction says only that the budget was added to, not that a top-up
  failed or why.

What it showed:

- A task stops only before its next agent step, so a plan goes over by as much as one
  agent step uses, about 300,000 here. The Desk's top-up works only where that is under
  its part of the budget: 37% over at 1,000,000, 6% over at 2,000,000.
- A landing's checks under way are shown nowhere. Gate d's took 13 minutes and gate
  h's 37, and in that time the log, `salon plan show` and the page say nothing: "What's
  happening now? Seems idle" (the human, 2026-12-01).
- The process tier at a landing grows with every plan: 37 minutes at gate h.
- `salon plan show` printed nothing at four looks while the plan was busy. Not seen
  again in three tries by hand, and not run down.
- The owner's estimates of what the rest would cost ran low.
- "Really we need the whole 'show plan as child of desk, tasks of plan as child of that
  child' thing to visualize the state properly in our web UI" (the human, 2026-12-01).
  `SAL-PL-1` built it; the server then running was a build from before it. Both plans'
  page work is in `d29c0adad95b`, installed 2026-12-01.

Known and left:

- Handover between attempts: "We might also want to consider if handover would be
  necessary for task steps which go through many stages (e.g. an implementer that does
  6 iterations or something)" (the human, 2026-12-01). Not tried: no task went past its
  first attempt.
- Steps b to g were read by salon's reviewers and passed the landings' checks. No
  verifier outside salon has read them, and the page has not been looked at by hand.
- Where a mend is put on the page is not checked: the plan had none.
- A sign that a landing's checks are under way: not built.
- A stop that leaves room for the step to come, or a top-up measured against what the
  plan is over: not decided.
- The Desk's turns are still outside a plan's budget, and the budget still has no
  weight for the model.
