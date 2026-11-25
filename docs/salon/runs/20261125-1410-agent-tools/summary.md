---
run: 20261125-1410-agent-tools
date: 2026-11-25
stage: 0 (process by hand), with three real runs of salon as part of it
task: Give agents build and test tools, after two real runs failed for want of them
plan: docs/salon/plans/agent_tools_plan.md
shape: one author, a cold read of the plan, fresh-context verifiers on two other models in private copies of the tree, fixes, a real run
stopped: 16 of 17 steps verified; A1 is open; the fixes of the last round were not themselves re-verified
---

# Agent tools: build and test

## What was built

- **`build` and `test` as tools salon carries out.** `StepTools` in `Salon.Engine` runs the
  project's commands in the step's worktree, one call at a time, with a time limit, and
  stops a call when its attempt ends.
- **Rules on what a call may run and leave behind.** A call is refused while files outside
  the step's write scope have changed, files git ignores included. A file a call leaves
  changed fails the attempt unless the agent has written it since.
- **Test selection** by name, through templates in `salon.json` that salon quotes itself.
- **`Salon.Tools.Mcp`**, a loopback MCP endpoint inside the `salon run` process, with a token
  per attempt. The Claude Code adapter points the harness at it.
- **Three events** (`ToolCallStarted`, `ToolCallFinished`, `ToolCallRefused`), a count in the
  generated summary, and the calls in the monitor's transcript.
- **The prompt says what the agent can run**, and that there is no shell.
- Along the way: cached input recorded apart from the rest; an unknown run id answers 404;
  checks and tools no longer inherit `SALON_` variables.

## Checks, as observed

| Command | Result |
|---|---|
| `dotnet build` | 0 warnings, 0 errors |
| `dotnet test` | Core 193, UI 40, adapter 56, MCP 14, engine 205, host 44: 552 of 552 |
| Live test (`SALON_LIVE`), once | A real agent saw `test` fail, fixed the file, saw it pass, reached the gate. 22 seconds |

## The three real runs

All on the same task: make an unknown run id answer 404.

| Run | Workflow | Tools | Result |
|---|---|---|---|
| `20261125-1139-light` | light | none | Escalated after 46 seconds: one Razor syntax error, no retry |
| `20261125-1144-reviewed` | reviewed | none | Escalated after four author attempts, each a guess at a 500 it could not see |
| `20261125-1352-reviewed` | reviewed | `test`, with selection | Reached the gate on the first attempt; rejected by the human as a test |

In the third the author made five `test` calls: a compile error found in five seconds, the
same 500 the earlier runs met, one failing test selected by name and repeated, then the
host tests and the whole suite green. The reviewer ran the host tests itself. The third run
started from a scratch branch with the hand-written fix removed, so that it met the same
problem.

## Verification rounds

| Round | Model | Scope | Verdict | Defects |
|---|---|---|---|---|
| Cold read | Opus | the plan, before building | not buildable as drafted | 14 |
| 1 | Opus | B1 to B9 | six verified, three partial | 8 |
| 2 | Sonnet | the eight fixes, C1 to C4, D1 | C1, C2, D1 verified; C3, C4 partial; one fix incomplete | 6 |
| 3 | Sonnet | D3, from the run's log | verified | 2 small, in the generated summary |

Defects worth remembering:

- **The plan said the tools added no new right.** Write plus build is close to a shell. The
  cold read said so; the human then ruled on who gets the tools.
- **A project's own quotes around the selection let a test name run a program.** Fixed by
  refusing quotes; round 2 then found a caret did the same. The placeholder must now stand
  alone.
- **A verifier could write a file git ignores and have the build read it.** The worktree
  check used `git status`, which does not list ignored files.
- **A running build was not tied to the end of its attempt**, and two threads would have
  written the log at once. Both from the cold read, before any code.
- **The token file was left behind when the harness failed to start.** Round 2 found five in
  the temporary folder.

## Decisions taken while building

- The tool server runs inside the `salon run` process (human, 2026-11-25).
- Every author and verify step gets the tools, with the worktree checks (human, 2026-11-25).
- Open questions 2 to 5 of the plan were built as proposed and not yet put to the human: the
  MCP SDK as a dependency, the shape of selection, a left-behind file failing the attempt,
  and D4 of the adapter plan counted as D3 here.

## Not done

- **A1.** The live test covers its core. What the harness does with two calls in one turn,
  and the largest result it accepts, were not measured.
- The four fixes after round 2 are tested and were not sent back to a verifier.
- `resume` and `decide` hosting the endpoint has no test of its own that reaches a tool.
- The generated summary puts a long result in one table cell and does not show a tool
  call's exit code. Both seen in three runs now.
- The known limits in the plan.

## Friction

- **The real runs were the best test of the design, and the cheapest.** Two failures in ten
  minutes said more about what was missing than the review of the adapter plan had.
- **The author chose a task that was not small, twice.** "Small enough to get right by
  reading" was a guess about a framework behaviour nobody had looked at.
- **A cold read before building paid for itself.** Fourteen findings, several of which would
  have been races or holes found much later. The safety claim it overturned was the author's
  own.
- **A fix reported as done was incomplete, again.** The quoting fix closed quotes and left
  the caret. Only the next verifier said so. The same thing happened with the listener in
  the last unit of work.
- **A verifier died and nobody was told.** The human stopped it by accident; it was resumed;
  it then died with the session it belonged to. The author reported it as working, on the
  evidence of a file six minutes old and two idle processes. Its replacement was told to do
  the unverified work first; it could not write the progress file it was asked for, so a
  second death would again have left nothing.
- **"Stop" needs a second step.** Recorded in `design.md` section 14.
- **Verifying by reverting every fix is slow.** Round 1 took twenty minutes; the round that
  died was doing the same. Reproducing the attack directly was faster and found the caret.
- **Inline scripts failed on quoting four more times.** Writing the script to a file first
  has not failed once. The author kept reaching for the inline form.
- **The agent is not the author of salon's rules, and the rule held.** Asked to "add the
  tools section" to `salon.json`, the author gave the text and the human pasted it.
- **A run from a scratch branch worked**, and getting the uncommitted work there and back
  took care. An installed build and a clean tree would make it ordinary; that is the next
  plan.
