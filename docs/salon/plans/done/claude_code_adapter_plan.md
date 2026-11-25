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

Two rulings are also not yet in the code: a light workflow for tasks judged side-effect
free, and a run summary that records process, not outcome, with the outcome stored
separately.

## Design

### Carry-over from the rulings

- **Side-effect-free tasks.** A third built-in workflow, `light`: `implement` (model
  `cheap`) → `check` → `confirm` → `approve`. `confirm` is a `Verify` step on the `strong`
  model whose only question is whether the change is side-effect free. It is given the
  task, the diff, and the author's short account of what it changed; it gets the account
  because `confirm` lists `implement` in its `inputs` (see Prompts). There are no loops: a
  failed check or a refused confirmation escalates to the human. The validator is unchanged:
  `confirm` verifies `implement` (`SAL001`) on a different model level (`SAL002`).
  Choosing `light` is done by hand in this plan. The orchestrating agent that makes that
  call, and automatic promotion to `reviewed` when confirmation is refused, arrive with the
  designer.
- **Summary.** The front matter field `outcome` becomes `stopped`, with values `gate`,
  `escalated`, `budget`. The summary is written once: when the run reaches its final gate, or
  when it ends before that (escalated, over budget, or rejected at an earlier gate). A run
  paused at an earlier gate has no summary yet. The summary never includes the decision
  that ended the run; approvals at earlier gates are part of the process and are listed.
  At the final gate the driver adds `docs/salon/runs/<run-id>/summary.md` to the run branch
  as one more commit and writes no copy in the main checkout, where an untracked copy would
  make git refuse to merge the branch. `salon` prints the command that shows the committed
  file.
- **Outcome.** `salon decide` writes `outcome.md`: the decision, who made it (git's
  `user.name` in the main checkout), when, an optional reason (`--reason "<text>"`), where
  the task ran, and the head of the run branch before the records were added. On approval the driver commits it
  to the run branch after the summary and leaves no copy in the main checkout. On rejection
  it is written to the run folder in the main checkout, uncommitted, for the human to commit,
  with a copy of the summary beside it: a rejected branch is not merged, so the summary
  would otherwise go when the branch does. A run that escalates or runs out of budget has no
  outcome, whatever was approved at an earlier gate. `salon decide` refuses, recording
  nothing, when the run branch is not where the run left it.
  Only approve and reject exist in this plan; "abandoned" needs a command that does not yet
  exist. `docs/salon/.gitignore` re-includes
  `outcome.md`. The file's format does not assume a run branch, so a main-tree run can use
  it unchanged when those exist.

### Task

- `salon run <workflow> --task "<text>"` or `--task-file <path>`. One of them is required for
  every provider except `fake`, where it is optional.
- The task is recorded in the `RunStarted` event and quoted in the summary.

### Prompts

Prompts are built by the engine, not by the adapter, so every provider receives the same
text. `PromptBuilder` in `Salon.Core` is a pure function of the step, the task, the run state
and the project context handed to it. It reads no files. A prompt has these parts, in order:

1. The step's role text from the workflow.
2. The project context (see "Initial agent state").
3. The task, quoted.
4. For an `Author` step: the write scope, and that anything written outside it discards the
   whole attempt.
5. For an `Author` step on attempt 2 or later: why the last attempt was sent back. That is the
   result of the step the loop came from, and for a failed check, the name of the check and
   the tail of its output. Only failures from that step's last attempt are shown.
6. For a `Verify` step: where to find the change (see below), the name and exit code of each
   check, and the form the verdict must take.
7. For any step: the result text of each step named in its `inputs`.

Text salon did not write (context files, step results, check output) goes inside a fence
longer than any fence in the text, so it cannot pass for a section of the prompt. The task is
quoted line by line.

One rule decides whether a verifier sees the author's account: a step is shown another
step's result only if the workflow lists it in `inputs`. The `review` step in `direct` and
`reviewed` lists none, so it gets the task, the diff and the check results and judges
evidence, not the author's claims (invariant 7). The built-in templates drop
`"inputs": ["implement"]` from `review`. The `confirm` step in `light` lists `implement`,
because the ruling asks for the account there.

`RunState` gains what the prompts need and does not yet hold: the run's base commit, and the
name, exit code and output of the latest result of each check.

Check output and diffs are cut to a fixed size, keeping the end of check output (4,000
characters) and the start of a diff (200,000 bytes), with a line saying how much was removed.

### Scratch directory

Each step attempt on a provider gets an empty scratch directory beside its worktree, outside
the repository. The driver deletes it when the step ends, as it does the worktree. `StepRequest.ScratchDirectory` names it.

- For a `Verify` step the driver writes `change.diff` there first: the diff from the run's
  base commit to the current head of the run branch. Git writes the file itself, so its
  bytes are git's, whatever the encoding of the changed files.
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
| `StepRequest.Timeout` | The adapter stops the agent after this long. From `stepTimeoutMinutes` in `salon.json`, default 30. |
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
  `AgentSessionCompressed`. Recorded from a real session on 2026-11-25 (Claude Code 2.1.331):
  a line with `"type":"system","subtype":"compact_boundary"` and a `compact_metadata` object
  holding `trigger` (`auto` seen; `manual` is assumed for a requested one), `pre_tokens`,
  `post_tokens` and `cumulative_dropped_tokens`. Two `system`/`status` lines come before it
  (`"status":"compacting"`, then `"compact_result":"success"`); the adapter ignores those.
- `ISessionCompressor` is declared and not implemented here. Sessions are not saved
  (`--no-session-persistence`), so there is nothing to resume and compress. It is implemented
  when long-lived sessions arrive.
- Tried on 2026-11-25: `--autocompact 50000` is refused at start-up ("must be 'auto', or at
  least 100k"), and `--autocompact 100000` is accepted. With 100000 the session compressed
  five times while reading about 190,000 tokens of files, each time at roughly 70,000 to
  75,000 tokens, so the number is a window size and compression starts some way below it.

### The adapter

A new project, `Salon.Providers.ClaudeCode`, referencing only the abstractions.

One step attempt is one `claude` process, started in the step's worktree:

```
claude -p --output-format stream-json --verbose
       --model <model>
       --restricted
       --permission-mode acceptEdits --permission-prompts none
       --tools <by step kind>
       --add-dir <scratch directory>
       --strict-mcp-config --disable-slash-commands
       --no-session-persistence
       [--autocompact <tokens>]
       [--json-schema <verdict schema>]        Verify steps only
```

The prompt goes in on standard input, which avoids Windows command-line quoting and length
limits. These flags were tried by hand against Claude Code 2.1.331 on this machine on
2026-11-24 and 2026-11-25. The `edit` and `verdict` fixtures were recorded before `--restricted`
and the final tool lists were settled; the live tests in step C5 run the command line as it is now.

- **Why `--restricted`:** it confines the file tools to the working directory and the
  directories added with `--add-dir`, removes the shell tools, and ignores user, project and
  local settings files, so no hook or plugin from the machine or the repository runs. Tried
  on 2026-11-25: a write and a read by absolute path outside the working directory were both
  refused; writes inside it and inside an added directory succeeded.
- **Tools.** `Author`: Read, Glob, Grep, Edit, Write. `Verify`: Read, Glob, Grep, plus Write
  so it can use its scratch directory. No shell tool for either.
- **Output.** The adapter reads one JSON object per line:

  | Line | Becomes |
  |---|---|
  | `assistant` message, `text` block | `AgentText` |
  | `assistant` message, `tool_use` block | `AgentToolCall`; for a file-writing tool with a path inside the worktree, also `AgentFileChanged` |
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
  `--claude-path` option. The option exists mainly so tests can point at a stub. It must be
  an executable the operating system can start directly; an install that provides only a
  `claude.cmd` script is not supported.
- **`AgentFileChanged` is for display.** It is reported when the tool is called, so a refused
  or failed write is listed too. Nothing is decided from it: the scope check reads git.

### Initial agent state

**Ruled by the human 2026-11-25:** salon manages an agent's starting state as far as it can,
and passes context in explicitly instead of leaving the harness to discover it.

- The agent starts with nothing from the machine or the repository's harness settings: no
  personal instructions, plugins, hooks, MCP servers or commands. `--restricted` and the
  flags beside it do this for Claude Code.
- What the agent should know about the project, salon tells it. `salon.json` gains
  `contextFiles`, a list of repository paths, default `["CLAUDE.md"]`. The driver reads each
  as committed at the head of the run branch, not from any checkout, and
  `PromptBuilder` puts them in the prompt under a heading naming the file. A missing file is
  skipped. This is provider-neutral: a project that keeps its instructions elsewhere lists
  that file.
- Claude Code under `--restricted` does not load `CLAUDE.md` by itself. Tried on 2026-11-25
  with a codeword in the working directory's `CLAUDE.md`: the agent did not know it. So the
  file reaches the agent once, through the prompt.
- `.claude/**` joins the built-in protected paths. Harness settings are rules an agent runs
  under, and no agent step may write them.

### What an agent can do

In this plan an agent has file tools only and no shell. It cannot build or run tests; the
driver does that in the Check step and feeds failures back through the loop. That is slow
for anything that needs iteration, and it is temporary: the next plan gives agents `build`
and `test` as tools that salon carries out, and a shell right for the tasks that need one.

What this does and does not protect:

- The write-scope check and the discarded worktree protect the run branch from anything
  written inside the worktree. They see nothing outside it.
- Outside the worktree, protection comes from the harness: `--restricted` refuses reads and
  writes beyond the worktree and the scratch directory. That is what keeps an agent out of
  the main checkout, including `salon.json`, the run folder and its event log (which holds
  the author's output, so a verifier must not be able to read it), and `.git`. This is a
  provider control, not one salon enforces itself, and step C5 tests it for both step kinds.
  A provider that cannot confine its file tools would need the OS isolation this plan does
  not have.
- The driver's Check step runs the project's build and tests on agent-written code with the
  user's rights. There is no sandbox on native Windows. This is the open "Windows isolation"
  decision in `design.md` section 7, and this plan does not close it.

### Tests

- **Stream parsing** is tested against transcripts recorded from real sessions, stored under
  `tests/Salon.Providers.ClaudeCode.Tests/Fixtures/` with machine paths and session ids
  replaced. The parser is a pure function from lines to events.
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
- **`--bare` for a clean environment.** It requires an API key, which would lock out
  subscription sign-in, and it does not confine the file tools.
- **`--setting-sources project`**, the first draft's choice. It loads the repository's own
  settings, and those can carry hooks: an author able to write `.claude/` could hand the
  next step a shell.
- **Reading the verdict from free text.** Fragile. Structured output was confirmed to work.

## Steps

A step is ticked only after independent verification, as in `CLAUDE.md`.

Order: A3 to A6 first; then B; then A1 and A2, which need the prompt builder; then C,
starting with C7; then D.

### A. Carry-over from the rulings

- [x] A1. `salon validate light` prints `valid`. The `confirm` step's prompt contains the
      task, names the diff file, and contains the result text of `implement`, which it lists
      in `inputs`.
- [x] A2. Against the fake provider, `light` reaches its gate when `confirm` succeeds, and
      escalates without retrying when `confirm` fails.
- [x] A3. `summary.md` has `stopped` in place of `outcome`, and contains no trace of the final
      gate decision. A test approves a run and asserts the file's bytes did not change.
- [x] A4. When a run stops at its final gate, the run branch's last commit adds exactly
      `docs/salon/runs/<run-id>/summary.md`, authored by salon. A run that escalates or
      exceeds its budget has no such commit and its summary is in the main checkout only.
      Resuming or deciding never adds a second summary commit. After the commit the main
      checkout has no `summary.md` for that run, and a test merges the run branch into the
      branch it started from without error.
- [x] A5. `salon decide <run-id> approve` adds `outcome.md` to the run branch as one commit
      after the summary's and leaves no copy in the main checkout; the branch still merges.
      `salon decide <run-id> reject --reason "<text>"` writes it to the run folder in the main
      checkout with the reason, where `git status` shows it as untracked, not ignored, and
      does not move the run branch. A test fixes the file's text for both decisions,
      including who decided.
- [x] A6. `.claude/**` is a built-in protected path: a workflow whose write scope overlaps it
      fails `SAL003`, and a fake-provider step that writes `.claude/settings.json` is
      rejected as a scope violation.

### B. Task, prompts and scratch

- [x] B1. `salon run` accepts `--task` and `--task-file`, rejects both together, and requires
      one for any provider but `fake`. The task appears in `RunStarted` and in the summary.
- [x] B2. `PromptBuilder` is in `Salon.Core` and passes the no-I/O scan. Tests fix the prompt
      text for: an `Author` first attempt; an `Author` retry after a failed check, including
      the check's name and output tail; an `Author` retry after a failed review, including
      the findings; a `Verify` step. `RunState` folds the base commit and the latest result
      of each check from the event log, with tests.
- [x] B3. A step's prompt contains another step's result text only when that step is in its
      `inputs`. The `review` step in `direct` and `reviewed` lists no inputs, and its prompt
      contains the task and check results but not the result text of `implement`.
- [x] B4. Long check output and long diffs are cut as designed, with the removed amount
      stated. Tests cover text just under, at and over the limit.
- [x] B5. Every provider step receives an existing, empty `ScratchDirectory` outside the
      repository and outside its worktree. For a `Verify` step it contains `change.diff`,
      equal to `git diff <base>..<head>`. The directory is gone after the step, including
      after a failed step.
- [x] B6. The fake provider's script gains `scratchFiles`, written into the scratch directory.
      A script using it does not cause a scope violation and nothing from it reaches the run
      branch.
- [x] B7. `salon.json` accepts `contextFiles`, default `["CLAUDE.md"]`. Each listed file that
      exists in the step's worktree appears in the prompt under its name; a missing one is
      skipped; a path outside the repository is rejected when the configuration is loaded.
      A test shows the text comes from the run branch, not the main checkout.

### C. The adapter

- [x] C1. `Salon.Providers.ClaudeCode` exists and references only
      `Salon.Providers.Abstractions`, with a test project
      `tests/Salon.Providers.ClaudeCode.Tests` and the stub `tests/StubClaude`. Architecture
      tests assert `Salon.Core` does not reference it (in `Salon.Core.Tests`) and
      `Salon.Engine` does not (in `Salon.Engine.Tests`).
- [x] C2. Two real transcripts (an edit, and a structured verdict) are in the fixtures folder
      with machine paths and session ids replaced, and the stream parser turns them into the
      expected event sequences, including token totals. Unknown line types and malformed
      lines are skipped without failing the step.
- [x] C3. The command line the adapter builds is fixed by tests for an `Author` step, a
      `Verify` step, and a step with `CompressAt` (including a
      value under the floor). Every one includes `--restricted` and none includes a shell
      tool.
- [x] C4. A transcript containing a real compaction is recorded and added as a fixture, and
      the parser emits `AgentSessionCompressed` for it. The driver records `SessionCompressed`
      and the summary counts it. This plan's Design section is updated with the marker's real
      shape and with what `--autocompact` accepts.
- [x] C5. With the stub: a non-zero exit, no `result` line, a malformed verdict, and a hang
      past the timeout each end the step as failed with a reason; after the timeout no stub
      process is left running. With the real CLI under `SALON_LIVE`, for an `Author` step
      and for a `Verify` step: a write and a read by absolute path outside the worktree and
      scratch directory are both refused, and a write inside the scratch directory succeeds.
      The same live test establishes whether `CLAUDE.md` is loaded without salon passing it,
      and the plan records the answer. If any refusal fails, the step stays unticked, D3 and
      D4 do not run, and the finding goes to the human.
- [x] C6. A provider step that ends without a usable result never commits to the run branch.
- [x] C7. The contract additions in the Design table exist in
      `Salon.Providers.Abstractions`; the driver fills `Kind`, `ScratchDirectory`,
      `CompressAt` and `Timeout` on every request, the last two from `salon.json`
      (`compressAt`, `stepTimeoutMinutes`); the fake provider can emit
      `AgentSessionCompressed`, and the driver records it as `SessionCompressed`.

### D. CLI and a real run

- [x] D1. `salon run <workflow> --provider claude-code --task ...` builds the adapter;
      `decide` and `resume` rebuild it from `run.json`. `--claude-path` is accepted and stored.
- [x] D2. An end-to-end test with the stub drives `reviewed` through a failed review, a
      retry that receives the findings, a passing review and the gate.
- [x] D3. Under `SALON_LIVE`, a test creates a throwaway repository whose `test` check fails,
      runs `reviewed` with a task to make it pass, and reaches the gate with the checks
      green on the run branch. The check is a one-line command, not a unit test project, to
      keep the live run short. `reviewed` is used because the agent cannot compile and may
      need a retry.
- [x] D4. (Closed by the human, 2026-11-25: the real run was made with tools and verified
      as step D3 of `agent_tools_plan.md`, run `20261125-1352-reviewed`.) The human writes `docs/salon/salon.json` for this repository (model levels, the
      `build` and `test` checks). Then one real run in this repository on a small, real task chosen by the human, with its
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
- **Salon manages initial agent state** (human, 2026-11-25). Agents start clean and are told
  what they need; see "Initial agent state".
- **`--restricted` on every step, and no main-checkout copy of a committed summary.** Both
  were put to the human as junctures on 2026-11-25 and accepted.
- **A refused confirmation escalates; it does not promote.** The ruling says a run that
  cannot be confirmed side-effect free is promoted to a reviewed workflow. With no
  orchestrating agent yet, the human does the promoting. Automatic promotion comes with the
  designer.
- **The budget counts cache tokens as input.** A long session re-reads its cache every turn,
  so the count overstates new work, and usage arrives only when a step ends. The budget is a
  coarse stop for now. Counting cost in money (Stretch) is the better measure.
- **Cold read, 2026-11-25.** Three fresh-context agents (Opus, Sonnet, Haiku) reviewed the
  plan in parallel and reported 19 distinct defects, all folded in above. The comparison is
  in `runs/20261125-1000-adapter-plan-cold-read/summary.md`.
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
