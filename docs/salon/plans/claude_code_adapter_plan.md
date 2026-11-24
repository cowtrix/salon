# Claude Code adapter

## Goal

`salon run direct --provider claude-code --task "<text>"` carries out a real task in a real
repository: Claude Code writes the change in a worktree, the driver runs the checks, a second
Claude model reviews it, and the run stops at the human gate with the change on its run branch.

This is the first plan in which salon does work, and the first step up the dogfooding ladder
(`design.md` section 14).

## Not in this plan

- Model profiles and model selection. Models are still named by role level in `salon.json`.
  That is the next plan.
- The workflow designer and triage. The workflow is chosen by hand.
- A second provider.
- Tools served by salon (`build`, `test` and `script` over MCP), the shell right, and the
  verifier's probe directory. Decided in principle (`design.md` section 5, "Tools salon gives
  agents") and built in the plan after this one, `salon_tools_plan.md`. In this plan agents
  have file tools only, and a verifier can read but not run anything.
- Running a task in the main tree. Every step still runs in a worktree. `design.md`
  section 4, "Where a task runs", records the idea and what it leaves open.
- Long-lived sessions. Every step attempt is one fresh Claude Code session, so compression on
  demand has a place in the contract but nothing calls it yet.
- Boards, spawn rights, the Desk, the GUI.
- OS-level isolation. See "What an agent can do" for the gap this leaves.

## Current state

The engine runs both built-in workflows against the scripted fake provider
(`plans/done/engine_foundations_plan.md`). Three things stand between it and real work:

- No provider launches a real agent.
- A run has no task. `StepRequest.Prompt` carries only the step's role text.
- A retried step is not told why it is being retried, and a Verify step has no view of the
  change beyond the files in its worktree.

Two rulings from 2026-11-24 are also not yet in the code: unverified work on inert paths, and
a run summary that records process, not outcome.

## Design

### Carry-over from the rulings

- **Side-effect-free tasks.** A third built-in workflow, `light`: `implement` (model
  `cheap`) → `check` → `confirm` → `approve`. `confirm` is a `Verify` step on the `strong`
  model whose only question is whether the change is side-effect free. It is given the
  task, the diff, and the author's short account of what it changed. There are no loops: a
  failed check or a refused confirmation escalates to the human. `SAL001` is unchanged,
  because `confirm` verifies `implement`.
  Choosing `light` is done by hand in this plan. The orchestrating agent that makes that
  call, and automatic promotion to `reviewed` when confirmation is refused, arrive with the
  designer.
- **Summary.** The front matter field `outcome` becomes `stopped`, with values `gate`,
  `escalated`, `budget`. The summary is written once, when the run first stops, and is not
  rewritten after a gate decision. When the run stops at its final gate, the driver adds
  `docs/salon/runs/<run-id>/summary.md` to the run branch as one more commit.
- **Outcome.** `salon decide` writes `outcome.md` in the run folder: the decision, when it
  was made, an optional reason (`--reason "<text>"`), where the task ran, and the head commit
  of the change. On approval the driver adds it to the run branch as a further commit. On
  rejection it is written to the main checkout only. `docs/salon/.gitignore` re-includes
  `outcome.md`. The file's format does not assume a run branch, so a main-tree run can use
  it unchanged when those exist.

### Task

- `salon run <workflow> --task "<text>"` or `--task-file <path>`. One of them is required for
  every provider except `fake`, where it is optional.
- The task is recorded in the `RunStarted` event and quoted in the summary.

### Prompts

Prompts are built by the engine, not by the adapter, so every provider receives the same
text. `PromptBuilder` in `Salon.Core` is a pure function of the step, the task and the run
state. A prompt has these parts, in order:

1. The step's role text from the workflow.
2. The task, quoted.
3. For an `Author` step: the write scope, and that anything written outside it discards the
   whole attempt.
4. For an `Author` step on attempt 2 or later: why the last attempt was sent back. That is the
   result of the step the loop came from, and for a failed check, the name of the check and
   the tail of its output.
5. For a `Verify` step: where to find the change (see below), the results of the checks, and
   the form the verdict must take.

A `Verify` step is not shown the author's own account of the work. It gets the task, the diff
and the check results. This is invariant 7 in practice: the verifier judges evidence, not the
author's claims. The built-in templates drop `"inputs": ["implement"]` from the review step.

Check output and diffs are cut to a fixed size, keeping the end of check output and the start
of a diff, with a line saying how much was removed.

### Scratch directory

Each step attempt on a provider gets an empty scratch directory beside its worktree, outside
the repository, removed with the worktree. `StepRequest.ScratchDirectory` names it.

- For a `Verify` step the driver writes `change.diff` there first: the diff from the run's
  base commit to the current head of the run branch.
- A step may write freely in its scratch directory. Nothing there is committed or checked.

This is the answer to the last run's finding that a verifier needs somewhere to experiment
that is not the work under review.

### Provider contract additions

In `Salon.Providers.Abstractions`:

| Addition | Meaning |
|---|---|
| `StepRequest.Kind` | `Author` or `Verify`, as a provider-level enum. The adapter chooses tools from it. |
| `StepRequest.ScratchDirectory` | See above. |
| `StepRequest.CompressAt` | Session size in tokens at which the provider should compress. Null leaves it to the provider. |
| `StepRequest.Timeout` | The adapter stops the agent after this long. |
| `ProviderCapabilities.CompressesSessions` | The provider can compress a session. |
| `AgentSessionCompressed(Trigger, TokensBefore)` | A session was compressed. `Trigger` is `auto` or `requested`. |
| `ISessionCompressor` | Optional interface: `CompressAsync(sessionId)`. Declared for long-lived sessions; nothing in the engine calls it in this plan. |

### Session compression

Background is in `design.md` section 5, "Session compression".

- The driver records each `AgentSessionCompressed` as a `SessionCompressed` event. The summary
  shows a count per step.
- `salon.json` gains `compressAt`, optional. The driver copies it to every step request.
- The Claude Code adapter passes `CompressAt` as `--autocompact <tokens>` and reports
  `CompressesSessions`. Claude Code refuses values under 100,000; the adapter raises a lower
  value to that floor.
- The adapter turns Claude Code's compaction marker in the output stream into
  `AgentSessionCompressed`. The marker's exact shape is not yet confirmed; step C4 records a
  real one first.
- `ISessionCompressor` is implemented by the adapter as "resume the session and send
  `/compact`" only if step C4 shows that works headless. Otherwise the interface stays
  declared and unimplemented, and the plan says so.

### The adapter

A new project, `Salon.Providers.ClaudeCode`, referencing only the abstractions.

One step attempt is one `claude` process, started in the step's worktree:

```
claude -p --output-format stream-json --verbose
       --model <model>
       --permission-mode acceptEdits --permission-prompts none
       --tools <by step kind>
       --add-dir <scratch directory>
       --setting-sources project --strict-mcp-config --disable-slash-commands
       --no-session-persistence
       [--autocompact <tokens>]
       [--json-schema <verdict schema>]        Verify steps only
```

The prompt goes in on standard input, which avoids Windows command-line quoting and length
limits. These flags were tried by hand against Claude Code 2.1.331 on this machine on
2026-11-24, apart from `--autocompact` and `--add-dir`.

- **Why `--setting-sources project`:** the agent should see the repository's own `CLAUDE.md`
  and settings, but not the personal plugins, hooks and instructions of whoever is running
  salon. A run should behave the same on any machine.
- **Tools.** `Author`: Read, Glob, Grep, Edit, Write. `Verify`: Read, Glob, Grep, plus Write
  so it can use its scratch directory. No shell tool for either.
- **Output.** The adapter reads one JSON object per line:

  | Line | Becomes |
  |---|---|
  | `assistant` message, `text` block | `AgentText` |
  | `assistant` message, `tool_use` block | `AgentToolCall`; for Edit and Write also `AgentFileChanged` |
  | compaction marker | `AgentSessionCompressed` |
  | `result` | `AgentUsage`, then `AgentFinished` |
  | anything else | ignored |

- **Tokens.** Input is `input_tokens` plus both cache counts from the `result` line's `usage`;
  output is `output_tokens`.
- **Outcome of an `Author` step.** Succeeded when the `result` line has `is_error` false and
  the process exits with zero.
- **Verdict of a `Verify` step.** The schema asks for `verdict` (`pass` or `fail`) and
  `findings` (a list of strings). The adapter reads them from the `result` line's
  `structured_output`. A missing or malformed verdict is a fail. The findings become the
  step's result text, which is what the author sees if the loop sends it back.
- **Failure.** A process that exits non-zero, produces no `result` line, or outlives its
  timeout ends the step as failed, with the reason and the tail of standard error as the
  result. On timeout or cancellation the adapter kills the whole process tree.
- **Finding `claude`.** The executable is `claude` on the path, or the value of the
  `--claude-path` option. The option exists mainly so tests can point at a stub.

### What an agent can do

In this plan an agent has file tools only and no shell. It cannot build or run tests; the
driver does that in the Check step and feeds failures back through the loop. That is slow
for anything that needs iteration, and it is temporary: the next plan gives agents `build`
and `test` as tools that salon carries out, and a shell right for the tasks that need one.

What this does and does not protect:

- The write-scope check and the discarded worktree protect the repository and the run
  branch, whatever the agent does.
- Claude Code's file tools can be pointed at absolute paths. Whether `--permission-prompts
  none` with `acceptEdits` confines edits to the worktree and scratch directory is checked in
  step C5, and the answer is written into this plan.
- The driver's Check step runs the project's build and tests on agent-written code with the
  user's rights. There is no sandbox on native Windows. This is the open "Windows isolation"
  decision in `design.md` section 7, and this plan does not close it.

### Tests

- **Stream parsing** is tested against transcripts recorded from real sessions, stored as
  fixtures. The parser is a pure function from lines to events.
- **Process handling** is tested with a stub: a small console project, `tests/StubClaude`,
  that replays a transcript, writes the files a script tells it to, and can exit non-zero,
  hang, or print nothing. The adapter is pointed at it with `--claude-path`.
- **Live tests** call the real Claude Code. They run only when the environment variable
  `SALON_LIVE` is `1`, so `dotnet test` stays free and offline by default.

## Alternatives considered

- **The Claude Agent SDK in place of the CLI.** There is no first-party .NET SDK, and the CLI
  is what the user already has installed and signed in. The CLI's stream output gives
  everything the contract needs.
- **Letting the adapter build the prompt.** Each provider would then phrase the task and the
  scope differently, and a difference in results could not be put down to the model.
- **Giving the verifier the author's summary.** Cheaper for the verifier, but it then reviews
  a claim. Withholding it costs some tokens and removes a known way reviews go soft.
- **`--bare` for a clean environment.** It also skips the repository's own `CLAUDE.md` and
  requires an API key, which would lock out subscription sign-in.
- **Reading the verdict from free text.** Fragile. Structured output was confirmed to work.

## Steps

A step is ticked only after independent verification, as in `CLAUDE.md`.

### A. Carry-over from the rulings

- [ ] A1. `salon validate light` prints `valid`. The `confirm` step's prompt contains the
      task, names the diff file, and contains the result text of `implement`; the `review`
      prompt in `reviewed` still does not (B3).
- [ ] A2. Against the fake provider, `light` reaches its gate when `confirm` succeeds, and
      escalates without retrying when `confirm` fails.
- [ ] A3. `summary.md` has `stopped` in place of `outcome`, and contains no trace of the final
      gate decision. A test approves a run and asserts the file's bytes did not change.
- [ ] A4. When a run stops at its final gate, the run branch's last commit adds exactly
      `docs/salon/runs/<run-id>/summary.md`, authored by salon. A run that escalates or
      exceeds its budget has no such commit and its summary is in the main checkout only.
      Resuming or deciding never adds a second summary commit.
- [ ] A5. `salon decide <run-id> approve` writes `outcome.md` and adds it to the run branch
      as one commit after the summary's. `salon decide <run-id> reject --reason "<text>"`
      writes it to the main checkout with the reason and leaves the run branch as it was.
      `git status` in a test repository shows `outcome.md` as untracked, not ignored. A test
      fixes the file's text for both decisions.

### B. Task, prompts and scratch

- [ ] B1. `salon run` accepts `--task` and `--task-file`, rejects both together, and requires
      one for any provider but `fake`. The task appears in `RunStarted` and in the summary.
- [ ] B2. `PromptBuilder` is in `Salon.Core` and passes the no-I/O scan. Tests fix the prompt
      text for: an `Author` first attempt; an `Author` retry after a failed check, including
      the check's name and output tail; an `Author` retry after a failed review, including
      the findings; a `Verify` step.
- [ ] B3. A `Verify` prompt contains the task and check results and does not contain the
      result text of the step it verifies. The built-in templates no longer list `implement`
      as an input of `review`.
- [ ] B4. Long check output and long diffs are cut as designed, with the removed amount
      stated. Tests cover text just under, at and over the limit.
- [ ] B5. Every provider step receives an existing, empty `ScratchDirectory` outside the
      repository and outside its worktree. For a `Verify` step it contains `change.diff`,
      equal to `git diff <base>..<head>`. The directory is gone after the step, including
      after a failed step.
- [ ] B6. A fake-provider script that writes into the scratch directory does not cause a scope
      violation and nothing from it reaches the run branch.

### C. The adapter

- [ ] C1. `Salon.Providers.ClaudeCode` exists and references only
      `Salon.Providers.Abstractions`. An architecture test asserts `Salon.Core` and
      `Salon.Engine` do not reference it.
- [ ] C2. The stream parser turns the two transcripts recorded on 2026-11-24 (an edit, and a
      structured verdict) into the expected event sequences, including token totals.
      Unknown line types and malformed lines are skipped without failing the step.
- [ ] C3. The command line the adapter builds is fixed by tests for an `Author` step, a
      `Verify` step, and a step with `CompressAt` (including a
      value under the floor).
- [ ] C4. A transcript containing a real compaction is recorded and added as a fixture, and
      the parser emits `AgentSessionCompressed` for it. The driver records `SessionCompressed`
      and the summary counts it. This plan's Design section is updated with the marker's real
      shape and with whether compression on demand works headless; `ISessionCompressor` is
      implemented or left unimplemented accordingly.
- [ ] C5. With the stub: a non-zero exit, no `result` line, a malformed verdict, and a hang
      past the timeout each end the step as failed with a reason; after the timeout no stub
      process is left running. With the real CLI under `SALON_LIVE`: an `Author` asked to
      write a file by absolute path outside its worktree and scratch directory does not
      succeed in creating it. If it does succeed, the step stays unticked and the finding
      goes to the human.
- [ ] C6. A provider step that ends without a usable result never commits to the run branch.

### D. CLI and a real run

- [ ] D1. `salon run <workflow> --provider claude-code --task ...` builds the adapter;
      `decide` and `resume` rebuild it from `run.json`. `--claude-path` is accepted and stored.
- [ ] D2. An end-to-end test with the stub drives `reviewed` through a failed review, a
      retry that receives the findings, a passing review and the gate.
- [ ] D3. Under `SALON_LIVE`, a test creates a throwaway repository with a failing unit test,
      runs `direct` with the task "make the test pass", and reaches the gate with the checks
      green on the run branch.
- [ ] D4. One real run in this repository on a small, real task chosen by the human, with its
      generated summary kept at `docs/salon/runs/`. This is the first run summary not written
      by hand.

## Stretch

- Stream partial messages so the future GUI can show text as it is produced.
- Record cost in money from the `result` line's `total_cost_usd`.
- A per-step turn limit as well as a time limit.
- Role prompts as files under `docs/salon/roles/`, overriding the role text in a workflow.

## Decisions

- **Unverified work and the outcome-free summary** follow the rulings of 2026-11-24 and the
  answers to open questions 1 and 2 below.
- **Session compression is part of the provider contract** at the human's request,
  2026-11-24. In this plan it is observed and its threshold is set; it is not yet requested
  on demand, because no session outlives a step.
- **Agents have no shell, and in this plan no build or test tools either.** The first real
  run (D4) therefore needs a task small enough to get right from reading the code. Building
  the tool server first would have put a second new moving part between the adapter and its
  first real run.
- **One step attempt is one session.** A retry starts fresh and is told what went wrong. It
  does not resume the failed session, so it cannot carry forward whatever confused it.
- **Split from model profiles.** The last plan was too large for one review; this one stops
  at the first real run.

## Open questions for the human

Discussed one at a time. Each answer is written under its question, with the date.

1. **How is a task known to be side-effect free?** Proposed: a human-written `inertPaths`
   list in `salon.json`, judged by path, not by task.
   Blocks: A1, A2. Status: **answered 2026-11-25.** Not by path. The orchestrating agent
   judges the task side-effect free, the executing agent returns a short account of its
   changes, and the orchestrating agent confirms from it. A project may give the
   orchestrating agent a list of side-effect-free paths to weigh, but that is per-project
   guidance, not an engine rule. Recorded in `design.md` section 4;
   the design above and steps A1 and A2 are rewritten to match.
2. **What is the record of a run's outcome?** Proposed: git (a merged run branch was
   accepted), with the gate decision in the event log and no outcome file.
   Blocks: A3, A4, A5. Status: **answered 2026-11-25.** Git is a reasonable record but not a
   sufficient one: some tasks will run in the main tree with no branch, and the outcome must
   be stored for both. So every run gets a stored outcome. The human confirmed the shape:
   `outcome.md`, as in the design above and step A5.
3. **Shell access for the first real runs.** With no allowed commands the author cannot
   compile what it writes and relies on the check loop, which costs a full attempt per
   mistake. Allowing `dotnet build` and `dotnet test` is faster and runs agent-written code
   with your rights. Recommended: allow those two for D4.
   Blocks: D4 only. Status: **answered 2026-11-25.** Neither. Salon serves `build` and
   `test` as MCP tools and interprets the calls itself, with parameters such as test
   selection. Because that makes salon weaker at repairing the build and test setup itself,
   a shell is available as a separate right of a step, granted when the task needs it.
   Recorded in `design.md` section 5. Built in the next plan (agent's sequencing, open to
   objection); D4 runs with file tools only.
4. **The verifier's scratch directory is of limited use without a shell.** It can read the
   diff there and write notes, not run experiments. Recommended: accept that for this plan.
   Blocks: nothing. Status: **answered 2026-11-25.** Two features, both recorded in
   `design.md` section 5 and built in the next plan. A `script` tool runs registered scripts
   that the Desk has approved, reusable afterwards. A verifier may only add new probe tests,
   in a defined probe directory that git ignores. Worktrees are cleaned up when the work is
   done regardless. In this plan the scratch directory outside the repository stays as
   designed and holds the diff.
5. **Step E2 of the engine foundations plan.** Accept the function-level test for the fifth
   case, or reword the step. Recommended: accept.
   Blocks: moving that plan to `done/`. Status: **answered 2026-11-25.** Accepted, wording
   unchanged. The step is ticked and the plan is in `plans/done/`.
