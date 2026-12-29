# salon

*Flexible thought, unbreakable rules.*

Salon is an open source agent orchestrator for software development. You can
extend and customize how Salon works. Its engine is agnostic about both
the models you use and your source control system.

Coding agents are good at carrying out well-defined tasks. When several
agents work on the same project, the bottleneck shifts to defining the goal,
coordinating parallel work and verifying the result.

Salon lets you work out the goal with an agent, agree on a plan and review
the results from a local web page. Agents can design the workflow. Salon
enforces it in code.

![The Plane shows three running tasks and three linked plans around the Billing, Exports and Reports Specialists. The Desk lists Exports under Waiting on you.](docs/images/plane.png)

*The Plane shows what's running, how the work fits together and who needs
an answer from you.*

## Define the goal

Discuss what you want to do with the **Desk**. It reads your repository
and proposes work for you to approve. For larger changes, a planning agent
works out the steps with you. As work progresses, you can review and approve
changes to the plan.

![The Desk recommends resuming the export from its saved position and offers starting again as an alternative.](docs/images/goal.png)

## Coordinate parallel work

Once you approve a plan, you can leave Salon to run it. Salon starts
independent tasks in parallel, gives each its own branch and combines the
results as the work finishes. When one task depends on another, Salon waits
for the change it needs and picks up the work without another prompt from you.

![The export plan has two parallel paths that meet at the first landing. The panel shows the running check and the plan's budget.](docs/images/plan.png)

## Verify the result

Salon runs your repository's checks. An independent reviewer assesses
the changes against the original task. You can have Salon send failed work
back to the author or stop for your judgement. At each approval gate, you
can inspect the changes, check results and review findings before deciding
what to merge.

![A failed review with 88 passing tests. The orange arrow leads back to implementation.](docs/images/review.png)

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

## Try the demo

The screenshots come from four demo scenes. Each simulates the agents' work
without a model account.
You need a checkout of this repository and the .NET 10 SDK
([version requirements](global.json)).

From the repository root in a fresh PowerShell window, run

```powershell
$env:SALON_HOME = Join-Path $env:TEMP 'salon-demo'
dotnet run --project src/Salon.Cli -- serve --mock exports
```

Open [the Plane view](http://127.0.0.1:5141/plane) and select **Exports**
under **Waiting on you**. Choose **Message** to see the Specialist's question.

To switch scenes, press Ctrl+C, replace `exports` in the command
with the scene name below and run it again. Then open the corresponding link.

| Scene | What to try |
|---|---|
| `actions` | Open [the Desk](http://127.0.0.1:5141/plane?at=demo%2F%40desk) and select **How should the export resume?** |
| `plans` | Open [the export plan](http://127.0.0.1:5141/plane?at=demo%2F%40plan%2FDEM-PL-2) and select **c** to see how the work was split. |
| `reports` | Open [the failed review](http://127.0.0.1:5141/plane?at=demo%2F20261125-0810-reviewed%2Freview). In the right panel, expand **A resumed export writes its last row twice**. |

Press Ctrl+C to stop the server. Close the window to discard the temporary
`SALON_HOME` setting.

## Use your own repository

For real work, [install Salon and sign in to Claude Code or Codex](docs/salon/manual/installing.md).
In your repository, set the provider, [models](docs/salon/manual/workflows.md#which-model-runs-a-step)
and check commands in `docs/salon/salon.json`. See [Salon's own configuration](docs/salon/salon.json)
for an example. Review the commands and spending limits before starting work.

From a configured repository, run `salon repos add`, then `salon serve`.
Open [the local page](http://127.0.0.1:5140). With a conversational provider,
select the repository's Desk to discuss a first task.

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
