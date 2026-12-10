# Scopes: a Desk for part of a repository

Not yet a plan of work. It records what has been decided and what is open; steps are
written once the open points are closed.

## Why

The human, 2026-11-27: "Repositories can be very large and contain many different systems.
We want to be able to create intermediary specialist agents who can hold context around a
single system and orchestrate that type of work. For instance, in game development we might
have a persistent agent who's purpose is to consider netcode, and another to consider the
graphics, and another for control systems."

## Decided

- **A Specialist dispatches within its territory.** Asked whether it should dispatch or only
  advise the Desk, the human, 2026-11-27: "It should dispatch within its territory."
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

## What the code shows

- A Desk is one conversation per repository: `DeskRoom` builds its settings from
  `Desk.Standing(repository, folder, workflows, writes)`, its log is in the machine's data
  folder, and its node is `<repository>/@desk` (`WorldView.DeskNodeId`).
- `ConversationHost`, the standing mark and the reporting of tasks know nothing of
  repositories: they would serve any number of conversations.
- A task's write scope comes from its workflow alone. The driver discards a write outside
  it at run time, path by path, so a second filter needs no intersection of patterns.
- `WorldView` is already a tree of nodes; `WorldSession.Listener` is the nearest node that
  may be talked to.
- A budget today is a task's alone: a number of tokens from `salon.json` (0 for none),
  raised by `salon budget`. A task over it stops after the step that crossed it. A
  conversation counts the tokens of its turns and has no limit.
- An agent's turn is given only when the person has said something
  (`ConversationHost.RunTurnAsync`).
- The repository is more than a Desk: git, the catalogue, `salon.json`, the task folders
  and the protected paths belong to it and to nothing smaller.

## Proposed shape (the author's, open to the human)

- A **scope** is a territory (path patterns), a Desk that holds a conversation, a standing
  text, a document it keeps, and what hangs from it: tasks and narrower scopes. The
  repository's Desk is the scope whose territory is everything; it comes with the
  repository and cannot be removed.
- A scope lies wholly within its parent's territory. Scopes beside one another do not
  overlap: what they share belongs to the parent. Work across two scopes is the parent's.
- A task started by a scope may write a path only if its workflow allows it **and** the
  path is in the territory. Starting one whose workflow can write nothing there is refused.
- A scope is told when a finished task that was not its own changed a path in its
  territory.
- Scopes are made and removed by the human. Their definitions are committed and protected
  from agents; their conversations stay on the machine, as the Desk's does.
- A scope's knowledge is its document, written through `docs`. The session is a copy.

## Budget

In `plans/done/budget_plan.md`, which this plan rests on. A repository with no budget does not
mind cost, and its Desks hand work down freely (the human, 2026-11-27: "if it is unlimited,
we are saying we don't care about token cost").

## Open

- Where a scope's document lives. (Its definition: answered 2026-11-28 in
  `done/desk_workflows_plan.md`, a `scopes` section of `salon.json`.)
- Whether the Desks above a task's own are told of it.
- Whether a Specialist writes a plan itself, in its own conversation, or has a `plan` task
  write it (`done/planning_step_plan.md`). A Desk writes nothing in the repository.
- How nested scopes are drawn.
