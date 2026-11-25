# Agent tools: build and test

Status: draft, 2026-11-25. Not yet read cold by a verifier. Open questions at the end are
unanswered.

## Goal

An agent in an `Author` or `Verify` step can build the project and run its tests, and see the
result, without a shell. Salon serves `build` and `test` as tools over MCP and carries the
calls out itself (`design.md` section 5, "Tools salon gives agents").

## Why now

Two real runs on 2026-11-25 (`runs/20261125-1139-light`, `runs/20261125-1144-reviewed`)
both escalated on a small task. The first lost its only attempt to one Razor syntax error.
The second spent four attempts guessing at a failing test, each guess costing a full check
of about ninety seconds and a fresh session. In both, the author could have found the fault
itself had it been able to build and run one test.

## Not in this plan

- The `script` tool and the script register.
- The shell right of a step.
- The verifier's probe directory. A verifier gets `build` and `test` here, and can run the
  tests that exist; adding probes of its own is the next piece.
- Boards, spawn and the Desk, which will later be reached through the same server.
- Moving the driver into `Salon.Host`. `salon run` stays its own process and hosts the tool
  endpoint itself for the length of a run.
- Counting cached input differently against the budget.

## Current state

- `salon.json` names checks as command lines (`build`, `test`). The driver's `Check` step
  runs them through `Processes.RunShell` in a worktree of the run branch.
- The Claude Code adapter starts `claude` with `--restricted`, file tools only, and
  `--strict-mcp-config` with no MCP configuration, so the agent has no tool servers.
- `claude` 2.1.331 accepts `--mcp-config` and `--allowedTools`. The official C# SDK is
  `ModelContextProtocol` 2.4.0, with `ModelContextProtocol.AspNetCore` for HTTP.
- The provider contract has no notion of tools salon offers.

## Design

### The tools

| Tool | Parameters | What salon does |
|---|---|---|
| `build` | none | Runs the project's `build` check in the step's worktree. |
| `test` | `select`: optional list of names | Runs the project's `test` check in the step's worktree, narrowed to the named tests when `select` is given. |

- **The result** is the exit code, how long it took, and the output cut to a fixed size.
  When output is cut, the lines that report errors and failed tests are kept first, then the
  end of the output, and the result says it was cut.
- **The working directory is fixed by the step**, not given by the caller. A call cannot
  name a path.
- **One call at a time for a step.** A second call made while one runs is refused with a
  message saying so.
- **A call that outlasts `toolTimeoutMinutes`** (`salon.json`, default 10) is stopped, with
  its process tree, and the result says it timed out. It never outlasts the step.
- **These calls inform the agent and do not judge it.** The `Check` step still runs
  afterwards from a clean worktree and is the only result that counts.

### Test selection

A name in `select` is a test class or method name: letters, digits, `.` and `_`, at most 200
characters, at most 20 names. Anything else is refused before any process starts. The agent
never composes a command line.

`salon.json` says how names become arguments, so the agent's call is the same on any build
system:

```
"testSelection": { "each": "FullyQualifiedName~{name}", "join": "|", "argument": "--filter \"{selection}\"" }
```

With no `testSelection`, a call with `select` is refused with a message that the project has
not configured selection, and a call without it runs every test.

### Where the calls are carried out

- `Salon.Engine` gains `StepTools`: given a step's worktree and the configuration, it carries
  out a named call and returns the result. It has no knowledge of MCP. The driver creates one
  for each attempt of an `Author` or `Verify` step and closes it when the attempt ends; a
  call after that is refused.
- **Each call is two events**, appended by the driver: `ToolCallStarted` (step, attempt,
  call number, tool, parameters) and `ToolCallFinished` (call number, exit code, cut output,
  whether it timed out). The run summary shows a count per step attempt.
- A new project, `Salon.Tools.Mcp`, serves a `StepTools` over MCP on a loopback HTTP
  endpoint inside the `salon run` process. `Salon.Engine` does not reference it; the CLI
  joins them through an interface in `Salon.Engine`.
- The provider contract gains `StepRequest.Tools`: the tool names, an in-process handle to
  call them, and the address and token of the endpoint when one is being served. A new
  capability flag, `AcceptsToolServer`, says a provider can pass the address to its agent.
- The Claude Code adapter writes the address and token into an MCP configuration in the
  scratch directory, passes it with `--mcp-config`, and allows exactly the two tools.
- The fake provider's script gains `toolCalls`, made through the in-process handle, so engine
  tests need no model and no HTTP.

### What the agent is told

`PromptBuilder` states which tools the step has and that there is no shell. With no tools
(a provider that cannot take a tool server) it says there is no way to build or test and
that salon checks the work afterwards. The first real run showed an agent spending a turn
finding this out.

### In the monitor

`RunView` carries tool calls on the attempt, in transcript order. Step detail shows each as
a row: the tool, its parameters, running or its exit code and duration, and the output
behind a disclosure.

## Safety

- The endpoint listens on the loopback address only, on a port the system picks, for the
  length of the run.
- Each step attempt has its own random token. A request without the current token of a live
  attempt is refused. The token selects the worktree; nothing in the request can.
- A request carrying an `Origin` header is refused, and the `Host` must be the loopback
  address, so a web page in a browser cannot reach it.
- Only `build` and `test` exist. Parameters are validated against the rules above before
  anything runs.
- **What this does not protect against:** `test` runs the project's tests, which the author
  may have just written, with the user's rights. That is already true of the `Check` step.
  It is why the endpoint adds no new right, and why an OS sandbox remains an open point in
  `design.md`.
- A build writes `bin` and `obj` into the worktree. The project's `.gitignore` must cover
  build output, or those files become a scope violation; the plan records what the driver
  does about a project where it does not (see open question 4).

## Steps

A step is ticked only after a fresh-context verifier on a different model has checked it.

### A. Establish what the harness allows

- [ ] A1. A spike, kept as a `SALON_LIVE` test: `claude` under the adapter's present flags
      plus `--mcp-config` connects to a loopback HTTP MCP server, lists its tools and calls
      one, while a shell call is still refused. The plan records: the flag that allows the
      tools, the longest a call may run before the harness gives up and how that is raised,
      and the largest result the harness accepts. If the harness cannot reach a loopback
      HTTP server in restricted mode, the plan switches to a child process speaking MCP over
      standard input and output, and the human is told before B starts.

      **Observed by the author, 2026-11-25, in a scratch spike not yet kept as a test and
      not yet checked by a verifier** (`claude` 2.1.331, `claude-haiku-5-5`, SDK 2.4.0):
      - The harness connected to `http://127.0.0.1:<port>/mcp` given as
        `{"mcpServers":{"salon":{"type":"http","url":...,"headers":{"Authorization":"Bearer ..."}}}}`
        with the adapter's present flags unchanged, sent the header on every request, and
        sent no `Origin`.
      - `--allowedTools mcp__salon__build` made the tool callable; the session listed
        `Edit, Glob, Grep, Read, Write, mcp__salon__build` and no shell.
      - A call of 200 seconds failed at about 60 with "The operation timed out." With
        `MCP_TOOL_TIMEOUT=600000` in the environment a call of 100 seconds returned
        normally. The adapter must set it from `toolTimeoutMinutes`.
      - The largest accepted result was not measured.

### B. Carrying out calls

- [ ] B1. `StepTools` runs `build` and `test` in a given directory and returns exit code,
      duration and cut output. Tests cover a passing and a failing command, the cut keeping
      error lines, and a second call refused while the first runs.
- [ ] B2. `select` is validated and translated through `testSelection`. Tests cover each
      refusal (bad character, too long, too many, selection not configured) and show that no
      process starts on a refusal.
- [ ] B3. A call past `toolTimeoutMinutes` is stopped with its process tree and reported as
      timed out. A call after the attempt has ended is refused.
- [ ] B4. `ToolCallStarted` and `ToolCallFinished` exist in `Salon.Core`; the driver appends
      them; replay ignores them for state. The summary shows the count per attempt.
- [ ] B5. `StepRequest.Tools` and `AcceptsToolServer` exist. The driver fills `Tools` for
      `Author` and `Verify` steps. The fake provider's `toolCalls` drive real calls in an
      engine test, which finds both events in the log with the output of the command.
- [ ] B6. `PromptBuilder` names the tools and the absence of a shell, and the wording for a
      step with none.

### C. Serving them

- [ ] C1. `Salon.Tools.Mcp` serves a `StepTools` over MCP. A test with the SDK's client lists
      the two tools and calls each.
- [ ] C2. The safety rules hold, each with a test over HTTP: wrong token, token of an ended
      attempt, an `Origin` header, a non-loopback `Host`, an unknown tool, a bad parameter.
      The listener is bound to the loopback address only.
- [ ] C3. The Claude Code adapter passes the endpoint to `claude` and allows the two tools.
      The stub `claude` shows the configuration it was given.
- [ ] C4. `salon run` hosts the endpoint for the run; `resume` and `decide` host it again
      when they continue a run. Nothing is left listening when the command returns.

### D. Showing them and using them

- [ ] D1. `RunView` and step detail show tool calls, running and finished.
- [ ] D2. Under `SALON_LIVE`: a throwaway repository whose test fails; the author is asked to
      make it pass and to confirm with the tools; the log holds a `test` call that failed
      and a later one that passed, and the run reaches the gate.
- [ ] D3. One real run in this repository on a task chosen by the human, reaching the gate,
      with its generated summary kept. This is step D4 of the adapter plan, moved here
      (open question 5).

## Stretch

- A limit on tool calls per attempt.
- A `project` parameter on both tools, to build or test one project of a solution.
- The verifier's probe directory.

## Known limits

- Selecting tests still builds the whole solution first; `dotnet test --filter` saves the
  running, not the building.
- Cached input is counted at full weight against the budget.

## Open questions

Discussed one at a time. Each answer is written under its question, with the date.

1. **Where the tool server runs.** Proposed: a loopback HTTP endpoint inside the `salon run`
   process, so the driver stays the only writer of the log and carries out the call itself.
   The alternative is a small child process that the harness starts and talks to over
   standard input and output; it is simpler for the harness and needs a second channel back
   to the driver for events. Blocks: C.
   Status: **answered 2026-11-25.** Inside the `salon run` process, over loopback HTTP, as
   proposed. The author's spike under A1 had shown it works.
2. **The MCP SDK as a dependency.** Proposed: use the official `ModelContextProtocol`
   packages (2.4.0) in `Salon.Tools.Mcp` only. The alternative is to write the few messages
   needed by hand. Blocks: C1. Status: open.
3. **The shape of test selection.** Proposed above: a list of plain names, turned into
   arguments by a template in `salon.json`. Blocks: B2. Status: open.
4. **A project whose build output git does not ignore.** Proposed: before a run the driver
   builds nothing and checks nothing; a tool call that leaves untracked files outside the
   write scope fails the step as a scope violation, as now, and the message names the tool
   call. Blocks: nothing. Status: open.
5. **D4 of the adapter plan.** Proposed: it becomes D3 here, the adapter plan is marked
   complete without it and moved to `plans/done/`. Blocks: closing the adapter plan.
   Status: open.
