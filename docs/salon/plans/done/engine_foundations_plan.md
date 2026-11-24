# Engine foundations

## Goal

A headless engine that takes a workflow written as data, refuses it if it breaks an invariant,
and runs it deterministically against a scripted fake provider, recording everything in an
event log from which the run can be resumed and summarised.

At the end of this plan `salon run` can execute the two built-in workflows end to end in a real
git repository, with no model involved. Both are an executor, driver-run checks, an independent
reviewer and a human gate; one of them adds retry loops. That is the base the Claude Code adapter, the web UI and salon's own dogfooding
stage 1 are built on.

Design background: `docs/salon/design.md` sections 1, 5, 8, 11 and 12.

## Not in this plan

Each of these gets its own plan:

- the Claude Code adapter
- `Salon.Host` and the Blazor UI
- boards and spawn rights (design sections 9 and 10), and invariants 7 to 10
- triage and the workflow designer
- model profiles in the provider contract (design section 4); they arrive with the Claude Code
  adapter
- reading and updating plan documents from a run
- read-scope isolation (building a restricted view of the repository for a step)

## Design

### Solution layout

```
Salon.slnx
global.json                     pins the .NET 10 SDK
Directory.Build.props           net10.0, nullable, warnings as errors
Directory.Packages.props        central package versions
src/
  Salon.Core/                   model, validator, events, state fold. No I/O.
  Salon.Providers.Abstractions/ adapter contract. References Salon.Core only.
  Salon.Providers.Fake/         scripted provider
  Salon.Engine/                 driver, event store, git, check runner, summary writer
  Salon.Cli/                    the `salon` command
tests/
  Salon.Core.Tests/
  Salon.Engine.Tests/
```

Reference rules: `Salon.Core` references no other project. `Salon.Engine` references Core and
Providers.Abstractions, never a concrete provider. Only `Salon.Cli` references
`Salon.Providers.Fake`.

### Workflow model

A workflow is an ordered list of steps plus the loops that connect them.

```
Workflow   { Id, Steps[], Loops[] }
Step       { Id, Kind, Role, Model, Inputs[], WriteScope[], Verifies[], Checks[] }
Kind       Author | Verify | Check | HumanGate
Model      a role level: "cheap" | "strong" | "verifier", never a concrete model name
WriteScope glob patterns relative to the repository root; empty means read-only
Verifies   ids of the Author steps a Verify step judges
Checks     on a Check step: names of commands defined in salon.json
Loop       { From, BackTo, Limit }   when step From fails, return to BackTo, at most Limit times
```

- `Author` and `Verify` steps are run by a provider. `Check` steps are commands the driver
  runs itself. `HumanGate` steps pause the run for a decision.
- Serialised as JSON with `System.Text.Json`. Writing fills in every field, so a hand-written
  workflow gains its defaulted fields on the first write; after that, reading and writing give
  the same text.
- Workflow and step ids are 1 to 48 letters, digits, `-` or `_`. They become file and branch
  names. Run ids follow the same rule up to 80 characters.
- Role level to concrete model is resolved from configuration at run time and recorded in the
  event log, so a past run shows which model actually ran.
- Each loop has its own counter, which is never reset within a run. A step is the `From` of at
  most one loop.

### Configuration

`docs/salon/salon.json`, read from the repository the run is started in:

```
{
  "schemaVersion": 1,
  "models":  { "cheap": "<model>", "strong": "<model>", "verifier": "<model>" },
  "checks":  { "build": "<command line>", "test": "<command line>" },
  "protectedPaths": [ "<glob>", ... ],
  "budget":  <total tokens, input plus output, per run>
}
```

- The record and its defaults live in `Salon.Core`; reading the file is `Salon.Engine`'s job.
- `protectedPaths` adds to the built-in list (`docs/salon/salon.json`,
  `docs/salon/workflows/**`, `docs/salon/roles/**`, `docs/salon/runs/**`); it cannot remove
  from it.
- `salon run` refuses to start if the file is missing, if a model level a step uses is not
  mapped, or if a `Check` step names a check that is not defined. `salon validate` needs no
  file and uses the built-in protected paths.
- `--budget` overrides `budget` for one run. A budget of zero means no limit.
- A run keeps the model mapping it started with. On resume, the rest of the file is read
  again and the workflow is re-validated against it.

### Validator

A pure function from a workflow and a policy to a list of violations. Each violation has a
stable code, the step it concerns, and a message. A workflow with any violation does not run.

| Code | Rule | Design invariant |
|---|---|---|
| `SAL001` | Every `Author` step with a non-empty write scope is named in the `Verifies` of a later `Verify` step | 1 |
| `SAL002` | A `Verify` step's model level differs from that of every step it verifies | 2 |
| `SAL003` | No `Author` step's write scope overlaps a protected path from the policy | 3 |
| `SAL004` | A `Verify` step has an empty write scope | 3 |
| `SAL005` | At least one `Check` step runs between an `Author` step and the `Verify` step that judges it | 4 |
| `SAL006` | Every loop has a limit of at least 1 | 5 |
| `SAL007` | The last step is a `HumanGate` | 6 |
| `SAL008` | Structural: ids are safe names; unique step ids; a `Check` step names at least one check; `Verifies` and `Inputs` refer to existing earlier steps; a loop's `BackTo` is strictly before its `From`; no two loops share a `From`; a loop's `From` is not a `HumanGate` | (none) |

When a workflow has structural violations, only those are returned: the other rules assume
references resolve.

Overlap in `SAL003` is decided conservatively on literal prefixes. A pattern's prefix is its
path segments before the first segment containing a wildcard. Two patterns overlap when one
prefix is a segment-wise prefix of the other. So `src/**` does not overlap
`docs/salon/workflows/**`, while `**`, `docs/**` and `docs/salon/salon.json` all overlap a
protected path.

Model levels stand in for concrete models at validation time. Before starting, the driver
re-checks `SAL002` against the resolved models: it refuses to run if a `Verify` step and any
step it verifies resolve to the same concrete model. Two levels sharing a model is otherwise
allowed.

### Events and state

- Everything that happens in a run is an event: run started, step started, agent output,
  file changed, usage reported, step finished, scope violation, check result, loop iteration,
  escalation, gate opened, gate decided, budget exceeded, run finished.
- Events are immutable records with a sequence number and a timestamp supplied by the caller
  (Core never reads the clock).
- `RunState` is a fold over events: `RunState.Apply(event)` returns the next state. Driver
  decisions are a pure function of `RunState` and the workflow: given the state, what happens
  next.
- The event store appends one JSON object per line to `events.jsonl` and flushes each write.
  A truncated last line (crash mid-write) is ignored on read.

### Provider contract

```
IAgentProvider
  Capabilities                       flags: restricts tools, structured output, resume, sandbox
  RunStepAsync(StepRequest, CancellationToken) -> IAsyncEnumerable<AgentEvent>

StepRequest   { RunId, StepId, Attempt, Role, Prompt, Model, WorkingDirectory, WriteScope, Inputs }
AgentEvent    Text | ToolCall | FileChanged | Usage | Finished(result, succeeded)
```

The contract carries nothing specific to any provider. `Attempt` starts at 1 and is computed
from `RunState`, so it survives a restart. Re-running an attempt that was interrupted reuses
its number and does not count against a loop limit.

### Fake provider

Driven by a script file: for each step id, and for each attempt number in the request, the files to
write (path and content), the usage to report, and the result. It can be scripted to
misbehave: write outside its scope, fail a set number of times before succeeding, report
large usage, or throw.

### Driver

For each run:

1. Load `salon.json`. Validate the workflow. Resolve model levels. Create
   `docs/salon/runs/<run-id>/` in the main checkout and a run branch `salon/<run-id>` at the
   current HEAD. Prune stale worktrees and remove any left behind by this run.
2. For an `Author` or `Verify` step: append a step-started event carrying the run branch's
   current commit; create a detached git worktree at that commit, outside the repository; call
   the provider; append its events.
3. After the provider finishes, list every changed and untracked file in the worktree with
   `git status --porcelain=v1 -z --untracked-files=all --no-renames`. A path outside the step's
   write scope, or matching a protected path whatever the scope says, is a scope violation:
   the step fails and none of its changes are kept.
4. If the step is in scope and succeeded, commit its changes in the worktree with a fixed
   salon identity and move the run branch to that commit. Then append the step-finished event,
   carrying the commit id. A successful step with no changes makes no commit. Remove the
   worktree.
5. For a `Check` step: run the named commands in order in a detached worktree at the run branch
   head; record exit code and output. The first non-zero exit fails the step and later
   commands are not run.
6. On failure, follow the loop for that step if one exists and its limit is not used up;
   otherwise escalate: the run stops in the `Escalated` state.
7. For a `HumanGate`: record the gate as open and stop. `salon decide` records the decision and
   the run ends `Approved` or `Rejected`.
8. Before each provider call, compare accumulated usage (total tokens) with the run budget;
   stop in `BudgetExceeded` if it is spent.
9. On finish, escalation, budget stop, and again after a gate decision, write `summary.md`.

The driver never merges into the branch the user was on. The run branch is the output.

Safeguards on the run branch and worktrees:

- Each worktree's git directory is recorded when it is created, and every later git call names
  it explicitly. Nothing an agent writes inside the worktree, including its `.git` file, can
  point those calls at another repository or branch.
- The run branch only moves by compare-and-swap from the commit the driver expects. If anything
  else has moved it, the run stops with an error and the branch is left as found.
- A run whose branch is checked out in the main checkout is not continued.
- Worktrees live under the temp directory, keyed by repository and run id.

Starting the driver on an existing run folder replays `events.jsonl` into `RunState` and
continues from there. Because step-finished is written only after the commit, a finished step
is always committed. A step that had started but not finished is run again: the run branch is
first moved back to the commit recorded in its step-started event, and a fresh worktree is
created there.

### Summary

`summary.md` is generated from the event log alone, with front matter (run id, times, workflow
id, outcome, total usage) and a body listing the steps with model, attempts, result, checks,
scope violations and gate decisions. Same log in, same file out.

### CLI

```
salon validate <workflow.json>
salon run <workflow> --provider fake --script <script.json> [--budget <tokens>]
salon decide <run-id> approve|reject
salon resume <run-id>
```

`run.json` in the run folder records the provider name and options, so `decide` and `resume`
can rebuild the provider.

`<workflow>` is the name of a built-in template (`direct`, `reviewed`) or a path to a workflow
file.

Exit codes: 0 when the run reaches a gate or is decided; 1 for an invalid workflow or bad
arguments; 2 escalated; 3 budget exceeded; 4 any other failure (configuration, git, files).

### Built-in workflows

Two templates ship as JSON embedded in `Salon.Engine` and must pass the validator. In both,
the Author's write scope is `src/**` and `tests/**`, and the Check step names the checks
`build` and `test`.

- `direct`: Author, Check, Verify, HumanGate. The simplest shape the invariants allow.
- `reviewed`: the same steps, with a loop from Check back to Author (limit 2) and a loop from
  Verify back to Author (limit 2).

The design document's "tier 0: one executor, driver runs checks" has no Verify step, which
`SAL001` forbids. See Decisions.

## Steps

### A. Skeleton

- [x] A1. Solution, `global.json`, `Directory.Build.props`, `Directory.Packages.props` and the
      seven projects exist with the reference rules above. `dotnet build` succeeds with no
      warnings.
- [x] A2. An architecture test fails `dotnet test` if `Salon.Core` references another project,
      or if `Salon.Engine` references a concrete provider project. A second test scans the IL of
      `Salon.Core.dll` and fails on any use of `System.IO.File`, `Directory`, `FileStream` or
      `Path.GetTempPath`, anything in `System.Net`, `System.Diagnostics.Process`,
      `Environment.GetEnvironmentVariable`, or the `Now`/`UtcNow` members of `DateTime` and
      `DateTimeOffset`. The scan is shown to work by a test that runs it over a fixture
      assembly containing one such call.
- [x] A3. `dotnet test` runs both test projects and passes.

### B. Workflow model and validator

- [x] B1. The workflow records exist in `Salon.Core` and round-trip through JSON; a test
      asserts a parsed-then-serialised workflow equals the original.
- [x] B2. The validator returns violations `SAL001` to `SAL008`. For each code there is a test
      with a workflow that breaks only that rule and yields exactly that code, plus a test that
      a valid workflow yields none.
- [x] B3. The `direct` and `reviewed` templates are embedded resources of `Salon.Engine`; a
      test loads each and asserts the validator returns no violations.
- [x] B4. The configuration record, its built-in protected paths and the overlap function
      exist in `Salon.Core`. Tests cover the overlap examples given under the validator table.

### C. Events and state

- [x] C1. The event types exist in `Salon.Core` and round-trip through JSON, one object per
      line.
- [x] C2. `RunState.Apply` exists. A test folds a recorded event sequence and asserts the
      resulting state (current step, attempt counts, usage total, outcome).
- [x] C3. The next-action function (state and workflow in, action out) exists in `Salon.Core`
      with tests for: next step, loop back, loop limit reached gives escalate, gate open gives
      wait, budget spent gives stop.
- [x] C4. The file event store in `Salon.Engine` appends and reads back events; a test shows a
      truncated final line is ignored and earlier events survive.
- [x] C5. `Salon.Engine` loads `docs/salon/salon.json`. Tests cover: valid file; missing file;
      unmapped model level; `Check` step naming an undefined check. Each failure gives a
      distinct error and no run folder or branch is created.

### D. Provider contract and fake

- [x] D1. `IAgentProvider`, `StepRequest`, `AgentEvent` and the capability flags exist in
      `Salon.Providers.Abstractions`.
- [x] D2. The fake provider reads a script file and, per step and attempt, writes the scripted
      files into the working directory and emits the scripted events. Tests cover: normal
      success, fail-then-succeed, write outside scope, large usage, throw.

### E. Driver

All driver tests run against a temporary git repository created by the test.

- [x] E1. Running `direct` with a well-behaved script ends at an open gate. The run branch
      exists and contains the scripted files in a commit. In the main checkout, HEAD and the
      checked-out branch are unchanged, and `git status --porcelain --untracked-files=all`
      lists nothing outside `docs/salon/runs/`. `git worktree list` shows only the main
      checkout.
- [x] E2. A script that writes outside the step's write scope produces a scope-violation event,
      the step fails, and the run branch does not contain the offending file. Covered for: a
      modified tracked file; a new file; a new file inside a new directory; a path with a
      space in it; and a file inside the write scope that matches a protected path.
      **Accepted by the human, 2026-11-25, wording unchanged.** The first four cases are driven end to end
      (`DriverTests.A_write_outside_the_scope_fails_the_step_and_keeps_nothing`). The fifth is
      only tested at the level of the scope function (`A_protected_path_is_outside_every_scope`),
      because no workflow that passes the validator can have a protected path inside its scope:
      `SAL003` rejects any overlap. The verifier marked this step partial; the human accepted the
      unit-level test for the fifth case.
- [x] E3. `Check` steps run the configured commands in a worktree; a failing command fails the
      step and its output is in the event log.
- [x] E4. In these tests the `test` check is a command that exits 0 only if a file the fake
      writes has given content. Running `reviewed` with a script whose first two attempts
      write failing content and whose third writes passing content shows two iterations of the
      Check loop and ends at the gate. With a script that always writes failing content, the
      run ends `Escalated` and the Author was called exactly three times. A third case shows
      the Verify loop has its own counter: two Check failures followed by two Verify failures
      do not escalate before the Verify limit is used up.
- [x] E5. A run with a budget lower than the scripted token usage ends `BudgetExceeded` and
      makes no provider call after the budget is spent.
- [x] E6. Resume. For each of these stopping points, a test stops the driver there, starts a
      new driver on the same run folder, and the run reaches the same final state and the same
      run-branch tree as an uninterrupted run: after step-started; after the provider's last
      event but before the commit; after the commit but before step-finished; during a second
      attempt of a fail-once script. The fake receives the same attempt number on the re-run.
- [x] E7. Gate: `decide approve` on an open gate ends the run `Approved`; `decide reject` ends
      it `Rejected`. Neither merges anything.
- [x] E8. The driver refuses to start when a `Verify` step and a step it verifies resolve to
      the same concrete model, and starts when two unrelated levels share a model.

### F. Summary and CLI

- [x] F1. The summary writer produces `summary.md` from an event log; a test compares the
      output for a recorded log against an approved file, and asserts two runs over the same
      log are identical.
- [x] F2. `salon validate`, `run`, `decide` and `resume` exist with the exit codes above. A
      test invokes the built CLI against a temporary repository for: valid run to gate, invalid
      workflow, escalation.
- [x] F3. `docs/salon/runs/<run-id>/` produced by a CLI run contains `workflow.json`,
      `events.jsonl` and, once the run stops, `summary.md`. In a test repository carrying a
      copy of this repository's `docs/salon/.gitignore`,
      `git status --porcelain --untracked-files=all` lists exactly one path:
      `docs/salon/runs/<run-id>/summary.md`.

## Stretch

- Per-step and per-model cost breakdown in the summary.
- `salon runs` to list past runs and their outcomes.
- A `--dry-run` that prints the actions the driver would take without calling a provider.
- Running independent `Check` commands in parallel.
- Property-based tests for the state fold (any event prefix replays to the same state as the
  live run had at that point).

## Decisions

- **Every code-changing workflow has a Verify step, including the smallest.** The design
  document's tier 0 ("one executor, driver runs existing checks") conflicts with invariant 1.
  This plan follows the invariant: `direct` includes a Verify step. If a truly unverified tier
  is wanted for trivial edits, that is a change to invariant 1 in `design.md`, decided
  separately, not something the validator quietly allows.
  **Ruled 2026-11-24:** an unverified workflow is allowed for tasks that cannot introduce bad
  behaviour. `design.md` section 4, "Unverified work", proposes how the validator tells
  (`inertPaths`). Not implemented here: `SAL001` still requires a Verify step everywhere.
- **The run branch is the output.** The driver commits accepted steps to `salon/<run-id>` and
  never touches the user's branch. Merging is the human's.
- **Worktrees live outside the repository**, under the user's temp directory, so they never
  appear in `git status` and agents cannot see `docs/salon/runs/`.
- **A failed or out-of-scope step keeps nothing.** Its worktree is discarded whole; there is no
  partial acceptance.
- **Test framework:** xUnit, matching the other .NET projects here.
- **Templates live in `Salon.Engine`, not `Salon.Core`**, because reading an embedded resource
  goes through a stream and Core does no I/O.
- **Invariant 3 is narrowed in this plan.** `SAL003` protects salon's own configuration and run
  state. It does not stop an Author writing tests: the built-in templates give the Author
  `tests/**`. Separating test authorship from implementation belongs to the planning-tier
  workflows, in a later plan.
- **The summary is written but not committed.** `design.md` section 8 says the driver commits
  `summary.md` in the same commit as the change. That cannot hold as written: the change is
  committed step by step on the run branch, and the outcome the summary records (approved or
  rejected) is only known after the gate. Here the driver writes `summary.md` in the main
  checkout and leaves it for the human to commit. Section 8 needs a decision before the driver
  commits summaries.
  **Ruled 2026-11-24:** the summary records the process, not the outcome; the outcome is a
  separate thing. Section 8 is updated. Not implemented here: `SummaryWriter` still writes an
  `outcome` field and rewrites the file after the gate decision, and the driver does not
  commit it to the run branch.
- **Budget is counted in total tokens**, input plus output. Cost in money needs per-model
  prices and comes with the real adapter.
- **Cold read, 2026-11-24.** Before implementation the plan was reviewed by a fresh-context
  agent on a different model. It raised five blocking and seven lesser points, all folded in:
  the configuration file, the meaning of `SAL003` and run-time protection of paths, commit
  ordering for resume, the attempt number in the provider contract, and the `git status`
  options for the scope check.
- **JSON is reflection-based, not source-generated.** The source generator assigns every
  init-only property, so a field missing from a document lost its default value (lists came
  back null, `succeeded` came back false). Found by the first engine test run.
- **Independent verification, 2026-11-24.** A fresh-context, read-only agent on a different
  model checked all 25 steps against the code and ran the build and tests itself. First pass:
  24 verified, E2 partial, and 11 defects outside what the steps asked for. The most serious
  let an agent redirect the driver's commit onto the user's branch by rewriting the worktree's
  `.git` file. Second pass, after fixes: 9 fixed, 2 partly, 4 new low-severity points. All
  were then addressed except those listed under Known gaps. The last round of fixes has
  author-written tests only and has not been independently re-read.

## Known gaps

- Git hooks in the user's repository still run for salon's commits and worktree checkouts.
- The check for "run branch is checked out" looks at the main checkout only, not at other
  worktrees the user may have.
- The conservative overlap test means a configured protected path beginning with a wildcard
  (for example `**/*.pem`) overlaps every scope and rejects every workflow. Protected paths
  need a literal first segment until the overlap test is made exact.
- Crash points in the resume tests are simulated by an in-process probe, not by killing the
  process.
- `StepRequest.Prompt` carries only the step's role text. There is no way yet to pass a task
  into a run; that arrives with the real adapter.
- The Core I/O scan reads reference tables for a fixed list of types and members. It is a
  tripwire, not a proof.
