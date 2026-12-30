<p align="center">
  <img src="docs/images/salon_art.png" width="600" alt="A woman reads beside a man reclining in an armchair, both holding books.">

	# salon

	[![Tests on main](https://github.com/cowtrix/salon/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/cowtrix/salon/actions/workflows/tests.yml)

	> *Flexible thought, unbreakable rules.*
</p>

Salon is an open source agent orchestrator for software development.
You can design a workflow yourself or ask an agent to propose one.
Salon enforces the rules in code.

Leave a few coding agents running and you may come back to a stack of
diffs, a stalled task and a question you thought you'd already answered.
Salon keeps the plan, your decisions and the evidence for each change
together on a local web page. You can pick up where you left off without
rereading every conversation.

## Use your own repository

[Run your first task](docs/salon/manual/getting-started.md) in a Git repository.
Ask Claude Code or Codex to add a test, then review the change before merging.
Conversations with the Desk, plan owners and Specialists require Claude Code.

Choose a repository you trust. Build scripts run on your machine, and Salon
can commit a task number to your branch before you approve the code changes.

*The screenshots show a fictional project.*

![The Plane shows three running tasks and three linked plans around the Billing, Exports and Reports Specialists. The Desk lists Exports under Waiting on you.](docs/images/plane.png)

## Define the goal

Discuss your goal with the **Desk**. It reads your repository and proposes
work for you to approve. For larger changes, a planning agent asks about
choices that affect the design and records your answers in the plan.
You can review proposed changes as work proceeds.

![The Desk recommends resuming with the original invoice figures. Including later corrections would require a full restart, even at 99% complete.](docs/images/goal.png)

*The Desk found that Billing keeps every invoice revision. That makes it
possible to resume an export and still match the original totals.*

## Coordinate parallel work

Once you approve a plan, Salon runs independent tasks in parallel on separate branches.
It tracks which changes each task needs, combines the results and starts
the next tasks when their dependencies are ready.

![The export plan has two parallel paths that meet at the first landing. The panel shows the running check and the plan's budget.](docs/images/plan.png)

*One agent works on resuming the export while another adds a progress display.
You can try both changes together at the first landing.*

## Verify the result

Salon runs your repository's checks. An independent, read-only reviewer
assesses the changes against the original task. Today, the reviewer also
gets the author's account. Salon can send defects back to the author or
stop for your judgement.

![A failed review with 88 passing tests. The orange arrow leads back to implementation.](docs/images/review.png)

*All 88 tests passed. The reviewer found that resuming the export writes
the last row twice. Salon sent the change back to the author.*

## Decide what lands

At an approval gate, inspect the diff, check results and review findings.
You can approve the merge, send the work back with a note or decline it.
For a plan, you can ask the Desk about the evidence before you decide.

<details>
<summary>See the export task awaiting approval</summary>

![The export task has passed its checks and review. The selected approval gate offers Approve, Send back and Decline. Merge is still pending.](docs/images/approval.png)

*The export is ready for your decision. Open **Change** to see what would merge.*

</details>

## What Salon enforces

The same rules apply to built-in workflows and those you or an agent design.

- **Independent review.** Salon rejects workflows that use the same model
  for author and reviewer. Reviewers cannot edit the files they judge.
- **File changes.** If a step may change only tests and the author also
  edits production code, Salon undoes those edits or stops the step
  before committing them.
- **Project checks.** Salon runs the build and test commands you configure.
  A plan reaches its approval gate only when the required checks pass.
  Salon reports advisory failures without blocking approval.
- **Retry limits.** In the `reviewed` workflow, a failed check and a failed
  review can each send work back twice. After that, Salon stops for help.
- **Plan budgets.** Tasks and the plan owner share a budget in
  [weighted tokens](docs/salon/concepts/SAL-CN-4-limit.md). Once it is
  spent, tasks stop before their next agent step. Work already running can
  take the plan over budget.
- **Your approval.** Tasks can merge into the plan's branch as they finish.
  At a gate, you decide whether the combined change reaches your branch.
  Salon records the decision alongside the check results.

## Built with Salon

We use Salon to develop Salon. When we changed how pausing works, one task
passed its checks on all three attempts. The reviewer sent it back twice.
The first time, it spotted that the page would show a paused attempt as a
failure.

[Follow the task from proposal to merge](CONTRIBUTING.md#how-we-use-salon)
or [build and test Salon locally](CONTRIBUTING.md#build-and-test).

## Long-term ambitions

We want you to be able to step away from a busy project and come back to
a short list of decisions. If one answer would unblock four tasks, the
Desk should ask once and show you what each option would change.

- **Workflows you control.** You should be able to choose who does each step,
  which tools they can use and what they see. For a blind review, you could
  give the reviewer the requirements, diff and test results, then reveal
  the author's reasoning only after the first verdict.
- **Less setup.** Salon would assemble a workflow from your project's checks,
  tools, Specialists and [plugins](docs/salon/manual/plugins/design.md).
  You could [try it in a copy](docs/salon/onboarding-design.md) before committing anything.
- **Evidence you can check.** For each part of the goal, you could see what
  passed, which revision was tested and what still needs a person's judgement.
- **Token efficiency.** Salon would delegate each step to a suitable model
  with only the context it needs. You could see how much went on planning,
  implementation, review and retries.
- **One swarm across computers.** Agents on several machines could share a
  plan and its budget. Your project would [verify incoming work](docs/salon/distributed-contribution-design.md)
  under its own rules before merging it.
- **A customisable interface.** You could build your own views alongside the Plane and the list.

## Models and source control

Salon aims to be a lightweight, extensible kernel for agent workflows,
independent of your choice of model or source control system.

<details>
<summary>Compare current provider and source control support</summary>

| Provider support | Claude Code | Codex | Gemini CLI | OpenCode | Copilot CLI |
|---|:---:|:---:|:---:|:---:|:---:|
| Workflow steps | ✅ | ✅ | ❌ | ❌ | ❌ |
| Conversations with the Desk, plan owners and Specialists | ✅ | ❌ | ❌ | ❌ | ❌ |

| Source control | Git | Mercurial | Subversion | Perforce | Jujutsu |
|---|:---:|:---:|:---:|:---:|:---:|
| Supported | ✅ | ❌ | ❌ | ❌ | ❌ |

</details>

## Practical questions

<details>
<summary>Where does Salon run, and what can agents access?</summary>

The server and web page run on your machine. Your chosen provider processes
the material sent to the model. Agents work in separate working copies.
Salon's file checks govern which changes it accepts. They do not isolate
your machine from build scripts or other commands. Review the repository's
[checks and tools](docs/salon/manual/workflows.md) before running them.

</details>

<details>
<summary>What does Salon write to my repository?</summary>

Salon keeps configuration, plans and work records under `docs/salon/`.
It can commit [catalogue updates](docs/salon/concepts/SAL-CN-1-address.md)
to your current branch when it assigns a task number, before you approve
the task's changes. Declining a task does not erase its history.

</details>

<details>
<summary>What if I close the browser or restart my computer?</summary>

Closing the browser leaves work running. On startup the [server](docs/salon/manual/server.md)
tries to resume eligible stalled tasks in listed repositories, subject to
pauses and spending limits. A task waiting for approval still waits. Use
`salon status` to see what needs attention and `salon pause repository` to
pause work deliberately.

</details>

<details>
<summary>What if a merge would overwrite my edits?</summary>

For a [standalone task](docs/salon/concepts/SAL-CN-2-task.md), Salon stops
and shows why the merge could not start. Resolve the conflict and choose
**Merge** to retry. For an [approved plan](docs/salon/concepts/SAL-CN-10-gate.md)
blocked by local edits, Salon lists the files and retries automatically
once those edits are out of the way.

</details>

<details>
<summary>How do I control spending?</summary>

Set a [repository limit](docs/salon/concepts/SAL-CN-4-limit.md) for a period
or give a task or [plan](docs/salon/concepts/SAL-CN-13-plan-budget.md) a
budget. Each model has a weight that determines how much its tokens count
towards the limit. **Usage** shows spending by repository,
model and day. A limit can stop the next step but cannot cap the bill for a
step already running.

</details>

## Roadmap

<details>
<summary>See goals by area and status</summary>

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
| Onboarding | 🎯 | [Propose and test a setup](docs/salon/onboarding-design.md) from the project's own files. |
| Onboarding | 💭 | Try a reviewed change in a copy of your project without building Salon or writing configuration. |
| Distributed contribution | 💭 | [Reserve work across machines](docs/salon/distributed-contribution-design.md) through Git, including requests from forks. |
| Continuous integration | 💭 | [Run workflows in CI](docs/salon/ci-design.md) and verify contributions in isolation. |
| Quality | 🛠️ | Compare real task runs across builds to see whether changes helped. |

**Coming soon** — figures from real runs on retries, recovery and token use,
and a comparison with other orchestrators on the same tasks.

</details>

The [full roadmap](docs/salon/roadmap.md) gives the criteria for each goal.
We also want to [compare Salon with a developer's usual CLI and scripts](docs/salon/delegation-design.md#what-to-test-first),
including time spent reviewing changes and fixing mistakes.

## Further reading

- [How Salon divides the work between agents, code and you](docs/salon/design.md)
- [Built-in workflows](docs/salon/manual/workflows.md) and [command-line use](docs/salon/manual/commands.md)
- [Documentation index](docs/salon/README.md) and [build and test instructions](CONTRIBUTING.md#build-and-test)

[Apache License 2.0](LICENSE)
