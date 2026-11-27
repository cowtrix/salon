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

## Open

- Who may give a scope work: the human alone, or also the Desk above it.
- Where a scope's definition and its document live.
- Whether the Desks above a task's own are told of it.
- How nested scopes are drawn.
