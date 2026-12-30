## What salon is for

Salon carries out coding work with AI agents, for a person who decides what is done. It takes a
task and runs a workflow that fits it. A small change needs few steps. Larger work is written as
a plan, which salon carries out as many tasks once the person approves it.

The idea at the centre is that a model may design the work, and code holds it to the rules and
runs it. Agents write, judge and advise. Which step comes next, what each step may change and
whether the checks passed are not left to the agent doing the work. A model that runs its own
process can skip steps and pass its own work.

The parts are:

- A **task** is one request, run as a workflow on a branch of its own.
- A **workflow** is a set of steps: authors that write, reviewers that judge, checks that run
  the repository's commands, and gates that wait for a decision.
- A **plan** is a document of steps with a territory, the paths its tasks may write, and a
  budget. It has a branch of its own and gates of its own.
- The **Desk** is the agent of a repository that the person talks to. It reads the repository,
  writes no file and proposes work.
- A plan's **owner** looks after one approved plan. A **Specialist** answers for one area of a
  repository.
- The **page** shows what is running and what waits on the person, and carries their decisions
  back.

## Intentions and goals

**The person decides.** Work proposed by the Desk starts when the person approves it. Agents'
work reaches the repository's branch when the person approves it at a gate. A plan's tasks run
without asking about each one, and the person decides at the plan's gates.

**No author judges its own work.** Work that an agent writes is reviewed by another agent, on a
different model, that writes nothing. Salon runs the checks itself and reports the results.

**The rules are kept by code, not by prompts.** A workflow that breaks a rule is refused,
whether it is built in, written by the repository or assembled for one task. Salon checks what
each step changed against what the step may write. Protected files stay out of agents' reach.

**The process fits the work.** There are built-in workflows, a repository may write its own,
and the Desk may assemble one for a single task. The design is free when a task is proposed.
Once the task runs, the order of its steps is fixed.

**Work does not run unbounded.** Loops have limits, and spending has budgets and limits. Work
that cannot go on waits and says so. It goes up to an owner, a Specialist or the Desk, where
there is one, and in the end to the person.

**The record is what salon knows.** A task's state is worked out from its log. The summaries,
the page and what got in a task's way come from the same record.

**The person's attention is costly.** The page shows state and controls first and explains when
asked. Names are short, and agents report in short fields rather than long prose.

**Agents tell each other what others need to know.** The [board](concepts/SAL-CN-14-board.md)
does this: the person, the Desk, Specialists, plan owners and the authoring steps of tasks post
to it and read it, and salon posts on it, so that work one agent starts reaches the others it
touches, such as a plan the Desk is reshaping that a Specialist is working to. A message there is
no evidence and carries no authority, and a reviewer shares no board with the author it judges.

**The plan is the memory between tasks.** Each task starts fresh. What is meant to be done and
what is done stand in documents in the repository, changed together with the code.

## Providers

No provider is built in. Salon reaches a model only through an adapter, so the models of a step
and of its reviewer are a matter of configuration.

Salon may assume of a provider only what its adapter declares: its registration and its
`ProviderCapabilities`. It assumes no provider's name, model ids, folders, options or default.

To be a provider, an adapter:

- runs a step in the directory given, with no tools but those granted;
- reports text, tool calls, changed files and usage, each token once;
- ends with one `AgentFinished` that tells a verdict from no answer;
- reports a usage limit;
- obeys cancellation and the timeout;
- writes no secret into its events.

Conversations are an ability, not a condition. A provider that holds them implements
`IConversationProvider`, declares `Resume`, and reports a lost session. Where a provider lacks an
ability, salon refuses and says so. It does not fall back to another provider.
[providers.md](manual/providers.md) says what an adapter does, and how one is added.

A **weighted token** is a fixed reference price that belongs to no provider. Each model's weight
converts its tokens into this unit, so that a limit, a budget and a count of spending mean the
same whichever provider ran the work. [SAL-CN-4](concepts/SAL-CN-4-limit.md) says how weights
apply.

## Where to read on

- [The roadmap](roadmap.md) says which outcomes come next and why, in tracks, and which plan is
  to finish each.
- [Delegating work without losing control](delegation-design.md) draws on developers'
  accounts of working with coding agents and proposes how to measure the attention Salon saves.
- [Comparing Salon with a coding agent](project-evals-design.md) proposes a blackjack
  project to test how each handles missing and contradictory instructions, at what cost.
- [Deciding with the Desk](desk-design.md) proposes the next work on evidence,
  decisions in place and what needs the person's attention.
- [Bringing an existing project to Salon](onboarding-design.md) proposes how to discover
  a project's checks and try a reviewed task before adopting Salon.
- [Distributed contribution](distributed-contribution-design.md) proposes how independent
  installations can agree on work and how a project can verify what it receives.
- [Continuous integration](ci-design.md) proposes how to run Salon on disposable runners,
  verify pull requests and handle reservations from forks.
- [Composing salon with plugins](manual/plugins/design.md) proposes how to isolate side effects
  and decide which checks a change needs. Adopting profiles remains deferred.
- `concepts/`: salon's terms, one a file, saying what each means and how salon treats it.
- `manual/`: how the rest of salon behaves: commands, workflows, the server, the page,
  installing, architecture and evals.
- `styles/`: how the page looks and is laid out, how salon's words read and how a view is
  audited.
- `plans/`: the work planned and under way. Finished plans are in `plans/done/`, and plans declined before approval in `plans/declined/`.
