# Roadmap

The outcomes salon is working towards, and those it has reached. `design.md` says what salon is
for, this file says which outcomes come next and why, and a plan says how one is reached.

An entry here starts no work and gives no permission.

## How to read it

A **goal** is an outcome that a person could check, not a piece of work. It belongs to one
**track**, a line of development such as the page or integrations. A goal's first line is its
short form, and the lines beneath it are the detail. The whole roadmap in brief is
`grep -E '^(## |Purpose:|- \[)' docs/salon/roadmap.md`.

Each track opens with its **purpose**, which says what the track is for. A purpose is never met: a
goal belongs in the track whose purpose it serves.

`- [track/name] {state; after track/name} The outcome.`

`after` names the goals this one draws on, in any track. It holds nothing back. The states are:

| State | Meaning |
|---|---|
| `later` | Wanted, and not yet chosen |
| `next` | Chosen, and not begun |
| `now` | Work on it is under way |
| `unverified` | The work is thought to be done, and the goal is not yet checked and decided |
| `met` | The goal was verified, and the person accepted it |

Beneath a goal, `Met when` is what is checked. `Claimant` is the plan that will finish it,
`Contributors` are other plans that did part of the work, and `Missing` is what no plan covers.

## Claiming a goal

A plan that **claims** a goal promises that once the plan has landed, the goal is met. A plan that
only helps is a contributor, which promises nothing.

- A goal has at most one claimant at a time. A plan may claim more than one goal.
- The claim is made before the plan is approved. Its steps cover every part of `Met when` that is
  not already true, and the plan's reviewer checks that they do. Nothing else looks for a gap
  before the plan lands.
- A goal with no claimant is one that nobody has planned how to finish, however much is done.
- The claim is released where the plan is declined, or the goal is found not to be met. Another
  plan may then claim it.

## How a goal is met

The check comes after the claimant has landed, and is no part of its plan. It holds back no landing.

1. The claimant's last landing makes the goal `unverified`. The check is of the repository's own
   branch, at one commit that the report names.
2. An agent that wrote none of the work, on another model, and that changes nothing, takes each
   part of `Met when`. It finds the part met or not met, with evidence, or leaves it to the person.
   A finished plan is not evidence. The agent is also given the track's purpose, and says where a
   goal meets its `Met when` and still does not serve the purpose. That does not fail the goal. It
   may call for a new goal, or a better `Met when`.
3. The person makes the checks that the agent could not settle. Each says what to do and what
   should be seen.
4. A report takes in the person's answers. It says that the goal is achieved, or what in its
   opinion is left to do.
5. The person decides. An accepted goal becomes `met`, and gets a `Verified:` line with the date,
   the commit and where the evidence is. Any other goes back to `next`, or to `now` where other
   work on it is under way, with what is left under `Missing`. The next plan to claim the goal
   starts from that report.

A goal with no claimant can be checked in the same way at any time, and so can a `met` goal that is
in doubt. A goal that is met stays here as history. If it later stops being true, a new goal says so.

All of this is done by hand for now, and a claimant is recorded here and not in its plan. The
`unverified` goals with no claimant were read from finished plans on 2026-12-23. Those plans came
before this rule and promised nothing, so they are contributors.

## Core: running work

Purpose: Salon carries out work by rules that code keeps, at a cost that the person sets and can see.

- [core/run] {unverified} A workflow written as data is validated, then run by code.
  - Met when: a workflow that breaks an invariant is refused, and a real task runs to its gate.
  - Contributors: `engine_foundations_plan.md`, `claude_code_adapter_plan.md`
- [core/machine] {unverified; after core/run} One installed server runs every repository on the machine.
  - Met when: tasks of two repositories run at once, share memory and processors through one
    queue, and survive a restart of the server.
  - Contributors: `machine_service_plan.md`, `installed_build_plan.md`, `resource_queue_plan.md`
- [core/bounded] {unverified; after core/machine} No work spends without a bound the person can see and change.
  - Met when: a task, a plan and a repository each stop at their limit, and each can be extended,
    paused and aborted from the page.
  - Contributors: SAL-PL-8, SAL-PL-12, SAL-PL-52, SAL-PL-53
- [core/cheap-checks] {now; after core/run} A check runs again only where its result could differ.
  - Why: checks take minutes, and one that has just passed on the same content tells nothing new.
  - Met when: a clean fast-forward runs no check again, and the person can still ask for all of them.
  - Claimant: SAL-PL-66
  - Contributors: SAL-PL-10
- [core/lean-context] {now; after quality/measured, integrations/neutral} An agent spends its tokens on the work, not on reading again.
  - Why: 48 of 93 first attempts were compressed, and 72% of what those read afterwards was from
    files they had already read (SAL-PL-61).
  - Met when: `salon measure` shows that both figures fell over at least 20 attempts, and no
    more reviews send work back.
  - Claimant: none
  - Contributors: SAL-PL-61, SAL-PL-60
  - Missing: SAL-PL-60h, the last measurement, compares whole-file reads and not these two figures,
    and no plan counts the reviews that send work back.

## Planning: larger work

Purpose: Work too large for one task gets done in the right order, and the person decides only what needs them.

- [planning/run-plans] {unverified; after core/run} An approved plan carries itself out, and stops only for the person.
  - Met when: a plan of several steps and gates lands with no command typed between its gates.
  - Contributors: `plan_execution_plan.md`, SAL-PL-2, SAL-PL-11
- [planning/gates] {next; after planning/run-plans, page/world} A gate shows what it asks and is decided where it stands.
  - Met when: at every gate of a plan, the page shows or links to everything the gate names, in
    full, and the person can answer, approve, send back and revert there. The plan's check refuses
    a gate that names what the page cannot show. The log records where each decision was made.
    Gates of a single task, and a merge blocked after its approval, are not part of this.
  - Claimant: none
  - Contributors: SAL-PL-24, SAL-PL-30, SAL-PL-45, SAL-PL-46
  - Checked: 2026-12-23 at `84935791`, not met. The code was read, and no test was run.
  - Missing: the rest of a cut quotation, which 6 of 24 gates had; the landing's whole diff; a way
    to see a change to the page before it lands; the check's refusal; whether a decision came from
    the page or a terminal.
- [planning/few-gates] {later; after planning/gates} A gate stops the person only where their judgement could change the outcome.
  - Why: the 24 gates shown in SAL-PL-44 to SAL-PL-58 and SAL-PL-63 were all approved, one of them
    31 seconds after it was shown.
  - Met when: not settled
- [planning/order] {now; after planning/run-plans, desk/proposals} Any work can wait on any other work.
  - Why: two proposals that edited one file were approved together and ran against each other
    (SAL-PL-65).
  - Met when: a task, a proposal and a plan's step can each wait on either of the others, and no
    plan exists only to order two others.
  - Claimant: none
  - Contributors: SAL-PL-6, SAL-PL-63, SAL-PL-65
  - Missing: SAL-PL-65 lets a proposal wait. A task still waits only on tasks, by `salon retry
    --after`, and a plan's step cannot wait on a proposal.
- [planning/tidy] {now; after planning/run-plans} `plans/` holds only the plans that are still to be done.
  - Why: 18 addressed plans in it had no step left on 2026-12-23, so neither a person nor an
    agent can see what is active.
  - Met when: a finished plan moves to `done/` with no command, and an unwanted one can be declined.
  - Claimant: none
  - Contributors: SAL-PL-64
  - Missing: a finished plan that moves itself, which is A3 of `observed_fixes_plan.md`.
- [planning/roadmap] {next; after planning/run-plans, desk/proposals} The roadmap keeps itself true.
  - Why: plans are the highest view salon has, and none says where the project is going.
  - Met when: a plan can claim a goal. The claimant's last landing starts a workflow of its own, in
    which an agent checks the goal, the person makes the checks left to them, and a report says that
    the goal is achieved or what is left. The person decides it on the page, and salon records the
    decision here. The same workflow can be started for any goal. Agents that plan are given the
    short form.
  - Claimant: none

## Desk: the agents that last

Purpose: The person can direct a whole repository by talking to agents that know it and that show their evidence.

- [desk/proposals] {unverified; after core/run} The Desk proposes work, and the person starts it.
  - Met when: a request made in chat becomes a merged task without a command.
  - Contributors: `desk_workflows_plan.md`, SAL-PL-36, SAL-PL-37
- [desk/specialists] {unverified; after desk/proposals, planning/run-plans} A Specialist looks after one area over many plans.
  - Met when: a Specialist follows changes in its area, commissions work and is told what others
    do to its plans.
  - Contributors: SAL-PL-44, SAL-PL-47, SAL-PL-51
- [desk/evidence] {unverified; after desk/proposals, planning/gates} The Desk answers from the evidence the person is looking at.
  - Met when: a question about a quoted claim is answered with the right attempt, and what is
    unknown is said to be unknown.
  - Claimant: SAL-PL-57, which has landed. Its step SAL-PL-57j, running the eval cases, is one of the
    person's checks.
  - Contributors: SAL-PL-54, SAL-PL-56, SAL-PL-58
- [desk/return] {next; after desk/evidence} A person decides on a revised landing without losing their place.
  - Met when: revisions can be compared, the blocking choice found, and an item replaced in
    another tab cannot be acted on.
  - Claimant: none; it is the third plan suggested in `desk-design.md`
- [desk/attention] {next; after desk/return} Everything that needs the person is in one list, once.
  - Why: the person means to work through the Desk, and finding what waits is what stops them.
  - Met when: in a busy repository every pending decision is listed once, apart from what an
    owner, a pause or a limit holds.
  - Claimant: none; it is the fourth plan suggested in `desk-design.md`

## Page: what the person sees

Purpose: The person sees what is happening and acts on it, for as little attention as possible.

- [page/world] {unverified; after core/machine} All of salon's work is seen and acted on in one place.
  - Met when: every repository, plan, task and step can be reached and acted on from the page.
  - Contributors: `canvas_plan.md`, `plane_scenes_plan.md`, SAL-PL-1, SAL-PL-2
- [page/one-chat] {unverified; after page/world, desk/proposals} Every agent talks to the person in one bar.
  - Met when: no question, choice or chat is answered anywhere else.
  - Contributors: `one_chat_plan.md`, SAL-PL-37
- [page/any-size] {unverified; after page/world} The page works on a phone.
  - Met when: at 390 × 844 a person can open a gate, read it, decide it and return.
  - Contributors: SAL-PL-43
- [page/plain] {later; after page/world} The page speaks in few words and one visual language.
  - Met when: every view passes `styles/audit.md`, and no colour or size is written outside a scheme.
  - Contributors: SAL-PL-32
  - Missing: the open steps of `styles_plan.md`.
- [page/tracks] {later; after planning/roadmap, page/world} The roadmap is drawn as tracks that branch and join.
  - Why: it shows how the project grew and what depends on what, which a list hides.
  - Met when: tracks are lanes, goals are nodes, `after` draws the links, and a goal opens its
    plans and its evidence.

## Integrations: what salon reaches

Purpose: Salon works with the models and tools a repository uses, and depends on none of them.

- [integrations/source-control] {unverified; after core/run} Source control is reached only through an adapter.
  - Met when: the engine names nothing of git, and the simulated adapter passes the same contract.
  - Contributors: SAL-PL-29
- [integrations/neutral] {now; after core/run} No provider of models has special standing.
  - Why: the person, 2026-12-21: "Claude, while being the first, should not be an elevated provider."
  - Met when: a repository that never names Claude runs a plan to its last gate.
  - Claimant: none
  - Contributors: SAL-PL-59
  - Missing: SAL-PL-59m runs one `direct` task on Codex, not a plan. Codex cannot hold the
    conversation of a plan's owner, which SAL-PL-59 leaves to a later plan.
- [integrations/codex] {next; after integrations/neutral} Codex and Claude do each kind of step equally well.
  - Why: on a retry, an author was refused its edit tool nine times and changed nothing (SAL-TK-478).
  - Met when: the same task, sent back once by its review, is finished under each provider, and
    each agent is told of only the tools it has.
  - Claimant: none; `codex_adapter_plan.md` holds what was tried
- [integrations/third] {later; after integrations/neutral} A third provider is added without a change to the engine.
  - Met when: an adapter such as DeepSeek's lands with no change to `Salon.Core` or `Salon.Engine`.
- [integrations/plugins] {later; after desk/attention} A repository takes on a practice in one decision.
  - Why: deferred. `manual/plugins/design.md` says what would reopen it: a second domain with a need that
    roles, workflows and settings serve poorly.
  - Met when: not settled
  - Contributors: SAL-PL-55

## Onboarding: the first task

Purpose: A person can try Salon on their own project, judge the result and decide what to keep.

The [onboarding design](onboarding-design.md) proposes how to get there. The first milestone
is a reviewed task on an existing Git project with Claude Code, without writing configuration,
reading a manual or installing a toolchain for Salon itself.

- [onboarding/bootstrap] {next; after core/run} Salon proposes and tests a setup for an unfamiliar repository.
  - Met when: with an installed build, a person can inspect a repository with no `salon.json`,
    correct a proposed setting and see the checks run on the original commit in a copy. A second
    repository whose build changes a tracked file outside the proposed scope shows the conflict.
    Discovery alone spends no tokens, runs no project command and leaves the repository unchanged.
  - Claimant: none
- [onboarding/launch] {later; after core/machine} A person can open a project in Salon without building Salon.
  - Met when: on a supported machine with Git and Claude Code but no .NET SDK, a person can
    install a release and run `salon` from a project folder. A second invocation opens the same
    server. Opening an unfamiliar project starts no work in it.
  - Claimant: none
- [onboarding/trial] {later; after onboarding/bootstrap} A person can try a real task and discard the trial.
  - Met when: a task reaches review in a separate copy. Approving it there, then discarding the
    trial, leaves the source repository's branches, files, local edits and Salon listing unchanged.
    The person sees the destination and spend before deciding what to keep.
  - Claimant: none
- [onboarding/first-task] {later; after onboarding/launch, onboarding/trial} A newcomer reaches a reviewed change unaided.
  - Met when: a developer new to Salon with a working project and signed-in provider reaches
    the first approval gate without a manual or hand-written configuration. They can find the
    diff, review, check results and spend, then explain where approval would merge the change.
  - Claimant: none
- [onboarding/adopt] {later; after onboarding/trial} A person can keep a trial's setup in the original repository.
  - Met when: a change to the original branch during a trial is detected. The person can review
    the revised setup, adopt it without the trial's work or records, then start a task there.
    Declining adoption leaves both repositories as they were.
  - Claimant: none

## Distributed contribution

Purpose: A person can offer their machine and budget to a project while each side keeps
control of what runs and what reaches its source.

The [distributed contribution design](distributed-contribution-design.md) starts with Git
and a maintainer. Try the whole exchange without a dedicated coordination service.

- [contribution/discover] {later; after onboarding/bootstrap} A newcomer can find useful work without bringing an idea.
  - Met when: given a budget and available tools, the Desk explains why an open offer fits,
    rules out reserved and blocked work and says when nothing fits. Reading offers runs no
    project code and reserves nothing.
  - Claimant: none
- [contribution/reserve] {later; after contribution/discover} Two installations can reserve work through Git.
  - Met when: two clones race for one offer and only one obtains a grant. A lost reply causes
    no duplicate. After expiry and reassignment the old grant cannot release the new one.
    A maintainer can grant a request from a fork without giving its owner project write access.
  - Claimant: none
- [contribution/verify] {later; after core/run} The project can examine a hostile submission in isolation.
  - Met when: a forged pass cannot satisfy a check, a change to protected rules is refused
    before checkout and a build cannot write a test marker on the host. With isolation
    unavailable, no build starts. A valid change receives fresh checks and blind review.
  - Claimant: none
- [contribution/land] {later; after contribution/verify, contribution/reserve} Only the exact change approved by a maintainer can land.
  - Met when: moving the fork cannot substitute a change. A new destination tip or revised
    policy invalidates approval. Retrying after an interrupted landing records one change
    and closes the offer once. No contributor's Salon records enter the project catalogue.
  - Claimant: none
- [contribution/first] {later; after contribution/land, onboarding/first-task} A newcomer can contribute from a single prompt.
  - Met when: starting on a fresh machine with a signed-in agent, a person finds and reserves
    work, approves a plan and inspects a reviewed change within their agreed budget. They
    decide what to publish. The receiving project verifies and lands it under its own rules.
  - Claimant: none

## Continuous integration

Purpose: A project can run Salon in CI and rely on the result after the runner disappears.

The [CI design](ci-design.md) starts with a foreground command. GitHub Actions is the first
host to try. The [distributed contribution track](#distributed-contribution) can proceed
with Git and a maintainer while this work is under way.

- [ci/headless] {later; after core/run} A disposable runner can complete a bounded workflow unattended.
  - Met when: a fresh runner completes checks without a provider, server or prompt. A task
    using a stand-in provider stops at its deadline or allowance. A retry cannot reset the
    allowance. Missing authority prevents an agent from starting.
  - Claimant: none
- [ci/evidence] {later; after ci/headless} A person and a program can judge a job after the runner is gone.
  - Met when: both can identify the candidate, policy, required checks, review, spend and
    stop reason. A missing report, skipped requirement or result for another revision cannot
    satisfy verification. The published summary contains no test credentials.
  - Claimant: none
- [ci/verify] {later; after ci/evidence, contribution/verify} CI can verify an untrusted submission under the project's rules.
  - Met when: the hostile submission trials pass on a disposable runner. A fork cannot select
    its verifier, reach credentials or supply its own verdict. A valid candidate reaches
    independent review and the maintainer's gate without granting the build merge rights.
  - Claimant: none
- [ci/github] {later; after ci/verify} A project can use Salon from GitHub Actions.
  - Met when: a second repository uses a reusable action and gets the same verdict as the
    shell command. A skipped prerequisite blocks approval. A merge queue requests fresh
    verification of the combined candidate.
  - Claimant: none
- [ci/gates] {later; after ci/evidence} A person can answer a gate after the runner has gone.
  - Met when: a new runner resumes from a trusted checkpoint. Delivering the decision twice
    continues the run once. A changed candidate or an unauthorised answer cannot use the
    approval. The original spending limit still holds.
  - Claimant: none
- [ci/coordinate] {later; after contribution/reserve} CI can handle reservations without a permanent Salon server.
  - Met when: a fork obtains and renews a grant without source write access or model spend.
    Manual reassignment during an outage survives replay of the old events. A reservation
    alone starts no build and cannot authorise a merge.
  - Claimant: none

## Quality: whether salon can be trusted

Purpose: Salon can show that its work is sound and that a change to salon made it better.

- [quality/tests] {unverified; after core/run} The tests are quick, and fail only where the code is wrong.
  - Met when: the first tier ends within 30 seconds, and ten runs on a busy machine fail nothing.
  - Contributors: SAL-PL-16, SAL-PL-21, SAL-PL-33
  - Missing: the open steps of `test_tiers_plan.md`.
- [quality/friction] {unverified; after core/run} What gets in the way of agents is recorded as it happens.
  - Met when: a refused tool call or a wasted attempt appears in `salon friction` with nobody noting it.
  - Contributors: SAL-PL-15, SAL-PL-48
- [quality/evals] {unverified; after core/run} A change to an agent's text can be shown to help or harm.
  - Met when: a text made worse on purpose scores below the baseline.
  - Contributors: SAL-PL-20
- [quality/measured] {now; after quality/friction} Salon's own logs say whether a change helped.
  - Met when: `salon measure` compares two periods of real tasks with one command.
  - Claimant: SAL-PL-61, which compares periods by the builds that ran in them
