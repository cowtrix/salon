# Contributing to Salon

You can build, test and change Salon without installing it or signing in to
a model provider. Start with the [design](docs/salon/design.md) for the
principles behind the code and [AGENTS.md](AGENTS.md) for the repository
layout, conventions and test rules.

## Build and test

Install the [.NET SDK version specified by the project](global.json) and
run these commands from the repository root.

```sh
dotnet build
dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
```

The first tier uses simulated repositories and stand-ins for providers.
For changes that start Git, Salon or a server, run the relevant process
tests as well. The full process tier needs Edge or Chrome.

```sh
dotnet test -m:1 --filter "Tier=process"
```

Live tests spend money. See the [test guidance](AGENTS.md#what-to-test)
before adding a test or choosing a tier.

## Making a change

For a small fix, you can open a pull request directly. For a new feature,
a change to a workflow rule or a change to files other builds read, start
with a GitHub issue. Describe what happens today, what you want to change
and how someone could check the result. Link any related issue or
[roadmap goal](docs/salon/roadmap.md).

1. Find the relevant concept or manual entry in the [documentation index](docs/salon/README.md).
   Update it with the code when behaviour changes.
2. Test the behaviour someone could encounter. For a page change, inspect
   the relevant [mock scenes](AGENTS.md#looking-at-the-page) as well.
3. Describe what changed, what you checked and what remains uncertain.
   Follow the [commit conventions](AGENTS.md#commits).

If you use Salon to make the change, run tasks with the
[installed build](docs/salon/manual/installing.md). That keeps the driver
running the task separate from the code the agent is editing. Use your
working build to inspect changes to the page. Let Salon create its own
task summaries, plan records and catalogue entries.

## Submitting a pull request

Push your branch to GitHub, using a fork if you need one. Open a pull
request against the default branch and link the issue if there is one.
Explain how the change affects someone using Salon. List the checks you
ran and any behaviour you couldn't verify. For a visible change, include
a screenshot and the name of the demo scene so a reviewer can reproduce it.

## How we use Salon

We use Salon to plan, implement and review changes to this repository.
The screenshots in the README use fictional data. The records below come
from a real change to Salon's pause command.

### From a report to a plan

A developer pauses a busy repository. A build finishes and another starts.
The second build had already joined the queue when the developer pressed
Pause. Stopping new tasks alone would leave it there.

[SAL-PL-99](docs/salon/plans/done/SAL-PL-99-pause-releases-queued-jobs.md)
sets out what should happen to jobs already running, jobs still waiting
and edits an agent has made. The plan covers three places where work can
queue. Read **Decided** for the behaviour to preserve and **Steps** for
how the work was divided.

### What the reviewer caught

The [task record for SAL-TK-1098](docs/salon/tasks/20261228-2041-reviewed/summary.md)
covers the first step. Follow the **Steps** table by attempt number.

| Attempt | Checks | Independent review |
|---|---|---|
| 1 | Passed | The page could report a paused attempt as failed. |
| 2 | Passed | Salon could report that the author had changed nothing even after saving edits on pause. |
| 3 | Passed | The reviewer accepted the change and recorded a remaining uncertainty about stopping a live agent during a tool call. |

**Loops** shows the two returns to the author. **Friction** records what
got in the way. The distinction matters when investigating a failure. A
reviewer can accept a change and still leave a check for a person.

### What reached the repository

The [plan run](docs/salon/plan-runs/SAL-PL-99/summary.md) records a merge
conflict, [the task that repaired it](docs/salon/tasks/20261228-2231-reviewed/summary.md)
and the decision at gate **d**. The process check failed twice.
It was advisory, so the person could still
approve the merge. The manual exercise in step **e** was outstanding at
that point.

This is one run. It tells us what the reviewer found and what the person
accepted. To judge a change to Salon itself, compare equivalent work
across builds. The [evaluation manual](docs/salon/manual/evals.md) describes
controlled cases. The [command manual](docs/salon/manual/commands.md)
describes what `salon measure` can recover from local logs. A checkout
contains summaries, so some measurements require the machine that ran
the work.
