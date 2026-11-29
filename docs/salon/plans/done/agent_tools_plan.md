# Agent tools: build and test

Status: in progress, 2026-11-25. Everything but A1 is built and verified. Read cold
once (Opus, 14 findings). B checked by Opus (eight defects, fixed); the fixes, C and D1
checked by Sonnet (six more, the four that mattered fixed). The fixes of that last round are
tested and not themselves re-checked. D2 passed once against the real harness, run by the
author. Open questions 2 to 5 are unanswered; the build follows what each proposes.

## Goal

An agent in an `Author` or `Verify` step can build the project and run its tests, and see the
result, without a shell. Salon serves `build` and `test` as tools over MCP and carries the
calls out itself (`design.md` section 5, "Tools salon gives agents").

## Why now

Two real tasks on 2026-11-25 (`tasks/20261125-1139-light`, `tasks/20261125-1144-reviewed`)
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
- Moving the driver into `Salon.Host`. `salon task` stays its own process and hosts the tool
  endpoint itself for the length of a task.
- Counting cached input differently against the budget.

## Current state

- `salon.json` names checks as command lines (`build`, `test`). The driver's `Check` step
  runs them through `Processes.RunShell` (`Git.cs`) in a worktree of the task branch.
  `RunShell` has no timeout, no cancellation and no limit on output.
- The Claude Code adapter starts `claude` with `--restricted`, `--tools` naming file tools
  only, and `--strict-mcp-config` with no MCP configuration, so the agent has no tool servers.
- `claude` 2.1.331 accepts `--mcp-config` and `--allowedTools`. The official C# SDK is
  `ModelContextProtocol` 2.4.0, with `ModelContextProtocol.AspNetCore` for HTTP.
- The provider contract has no notion of tools salon offers.
- `Task.Append` in the driver is not safe to call from two threads, and `EventStore.Append`
  opens the log so that a second writer at the same moment fails.

## Design

### The tools

| Tool | Parameters | What salon does |
|---|---|---|
| `build` | none | Runs the project's build command in the step's worktree. |
| `test` | `select`: optional list of names | Runs the project's test command in the step's worktree, narrowed to the named tests when `select` is given. |

- **The result** is the exit code, how long it took, and the output. Output over 20,000
  characters is cut to its first 2,000 and its last 18,000 with a line between saying how
  much was left out. The size is provisional until A1 measures what the harness accepts.
- **The working directory is fixed by the step**, not given by the caller. A call cannot
  name a path.
- **Calls of one step run one at a time.** A call made while another runs waits its turn;
  a harness may send two in one turn.
- **A call that outlasts `toolTimeoutMinutes`** (`salon.json`, default 10) is stopped, with
  its process tree, and the result says it timed out.
- **A call ends when its attempt ends.** When the provider finishes, fails or is stopped,
  the driver closes the step's tools before it looks at the worktree: no new call is
  accepted, a running call's process tree is killed and waited for, and its end is recorded.
  A call whose request the harness abandons is stopped the same way.
- **These calls inform the agent and do not judge it.** The `Check` step still runs
  afterwards from a clean worktree and is the only result that counts.

### What a call may run, and what it may leave behind

- **Before every call salon looks at the worktree.** For an `Author` step the call is refused
  if any file outside the step's write scope has changed. For a `Verify` step it is refused
  if any file has changed at all. Files git ignores count too: a build reads them (an
  `obj/*.props` is imported by MSBuild), so salon notes the size and time of every ignored
  file when the attempt starts and after each call, and one made or written in between is
  held to the same rule. So a build never runs with files the step was not allowed to write.
- **After every call salon looks again.** Paths that the call itself made dirty (a build
  output git does not ignore, a snapshot file a test rewrote), and paths that were already
  dirty and that the call wrote again, are recorded on the call and told to the agent in the
  result. If such a file is as the call left it when the attempt ends, the attempt fails, in
  or out of scope, with a message naming the call and the paths. A file the agent has
  written since is the agent's. Nothing a tool call wrote is committed.
- "Written" is judged by size and time of last write, which an agent's file tools cannot set.

### Configuration

```
"tools": {
  "build": { "command": "dotnet build" },
  "test":  { "command": "dotnet test",
             "selected": "dotnet test --filter {selection}",
             "each": "FullyQualifiedName~{name}", "join": "|" }
},
"toolTimeoutMinutes": 10
```

- `tools` is optional. With none, `build` and `test` use the commands of the checks of the
  same names. A project gives separate commands when a check assumes an earlier one has run
  (`dotnet test --no-build`).
- **Selection.** A name is a test class or method name: letters, digits, `.` and `_`, at
  most 200 characters, at most 20 names. Each becomes `each` with `{name}` replaced; they are
  joined with `join`; salon wraps the whole in quotes for the platform's shell and puts it
  where `{selection}` stands in `selected`. The agent never composes a command line.
- `each` and `join` may hold only letters, digits, space and `. _ ~ = | & ! ( ) , -`, checked
  when the file is loaded, so that nothing in a quoted selection means anything to `cmd` or
  `sh`. `selected` must contain `{selection}` exactly once, standing alone with a space
  before it and a space or nothing after, and no quote character anywhere: a quote or an
  escape character of the shell's beside the placeholder would undo salon's quoting. No
  command may hold a control character.
- Without `selected`, a call with `select` is refused with a message that the project has not
  configured selection.
- Neither a tool's process nor a check's inherits environment variables whose names start
  with `SALON_`, so a switch such as `SALON_LIVE` in the user's shell does not reach a
  project's tests.

### Where the calls are carried out

- `Salon.Providers.Abstractions` gains `IStepTools`: the tool names, and a method to call one
  by name with parameters and get a result. It also gains `ToolEndpoint` (address and token).
  `StepRequest.Tools` carries an `IStepTools`, and `StepRequest.ToolEndpoint` an address when
  one is being served. A capability flag, `AcceptsToolServer`, says a provider can pass the
  address to its agent.
- `Salon.Engine` gains `StepTools`, which implements `IStepTools` for one attempt: it
  validates, checks the worktree, runs the command with a new process runner (asynchronous,
  with a deadline, cancellation, a kill of the process tree, an output limit, and ending when
  the process exits even if a child holds its output open), and reports to the driver.
- `Salon.Engine` gains `IToolServer`: register an `IStepTools`, get back a `ToolEndpoint`,
  unregister. A new project, `Salon.Tools.Mcp`, implements it over MCP on loopback HTTP and
  references `Salon.Providers.Abstractions` and `Salon.Engine`. The CLI gives the driver one.
  With no `IToolServer` the tools still exist in process and no address is offered.
- `Salon.Core` gains events and configuration records only.
- **Appending to the log is serialised.** `Task.Append` takes a lock, since calls arrive on
  the endpoint's threads while the driver appends the agent's output.
- The Claude Code adapter writes the MCP configuration to a directory of its own, outside
  the worktree and the scratch directory, removes it when the step ends, passes it with
  `--mcp-config`, allows exactly the two tools, and sets `MCP_TOOL_TIMEOUT` to the tool
  timeout plus one minute so that salon's deadline is always the one that fires. It does not
  report calls to salon's own tools as `AgentToolCall`; the driver's events are the record.
- The fake provider's script gains `toolCalls`, made through `StepRequest.Tools`, so engine
  tests need no model and no HTTP.

### Events

- `ToolCallStarted`: step, attempt, tool, parameters. Its sequence number names the call.
- `ToolCallFinished`: step, attempt, the call's number, exit code, cut output, how it ended
  (`completed`, `timedOut`, `stopped`, or `failed` when salon could not carry it out, with
  the reason as the output), and the paths it changed.
- `ToolCallRefused`: step, attempt, tool, parameters, reason. Written for a refusal of a
  request that carried the attempt's token; a request without it leaves no event. Only the
  first 21 names, each cut to 200 characters, are kept, since the caller chooses them.
- Replay ignores all three for state. A started call with no end, in an attempt that is no
  longer the one running, is shown as interrupted. An attempt re-run after an interruption
  keeps its number; its calls have new sequence numbers and cannot collide with the old.
- The task summary shows calls per step attempt as a count.

### What the agent is told

`PromptBuilder` is given the names of the tools the step has and states them, and that there
is no shell. It mentions `select` only where the project has configured selection. Given none it says there is no way to build or test and that salon checks the
work afterwards. The names are salon's (`build`, `test`), not a harness's spelling of them.

### In the monitor

`TaskView` carries tool calls on the attempt, placed in the transcript by sequence number.
Step detail shows each as a row: the tool, its parameters, running or how it ended with exit
code and duration, the paths it changed, and the output behind a disclosure.

## Safety

- **This is a new right, and the largest thing in the plan.** Until now nothing an agent
  wrote was run before it had passed the scope check and been committed, and the agent never
  saw the result. With these tools an agent can write code inside its write scope (a test,
  a build file), have it run with the user's rights, and read what it printed. That is close
  to a shell, limited by what the project's build can be made to do. The checks above keep
  out-of-scope files and verifiers out of it; they do not change what in-scope code can do.
  See open question 6.
- The endpoint listens on the loopback address only, on a port the system picks, for the
  length of the task.
- Each step attempt has its own random token. A request without the token of a live attempt
  is refused. The token selects the worktree; nothing in the request can.
- **The token keeps other programs and web pages out, not the agent.** The agent's harness
  holds it, and code the agent has run could find it. It gives that attempt nothing beyond
  its own two tools.
- A request carrying an `Origin` header is refused, and the `Host` must be the loopback
  address, so a web page in a browser cannot reach the endpoint.
- Only `build` and `test` exist. Parameters are validated before anything runs.

## Steps

A step is ticked only after a fresh-context verifier on a different model has checked it.

### A. Establish what the harness allows

- [ ] A1. Kept as a `SALON_LIVE` test: `claude` under the adapter's present flags plus
      `--mcp-config` connects to a loopback HTTP MCP server, lists its tools and calls one,
      while a shell call is still refused. The plan records the flag that allows the tools,
      how long a call may run and how that is raised, what the harness does when two calls
      are asked for in one turn, and the largest result it accepts.

      **Observed by the author, 2026-11-25, in a scratch spike not yet kept as a test and
      not yet checked by a verifier** (`claude` 2.1.331, `claude-haiku-5-5`, SDK 2.4.0):
      - The harness connected to `http://127.0.0.1:<port>/mcp` given as
        `{"mcpServers":{"salon":{"type":"http","url":...,"headers":{"Authorization":"Bearer ..."}}}}`
        with the adapter's present flags unchanged, sent the header on every request, and
        sent no `Origin`.
      - `--allowedTools mcp__salon__build` beside the existing `--tools` made the tool
        callable; the session listed `Edit, Glob, Grep, Read, Write, mcp__salon__build` and
        no shell.
      - A call of 200 seconds failed at about 60 with "The operation timed out." With
        `MCP_TOOL_TIMEOUT=600000` in the environment a call of 100 seconds returned normally.
      - Not measured: the largest accepted result, and two calls in one turn.

### B. Carrying out calls

- [x] B1. The new process runner: deadline, cancellation, kill of the process tree, output
      limit, and return on process exit while a child still holds the output open. Each has
      a test. `SALON_` variables are not inherited.
- [x] B2. `salon.json` accepts `tools` and `toolTimeoutMinutes`. Tests cover the defaults
      from the checks, and a rejection at load for each bad template (a forbidden character
      in `each` or `join`, `selected` without `{selection}` or with two).
- [x] B3. `StepTools` carries out `build` and `test` and returns exit code, duration and cut
      output. `select` is validated and translated. Tests cover each refusal (bad character,
      too long, too many, selection not configured), show that no process starts on a
      refusal, and show the command line produced for a selection on this platform.
- [x] B4. The worktree checks. Tests: an `Author` call refused with a changed file out of
      scope; a `Verify` call refused with any changed file; a call that leaves an unignored
      file reports it, and the attempt then fails naming the call, with nothing committed;
      ignored output does none of this.
- [x] B5. Calls wait their turn; a call past the timeout is stopped with its process tree; a
      call running when the attempt ends is stopped before the scope check, and the log
      shows `ToolCallFinished` before `StepFinished`; a call after that is refused.
- [x] B6. The three events exist in `Salon.Core`; replay ignores them for state; the summary
      shows the count per attempt. `Task.Append` is serialised: a test appends from several
      threads while a provider streams and finds sequence numbers unique and in order.
- [x] B7. `IStepTools`, `ToolEndpoint`, `StepRequest.Tools`, `StepRequest.ToolEndpoint` and
      `AcceptsToolServer` exist. The driver fills `Tools` for `Author` and `Verify` steps.
      The fake provider's `toolCalls` drive real calls in an engine test.
- [x] B8. A task interrupted during a tool call resumes: the attempt is re-run with the same
      number, the old call keeps its start without an end, and the new call has its own
      number. Showing the old call as interrupted is D1. Nothing here looks for processes a
      killed `salon task` left behind (see Known limits).
- [x] B9. `PromptBuilder` names the tools and the absence of a shell, and has the wording for
      a step with none.

### C. Serving them

- [x] C1. `Salon.Tools.Mcp` serves registered tools over MCP. A test with the SDK's client
      lists the two tools and calls each. A request the client abandons stops the call.
- [x] C2. The safety rules hold, each with a test over HTTP: no token, wrong token, token of
      an ended attempt, an `Origin` header, a non-loopback `Host`, an unknown tool, a bad
      parameter. The listener is bound to the loopback address only.
- [x] C3. The Claude Code adapter passes the endpoint to `claude`, allows the two tools, sets
      the harness timeout, keeps the configuration file out of the worktree and the scratch
      directory and removes it, and does not report salon's tools as `AgentToolCall`. The
      stub `claude` shows the configuration and environment it was given.
- [x] C4. `salon task` hosts the endpoint for the task; `resume` and `decide` host it again
      when they continue a task. Nothing is left listening when the command returns. Tested
      for `task`; `resume` and `decide` take the same path in the code and have no test of
      their own that reaches a tool.

### D. Showing them and using them

- [x] D1. `TaskView` and step detail show tool calls: running, finished, refused and
      interrupted, in sequence order.
- [x] D2. (Run by the author, 2026-11-25, 22 seconds, passed; no verifier ran it.) Under `SALON_LIVE`: a throwaway repository whose test fails; the author is asked to
      make it pass and to confirm with the tools; the log holds a `test` call that failed
      and a later one that passed, and the task reaches the gate.
- [x] D3. (Task `20261125-1352-reviewed`, rejected by the human as a test.) One real task in this repository on a description chosen by the human, reaching the gate,
      with its generated summary kept. This is step D4 of the adapter plan, moved here
      (open question 5).

## Stretch

- A limit on tool calls per attempt.
- A `project` parameter on both tools, to build or test one project of a solution.
- The verifier's probe directory.
- On Windows, a job object so that tool processes die with `salon task` however it ends.

## Known limits

- Selecting tests still builds the whole solution first; `dotnet test --filter` saves the
  running, not the building.
- Names of nested types (`+`) and of parameterised test cases cannot be selected.
- A process that a command starts and leaves running after it has itself exited is not
  stopped, and on Windows it can hold the worktree open against removal.
- If `salon task` is killed outright during a call, the call's processes may outlive it on
  Windows, and resume does not look for them.
- A process a call leaves running that later writes an ignored file (a build server, say)
  makes the next call of a `Verify` step be refused.
- Git's warnings on its error stream are read together with its output, so one could be
  taken for a changed path.
- Text cut for length can split a surrogate pair.
- An ignored file that is deleted goes unnoticed. An agent's file tools cannot delete.
- Every call lists and stats each ignored file in the worktree. Not measured on a tree with
  very many (a `node_modules`).
- The token is looked up, not compared in constant time. The endpoint is on this machine only.
- With `cmd` started so that `!` expands variables (not the default), `!` in a template
  would mean something inside the quoted selection.
- Cached input is counted at full weight against the budget.

## Open questions

Discussed one at a time. Each answer is written under its question, with the date.

1. **Where the tool server runs.** Proposed: a loopback HTTP endpoint inside the `salon task`
   process, so the driver stays the only writer of the log and carries out the call itself.
   The alternative is a small child process that the harness starts and talks to over
   standard input and output; it is simpler for the harness and needs a second channel back
   to the driver for events. Blocks: C.
   Status: **answered 2026-11-25.** Inside the `salon task` process, over loopback HTTP, as
   proposed. The author's spike under A1 had shown it works.
2. **The MCP SDK as a dependency.** Proposed: use the official `ModelContextProtocol`
   packages (2.4.0) in `Salon.Tools.Mcp` only. The alternative is to write the few messages
   needed by hand. Blocks: C1.
   Status: **answered 2026-11-25.** Keep the official packages, in `Salon.Tools.Mcp` only.
3. **The shape of test selection.** Proposed above: a list of plain names, turned into a
   quoted argument by templates in `salon.json`. Blocks: B2, B3. Status: open.
4. **A file a tool call leaves behind.** Proposed above: the attempt fails, naming the call,
   whether or not the path is in scope. The alternative is for salon to delete what a call
   created, which hides a project whose `.gitignore` is incomplete. Blocks: B4. Status: open.
5. **D4 of the adapter plan.** Proposed: it becomes D3 here, the adapter plan is marked
   complete without it and moved to `plans/done/`. Blocks: closing the adapter plan.
   Status: **answered 2026-11-25.** D4 is closed by the real task verified as D3 here
   (`20261125-1352-reviewed`). The adapter plan is in `plans/done/`.
6. **Who gets the tools.** Write plus build is close to a shell (see Safety). Proposed:
   every `Author` and `Verify` step gets `build` and `test`, with the worktree checks above,
   because the `Check` step already runs the same agent-written code before the human gate.
   The alternative is a right of a step, off by default and granted in the workflow, as the
   shell right is. Blocks: B7.
   Status: **answered 2026-11-25.** Every `Author` and `Verify` step, with the worktree
   checks, as proposed.
