---
task: none
date: 2026-12-18
by hand: the person, splitting NOV-PL-3 through Nova's Desk
---

# A Specialist does not hear that the Desk is reshaping its plan

## Friction

**Migration cannot know that NOV-PL-3 is being split.** NOV-PL-3 is the plan of Nova's
Migration Specialist. After it was approved, the person asked Nova's Desk to split it into
smaller plans. Migration hears two things: changes to `docs/plan/**` by others, and its own
tasks' events. A Desk's conversation, and a proposal that replaces a plan under
`docs/salon/plans/`, reach neither, so Migration may go on working to the plan as it was.

The person: "What's happening now is also an interesting case - I've asked the Nova Desk to
split PL-3 into smaller tasks, but the Migration Specialist doesn't really have a way to know
that's happening. This is a use-case for the inter-agent message board we have discussed in
our design docs." (2026-12-18)

The board meant here is the **project board** of the old `design.md`, section 9 ("Boards:
shared spaces for agents"): long-lived, open to any agent granted it, for standing knowledge
such as "do not touch X until Y lands". SAL-PL-49n replaced `design.md` with a map and the
boards section was not carried into it, so the intention now stands only in git history
(`git show 2bfdc22d^:docs/salon/design.md`, section 9). Its rules still hold as intended:
a message is not evidence and carries no authority, and a verifier shares no board with the
author it judges until its verdict is filed.

Here the Desk would post "NOV-PL-3 is being split into …" to Nova's project board, and
Migration, a member, would be given it at its next activation.

Tracked by: SAL-TK-566 (`20261218-2140-plan`), which plans the project board.
