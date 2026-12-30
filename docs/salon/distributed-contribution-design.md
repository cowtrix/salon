# Distributed contribution

Design proposal for the [distributed contribution track](roadmap.md#distributed-contribution).
Today, follow [Contributing to Salon](../../CONTRIBUTING.md) to make a change.

A person who wants to help a project should be able to give their coding agent
one prompt, even if they have no particular change in mind.

> Help me contribute to Salon. Set it up, find useful work I can do for
> under $10 and show me your plan. Once I approve it, use Salon to make
> and review the change. Let me see it before you send it.

**A reservation promises that the project will hold some work for someone.
It gives them no authority over the project.** Treat a submission as a
potential attack, even if it comes from a familiar machine with a complete
record of passing checks and independent reviews.

## From a fresh machine to a contribution

1. **Inspect.** Use the [bootstrap workflow](onboarding-design.md) to inspect
   the project and the tools available locally. Obtain Salon from a source
   the contributor trusts. Show the commands, permissions and cost limits
   before running project code or spending tokens. Never resume the project's
   recorded work on the contributor's machine.
2. **Choose.** The project publishes work it is ready to accept. The Desk
   compares the offers with the person's interests, tools and budget. Show
   why the work matters, what else is under way and how to check the result.
   If nothing fits, say so. A roadmap entry alone invites no work.
3. **Reserve.** Show the plan and what the request will make public. On
   approval, request a reservation. Wait for a grant before starting the
   task. If someone else got there first, offer another choice.
4. **Work locally.** The contributor's Salon runs the agreed workflow in a
   separate copy, with its own checks, blind review and spending limit.
   Account for planning and retries too. If Salon cannot enforce the requested
   unit of spend, agree a limit it can enforce before starting.
5. **Submit.** Show the contributor the exact diff, destination and evidence
   to publish. On approval, send the change and a short account of what was
   checked and what remains uncertain. Keep conversations, credentials and
   local logs private.
6. **Receive.** The project decides whether to spend its own resources on
   verification. Its maintainer decides whether to land the verified change.
   The contributor can follow the decision and supply a revision.

Discovery and execution have separate risks. A clone keeps edits apart.
It does nothing to contain a build running with the person's permissions.
Offer the same isolation described below to contributors running unfamiliar
projects. Stop if the required isolation is unavailable.

## What the project offers

Start with small, independent changes. For example, a maintainer could invite
a regression test for a reported fault while keeping the fix with a plan
already in progress. The offer says which behaviour to reproduce, where a
test may go and which builds should fail and pass.

Give each offer a stable key and a revision. Record the base commit, purpose,
allowed paths, prerequisites, acceptance checks and any related goal or plan
step. Publish only offers whose dependencies are ready. The project's own
scheduler must honour reservations too. Withdraw conflicting offers together
when granting one. Start with explicit conflicts and overlapping territories.
Disjoint paths alone cannot establish that two changes are independent.

A reservation covers one revision of an offer. The plan that promises to
finish a [roadmap goal](roadmap.md#claiming-a-goal) keeps that responsibility.
The local [board, SAL-CN-14](concepts/SAL-CN-14-board.md), stays local.

## How far Git alone can take us

Try one ordinary Git remote as the authority. Keep offers and decisions on
a separate branch with one linear history. A separate coordination repository
works too, and lets the project give people access to the queue without
giving them write access to the source. Publish no secrets there.

| Who can write | How to reserve work |
|---|---|
| Trusted team members | Each Salon may propose the next commit on the coordination branch. All writers must be trusted to follow the rules. |
| Maintainers only | A contributor publishes a request on their fork and tells a maintainer where to fetch it. A maintainer's Salon validates the request and publishes the grant. |
| A project running its own Git server | A server hook could reject invalid updates using the identity supplied by the host. This requires project code on the server. |

For the first two arrangements no continuously running Salon service is
required. A request can travel as a Git commit and a submission as a branch
or bundle. Someone still has to introduce an unknown fork. A posted link
works for a first trial. Git alone gives the project no inbox of requests
from every fork, and a public contributor cannot award themselves a place
in the queue. Measure the delay before building an automatic inbox.

### Two machines choose the same work

1. Both read coordination tip A. Each prepares a different child of A
   granting the same offer. Each grant names a contributor, request ID,
   unique grant ID, offer revision and expiry.
2. Publish only if the remote tip is still A. Use an ordinary fast-forward
   push of the direct child to a branch that forbids deletion and rewrites.
   Only one child can win. Git also supports an [explicit expected
   ref value](https://git-scm.com/docs/git-push).
3. On rejection, fetch and reconsider the request against the new state.
   Never automatically rebase a grant. On a lost reply, look up the request
   ID before retrying. A local commit proves nothing about the remote.

Renewal, release, withdrawal and submission follow the same rule. The
project records each decision against the current grant ID. Repeated
requests return the recorded result. A contributor can release early.
Only the project decides expiry by its clock and publishes that decision
before reassignment. A disconnected worker pauses at the agreed deadline
unless it can confirm renewal. No protocol can stop an independent machine
from continuing to work. A late submission cannot displace a newer grant.

Once the project records a submission for review, hold the offer until it
asks for revisions, accepts, or reopens it. A requested revision gets a
fresh deadline. Record the source landing before marking the offer complete.
If publication fails after landing, reconcile against the recorded candidate
and source history before retrying. Never land it twice.

Git orders updates. It does not decide who deserves a grant. Never infer
identity from a commit's author field. For public requests the maintainer
confirms the requester and fork through an agreed channel. Rate-limit
requests and cap outstanding grants per contributor. Keep coordination
operations independent of Git in the engine so another adapter can provide
the same guarantees.

## Using CI as the coordinator

The Git trial leaves a maintainer to collect requests from forks. A project
with [continuous integration](ci-design.md#coordinating-contributions) can
automate that part and keep the same branch, grants and expiry rules.
The contributor needs no write access to either project branch.

For example, an issue comment could request a published offer by key and
revision. GitHub Actions delivers the event to a trusted project workflow.
Read the account identity from the host and accept only a bounded set of
fields. Never pass comment text to a shell or agent. Check the project's
eligibility rules and quotas before granting work.

| Event | Decision recorded by the project |
|---|---|
| Request | Use the event ID to recognise retries. Check availability at the current tip and publish the grant before replying. |
| Renewal or release | Require the current grantee and grant ID. Refuse a stale request even if the same person has reserved the work again. |
| Scheduled expiry | Recheck the deadline against the current record. A delayed job must honour a renewal. |
| Pull request | Match the contributor, grant, offer revision and submission commit. Record it for review without running its code. |
| Landing | Confirm the approved change reached the destination before closing the offer. |

Only the coordination record may change under this job's credentials.
Use a separate repository if the host cannot restrict writes sufficiently.
No model is needed. If CI stops, a maintainer can continue from the same
tip. Replayed events must respect intervening manual decisions.

## Receiving a hostile submission

Suppose a submission fixes the reported fault, changes a build target to
read the maintainer's credentials and supplies a passing test log. Even
running the project's usual test command could execute the new target.
The boundary has to be in place **before the first checkout or build**.

### Inspect without executing

- Accept a bounded request for a specific offer, base and submission commit.
  Use an approved transport and source. Keep incoming objects in a disposable,
  isolated repository outside the server's list. Limit bytes, object counts
  and processing time. Do not follow supplied URLs, initialise submodules,
  run hooks or filters, or load settings from the submission.
- Read the change as data. Compare the complete trees against the agreed
  base, including deletions, renames, modes and file types. For the first
  trial accept only ordinary text files within the offer. Refuse ambiguous
  paths, links, submodules, protected paths and changes to the rules of
  verification. Route changes to builds, dependencies, automation, agent
  instructions or policy through separate maintainer review.
- Export only the proposed source changes from the contributor's run.
  [SAL-CN-1](concepts/SAL-CN-1-address.md) allows two clones to allocate
  the same number. Keep local task addresses local. Refuse incoming
  catalogue, task, workflow and plan-run records in the submitted diff.
  The receiver allocates its own records and links them to the grant.

### Verify under the project's rules

Construct a fresh candidate from the trusted destination tip and the
allowed changes. Do not merge the contributor's history. Show any conflict
for resolution as a new candidate. Pin the installed verifier, policy,
required checks and review instructions independently of the candidate.

Run builds and tests in a fresh disposable environment with bounded CPU,
memory, time and disk. Give it no credentials, network, shared writable
caches, host mounts, agent sockets or access to the coordination branch.
Supply approved dependencies from a trusted read-only snapshot. A missing
dependency blocks verification. Never fall back to the maintainer's machine.

Keep the check runner outside that environment. Record which commands it
started and how they ended. Treat output, generated files and reports as
untrusted data. A successful exit alone cannot show that the intended tests
ran. Include checks held by the receiver and inspect changes to test coverage.
Discard the environment and its artefacts after each run.

Give a fresh, read-only reviewer the project's brief, acceptance criteria
and candidate diff. Withhold the author's reasoning and verdict. Treat
instructions in files and logs as untrusted text. The reviewer cannot
execute commands, spend beyond its allowance, grant permissions or land
work. Show the contributor's account separately after the blind review.

### Running verification in CI

The receiving project can delegate these steps to its own
[CI verifier](ci-design.md#verifying-a-pull-request). Keep the job that
processes reservations separate from the one that admits a submission for
verification. A valid grant cannot authorise a build or spend the project's
model budget.

Record the trusted verifier's run ID and the candidate it examined. Show
contributors which checks failed and whether the project needs a revision.
A green badge from a fork, an uploaded report or a skipped job cannot open
the gate. If a merge queue combines submissions, verify the combined change
and obtain approval for it. If the runner cannot isolate hostile code,
leave the submission waiting for a suitable verifier.

### Bind approval to the change

At the receiving [gate, SAL-CN-10](concepts/SAL-CN-10-gate.md), show the
exact diff, local check results, independent findings and uncertainties.
Record the destination ref and tip, candidate commit, policy version and
verification results with the maintainer's decision. Missing isolation,
failed required checks and out-of-scope changes block landing.

Only the trusted landing process may advance the destination, and only
from the recorded tip to the exact approved candidate. Never fetch a
moving fork branch at approval time. A revision, a changed destination
or a change of policy requires fresh verification and approval. Keep
publishing credentials out of every earlier step. Build release artefacts
afresh from accepted source.

Landing can itself trigger automation. Before enabling contributions,
review what a push to the destination starts. Keep builds isolated there
too. Give a separate publishing job only the permissions it needs, and
never let it run scripts from the change. A malicious change that survives
review could otherwise wait for the first privileged build after merge.

See Git's [receive hooks and object quarantine](https://git-scm.com/docs/git-receive-pack)
and GitHub's [guidance on untrusted checkouts](https://docs.github.com/en/actions/reference/security/secure-use).
Git's quarantine controls admission to an object store. It cannot isolate
the execution of a build.

## First trial

Use two clones, one bare Git remote and a maintainer. Race two requests,
lose a push reply, disconnect the winner and reassign its work. Repeat
with a fork whose owner cannot write either project branch. Record how
often a person had to intervene and how long a contributor waited.

Exercise intake with synthetic submissions before accepting outside work.
Include a forged pass, an attempted policy change, a build that tries to
write a harmless marker outside its environment, and a destination that
moves during approval. Also land one valid change. Check the source history,
the host and the coordination record after each trial.

Repeat with CI collecting requests and verifying changes. Deliver a renewal
twice, interrupt CI while a maintainer reassigns the work, then replay the
old request. Compare the decisions with the manual trial and record how
long contributors waited. Both paths must enforce the same landing rules.

Leave shared spending and live scheduling across machines for later.
First establish whether independent installations can agree on work and
exchange a change without handing one another control of their machines.
