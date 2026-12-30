# Continuous integration

Design proposal for the [CI track](roadmap.md#continuous-integration).
The [command manual](manual/commands.md#what-a-command-waits-for) describes
what works today.

A project should be able to ask Salon to review a change on a runner that
will disappear when the job ends. The same project might authorise Salon to
fix a failing test overnight. The first job needs a verdict. The second
needs somewhere to leave a proposed change for a person to inspect.

For [distributed contribution](distributed-contribution-design.md), CI can
also give the project a way to answer requests from forks without keeping
a Salon server online. Answering a request should cost no model tokens.

## What belongs where

| Part | Responsibility |
|---|---|
| Salon | Validate the workflow, enforce permissions and budgets, run steps, record evidence and stop at gates. |
| CI runner | Supply a clean environment, enforce resource limits, run a pinned Salon build and deliver results. |
| Project host | Identify the requester, deliver events, restrict who can publish decisions and enforce branch rules. |
| Source control | Identify the exact source under review and conditionally publish an agreed revision. |

Start with a command that works in a shell on a fresh machine. A reusable
GitHub Action can translate events into inputs and results into checks.
Keep event names, tokens and pull request numbers out of the engine. A
different CI system should be able to run the same job from the same inputs.

## Running Salon without a server

Today, `salon task --wait` keeps the command in the foreground until the
task stops. Without `--wait`, success can mean only that a driver has taken
the task in hand. Neither a detached driver nor a question waiting on the
local page can outlive a disposable runner.

Proposed invocations, with the trusted job supplying policy and limits:

```sh
salon verify --ci --base "$BASE" --candidate "$CANDIDATE"
salon task reviewed --ci --description "Repair the failing regression test"
```

In CI, run in the foreground. Start no page or background service, resume
no neighbouring work and never prompt for input. Before starting, resolve
the source revisions, trusted workflow and policy versions, allowed tools,
deadline, output destination and spending authority. Refuse missing inputs.

- **Verify** takes an existing change. It can run checks without a provider.
  If policy requires blind review, a missing provider blocks verification.
  The job cannot alter the candidate or approve a landing.
- **Author** takes a request from an authorised person or schedule. Work
  in a disposable copy. Return a proposed change and the evidence for it.
  Publishing a branch or opening a pull request needs a separate grant.
  Never turn a public issue description into an authorised task by itself.

For agent work, require a provider that supports unattended authentication.
Give credentials only to the provider process outside the build environment.
Do not copy a developer's home directory or interactive session to a runner.

Set a wall-clock deadline and an allowance in weighted tokens
([SAL-CN-4](concepts/SAL-CN-4-limit.md)). A fresh checkout cannot tell how
much another runner spent. Reserve the allowance against a durable project
limit before starting model work. Charge retries and resumed steps to the
same run. If a runner disappears, hold its outstanding allowance until
reconciled. Without reliable accounting, refuse paid work. Independent
limits on event frequency and concurrent jobs also bound runner use.

## What survives a job

Write a versioned, machine-readable result and a short summary for a person.
Use a project-issued run ID and a distinct attempt ID. Record:

- the repository, base, candidate and destination, where applicable
- the Salon build, policy and workflow revisions
- each required and advisory check, what ran, its outcome and evidence
- the review verdict, outstanding questions, spending and stop reason
- the proposed change or a reference to it, and the next decision, if any.

Keep raw conversations, environment variables and credentials out of the
report. Limit the size of output and treat log excerpts as untrusted text.
An uploaded report can explain a decision. Only a result recorded by the
project's authorised verifier can satisfy a check.

| Outcome | What the caller does |
|---|---|
| Completed | Accept the requested output. Only a completed verification with every required result passing can satisfy the verification check. |
| Rejected | Show the failed requirement and its evidence. |
| Waiting | End the job and show the question or gate. Keep landing blocked. |
| Interrupted | Report cancellation, timeout, exhausted allowance or unavailable infrastructure. Retry only under the original authority. |
| Refused | Explain the invalid request or missing permission. Start no work. |

Reserve exit zero for completion. Map the existing command exit codes
explicitly in the CI adapter. A missing, malformed, stale or incomplete
result cannot count as success, even if the process exited zero.

## Verifying a pull request

Apply the [receiving project's rules](distributed-contribution-design.md#receiving-a-hostile-submission)
before any checkout. A fork can change the workflow file, the build, the
tests and the Salon executable in the same submission. The project chooses
the verifier and its instructions from a trusted revision outside that change.

1. **Admit the request.** A trusted job reads event metadata as data, checks
   the requester and spending authority and records the exact revisions.
   It never executes the fork. A public event alone cannot spend model tokens.
2. **Inspect and test.** Apply path and scope checks, then construct the
   candidate against the destination tip. Run its code in a disposable
   environment with no credentials, network, shared writable cache or access
   to the runner's control files. A trusted supervisor records results.
   Separate steps in one shell do not provide this isolation.
3. **Review.** Give a fresh reviewer the trusted brief and bounded, read-only
   evidence. Withhold the author's verdict. The reviewer has no shell,
   publication tools or access to the build environment.
4. **Report.** A trusted job checks the run identity, revisions and full set
   of required results. Publish one explicit verdict for that candidate.
   Never execute an uploaded artefact or accept a status supplied by the fork.
5. **Land.** The maintainer decides at the [gate, SAL-CN-10](concepts/SAL-CN-10-gate.md).
   Only the landing process can update the destination. Recheck the approved
   candidate, policy and destination tip before the conditional update.
   A changed input sends the work back through verification.

### GitHub Actions first

Use an unprivileged pull request workflow for early feedback. Keep the
authoritative decision in a project-controlled workflow whose definition
the contributor cannot change. Pin actions by full commit ID. Restrict
each job's token permissions and keep privileged jobs away from fork code,
including when triggered by `pull_request_target` or `workflow_run`.
Follow GitHub's [secure use guidance](https://docs.github.com/en/actions/reference/security/secure-use).

Require the project's verifier as the expected source of the check. GitHub
[branch protection](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches)
can accept skipped or neutral checks. The final decision must run even
when a prerequisite fails or is skipped. Require positive evidence at
landing too. If the host cannot distinguish the trusted producer, keep
the check advisory and use Salon's controlled landing path.

With a [merge queue](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/configuring-pull-request-merges/managing-a-merge-queue),
handle `merge_group` and verify the combined candidate. A pass on one
pull request cannot cover its neighbours. Before enabling host-managed
landing, demonstrate that the host preserves the exact approval binding.
Otherwise leave landing to Salon.

## Waiting across runners

At a question or gate, store a checkpoint in project-controlled storage.
Keep the event record, immutable source references, policy, completed step
IDs, remaining allowance and pending decision. Store the proposed change
separately from the report. Never restore a contributor's task log as a
checkpoint. A public summary is insufficient to resume a run.

Verify the decision maker's authority and bind their answer to that
checkpoint. One runner may claim the next attempt by conditional update.
Repeated events return the recorded decision. Reconstruct the workspace
from pinned inputs and resume at a step boundary. If a previous attempt
may already have published a change, reconcile it before retrying. Missing
state or an expired decision stops the run and explains what must be redone.

## Coordinating contributions

Use a small deterministic job to process [reservation requests](distributed-contribution-design.md#using-ci-as-the-coordinator).
It needs permission to record grants, never to change source or start a
model. Keep the Git record authoritative across manual and automated
decisions. A successful reservation job says nothing about the quality of
the eventual submission.

## First trial on Salon

Start with a trusted revision of Salon, a clean runner and no model
credentials. Build, run the [first test tier](../../AGENTS.md#build-and-test)
and publish the result. Compare a passing run with a failed check, a
skipped prerequisite and a cancelled job. None of these trials approves a
merge. Run the same cases from a shell without GitHub.

Next, use a stand-in provider to stop at a gate, destroy the runner and
deliver the answer twice. Verify one continuation and one charge against
the test allowance. Run the [hostile submission trials](distributed-contribution-design.md#first-trial)
before enabling verification for forks. Decide where to keep checkpoints,
how long to retain evidence and which runner can provide isolation before
giving any job real credentials.
