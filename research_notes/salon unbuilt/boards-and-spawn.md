# Boards, swarms and spawn rights

Proposals that are not built. No plan owes them (choice 150 of SAL-TK-548, 2026-12-18). Checked
against `src/` on 2026-12-18: there is no board, no `post`, `read` or `claim` tool, and no `spawn`
tool or grant. Some scenes of the made-up world (`Salon.Mock`) draw boards as a proposal.

## Boards

A board is a scoped, append-only message space that a set of agents can read and post to. It would
be the one place agents talk to each other directly: notes, questions, warnings, half-formed
findings. It reverses the first spec's "files are the only channel". Isolation is kept by
controlling **who is on which board**.

| Board | Lifetime | Members | Use |
|---|---|---|---|
| Swarm | One parallel group inside a task | The steps in that group | Splitting work, agreeing interfaces |
| Task | One task | Steps the workflow names | Hand-over between steps, questions to the person |
| Project | Long-lived | Any step granted it | Flaky tests, traps, "do not touch X until Y lands" |

Membership is workflow data: each step lists the boards it can read and post to. Each member is
told the board exists, who is on it and what it is for.

- **Tools.** `post`, `read`, `ask`, `claim`, served by salon over MCP. A provider without tools
  gets a digest in its prompt and posts through its structured result.
- **Delivery.** Agents do not poll reliably, so the driver pushes: a digest at step start, and
  unread messages at turn boundaries where the adapter can inject mid-session (a capability flag
  to add). `ask` blocks until someone answers or a timeout passes. (The `ask` tool salon has today
  is a different thing: it asks the person.)
- Every message is an event in the task log. The page shows each board as a channel, and the
  person reads and posts like a member.

Most messages are free text. A few kinds are structured, because the driver acts on them:

- **Claim.** "I am taking these paths." The driver checks claims against each other, refuses a
  conflicting one, and uses accepted claims as the step's write scope.
- **Interface notice.** A signature or schema another member depends on. Changing it notifies the
  members who acknowledged it.
- **Blocker or question for the person.** Lands where the person sees what waits.
- **Driver facts.** Step finished, checks failed, branch merged at a commit. These are the only
  messages that count as true.

### Rules

- **A verifier shares no board with the author of what it judges until its verdict is filed.** The
  same for a spec-derived tester and the implementer. Several reviewers of one change stay apart
  until each has filed.
- **Board messages are not evidence and carry no authority.** A message cannot change a scope,
  the configuration or the criteria. Verifiers judge from the diff, the plan and the driver's
  check results.
- Board content is untrusted input, labelled with the step and model that wrote it.
- Message size and messages per step are capped; every reader pays for every message.
- The project board stays small: entries carry a date and author, expire unless renewed, and
  durable knowledge moves to a plan or the documentation. What never expires is named when the
  expiry rule is written (Beads and Gas Town learnt this late; see
  `research_notes/Multi agent coding orchestrator lessons/gastown_and_beads.md`).

### Storage

`docs/salon/boards/project.jsonl` for the project board, and `tasks/<task-id>/boards/<name>.jsonl`
for task and swarm boards, ignored by git with the task folder. The task summary records per board
the members, message count, refused claims and questions put to the person.

### Open points

- **Is the project board committed?** Committing shares knowledge across machines but puts free
  agent text in git. Proposed: ignored, and promote into plans or docs for permanence.
- **Mid-session delivery** depends on each provider's headless mode, and needs checking.

## Swarms

A swarm is a group of steps a workflow runs in parallel, each in its own worktree, sharing a swarm
board. **Decided 2026-11-28 that swarms are not built.** After a task ran two authors one after
the other (SAL-TK-22), the person said: "I think there is perhaps some merit to trying to keep
tasks linear, and so parallel work is represented by multiple tasks." Work that goes side by side
is several tasks, each with its worktree, branch and gate, ordered by dependencies between tasks:
"our dependency system is required here I think (e.g. after TK task, after PLa plan step)".
`plans/done/SAL-PL-5-ideation-and-suggestions.md` holds it.

The proposal as it stood: disjoint write scopes enforced by claims; the driver or one integrator
step merges results in order; verification after integration by a step outside the swarm; agents
sharing a worktree each commit only their own scope's paths. It suits exploring, research and
review from several angles, and suits badly several agents writing one coupled change. Two
cooperating coding agents reached about half the success of one alone, so a swarm would have to be
justified each time and logged well enough to tell whether it paid off.

## Spawn rights

**Decided 2026-11-24:** spawning sub-agents is a right of a step, granted to some steps only. A
step without it is a leaf. Rights exist today (`Rights.cs`, `web-read` first), and `spawn` is not
one of them.

### The grant

A workflow entry's grant states: **what** may be spawned (role kinds from the step library); **how
many** at once and in total; **how deep** (normally children are leaves); **budget**, drawn from
the parent's; and whether the parent may open a board for its children. The designer gives a
reason for each grant. The validator caps depth, and `salon.json` sets project-wide counts.

### How a spawn happens

The agent calls `spawn` with the role, description and paths for the child. The driver treats the
request as a workflow fragment, runs it through the validator and the grant, and returns a refusal
with its reason. An accepted child is a normal step with its own worktree and log entries, shown
under its parent.

### Rules

- **No spawn without a grant, and a grant never widens.** A child's write scope, read scope,
  budget and depth come out of the parent's.
- **Lineage is inherited.** A child counts as its parent for every isolation rule, so spawning
  cannot get a verifier onto the author's side.
- The parent stays responsible: its result is what the workflow consumes, and verification of it
  covers the children's work. A parent-opened board holds the parent and its children only.
- Spawns and refusals are recorded in the task summary.

### Proposals from what others got wrong (the author's, open to the person)

Sources: `roo_code.md` and `openhands.md` under
`research_notes/Multi agent coding orchestrator lessons/`.

- A child's spending is charged to its parent **as it is reported**, not when the child ends.
  Salon cannot do this yet: the Claude Code adapter reports a step's usage once, at its end.
- A spawn's result is the driver's account (commit, paths changed, scope violations, checks) with
  the child's words beside it, marked as its own.
- No tool lets a step change its own rights while it runs.
- State it as an invariant that rights are read once, from files no agent writes. Salon already
  fixes `workflow.json` at task start and protects `salon.json`.
- Each child has a worktree of its own.

### Provider sub-agents

Harnesses can start sub-agents themselves, with no grant, log or budget. **Built:** salon starts
Claude Code with no native tools (`--tools ""`) and Codex with `agents.enabled` false, so
spawning, when built, goes through salon's tool. Still proposed: a capability flag from an adapter
that cannot switch them off, so the validator can refuse it where a leaf is required.
