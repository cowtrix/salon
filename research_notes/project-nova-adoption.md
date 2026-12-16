# Bringing an existing project into Salon

Project Nova, 16 December 2026. A proposal following the
[adoption plan](../docs/salon/plans/done/adoption_plan.md). The plan's manual
experiments remain open. This trial took a different route.

## What the first task proved

Nova accepted NOV-TK-1 after independent review. It added the text of
NOV-CN-1 (Observed state) and a link in the index. The old design notes
stayed in place. We reserved the address through the allocator and committed
a heading before the task started. [SAL-CN-1](../docs/salon/concepts/SAL-CN-1-address.md)
explains why the writer could not do this alone.

The docs workflow exercised neither the build nor submodule initialisation.
The .NET checks passed in the main checkout with Unity synchronisation off.
Before calling the core workflow ready, run it in a fresh task checkout and
check the tracked plugins afterwards.

## What Salon can set up without a model

Offer a preview when a person adds a repository. Keep listing a repository
read-only. Apply the proposed files only when the person accepts them.

Include [the scoped ignore rules](../docs/salon/.gitignore) before the first
task. Nova's first run left six local files visible beside its shared records.
Check effective Git behaviour even if the repository already has ignore rules.

- Local logs, locks, task state, plan run state and boards should be ignored.
- Task summaries and outcomes, plan run summaries, the catalogue and project
  documents should remain available to Git.
- Show conflicting rules and already tracked local files. Preserve existing
  rules and leave the index alone. A second preview should offer no change
  once the checks pass.

## Who keeps the migration moving

On 16 December 2026 the person described the Desk as "the architect, the
orchestrator, the manager of work". The Desk can stand in during early trials.
The longer-term proposal is a persistent migration Specialist, following the
[scopes plan](../docs/salon/plans/SAL-PL-44-scopes.md).

The Desk can draft Nova's migration Specialist independently. A person approves
landing the definition through the usual gate. Adding Nova to Salon
shows the definition without starting a survey or spending tokens. The person
activates the Specialist explicitly on the machine doing the migration.

If the Specialist discovers another relevant source within its scope, it can
listen for changes there immediately on this machine. To make that listener
a default for Nova, submit the definition change through the usual approval gate.

The Desk agrees the goal with the person, sets a recurring spending cap and
settles conflicts with other work. The Specialist keeps track of the migration
across tasks and plans. It can read across the project to understand a term
while dispatching writers only within the documentation territory it was given.
It brings questions about architecture or wider authority back to the Desk.

Migration tests a distinction that a folder alone cannot express. A networking
Specialist and a migration Specialist might both read the same projection code.
Their goals differ. The former owns a system. The latter works towards an
agreed state of the project's documentation.

The Specialist can keep working observations in its own local notes, as the
Desk does. For example, a suspected change in terminology can stay in a note
while it checks the sources. Once verified, propose the clarification in the
relevant concept for human approval.

Keep a shared migration plan in Git. Record each source, the revision examined,
the claims carried over, their destination addresses, open questions and next
steps so anyone can continue without the Specialist's conversation. On a task outcome,
an answer or a change to a relevant source, the Specialist reviews what remains
and chooses the next useful conversion. An unanswered question need only block
the claims that depend on it. When every agreed source is covered or explicitly
deferred, report the gaps to the Desk. The Specialist stays available for
later changes until the person chooses Archive and confirms in the modal.
Running work blocks archival. Deferred steps stay in the plan without needing
reassignment to the Desk.

## What the migration Specialist looks for

Start with one area the person wants to work on. Read the project's own
instructions, design notes, implementation and tests. Show a short list of
claims with source links. A single document can contain several kinds of claim.

| What the source says | Where it belongs |
| --- | --- |
| A term has a stable meaning in the running system | A concept in the project's own words |
| A person needs instructions to perform a recurring operation | A manual entry |
| A decision explains why the project works this way | Design rationale with its date and source |
| Work remains and the intended result is agreed | A plan step with territory, dependencies and a way to check it |
| Alternatives remain open or sources disagree | A question for the owner before scheduling work |
| A change was already built | Historical evidence, with its original attribution |

For example, Nova's observation-driven channels notes discuss a retention
watermark. The current remembered-reading tests demonstrate a frozen copy.
Document what a remembered reading means in NOV-CN-1. Ask whether there is
still a need for a watermark before turning the old proposal into work.

## One conversion at a time

1. The Specialist selects a source, a target and the claims to carry across. Link
   an existing concept where one already covers the term. Dispatch the docs task
   independently within the authority delegated by the Desk.
2. The workflow determines the kind of address the Specialist can request.
   For a new concept, the docs workflow allows a CN request. The driver reserves
   it through the main checkout's catalogue and records it against the task.
   Give the writer that address and its permitted path. A retry keeps the address.
3. Keep the source intact. Link back to it and identify which subject the
   new document now covers. Preserve partial progress and unresolved choices.
4. For a plan, run `salon plan check` on the addressed draft. Have a second
   reader compare the meaning, omissions and status against the sources.
   A person approves landing the conversion. Approval to run the plan is separate.
