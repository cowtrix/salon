<p align="center">
  <img src="docs/images/salon_art.png" width="320" alt="A woman reads beside a man reclining in an armchair, both holding books.">
</p>

# salon

> *Flexible thought, unbreakable rules.*

Salon is an open source agent orchestrator for software development. You can
extend and customize how Salon works.

Coding agents are good at carrying out well-defined tasks. When several
agents work on the same project, the bottleneck shifts to defining the goal,
coordinating parallel work and verifying the result.

Salon lets you work out the goal with an agent, agree on a plan and review
the results from a local web page. Agents can design the workflow. Salon
enforces it in code.

Today, Salon works with Git. You can [run a task](docs/salon/manual/getting-started.md)
with Claude Code or Codex. The Desk, plan owners and Specialists use Claude Code
for conversations.

![The Plane shows three running tasks and three linked plans around the Billing, Exports and Reports Specialists. The Desk lists Exports under Waiting on you.](docs/images/plane.png)

## Define the goal

Discuss what you want to do with the **Desk**. It reads your repository
and proposes work for you to approve. For larger changes, a planning agent
works out the steps with you. As work progresses, you can review and approve
changes to the plan.

![The Desk recommends resuming the export from its saved position and offers starting again as an alternative.](docs/images/goal.png)

*The Desk recommends using the saved position so the customer can keep
the rows already exported.*

## Coordinate parallel work

Once you approve a plan, you can leave Salon to run it. Salon starts
independent tasks in parallel, gives each its own branch and combines the
results as the work finishes. When one task depends on another, Salon waits
for the change it needs and picks up the work without another prompt from you.

![The export plan has two parallel paths that meet at the first landing. The panel shows the running check and the plan's budget.](docs/images/plan.png)

*One agent works on resuming the export while another adds a progress display.
You can try both changes together at the first landing.*

## Verify the result

Salon runs your repository's checks. An independent reviewer assesses
the changes against the original task. You can have Salon send failed work
back to the author or stop for your judgement. At each approval gate, you
can inspect the changes, check results and review findings before deciding
what to merge.

![A failed review with 88 passing tests. The orange arrow leads back to implementation.](docs/images/review.png)

*All 88 tests passed. The reviewer found that resuming the export writes
the last row twice. Salon sent the change back to the author.*

## Models and source control

Salon aims to be a lightweight, extensible kernel for agent workflows,
independent of your choice of model or source control system.

| Provider support | Claude Code | Codex | Gemini CLI | OpenCode | Copilot CLI |
|---|:---:|:---:|:---:|:---:|:---:|
| Workflow steps | ✅ | ✅ | ❌ | ❌ | ❌ |
| Conversations with the Desk, plan owners and Specialists | ✅ | ❌ | ❌ | ❌ | ❌ |

| Source control | Git | Mercurial | Subversion | Perforce | Jujutsu |
|---|:---:|:---:|:---:|:---:|:---:|
| Supported | ✅ | ❌ | ❌ | ❌ | ❌ |

## Use your own repository

Follow the [getting started guide](docs/salon/manual/getting-started.md) to
configure a Git repository, ask an agent to add a test and review the change
before you merge it.

## Roadmap

🛠️ Under way · 🎯 Next · 💭 Under consideration

| Area | State | Goal |
|---|:---:|---|
| Running work | 🛠️ | Reuse checks when their inputs are unchanged. Reduce how often agents reread files. |
| Planning | 🛠️ | Let tasks, proposals and plan steps depend on one another. Archive finished plans automatically. |
| Planning | 🎯 | Show the evidence at each decision. Check completed plans against their original goals. |
| Planning | 💭 | Ask for a decision only when it could change the outcome. |
| Desk | 🎯 | Compare revisions and collect pending decisions in one list. |
| Interface | 💭 | Show how roadmap goals depend on one another. |
| Integrations | 🛠️ | Run a whole plan with a provider other than Claude Code. |
| Integrations | 🎯 | Bring Codex and Claude Code to parity across workflow steps. |
| Integrations | 💭 | Add a third provider and support repository plugins. |
| Quality | 🛠️ | Compare real task runs across builds to see whether changes helped. |

The [full roadmap](docs/salon/roadmap.md) gives the criteria for each goal.

## Further reading

- [How Salon divides the work between agents, code and you](docs/salon/design.md)
- [Built-in workflows](docs/salon/manual/workflows.md) and [command-line use](docs/salon/manual/commands.md)
- [Documentation index](docs/salon/README.md) and [build and test instructions](AGENTS.md#build-and-test)

[Apache License 2.0](LICENSE)
