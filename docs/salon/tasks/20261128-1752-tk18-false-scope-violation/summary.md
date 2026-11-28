---
task: 20261128-1752-tk18-false-scope-violation
date: 2026-11-28
stage: 0, the process by hand
description: Why SAL-TK-18 escalated, and three mends: an agent's edits are no longer blamed on a tool call, documentation steps get no build or test, and Claude Code no longer gives up on a silent call at 300 seconds
plans: docs/salon/plans/checks_that_fail_unfairly_plan.md
shape: one author (Fable); a verifier (Opus), read-only, once
stopped: nothing left of what was asked; SAL-TK-18 itself still waits, its work lost
---

# SAL-TK-18: a false scope violation

## Why

The human: "Let's investigate what happened in TK-18 execution where it was escalated. No
clear reason for escalation was given … which is more of a failure than an escalation?"
Then, offered the mends: "Yes, let's do it", and "I think we should pursue this `docs has
not build/tool access` idea as there is really no reason the writer should be calling
these."

## What was found

- The `docs` author called `test`, was told after 300 seconds that the call gave nothing,
  and went on editing a plan inside its scope. The call ran on to the step's end. A call's
  files were whatever differed between its start and its end, so the agent's edits were
  recorded as the call's and the step failed. `write` has no loop, so the task escalated.
- The 300 seconds are Claude Code's: it ends a call to an MCP tool that has sent nothing
  for that long, apart from `MCP_TOOL_TIMEOUT`. Found by running Claude Code against
  salon's tool server with a tool that says nothing. The server is not told.
- The work is lost: the branch never moved and the worktree is gone.

## What was built

- **G1** `StepTools.AgentWrote`: a path the agent's file tool writes while a call runs is
  left out of that call's changed paths.
- **G2** `ToolCommands.OfferedTo`: an author that writes only under `docs/`, and a verifier
  of nothing but such authors, is offered no `build`, `test` or `report`, and a call to one
  is refused. `CLAUDE.md` says so.
- **C1** `ClaudeCommand.McpConfig` gives the server a `timeout` of the tool limit and its
  margin.
- The plan: open points 1 and 12 closed, 10, 11 and 13 added, the three steps ticked.

## Checks

- `dotnet test --filter "Speed!=slow"` after G1, G2 and C1: Core 926, ClaudeCode 96, Mcp
  20, UI 2789, Host 338, Engine 885, none failed. After it, one comment was shortened and
  `dotnet build` run: no warnings, no errors. The slow tests were not run.
- Claude Code itself, twice: without the `timeout`, a call was ended at 300 seconds; with
  `"timeout": 660000`, a call of 345 seconds ran whole and its result reached the agent.
- Opus, read-only, judged G1, G2 and C1 as holding. What it left is under the steps.

## Not done

- SAL-TK-18 was not retried, and the installed build does not have these mends.
- The banner's wording for an escalation that is a failure (open point 11).
- Why three test runs begun together all hung (open point 13).

## Friction

- The plan already held the guess about the 300 seconds and the want for D, so the
  investigation started from the second cause and not the first. That helped.
- `main` moved under the work twice: SAL-TK-16 merged into `StepTools.cs` between reading
  it and editing it, and another session added to the plan. Nothing was lost, but a file
  read ten minutes before was not the file edited.
- Finding the 300 seconds took one six-minute run; it had been open for a day as a guess.
  A plan's "to be found" point with a cheap experiment is worth doing when it is written.
- A build outside the repository (the probe) left a compiler server running, since the
  repository's own settings do not reach it. It was stopped by hand.
