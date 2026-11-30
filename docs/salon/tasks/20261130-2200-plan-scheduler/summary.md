# Plan execution: the server starts what is ready

2026-11-30. By hand, in the session that built a plan's tasks. The human: "Let's continue".

## What was done

Step B4 of `plans/plan_execution_plan.md`.

- `PlanSchedule.Ready` (`Salon.Core`) says which steps of an approved plan may start, from
  the plan's log and its document as it stands on the plan's branch.
- `PlanScheduler` (`Salon.Engine`) reads every approved plan of a repository and gives the
  steps to start, the plan approved first before the rest, as far as `running` leaves
  room. It clears a start that was cut off after the plan's log had it.
- `PlanRunner` (`Salon.Host`) is a service of `salon serve`. Every five seconds it starts a
  `reviewed` task for each such step in each listed repository. The mock server has none.
- A step is started once. `TaskDropped` now says whether the task never began; only then
  is its step ready again.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and
what is known and left.

## Not done

- No owner, so no brief: the description is the step's line (O).
- Nothing lands, so nothing after a gate or another plan's step starts (L).
- B5, B6. `design.md` says none of this yet. Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: 5,226 passed, none failed, on the final code.
- Process tier, on the final code: 1,052 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  which expects a list of tools without `fetch` and is from an earlier merged task.
- Verifiers were read-only and on another model (Opus; the author was Fable). The first
  refused "each once"; the second passed the step.

## Friction

- The first build gave a declined task's step back to the server, which would have
  started it again within five seconds, for as long as the user went on declining. B1's
  rule, "a declined task gives its steps back", was written for a start by hand and was
  wrong for a start by code. The verifier found it; no test of mine asked what happens
  after a task ends badly.
- The cache was keyed on the plan's log alone, on the belief that nothing moves the
  plan's branch without writing there. A person ticking a `human` step does.
- The simulated repository is not linked into the host's tests, so the runner is tested
  only in the process tier, with git.
- The process tier holds the build output for eleven minutes, so the mends after the
  first verifier waited on a run that was already out of date.
