# Agent Council: Multi-Agent Workflow Spec

Nov 23, 2026 · @Sean Finnegan

## Purpose and scope

The council turns one user request into a reviewed, tested change. The work runs in strict sequence: **Plan → Implement → Test → Review**. Each role sees only what it needs, and every handoff is a file on disk.

Two ideas carry the design:

- **The plan document is the contract.** Implementer, Tester and Manager all work from it. Its acceptance criteria are what "done" means.
- **Separate contexts keep the review honest.** No role grades its own work. The Manager reviews the result without having watched it being built.

Use the council for multi-file features, refactors and anything risky. For a one-line fix it is overhead; the Planner can say so and hand off directly (see Open questions).

## Roles at a glance

The Planner is the only role the user talks to; it also runs the pipeline. The Manager runs on the strongest model because it makes the routing decisions.

| Role | Runs as | Model | Sees | Produces | Must not |
| --- | --- | --- | --- | --- | --- |
| Planner | Main session (`claude --agent council-planner`) | User's choice (Opus recommended) | The conversation, Explorer reports, Clarifier questions, Manager verdicts | `plan.md`; dispatches the other roles | Edit source or test files |
| Explorer | Subagent of the Planner, on demand | Sonnet or Haiku | The codebase, read-only | Findings reports | Edit anything |
| Clarifier | Subagent of the Planner, on each plan draft | Sonnet | `plan.md` only | `clarifier-questions.md` | Read anything but the plan; propose designs |
| Implementer | Subagent | Sonnet | `plan.md`, the codebase | Code changes, `implementation-notes.md` | Edit test files |
| Tester | Subagent; gets the plan with the Implementer, tests after the build | Sonnet | `plan.md`, the changed files' public interfaces | Test files, `test-report.md` | Edit source files |
| Manager | Subagent, last | Opus, high effort | The request, `diff.patch`, `test-report.md`; the plan only in its second pass | `review.md` with a verdict | Edit anything |

## Workflow and sequencing

```mermaid
flowchart LR
  subgraph planning["Planning loop"]
    P["Planner<br/>talks to user"] -- draft --> C["Clarifier<br/>cold read"]
    C -- questions --> P
  end
  subgraph build["Build loop"]
    I["Implementer<br/>writes code"] -- build --> T["Tester<br/>verifies build"]
    T -- tests fail --> I
  end
  P -- plan.md --> I
  P -- plan.md --> T
  T -- all pass --> M["Manager<br/>Opus review"]
  M -- approve --> A["Approved<br/>user merges"]
  M -- revise --> I
  M -- clarify plan --> P
  I -- plan blocker --> P
```

Work moves left to right, and every loop returns to the role that owns the fix.

1. **Planning loop.** The Planner works the design out with the user, using Explorers as needed. Alongside that conversation, it sends each draft of `plan.md` to a fresh Clarifier for a cold read and folds the answers back in. The loop ends when the Clarifier has no blocking questions and any `after-plan` checkpoint is signed off.
2. **Handoff.** The final plan goes to the Implementer and the Tester at the same time. The Implementer starts building. The Tester drafts a test plan from the plan alone: the cases for each acceptance criterion, with no test code yet.
3. **Build loop.** When the Implementer hands off, the Tester writes and runs the tests against the real code. Failures go back to the Implementer, and the loop repeats until every test passes. A safety limit of 3 rounds escalates to the user rather than looping forever.
4. **Review.** With all tests passing, the Manager reviews the result and returns a verdict (see below).

Checkpoints declared in the plan pause the pipeline between any two steps for user approval.

## The plan document

The Planner writes `plan.md` from this template and does not dispatch the Implementer until every section is filled or marked N/A. Three sections do extra work:

- **Interfaces** fixes the public signatures up front, so the Tester can write tests against them without reading implementation internals.
- **Acceptance criteria** are numbered (`AC-1`, `AC-2`…). Every test cites one, and the Manager checks each one.
- **Checkpoints** is where the Planner decides when the user must approve. A low-risk change might need only `before-merge`. A schema migration might need `after-plan` and `before-merge`.

```markdown
# Plan: <title>   (version 1)

## Request
<the user's request, verbatim>

## Goal and non-goals

## Context
<Explorer findings: relevant files, existing patterns, constraints>

## Design

## Interfaces
<new or changed public signatures, with expected behaviour>

## Tasks
1. <ordered implementation steps>

## Acceptance criteria
- AC-1: <observable, testable statement>

## Test strategy
<what to test, where test files live, what is out of scope>

## Risk and checkpoints
Risk: low | medium | high
Checkpoints: [after-plan, after-implement, after-test, before-merge]

## Loop limits
<only if overriding the defaults in config.json>

## Open questions
```

If the plan changes after implementation starts, the Planner bumps the version and adds a one-line changelog at the top, so later roles can see what moved.

## Agent specifications

### Planner (and orchestrator)

- **Job:** talk to the user until the request is clear, then write `plan.md`. Afterwards, dispatch each role in order, honour checkpoints and act on Manager verdicts.
- **Explorer:** spawns `council-explorer` subagents as needed to map the codebase. Their reports go into the plan's Context section.
- **Writes only** under `.council/`. It never edits source or tests, so it cannot quietly "fix" things around the pipeline.
- **After a CLARIFY\_PLAN verdict:** amends the plan (new version), asks the user if the question is theirs to answer, then restarts from Implement.

### Explorer

- **Job:** answer a specific question about the codebase ("where is auth middleware registered, and what pattern do handlers follow?").
- **Output:** a short report with file paths and line references, saved as `explorer-<topic>.md`.
- **Tools:** read-only (`Read`, `Grep`, `Glob`).

### Clarifier

- **Job:** cold-read each draft of the plan while the Planner works with the user. It sees only `plan.md`: not the conversation, and no Explorer reports beyond what the plan quotes.
- **Question it answers:** "What would I need to ask before I could build this?" It lists ambiguities, missing decisions, undefined terms and acceptance criteria it couldn't test.
- **Output:** `clarifier-questions.md`, or an explicit "no blocking questions". It doesn't propose designs; that stays with the Planner.
- **Loop:** the Planner answers each question in a new plan version, or asks the user. After 2 rounds with blocking questions still open, the pipeline escalates.
- **Tools and model:** `Read` only, pointed at the plan file. Sonnet is enough: the value is a reader with no context, not a smarter one.

### Implementer

- **Job:** carry out the plan's Tasks so the Interfaces and acceptance criteria hold.
- **Output:** code changes plus `implementation-notes.md`: what was done, any deviations, anything the Tester should know.
- **Plan blockers:** if the plan cannot work as written, it stops and writes a blocker note instead of improvising. The Planner resolves it.
- **Test disputes:** in a fix round, if it believes a failing test contradicts the plan, it records a dispute instead of working around the test. The Manager rules on disputes.

### Tester

- **Drafts a test plan first** from the plan alone, while the Implementer works: the cases for each acceptance criterion. It writes and runs the tests once the Implementer hands off, so the new code exists to import and call.
- **Spec tests first:** one or more tests per acceptance criterion, each citing its `AC-n`. Expected behaviour comes from the plan, not from reading the implementation. It may read signatures and public interfaces only.
- **Edge-case tests second:** boundaries, errors and empty inputs implied by the Interfaces section.
- **Output:** test files plus `test-report.md` listing pass or fail per AC. It never edits source to make a test pass.

### Manager

- **Model:** Opus at high effort; this is the one role where the extra judgement pays for itself.
- **Pass 1, blind:** reads only the user's request, `diff.patch` and `test-report.md`. Does the change do what was asked? What could it break? Are the tests meaningful, or only present?
- **Pass 2, attribution:** reads `plan.md` and the implementation notes to work out whether each problem comes from the code, the tests or the plan.
- **Output:** `review.md` with a verdict, a risk rating and findings, each finding tagged with the role that owns the fix. It also rules on any test disputes.

## Manager verdicts and feedback loops

The Manager returns exactly one of four verdicts, and the Planner routes on it.

| Verdict | When | Routed to | What happens next |
| --- | --- | --- | --- |
| APPROVE | Change meets the request; risk is acceptable | Planner | `before-merge` checkpoint with the user, or done |
| REVISE | Defects in code or tests; the plan is sound | Implementer (findings for the Tester go along) | Implement → Test → Review again |
| CLARIFY\_PLAN | Plan is ambiguous, wrong, or has drifted from the request | Planner | New plan version; user consulted if needed; restart from Implement |
| ESCALATE | Risk too high, conflicting requirements, or loop limits hit | User | Pipeline stops with a summary |

The Tester-to-Implementer loop runs inside the Test phase and does not need the Manager: failing tests go straight back for fixes.

**Default loop limits** (set in `config.json`; a plan may override them):

- Test-fix rounds per cycle: 3
- Review cycles (REVISE verdicts): 2
- Plan versions after implementation starts: 2

Hitting any limit is an automatic ESCALATE. This stops agents from looping forever on a problem only the user can settle.

## Long-running runs

A large request runs as a series of slices under one master plan. Each slice goes through the full council loop and ends in a commit, so one plan drives many loops. A short request is simply a run with one slice and no master plan.

```mermaid
flowchart LR
  MP["Master plan<br/>goal + slices"] --> PS["Plan slice<br/>with Clarifier"]
  PS --> BL["Build loop<br/>build + test"] --> SR["Slice review<br/>Manager"] --> CM["Commit<br/>suite green"]
  SR -- appends --> L[("ledger.md<br/>run memory")]
  L -- read first --> PS
  CM -- next slice --> PS
  CM -- at a milestone --> MR["Milestone review<br/>cumulative diff"]
  MR -- "drift: revise master plan" --> MP
  MR -- after last slice --> D["Done<br/>user merges"]
```

The inner loops from the first diagram run inside each slice. The ledger, highlighted, is how one slice's lessons reach the next.

### Structure

- **Two levels only.** Master plan, then slices. If a slice proves too big, the Planner splits it into more slices at the same level, never into sub-slices. Depth stays predictable.
- **Plan each slice just before it runs.** The master plan fixes what is expensive to change: slice boundaries, shared interfaces, order and milestones. Each slice plan is written just before that slice runs, from the master plan and the ledger, then cold-read by the Clarifier. Plans for later slices never go stale because they don't exist yet.
- **One commit per slice.** Each run works on its own branch. A slice is committed after its APPROVE, with the full test suite passing, so every commit leaves the codebase working. A slice that fails badly is reverted to the previous slice's commit and re-planned.
- **Interface changes trigger re-planning.** If a slice changes an interface listed in the master plan, every slice that depends on it is re-planned before it runs.

### Reviews at two levels

| Review | When | Reads | Catches |
| --- | --- | --- | --- |
| Slice review | End of every slice | The slice's goal, its diff, its test report; the slice plan in pass 2 | Defects in this slice |
| Milestone review | Each milestone, and after the last slice | The original request, the cumulative diff since the run began, the ledger | Drift: slices that are each fine but together have wandered off the request |

Both use the same four verdicts. A CLARIFY\_PLAN from a milestone review means the master plan itself needs revising.

### The ledger

Every slice starts with a clean context, so `ledger.md` is the only memory a slice inherits beyond its plans. The Manager appends to it after each slice review. The Planner trims it at each milestone, keeping it short enough to read in full before every slice plan. Each entry is tagged with its slice number.

### Templates

The master plan:

```markdown
# Master plan: <title>   (version 1)

## Request
<the user's request, verbatim>

## Goal and non-goals

## Overall acceptance criteria
- M-AC-1: <observable, testable statement>

## Shared interfaces
<contracts between slices; changing one re-plans every slice that depends on it>

## Slices
| # | Slice | Depends on | Milestone | Checkpoint |
|---|-------|------------|-----------|------------|
| 1 | <one line> | none | M1 | none |

## Milestones
- M1: <what works end to end once this milestone is reached>

## Budget
<token or wall-clock limit for the whole run>
```

A slice plan uses the plan template above, with a header that ties it to the run:

```markdown
# Slice 3 of 8: <title>   (version 1)
Master plan: version 2
Ledger read up to: [S2]
Shared interfaces touched: <names, or none>
```

The ledger:

```markdown
# Ledger: <run>

## Decisions
- [S3] <what was chosen, and why>

## Deviations from the plan
- [S4] <what changed from the slice plan, and why>

## Interfaces as built
- [S2] <signature and location; how it differs from the master plan, if it does>

## Known debt
- [S2] <shortcut taken, and which later slice should fix it>
```

### Risks specific to long runs

- **Cost and time grow with every slice.** The run stops at its budget and escalates with a summary. Each milestone also produces a short progress summary, so the user can stop a run early.
- **Checkpoint fatigue.** If the user has to approve every slice, they stop reading carefully. The master plan puts checkpoints at milestones and risky slices only.

## Guardrails

- **Write scopes are enforced, not requested.** A `PreToolUse` hook on `Edit|Write` checks each path against the role's allowed globs. The Implementer is blocked from test paths, the Tester from source paths, and the Planner from everything outside `.council/`. A hook that exits with code 2 blocks the call.
- **A backstop for Bash.** Hooks on `Edit|Write` don't catch a shell command that writes files. After each phase, the orchestrator runs `git diff --name-only` and rejects the phase if a role touched paths outside its scope.
- **No silent test weakening.** The orchestrator flags newly added skip or xfail markers, and deleted assertions, for the Manager's review.
- **Read-only roles get read-only tools.** The Explorer, Clarifier and Manager get only `Read`, `Grep` and `Glob`. The Manager receives the diff as a file, so it doesn't need Bash.
- **Files are the only channel.** Roles never see each other's transcripts. Every handoff is a file in the run folder, which also leaves an audit trail.
- **Humans merge.** No role commits to the main branch or pushes. The final step is always a person.

## Implementing in Claude Code

Everything above maps onto project subagents, a hook script and a run folder. Running the Planner as the main thread with `--agent` lets it restrict which subagents it may spawn.

```
.claude/
  agents/
    council-planner.md       # main thread: claude --agent council-planner
    council-explorer.md
    council-clarifier.md
    council-implementer.md
    council-tester.md
    council-manager.md
  hooks/
    guard-writes.sh          # <role> arg; exits 2 on an out-of-scope path
.council/
  config.json                # test globs, source globs, loop limits, budgets, default checkpoints
  runs/<run-id>/             # one git branch per run
    state.json               # current slice, phase, round counters, plan versions, budget used
    request.md
    master-plan.md           # multi-slice runs only
    ledger.md
    explorer-<topic>.md
    milestone-<m>-review.md
    slices/<n>/
      plan.md                # plan.v2.md etc. on revision
      clarifier-questions.md
      implementation-notes.md
      diff.patch
      test-report.md
      review.md
```

**Planner frontmatter** — `Agent(...)` limits which subagents it can start:

```yaml
---
name: council-planner
description: Talks with the user, writes the council plan and runs the pipeline.
tools: Agent(council-explorer, council-clarifier, council-implementer, council-tester, council-manager), Read, Grep, Glob, Write, Bash
hooks:
  PreToolUse:
    - matcher: "Edit|Write"
      hooks:
        - type: command
          command: ".claude/hooks/guard-writes.sh planner"
---
```

**Implementer frontmatter** — the Tester's is the same with `tester` as the hook argument:

```yaml
---
name: council-implementer
description: Implements an approved council plan. Never edits tests.
tools: Read, Grep, Glob, Edit, Write, Bash
model: sonnet
hooks:
  PreToolUse:
    - matcher: "Edit|Write"
      hooks:
        - type: command
          command: ".claude/hooks/guard-writes.sh implementer"
---
```

**Manager frontmatter** — no `Agent` in its tools, so it cannot delegate:

```yaml
---
name: council-manager
description: Zero-context reviewer. Use after tests pass to judge risk and fit to the request.
tools: Read, Grep, Glob
model: opus
effort: high
---
```

Notes for the implementing agent:

- Frontmatter hooks only run once the project folder is trusted. Until then, the agents run without their guards.
- Leave `Agent` out of the Explorer's, Clarifier's, Implementer's and Tester's tools, so only the Planner delegates.
- Each agent's body (its system prompt) should restate its inputs, outputs and "must not" rules from the Agent specifications section.

## Definition of done

- [ ] Six agent files in `.claude/agents/` matching the specifications and frontmatter above
- [ ] `guard-writes.sh` enforces each role's scope from `config.json`, with tests of its own
- [ ] The Planner creates a run folder and `state.json`, and advances phases in order
- [ ] Post-phase `git diff` scope check and skip-marker detection work
- [ ] Loop limits trigger ESCALATE with a readable summary for the user
- [ ] Checkpoints declared in a plan pause the pipeline for user approval
- [ ] Multi-slice runs: one branch per run, one commit per approved slice, the ledger updated after every slice, and milestone reviews on the cumulative diff
- [ ] A failed slice reverts to the previous slice's commit, and the budget limit stops a run with a summary
- [ ] One end-to-end dry run on a small feature reaches APPROVE, and one forced failure reaches ESCALATE
- [ ] One three-slice dry run passes a milestone review

## Open questions

- Should a deterministic script run the pipeline instead of the Planner? In long runs the Planner's context grows with every slice, and it receives verdicts on its own plans.
- Should the Manager read `CLAUDE.md` for project conventions, or set `omitClaudeMd: true` and stay fully blind?
- Fast path: may the Planner skip the Tester, or the whole council, for changes it rates trivial?
- Later: run slices with no dependencies on each other in parallel?

Sources: [Claude Code subagents documentation](https://code.claude.com/docs/en/sub-agents)
