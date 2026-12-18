# Persistent Specialists for repository migration

Give a repository Desk persistent Specialists that can follow changes and
commission work within delegated authority. Prove the design with Nova's
observed-state documentation. On 16 December 2026 the person asked:
"Let's turn the scopes plan into an actionable Salon plan, with the project-nova migration as our first use case."

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.Tools.Mcp/**, src/Salon.UI/**, src/Salon.Mock/**, src/Salon.Eval/**, src/Salon.SourceControl.Abstractions/**, src/Salon.SourceControl.Git/**, src/Salon.SourceControl.Simulated/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/design.md

## Why

The human, 2026-11-27: "Repositories can be very large and contain many different systems.
We want to be able to create intermediary specialist agents who can hold context around a
single system and orchestrate that type of work. For instance, in game development we might
have a persistent agent who's purpose is to consider netcode, and another to consider the
graphics, and another for control systems."

## Decided

- **A Specialist dispatches within its territory.** Asked whether it should dispatch or only
  advise the Desk, the human, 2026-11-27: "It should dispatch within its territory."
- **Dispatch is independent.** The person, 2026-12-16: "We're already configuring
  its autonomy through its territory, permitted workflows and budget. Landing
  should still require human approval." No separate autonomy setting or approval
  to start each authorised task. Only a person can approve landing (SAL-CN-10).
- **Delegation can only narrow authority.** The person, 2026-12-16: "a Desk cannot
  grant wider powers to a specialist than it itself holds." This holds at every
  level, including the tasks a Specialist starts. Check territory, workflows,
  rights and available budget when granting authority and again at dispatch.
  A broad workflow cannot enlarge a narrow grant or the reverse.
- **One recursive thing, not two kinds.** The human, 2026-11-27: "I like the idea of sort
  of abstracting what is currently the idea of the repo (a circle with a desk at its center,
  sprouting of tasks it is responsible) into a more recursive and flexible hierarchy where
  it's just kind of a persistent scope (a repo DESK, therefore, is just a Specialist for the
  whole repo directory path?)"
- **The repository is a special scope.** The human, 2026-11-27: "Yes the repo is definitely
  a special type of scope for sure."
- **A Desk may give work to the scopes under it, out of a shared budget.** Asked who may
  give a scope work, the human, 2026-11-27: "I think its possible that, in general, agents
  dispatching could be fine if we just have a shared token budget - i.e. an agent can only
  allocate a portion of its own budget to the subagent, not conjure token budget from thin
  air."

- **A territory is also what a Desk gives a task to write in.** 2026-11-28, in
  `done/desk_workflows_plan.md`: a Desk that assembles a workflow picks each step's write scope
  from named territories within its own, and writes no patterns itself. The human: "refer
  to existing patterns around scope (i.e. the idea that the desk is itself a kind of scoped
  persistent agent)".

- **A Specialist is a planning agent.** The human, 2026-11-28, in
  `done/planning_step_plan.md`: "We might consider that a Specialist is a type of planning agent
  which is capable, like the Desk, of proposing work and is stickier than the single
  planning session."

- **A plan has an owner, which is a scope with a branch and a lifetime.** The human,
  2026-11-30, in `done/plan_execution_plan.md`: "we sort of need a persistent agent per-plan,
  to coordinate (a specialist who owns that branch?)" That plan also answers "Whether the
  Desks above a task's own are told of it" for escalations: each is given a turn on the
  way up.

- **The person decides when to archive a Specialist.** The person, 2026-12-16:
  "The distinction on lifetime can be left to the user." Completing an objective
  leaves the Specialist available for messages and matching events. There is no
  lifetime setting. Block Archive while the Specialist has running work. Show
  what is running. Otherwise, ask for confirmation in a modal naming the Specialist.
  Cancelling changes nothing. Check again on confirmation in case work has begun.
  An archived Specialist receives no new turns and dispatches no work.

- **Pending work belongs in the project's plans.** The person, 2026-12-16:
  "The specialist should otherwise store pending work in the planning documentation,
  which is agent-agnostic." Keep the next steps, open questions and supporting
  evidence there as work proceeds. Anyone should be able to continue from the
  documents without the Specialist's conversation. Archive requires no handover
  to the Desk.

- **Specialists have recurring spending limits.** The person, 2026-12-16:
  "A Specialist's limit should be a cap on its spending, not a reservation of
  that portion of the repository's budget." Its period starts and ends with
  the repository's (SAL-CN-4). Count its turns and the tasks it dispatches
  against both limits. Count each expense once in each total. Other work can
  use all remaining repository capacity, even if the Specialist has spent nothing.

- **Listener management is shared.** The person, 2026-12-16: "Specialists should
  be able to manage their own listeners within their granted scope, with the Desk
  and the user able to inspect and modify them as well. Intrinsic listeners
  shouldn't be removable." All three can inspect listeners and add, change or
  remove custom listeners. No one can remove an intrinsic listener. Editing a
  listener cannot widen the Specialist's authority.

- **Listener adjustments are local by default.** The person, 2026-12-16:
  "I think machine-local adjustments make sense, with the ability to promote
  those changes to the committed definition through the usual approval gate."
  Within scope, edits take effect immediately on this machine. Promotion
  proposes a change to the shared defaults. Only approval lands that change.
  Declining leaves the local adjustment in place.

- **Batch Salon events and committed Git changes.** The person, 2026-12-16:
  "I think Salon events and committed Git changes are sufficient for now. Let's
  batch matching events into a single turn as suggested, and leave scheduled
  triggers for later." Include commits made outside Salon. Uncommitted edits
  do not trigger turns. Give each Specialist one turn for all matching events
  pending when its turn begins.

- **The Desk can draft a Specialist independently.** The person, 2026-12-16:
  "I think the Desk should be able to draft a Specialist definition independently,
  but given that it's committed to the repository it should go through the usual
  approval gate to land. Activation should remain a separate decision."
  The Desk needs no permission to prepare the draft. A person reviews the change
  at the usual approval gate. Landing makes the definition available and leaves
  the new Specialist inactive.

- **Definitions travel in Git. Activation is local.** The person, 2026-12-16:
  "I think Specialist definitions should travel with the repository, but
  activation should be explicit and machine-local." Adding a repository or
  discovering a definition shows the Specialist inactive. Until the person
  activates it on this machine, it takes no turns, dispatches no tasks and
  incurs no spend. The first release serves one person working in one checkout.

- **Changes to an active Specialist take effect in two ways.** The person,
  2026-12-16: "I think expanded authority, increased spending limits and changes
  to the objective should require local confirmation. Narrowing scope should
  take effect immediately, as suggested." Apply restrictions and lower caps as
  soon as the definition changes. Keep spending already counted for the period.
  Apply any expansion or new objective only when the person confirms it on this
  machine. Approval to land the definition does not count as local confirmation.
  For a mixed change, apply the restrictions while confirmation is pending.
  Declining the expansion cannot restore a withdrawn permission.

- **Each Specialist keeps its own local notes using the Desk's mechanism.**
  The person, 2026-12-16: "Anything worth preserving across checkouts should
  make its way into the project's documentation through the usual approval
  process." A Specialist can update its notes between turns. To share a finding,
  it commissions a documentation change within its authority or asks the Desk.
  There is no separate Specialist memory document in Git.

- **Passing a question up is a successful outcome.** The person, 2026-12-16:
  "I think we just need to make sure our specialist isn't primed as overconfident
  when fixing escalation as opposed to carrying them upwards." For work the
  Specialist commissions, hear the plan owner first where there is one, then
  the Specialist, the repository Desk and the person. Keep human approval gates.
  Guide judgement in the Specialist's standing instructions. The person should
  not have to catch a speculative intervention to keep the work on course.

- **Design for recursion and start with one level.** The person, 2026-12-16:
  "I think we should design for recursion from the outset, but defer nested
  Specialists until we've had a chance to see how things go with Specialists
  directly under the Desk." Model each Specialist with a parent. Use that
  relationship for delegated authority, spending limits and escalation.
  In the first release only the repository Desk may be a Specialist's parent.
  This restriction concerns agents. Named territories can still be nested.

- **Sibling Specialists may have overlapping write territories.** The person,
  2026-12-16: "We should rely on the existing task and plan mechanisms to handle
  conflicts, rather than introducing another layer of coordination at the
  Specialist level." Each Specialist still needs its own grant. Overlap alone
  neither blocks dispatch nor gives either Specialist priority.

- **One allocator per clone, through the main checkout.** The person, 2026-12-16:
  "As long as there is a singleton for minting, that is workable." Route every
  request through the main checkout's catalogue (SAL-CN-1), whichever branch
  is checked out there. All processes and linked worktrees share the catalogue
  lock and the counter in the clone's Git directory. Pass the issued address to
  the work and keep it across retries.

- **The workflow determines which addresses may be requested.** The person,
  2026-12-16: "We're already controlling which workflows a Specialist can
  dispatch, so there's no need to introduce another layer of permissions."
  A docs task can request a CN address for a new concept and a planning task
  a PL address for a new plan. The driver records each issued address against
  the task. An address grants no extra write access.

## The Nova trial

The person, 2026-12-16: "We may consider things like a Specialist having custom trigger listeners that give it a turn when certain things happen in the repo."

The [Nova trial](../../../research_notes/project-nova-adoption.md) gives us a concrete
test. NOV-TK-1 landed NOV-CN-1, Observed state. Which claims in the old fog-of-war
notes does that settle? Which still need a decision? Who remembers the answer when
the next document changes?

The Desk sets priorities across the repository. A migration Specialist keeps that
question alive across tasks and plans. A plan owner (SAL-CN-12) ends with its plan.
A migration may outlive several plans and need no approved plan to begin.

The design below applies the decisions above to one checkout.

## What is there already

- Named scopes in `salon.json` give paths to assembled workflows. They do not create
  conversations. Nova has code scopes but no named documentation scope yet.
- `ConversationHost.RunTurnAsync` accepts a reason for an automatic turn. The server
  already gives owners turns for plan events (SAL-CN-12) and the Desk turns for
  escalations (SAL-CN-3). See `OwnerNews`, `PlanRunner` and `DeskRoom`. The Desk
  also keeps local notes. Reuse these mechanisms where their rules fit.
- The repository limit (SAL-CN-4) and plan budget (SAL-CN-13) cover different
  things. Neither currently sets a Specialist's limit.
- A plan's territory replaces a writing step's scope (`Step.WithinTerritory`).
  Passing a Specialist's territory there could widen a narrow workflow. Check
  each changed path against both grants, including on retry and merge.
- The catalogue gives addresses. A task cannot yet request a concept address
  (SAL-CN-1). Continuing work on NOV-CN-1 needs no new address.
- `Catalogue.Mint` serialises allocation in the main checkout and keeps a
  high-water mark in the clone's Git directory. The checkout can be on an
  ordinary feature branch. Issuing an address can succeed even when committing
  the catalogue does not. Independent clones can still issue the same number.

## The author's choices

### 1. What does the person delegate?

Start with one Specialist directly under the Desk. Give it a stable name, a goal,
a list of source documents, a named write territory for tasks, permitted workflows
and a way to judge progress. Keep these distinct from the paths it listens to. Two agents
may need to hear about the same file without either gaining permission to edit it.

The proposed [project board](../../../research_notes/salon%20unbuilt/boards-and-spawn.md#boards)
could let Specialists with overlapping work compare intentions. For example,
Migration could tell Networking which fog-of-war concepts it is documenting.
Participation would be voluntary for members. A post grants no authority or
exclusive claim. Task and plan mechanisms still handle conflicts. The trial
does not depend on boards being built.

For Nova, cover the claims about observed state in `docs/plan/fog-of-war-networking.md`
and `docs/plan/observation-driven-channels.md`. Read relevant code and tests under
the repository's normal rules. Allow docs tasks to change only the concepts folder,
the Salon index and the designated migration plan. Keep the sources intact.
Record which claims are covered,
deferred with a reason, disputed or still to do. A person settles disputed intent.

When all claims are covered or deferred, report the gaps to the Desk. A later
change to a watched source can still earn a turn until the person archives the
Specialist.

### 2. How far may it act on its own?

For Nova, the Specialist can select, brief and start a docs task, then follow its
outcome. It cannot start an implementation task or approve the docs task's
landing. If a conversion needs wider authority, take the question to the Desk.
The Desk can only settle it within its own authority.

Suggested guidance for the Specialist when work stops (SAL-CN-3):

> What decision is needed? If an agreed decision already answers the question
> and you have authority to act, cite the evidence and act on it. If the
> evidence conflicts or someone needs to decide what the project should do,
> pass the question up. Say what you know, what remains uncertain and who needs
> to decide. You can recommend an answer without acting on it. There is no need
> to try a fix first.

Test that judgement with two Nova cases. A documented test can settle how
remembered readings behave today. It cannot settle whether Nova should adopt
the proposed retention watermark. In the second case, look for a clear question
to the Desk before any implementation is commissioned. Evaluate the decision
and its evidence, not whether the Specialist solved the issue itself.

For a new concept, the Specialist requests a CN address when dispatching the
docs workflow. Salon checks the workflow and territory before allocation and
gives the writer the address. An edit to NOV-CN-1 uses its existing address.
The Specialist never edits the catalogue.

### 3. What earns a turn?

Offer filters for the assignment, paths and origin. Show intrinsic listeners,
shared defaults and local adjustments. Show who last changed each custom
listener and what promotion would change. Check edits against the current scope.
Show the matching rule and evidence beside each automatic turn. A listener grants
no additional rights. Start with data in the assignment. Running arbitrary listener
code, timers and watching uncommitted edits can wait.

| Event | Proposed effect in Nova |
| --- | --- |
| Assignment activated or person sends a message | Give a turn with the current brief and outstanding work. |
| Its task starts | Record the task address. No turn needed. |
| Its task lands, is declined or needs help | Give one turn with the outcome or question. A gate awaiting human approval alone needs no turn. |
| Someone else lands a change to a watched source | Collect the changed paths and revision for reconsideration. |
| Its own task updates the index and concept | Use the task outcome alone, even if paths also match. |
| Unrelated commit, feed refresh or unchanged state | No turn. |

To detect changes made outside Salon, compare the repository's checked-out branch tip with the
last inspected revision while served, including after restart. Start at activation
with an explicit inventory. On a branch switch or lost baseline, ask for a fresh
baseline instead of treating the whole tree as new.

Collect matching reasons while busy or paused. Give one turn for the batch and
keep later arrivals for the next turn. Persist what was handled. After a crash,
reconcile any recorded dispatch with its task before trying again. A failed turn leaves
its reasons visible and waits for retry. A quiet Specialist cannot wake itself
by writing a note. Preview matches on Nova before enabling paid turns.

### 4. Who pays and who can stop it?

Check both limits before a turn, dispatch or further agent step. Show which
limit holds the work. Keep pending events for when spending can resume.
At the next period boundary both counts start afresh. A task's own budget
does not renew with them.

For a repository without a limit, use the same eight-hour default as the
Usage page (`LimitConfig.DefaultHours`), counted from local midnight.
A pause stops new turns and dispatch. Already running tasks keep their own controls.

### 5. Where does continuity live?

Commit the name, goal, territory, permitted workflows, default listeners and spending cap
with the repository. Keep progress by source and revision with the remaining
work in the project's plans. Keep activation, listener adjustments, notes, conversations, provider sessions,
pending events, dispatches, spending and task links on the machine.

Show the definition and cap before the person chooses Activate. A lost provider
session can recover from the shared documents and local records. Show the goal,
progress, last reason, spend and outstanding question beside the conversation.
Offer Pause, Resume, Rescan and Archive. Send the
Desk exceptions and completion, with the person as final authority (SAL-CN-3).

For the trial, count a live Specialist turn and tasks running under SAL-CN-5.
A task waiting for a person's decision at a gate keeps its own gate. Pending
steps in a plan do not block Archive.

### Delivery boundaries

Use the existing server, command runner, source control contracts and provider
adapter. The tasks share policy, configuration and server files, so the steps
run in order. The page work waits for SAL-PL-43d so the new controls use the landed narrow layout. Each task adds behavioural checks under the corresponding
`tests/Salon.*.Tests/` project and follows AGENTS.md. Use simulated repositories
and providers wherever possible. Keep the implementation and rehearsal inside
Salon. Only the final two human steps use Nova. An approval of SAL-PL-44 grants
no write access to Nova and does not authorise a live trial by an agent.

## Open

Before wiring dispatch, check how the installed command resumes an unfinished
start from the same task id. The dispatch step must demonstrate recovery before
automatic turns can start work. Before the live trial, check the installed build
and Nova's current scopes. The trial waits for a build containing the last landing.

## Steps

- [x] [[a]] {by SAL-TK-480} **Read Specialist definitions.** In Salon.Core define the shared Specialist definition under `docs/salon/specialists/<name>.json` and resolve the parent, goal, named territory, workflows, rights, default listeners and cap against repository configuration. In Salon.Engine read committed definitions from the repository branch. Diagnose an unknown scope, duplicate identity, nested Specialist or grant beyond the Desk without breaking other definitions. Exercise valid siblings with overlapping territory and invalid definitions through loading. Update manual/server.md with the format and a Nova example.
- [x] [[b]] {after a; by SAL-TK-481; large} **Review definition changes.** In Salon.Engine, Salon.Core and Salon.Tools.Mcp let the Desk draft a definition independently through a dedicated reviewed workflow with a final human approval gate. Confine the change to one definition. Validate the proposed grant against the parent again before landing. Prevent ordinary agent edits or an unrelated task from altering definitions. Use the existing proposal and task records to show who requested the change. Test refusal, revision, approval and a stale parent grant. Landing alone starts no Specialist. Update manual/workflows.md.
- [x] [[c]] {after b; by SAL-TK-482} **Keep activation on this machine.** In Salon.Core and Salon.Engine store local activation by repository and Specialist, the locally accepted definition and a pending difference. Apply reductions immediately, including revoking invalid listeners. Keep expansions, higher caps and new objectives pending explicit local confirmation. Handle mixed changes, removal and replacement safely. Exercise a restart, two independent machine data folders, a declined expansion and a changed definition during confirmation. Update manual/server.md.
- [x] [[d]] {after c; gate} **Definitions and local authority.** The definition can travel between checkouts without spending tokens or silently increasing authority.
  - Read: account of SAL-PL-44a
  - Read: account of SAL-PL-44b
  - Read: account of SAL-PL-44c
- [x] [[e]] {after d; by SAL-TK-490} **Keep Specialist conversations.** In Salon.Engine and Salon.Core use ConversationHost and DeskNotes with separate logs, notes and stable identity per Specialist. Rebuild a lost session from the effective grant, goal, local notes and links to shared plans. Provide standing instructions in Salon.Core/Texts for documenting pending work, reporting gaps and staying available after completion. Exercise two siblings and the Desk with independent histories and a fresh provider session. Keep paid turns disconnected until both limits are checked. Update manual/server.md.
- [x] [[f]] {after e; by SAL-TK-491; large} **Enforce both spending limits.** In Salon.Core and Salon.Engine extend SpendingLimit and the task records to attribute turns and delegated tasks to their Specialist across retries. Count actual weighted usage once per applicable total. Apply the repository period, no reservation and the rules under Who pays and who can stop it. Check admission before each turn, dispatch and further agent step. Simulate an idle sibling, concurrent tasks, a lowered cap, exhaustion of either limit and renewal without resetting a task budget. Update SAL-CN-4 and manual/server.md.
- [x] [[g]] {after f; by SAL-TK-493} **Resolve local listener edits.** In Salon.Core and Salon.Engine match intrinsic and custom listeners using the event table under What earns a turn. Allow in-scope local edits by the Specialist, Desk and person. Preserve valid local changes across default updates. Show effective rules, origin and last editor. Reuse the definition workflow to promote selected edits. Verify isolation across machines, rejection of intrinsic removal and out-of-scope watches, and no duplicate match after promotion. Update manual/server.md.
- [x] [[h]] {after g; by SAL-TK-494; large} **Collect committed changes and events.** In Salon.Engine read Salon outcomes and committed revisions through the source control abstraction. Extend both adapters and their contract tests only where needed. Keep a durable per-Specialist cursor and batch of reasons. Start from the activation inventory. Cover changes made while offline, multiple commits between looks, a rename out of scope, repeated observations, own-task and path matches for the same landing, a branch switch and a missing baseline. Exclude uncommitted edits. Provide a preview and manual rescan without running a model. Update manual/server.md.
- [x] [[j]] {after h; gate} **Event preview and spending limits.** Inspect how one matching batch is formed and how local activation and spending constrain turns.
  - Read: account of SAL-PL-44e
  - Read: account of SAL-PL-44f
  - Read: account of SAL-PL-44g
  - Read: account of SAL-PL-44h
- [x] [[k]] {after j; by SAL-TK-496} **Allocate workflow addresses.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp bind requests to validated workflow capabilities. Use Catalogue.Mint in the main checkout for new concepts, retain existing task and plan allocation, record each issued address on the task and supply the address to the writer. Test concurrent requests from linked branches, recovery and retries, an existing concept edit and a refused PL request through docs before allocation. Update SAL-CN-1 and manual/workflows.md.
- [x] [[m]] {after k; by SAL-TK-498; large} **Constrain delegated task writes.** In Salon.Core and Salon.Engine define a Specialist task's effective permissions. Preserve SAL-CN-8 for ordinary plan tasks. For delegated work enforce the parent, Specialist, workflow, applicable plan and protected path constraints together. Reject empty authority before minting. Check actual changed paths through tools, review, retry and merge. Test a narrow workflow under a broad grant, the reverse, and revoked authority before landing. Update SAL-CN-2, SAL-CN-8 and manual/workflows.md.
- [x] [[n]] {after m; by SAL-TK-500; large} **Dispatch authorised tasks once.** In Salon.Engine, Salon.Cli and Salon.Tools.Mcp expose independent dispatch to Specialists. Use existing task starts and record the dispatch identity before launching. Reconcile interrupted starts against the task log. Enforce local state, both spending limits and effective grants. Require human approval of landing and deny Specialist approval tools. With stand-ins show one task after a repeated call or interrupted start, overlapping siblings following normal conflict handling, and no task for a forbidden workflow. Update manual/commands.md and manual/server.md.
- [x] [[p]] {after n; by SAL-TK-502; large} **Route escalations through Specialists.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp extend the SAL-CN-3 route for commissioned work. Preserve the plan owner first where present. Carry evidence through the Specialist to the Desk and person. Pass on unanswered matters when a turn fails or cannot run. Prevent stale intervention after a matter passes up or the person acts. Update standing texts, SAL-CN-3 and SAL-CN-12. Exercise both routes and the two Nova judgement cases under How far may it act on its own using simulated tools and evaluation cases in Salon.Eval. Verify case loading without live spend.
- [x] [[q]] {after p; by SAL-TK-503; large} **Run a turn for pending reasons.** In Salon.Host, Salon.Cli and Salon.Engine connect the event feed to the conversation runner through the server's command boundary. Serialise turns per Specialist. Give one turn for all pending reasons, retaining later arrivals. Hold paused or limited work without losing events. Reconcile a restart, expose failed turns for retry without a busy loop and prevent self-wakes from notes. Exercise activation, an answer during a turn, a declined task, a completed objective and a later external commit through the server with stand-ins. Update manual/server.md.
- [x] [[r]] {after q; gate} **Bounded autonomous dispatch.** A Specialist can pursue work through review and escalate uncertainty. The person controls landing.
  - Read: account of SAL-PL-44k
  - Read: account of SAL-PL-44m
  - Read: account of SAL-PL-44n
  - Read: account of SAL-PL-44p
  - Read: account of SAL-PL-44q
- [x] [[s]] {after r; by SAL-TK-506} **Guard pause and archive.** In Salon.Core, Salon.Engine and Salon.Host expose pause, resume, rescan, archive and the reasons a move is unavailable. Serialise archive confirmation with new work. Refuse while a turn or SAL-CN-5 task runs. Check that pause leaves running tasks alone, cancellation changes nothing, a pending human gate remains usable and archived agents cannot wake or dispatch. Update manual/server.md.
- [x] [[t]] {after s, SAL-PL-43d; by SAL-TK-511; large} **Show Specialists and their work.** In Salon.Host, Salon.UI, Salon.Mock and their tests expose direct children of the Desk on the plane and list. Use the persistent agent mark and keep conversations in the command bar under styles/layout.md. Show goal, plans, progress, local notes, task links, reasons, spend and questions. Keep drawing in Plane. Verify selection, return navigation, sibling isolation and a question passed to the Desk on narrow and wide views. Update manual/page.md and styles/layout.md.
- [x] [[u]] {after t; by SAL-TK-512; large} **Operate Specialists from the page.** In Salon.Host, Salon.UI and Salon.Mock expose definition review, separate Activate, local grant comparison, listener inspection, edit, promotion and preview, Pause, Resume, Rescan and Archive. Use a named confirmation modal for Archive and surface a racing refusal. Keep conversations in the command bar under styles/layout.md. Through page tests and mock walks exercise keyboard cancellation, local confirmation of a mixed grant, a blocked archive and a successful archive. Update manual/page.md.
- [x] [[v]] {after u; by SAL-TK-513} **Rehearse Nova migration offline.** In tests/Salon.Engine.Tests and tests/Salon.Host.Tests drive the real orchestration with simulated source control and providers using the two Nova sources as the scenario. Start inactive. Activate, batch two source edits, dispatch a permitted docs change once, wait at human approval and handle the outcome. Verify a new concept receives one CN address and an existing one keeps its address. Decline a second change and check no automatic resubmission. In manual/server.md add a section headed "Migration trial" with setup, expected evidence, recovery and stop instructions. Run the first tier and relevant process tests under AGENTS.md. Report results and untested cases.
- [x] [[w]] {after v; gate} **Specialist controls and Nova rehearsal.** The person can inspect, activate, limit and archive the Specialist before any live trial.
  - Read: account of SAL-PL-44s
  - Read: account of SAL-PL-44t
  - Read: account of SAL-PL-44u
  - Read: account of SAL-PL-44v
  - Read: `docs/salon/manual/server.md`, "Migration trial"
- [x] [[x]] {after w; human; spends} **Prepare Nova for migration.** Use an installed build containing the final landing. In project-nova confirm the working branch, configure the narrow documentation scope described under What does the person delegate and verify the docs workflow. Have the Desk draft Migration, inspect the paths, listeners and cap, then approve the definition through Nova's own gate. Verify no turn runs on landing. Record the definition revision and preview in Nova. Leave activation for the live trial.
- [ ] [[y]] {after x; human; spends} **Run Nova's first migration.** Explicitly activate Migration on one machine. Check both historical sources against NOV-CN-1 and the current tests. Require a shared migration record with evidence, open questions and next steps. Verify the Specialist asks about unresolved intent rather than commissioning gameplay changes. Inspect the actual docs diff and spend at Nova's gate. Decide the landing separately. Record the task addresses, outcome, remaining gaps and any friction in Nova. Confirm the original plans, code and Unity assets are untouched. Leave archival to the person.

## Later work

Revisit nested Specialists after the trial. Boards, scheduled triggers and
coordination across checkouts are outside this plan. Independent active clones
can duplicate work. A future parent orchestrator could coordinate them.
