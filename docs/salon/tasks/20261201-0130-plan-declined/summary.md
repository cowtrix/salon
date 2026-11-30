# Plan execution: declining a plan

2026-11-30. By hand, after a step after another plan's step. The human: "Let's continue with
the L tasks".

## What was done

Step L5 of `plans/plan_execution_plan.md`.

- `salon plan decline <address> [--reason <text>]` ends an approved plan. The plan's log
  records it, and the plan's branch is tagged where it stood, `salon/declined/sal/pl-<n>`.
- Nothing of a declined plan starts, is taken in, is checked or lands, a task of it is not
  merged, and it is not approved again.
- The command ends each task of the plan still under way, as `salon abandon` does. A task
  whose start was cut off, or that had ended with the plan's log not told, is given up in
  the log. A task the command could not end is named, and the command fails.
- Each other approved plan has recorded the steps that came after what the declined plan
  had not landed. `salon plan show` says them, and says a plan is declined.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and what
is known and left.

## Not done

- The escalation of a stranded step reaches no one: there is no owner yet.
- A step after a step dropped from another plan, left to P3.
- The plan's summary when it is declined, and declining on the page.
- Revising and rejecting a landing (L3, L4), and sending back a merged task (L7).
- Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier, on the final code: 5,300 passed, none failed.
- Process tier, on the code the verifier first read: 1,058 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  as before this work. After the mends, the ten tests of that tier with "Plan" in their
  names were run and passed.
- One verifier, read-only and on another model (Opus; the author was Fable), read the step
  twice. It first refused: a start begun before the decline could take its steps after
  it, a task cut off or ended untold could never be ended by the command, and the step
  dropped from another plan was neither built nor admitted. It passed the mends.

## Friction

- The check that a plan is live was made where a start is prepared and not where the
  steps are taken under the lock. The verifier found it by asking which record is made
  under the lock; the author's tests ran one thing at a time and could not.
- Skipping a declined plan in the scheduler also skipped the scheduler's tidying of
  cut-off starts, which the command then needed for itself.
- The engine's tests can call the commands of `Salon.Cli` on the simulated repository, so
  the command was tested in the first tier.
